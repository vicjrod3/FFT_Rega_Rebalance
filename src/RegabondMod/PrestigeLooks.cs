using System;
using System.IO;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// B4, stage 1: a unit in a prestige job looks like its parent job (Regabond 2026-12-31: own sprites come later, from the
/// FFHacktics sheets in art/). Untested.
///
/// A generic's sprite number isn't stored: the game works it out from the job byte as job × 2 − 0x34 (+1 for women;
/// skeewirt/fft-tic-reference, GenericUnitSpriteNumberFromJob, CC BY 4.0). Prestige jobs 142, 143 and 146–148 would give
/// numbers past the sprite table (it ends at 0xD3), so the game would fall back to a default figure. Right after each place
/// reads the job byte for that sum, the job is swapped for its parent (Holy Knight → Knight, Divine Knight → Monk,
/// Machinist → Archer, Sacred Blade → Thief, Seer → Arithmetician):
///   - the five look builders (0x2B573F, 0x2DB44D, 0x3009BD, 0x300F95, 0x32ABEA), the women's and the men's sum each;
///   - Unit_GetSpriteSetId (0x2C0833);
///   - Unit_ResolvePreviewShape (0x278EDC, a leaf: the stub changes only r8 and the flags, like the code it replaces).
/// Each stub runs the instructions it moved, so nothing else changes; only these job ids are touched. Bytes are checked
/// first (nothing is written if any site differs). Tests\noprestigelooks.txt turns it off. Once at load, nothing per frame.
/// </summary>
internal static unsafe class PrestigeLooks
{
    private static readonly (int job, int parent)[] Map =
    {
        (142, 0x4C), (143, 0x4E), (146, 0x4D), (147, 0x53), (148, 0x5A),
    };

    // site, bytes moved (whole instructions, the job-byte read first), register the read fills (0 eax, 1 ecx, 2 edx)
    private static readonly (int at, byte[] orig, int reg)[] Sites =
    {
        (0x2B573F, new byte[] { 0x41, 0x0F, 0xB6, 0x4B, 0x02 }, 1),                                  // movzx ecx, [r11+2]
        (0x2B575E, new byte[] { 0x41, 0x0F, 0xB6, 0x43, 0x02 }, 0),                                  // movzx eax, [r11+2]
        (0x2DB44D, new byte[] { 0x41, 0x0F, 0xB6, 0x49, 0x02 }, 1),                                  // movzx ecx, [r9+2]
        (0x2DB46B, new byte[] { 0x41, 0x0F, 0xB6, 0x41, 0x02 }, 0),
        (0x3009BD, new byte[] { 0x41, 0x0F, 0xB6, 0x49, 0x02 }, 1),
        (0x3009DB, new byte[] { 0x41, 0x0F, 0xB6, 0x41, 0x02 }, 0),
        (0x300F95, new byte[] { 0x41, 0x0F, 0xB6, 0x49, 0x02 }, 1),
        (0x300FBD, new byte[] { 0x41, 0x0F, 0xB6, 0x41, 0x02 }, 0),
        (0x32ABEA, new byte[] { 0x0F, 0xB6, 0x4B, 0x02, 0xB8, 0x35, 0x00, 0x00, 0x00 }, 1),          // movzx ecx, [rbx+2]; mov eax, 0x35
        (0x32AC04, new byte[] { 0x0F, 0xB6, 0x43, 0x02, 0x8A, 0xD0 }, 0),                            // movzx eax, [rbx+2]; mov dl, al
        (0x2C0833, new byte[] { 0x0F, 0xB6, 0x50, 0x02, 0xC1, 0xE9, 0x07 }, 2),                      // movzx edx, [rax+2]; shr ecx, 7
    };
    private const int CellShape = 0x3689B3, CellGeneric = 0x3689C8;
    private static readonly byte[] CellOrig = { 0x44, 0x8A, 0x46, 0x03, 0x48, 0x8D, 0x54, 0x24, 0x41 };
    private const int Preview = 0x278EDC;
    private static readonly byte[] PreviewOrig = { 0x45, 0x0F, 0xB6, 0xC8, 0x4C, 0x8B, 0xD1 };     // movzx r9d, r8b; mov r10, rcx

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "noprestigelooks.txt"))) { log("Prestige looks: off (Tests\\noprestigelooks.txt).", false); return; }
        foreach (var (at, orig, _) in Sites)
            if (!Same(b + at, orig)) { log($"Prestige looks: left off - unexpected bytes at 0x{at:X}.", true); return; }
        if (!Same(b + Preview, PreviewOrig)) { log($"Prestige looks: left off - unexpected bytes at 0x{Preview:X}.", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x800);
        if (cave == 0) { log("Prestige looks: left off - no memory near the game's code.", true); return; }

        var a = new LookPoolWide.Asm(cave);
        var stubs = new nint[Sites.Length];
        for (int s = 0; s < Sites.Length; s++)
        {
            var (at, orig, reg) = Sites[s];
            int readLen = orig[0] == 0x41 ? 5 : 4;
            stubs[s] = a.Here;
            a.Raw(orig[..readLen]);                                      // the job-byte read
            for (int m = 0; m < Map.Length; m++)
            {
                string next = $"s{s}m{m}";
                if (reg == 0) a.Raw(0x3D); else a.Raw(0x81, (byte)(0xF8 + reg));   // cmp r32, imm32
                a.Raw(BitConverter.GetBytes(Map[m].job));
                a.JccL(0x85, next);                                       // jne
                a.Raw((byte)(0xB8 + reg)); a.Raw(BitConverter.GetBytes(Map[m].parent));   // mov r32, parent
                a.Label(next);
            }
            if (orig.Length > readLen) a.Raw(orig[readLen..]);           // the rest of the moved instructions
            a.Jmp(b + at + orig.Length);
        }
        nint pv = a.Here;
        for (int m = 0; m < Map.Length; m++)
        {
            string next = $"pvm{m}";
            a.Raw(0x41, 0x80, 0xF8, (byte)Map[m].job);                   // cmp r8b, job
            a.JccL(0x85, next);
            a.Raw(0x41, 0xB0, (byte)Map[m].parent);                      // mov r8b, parent
            a.Label(next);
        }
        a.Raw(PreviewOrig);
        a.Jmp(b + Preview + PreviewOrig.Length);

        // Job-change cells (JobTree_FillJobRecords, 0x3689B3): for a job outside the generic range the cell asks
        // Unit_ResolvePreviewShape with the unit's own job byte (+3), not the cell's, so a prestige cell showed the
        // unit's current look (the Dark Knight figure for a Dark Knight, 2026-12-31). A prestige cell (job in cl) goes
        // down the game's own generic-cell path (0x3689C8) with its parent job instead.
        bool cellOk = Same(b + CellShape, CellOrig);
        nint cs = a.Here;
        if (cellOk)
        {
            for (int m = 0; m < Map.Length; m++)
            {
                string next = $"cm{m}";
                a.Raw(0x80, 0xF9, (byte)Map[m].job); a.JccL(0x85, next);                        // cmp cl, job; jne
                a.Raw(0xB9); a.Raw(BitConverter.GetBytes(Map[m].parent));                        // mov ecx, parent
                a.Raw(0xBA); a.Raw(BitConverter.GetBytes(Map[m].parent));                        // mov edx, parent
                a.Jmp(b + CellGeneric);
                a.Label(next);
            }
            a.Raw(CellOrig);                                                                     // mov r8b, [rsi+3]; lea rdx, [rsp+0x41]
            a.Jmp(b + CellShape + CellOrig.Length);
        }
        a.Done();
        if (cellOk) LookPoolWide.JumpTo(b + CellShape, CellOrig.Length, cs);
        else log($"Prestige looks: job-change cells left as they are - unexpected bytes at 0x{CellShape:X}.", true);

        for (int s = 0; s < Sites.Length; s++) LookPoolWide.JumpTo(b + Sites[s].at, Sites[s].orig.Length, stubs[s]);
        LookPoolWide.JumpTo(b + Preview, PreviewOrig.Length, pv);
        log("Prestige looks: prestige jobs use their parent job's figure.", false);
    }

    private static bool Same(nint at, byte[] orig)
    {
        for (int i = 0; i < orig.Length; i++) if (*(byte*)(at + i) != orig[i]) return false;
        return true;
    }
}
