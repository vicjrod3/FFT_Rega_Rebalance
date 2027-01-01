using System.Runtime.InteropServices;
using System.Text;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.10.1 test (Regabond, via research/hp_cap.md): raises the 999 HP/MP cap to 9,999 at the three code sites that apply it -
/// the max HP/MP calculation, the equipment bonus, and the copy into the screen data. Off unless Tests/hpcap.txt exists in
/// the mod folder (a file flag, not a Configure Mod option); delete or rename the file and restart to undo. 2.10.6: the damage cap
/// (999 per hit) is raised too, and a status-screen probe logs where shown 999s come from. The file may hold a number (default 1500, 0 = none): the first player unit in the battle table
/// gets that much max HP and HP when a battle loads, so a 4-digit value shows on the screens. Saves are not affected:
/// they keep the raw growth value and max HP is recalculated each battle.
/// </summary>
internal static unsafe class HpCapTest
{
    public const int Cap = 9999;
    /// <summary>True once the 999 caps are patched to <see cref="Cap"/> (Tests\hpcap.txt).</summary>
    public static bool Lifted;
    private const string StatSig = "1B F6 8D 5A 62 81 E6 18 FC 00 00 81 C6 E7 03 00 00 41 F6 D9";   // cap = flag ? 0xFFFF : 999
    private const string EquipSig = "E8 ?? ?? ?? ?? BF E7 03 00 00 41 0F B7 CB 0F B6 10 0F B7 43 32 03 D0 3B D7 0F 47 D7";
    private const string ShowSig = "0F B6 46 02 66 89 43 0A B8 E7 03 00 00 0F B7 4E 32 44 8D 40 01 66 41 3B C8";
    // 2.10.6 (Regabond: "damage should also be uncapped"): the six 999 caps on a hit's HP/MP damage and healing
    // (16-bit fields of the hit record). The 999 is the imm32 at +5 in each.
    // 2.13.0: the status screens' copies of a battle unit's HP / max HP / MP / max MP (0x360135 and 0x3962DD) clamp at
    // 1000 - 1 (edx = 1000, lea eax,[rdx-1]): the in-battle Status page showing 999/999 for a 1500 HP unit. The 1000
    // is the imm32 at +1; it becomes Cap + 1.
    private static readonly string[] StatusSigs =
    {
        "BA E8 03 00 00 0F B6 47 01 66 89 43 0A 0F B7 4F 30 8D 42 FF",
        "BA E8 03 00 00 0F B6 43 01 66 89 47 0A 0F B7 4B 30 8D 42 FF",
    };
    private static readonly string[] DamageSigs =
    {
        "E8 1F 03 D0 B8 E7 03 00 00 3B D0 0F 4F D0 66 41",   // 0x3095C6
        "05 66 89 13 B8 E7 03 00 00 66 39 07 7E 03 66 89",   // 0x30A0F5
        "0F B7 42 06 B9 E7 03 00 00 66 3B C1 7E 06 66 89",   // 0x30A321
        "66 01 43 0A B8 E7 03 00 00 66 39 43 0A 7E 04 66",   // 0x30B9CD
        "41 01 43 0A B8 E7 03 00 00 66 41 39 43 0A 7E 05",   // 0x30BCF5
        "00 00 EB 0A B8 E7 03 00 00 66 3B D0 7E 04 66 89",   // 0x30C518
    };
    private const string SetTextSig = "40 53 48 83 EC 20 48 8B D9 48 85 D2 74 51 48 8D 81 D8 00 00 00 48 83 78 18 10 72 03";

    [DllImport("kernel32.dll")]
    private static extern bool VirtualProtect(nint address, nuint size, uint protect, out uint old);

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, string modDir, Action<string, bool> log, bool option)
    {
        string flag = Path.Combine(modDir, "Tests", "hpcap.txt");
        // Regabond 2027-01-01 "HP cap should be just active by default": the Configure Mod option (default On) lifts the caps;
        // Tests\hpcap.txt still works, and only its number (when set) boosts the first player unit for a screen check
        bool file = File.Exists(flag);
        if (!option && !file) return;
        int boost = file ? 1500 : 0;
        if (file) try { string s = File.ReadAllText(flag).Trim(); if (s.Length > 0 && int.TryParse(s, out int n)) boost = Math.Clamp(n, 0, Cap); } catch { }
        nint st = exe.Find(StatSig), eq = exe.Find(EquipSig), sh = exe.Find(ShowSig);
        if (st == 0 || eq == 0 || sh == 0) { log("HP cap test: a cap site wasn't found - HP stays capped at 999.", true); return; }
        // the stat cap is built as (flag ? -1 : 0) & 0xFC18 + 999; keep the flagged path at 0xFFFF
        if (!Patch(st + 7, 0xFFFF - Cap) || !Patch(st + 13, Cap) || !Patch(eq + 6, Cap) || !Patch(sh + 9, Cap))
        { log("HP cap test: memory is protected - HP stays capped at 999.", true); return; }
        Lifted = true;
        var dmg = new List<string>();
        foreach (string sig in DamageSigs)
        {
            nint d = exe.Find(sig);
            if (d != 0 && *(int*)(d + 5) == 999 && Patch(d + 5, Cap)) dmg.Add($"0x{d - baseAddress:X}");
        }
        var stat = new List<string>();
        foreach (string sig in StatusSigs)
        {
            nint d = exe.Find(sig);
            if (d != 0 && *(int*)(d + 1) == 1000 && Patch(d + 1, Cap + 1)) stat.Add($"0x{d - baseAddress:X}");
        }
        BattleLog.Write($"HP cap test: status screen copies {Cap} at {stat.Count} of {StatusSigs.Length} sites ({string.Join(", ", stat)})");
        log($"HP cap {(file ? "TEST ON" : "on")}: max HP/MP cap {Cap} (sites 0x{st - baseAddress:X}, 0x{eq - baseAddress:X}, 0x{sh - baseAddress:X}); " +
            $"damage cap {Cap} at {dmg.Count} of {DamageSigs.Length} sites ({string.Join(", ", dmg)}). Configure Mod \"HP cap 9999\" turns it off." +
            (boost > 999 ? $" The first player unit in battle gets {boost} HP." : ""), true);
        // 2027-01-01: the status-screen text probe (a hook on every text the game sets) is no longer installed: it was a
        // one-off diagnostic, it did work on every UI text, and the game crashed at a battle start with it on.
        if (boost > 999) new Thread(() => Boost(boost, log)) { IsBackground = true, Name = "Regabond HP cap test" }.Start();
    }

    // Status-screen probe: the in-battle status page still showed 999/999 for a 1500 HP unit, so a cap remains on its
    // path. Every text the game sets that holds "999" (or "1500") is logged once per calling site, with that site
    // (the hook's return address), to trace the number back to its cap.
    [Function(CallingConventions.Microsoft)] public delegate void SetTextFn(byte* node, byte* text);
    private static IHook<SetTextFn>? _textHook; private static SetTextFn? _textFn;
    private static nint _retSlot, _base; private static readonly HashSet<(nint, string)> _seen = new();
    [DllImport("kernel32.dll")] private static extern nint VirtualAlloc(nint addr, nuint size, uint type, uint protect);

    private static void ProbeText(ExeImage exe, IReloadedHooks hooks, nint baseAddress)
    {
        nint t = exe.Find(SetTextSig);
        if (t == 0) { BattleLog.Write("HP cap test: set-text code not found - no status probe"); return; }
        _base = baseAddress;
        _retSlot = Marshal.AllocHGlobal(8);
        _textFn = OnSetText;
        nint managed = Marshal.GetFunctionPointerForDelegate(_textFn);
        // stub: r11 = [rsp] (the caller's return address); [_retSlot] = r11; jmp managed. r10/r11 are free here
        // (set-text calls other functions, so its callers can't keep anything in them).
        var c = new List<byte> { 0x4C, 0x8B, 0x1C, 0x24, 0x49, 0xBA };
        c.AddRange(BitConverter.GetBytes((long)_retSlot));
        c.AddRange(new byte[] { 0x4D, 0x89, 0x1A, 0x49, 0xBB });
        c.AddRange(BitConverter.GetBytes((long)managed));
        c.AddRange(new byte[] { 0x41, 0xFF, 0xE3 });
        nint stub = VirtualAlloc(0, (nuint)c.Count, 0x3000, 0x40);
        if (stub == 0) return;
        Marshal.Copy(c.ToArray(), 0, stub, c.Count);
        _textHook = hooks.CreateHook<SetTextFn>((void*)stub, (long)t).Activate();
        BattleLog.Write($"HP cap test: status probe on (set-text at 0x{t - baseAddress:X}); texts with 999 or 1500 are logged with their caller");
    }

    private static void OnSetText(byte* node, byte* text)
    {
        nint ret = *(nint*)_retSlot;
        _textHook!.OriginalFunction(node, text);
        try
        {
            if (text == null || _seen.Count > 200) return;
            int len = 0; while (len < 256 && text[len] != 0) len++;
            string s = Encoding.UTF8.GetString(text, len);
            if (!s.Contains("999") && !s.Contains("1500") && !s.Contains("1,500")) return;
            long rva = ret - _base;
            if (_seen.Add((ret, s))) BattleLog.Write($"HP probe: text \"{s}\" set from 0x{rva:X} (node 0x{(nint)node:X})");
        }
        catch { }
    }

    private static bool Patch(nint at, int value)
    {
        if (!VirtualProtect(at, 4, 0x40, out uint old)) return false;
        *(int*)at = value;
        VirtualProtect(at, 4, old, out _);
        return true;
    }

    /// <summary>The first player unit of the battle table (team bits clear, a roster slot; 2.18.1 - slot 0 can be an
    /// enemy): when its max HP is a normal 1..999 (a battle just loaded), set it to the test value.</summary>
    private static void Boost(int hp, Action<string, bool> log)
    {
        while (true)
        {
            Thread.Sleep(500);
            try
            {
                byte* units = ReactionHooks.Units;
                if (units == null) continue;
                byte* u = null; int slot = -1;
                for (int k = 0; k < 21; k++)
                {
                    byte* o = units + k * 0x200;
                    if (o[1] == 0xFF || (o[0x1EE] & 0x30) != 0 || o[2] >= 0x32) continue;
                    u = o; slot = k; break;
                }
                if (u == null) continue;
                ushort max = *(ushort*)(u + 0x32), cur = *(ushort*)(u + 0x30);
                if (max == 0 || max > 999 || cur > max) continue;
                *(ushort*)(u + 0x32) = (ushort)hp;
                if (cur == max) *(ushort*)(u + 0x30) = (ushort)hp; // full HP (a fresh battle) fills up; a hurt unit isn't healed
                log($"HP cap test: battle unit {slot}, the first player unit (roster {u[2]}, level {u[0x29]}), max HP {max} -> {hp}.", false);
            }
            catch { }
        }
    }
}
