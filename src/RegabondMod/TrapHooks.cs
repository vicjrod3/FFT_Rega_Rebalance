using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x map traps (Regabond 2026-12-30, "traps are important to fix too"; research/formula_map.md). The game's
/// trap step (MoveFind_ApplyTrap, skeewirt's fft-tic-reference) runs when any unit, of either team, stops on a hidden
/// tile without Move-Find Item. Traps exist on 13 maps only, mostly the Deep Dungeon. Vanilla:
/// <list type="bullet">
/// <item>Degenerator (kind 0): one level down, for good.</item>
/// <item>Death Trap (kind 1): Doom.</item>
/// <item>Sleeping Gas (kind 2): Sleep.</item>
/// <item>Steel Needle (kind 3): max HP / 5. Kept: that's 1.2 hits of the 6-hit pacing, and it scales with the unit.</item>
/// </list>
/// The status traps always land unless the unit is immune (kept: Regabond 2026-12-30). With a chance below 100 a trap would first roll; on a failed roll the
/// result becomes the game's own miss (hit byte 0, the miss marker 7, as its refused-status path writes) and the
/// Degenerator's level-down bit is cleared. No per-frame work: it runs once per trap.</summary>
internal static unsafe class TrapHooks
{
    // Regabond 2026-12-30: keep the trap effects at 100% (vanilla). The roll stays in place, off at 100; the hook only logs.
    public const int DegeneratorPercent = 100, DeathTrapPercent = 100, SleepingGasPercent = 100;
    private const string Sig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 44 8A 41 51 48 8B F9 8A 51 50 8A 49 4F 41 C0 E8 07 E8";
    private const int ResultRva = 0x186AF70;
    [Function(CallingConventions.Microsoft)] public delegate int TrapFn(byte* unit);
    private static IHook<TrapFn>? _hook; private static TrapFn? _fn;
    private static byte** _result;
    private static readonly Random Rng = new();
    private static readonly string[] Names = { "Degenerator", "Death Trap", "Sleeping Gas", "Steel Needle" };

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        nint f = exe.Find(Sig);
        if (f == 0) { log("Traps: trap step not found - traps keep the game's rules.", true); return; }
        _result = (byte**)(b + ResultRva);
        _hook = hooks.CreateHook<TrapFn>(_fn = OnTrap, (long)f).Activate(); keep.Add(_hook);
        log($"Traps: Degenerator {DegeneratorPercent}%, Death Trap {DeathTrapPercent}%, Sleeping Gas {SleepingGasPercent}%, Steel Needle max HP / 5.", false);
    }

    private static int OnTrap(byte* unit)
    {
        int kind = _hook!.OriginalFunction(unit);
        try
        {
            byte* r = *_result;
            int pct = kind switch { 0 => DegeneratorPercent, 1 => DeathTrapPercent, 2 => SleepingGasPercent, _ => 100 };
            bool miss = false;
            if (r != null && pct < 100 && r[0] != 0 && Rng.Next(100) >= pct)
            {
                miss = true;
                r[0] = 0; r[2] = 7; *(ushort*)(r + 0x2C) = 0;
                if (kind == 0) { *(ushort*)(r + 0x12) &= unchecked((ushort)~0x100); r[0x27] = 0; }
            }
            if (BattleLog.On && kind is >= 0 and <= 3)
                BattleLog.Write($"trap: {BattleLog.Unit(unit)} {Names[kind]} ({pct}%){(miss ? " - missed" : r != null && r[0] == 0 ? " - refused" : "")}{(kind == 3 && r != null ? $" {*(ushort*)(r + 6)} dmg" : "")}");
        }
        catch { }
        return kind;
    }
}
