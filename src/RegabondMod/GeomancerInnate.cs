using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.12.0 Geomancer innate (Regabond; research/geomancer_innate.md): when a Geomancer lands a plain weapon attack, it
/// also casts the Geomancy of the tile it stands on at the unit it hit. Uses the game's own Nature's Wrath counter:
/// the reaction runner (0x282E38) turns a queued 0x1B5 into "ability = table[surface of the reactor's tile]" and aims
/// it at the unit in the counter-target index (0x186AFF4, read by 0x283280). After a real hit (the auto/preview flag
/// is 0) by a Geomancer with ability 0, the Geomancer gets 0x1B5 queued and, while the runner handles it, the target
/// index points at the unit it hit. Only with Generic innates On; any error turns it off for the session.
/// 2.23.4 (Regabond: an axe swing hit two foes, Nature's Wrath answered only one): every unit the swing hits is kept;
/// after each cast the Geomancy is queued again for the next one.
/// 2.27.3 (Regabond): rock (Tremor) Protect and wood (Wind Slash) Shell until the next turn, water (Torrent) +25 CT.
/// 2.27.1 (Regabond): HP and MP on the two most common grounds (Tanglevine Potion, Sinkhole Ether), Protect/Shell moved
/// down (Wind Slash, Torrent), cures on Contortion, CT on Tremor.
/// 2.27.0 direct-cast bonus (Regabond; research/geomancy_two_modes.md): when a Geomancer casts Geomancy itself (not the
/// on-hit cast, not Nature's Wrath, not another job's secondary), it also gets a bonus by the spell it cast. Heals,
/// cures and buffs are the game's own actions queued on the Geomancer through the same Nature's Wrath route (the
/// action builder 0x283280 gets the bonus ability in place of the tile's Geomancy, aimed at the caster), so the game's
/// animation and numbers show and no item is used. Protect/Shell from common ground last until the caster's next turn
/// (counter set to the ticks until then); a status that didn't land is set directly. Wood adds 25 CT at once.
/// </summary>
internal static unsafe class GeomancerInnate
{
    private const string DispatchSig = "48 83 EC 28 80 3D ?? ?? ?? ?? 07 0F 84 ?? ?? ?? ?? E8 ?? ?? ?? ?? 85 C0 0F 85 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 8A 81 94 00 00 00";
    private const string RunnerSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 56 41 57 48 83 EC 20 44 8B 15 ?? ?? ?? ?? 4C 8B F1 41 83 FA FF";
    private const string CounterSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 48 63 1D ?? ?? ?? ?? 48 8D B9 A0 01 00 00";
    // 2.30.0 (skeewirt's fft-tic-reference, CC BY 4.0: Battle_ApplyCasterResult, BTurn_OnTurnStartStatus, ActionResult)
    private const string CasterSig = "40 53 48 83 EC 20 48 63 D9 48 8D 0D ?? ?? ?? ?? 48 8B C3 48 C1 E0 09 48 8D 14 08";
    private const string TurnStartSig = "48 89 5C 24 08 57 48 83 EC 20 48 8D 9A BE 01 00 00 48 8B FA 48 8B CB E8";
    public const int GeomancerJob = 86, NatureWrath = 0x1B5, Queued = 0x1CE, Action = 0x1A0;
    public static bool On;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate int RunnerFn(nint outId);
    [Function(CallingConventions.Microsoft)] public delegate int BuildFn(nint unit, int kind, int id, int flag);
    private static IHook<BuildFn>? _build; private static BuildFn? _buildFn; private static int _overrideNow;
    private static IHook<VoidFn>? _dispatch; private static IHook<RunnerFn>? _runner;
    private static VoidFn? _dispatchFn; private static RunnerFn? _runnerFn;
    private static int* _target;
    private static readonly List<int> _victims = new(); private static readonly List<int> _abilities = new();
    private static int _attacker = -1;
    private static int _victim => _victims.Count > 0 ? _victims[0] : -1; private static long _at; private static bool _set, _off;
    private static Action<string, bool>? _log;

    // 2.29.5 test switches (Tests\*.txt, set in Mod.cs; logging only, removed after the run):
    // geohalf - a Geomancer at full HP/MP drops to half just before its bonus, so the heal shows;
    // geounlearned - Tanglevine (128) counts as unlearned for the on-hit rule; genderdump - one log of every battle
    // unit's job, gender and equip-mask bytes next to its job table row (the women-only gear check).
    public static bool TestHalf, TestUnlearned, GenderDump;
    private static bool _genderDumped; private static nint _base;
    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        _log = log; _base = baseAddress;
        if (!On) return;
        nint d = exe.Find(DispatchSig), r = exe.Find(RunnerSig), c = exe.Find(CounterSig);
        if (d == 0 || r == 0 || c == 0 || ReactionHooks.Units == null || ReactionHooks.DefenderPtr == null || ReactionHooks.ActionAbility == null
            || WeaponHooks.AttackerGlobal == null || ReactionHooks.AutoPtr == null || ReactionHooks.InReactionPtr == null)
        { log("Geomancer innate: game code not found - off.", true); return; }
        _target = (int*)(c + 0x1B + exe.Int32At(c + 0x17));
        // 2.28.4: the runner's Nature's Wrath case (runner + 0x298) reads the tile's surface and the surface -> Geomancy
        // table; the same reads tell which Geomancy an on-hit cast would be, to require it learned (Regabond).
        nint k = r + 0x298;
        if (exe.ByteAt(k) == 0x0F && exe.ByteAt(k + 3) == 0x50 && exe.ByteAt(k + 0xB) == 0x0F && exe.ByteAt(k + 0x27) == 0x0F && exe.ByteAt(k + 0x35) == 0x44)
        {
            _mapWidth = (byte*)(k + 0x12 + exe.Int32At(k + 0xE));
            _tiles = (byte*)(baseAddress + exe.Int32At(k + 0x2B));
            _surfaceGeo = (byte*)(baseAddress + exe.Int32At(k + 0x3A));
        }
        else log("Geomancer innate: tile reads not found - on-hit casts don't need the spell learned.", true);
        _dispatch = hooks.CreateHook<VoidFn>(_dispatchFn = OnDispatch, (long)d).Activate();
        _runner = hooks.CreateHook<RunnerFn>(_runnerFn = OnRunner, (long)r).Activate();
        _build = hooks.CreateHook<BuildFn>(_buildFn = OnBuild, (long)c).Activate();
        keep.Add(_dispatch); keep.Add(_runner); keep.Add(_build);
        InstallCasterPath(exe, hooks, baseAddress, log, keep);
        log($"Geomancer innate: a weapon hit also casts the tile's Geomancy (hooks at 0x{d - baseAddress:X}, 0x{r - baseAddress:X}).", false);
    }

    private static byte* Unit(int i) => ReactionHooks.Units + i * 0x200;
    private static byte* _mapWidth, _tiles, _surfaceGeo;
    private const int ULearned = 0xA2, GeoSlot = 12; // 3 learned bytes per job slot (as roster +0x32); Geomancer slot 12
    /// <summary>The Geomancy (126-137) the unit's tile gives, or 0.</summary>
    private static int TileGeomancy(byte* u)
    {
        if (_mapWidth == null) return 0;
        int idx = u[0x50] * *_mapWidth + ((u[0x51] >> 7) << 8) + u[0x4F];
        int surface = _tiles[idx * 8] & 0x3F;
        return _surfaceGeo[surface];
    }
    /// <summary>2.28.4 (Regabond: "Require it learned"): the Geomancer knows that Geomancy (bit = ability - 126).</summary>
    private static bool Knows(byte* u, int ability)
    {
        int b = ability - 126;
        if (b < 0 || b > 15) return true;
        if (TestUnlearned && ability == 128) return false;
        return (u[ULearned + 3 * GeoSlot + (b >> 3)] & (0x80 >> (b & 7))) != 0;
    }

    // 2.27.0: while a bonus entry runs, the tile's Geomancy (kind 0x11, ability id) becomes the bonus ability.
    private static int OnBuild(nint unit, int kind, int id, int flag)
    {
        int o = _overrideNow;
        // 2.29.1 (2.29.0 self-test: the follow-up ran as Tremor, not Protect): the unit compare never matched, so the
        // override is keyed on the window alone (_overrideNow is only set around our own runner call) and logged.
        if (o != 0 && BattleLog.On) BattleLog.Write($"geomancy bonus: builder unit 0x{unit:X} kind {kind:X} id {id} (caster 0x{(nint)Unit(_attacker):X}) -> {o}");
        if (o != 0 && kind == 0x11 && _attacker >= 0)
        {
            _overrideNow = 0; id = o;
            // 2.29.6 (2.29.5 run: the Potion follow-up said "no effect" with the caster at half HP): item abilities
            // 368..381 are items 0xF0..0xFD; set the used-item byte the item formulas read.
            if (o is >= Potion and <= 381)
            {
                bool ok = PotionHooks.SetItem(0xF0 + o - Potion);
                if (BattleLog.On) BattleLog.Write($"geomancy bonus: used-item byte -> 0x{0xF0 + o - Potion:X}{(ok ? "" : " (potion hooks off - not set)")}");
            }
            // 2.28.4: the bonus aims at the caster itself (the runner had a stand-in target, see OnRunner).
            int save = *_target; *_target = _attacker;
            try { return _build!.OriginalFunction(unit, kind, id, flag); } finally { *_target = save; }
        }
        return _build!.OriginalFunction(unit, kind, id, flag);
    }

    // ---- 2.27.0 direct-cast bonus ----
    public const int Potion = 368, Ether = 371, Antidote = 374, EyeDrops = 375, EchoHerbs = 376, Remedy = 380;
    public const int RegenSpell = 8, ProtectSpell = 9, ShellSpell = 11, FloatSpell = 38, ReflectSpell = 39, BerserkSpell = 241;
    private const int UCt = 0x41, USpeed = 0x40, UStatus = 0x61, UTimers = 0x66;
    private static int _bonusActor = -1; private static long _bonusAt;
    private sealed class Pending { public int Actor, Byte, Mask, Counter; public string Name = ""; public long At; }
    private static readonly List<Pending> _pending = new();
    private static string AbilityName(int id) => id switch
    {
        126 => "Sinkhole", 127 => "Torrent", 128 => "Tanglevine", 129 => "Contortion", 130 => "Tremor", 131 => "Wind Slash",
        132 => "Will-o'-the-Wisp", 133 => "Quicksand", 134 => "Sandstorm", 135 => "Snowstorm", 136 => "Wind Blast", 137 => "Magma Surge", _ => $"ability {id}",
    };
    private static void Bonus(int actor, int ability)
    {
        if (_bonusActor == actor && Environment.TickCount64 - _bonusAt < 10000) return;  // one bonus per cast (area hits ~3.7 s apart)
        _bonusActor = actor; _bonusAt = Environment.TickCount64;
        byte* a = Unit(actor);
        if (TestHalf)
        {
            ushort* hp = (ushort*)(a + 0x30), mp = (ushort*)(a + 0x34);
            if (*hp == *(ushort*)(a + 0x32) && *hp > 1) *hp = (ushort)(*hp / 2);
            if (*mp == *(ushort*)(a + 0x36) && *mp > 1) *mp = (ushort)(*mp / 2);
            if (BattleLog.On) BattleLog.Write($"geomancy bonus TEST: HP {*hp}/{*(ushort*)(a + 0x32)}, MP {*mp}/{*(ushort*)(a + 0x36)} before the bonus");
        }
        if (_casterBlock != null) { CasterBonus(actor, ability, a); return; }
        var queue = new List<int>(); string what;
        int ticks = Math.Max(1, (100 + Math.Max(1, (int)a[USpeed]) - 1) / Math.Max(1, (int)a[USpeed]));
        bool hpLow = *(ushort*)(a + 0x30) < *(ushort*)(a + 0x32), mpLow = *(ushort*)(a + 0x34) < *(ushort*)(a + 0x36);
        switch (ability)
        {
            // 2.29.4 (Regabond, via the project): no Potion/Ether when that bar is already full (the game would say "no effect")
            case 128: if (hpLow) queue.Add(Potion); what = hpLow ? "Potion" : "Potion (HP full - skipped)"; break;
            case 130: queue.Add(ProtectSpell); Expect(actor, 3, 0x20, "Protect", ticks); what = $"Protect until its next turn ({ticks} ticks)"; break;
            case 131: queue.Add(ShellSpell); Expect(actor, 3, 0x10, "Shell", ticks); what = $"Shell until its next turn ({ticks} ticks)"; break;
            case 129:
                if ((a[UStatus + 3] & 0x80) != 0) queue.Add(Antidote);
                if ((a[UStatus + 1] & 0x20) != 0) queue.Add(EyeDrops);
                if ((a[UStatus + 1] & 0x08) != 0) queue.Add(EchoHerbs);
                what = queue.Count == 0 ? "cures (nothing to cure)" : $"cures ({queue.Count})"; break;
            case 127:
            {
                int ct = a[UCt], nc = Math.Min(255, ct + 25); a[UCt] = (byte)nc;
                what = $"+25 CT ({ct} -> {nc})"; break;
            }
            case 126: if (mpLow) queue.Add(Ether); what = mpLow ? "Ether" : "Ether (MP full - skipped)"; break;
            case 136: queue.Add(FloatSpell); Expect(actor, 2, 0x40, "Float", 0); what = "Float"; break;
            case 134: queue.Add(ReflectSpell); Expect(actor, 4, 0x02, "Reflect", -1); what = "Reflect"; break;
            case 132: queue.Add(RegenSpell); Expect(actor, 3, 0x40, "Regen", -1); what = "Regen"; break;
            case 133:
            {
                bool any = (a[UStatus + 1] & 0xB8) != 0 || (a[UStatus + 2] & 0x82) != 0 || (a[UStatus + 3] & 0x80) != 0 || (a[UStatus + 4] & 0x10) != 0;
                if (any) queue.Add(Remedy);
                what = any ? "Remedy" : "Remedy (nothing to cure)"; break;
            }
            case 135: // 2.27.1: HP and MP together on a rarer ground; 2.29.4: only the half that isn't full
                if (hpLow) queue.Add(Potion); if (mpLow) queue.Add(Ether);
                what = hpLow && mpLow ? "Potion + Ether" : hpLow ? "Potion (MP full)" : mpLow ? "Ether (HP full)" : "Potion + Ether (both full - skipped)"; break;
            case 137: queue.Add(BerserkSpell); Expect(actor, 2, 0x08, "Berserk", 0); what = "Berserk"; break;
            default: return;
        }
        if (BattleLog.On) BattleLog.Write($"geomancy bonus: {BattleLog.Unit(a)} cast {AbilityName(ability)}: {what}");
        if (queue.Count == 0) return;
        if (_attacker >= 0) { if (BattleLog.On) BattleLog.Write("geomancy bonus: another follow-up is pending - bonus dropped"); return; }
        _attacker = actor; _stand = -1; _victims.Clear(); _abilities.Clear();
        foreach (int id in queue) { _victims.Add(actor); _abilities.Add(id); }
        // 2.29.7 (2.29.6 run: the Potion follow-up still said "no effect" at half HP): item follow-ups are checked after
        // the action; whatever didn't happen is applied directly (same amounts as the hybrid items).
        _itemCheck.Clear(); _checkActor = actor; _hp0 = *(ushort*)(a + 0x30); _mp0 = *(ushort*)(a + 0x34);
        foreach (int id in queue) if (id is >= Potion and <= Remedy) _itemCheck.Add(id);
        _at = Environment.TickCount64; _set = false;
        // 2.27.4 (2.27.3 run: every bonus "didn't run in 5 s"): after an ability the game calls the reaction runner only
        // when some unit has a reaction queued, so the word is queued here rather than inside the runner.
        ushort* q = (ushort*)(a + Queued);
        if (*q == 0) { *q = NatureWrath; _set = true; }
        // 2.28.2 (2.28.1 run: still "didn't run in 5 s"): the game calls the runner after an action only when one of the
        // action's targets has a reaction queued, and the caster isn't a target. So the unit just hit carries a marker
        // word; the runner hook clears it before the game reads it, and the caster's queued bonus runs instead.
        byte* dv = *ReactionHooks.DefenderPtr;
        if (ReactionHooks.IsUnit(dv) && dv != a)
        {
            long off = dv - ReactionHooks.Units;
            ushort* m = (ushort*)(dv + Queued);
            if (off >= 0 && off % 0x200 == 0 && off / 0x200 <= 20 && *m == 0) { *m = NatureWrath; _marker = (int)(off / 0x200); }
        }
    }
    // ---- 2.30.0: the bonus rides the caster's own result block ----
    // The game applies g_CasterResultBlock to the acting unit at the end of every action (Battle_ApplyCasterResult,
    // called by BattleAct_EndStep) and then shows the caster's result labels, so HP/MP heals, CT and statuses land with
    // the game's own numbers, tint and icons, and no follow-up action runs. Protect/Shell from common ground are taken
    // off when the caster's next turn starts, the way the game ends Evading (BTurn_OnTurnStartStatus).
    [Function(CallingConventions.Microsoft)] public delegate int SlotFn(int slot);
    [Function(CallingConventions.Microsoft)] public delegate int TurnStartFn(int ct, nint unit);
    private static IHook<SlotFn>? _casterHook; private static SlotFn? _casterFn;
    private static IHook<TurnStartFn>? _turnHook; private static TurnStartFn? _turnFn;
    private static byte* _casterBlock;
    private sealed class Gift { public int Actor = -1, Hp, Mp, Ct; public readonly byte[] Add = new byte[5], Remove = new byte[5]; public long At; }
    private static Gift? _gift;
    private sealed class UntilTurn { public int Actor, Byte, Mask; public string Name = ""; public long FiredAt; }
    private static readonly List<UntilTurn> _untilTurn = new();
    private const int RStatusAdd = 0x1D, RStatusRemove = 0x22, RKind = 0x27, UResult = 0x1BE;

    private static void InstallCasterPath(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint c = exe.Find(CasterSig), t = exe.Find(TurnStartSig);
        if (c == 0 || t == 0 || exe.ByteAt(c + 0x49) != 0x4C || exe.ByteAt(c + 0x4A) != 0x8D || exe.ByteAt(c + 0x4B) != 0x05)
        { log("Geomancy bonus: caster result code not found - bonus uses the follow-up action.", true); return; }
        _casterBlock = (byte*)(c + 0x50 + exe.Int32At(c + 0x4C));
        _casterHook = hooks.CreateHook<SlotFn>(_casterFn = OnCasterResult, (long)c).Activate();
        _turnHook = hooks.CreateHook<TurnStartFn>(_turnFn = OnTurnStart, (long)t).Activate();
        keep.Add(_casterHook); keep.Add(_turnHook);
        log($"Geomancy bonus: rides the caster's result (0x{c - baseAddress:X}, block 0x{(nint)_casterBlock - baseAddress:X}; turn start 0x{t - baseAddress:X}).", false);
    }

    private static void CasterBonus(int actor, int ability, byte* a)
    {
        ushort hp = *(ushort*)(a + 0x30), mhp = *(ushort*)(a + 0x32), mp = *(ushort*)(a + 0x34), mmp = *(ushort*)(a + 0x36);
        var g = new Gift { Actor = actor, At = Environment.TickCount64 };
        int heal = hp < mhp ? 20 + mhp / 10 : 0, mana = mp < mmp ? 10 + mmp / 10 : 0;   // the hybrid items' amounts
        byte* st = a + UStatus; string what;
        void Cure(int b, int mask) => g.Remove[b] |= (byte)(st[b] & mask);
        void Buff(int b, int mask, string name, bool untilTurn)
        {
            bool had = (st[b] & mask) != 0;
            g.Add[b] |= (byte)mask;
            if (untilTurn && !had) _untilTurn.Add(new UntilTurn { Actor = actor, Byte = b, Mask = mask, Name = name });
        }
        switch (ability)
        {
            case 128: g.Hp = heal; what = heal > 0 ? $"HP +{heal}" : "HP (full - skipped)"; break;
            case 126: g.Mp = mana; what = mana > 0 ? $"MP +{mana}" : "MP (full - skipped)"; break;
            case 135: g.Hp = heal; g.Mp = mana; what = $"HP +{heal}, MP +{mana}"; break;
            case 130: Buff(3, 0x20, "Protect", true); what = "Protect until its next turn"; break;
            case 131: Buff(3, 0x10, "Shell", true); what = "Shell until its next turn"; break;
            case 129: Cure(3, 0x80); Cure(1, 0x20); Cure(1, 0x08); what = "cures (Poison/Blind/Silence)"; break;
            case 133: Cure(1, 0xB8); Cure(2, 0x82); Cure(3, 0x80); Cure(4, 0x10); what = "Remedy"; break;
            case 127: g.Ct = 25; what = "+25 CT"; break;
            case 136: Buff(2, 0x40, "Float", false); what = "Float"; break;
            case 134: Buff(4, 0x02, "Reflect", false); what = "Reflect"; break;
            case 132: Buff(3, 0x40, "Regen", false); what = "Regen"; break;
            case 137: Buff(2, 0x08, "Berserk", false); what = "Berserk"; break;
            default: return;
        }
        bool any = g.Hp > 0 || g.Mp > 0 || g.Ct > 0;
        for (int i = 0; i < 5; i++) any |= g.Add[i] != 0 || g.Remove[i] != 0;
        if (BattleLog.On) BattleLog.Write($"geomancy bonus: {BattleLog.Unit(a)} cast {AbilityName(ability)}: {what}{(any ? "" : " - nothing to do")}");
        _gift = any ? g : null;
    }

    private static int OnCasterResult(int slot)
    {
        var g = _gift;
        if (g != null && g.Actor == slot && !_off)
        {
            _gift = null;
            if (Environment.TickCount64 - g.At < 30000)
            {
                try
                {
                    byte* r = _casterBlock;
                    r[0] = 1; r[2] = 0;
                    if (*(short*)(r + 0x2C) == 0) *(short*)(r + 0x2C) = 100;
                    if (g.Hp > 0) { *(short*)(r + 8) += (short)g.Hp; r[RKind] |= 0x40; }
                    if (g.Mp > 0) { *(short*)(r + 0xC) += (short)g.Mp; r[RKind] |= 0x10; }
                    if (g.Ct > 0 && r[0x15] == 0) { r[0x15] = (byte)(0x80 | g.Ct); r[RKind] |= 0x01; }
                    bool status = false;
                    for (int i = 0; i < 5; i++) { r[RStatusAdd + i] |= g.Add[i]; r[RStatusRemove + i] |= g.Remove[i]; status |= g.Add[i] != 0 || g.Remove[i] != 0; }
                    if (status) r[RKind] |= 0x08;
                    byte* u = Unit(slot);
                    int hp0 = *(ushort*)(u + 0x30), mp0 = *(ushort*)(u + 0x34), ct0 = u[UCt];
                    int res = _casterHook!.OriginalFunction(slot);
                    if (BattleLog.On) BattleLog.Write($"geomancy bonus: {BattleLog.Unit(u)} caster result applied: HP {hp0} -> {*(ushort*)(u + 0x30)}, MP {mp0} -> {*(ushort*)(u + 0x34)}, CT {ct0} -> {u[UCt]}, status {u[UStatus]:X2} {u[UStatus + 1]:X2} {u[UStatus + 2]:X2} {u[UStatus + 3]:X2} {u[UStatus + 4]:X2}");
                    return res;
                }
                catch (Exception e) { Off(e); }
            }
        }
        return _casterHook!.OriginalFunction(slot);
    }

    private static int OnTurnStart(int ct, nint unit)
    {
        int res = _turnHook!.OriginalFunction(ct, unit);
        if (_untilTurn.Count == 0 || _off) return res;
        try
        {
            long now = Environment.TickCount64;
            for (int i = _untilTurn.Count - 1; i >= 0; i--)
            {
                var e = _untilTurn[i];
                if (e.FiredAt != 0 && now - e.FiredAt > 3000) { _untilTurn.RemoveAt(i); continue; }
                byte* u = Unit(e.Actor);
                if ((nint)u != unit) continue;
                if ((u[UStatus + e.Byte] & e.Mask) == 0) { if (e.FiredAt == 0) _untilTurn.RemoveAt(i); continue; }
                // the same pending remove BTurn_OnTurnStartStatus uses for Evading; 2 = the turn starts with it queued
                u[UResult + RStatusRemove + e.Byte] |= (byte)e.Mask;
                if (res == 0) res = 2;
                if (e.FiredAt == 0) { e.FiredAt = now; if (BattleLog.On) BattleLog.Write($"geomancy bonus: {BattleLog.Unit(u)} turn starts - {e.Name} ends"); }
            }
        }
        catch (Exception x) { Off(x); }
        return res;
    }

    private static void DumpGender()
    {
        if (!BattleLog.On) return;
        byte* jobs = (byte*)(_base + 0x785E30);
        for (int i = 0; i <= 20; i++)
        {
            byte* u = Unit(i);
            if (!ReactionHooks.IsUnit(u) || u[1] == 0xFF) continue;
            var sb = new System.Text.StringBuilder();
            for (int o = 0x48; o < 0x60; o++) sb.Append($"{u[o]:X2}{(o % 4 == 3 ? " " : "")}");
            string jr = "";
            if (UiTextProbe.ReadableAt((nint)(jobs + u[3] * 0x31), 0x31)) { var jb = new System.Text.StringBuilder(); for (int o = 0; o < 0x14; o++) jb.Append($"{jobs[u[3] * 0x31 + o]:X2}"); jr = jb.ToString(); }
            BattleLog.Write($"gender dump: unit {i} job {u[3]} gender 0x{u[6]:X2} unit+48..5F {sb} | job row {jr}");
        }
    }
    private static int _marker = -1, _stand = -1; private static long _unknownAt;
    private static void DropMarker()
    {
        if (_marker < 0) return;
        ushort* m = (ushort*)(Unit(_marker) + Queued);
        if (*m == NatureWrath) *m = 0;
        _marker = -1;
    }
    // A status the bonus should leave: checked after the action ran; set directly if it didn't land. Counter: >0 ticks
    // (until next turn), -1 the table's duration (left as the game set it, or 32 when set directly), 0 untimed.
    private static void Expect(int actor, int b, int mask, string name, int counter)
        => _pending.Add(new Pending { Actor = actor, Byte = b, Mask = mask, Name = name, Counter = counter, At = Environment.TickCount64 });
    private static readonly Dictionary<string, int> TimerIndex = new() { ["Regen"] = 1, ["Protect"] = 2, ["Shell"] = 3, ["Reflect"] = 14 };
    private static readonly List<int> _itemCheck = new(); private static int _checkActor = -1, _hp0, _mp0;
    private static void CheckItems()
    {
        if (_itemCheck.Count == 0 || _checkActor < 0 || (_attacker >= 0 && _victims.Count > 0)) return;
        byte* a = Unit(_checkActor);
        var missed = new List<int>();
        foreach (int id in _itemCheck)
        {
            bool done = id switch
            {
                Potion => *(ushort*)(a + 0x30) > _hp0,
                Ether => *(ushort*)(a + 0x34) > _mp0,
                Antidote => (a[UStatus + 3] & 0x80) == 0,
                EyeDrops => (a[UStatus + 1] & 0x20) == 0,
                EchoHerbs => (a[UStatus + 1] & 0x08) == 0,
                Remedy => (a[UStatus + 1] & 0xB8) == 0 && (a[UStatus + 2] & 0x82) == 0 && (a[UStatus + 3] & 0x80) == 0 && (a[UStatus + 4] & 0x10) == 0,
                _ => true,
            };
            if (!done) missed.Add(id);
        }
        int actor = _checkActor; _itemCheck.Clear(); _checkActor = -1;
        if (missed.Count > 0) Apply(actor, missed);
        else if (BattleLog.On) BattleLog.Write($"geomancy bonus: {BattleLog.Unit(a)} item follow-up took effect");
    }
    private static void Settle()
    {
        CheckItems();
        if (_pending.Count == 0 || (_attacker >= 0 && _victims.Count > 0)) return;      // its action hasn't run yet
        foreach (var p in _pending)
        {
            byte* u = Unit(p.Actor);
            bool landed = (u[UStatus + p.Byte] & p.Mask) != 0;
            if (!landed) u[UStatus + p.Byte] |= (byte)p.Mask;
            string t = "";
            if (TimerIndex.TryGetValue(p.Name, out int ti))
            {
                byte* c = u + UTimers + ti;
                if (p.Counter > 0) { t = $", counter {*c} -> {p.Counter}"; *c = (byte)p.Counter; }
                else if (!landed) { *c = 32; t = ", counter 32"; }
                else t = $", counter {*c}";
            }
            if (BattleLog.On) BattleLog.Write($"geomancy bonus: {BattleLog.Unit(u)} {p.Name} {(landed ? "landed" : "missed - set directly")}{t}");
        }
        _pending.Clear();
    }

    // After the game's hit-reaction checks for a landed hit: note a real Geomancer weapon hit.
    private static void OnDispatch()
    {
        _dispatch!.OriginalFunction();
        if (_off) return;
        try
        {
            if (*ReactionHooks.AutoPtr != 0) return;             // a preview / forecast, not the real hit
            if (GenderDump && !_genderDumped) { _genderDumped = true; DumpGender(); }
            Settle();
            int ab = *ReactionHooks.ActionAbility;
            if (*ReactionHooks.InReactionPtr == 0 && ab is >= 126 and <= 137)
            {
                byte* c = *WeaponHooks.AttackerGlobal;
                if (ReactionHooks.IsUnit(c) && c[3] == GeomancerJob && c[1] != 0xFF)
                {
                    long co = c - ReactionHooks.Units;
                    if (co >= 0 && co % 0x200 == 0 && co / 0x200 <= 20) Bonus((int)(co / 0x200), ab);
                }
                return;
            }
            if (*ReactionHooks.InReactionPtr != 0 || ab != 0) return; // plain Attack only, not a counter
            // 2.12.1: the attacker comes from the weapon routine's pointer; the 0x7B0770 byte isn't a unit index.
            byte* a = *WeaponHooks.AttackerGlobal, d = *ReactionHooks.DefenderPtr;
            if (!ReactionHooks.IsUnit(a) || !ReactionHooks.IsUnit(d) || d == a || a[3] != GeomancerJob || a[1] == 0xFF) return;
            long off = a - ReactionHooks.Units;
            if (off < 0 || off % 0x200 != 0 || off / 0x200 > 20) return;   // only units in the battle array
            int actor = (int)(off / 0x200);
            int victim = (int)((d - ReactionHooks.Units) / 0x200);
            int geo = TileGeomancy(a);
            if (geo != 0 && !Knows(a, geo))
            {
                if (BattleLog.On && Environment.TickCount64 - _unknownAt > 2000) BattleLog.Write($"geomancer innate: {BattleLog.Unit(a)} hit, but hasn't learned its tile's Geomancy ({AbilityName(geo)}) - no cast");
                _unknownAt = Environment.TickCount64;
                return;
            }
            if (_attacker >= 0)
            {
                // the same swing's other targets (an axe's area): each gets its own cast
                if (_attacker != actor || _victims.Contains(victim) || Environment.TickCount64 - _at > 2000) return;
                _victims.Add(victim); _abilities.Add(0);
                if (BattleLog.On) BattleLog.Write($"geomancer innate: {BattleLog.Unit(a)} also hit {BattleLog.Unit(d)}; another Geomancy queued");
                return;
            }
            _attacker = actor; _victims.Clear(); _abilities.Clear(); _victims.Add(victim); _abilities.Add(0); _at = Environment.TickCount64; _set = false;
            if (BattleLog.On) BattleLog.Write($"geomancer innate: {BattleLog.Unit(a)} hit {BattleLog.Unit(d)} with a weapon; tile Geomancy queued");
        }
        catch (Exception e) { Off(e); }
    }

    // The reaction runner handles one queued reaction per call (lowest unit index first).
    private static int OnRunner(nint outId)
    {
        if (!_off) { try { Settle(); } catch (Exception e) { Off(e); } }
        if (_attacker < 0 || _off) return _runner!.OriginalFunction(outId);
        ushort* q;
        var held = stackalloc ushort[21];
        try
        {
            if (Environment.TickCount64 - _at > 5000) { Clear(); return _runner!.OriginalFunction(outId); }
            q = (ushort*)(Unit(_attacker) + Queued);
            if (_marker >= 0)
            {
                bool hadMarker = *(ushort*)(Unit(_marker) + Queued) == NatureWrath;
                _stand = _marker;
                DropMarker();
                if (*q == 0) *q = NatureWrath;
                _set = true;
                if (BattleLog.On) BattleLog.Write($"geomancy bonus: runner called ({(hadMarker ? "marker" : "marker gone")}) - the caster's follow-up runs");
            }
            if (!_set) { if (*q != 0) return _runner!.OriginalFunction(outId); *q = NatureWrath; _set = true; }
            else if (*q != NatureWrath)
            {
                // 2.28.1 (2.28.0 run: bonuses detected, none ran): the game clears the queued words when it sets up the
                // action's reactions, so a bonus queued at detection is gone by the runner's call: queue it again here.
                if (*q == 0 && _abilities.Count > 0 && _abilities[0] != 0) *q = NatureWrath;
                else { _attacker = -1; _set = false; return _runner!.OriginalFunction(outId); }
            }
            for (int i = 0; i < _attacker; i++)                  // someone before it reacts first; ours waits
                if (*(ushort*)(Unit(i) + Queued) != 0) { *q = 0; int r0 = _runner!.OriginalFunction(outId); *q = NatureWrath; return r0; }
            for (int i = _attacker + 1; i < 21; i++)             // later ones wait one call, so none runs with our target
            { ushort* o = (ushort*)(Unit(i) + Queued); held[i] = *o; *o = 0; }
        }
        catch (Exception e) { Off(e); return _runner!.OriginalFunction(outId); }
        int save = *_target, r;
        // 2.28.4 (2.28.3 run: the runner was called but skipped the caster): the runner passes over the unit in the
        // counter-target index (the unit being answered), so for the self bonus that index holds the unit just hit
        // while the runner picks the caster, and the builder hook aims the action at the caster.
        bool self = _victim == _attacker && _abilities.Count > 0 && _abilities[0] != 0;
        *_target = self ? (_stand >= 0 && _stand != _attacker ? _stand : (_attacker == 0 ? 1 : 0)) : _victim;
        _overrideNow = _abilities.Count > 0 ? _abilities[0] : 0;
        try { r = _runner!.OriginalFunction(outId); }
        finally
        {
            _overrideNow = 0;
            *_target = save;
            for (int i = _attacker + 1; i < 21; i++) if (held[i] != 0) *(ushort*)(Unit(i) + Queued) = held[i];
        }
        try
        {
            if (*q == 0)
            {
                byte* a = Unit(_attacker);
                bool bonus = _abilities.Count > 0 && _abilities[0] != 0;
                if (BattleLog.On) BattleLog.Write(bonus ? $"geomancy bonus: {BattleLog.Unit(a)} ran its bonus follow-up (the action record is put back afterwards, so it reads the cast again)"
                    : $"geomancer innate: {BattleLog.Unit(a)} casts ability {*(ushort*)(a + Action + 2)} (its tile's Geomancy) at {BattleLog.Unit(Unit(_victim))}");
                _victims.RemoveAt(0); if (_abilities.Count > 0) _abilities.RemoveAt(0);
                // 2.24.1: the next victim's cast is queued on the runner's next call, not here: the game clears the
                // queued reaction words after this one runs (2.24.0 run: the second cast never came).
                if (_victims.Count > 0) { _set = false; _at = Environment.TickCount64; }
                else { _attacker = -1; _set = false; }
            }
        }
        catch (Exception e) { Off(e); }
        return r;
    }

    // 2.28.4: if a bonus's item/spell never ran, its effect is applied directly (no animation or number).
    private static void Fallback() { _itemCheck.Clear(); _checkActor = -1; Apply(_attacker, _abilities); }
    private static void Apply(int actor, List<int> ids)
    {
        byte* a = Unit(actor);
        ushort* hp = (ushort*)(a + 0x30), mhp = (ushort*)(a + 0x32), mp = (ushort*)(a + 0x34), mmp = (ushort*)(a + 0x36);
        foreach (int id in ids)
        {
            string what;
            switch (id)
            {
                case Potion: { int o = *hp; *hp = (ushort)Math.Min(*mhp, o + 20 + *mhp / 10); what = $"HP {o} -> {*hp}"; break; }
                case Ether: { int o = *mp; *mp = (ushort)Math.Min(*mmp, o + 10 + *mmp / 10); what = $"MP {o} -> {*mp}"; break; }
                case Antidote: a[UStatus + 3] &= unchecked((byte)~0x80); what = "Poison cleared"; break;
                case EyeDrops: a[UStatus + 1] &= unchecked((byte)~0x20); what = "Blind cleared"; break;
                case EchoHerbs: a[UStatus + 1] &= unchecked((byte)~0x08); what = "Silence cleared"; break;
                case Remedy: a[UStatus + 1] &= unchecked((byte)~0xB8); a[UStatus + 2] &= unchecked((byte)~0x82); a[UStatus + 3] &= unchecked((byte)~0x80); a[UStatus + 4] &= unchecked((byte)~0x10); what = "ailments cleared"; break;
                default: continue; // statuses: Settle() sets them directly
            }
            if (BattleLog.On) BattleLog.Write($"geomancy bonus: {BattleLog.Unit(a)} fallback, set directly: {what}");
        }
    }
    private static void Clear()
    {
        if (_set && _attacker >= 0) { ushort* q = (ushort*)(Unit(_attacker) + Queued); if (*q == NatureWrath) *q = 0; }
        if (BattleLog.On && _attacker >= 0) BattleLog.Write("geomancer innate: the queued Geomancy didn't run in 5 s - dropped");
        if (_attacker >= 0) { try { Fallback(); } catch { } }
        DropMarker(); _stand = -1;
        _attacker = -1; _set = false; _victims.Clear(); _abilities.Clear();
    }

    private static void Off(Exception e)
    {
        if (_off) return;
        _off = true;
        try { Clear(); } catch { }
        _log?.Invoke($"Geomancer innate: error ({e.GetType().Name}: {e.Message}) - off until restart.", true);
    }
}
