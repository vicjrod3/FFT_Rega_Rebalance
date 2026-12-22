using System.Runtime.InteropServices;
using Reloaded.Memory.SigScan.ReloadedII.Interfaces;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// A KO'd unit becomes a crystal or chest after 4 of its turns instead of 3 (Regabond, 2026-12-21). The game sets the
/// death counter (unit +7) with one instruction, <c>mov byte [rcx+7], 3</c>; this patches its immediate byte.
/// Notes in research/fallen_units.md.
/// </summary>
internal static unsafe class CrystalTimer
{
    public const byte Turns = 3; // 2.9.19 (Regabond): back to vanilla's 3 turns; the patch is skipped while this is 3
    // KO status (2): unless the unit is exempt (flags at +5/+6), death counter = 3.
    private const string Sig = "83 FA 02 75 18 F6 41 05 04 75 0C F6 41 06 09 75 06 C6 41 07 03 EB";
    private const int ImmediateOffset = 20;

    [DllImport("kernel32.dll")]
    private static extern bool VirtualProtect(nint address, nuint size, uint protect, out uint old);

    public static void Install(ExeImage exe, nint baseAddress, Action<string, bool> log)
    {
        if (Turns == 3) { log("crystals form after 3 turns (vanilla).", false); return; }
        nint site = exe.Find(Sig);
        if (site == 0) { log("crystal timer not found - crystals keep 3 turns.", true); return; }
        nint at = site + ImmediateOffset;
        if (*(byte*)at != 3) { log($"crystal timer: unexpected byte {*(byte*)at} (another mod?) - left alone.", true); return; }
        if (!VirtualProtect(at, 1, 0x40, out uint old)) { log("crystal timer: memory is protected - crystals keep 3 turns.", true); return; }
        *(byte*)at = Turns;
        VirtualProtect(at, 1, old, out _);
        log($"crystals form after {Turns} turns (patch at 0x{at - baseAddress:X}).", false);
    }
}
