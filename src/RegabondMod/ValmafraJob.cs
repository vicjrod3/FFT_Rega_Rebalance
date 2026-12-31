namespace FFT.Regabonds.Rebalance;

/// <summary>Valmafra's Sacred Blade (job 33; Regabond 2026-12-31 picked V1; research/valmafra_job.md). Her skillset
/// (JobCommandData 142, "Sacred Rites") is byte 0 of job 33's row in the job table (image + 0x785E30, 49 bytes a row),
/// which the table XML has no column for, so it is written here at load and again at each battle load (in case the
/// table is reloaded). Only she uses job 33. Untested.</summary>
internal static unsafe class ValmafraJob
{
    private const int JobTable = 0x785E30, RowSize = 49, Job = 33;
    public const byte Skillset = 142;
    private static nint _b;

    public static void Install(nint b, Action<string, bool> log)
    {
        byte* row = (byte*)(b + JobTable + RowSize * Job);
        if (row[0] != 0 && row[0] != Skillset) { log($"Valmafra's job: left off - job 33's skillset is {row[0]}, not empty.", true); return; }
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
