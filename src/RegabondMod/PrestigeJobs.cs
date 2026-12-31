using System;
using System.IO;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Prestige jobs, stage A: their data (Regabond 2026-12-31). Untested, and inert until the stage B hooks (job to parent
/// slot, job list, unlock rule, sprite) give a unit one of these jobs.
///
/// A prestige job shares its parent's progress slot (level, JP, learned bits). Learned bits follow the skillset
/// position, so each prestige skillset puts its abilities only in positions the parent leaves empty (counted from the
/// exe's skillset table with our JobCommandData on top; research/new_player_jobs.md). Each job row starts as a copy of
/// the parent's row (so it gets our stat tuning), with its own skillset and the story job's equipment classes.
///   Holy Knight   job 142, skillset 77, Knight (76) positions 9-14, gear of job 30 (Agrias)
///   Divine Knight job 143, skillset 78, Monk (78) positions 9-12, gear of job 36 (Meliadoul)
///   Machinist     job 146, skillset 79, Archer (77) positions 5-9, gear of job 34 (Mustadio)
///   Sacred Blade  job 147, skillset 80, Thief (83) positions 7, 9-12, gear of job 33 (Valmafra, V1)
///   Seer          job 148, skillset 81, Arithmetician (90) positions 8-15, Arithmetician's own gear
/// Job ids 142, 143, 146-148 and skillsets 77-81 are empty in the stock tables (checked here before writing).
/// Written at load and again at each battle load (the table loader may rewrite parent rows after us). No per-frame
/// work. Tests\noprestige.txt turns it off.
/// </summary>
internal static unsafe class PrestigeJobs
{
    internal const int JobTable = 0x785E30, JobRow = 49, SkillsetTable = 0x67E210, SkillsetRow = 25;

    internal readonly record struct Prestige(string Name, int Job, int Parent, int Skillset, int GearFrom, (int pos, int ability)[] Slots);

    internal static readonly Prestige[] Jobs =
    {
        new("Holy Knight", 142, 76, 77, 30, new[] { (9, 155), (10, 156), (11, 157), (12, 158), (13, 159), (14, 152) }),
        new("Divine Knight", 143, 78, 78, 36, new[] { (9, 160), (10, 161), (11, 162), (12, 163) }),
        new("Machinist", 146, 77, 79, 34, new[] { (5, 213), (6, 214), (7, 215), (8, 149), (9, 150) }),
        new("Sacred Blade", 147, 83, 80, 33, new[] { (7, 30), (9, 109), (10, 50), (11, 57), (12, 28) }),
        new("Seer", 148, 90, 81, 90, new[] { (8, 169), (9, 171), (10, 172), (11, 173), (12, 175), (13, 177), (14, 178), (15, 179) }),
    };

    private static nint _b;
    private static bool _on;
    private static Action<string, bool>? _log;

    public static bool On => _on;

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "noprestige.txt"))) { log("Prestige jobs: off (Tests\\noprestige.txt).", false); return; }
        foreach (var p in Jobs)
        {
            nint set = b + SkillsetTable + SkillsetRow * p.Skillset;
            for (int i = 0; i < SkillsetRow; i++)
                if (*(byte*)(set + i) != 0) { log($"Prestige jobs: left off - skillset {p.Skillset} isn't empty.", true); return; }
            nint row = b + JobTable + JobRow * p.Job;
            if (*(byte*)row != 0) { log($"Prestige jobs: left off - job {p.Job} already has a skillset.", true); return; }
        }
        _b = b; _log = log; _on = true;
        foreach (var p in Jobs)
        {
            nint set = b + SkillsetTable + SkillsetRow * p.Skillset;
            var row = new byte[SkillsetRow];
            int flags = 0;
            foreach (var (pos, ability) in p.Slots)
            {
                row[3 + pos] = (byte)(ability & 0xFF);
                if (ability > 0xFF) flags |= 1 << (23 - pos);
            }
            row[0] = (byte)(flags >> 16); row[1] = (byte)(flags >> 8); row[2] = (byte)flags;
            LookPoolWide.Write(set, row); // the tables are in read-only memory: a plain store crashed the game at start (2026-12-31)
        }
        Ensure();
        InstallIdToIndex(b, log);
        InstallFace(b, log);
        log("Prestige jobs: data for Holy Knight, Divine Knight, Machinist, Sacred Blade and Seer written (stage A).", false);
    }

    // Job_IdToIndex (0x2B8F18): 74..93 -> 0..19, 160/161 -> 20/21, else 0. Replaced by the same mapping plus each
    // prestige job -> its parent's slot, so every caller (JP, levels, learned bits, unlock mask) uses the parent's progress.
    private const int IdToIndex = 0x2B8F18;
    private static readonly byte[] IdToIndexOrig =
    {
        0x0F, 0xB7, 0xD1, 0x8D, 0x42, 0xB6, 0x66, 0x83, 0xF8, 0x13, 0x77, 0x06, 0x66, 0x83, 0xC2, 0xB6, 0xEB, 0x1D,
        0xB9, 0xA0, 0x00, 0x00, 0x00, 0x0F, 0xB7, 0xC2, 0x66, 0x2B, 0xC1, 0x66, 0x83, 0xF8, 0x01, 0x77, 0x0A,
        0xB8, 0x74, 0xFF, 0xFF, 0xFF, 0x66, 0x03, 0xD0, 0xEB, 0x02, 0x33, 0xD2, 0x0F, 0xBF, 0xC2, 0xC3,
    };

    private static void InstallIdToIndex(nint b, Action<string, bool> log)
    {
        for (int i = 0; i < IdToIndexOrig.Length; i++)
            if (*(byte*)(b + IdToIndex + i) != IdToIndexOrig[i]) { log("Prestige jobs: job slot mapping left off - unexpected bytes at 0x2B8F18.", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x100);
        if (cave == 0) { log("Prestige jobs: job slot mapping left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        a.Raw(0x0F, 0xB7, 0xC1);                                   // movzx eax, cx
        a.Raw(0x8D, 0x50, 0xB6);                                   // lea edx, [rax-0x4A]
        a.Raw(0x83, 0xFA, 0x13); a.JccL(0x87, "notGen");          // cmp edx, 19; ja notGen
        a.Raw(0x89, 0xD0, 0xC3);                                   // mov eax, edx; ret
        a.Label("notGen");
        a.Raw(0x3D, 0xA0, 0, 0, 0); a.JccL(0x85, "notDk"); a.Raw(0xB8, 20, 0, 0, 0, 0xC3);
        a.Label("notDk");
        a.Raw(0x3D, 0xA1, 0, 0, 0); a.JccL(0x85, "notOk"); a.Raw(0xB8, 21, 0, 0, 0, 0xC3);
        a.Label("notOk");
        foreach (var p in Jobs)
        {
            string l = "n" + p.Job;
            a.Raw(0x3D); a.Raw(BitConverter.GetBytes(p.Job)); a.JccL(0x85, l);
            a.Raw(0xB8); a.Raw(BitConverter.GetBytes(p.Parent - 74)); a.Raw(0xC3);
            a.Label(l);
        }
        a.Raw(0x31, 0xC0, 0xC3);                                   // xor eax, eax; ret
        a.Done();
        LookPoolWide.JumpTo(b + IdToIndex, 6, cave);
    }

    // PartyUnit_FaceIndexForJob (0x2897B4; skeewirt/fft-tic-reference, CC BY 4.0) gives a job below 0xA0 the face record
    // 2 x job - 124: for 142..148 that is 160..172, past the face records, and changing a unit to Sacred Blade crashed
    // the game (2026-12-31, the face texture freed in a worker thread). The job (cx) is swapped for the parent's before
    // that sum. The stub runs the two instructions it replaces, the compare last, so the flags are the original's.
    private const int FaceIndex = 0x2897CD;
    private static readonly byte[] FaceOrig = { 0x44, 0x0F, 0xB7, 0xD2, 0x66, 0x83, 0xF9, 0x34 }; // movzx r10d, dx; cmp cx, 0x34

    private static void InstallFace(nint b, Action<string, bool> log)
    {
        for (int i = 0; i < FaceOrig.Length; i++)
            if (*(byte*)(b + FaceIndex + i) != FaceOrig[i]) { log("Prestige jobs: face mapping left off - unexpected bytes at 0x2897CD.", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x100);
        if (cave == 0) { log("Prestige jobs: face mapping left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        a.Raw(FaceOrig[..4]);                                           // movzx r10d, dx
        foreach (var p in Jobs)
        {
            string l = "f" + p.Job;
            a.Raw(0x66, 0x81, 0xF9); a.Raw(BitConverter.GetBytes((short)p.Job)); a.JccL(0x85, l);   // cmp cx, job; jne
            a.Raw(0x66, 0xB9); a.Raw(BitConverter.GetBytes((short)p.Parent));                         // mov cx, parent
            a.Label(l);
        }
        a.Raw(FaceOrig[4..]);                                           // cmp cx, 0x34
        a.Jmp(b + FaceIndex + FaceOrig.Length);
        a.Done();
        LookPoolWide.JumpTo(b + FaceIndex, FaceOrig.Length, cave);
    }

    /// <summary>Copies each parent's row (with our table changes) into the prestige row, then sets skillset and gear.</summary>
    public static void Ensure()
    {
        if (!_on) return;
        foreach (var p in Jobs)
        {
            nint row = _b + JobTable + JobRow * p.Job, parent = _b + JobTable + JobRow * p.Parent, gear = _b + JobTable + JobRow * p.GearFrom;
            var data = new byte[JobRow];
            for (int i = 0; i < JobRow; i++) data[i] = *(byte*)(parent + i);
            data[0] = (byte)p.Skillset;
            for (int i = 0; i < 5; i++) data[9 + i] = *(byte*)(gear + 9 + i);
            bool same = true;
            for (int i = 0; i < JobRow && same; i++) same = *(byte*)(row + i) == data[i];
            if (!same) LookPoolWide.Write(row, data);
        }
    }
}
