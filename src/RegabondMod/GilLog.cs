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

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint a = exe.Find(AddGilSig);
        if (a == 0) { log("AddGil not found - no gil log.", true); return; }
        var g = new GilLog();
        g._hook = hooks.CreateHook<AddGilFn>(g._fn = g.OnAddGil, (long)a).Activate();
        keep.Add(g);
        log($"gil log on (battle log only; AddGil at 0x{a - baseAddress:X}).", false);
    }

    private long OnAddGil(int amount)
    {
        long total = _hook!.OriginalFunction(amount);
        try { if (BattleLog.On && amount != 0) BattleLog.Write($"gil: {(amount > 0 ? "+" : "")}{amount} -> {total}"); } catch { }
        return total;
    }
}
