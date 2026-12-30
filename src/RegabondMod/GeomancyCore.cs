using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x Geomancy in the damage core (Regabond 2026-12-30 picked G1; research/ability_audit.md, item 6).
/// The game's formula 36 is MA x (PA + Y) / 2, which grows with level squared and favours units high in both stats.
/// Now: XA = (PA + MA) / 2 x 3.25 (written as (PA + MA) x 13 / 8, YA = 2), then the magic chain (element, Shell, Zodiac,
/// weather; still no Faith) and the core's x0.65 and spread (DamageCore). Flat for any job: about 36 / 46 for a
/// Geomancer at Lv30 / Lv50, 40 / 52 for a Knight, 41 / 53 for a Black Mage. The Geomancer innate's on-hit cast
/// (GeomancerInnate.Proc) runs at half power. The status chances are unchanged.
/// Hook: the magic chain's first step (element boost on XA, shared by every magic formula), only when the formula byte
/// is 36; the attacker is the battle's attacker pointer, as formula 36 reads it.</summary>
internal static unsafe class GeomancyCore
{
    public const int Formula = 36, PowerNum = 13, PowerDen = 8, YA = 2;
    private const string StepSig = "C3 CC CC CC 48 8B 05 ?? ?? ?? ?? 8A 48 7A 84 0D ?? ?? ?? ?? 74 1A 0F BF 05 ?? ?? ?? ?? 8D 04 80 99 83 E2 03";
    private const int XaRva = 0x7B0770, YaRva = 0x7B0772, FormulaRva = 0x7B0788, AttackerRva = 0x186AF78;
    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    private static IHook<VoidFn>? _hook; private static VoidFn? _fn; private static nint _b;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        if (!DamageCore.On) return;
        nint f = exe.Find(StepSig);
        if (f == 0) { log("Geomancy: magic chain step not found - Geomancy keeps the game's formula.", true); return; }
        _b = b;
        _hook = hooks.CreateHook<VoidFn>(_fn = OnStep, (long)(f + 4)).Activate(); keep.Add(_hook);
        log($"Geomancy: (PA + MA) / 2 x 3.25 in the damage core, half on the Geomancer's on-hit cast (hook at 0x{f + 4 - b:X}).", false);
    }

    private static void OnStep()
    {
        try
        {
            if (*(byte*)(_b + FormulaRva) == Formula)
            {
                byte* a = *(byte**)(_b + AttackerRva);
                if (a != null)
                {
                    int xa = (a[0x3E] + a[0x3F]) * PowerNum / PowerDen;
                    if (GeomancerInnate.Proc) xa /= 2;
                    *(short*)(_b + XaRva) = (short)Math.Max(1, xa);
                    *(short*)(_b + YaRva) = YA;
                    if (BattleLog.On) BattleLog.Write($"geomancy: {BattleLog.Unit(a)} PA {a[0x3E]} MA {a[0x3F]} -> XA {xa} x YA {YA}{(GeomancerInnate.Proc ? " (on-hit cast, half)" : "")}");
                }
            }
        }
        catch { }
        _hook!.OriginalFunction();
    }
}
