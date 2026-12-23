using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.10.1 test (Regabond, via research/hp_cap.md): raises the 999 HP/MP cap to 9,999 at the three code sites that apply it -
/// the max HP/MP calculation, the equipment bonus, and the copy into the screen data. Off unless Tests/hpcap.txt exists in
/// the mod folder (a file flag, not a Configure Mod option); delete or rename the file and restart to undo. The damage cap
/// (999 per hit) is left alone. The file may hold a number (default 1500, 0 = none): the first unit in the battle table
/// gets that much max HP and HP when a battle loads, so a 4-digit value shows on the screens. Saves are not affected:
/// they keep the raw growth value and max HP is recalculated each battle.
/// </summary>
internal static unsafe class HpCapTest
{
    public const int Cap = 9999;
    private const string StatSig = "1B F6 8D 5A 62 81 E6 18 FC 00 00 81 C6 E7 03 00 00 41 F6 D9";   // cap = flag ? 0xFFFF : 999
    private const string EquipSig = "E8 ?? ?? ?? ?? BF E7 03 00 00 41 0F B7 CB 0F B6 10 0F B7 43 32 03 D0 3B D7 0F 47 D7";
    private const string ShowSig = "0F B6 46 02 66 89 43 0A B8 E7 03 00 00 0F B7 4E 32 44 8D 40 01 66 41 3B C8";

    [DllImport("kernel32.dll")]
    private static extern bool VirtualProtect(nint address, nuint size, uint protect, out uint old);

    public static void Install(ExeImage exe, nint baseAddress, string modDir, Action<string, bool> log)
    {
        string flag = Path.Combine(modDir, "Tests", "hpcap.txt");
        if (!File.Exists(flag)) return;
        int boost = 1500;
        try { string s = File.ReadAllText(flag).Trim(); if (s.Length > 0 && int.TryParse(s, out int n)) boost = Math.Clamp(n, 0, Cap); } catch { }
        nint st = exe.Find(StatSig), eq = exe.Find(EquipSig), sh = exe.Find(ShowSig);
        if (st == 0 || eq == 0 || sh == 0) { log("HP cap test: a cap site wasn't found - HP stays capped at 999.", true); return; }
        // the stat cap is built as (flag ? -1 : 0) & 0xFC18 + 999; keep the flagged path at 0xFFFF
        if (!Patch(st + 7, 0xFFFF - Cap) || !Patch(st + 13, Cap) || !Patch(eq + 6, Cap) || !Patch(sh + 9, Cap))
        { log("HP cap test: memory is protected - HP stays capped at 999.", true); return; }
        log($"HP cap TEST ON: max HP/MP cap {Cap} (sites 0x{st - baseAddress:X}, 0x{eq - baseAddress:X}, 0x{sh - baseAddress:X}); " +
            $"damage cap stays 999. Delete Tests\\hpcap.txt to turn it off." + (boost > 999 ? $" The first battle unit gets {boost} HP." : ""), true);
        if (boost > 999) new Thread(() => Boost(boost, log)) { IsBackground = true, Name = "Regabond HP cap test" }.Start();
    }

    private static bool Patch(nint at, int value)
    {
        if (!VirtualProtect(at, 4, 0x40, out uint old)) return false;
        *(int*)at = value;
        VirtualProtect(at, 4, old, out _);
        return true;
    }

    /// <summary>Unit slot 0 of the battle table: when its max HP is a normal 1..999 (a battle just loaded), set it to the test value.</summary>
    private static void Boost(int hp, Action<string, bool> log)
    {
        while (true)
        {
            Thread.Sleep(500);
            try
            {
                byte* u = ReactionHooks.Units;
                if (u == null) continue;
                ushort max = *(ushort*)(u + 0x32), cur = *(ushort*)(u + 0x30);
                if (max == 0 || max > 999 || cur > max) continue;
                *(ushort*)(u + 0x32) = (ushort)hp;
                if (cur == max) *(ushort*)(u + 0x30) = (ushort)hp; // full HP (a fresh battle) fills up; a hurt unit isn't healed
                log($"HP cap test: battle unit 0 (level {u[0x29]}) max HP {max} -> {hp}.", false);
            }
            catch { }
        }
    }
}
