namespace FFT.Regabonds.Rebalance;

/// <summary>P13 (Regabond 2027-01-02): dialogue auto-proceed starts On. Two parts, both the game's own:
/// <list type="bullet">
/// <item>Data: the ConfigItem default of "Maintain Auto-proceed" (item 24, config byte +59) is 1 (configitem.nxd), so a
/// new config, or Defaults in the options menu, keeps auto-proceed on from scene to scene. An existing config keeps the
/// player's choice.</item>
/// <item>Here, once at load: the game's keep-auto latch (g_EventKeepAutoLatch, skeewirt's fft-tic-reference, CC BY 4.0)
/// is set, the same byte the game sets when auto-proceed is on at the end of a scene. The first scene then starts with
/// auto-proceed on, and from there the game's own rule runs (kept while Maintain Auto-proceed is on, the button
/// toggles it).</item>
/// </list>
/// One write at load, no hook, no per-frame work. Tests\skip.txt "AutoProceed" leaves the latch alone.</summary>
internal static unsafe class AutoProceed
{
    private const int LatchRva = 0xC6AD73;

    public static void Install(nint b, Action<string, bool> log)
    {
        byte* latch = (byte*)(b + LatchRva);
        if (*latch > 1) { log($"Auto-proceed start: left off - the latch byte reads {*latch}, not 0 or 1 (another game version?).", true); return; }
        *latch = 1;
        log("Auto-proceed start: on (the first scene starts with dialogue auto-proceed on).", false);
    }
}
