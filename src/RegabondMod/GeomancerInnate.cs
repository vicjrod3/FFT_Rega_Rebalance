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
/// on-hit cast, not Nature's Wrath, not another job's secondary), it also gets a bonus by the spell it cast.
/// 2.30.0: the bonus rides the caster's own result (see below); 2.30.1 removed the old follow-up-action path.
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
    /// <summary>True while the on-hit cast runs (GeomancyCore halves it).</summary>
    public static bool Proc;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate int RunnerFn(nint outId);
    private static IHook<VoidFn>? _dispatch; private static IHook<RunnerFn>? _runner;
    private static VoidFn? _dispatchFn; private static RunnerFn? _runnerFn;
    private static int* _target;
    private static readonly List<int> _victims = new();
    private static int _attacker = -1;
    private static int _victim => _victims.Count > 0 ? _victims[0] : -1; private static long _at; private static bool _set, _off;
    private static Action<string, bool>? _log;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        _log = log;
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
        keep.Add(_dispatch); keep.Add(_runner);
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
        return (u[ULearned + 3 * GeoSlot + (b >> 3)] & (0x80 >> (b & 7))) != 0;
    }

    // ---- 2.27.0 direct-cast bonus ----
    private const int UCt = 0x41, UStatus = 0x61;
    private static int _bonusActor = -1; private static long _bonusAt;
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
        if (_casterBlock != null) CasterBonus(actor, ability, a);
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
    public static SlotFn? ApplyResult; public static nint* TargetPtr, RecordPtr; public static byte* SlotByte;
    private sealed class Gift { public int Actor = -1, Hp, Mp, Ct; public readonly byte[] Add = new byte[5], Remove = new byte[5]; public long At; }
    private static Gift? _gift;
    private sealed class UntilTurn { public int Actor, Byte, Mask; public string Name = ""; public bool Fired; }
    private static readonly List<UntilTurn> _untilTurn = new();
    private const int RStatusAdd = 0x1D, RStatusRemove = 0x22, RKind = 0x27, UResult = 0x1BE;

    private static void InstallCasterPath(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint c = exe.Find(CasterSig), t = exe.Find(TurnStartSig);
        if (c == 0 || t == 0 || exe.ByteAt(c + 0x49) != 0x4C || exe.ByteAt(c + 0x4A) != 0x8D || exe.ByteAt(c + 0x4B) != 0x05)
        { log("Geomancy bonus: caster result code not found - the direct-cast bonus is off.", true); return; }
        _casterBlock = (byte*)(c + 0x50 + exe.Int32At(c + 0x4C));
        _casterHook = hooks.CreateHook<SlotFn>(_casterFn = OnCasterResult, (long)c).Activate();
        // 2.40.x (Encore Step test switch): the caster routine points the game's target/record globals at a unit and then
        // calls the routine that applies that unit's result record (Battle_ApplyResult, call at +0x5A). Encore Step can
        // use the same pair for allies.
        if (exe.ByteAt(c + 0x5A) == 0xE8 && exe.ByteAt(c + 0x1B) == 0x48 && exe.ByteAt(c + 0x2E) == 0x88 && exe.ByteAt(c + 0x3B) == 0x48)
        {
            ApplyResult = hooks.CreateWrapper<SlotFn>((long)(c + 0x5F + exe.Int32At(c + 0x5B)), out _);
            TargetPtr = (nint*)(c + 0x22 + exe.Int32At(c + 0x1E));
            RecordPtr = (nint*)(c + 0x42 + exe.Int32At(c + 0x3E));
            SlotByte = (byte*)(c + 0x34 + exe.Int32At(c + 0x30));
        }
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

    // 2.30.1 (hook audit, research/hook_audit.md): the AI plans by running the turn engine forward on the live units
    // with the simulation flag (0x186AF80) set, and this routine runs in those trials too; they are skipped. An entry
    // that fired is dropped at the next real turn start of another unit (the same unit's turn start may come twice).
    private static int OnTurnStart(int ct, nint unit)
    {
        int res = _turnHook!.OriginalFunction(ct, unit);
        if (_untilTurn.Count == 0 || _off || *ReactionHooks.AutoPtr != 0) return res;
        try
        {
            for (int i = _untilTurn.Count - 1; i >= 0; i--)
            {
                var e = _untilTurn[i];
                byte* u = Unit(e.Actor);
                if ((nint)u != unit) { if (e.Fired) _untilTurn.RemoveAt(i); continue; }
                if ((u[UStatus + e.Byte] & e.Mask) == 0) { _untilTurn.RemoveAt(i); continue; }
                // the same pending remove BTurn_OnTurnStartStatus uses for Evading (remove set plus the result's status
                // kind bit 0x08, as the game writes at 0x30FB6C; 2.30.0 left the kind bit out, so nothing was removed);
                // 2 = the turn starts with it queued
                u[UResult + RStatusRemove + e.Byte] |= (byte)e.Mask;
                u[UResult + RKind] |= 0x08;
                if (res == 0) res = 2;
                if (!e.Fired) { e.Fired = true; if (BattleLog.On) BattleLog.Write($"geomancy bonus: {BattleLog.Unit(u)} turn starts - {e.Name} ends"); }
            }
        }
        catch (Exception x) { Off(x); }
        return res;
    }

    private static long _unknownAt;

    // After the game's hit-reaction checks for a landed hit: note a real Geomancer weapon hit.
    private static void OnDispatch()
    {
        _dispatch!.OriginalFunction();
        if (_off) return;
        try
        {
            if (*ReactionHooks.AutoPtr != 0) return;             // a preview / forecast, not the real hit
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
                _victims.Add(victim);
                if (BattleLog.On) BattleLog.Write($"geomancer innate: {BattleLog.Unit(a)} also hit {BattleLog.Unit(d)}; another Geomancy queued");
                return;
            }
            _attacker = actor; _victims.Clear(); _victims.Add(victim); _at = Environment.TickCount64; _set = false;
            if (BattleLog.On) BattleLog.Write($"geomancer innate: {BattleLog.Unit(a)} hit {BattleLog.Unit(d)} with a weapon; tile Geomancy queued");
        }
        catch (Exception e) { Off(e); }
    }

    // The reaction runner handles one queued reaction per call (lowest unit index first).
    private static int OnRunner(nint outId)
    {
        if (_attacker < 0 || _off) return _runner!.OriginalFunction(outId);
        ushort* q;
        var held = stackalloc ushort[21];
        try
        {
            if (Environment.TickCount64 - _at > 5000) { Clear(); return _runner!.OriginalFunction(outId); }
            q = (ushort*)(Unit(_attacker) + Queued);
            if (!_set) { if (*q != 0) return _runner!.OriginalFunction(outId); *q = NatureWrath; _set = true; }
            else if (*q != NatureWrath) { _attacker = -1; _set = false; return _runner!.OriginalFunction(outId); }
            for (int i = 0; i < _attacker; i++)                  // someone before it reacts first; ours waits
                if (*(ushort*)(Unit(i) + Queued) != 0) { *q = 0; int r0 = _runner!.OriginalFunction(outId); *q = NatureWrath; return r0; }
            for (int i = _attacker + 1; i < 21; i++)             // later ones wait one call, so none runs with our target
            { ushort* o = (ushort*)(Unit(i) + Queued); held[i] = *o; *o = 0; }
        }
        catch (Exception e) { Off(e); return _runner!.OriginalFunction(outId); }
        int save = *_target, r;
        *_target = _victim;
        Proc = true;
        try { r = _runner!.OriginalFunction(outId); }
        finally
        {
            Proc = false;
            *_target = save;
            for (int i = _attacker + 1; i < 21; i++) if (held[i] != 0) *(ushort*)(Unit(i) + Queued) = held[i];
        }
        try
        {
            if (*q == 0)
            {
                byte* a = Unit(_attacker);
                if (BattleLog.On) BattleLog.Write($"geomancer innate: {BattleLog.Unit(a)} casts ability {*(ushort*)(a + Action + 2)} (its tile's Geomancy) at {BattleLog.Unit(Unit(_victim))}");
                _victims.RemoveAt(0);
                // 2.24.1: the next victim's cast is queued on the runner's next call, not here: the game clears the
                // queued reaction words after this one runs (2.24.0 run: the second cast never came).
                if (_victims.Count > 0) { _set = false; _at = Environment.TickCount64; }
                else { _attacker = -1; _set = false; }
            }
        }
        catch (Exception e) { Off(e); }
        return r;
    }

    private static void Clear()
    {
        if (_set && _attacker >= 0) { ushort* q = (ushort*)(Unit(_attacker) + Queued); if (*q == NatureWrath) *q = 0; }
        if (BattleLog.On && _attacker >= 0) BattleLog.Write("geomancer innate: the queued Geomancy didn't run in 5 s - dropped");
        _attacker = -1; _set = false; _victims.Clear();
    }

    private static void Off(Exception e)
    {
        if (_off) return;
        _off = true;
        try { Clear(); } catch { }
        _log?.Invoke($"Geomancer innate: error ({e.GetType().Name}: {e.Message}) - off until restart.", true);
    }
}
