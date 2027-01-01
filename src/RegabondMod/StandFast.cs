using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x Stand Fast (Knight, Arts of War; Regabond 2026-12-30 picked "Bomblet only"): the Knight braces until its
/// next turn. While braced it can't be knocked back, and it and every ally directly next to it (1 tile) have Brave +10
/// (Regabond 2026-12-30: "bonus Brave while directly adjacent to the knight, including for the knight"). An ally that
/// steps away loses the bonus, one that steps in gains it; all of it ends when the Knight's next turn begins.
/// <list type="bullet">
/// <item>The aura is worked out again after the brace, after every move and at every turn start (event driven, no
/// per-frame work). With the Brave stacks test on it shifts the drift target too (BraveStacks.Adjust), so the stacks'
/// limits hold and drift doesn't eat it. Each unit's bonus is taken back exactly as given; a record whose unit is no
/// longer the same (a new battle) is dropped without touching Brave.</item>
/// <item>The formula 58 result's own Brave + Y is cleared (PrayerHooks), so the Knight's +10 comes only from the aura.</item>
/// </list>
/// <list type="bullet">
/// <item>Id 226 was the Exploder's copy of Bomblet; the Exploder now uses 225 (the Grenade's identical copy, only the
/// explosion graphic differs), MonsterJobCommandData.xml.</item>
/// <item>The action row (tools/stand_fast.py) copies Steel: formula 58, self, Brave + 10, always lands. PrayerHooks'
/// formula 58 hook calls Brace for ability 226 (not during the forecast or the AI's practice turns).</item>
/// <item>The knockback step (0x304DC0, the one criticals and flails run) is skipped while the target is braced. The brace
/// ends at the start of the unit's next turn (PerformerHooks' turn-start hook).</item>
/// <item>The stock aux, animation and effect entries of 226 are the monster's (explosion); Install copies Steel's (151)
/// AI flags, animation and effect over them once at load.</item>
/// <item>2.40.x Rush (147, Regabond 2026-12-30): its knockback lands 80% of the time on a hit, instead of the game's Brave
/// test (a random share of the attacker's Brave against the target's). A hook on formula 55 holds the game's own
/// knockback call back for Rush and makes the 80% roll itself (the game's battle random number) after the hit, then
/// calls the same knockback step, so a braced Knight still isn't moved. Damage is unchanged; Throw Stone (148) keeps the
/// game's rule.</item>
/// <item>B38 Carabineer Mail (Regabond 2027-01-01, research/shop_audit.md): a unit wearing it is never moved by the same
/// knockback step (criticals, flails, Rush, Vesper, Throw Stone); body slot at unit +0x1C, as in GearEffects.</item>
/// </list></summary>
internal static unsafe class StandFast
{
    public const ushort Id = 226, Steel = 151;
    private const string KnockbackSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 BD 01 00 00 00 40 38 2D ?? ?? ?? ?? " +
                                        "0F 85 ?? ?? ?? ?? 48 8B 35 ?? ?? ?? ??";
    private const int AuxRva = 0x787F80, AnimRva = 0x672DA0, EffectRva = 0x683500, SimulatingRva = 0x186AF80;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    private static IHook<VoidFn>? _hook; private static VoidFn? _fn;
    private static byte** _target; private static int* _simulating;
    public const int AuraBrave = 10, AuraRange = 1;
    private const int UBrave = 0x2B, UStatus = 0x61, UX = 0x4F, UY = 0x50, UTeam = 0x1EE;
    private static readonly bool[] Braced = new bool[21];
    private static readonly byte[] BracedId = new byte[21], GivenId = new byte[21];
    private static readonly int[] Given = new int[21];
    public const ushort Rush = 147; public const int RushKnockbackPercent = 80;
    private const ushort CarabineerMail = 181; private const int UBody = 0x1C; // B38 (Regabond 2027-01-01): can't be knocked back
    private const string F55Sig = "40 53 48 83 EC 20 E8 ?? ?? ?? ?? 85 C0 0F 85 ?? ?? ?? ?? 48 8B 1D ?? ?? ?? ?? 0F B6 43 3E 66 89 05 ?? ?? ?? ?? 0F B6 05";
    [Function(CallingConventions.Microsoft)] public delegate int RandFn();
    private static IHook<VoidFn>? _f55; private static VoidFn? _f55Fn, _knock; private static RandFn? _rand;
    private static ushort* _abilityNow; private static byte** _resultNow; private static bool _holdKnock;

    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint a, nint size, uint prot, out uint old);

    private static void Copy(nint dst, nint src, int n)
    {
        if (!VirtualProtect(dst, n, 0x04, out uint old)) return;
        Buffer.MemoryCopy((void*)src, (void*)dst, n, n);
        VirtualProtect(dst, n, old, out _);
    }

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        Copy(b + AuxRva + 8 * Id + 4, b + AuxRva + 8 * Steel + 4, 4);   // AI flags
        Copy(b + AnimRva + 3 * Id, b + AnimRva + 3 * Steel, 3);          // charge / motion / text selector
        Copy(b + EffectRva + 2 * Id, b + EffectRva + 2 * Steel, 2);      // battle effect
        _simulating = (int*)(b + SimulatingRva);
        nint kb = exe.Find(KnockbackSig);
        if (kb == 0) { log("Stand Fast: knockback step not found - Stand Fast gives Brave only.", true); return; }
        _target = (byte**)(kb + 45 + *(int*)(kb + 41));
        _hook = hooks.CreateHook<VoidFn>(_fn = OnKnockback, (long)kb).Activate(); keep.Add(_hook);
        nint r = exe.Find(F55Sig);
        if (r != 0)
        {
            _rand = hooks.CreateWrapper<RandFn>((long)(r + 0x51 + *(int*)(r + 0x4D)), out _); // Battle_Rand15, called at +0x4C
            _knock = hooks.CreateWrapper<VoidFn>((long)kb, out _);                              // through our knockback hook
            _abilityNow = (ushort*)(b + 0x7B0778); _resultNow = (byte**)(b + 0x186AF70);
            _f55 = hooks.CreateHook<VoidFn>(_f55Fn = OnRush, (long)r).Activate(); keep.Add(_f55);
            log($"Rush: knockback {RushKnockbackPercent}% on a hit (hook at 0x{r - b:X}).", false);
        }
        else log("Rush: formula 55 not found - Rush keeps the game's knockback rule.", true);
        log($"Stand Fast: ability {Id}, Brave +10 and no knockback until its next turn (hook at 0x{kb - b:X}).", false);
    }

    private static int Slot(byte* u)
    {
        if (u == null || ReactionHooks.Units == null) return -1;
        long d = u - ReactionHooks.Units;
        return d >= 0 && d % 0x200 == 0 && d / 0x200 < 21 ? (int)(d / 0x200) : -1;
    }

    /// <summary>From formula 58 for ability 226 (PrayerHooks).</summary>
    public static void Brace(byte* target)
    {
        if (_simulating != null && *_simulating != 0) return;
        if (ReactionHooks.AutoPtr != null && *ReactionHooks.AutoPtr != 0) return; // not in the AI-practice battle
        int s = Slot(target);
        if (s < 0) return;
        Braced[s] = true; BracedId[s] = target[1];
        if (BattleLog.On) BattleLog.Write($"Stand Fast: unit {s} braced (no knockback, Brave +{AuraBrave} to it and adjacent allies until its next turn)");
        Refresh();
    }

    /// <summary>From a turn-start hook: the brace ends when the unit's next turn begins.</summary>
    public static void TurnStart(byte* unit)
    {
        int s = Slot(unit);
        if (s >= 0 && Braced[s]) { Braced[s] = false; if (BattleLog.On) BattleLog.Write($"Stand Fast: unit {s} brace ends"); }
        Refresh();
    }

    public static bool Simulating => _simulating != null && *_simulating != 0;
    /// <summary>A Knight is braced: every move then runs the after-move step (MoveHooks' stop flag), so the aura follows.</summary>
    public static bool AnyBraced { get { for (int k = 0; k < 21; k++) if (Braced[k]) return true; return false; } }

    private static byte* Unit(int i) => ReactionHooks.Units + i * 0x200;
    private static bool Present(byte* u) => u[1] != 0xFF && (u[UStatus] & 0x60) == 0;
    private static bool Live(int k) { byte* u = Unit(k); return Braced[k] && u[1] == BracedId[k] && Present(u); }

    /// <summary>Gives or takes back the aura's Brave so that exactly the units next to a braced Knight (and the Knight)
    /// have it. Called after the brace, after every move (MoveHooks) and at every turn start.</summary>
    public static void Refresh()
    {
        if (ReactionHooks.Units == null) return;
        if (ReactionHooks.AutoPtr != null && *ReactionHooks.AutoPtr != 0) return; // not in the AI-practice battle
        if (_simulating != null && *_simulating != 0) return;
        try
        {
            for (int k = 0; k < 21; k++)
            {
                byte* u = Unit(k);
                if (Given[k] != 0 && u[1] != GivenId[k]) { Given[k] = 0; continue; } // not the same unit (a new battle)
                bool want = false;
                if (Present(u))
                    for (int b = 0; b < 21 && !want; b++)
                    {
                        if (!Live(b)) continue;
                        byte* kn = Unit(b);
                        want = (kn[UTeam] & 0x30) == (u[UTeam] & 0x30) && Math.Abs(kn[UX] - u[UX]) + Math.Abs(kn[UY] - u[UY]) <= AuraRange;
                    }
                if (want && Given[k] == 0) { Given[k] = BraveStacks.Adjust(k, AuraBrave, "Stand Fast (next to a braced Knight)"); GivenId[k] = u[1]; if (Given[k] == 0) Given[k] = int.MinValue; }
                else if (!want && Given[k] != 0) { if (Given[k] != int.MinValue) BraveStacks.Adjust(k, -Given[k], "Stand Fast ends (left the Knight's side)"); Given[k] = 0; }
            }
        }
        catch { }
    }

    private static void OnRush()
    {
        if (_abilityNow == null || *_abilityNow != Rush) { _f55!.OriginalFunction(); return; }
        _holdKnock = true;
        try { _f55!.OriginalFunction(); } finally { _holdKnock = false; }
        try
        {
            if (Simulating) return;
            byte* res = *_resultNow;
            if (res == null || res[0] == 0) return; // missed
            int roll = (_rand!() & 0x7FFF) * 100 >> 15;
            bool push = roll < RushKnockbackPercent;
            if (BattleLog.On) BattleLog.Write($"rush: knockback {RushKnockbackPercent}% {(push ? "rolled" : "missed")} ({roll})");
            if (push) _knock!();
        }
        catch { }
    }

    private static void OnKnockback()
    {
        if (_holdKnock) return; // Rush: the hook below rolls its own 80%
        try
        {
            int s = Slot(*_target);
            if (s >= 0 && Braced[s])
            {
                if (BattleLog.On && (_simulating == null || *_simulating == 0)) BattleLog.Write($"Stand Fast: unit {s} not knocked back");
                return;
            }
            if (*_target != null && *(ushort*)(*_target + UBody) == CarabineerMail) // B38: a rider's heavy mail
            {
                if (BattleLog.On && (_simulating == null || *_simulating == 0)) BattleLog.Write("Carabineer Mail: not knocked back");
                return;
            }
        }
        catch { }
        _hook!.OriginalFunction();
    }
}
