using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Gender locks removed (Regabond, 2026-12-22/24; research/gender_locks.md).
/// <list type="bullet">
/// <item>Charm-type abilities (formula 0x29: Steal Heart, Charm, Snort, Plunder Heart) work on any target. The formula
/// routine (0x308208, slot 0x28 of the formula table) XORs the attacker's and the target's gender bytes (+6) and, when
/// no bit of 0xE0 differs, sets a miss (result +2 = 7). Its <c>jne</c> past the miss becomes a <c>jmp</c>.</item>
/// <item>Bard/Dancer: one Performer job since 2.9.11 (same skillsets and unlock, job 91 for men and 92 for women, each
/// with its own sprite), so neither gender is locked out. Putting both on one id (to free a job slot) needs the
/// sprite-by-gender logic, which isn't found yet.</item>
/// <item>Female-only gear (hair adornments, perfumes, Minerva Bustier): the check isn't found in the code (no gender
/// test near the category numbers 0x16/0x1F, no item flag). Needs a live look at the equip list builder.</item>
/// </list>
/// </summary>
internal static unsafe class GenderLocks
{
    private const string CharmSig = "48 8B 05 ?? ?? ?? ?? 8A 48 06 48 8B 05 ?? ?? ?? ?? 8A 50 06 32 D1 F6 C2 E0 75 12";
    private const int JneOffset = 25;
    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint address, nuint size, uint protect, out uint old);

    public static void Install(ExeImage exe, nint baseAddress, Action<string, bool> log)
    {
        nint site = exe.Find(CharmSig);
        if (site == 0) { log("gender locks: Charm check not found - Charm stays opposite-sex only.", true); return; }
        nint at = site + JneOffset;
        if (*(byte*)at != 0x75) { log($"gender locks: unexpected byte 0x{*(byte*)at:X2} at the Charm check (another mod?) - left alone.", true); return; }
        if (!VirtualProtect(at, 1, 0x40, out uint old)) { log("gender locks: memory is protected - Charm unchanged.", true); return; }
        *(byte*)at = 0xEB;
        VirtualProtect(at, 1, old, out _);
        log($"gender locks: Charm-type abilities work on any target (patch at 0x{at - baseAddress:X}).", false);
    }
}
