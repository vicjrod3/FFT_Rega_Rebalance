using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x Cyclone and Pummel in the damage core (Regabond 2026-12-30, fix 1): they scale like a punch, from PA and
/// Brave, instead of the game's PA x (PA + Y) / 2 (Cyclone) and (PA + (PA + Y) / 2) x 1..9 hits (Pummel), which grow
/// with PA squared (research: report of 2026-12-30).
/// <list type="bullet">
/// <item>A punch (WeaponHooks.CoreXa, bare hands): XA = PA x (Brave + 130) / 200 x 3 / 2, YA = 2, then Attack Boost
/// x4/3 and Brawler x1.5 on XA, then the core's x0.65 and 90-110% spread.</item>
/// <item>Both formulas (49, 50) set A = PA and B, then call the game's boost step (0x305C18: Attack Boost x4/3, Brawler
/// x1.5 bare-handed, the third x1.5) on A. A hook in front of that step, only for abilities 100 and 101 with the core on,
/// puts the punch's stat in A and the power in B, so the boosts, zodiac, Protect, critical hits and the evade roll stay
/// the game's own. DamageCore then applies x0.65 and the spread to these two abilities (not to the other formula 49/50
/// users: Aurablast, Shockwave keep the game's formula).</item>
/// <item>Cyclone: A = 0.8 x the punch's XA, B = 2: 0.8 of a punch to each adjacent unit.</item>
/// <item>Pummel: A = the punch's XA, B = 0 (formula 50 adds A + B), X = 3 hits (1..3); DamageCore adds one hit
/// (x (hits + 1) / hits, the hit count is at 0x7B078D), so 2..4 hits of half a punch, 1.5 punches on average.</item>
/// </list></summary>
internal static unsafe class MonkArts
{
    public const ushort Cyclone = 100, Pummel = 101;
    public const int CyclonePercent = 80, CycloneB = 2, PummelX = 3;
    private const string BoostSig = "48 83 EC 28 4C 8B 0D ?? ?? ?? ?? 41 F6 81 99 00 00 00 10 74 25 0F BF 0D";
    private const int XaRva = 0x7B0770, YaRva = 0x7B0772, AbilityRva = 0x7B0778, FormulaRva = 0x7B0788, HitsRva = 0x7B078D, XRva = 0x7B079D;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    private static IHook<VoidFn>? _hook; private static VoidFn? _fn;
    private static byte** _attacker; private static nint _b;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        if (!DamageCore.On) return;
        nint f = exe.Find(BoostSig);
        if (f == 0) { log("Cyclone/Pummel: boost step not found - they keep the game's formulas.", true); return; }
        _b = b;
        _attacker = (byte**)(f + 11 + *(int*)(f + 7));
        _hook = hooks.CreateHook<VoidFn>(_fn = OnBoost, (long)f).Activate(); keep.Add(_hook);
        log($"Cyclone/Pummel: in the damage core, like a punch (Cyclone {CyclonePercent}% to each, Pummel 2-4 half punches; hook at 0x{f - b:X}).", false);
    }

    /// <summary>True for Cyclone or Pummel resolving on its own formula, with the core on.</summary>
    public static bool Active(byte formula)
    {
        if (_hook == null) return false;
        ushort id = *(ushort*)(_b + AbilityRva);
        return (formula == 49 && id == Cyclone) || (formula == 50 && id == Pummel);
    }

    /// <summary>Pummel's hit count as the formula drew it (1..X).</summary>
    public static int Hits => _hook == null ? 1 : Math.Max(1, (int)*(byte*)(_b + HitsRva));

    private static void OnBoost()
    {
        try
        {
            byte f = *(byte*)(_b + FormulaRva);
            byte* a = *_attacker;
            if (a != null && Active(f))
            {
                int xa = Math.Max(1, a[0x3E] * (a[0x2B] + WeaponHooks.CoreBraveAdd) * WeaponHooks.CoreFistPower / (WeaponHooks.CoreBraveDiv * 2));
                if (f == 49) { *(short*)(_b + XaRva) = (short)Math.Max(1, xa * CyclonePercent / 100); *(short*)(_b + YaRva) = CycloneB; }
                else { *(short*)(_b + XaRva) = (short)xa; *(short*)(_b + YaRva) = 0; *(byte*)(_b + XRva) = PummelX; }
            }
        }
        catch { }
        _hook!.OriginalFunction();
    }
}
