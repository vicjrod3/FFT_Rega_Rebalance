using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Gender locks removed (Regabond, 2026-12-22/24; research/gender_locks.md).
/// <list type="bullet">
/// <item>Charm-type abilities (formula 0x29: Steal Heart, Charm, Snort, Plunder Heart) work on any target. The formula
/// routine (0x308208, slot 0x28 of the formula table) XORs the attacker's and the target's gender bytes (+6) and, when
/// no bit of 0xE0 differs, sets a miss (result +2 = 7). Its <c>jne</c> past the miss becomes a <c>jmp</c>.</item>
/// <item>Bard/Dancer: one Performer job, job 91, for both (2.39.0, Regabond 2026-12-29). The game gives a woman in job
/// 91 sprite 131, which is already the Dancer sheet (sprite = 2 x job - 0x34, +1 for women). The game refuses Bard to
/// women and Dancer to men by fixed tests in eight functions (TIC reference, skeewirt: BardDancerRefusedBySex); the
/// Bard tests are turned off (their 0x40 mask becomes 0), and the two job lists and the unlock mask leave Dancer (92)
/// out for everyone. A unit already in job 92 (old saves, story/enemy units) keeps it; 92's data stays the same.</item>
/// <item>Female-only gear (hair adornments, perfumes, Minerva Bustier): nothing to remove. This version has no sex test
/// in the equip code, and Regabond confirmed in game (2026-12-28) that men can wear them all.</item>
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

    private static readonly (string what, string sig, int off, byte[] was, byte[] now)[] PerformerPatches =
    {
        ("award Bard", "8A 83 EE 01 00 00 24 30 41 3A C0 75 0A 83 FF 11 75 13 F6 C1 40", 20, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("recruit Bard JP", "41 F6 C2 C0 0F 84 9F 00 00 00 45 8B C4 41 83 F8 11 75 06 41 F6 C2 40", 22, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("recruit Bard level", "44 84 D5 74 04 44 88 6B 7D 41 F6 C2 40", 12, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("starting JP Bard", "83 FF 12 75 08 84 D2 0F 88 AF 00 00 00 83 FF 11 75 09 F6 C2 40", 20, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("learning Bard", "83 FF 11 75 0A 41 F6 C5 40 0F 85 60", 8, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("queue Bard", "8A 47 06 41 83 FA 5B 75 08 A8 40 0F", 10, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("job list Bard", "83 FB 5B 75 06 F6 47 03 40 75 67 83", 8, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("job list Dancer", "83 FB 5B 75 06 F6 47 03 40 75 67 83 FB 5C 75 06 80 7F 03 00 7C", 20, new byte[] { 0x7C }, new byte[] { 0xEB }),
        ("job menu Bard", "83 FD 5B 75 06 F6 46 70 40 75 16 83", 8, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("job menu Dancer", "83 FD 5B 75 06 F6 46 70 40 75 16 83 FD 5C 75 06 80 7E 70 00 7C", 20, new byte[] { 0x7C }, new byte[] { 0xEB }),
        ("unlock Bard", "44 24 28 44 8A D2 41 80 E6 40 74 05", 9, new byte[] { 0x40 }, new byte[] { 0x00 }),
        ("unlock Dancer pad", "44 24 28 44 8A D2 41 80 E6 40 74 05 80 4C 24 28 0F 33 C9 45 84 D2 79 05", 22, new byte[] { 0x79, 0x05 }, new byte[] { 0x90, 0x90 }),
        ("unlock Dancer bit", "25 DF FF FF 00 45 84 D2 0F 49 C5 8B", 8, new byte[] { 0x0F, 0x49, 0xC5 }, new byte[] { 0x0F, 0x1F, 0x00 }),
    };

    /// <summary>One Performer job (job 91) for both genders; see the class notes. All sites are checked before any is written.</summary>
    public static void InstallPerformer(ExeImage exe, nint baseAddress, Action<string, bool> log)
    {
        var sites = new nint[PerformerPatches.Length];
        for (int i = 0; i < PerformerPatches.Length; i++)
        {
            var p = PerformerPatches[i];
            nint f = exe.Find(p.sig);
            if (f == 0) { log($"Performer job: '{p.what}' not found - Bard/Dancer stay split by gender.", true); return; }
            nint at = f + p.off;
            for (int k = 0; k < p.was.Length; k++)
                if (*(byte*)(at + k) != p.was[k]) { log($"Performer job: unexpected bytes at '{p.what}' (another mod?) - Bard/Dancer stay split.", true); return; }
            sites[i] = at;
        }
        for (int i = 0; i < sites.Length; i++)
        {
            var p = PerformerPatches[i];
            if (!VirtualProtect(sites[i], (nuint)p.now.Length, 0x40, out uint old)) { log($"Performer job: memory protected at '{p.what}'.", true); continue; }
            for (int k = 0; k < p.now.Length; k++) *(byte*)(sites[i] + k) = p.now[k];
            VirtualProtect(sites[i], (nuint)p.now.Length, old, out _);
        }
        log($"Performer job: one job (91) for both genders, Dancer (92) left out of the job lists ({sites.Length} patches).", false);
    }
}
