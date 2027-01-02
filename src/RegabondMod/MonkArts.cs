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
/// <item>The other formula 49 users get the same (Regabond 2026-12-30, audit item 2): Aurablast (102, range 3) 0.9 of a
/// punch, Shockwave (103, a line) 0.8, the Samurai's Ashura (76, area; no Brawler with a katana) 1.2 of the punch stat.</item>
/// <item>N3 M4b: the monsters' physical specials, as a share of the monster's own attack (see Percent49).</item>
/// <item>Pummel: A = the punch's XA, B = 0 (formula 50 adds A + B), so each blow is half a punch. 2..4 blows (drawn with
/// the game's battle random number), and each blow rolls to hit on its own (Regabond 2026-12-30: "make each hit have a
/// hit-roll", good against high evasion): a hook on formula 50 runs the game's formula once per blow with X = 1 (one
/// hit), so every blow goes through the game's own evade roll, critical and zodiac. The landed blows' damage is added
/// up in the result of a landed blow; with none landed the result is the last miss. 1.5 punches on average before
/// evasion. The core's x0.65 and spread then apply once to the total.</item>
/// </list></summary>
internal static unsafe class MonkArts
{
    public const ushort Cyclone = 100, Pummel = 101, Aurablast = 102, Shockwave = 103, Ashura = 76;
    public const int CyclonePercent = 80, CycloneB = 2, PummelX = 1, PummelMin = 2, PummelMax = 4, ResultBytes = 0x40;
    private const string BoostSig = "48 83 EC 28 4C 8B 0D ?? ?? ?? ?? 41 F6 81 99 00 00 00 10 74 25 0F BF 0D";
    private const int XaRva = 0x7B0770, YaRva = 0x7B0772, AbilityRva = 0x7B0778, FormulaRva = 0x7B0788, HitsRva = 0x7B078D, XRva = 0x7B079D;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    private static IHook<VoidFn>? _hook; private static VoidFn? _fn;
    private static byte** _attacker; private static nint _b;
    private const string F50Sig = "48 83 EC 28 E8 ?? ?? ?? ?? 85 C0 0F 85 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 0F B6 41 3E 66 89 05 ?? ?? ?? ?? " +
                                  "0F B6 51 3E 0F B6 05 ?? ?? ?? ?? 03 D0 D1 EA 66 89 15 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8";
    [Function(CallingConventions.Microsoft)] public delegate int RandFn();
    private static IHook<VoidFn>? _f50; private static VoidFn? _f50Fn; private static RandFn? _rand;
    private static byte** _result; private static int* _simulating;
    private static readonly byte[] Landed = new byte[ResultBytes];
    // 2.40.x Chakra (106, healing pass): Y 3 (tools/heal_pass.py), MP a quarter of the HP heal instead of a half.
    private const string ChakraSig = "48 83 EC 28 48 8B 05 ?? ?? ?? ?? 0F B6 48 3E 0F B6 05 ?? ?? ?? ?? 66 89 05 ?? ?? ?? ?? 66 89 0D ?? ?? ?? ?? " +
                                     "E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 4C 8B 0D ?? ?? ?? ?? 33 C9 41 0F BF 41 06";
    private static IHook<VoidFn>? _chakra; private static VoidFn? _chakraFn; private static byte** _chakraResult;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        if (!DamageCore.On) return;
        nint f = exe.Find(BoostSig);
        if (f == 0) { log("Cyclone/Pummel: boost step not found - they keep the game's formulas.", true); return; }
        _b = b;
        _attacker = (byte**)(f + 11 + *(int*)(f + 7));
        _hook = hooks.CreateHook<VoidFn>(_fn = OnBoost, (long)f).Activate(); keep.Add(_hook);
        nint ck = exe.Find(ChakraSig);
        if (ck != 0)
        {
            _chakraResult = (byte**)(ck + 0x3A + *(int*)(ck + 0x36)); // mov r9, [result] at +0x33
            _chakra = hooks.CreateHook<VoidFn>(_chakraFn = OnChakra, (long)ck).Activate(); keep.Add(_chakra);
        }
        else log("Chakra: formula not found - it keeps MP at half its HP heal.", true);
        nint p = exe.Find(F50Sig);
        if (p != 0)
        {
            _rand = hooks.CreateWrapper<RandFn>((long)(p + 0x61 + *(int*)(p + 0x5D)), out _); // Battle_Rand15, called at +0x5C
            _result = (byte**)(p + 0x7B + *(int*)(p + 0x77));                                // mov rdx, [result] at +0x74
            _simulating = (int*)(b + 0x186AF80);
            _f50 = hooks.CreateHook<VoidFn>(_f50Fn = OnPummel, (long)p).Activate(); keep.Add(_f50);
        }
        else log("Pummel: formula 50 not found - one hit roll for all blows.", true);
        log($"Cyclone/Pummel: in the damage core, like a punch (Cyclone {CyclonePercent}% to each, Pummel 2-4 half punches; hook at 0x{f - b:X}).", false);
    }

    /// <summary>True for Cyclone or Pummel resolving on its own formula, with the core on.</summary>
    public static bool Active(byte formula)
    {
        if (_hook == null) return false;
        ushort id = *(ushort*)(_b + AbilityRva);
        return (formula == 49 && Percent49(id) > 0) || (formula == 50 && id == Pummel);
    }

    /// <summary>Power of a formula 49 ability, in percent of the punch's XA (0 = not ours).</summary>
    public static int Percent49(ushort id) => id switch
    {
        Cyclone => CyclonePercent, Aurablast => 90, Shockwave => 80, Ashura => 120,
        // N3 M4b (Regabond 2026-12-30): monster physical specials are a share of the monster's own attack. Choco Pellets,
        // Spin Punch, the Grenade's Bomblet, Feral Spin, Heave and Cat Scratch 1.3 attacks, Tail Sweep 1.5 (Cat Scratch
        // and Tail Sweep were PA x 1..Y, formula 55; tools/monster_n3.py moves them to formula 49).
        266 or 272 or 225 or 321 or 331 or 281 => 130,
        336 => 150,
        _ => 0
    };


    /// <summary>The acting unit (the boost step's attacker pointer), or null.</summary>
    public static byte* Attacker => _attacker != null ? *_attacker : null;

    /// <summary>N3 M4 (Regabond 2026-12-30): the monster-only MA skills (formula 78), in percent of the natural power: the
    /// result becomes MA x 5.5 x this / 100 (DamageCore.MonsterSkill). 0 = not one.</summary>
    public static int MonsterMagicPercent(ushort id) => id switch
    {
        276 or 278 or 279 or 291 or 292 or 293 or 294 or 308 or 315 or 322 => 100, // Bomblet, Flame Attack, Spark, the Animas, Featherbomb, Leaf Rain, Earthsplitter
        267 or 324 or 334 or 337 or 338 or 339 or 342 or 343 or 344 => 135,      // MR2 (Regabond 2027-01-02): 150 -> 135. Choco Meteor, Breathe Fire, Gigaflare, the breaths, Tri-Thunder, Tri-Flame, Dark Whisper (was formula 94)
        // monster heals (formulas 76 and 84, not in the core: no x0.65). Healing pass target 1.5-2 hits: MA x 5.5 x 1.05;
        // Magick Nymph's MP a quarter of that, like Chakra's MP
        269 or 318 => 105, // Choco Cure, Life Nymph
        319 => 26,         // Magick Nymph (MP)
        _ => 0
    };

    /// <summary>Formula 50 for Pummel: one run of the game's formula per blow, each with its own hit roll.</summary>
    private static void OnPummel()
    {
        if (*(ushort*)(_b + AbilityRva) != Pummel || _hook == null) { _f50!.OriginalFunction(); return; }
        int blows = PummelMin + ((_rand!() & 0x7FFF) * (PummelMax - PummelMin + 1) >> 15);
        int total = 0, landed = 0; var marks = BattleLog.On ? new System.Text.StringBuilder() : null;
        for (int i = 0; i < blows; i++)
        {
            _f50!.OriginalFunction();
            byte* r = *_result;
            if (r == null) return;
            bool hit = r[0] != 0 && *(short*)(r + 6) > 0;
            if (hit) { total += *(short*)(r + 6); landed++; fixed (byte* d = Landed) Buffer.MemoryCopy(r, d, ResultBytes, ResultBytes); }
            marks?.Append(hit ? $" {*(short*)(r + 6)}" : " miss");
        }
        byte* res = *_result;
        if (landed > 0 && res != null)
        {
            fixed (byte* d = Landed) Buffer.MemoryCopy(d, res, ResultBytes, ResultBytes);
            *(short*)(res + 6) = (short)Math.Min(total, short.MaxValue);
        }
        if (marks != null && (_simulating == null || *_simulating == 0))
            BattleLog.Write($"pummel: {blows} blows, each rolls to hit:{marks} -> {landed} landed, damage {total} (before the core's x0.65)");
    }

    private static void OnChakra()
    {
        _chakra!.OriginalFunction();
        try { byte* r = *_chakraResult; if (r != null) *(short*)(r + 0xC) = (short)(*(short*)(r + 8) / 4); } catch { }
    }

    private static void OnBoost()
    {
        try
        {
            byte f = *(byte*)(_b + FormulaRva);
            byte* a = *_attacker;
            if (a != null && Active(f))
            {
                int xa = WeaponHooks.FistXa(a); // a monster's natural weapon for its own skills (N3 M4b)
                if (f == 49) { *(short*)(_b + XaRva) = (short)Math.Max(1, xa * Percent49(*(ushort*)(_b + AbilityRva)) / 100); *(short*)(_b + YaRva) = CycloneB; }
                else { *(short*)(_b + XaRva) = (short)xa; *(short*)(_b + YaRva) = 0; *(byte*)(_b + XRva) = PummelX; }
            }
        }
        catch { }
        _hook!.OriginalFunction();
    }
}
