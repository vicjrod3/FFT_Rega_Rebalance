using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Read-only gil log for the currency balance work (2.9.11; research/currency_balance.md). The game's AddGil (0x284684:
/// adds to game variable 0x2C, clamped to 0..99,999,999, returns the new total) is wrapped; with the battle log on,
/// every change is written as "gil: +N -> total". Battle rewards, treasure, shop buys and sells, Guild fees all pass here.
/// </summary>
internal sealed class GilLog
{
    private const string AddGilSig = "40 53 48 83 EC 20 8B D9 B9 2C 00 00 00 E8 ?? ?? ?? ?? B9 2C 00 00 00 8D 14 18 33 DB 85 D2 B8 FF E0 F5 05";
    [Function(CallingConventions.Microsoft)] public delegate long AddGilFn(int amount);
    private IHook<AddGilFn>? _hook; private AddGilFn? _fn;
    // 2.10.8: battle rewards don't pass AddGil (the 2.10.5 log saw only the hire), they're set straight into game
    // variable 0x2C by the event scripts. Hooking the general variable setter would cost on every variable write, so
    // the gil total is read instead (GetVar, AddGil's first call) at each battle's first JP award and logged there.
    private static unsafe delegate* unmanaged<int, int> _getVar;
    /// <summary>The game's AddGil (through our hook, so it's logged); null when not found.</summary>
    public static AddGilFn? Adder;
    public static unsafe int Current => _getVar == null ? -1 : _getVar(0x2C);

    // 2.19.1 (currency plan, proposal 1): one line at each battle's end. The roster update 0x2C60E4 runs once when a
    // battle ends (it writes the party back, research/code_features.md). Installed only with the battle log on, so it
    // costs nothing otherwise. The line gives the total, the change since this battle's first JP and the part of it
    // that went through AddGil (shops, Guild, bag overflow, Gil Snapper); the rest was set by the game's scripts.
    private const string BattleEndSig = "48 89 5C 24 18 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 20 33 F6 4C 8D 3D ?? ?? ?? ?? 89 35 ?? ?? ?? ?? 8B EE 89 74 24 68 41 B9 FF 00 00 00 66 89 35 ?? ?? ?? ?? 4C 8D 25 ?? ?? ?? ?? 44 8D 76 01";
    [Function(CallingConventions.Microsoft)] public delegate nint PassFn(nint a, nint b, nint c, nint d);
    private IHook<PassFn>? _endHook; private PassFn? _endFn;
    private static int _start = -1; private static long _viaAddGil;

    /// <summary>Called with the total at this battle's first JP (JpPool): the start point for the battle-end line.</summary>
    public static void MarkStart(int total) { _start = total; _viaAddGil = 0; SnapVars(); }

    // 2.23.0 retreat probe (research/lost_gear_repair.md): game variables 0..0xFF at the battle's first JP, compared
    // with battle end, to find a variable that tells a win from a retreat. Once per battle.
    public static int[]? StartVars;
    public static unsafe int[]? ReadVars()
    {
        if (_getVar == null) return null;
        var v = new int[0x100];
        for (int i = 0; i < v.Length; i++) v[i] = _getVar(i);
        return v;
    }
    private static void SnapVars() { try { StartVars = ReadVars(); } catch { StartVars = null; } }

    // 2.21.0 Poachers' Den probe (Tests\denprobe.txt, research/poachers_den.md): the Den's stock isn't found in the
    // code yet. Buying at the Den lowers its stock and passes AddGil, so at every AddGil the save block around the bag
    // (0x11A7C00) is compared with its copy from the previous AddGil and the changed bytes are logged (outside the bag
    // and the gil). Only on AddGil calls (shop and Guild actions), only with the file present.
    public static bool DenProbe;
    private const int DenFrom = 0x1190000, DenLen = 0x30000, BagFrom = 0x11A7C00, BagLen = 0x105;
    private static byte[]? _denCopy;
    private static nint _base;
    private static int _denLogs;

    private static unsafe void DenDiff(int amount)
    {
        if (_denLogs >= 40) return;
        byte* p = (byte*)(_base + DenFrom);
        if (_denCopy == null) { _denCopy = new byte[DenLen]; for (int i = 0; i < DenLen; i++) _denCopy[i] = p[i]; BattleLog.Write("den probe: first copy taken"); return; }
        var sb = new System.Text.StringBuilder($"den probe: gil {amount:+#;-#;0}; changed bytes (rva: old->new):");
        int n = 0;
        for (int i = 0; i < DenLen; i++)
        {
            if (p[i] == _denCopy[i]) continue;
            int rva = DenFrom + i;
            if (rva < BagFrom + BagLen && rva >= BagFrom) { if (n < 120) sb.Append($" bag[{rva - BagFrom}] {_denCopy[i]}->{p[i]}"); }
            else if (n < 120) sb.Append($" 0x{rva:X}: {_denCopy[i]}->{p[i]}");
            n++; _denCopy[i] = p[i];
        }
        sb.Append($" ({n} byte(s))");
        BattleLog.Write(sb.ToString()); _denLogs++;
    }

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint a = exe.Find(AddGilSig);
        if (a == 0) { log("AddGil not found - no gil log.", true); return; }
        unsafe { if (exe.ByteAt(a + 13) == 0xE8) _getVar = (delegate* unmanaged<int, int>)(a + 18 + exe.Int32At(a + 14)); }
        var g = new GilLog(); _base = baseAddress;
        g._hook = hooks.CreateHook<AddGilFn>(g._fn = g.OnAddGil, (long)a).Activate();
        Adder = hooks.CreateWrapper<AddGilFn>((long)a, out _);
        keep.Add(g);
        nint e = BattleLog.On ? exe.Find(BattleEndSig) : 0;
        if (e != 0) g._endHook = hooks.CreateHook<PassFn>(g._endFn = g.OnBattleEnd, (long)e).Activate();
        log($"gil log on (battle log only; AddGil at 0x{a - baseAddress:X}" +
            (e != 0 ? $", battle end at 0x{e - baseAddress:X})." : BattleLog.On ? "; battle end not found)." : ")."), false);
    }

    private long OnAddGil(int amount)
    {
        long total = _hook!.OriginalFunction(amount);
        try { if (BattleLog.On && amount != 0) { _viaAddGil += amount; BattleLog.Write($"gil: {(amount > 0 ? "+" : "")}{amount} -> {total}"); } } catch { }
        try { if (DenProbe && BattleLog.On) DenDiff(amount); } catch (Exception e) { DenProbe = false; BattleLog.Write($"den probe: off ({e.Message})"); }
        return total;
    }

    private nint OnBattleEnd(nint a, nint b, nint c, nint d)
    {
        try
        {
            int now = Current;
            string since = _start < 0 ? "no first JP seen this battle" :
                $"{(now - _start >= 0 ? "+" : "")}{now - _start} since this battle's first JP ({(_viaAddGil >= 0 ? "+" : "")}{_viaAddGil} through AddGil, {(now - _start - _viaAddGil >= 0 ? "+" : "")}{now - _start - _viaAddGil} set by the game)";
            BattleLog.Write($"gil: battle end, total {now}; {since}");
            _start = -1; _viaAddGil = 0;
        }
        catch { }
        return _endHook!.OriginalFunction(a, b, c, d);
    }
}
