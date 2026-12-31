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
            int flags = 0;
            foreach (var (pos, ability) in p.Slots)
            {
                *(byte*)(set + 3 + pos) = (byte)(ability & 0xFF);
                if (ability > 0xFF) flags |= 1 << (23 - pos);
            }
            *(byte*)(set + 0) = (byte)(flags >> 16); *(byte*)(set + 1) = (byte)(flags >> 8); *(byte*)(set + 2) = (byte)flags;
        }
        Ensure();
        log("Prestige jobs: data for Holy Knight, Divine Knight, Machinist, Sacred Blade and Seer written (stage A).", false);
    }

    /// <summary>Copies each parent's row (with our table changes) into the prestige row, then sets skillset and gear.</summary>
    public static void Ensure()
    {
        if (!_on) return;
        foreach (var p in Jobs)
        {
            nint row = _b + JobTable + JobRow * p.Job, parent = _b + JobTable + JobRow * p.Parent, gear = _b + JobTable + JobRow * p.GearFrom;
            Buffer.MemoryCopy((void*)parent, (void*)row, JobRow, JobRow);
            *(byte*)row = (byte)p.Skillset;
            Buffer.MemoryCopy((void*)(gear + 9), (void*)(row + 9), 5, 5);
        }
    }
}
