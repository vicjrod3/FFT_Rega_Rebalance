using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// The one damage core (Regabond's go, 2026-12-28; research/build_plan_core.md step 2):
/// result = 0.65 x Stat x Power x Spread, rounded.
/// <list type="bullet">
/// <item>Stat x Power is the game's own XA x YA. WeaponHooks sets the family stat as XA (PA; MA for staves and poles;
/// (PA+MA)/2 for books, instruments and cloths; PA x (Brave+130)/200 for knight swords, katanas, fell swords and fists;
/// 5 + 0.15 x level for guns and crossbows), YA stays the weapon's power (spells: their Y). Every later step of the
/// game still runs: Doublehand, Attack Boost, Martial Arts, Protect/Shell, zodiac, critical hits, elements.</item>
/// <item>Here, in the result finish step (0x30A11C, before the game's difficulty scale and its 999 clamp), the HP
/// damage (+6) and HP healing (+8) of the scaled formulas are multiplied by 0.65 x spread.</item>
/// <item>The spread is 90-110% (flails and bags 60-140%), drawn with the game's own battle random number
/// (Battle_Rand15, 0x30D088). While the game simulates (the forecast and the AI's practice turns) that routine returns
/// the middle of its range, so the forecast and the AI see exactly the average: 0.65 x XA x YA.</item>
/// <item>Scaled formulas: the weapon ones (1, 2, 3, 5, 6, 7), damage magic (8) and healing magic (12), whose powers
/// were set for this core (tools/core_step2_spells.py). Percentage, fixed, status and the other ability formulas are
/// left alone (a later pass).</item>
/// <item>Two callers besides the action resolve run the finish step: the reaction executor (0x3095E4: fixed results
/// such as Damage Split, never scaled here) and the drain step (0x3062F0), which finishes the result itself, copies the
/// drained HP to the caster and is then finished again by the resolve. The drain's own call is scaled and the
/// resolve's second call for the same result is skipped, so the caster gets exactly what the target lost.</item>
/// </list>
/// Runs once per resolved target, no per-frame work.
/// </summary>
internal sealed unsafe class DamageCore
{
    /// <summary>On by default; Tests\oldcore.txt turns the whole core off (old formulas) for an A/B check.</summary>
    public static bool On = true;
    public const int ScalePercent = 65, SpreadLo = 90, SpreadHi = 110, WideLo = 60, WideHi = 140;
    private const byte TypeFlail = 9, TypeBag = 0x11;
    /// <summary>Step 3 (2.35.0) rod cantrip (Regabond, 2026-12-28): the rods that cast a damage spell (Thunder, Flame, Ice,
    /// Wizard's Rod) hit for a flat 1, and their cast (always the tier-1 spell) uses power CantripY instead of the
    /// spell's own 9. The cast is recognised as damage magic (formula 8) while the action's weapon is one of these rods
    /// (a plain spell clears the weapon word). Rods without a damage spell (Rod, Poison Rod, Dragon Rod, Rod of Faith)
    /// keep the normal hit.</summary>
    public const int CantripY = 8, TierOneY = 9;
    private static readonly HashSet<ushort> CantripRods = new() { 52, 53, 54, 55, 56, 58 }; // 2.37.0: + Poison Rod (Poison), Rod of Faith (Faith)

    private static readonly bool[] Scaled = Make(1, 2, 3, 5, 6, 7, 8, 12, 31, 32, 35, 36, 45, 46, 47, 48, 49, 55, 66, 78, 99, 100, 103, 104, 105); // 99 = Throw (PA x WP since 2.39.1, ThrowAim); 32 = Draw Out (MA x Y, no Faith; 2.40.x, tools/draw_out.py); 35 = Murasame (heal, MA x Y, no Faith); 36 = Geomancy (GeomancyCore); 45-48, 103 = Holy Sword, Dark Sword, Crushing Blow; 78 = MA x Y (Cloud, breaths) - tools/unique_core.py; 2.40.x formula map (research/formula_map.md): 31 Nether Iaido, 49 the monster users too, 55 Rush / Throw Stone / Cat Scratch / Tail Sweep, 66 constructs, 100 Jump
    private static readonly bool[] WeaponFormula = Make(1, 2, 3, 5, 6, 7);
    private static bool[] Make(params int[] ids) { var a = new bool[256]; foreach (int i in ids) a[i] = true; return a; }

    private const string FinishSig = "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 50 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 48 " +
                                     "48 8B 3D ?? ?? ?? ?? 33 DB 8B C3 F6 47 61 20 8D 73 01";
    private const string RandSig = "83 3D ?? ?? ?? ?? 00 74 06 B8 00 40 00 00 C3 8B 0D";
    private const string DrainSig = "48 83 EC 28 48 8B 05 ?? ?? ?? ?? 33 C9 F6 40 61 10 74 40 E8";
    private const string ReactSig = "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 48 0F BF 0D ?? ?? ?? ?? B8 B8 01 00 00 40 B7 01 66 3B C8";

    [Function(CallingConventions.Microsoft)] public delegate int FinishFn(byte runHook, nint a2, nint a3, nint a4);
    [Function(CallingConventions.Microsoft)] public delegate ushort RandFn();
    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate int IntFn();

    private IHook<FinishFn>? _finish; private FinishFn? _finishFn;
    private IHook<VoidFn>? _drain; private VoidFn? _drainFn;
    private IHook<IntFn>? _react; private IntFn? _reactFn;
    private RandFn? _rand;
    private short** _block;      // the action's result block (0x186AF70): +6 HP damage, +8 HP healing
    private byte* _formula;      // the formula id of the action being resolved (0x7B0788)
    private int* _simulating;    // non-zero during the forecast and the AI's practice turns (0x186AF80)
    private int _inDrain, _inReaction;
    private bool _skipOnce; private byte _skipFormula; private int _skipSum;

    /// <summary>2.40.x (Regabond 2026-12-30): Dark Knight abilities hit harder against low Brave. HP and MP damage
    /// x clamp(1 + (70 - target's battle Brave) / 100, 0.8, 1.4): Brave 70 = x1.0, 50 = x1.2, 30 or less = x1.4,
    /// 90 or more = x0.8 (research/dark_knight_brave.md). Applied in the same finish step as the core, before the game's
    /// 999 clamp; the forecast runs it too, so the preview shows the scaled number. Drain results (Sanguine Sword) are
    /// scaled once, in the drain's own finish, so the caster gets what the target lost.</summary>
    public const int DkPivotBrave = 70, DkMinPercent = 80, DkMaxPercent = 140;
    private const ushort UnholySacrifice = 357; private const int UnholyPercent = 50;
    private static readonly HashSet<ushort> DarkKnightAbilities = new() { 45, 184, 219, 220, 357 }; // Sanguine Sword, Infernal Strike, Crushing Blow, Abyssal Blade, Unholy Sacrifice
    private ushort* _ability;    // the ability the formula runs for (0x7B0778)
    private byte* _y;            // the formula's Y (0x7B079E)
    private byte** _target;      // the target unit (0x186AF68, the slot before the result block pointer)
    private bool _dkSkip; private int _dkSum;
    public static int DarkKnightPercent(int brave) => Math.Clamp(100 + DkPivotBrave - brave, DkMinPercent, DkMaxPercent);

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        if (!On) { log("damage core OFF (Tests\\oldcore.txt): the old formulas apply.", true); return; }
        nint f = exe.Find(FinishSig), r = exe.Find(RandSig), d = exe.Find(DrainSig), x = exe.Find(ReactSig);
        if (f == 0 || r == 0 || d == 0 || x == 0)
        { On = false; log("damage core: battle code not found - the old formulas apply.", true); return; }
        // the block pointer (mov rdx, [rip+]) and the formula byte (mov al, [rip+]) as the finish step reads them
        if (exe.ByteAt(f + 0x127) != 0x48 || exe.ByteAt(f + 0x128) != 0x8B || exe.ByteAt(f + 0x129) != 0x15 ||
            exe.ByteAt(f + 0x184) != 0x8A || exe.ByteAt(f + 0x185) != 0x05)
        { On = false; log("damage core: finish step doesn't match - the old formulas apply.", true); return; }
        var c = new DamageCore
        {
            _block = (short**)(f + 0x12E + exe.Int32At(f + 0x12A)),
            _formula = (byte*)(f + 0x18A + exe.Int32At(f + 0x186)),
            _simulating = (int*)(r + 7 + exe.Int32At(r + 2)),
            _ability = (ushort*)(baseAddress + 0x7B0778),
            _y = (byte*)(baseAddress + 0x7B079E),
        };
        c._target = (byte**)c._block - 1;
        c._rand = hooks.CreateWrapper<RandFn>((long)r, out _);
        c._finish = hooks.CreateHook<FinishFn>(c._finishFn = c.OnFinish, (long)f).Activate();
        c._drain = hooks.CreateHook<VoidFn>(c._drainFn = c.OnDrain, (long)d).Activate();
        c._react = hooks.CreateHook<IntFn>(c._reactFn = c.OnReact, (long)x).Activate();
        keep.Add(c);
        log($"damage core: weapon and magic results x0.{ScalePercent} x spread {SpreadLo}-{SpreadHi}% (flails, bags {WideLo}-{WideHi}%) " +
            $"(finish hook at 0x{f - baseAddress:X}).", false);
    }

    private void OnDrain()
    {
        _inDrain++;
        try { _drain!.OriginalFunction(); }
        finally { _inDrain--; }
    }

    private int OnReact()
    {
        _inReaction++;
        try { return _react!.OriginalFunction(); }
        finally { _inReaction--; }
    }

    private int OnFinish(byte runHook, nint a2, nint a3, nint a4)
    {
        try { if (_inReaction == 0) Scale(); } catch { }
        try { if (_inReaction == 0 && *_formula is 76 or 84) MonsterHeal(); } catch { }
        try { Defend(); } catch { }
        return _finish!.OriginalFunction(runHook, a2, a3, a4);
    }

    private void Scale()
    {
        byte f = *_formula;
        short* blk = *_block;
        // 2.40.x: a Dark Knight ability whose formula is in the core gets the Brave multiplier and then the core too
        int dk = blk != null ? DarkKnight(blk) : 0;
        if (dk == 1 || (dk == 2 && !Scaled[f])) return;
        bool monk = blk != null && MonkArts.Active(f); // 2.40.x Cyclone and Pummel scale like a punch
        if (blk == null || !(Scaled[f] || monk)) { _skipOnce = false; return; }
        int dmg = blk[3], heal = blk[4];
        if (_skipOnce && _inDrain == 0)
        {
            _skipOnce = false;
            if (f == _skipFormula && dmg + heal == _skipSum) return; // the resolve's second finish of a drained result
        }
        if (dmg <= 0 && heal <= 0) return;
        if (f == 78 && dmg > 0) dmg = MonsterSkill(dmg);
        ushort weapon = WeaponHooks.WeaponIdNow();
        if (dmg > 0) dmg = GearDamage(f, weapon, dmg);
        bool cantripRod = CantripRods.Contains(weapon);
        if (cantripRod && WeaponFormula[f] && dmg > 0)
        {
            blk[3] = 1;
            if (_inDrain > 0) { _skipOnce = true; _skipFormula = f; _skipSum = 1 + heal; }
            if (BattleLog.On && *_simulating == 0) BattleLog.Write($"core: rod {weapon} hit {dmg} -> 1 (cantrip rod)");
            return;
        }
        bool cantrip = cantripRod && f == 8;
        bool wide = WeaponFormula[f] && WeaponHooks.WeaponTypeNow() is TypeFlail or TypeBag;
        int lo = wide ? WideLo : SpreadLo, hi = wide ? WideHi : SpreadHi;
        int roll = _rand!() & 0x7FFF;
        long num = (long)ScalePercent * (lo * 32768L + (hi - lo) * (long)roll);   // x 1/(100 x 100 x 32768)
        long Den = 100L * 100 * 32768;
        if (cantrip) { num *= CantripY; Den *= TierOneY; }
        int nd = dmg > 0 ? (int)Math.Max(1, (dmg * num + Den / 2) / Den) : dmg;
        nd = HeavenNether.Scale(nd); // 2.40.x Heaven's / Nether lines: x units / tiles of the area
        if (nd > 0 && *_ability == UnholySacrifice) nd = Math.Max(1, nd * UnholyPercent / 100); // Regabond 2026-12-30 (F1): halved
        int nh = heal > 0 ? (int)Math.Max(1, (heal * num + Den / 2) / Den) : heal;
        blk[3] = (short)nd; blk[4] = (short)nh;
        if (_inDrain > 0) { _skipOnce = true; _skipFormula = f; _skipSum = nd + nh; }
        if (dk == 2 && _inDrain > 0) _dkSum = blk[3] + blk[5]; // the resolve's second finish sees the core's number
        if (BattleLog.On && *_simulating == 0)
            BattleLog.Write($"core: formula {f}{(wide ? " (wide spread)" : "")}{(cantrip ? $" (rod {weapon} cantrip, power {CantripY})" : "")}: {(dmg > 0 ? $"damage {dmg} -> {nd}" : "")}" +
                            $"{(heal > 0 ? $" healing {heal} -> {nh}" : "")} (x0.{ScalePercent} x {(lo * 32768L + (hi - lo) * (long)roll) / 32768.0:0.#}%)");
    }

    /// <summary>Bland list (Regabond 2026-12-31): Gae Bolg raises its holder's Jump (formula 100) by half; the Dragon Whisker
    /// doubles its weapon hits on dragons and hydras (jobs 136-141); the Silver Bow doubles its hits on undead targets
    /// (status byte +0x61 bit 0x10). Applied to the game's result, before the core's scale.</summary>
    private int GearDamage(byte f, ushort weapon, int dmg)
    {
        byte* a = MonkArts.Attacker, t = *_target;
        int pct = 100;
        if (f == 100 && a != null && (*(ushort*)(a + 0x20) == GaeBolg || *(ushort*)(a + 0x24) == GaeBolg)) pct = 150;
        else if (WeaponFormula[f] && t != null && weapon == DragonWhisker && t[3] >= 136 && t[3] <= 141) pct = 200;
        else if (WeaponFormula[f] && t != null && weapon == SilverBow && (t[0x61] & 0x10) != 0) pct = 200;
        if (pct == 100) return dmg;
        int nd = Math.Max(1, dmg * pct / 100);
        if (BattleLog.On && *_simulating == 0) BattleLog.Write($"gear: weapon {weapon} formula {f} x{pct}%: {dmg} -> {nd}");
        return nd;
    }
    private const ushort GaeBolg = 276, DragonWhisker = 105, SilverBow = 84;

    /// <summary>N3 M4 (Regabond 2026-12-30): a monster's own MA skill (formula 78, MA x Y) uses its natural power: the game's
    /// result (element, zodiac, Shell already in it) is rescaled from Y to 5.5 x the skill's multiple, before the core's
    /// x0.65. Players and the skills a player job shares are untouched.</summary>
    private int MonsterSkill(int dmg)
    {
        ushort id = *_ability;
        int pct = MonkArts.MonsterMagicPercent(id);
        byte* a = MonkArts.Attacker;
        int y = _y != null ? *_y : 0;
        if (pct == 0 || a == null || (a[6] & 0x20) == 0 || y <= 0) return dmg;
        int nd = (int)Math.Max(1, ((long)dmg * WeaponHooks.MonsterFistPower10 * pct + 500L * y) / (1000L * y));
        if (BattleLog.On && *_simulating == 0) BattleLog.Write($"monster skill {id}: MA x {y} -> MA x {WeaponHooks.MonsterFistPower10 * pct / 1000.0:0.##}: {dmg} -> {nd} (before the core)");
        return nd;
    }

    /// <summary>N3 (Regabond 2026-12-30): monster heals use the natural power too. Choco Cure and Life Nymph (formula 76, HP)
    /// and Magick Nymph (formula 84, MP) are rescaled from MA x Y to MA x 5.5 x their percent (MonkArts.MonsterMagicPercent).
    /// Not in the core (no x0.65, no spread), like the game's own heals of these formulas.</summary>
    private void MonsterHeal()
    {
        short* blk = *_block;
        if (blk == null) return;
        ushort id = *_ability;
        int pct = MonkArts.MonsterMagicPercent(id);
        byte* a = MonkArts.Attacker;
        int y = _y != null ? *_y : 0;
        if (pct == 0 || a == null || (a[6] & 0x20) == 0 || y <= 0) return;
        int field = *_formula == 84 ? 6 : 4; // +0xC MP healing, +8 HP healing
        int old = blk[field];
        if (old <= 0) return;
        int nv = (int)Math.Max(1, ((long)old * WeaponHooks.MonsterFistPower10 * pct + 500L * y) / (1000L * y));
        blk[field] = (short)Math.Min(nv, short.MaxValue);
        if (BattleLog.On && *_simulating == 0) BattleLog.Write($"monster heal {id}: MA x {y} -> MA x {WeaponHooks.MonsterFistPower10 * pct / 1000.0:0.##}: {old} -> {nv}{(field == 6 ? " MP" : " HP")}");
    }

    /// <summary>2.41.x E2 (Regabond 2026-12-30): a target in Evasive Stance (Evading, +0x61 0x02) takes 25% less HP damage,
    /// after the core and for every formula (reactions too). The forecast runs it as well. A drained result is cut once,
    /// in the drain's own finish; the resolve's second finish of it is left alone (and the core's skip record follows the
    /// cut number).</summary>
    private bool _defSkip; private int _defSum;
    private void Defend()
    {
        short* blk = *_block; byte* t = *_target;
        if (blk == null || !SquireGuard.DefendOn || !ReactionHooks.IsUnit(t) || (t[0x61] & 0x02) == 0) return;
        int dmg = blk[3];
        if (_defSkip && _inDrain == 0) { _defSkip = false; if (dmg == _defSum) return; }
        if (dmg <= 0) return;
        int nd = Math.Max(1, (dmg * SquireGuard.DefendPercent + 50) / 100);
        blk[3] = (short)nd;
        if (_inDrain > 0) { _defSkip = true; _defSum = nd; _skipSum += nd - dmg; _dkSum += nd - dmg; }
        if (BattleLog.On && *_simulating == 0) BattleLog.Write($"defend: {BattleLog.Unit(t)} in Evasive Stance, damage {dmg} -> {nd}");
    }

    /// <summary>0 = not a Dark Knight ability, 1 = handled (nothing more to do), 2 = Brave multiplier applied.</summary>
    private int DarkKnight(short* blk)
    {
        if (!DarkKnightAbilities.Contains(*_ability) || ReactionHooks.AutoPtr == null || *ReactionHooks.AutoPtr != 0) return 0; // not in the AI-practice battle
        int dmg = blk[3], mp = blk[5];
        if (_dkSkip && _inDrain == 0) { _dkSkip = false; if (dmg + mp == _dkSum) return 1; }
        if (dmg <= 0 && mp <= 0) return 1;
        byte* t = *_target;
        if (t == null) return 0;
        int brave = t[0x2B], pct = DarkKnightPercent(brave);
        int nd = dmg > 0 ? Math.Max(1, (dmg * pct + 50) / 100) : dmg, nm = mp > 0 ? Math.Max(1, (mp * pct + 50) / 100) : mp;
        blk[3] = (short)nd; blk[5] = (short)nm;
        if (_inDrain > 0) { _dkSkip = true; _dkSum = nd + nm; }
        if (BattleLog.On && *_simulating == 0)
            BattleLog.Write($"dark knight: ability {*_ability} vs Brave {brave} x{pct}%: {(dmg > 0 ? $"HP {dmg} -> {nd} " : "")}{(mp > 0 ? $"MP {mp} -> {nm}" : "")}");
        return 2;
    }
}
