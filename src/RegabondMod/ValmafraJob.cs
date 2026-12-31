namespace FFT.Regabonds.Rebalance;

/// <summary>Valmafra's Sacred Blade (job 33; Regabond 2026-12-31 picked V1; research/valmafra_job.md). Her skillset
/// (JobCommandData 142, "Sacred Rites") is byte 0 of job 33's row in the job table (image + 0x785E30, 49 bytes a row),
/// which the table XML has no column for, so it is written here at load and again at each battle load (in case the
/// table is reloaded). Only she uses job 33. Untested.
/// The skillset row itself (142) is written here too: as a JobCommandData entry it made the table loader reject the
/// whole JobCommandData file ("Could not assign to the property 'AbilityId1'", test run 2026-12-31), so every skillset
/// change of ours was lost. Row layout: 3 flag bytes (bit 23 - slot = id above 255), then 22 low bytes.</summary>
internal static unsafe class ValmafraJob
{
    private const int JobTable = 0x785E30, RowSize = 49, Job = 33;
    public const byte Skillset = 142;
    private static nint _b;
    private const int SkillsetTable = 0x67E210, SkillsetRow = 25;
    // Death, Steal Heart, Disbelief, Hesitation, Poison; Magick Counter, Swiftspell, Movement +1 (slots 16-18)
    private static readonly (int slot, int id)[] Rites = { (0, 30), (1, 109), (2, 50), (3, 57), (4, 28), (16, 435), (17, 482), (18, 486) };

    private static byte[] RitesRow()
    {
        var r = new byte[SkillsetRow]; int flags = 0;
        foreach (var (slot, id) in Rites) { r[3 + slot] = (byte)id; if (id > 0xFF) flags |= 1 << (23 - slot); }
        r[0] = (byte)(flags >> 16); r[1] = (byte)(flags >> 8); r[2] = (byte)flags;
        return r;
    }

    public static void Install(nint b, Action<string, bool> log)
    {
        byte* row = (byte*)(b + JobTable + RowSize * Job);
        if (row[0] != 0 && row[0] != Skillset) { log($"Valmafra's job: left off - job 33's skillset is {row[0]}, not empty.", true); return; }
        nint set = b + SkillsetTable + SkillsetRow * Skillset;
        var want = RitesRow(); bool empty = true, ours = true;
        for (int i = 0; i < SkillsetRow; i++) { byte v = *(byte*)(set + i); empty &= v == 0; ours &= v == want[i]; }
        if (!empty && !ours) { log("Valmafra's job: left off - skillset 142 isn't empty.", true); return; }
        if (empty) LookPoolWide.Write(set, want);
        _b = b; Ensure();
        log("Valmafra's job: Sacred Blade with Sacred Rites (skillset 142).", false);
    }

    public static void Ensure()
    {
        if (_b == 0) return;
        nint at = _b + JobTable + RowSize * Job;
        if (*(byte*)at != Skillset) LookPoolWide.Write(at, new[] { Skillset });
    }
}
