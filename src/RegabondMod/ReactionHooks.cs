using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Reaction changes (Regabond, 2026-12-22; 2.9.7). Notes in research/multiple_reactions.md.
/// <list type="bullet">
/// <item>Every reaction gets its chance: the game checks a hit's reactions in a fixed order and stops at the first one
/// the unit has, even when that one's roll fails. Now, when one fails or doesn't apply, the next one the unit has
/// rolls, until one triggers (one reaction per hit, as before). This covers the two cascades that go through the
/// game's roll helpers: on hit (Vanish, Vigilance, Dragonheart, Bravery/Faith Surge, Counter Tackle, Nature's Wrath,
/// Absorb MP, Counter, Magick Counter) and after damage (the surges, Regenerate, the Critical ones, Bonecrusher,
/// Gil Snapper, Auto-Potion).</item>
/// <item>Defensive reactions trigger on low Brave: chance (100 - Brave)% instead of Brave% (<see cref="Defensive"/>).</item>
/// <item>First Strike no longer cancels the attack: when the attacker is still standing where it was and able to act,
/// its action goes ahead after the strike.</item>
/// </list>
/// </summary>
internal sealed unsafe class ReactionHooks
{
    // Roll(max, chance): 0 = success (random % max < chance). Every reaction roll is Roll(100, Brave).
    private const string RollSig = "44 8B 05 ?? ?? ?? ?? 44 8B D2 8B 05 ?? ?? ?? ?? 44 8B 0D ?? ?? ?? ?? 41 C1 E1 0B 44";
    private const string HitSig = "48 83 EC 28 80 3D ?? ?? ?? ?? 15 44 0F B7 D9 74 41 84 15 ?? ?? ?? ?? 74 39 83 3D ??";      // (id, attack mask)
    private const string HitMpSig = "48 83 EC 28 80 3D ?? ?? ?? ?? 00 44 0F B7 D9 74 39 83 3D ?? ?? ?? ?? 00 75 19 48 8B";    // (id): needs MP in the hit
    private const string DamageSig = "40 53 48 83 EC 20 4C 8B 1D ?? ?? ?? ?? 0F B7 D9 41 80 7B 27 00 7D 31 83 3D ?? ?? ??";   // (id): needs HP damage
    private const string CriticalSig = "40 53 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 0F B7 D9 F6 40 63 01 74 2E 4C 8B 1D ?? ?? ??"; // (id): needs Critical
    private const string ShieldSig = "48 89 5C 24 08 57 48 83 EC 20 80 3D ?? ?? ?? ?? 07 0F 84 ?? ?? ?? ?? E8 ?? ?? ?? ??";   // Mana Shield / Cup of Life / Soulbind
    private const string StepSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 20 33 ED 48 63 F1 83 C8 FF 89 2D ?? ?? ?? ?? 89 05 ?? ?? ?? ?? 83 FE 15";
    private const string FirstStrikeSig = "48 89 5C 24 18 48 89 6C 24 20 56 57 41 54 41 56 41 57 48 83 EC 40 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 38 45 33 E4 48 63 E9 48 8B FD 44 89 25";

    /// <summary>Reactions that trigger on low Brave (Regabond, 2026-12-22: "defensive reaction proc chances should be better
    /// at lower Brave"). The rest stay on Brave. The list and the reasons are in research/multiple_reactions.md.</summary>
    public static readonly HashSet<int> Defensive = new()
    {
        0x1A9, // Vanish
        0x1AA, // Vigilance
        0x1AC, // Regenerate (Dragonheart moved to high Brave, Regabond 2026-12-22: fits Lancers and dragons)
        0x1AF, // Critical: Recover HP
        0x1B0, // Critical: Recover MP
        0x1B1, // Critical: Quick
        0x1B6, // Absorb MP
        0x1B9, // Auto-Potion
        0x1BC, // Cup of Life
        0x1BD, // Mana Shield
    };

    /// <summary>Capped at 80% of their usual chance (Regabond, 2026-12-22: "some reactions need a maximum trigger rate"):
    /// the ones that negate a hit or swing a fight. 0.8 x Brave, or 0.8 x (100 - Brave) for the low-Brave ones.</summary>
    public static readonly HashSet<int> Capped = new()
    {
        0x1A9, // Vanish
        0x1AA, // Vigilance
        0x1AB, // Dragonheart
        0x1AF, // Critical: Recover HP
        0x1B1, // Critical: Quick
        0x1BD, // Mana Shield
        0x1C3, // Shirahadori (Blade Grasp)
        0x1C4, // Archer's Bane
    };
    public const int CapPercent = 80;

    private const string EvadeSig = "40 53 48 83 EC 20 8B 05 ?? ?? ?? ?? 33 DB 85 C0 0F 85 ?? ?? ?? ?? 8A 0D ?? ?? ?? ?? 80 F9 07 0F"; // Shirahadori / Archer's Bane

    private enum Kind { Hit, HitMp, Damage, Critical }
    private readonly record struct Entry(int Off, byte Bit, ushort Id, Kind Kind, byte Mask);

    // The game's own order (0x30BBA8 for the hit, the end of 0x30A488 for damage); bits at battle unit +0x94..+0x97.
    private static readonly Entry[] OnHit =
    {
        new(0x94, 0x10, 0x1A9, Kind.Hit, 0x10), new(0x94, 0x08, 0x1AA, Kind.Hit, 0x10), new(0x94, 0x04, 0x1AB, Kind.Hit, 0x10),
        new(0x94, 0x01, 0x1AD, Kind.Hit, 0x10), new(0x95, 0x80, 0x1AE, Kind.HitMp, 0), new(0x95, 0x02, 0x1B4, Kind.Hit, 0x10),
        new(0x95, 0x01, 0x1B5, Kind.Hit, 0x80), new(0x96, 0x80, 0x1B6, Kind.HitMp, 0), new(0x96, 0x08, 0x1BA, Kind.Hit, 0x10),
        new(0x95, 0x04, 0x1B3, Kind.Hit, 0x40),
    };
    private static readonly Entry[] OnDamage =
    {
        new(0x94, 0x80, 0x1A6, Kind.Damage, 0), new(0x94, 0x40, 0x1A7, Kind.Damage, 0), new(0x94, 0x20, 0x1A8, Kind.Damage, 0),
        new(0x94, 0x02, 0x1AC, Kind.Damage, 0), new(0x95, 0x40, 0x1AF, Kind.Critical, 0), new(0x95, 0x20, 0x1B0, Kind.Critical, 0),
        new(0x95, 0x10, 0x1B1, Kind.Critical, 0), new(0x95, 0x08, 0x1B2, Kind.Critical, 0), new(0x96, 0x40, 0x1B7, Kind.Damage, 0),
        new(0x96, 0x10, 0x1B9, Kind.Damage, 0),
    };

    private static readonly Dictionary<int, string> Names = new()
    {
        [0x1A6] = "Strength Surge", [0x1A7] = "Magick Surge", [0x1A8] = "Speed Surge", [0x1A9] = "Vanish", [0x1AA] = "Vigilance",
        [0x1AB] = "Dragonheart", [0x1AC] = "Regenerate", [0x1AD] = "Bravery Surge", [0x1AE] = "Faith Surge",
        [0x1AF] = "Critical: Recover HP", [0x1B0] = "Critical: Recover MP", [0x1B1] = "Critical: Quick", [0x1B2] = "Bonecrusher",
        [0x1B3] = "Magick Counter", [0x1B4] = "Counter Tackle", [0x1B5] = "Nature's Wrath", [0x1B6] = "Absorb MP",
        [0x1B7] = "Gil Snapper", [0x1B9] = "Auto-Potion", [0x1BA] = "Counter", [0x1BC] = "Cup of Life", [0x1BD] = "Mana Shield",
        [0x1BE] = "Soulbind", [0x1C3] = "Shirahadori", [0x1C4] = "Archer's Bane", [0x1C5] = "First Strike",
    };
    private static string Name(int id) => Names.TryGetValue(id, out var n) ? n : $"reaction 0x{id:X}";

    // 2.10.5: the game calls the roll as a leaf that keeps r11; its callers (Shirahadori/Archer's Bane at 0x30AFEC and
    // others) keep a pointer in r11 across the call. Saving r11 (RegSave) stops the crash on enemy turns (a write to address 2).
    [Function(CallingConventions.Microsoft)] public delegate int RollFn(int max, int chance);
    [Function(CallingConventions.Microsoft)] public delegate void HitFn(ushort id, byte mask);
    [Function(CallingConventions.Microsoft)] public delegate void IdFn(ushort id);
    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate int StepFn(int unit);
    [Function(CallingConventions.Microsoft)] public delegate int FirstStrikeFn(int unit, nint result);

    private IHook<RollFn>? _roll; private IHook<HitFn>? _hit; private IHook<IdFn>? _hitMp, _damage, _critical;
    private IHook<VoidFn>? _evade; private VoidFn? _evadeFn;
    private IHook<VoidFn>? _shield; private IHook<StepFn>? _step; private IHook<FirstStrikeFn>? _fs;
    private RollFn? _rollFn; private HitFn? _hitFn; private IdFn? _hitMpFn, _damageFn, _criticalFn; private VoidFn? _shieldFn;
    private StepFn? _stepFn; private FirstStrikeFn? _fsFn;

    private byte** _defender, _slot; // the unit reacting and its reaction slot (+0x10 = the reaction that will run)
    private int* _fsFlag;            // 1 while the current action was answered by First Strike
    private byte* _units;            // 21 battle units, 0x200 bytes each
    [ThreadStatic] private static int _rollId; // the reaction whose roll is running on this thread, 0 when none (2.10.4: the AI looks ahead on its own thread)
    private int _fsAttacker = -1, _fsX, _fsY, _fsZ;
    private int _resumed = -1; private long _resumedAt;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint roll = exe.Find(RollSig), hit = exe.Find(HitSig), hitMp = exe.Find(HitMpSig), damage = exe.Find(DamageSig),
             critical = exe.Find(CriticalSig), shield = exe.Find(ShieldSig), step = exe.Find(StepSig), fs = exe.Find(FirstStrikeSig);
        var h = new ReactionHooks();
        _log = log;
        nint lea0 = step + 0x39;
        if (step != 0 && exe.ByteAt(lea0) == 0x4C && exe.ByteAt(lea0 + 1) == 0x8D && exe.ByteAt(lea0 + 2) == 0x35)
            _unitsStatic = (byte*)(lea0 + 7 + exe.Int32At(lea0 + 3));
        if (_unitsStatic == null) { log("reaction code: battle unit table not found - reactions stay vanilla.", true); keep.Add(h); return; }
        if (roll != 0 && hit != 0 && hitMp != 0 && damage != 0 && critical != 0 && shield != 0
            && exe.ByteAt(damage + 6) == 0x4C && exe.ByteAt(damage + 8) == 0x1D && exe.ByteAt(critical + 6) == 0x48 && exe.ByteAt(critical + 8) == 0x05)
        {
            h._slot = (byte**)(damage + 13 + exe.Int32At(damage + 9));
            // 2.9.23 diagnostics for the wrong-reaction softlock: the hit routine's gates (actor byte == 0x15 = none,
            // action flags & mask, auto flag) and the "inside a reaction" flag the caller checks (0x186AF9C).
            if (exe.ByteAt(hit + 4) == 0x80 && exe.ByteAt(hit + 0x11) == 0x84 && exe.ByteAt(hit + 0x19) == 0x83)
            {
                _gActor = (byte*)(hit + 11 + exe.Int32At(hit + 6));
                _gFlags = (byte*)(hit + 0x17 + exe.Int32At(hit + 0x13));
                _gAuto = (int*)(hit + 0x20 + exe.Int32At(hit + 0x1B));
                _gInReaction = (int*)((byte*)_gAuto + 0x1C);
            }
            if (exe.ByteAt(hit + 0x47) == 0x0F && exe.ByteAt(hit + 0x48) == 0xB7 && exe.ByteAt(hit + 0x49) == 0x05)
                ActionAbility = (ushort*)(hit + 0x4E + exe.Int32At(hit + 0x4A)); // the answered action's ability (slot +0x28)
            h._defender = (byte**)(critical + 13 + exe.Int32At(critical + 9));
            DefenderPtr = h._defender;
            _slotStatic = h._slot;
            UiTextProbe.FrameTick += () => { try { NatureWatch(); } catch { _nwUntil = 0; _slotStatic = null; } };
            h._roll = RegSave.CreateHook<RollFn>(hooks, h._rollFn = h.OnRoll, (long)roll, 11).Activate();
            h._hit = hooks.CreateHook<HitFn>(h._hitFn = h.OnHitReaction, (long)hit).Activate();
            h._hitMp = hooks.CreateHook<IdFn>(h._hitMpFn = id => h.Run(OnHit, id), (long)hitMp).Activate();
            h._damage = hooks.CreateHook<IdFn>(h._damageFn = id => h.Run(OnDamage, id), (long)damage).Activate();
            h._critical = hooks.CreateHook<IdFn>(h._criticalFn = id => h.Run(OnDamage, id), (long)critical).Activate();
            h._shield = hooks.CreateHook<VoidFn>(h._shieldFn = h.OnShield, (long)shield).Activate();
            nint evade = exe.Find(EvadeSig);
            if (evade != 0) h._evade = hooks.CreateHook<VoidFn>(h._evadeFn = h.OnEvade, (long)evade).Activate();
            else log("Shirahadori/Archer's Bane code not found - they stay uncapped.", true);
            log($"reactions: every reaction gets its chance; {Defensive.Count} defensive ones trigger on low Brave (roll at 0x{roll - baseAddress:X}).", false);
        }
        else log("reaction code not found - reactions stay vanilla (first one only, all on Brave).", true);

        nint lea = step + 0x39;
        if (step != 0 && fs != 0 && exe.ByteAt(lea) == 0x4C && exe.ByteAt(lea + 1) == 0x8D && exe.ByteAt(lea + 2) == 0x35)
        {
            h._units = (byte*)(lea + 7 + exe.Int32At(lea + 3));
            h._fsFlag = (int*)(fs + 53 + exe.Int32At(fs + 49));
            h._fs = hooks.CreateHook<FirstStrikeFn>(h._fsFn = h.OnFirstStrike, (long)fs).Activate();
            h._step = hooks.CreateHook<StepFn>(h._stepFn = h.OnStep, (long)step).Activate();
            log($"First Strike: the attacker still acts if able (hook at 0x{step - baseAddress:X}).", false);
        }
        else log("First Strike code not found - it still cancels the attack.", true);
        keep.Add(h);
    }

    private int OnRoll(int max, int chance)
    {
        int id = _rollId;
        if (id == 0 || max != 100 || _off) return _roll!.OriginalFunction(max, chance);
        int use;
        try { use = Chance(id, chance); }
        catch (Exception e) { Off("roll", e); return _roll!.OriginalFunction(max, chance); }
        int r = _roll!.OriginalFunction(max, use);
        try
        {
            if (BattleLog.On)
                BattleLog.Write($"reaction: {Name(id)} roll on {BattleLog.Unit(*_defender)}: chance {use}% ({(Defensive.Contains(id) ? "low" : "high")} Brave{(Capped.Contains(id) ? $", max {CapPercent}%" : "")}) - {(r == 0 ? "triggers" : "no")}");
        }
        catch { }
        return r;
    }

    // 2.9.19: an error in a reaction hook turns the Regabond reaction changes off for the session (vanilla behaviour
    // from then on) instead of crashing the game.
    private static bool _off;
    private static Action<string, bool>? _log;
    private static void Off(string where, Exception e)
    {
        if (_off) return;
        _off = true;
        _log?.Invoke($"reactions: error in {where} ({e.GetType().Name}: {e.Message}) - reaction changes off until restart.", true);
        BattleLog.Write($"reactions: error in {where} - changes off");
    }

    public static int Chance(int id, int brave)
    {
        int c = Defensive.Contains(id) ? Math.Clamp(100 - brave, 0, 100) : Math.Clamp(brave, 0, 100);
        return Capped.Contains(id) ? c * CapPercent / 100 : c;
    }

    // Shirahadori, then Archer's Bane: Brave rolls inline. The roll also sets the hit's shown chance (+0x2C = 100 - Brave),
    // which is moved to match the capped chance.
    private const ushort BowForCheck = 83; // Long Bow, item category 12
    private void OnEvade()
    {
        if (_off) { _evade!.OriginalFunction(); return; }
        byte* u = *_defender, slot = *_slot;
        if (!Valid(u, 0x100)) u = null;
        if (!Valid(slot)) slot = null;
        _rollId = u == null ? 0 : (u[0x97] & 4) != 0 ? 0x1C3 : (u[0x97] & 2) != 0 ? 0x1C4 : 0;
        ushort old = slot == null ? (ushort)0 : *(ushort*)(slot + 0x2C);
        // P4 a (Regabond 2027-01-02): Archer's Bane blocks every ranged physical attack. The game's check accepts bows and
        // crossbows only; for a gun or throwing star the action's weapon word reads as a bow during this check and is put back.
        ushort swapped = 0;
        if (EvasionHooks.P4On && _rollId == 0x1C4 && EvasionHooks.WeaponWord != null)
        {
            int cat = EvasionHooks.WeaponCategory();
            if (cat == EvasionHooks.CatGun || cat == EvasionHooks.CatStar) { swapped = *EvasionHooks.WeaponWord; *EvasionHooks.WeaponWord = BowForCheck; }
        }
        try { _evade!.OriginalFunction(); }
        finally
        {
            if (swapped != 0) *EvasionHooks.WeaponWord = swapped;
            int id = _rollId; _rollId = 0;
            slot = *_slot;
            if (!Valid(slot)) slot = null;
            if (!_off && id != 0 && u != null && slot != null && Capped.Contains(id))
            {
                int brave = u[0x2B];
                ushort shown = *(ushort*)(slot + 0x2C);
                if (shown == 100 - brave && shown != old) *(ushort*)(slot + 0x2C) = (ushort)(100 - Chance(id, brave));
            }
        }
    }

    private void OnHitReaction(ushort id, byte mask) => Run(OnHit, id);

    /// <summary>The game picked <paramref name="first"/>, the first reaction of its list the unit has. Try it, then
    /// each later one the unit has, until one triggers.</summary>
    private void Run(Entry[] list, ushort first)
    {
        byte* u = *_defender, slot = *_slot;
        if (!Valid(u, 0x100)) u = null;
        if (!Valid(slot)) slot = null;
        try { Diag(list == OnHit ? "hit" : "damage", first, u, slot); } catch { _diag = int.MaxValue; }
        ushort before = slot == null ? (ushort)0 : *(ushort*)(slot + 0x10);
        int start = -1; // 2.10.7: a plain loop (the lambda allocated a closure on every reaction check)
        if (!_off) for (int k = 0; k < list.Length; k++) if (list[k].Id == first) { start = k; break; }
        if (start < 0 || u == null || slot == null) Call(new Entry(0, 0, first, list == OnHit ? Kind.Hit : Kind.Damage, 0x10), first);
        else
        {
            // 2.11.0 test (Tests\secondreaction.txt): your units (16-20) also hold Counter, for this check only, so the
            // fall-through can be seen with one equipped after-hit reaction (e.g. Vanish).
            bool lent = false;
            if (TestCounter && Units != null && first != 0x1BA && (u[0x96] & 0x08) == 0)
            {
                long idx = (u - Units) / 0x200;
                if (idx >= 16 && idx <= 20) { u[0x96] |= 0x08; lent = true; if (BattleLog.On) BattleLog.Write($"reaction test: {BattleLog.Unit(u)} also holds Counter for this hit"); }
            }
            try { RunFrom(list, start, u, slot); }
            catch (Exception ex) { Off("fall-through", ex); }
            finally { if (lent) u[0x96] &= 0xF7; }
        }
        try
        {
            byte* s2 = *_slot;
            if (Valid(s2) && u != null && *(ushort*)(s2 + 0x10) != before) Watch(s2, u, *(ushort*)(s2 + 0x10));
        }
        catch { }
    }


    private static byte* _gActor, _gFlags; private static int* _gAuto, _gInReaction; private int _diag;
    private void Diag(string list, ushort first, byte* u, byte* slot)
    {
        if (!BattleLog.On || _diag >= 400 || _gActor == null) return;
        _diag++;
        BattleLog.Write($"reaction check: {list} first {Name(first)} unit {(u == null ? "(not a battle unit)" : BattleLog.Unit(u))} actor 0x{*_gActor:X2} flags 0x{*_gFlags:X2} " +
                        $"auto {*_gAuto} in-reaction {*_gInReaction} queued 0x{(slot == null ? 0 : *(ushort*)(slot + 0x10)):X}{Ahead}");
    }

    private void RunFrom(Entry[] list, int start, byte* u, byte* slot)
    {
        ushort before = *(ushort*)(slot + 0x10);
        int tried = 0;
        for (int i = start; i < list.Length; i++)
        {
            Entry e = list[i];
            if ((u[e.Off] & e.Bit) == 0) continue;
            tried++;
            Call(e, e.Id);
            byte* s2 = *_slot;
            if (!Valid(s2)) return;
            ushort now = *(ushort*)(s2 + 0x10);
            if (now != before)
            {
                if (tried > 1 && BattleLog.On) BattleLog.Write($"reaction: {Name(e.Id)} triggered after {tried - 1} earlier reaction(s) didn't (vanilla would have stopped)");
                return;
            }
        }
    }

    private void Call(Entry e, ushort id)
    {
        _rollId = id;
        try
        {
            switch (e.Kind)
            {
                // Nature's Wrath answers only hits whose action flags have 0x80 (the game's own call, 0x30BC21); a
                // weapon attack has 0x12, so it never answers one (vanilla). 2.12.0 test (Tests\naturewrath.txt): it
                // also answers 0x10 hits, so the queued counter can be watched turning into the tile's Geomancy.
                case Kind.Hit: _hit!.OriginalFunction(id, id == 0x1B5 && TestNature ? (byte)(e.Mask | 0x10) : e.Mask); break;
                case Kind.HitMp: _hitMp!.OriginalFunction(id); break;
                case Kind.Damage: _damage!.OriginalFunction(id); break;
                default: _critical!.OriginalFunction(id); break;
            }
        }
        finally { _rollId = 0; }
        try
        {
            if (id == 0x1B5 && !_off && _slot != null && Valid(*_slot) && *(ushort*)(*_slot + 0x10) == 0x1B5)
            {
                _nwUntil = Environment.TickCount64 + 6000; _nwLast = ""; _nwLogs = 0;
                if (BattleLog.On) BattleLog.Write($"nature probe: Nature's Wrath queued by {BattleLog.Unit(*_defender)}, answering ability 0x{*(ushort*)(*_slot + 0x28):X}{Ahead}");
            }
        }
        catch { }
    }

    // 2.9.20 read-only probe for the Geomancer innate (research/geomancer_innate.md): for 6 s after Nature's Wrath is
    // queued, logs the reaction slot's first 0x40 bytes (pointer and contents) whenever they change, to see how the
    // game turns 0x1B5 into the tile's Geomancy ability. Reads only; any error ends the probe for the session.
    private static long _nwUntil; private static string _nwLast = ""; private static int _nwLogs;
    private static byte** _slotStatic;
    private static readonly byte[] _nwBytes = new byte[0x40];
    private static byte* _nwPtr;
    public static void NatureWatch()
    {
        if (_nwUntil == 0 || Environment.TickCount64 > _nwUntil || _slotStatic == null || _nwLogs > 60) return;
        byte* sl = _watchSlot != null ? _watchSlot : *_slotStatic;
        if (!Valid(sl)) return;
        // 2.11.4: compare the raw bytes first; the text is built only when the slot changed (it ran every frame)
        bool same = sl == _nwPtr;
        for (int i = 0; same && i < 0x40; i++) same = sl[i] == _nwBytes[i];
        if (same) return;
        _nwPtr = sl;
        for (int i = 0; i < 0x40; i++) _nwBytes[i] = sl[i];
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 0x40; i++) sb.Append(sl[i].ToString("X2")).Append(i % 8 == 7 ? " " : "");
        string now = $"0x{(long)sl:X}: {sb}";
        if (now == _nwLast) return;
        _nwLast = now; _nwLogs++;
        BattleLog.Write($"{_watchWhat}: slot {now}");
    }

    // 2.9.24 reaction watch: when any reaction is queued, log the reacting unit's slot (+0x10 = reaction id, +0x28 = the
    // value the game copies from 0x7B0778) and its changes for 4 s, to see which ability the game then runs.
    private static byte* _watchSlot; private static string _watchWhat = "nature probe";
    private static void Watch(byte* slot, byte* u, ushort id)
    {
        if (!BattleLog.On) return;
        _watchSlot = slot; _watchWhat = $"reaction watch ({Name(id)} by unit@{(long)u:X})";
        _nwUntil = Environment.TickCount64 + 4000; _nwLast = ""; _nwLogs = 0;
        BattleLog.Write($"reaction: {Name(id)} queued for {BattleLog.Unit(u)}; slot unit+0x{(long)(slot - u):X}, +0x10 0x{*(ushort*)(slot + 0x10):X}, +0x28 0x{*(ushort*)(slot + 0x28):X}");
    }

    // Mana Shield, Cup of Life, Soulbind (damage swap 0x30BC64; bits +0x96 & 1, +0x96 & 2, +0x97 & 0x80): the game checks
    // only the first the unit has. 2.9.14: when that one doesn't trigger (failed roll or no use), the next is tried, by
    // hiding the earlier bits for one more call. Each call writes nothing unless its reaction triggers.
    private static readonly (int id, int off, byte bit)[] Shields = { (0x1BD, 0x96, 1), (0x1BC, 0x96, 2), (0x1BE, 0x97, 0x80) };
    private void OnShield()
    {
        byte* u = *_defender;
        if (!Valid(u, 0x100) || !Valid(*_slot) || _off) { _shield!.OriginalFunction(); return; }
        byte b96 = u[0x96], b97 = u[0x97];
        try
        {
            bool first = true;
            for (int k = 0; k < Shields.Length; k++)
            {
                var (id, off, bit) = Shields[k];
                if ((u[off] & bit) == 0) continue;
                byte* slot = *_slot;
                if (!Valid(slot)) break;
                ushort before = *(ushort*)(slot + 0x10);
                _rollId = id;
                _shield!.OriginalFunction();
                slot = *_slot;
                if (!Valid(slot) || *(ushort*)(slot + 0x10) != before) break; // it triggered (or no slot: stop)
                if (!first && BattleLog.On) BattleLog.Write($"reaction: {BattleLog.Unit(u)} tried 0x{id:X} after the first shield reaction didn't trigger");
                first = false;
                u[off] &= (byte)~bit; // hide it so the next call reaches the next one
            }
        }
        finally { u[0x96] = b96; u[0x97] = b97; _rollId = 0; }
    }

    // 2.9.24: the defender pointer (0x186AF68) and the reaction slot (0x186AF70) point into the 21 battle units (the slot is
    // a field of the reacting unit). During AI previews they can hold other values; reading through one of those crashed
    // the game (dump 2026-12-23 00:41: Roll inside the evade check, as the turn passed to a Red Panther). Every hook now
    // checks both pointers and leaves anything else to the game untouched.
    private static byte* _unitsStatic;
    internal static bool TestCounter, TestNature;
    internal static int FrameThread; // the game's frame thread; other threads are the AI looking ahead
    private static string Ahead => FrameThread != 0 && Environment.CurrentManagedThreadId != FrameThread ? " [not the frame thread]" : "";
    internal static byte* Units => _unitsStatic;
    internal static byte** DefenderPtr; internal static ushort* ActionAbility;
    internal static byte* ActorPtr => _gActor; internal static int* AutoPtr => _gAuto; internal static int* InReactionPtr => _gInReaction;
    internal static bool IsUnit(byte* p) => Valid(p, 0x200);
    private static bool Valid(byte* p, int len = 0x40) => p != null && _unitsStatic != null && p >= _unitsStatic && p + len <= _unitsStatic + 21 * 0x200;
    private byte* Unit(int i) => i is >= 0 and < 21 ? _units + i * 0x200 : null;

    private int OnFirstStrike(int unit, nint result)
    {
        // A resumed attack must not be answered by a second First Strike.
        if (unit == _resumed && Environment.TickCount64 - _resumedAt < 1500)
        {
            *_fsFlag = 0;
            if (BattleLog.On) BattleLog.Write($"first strike: no second strike on unit {unit}'s resumed attack");
            return -1;
        }
        int r = _fs!.OriginalFunction(unit, result);
        if (_off) return r;
        try
        {
            byte* a = Unit(unit);
            if (r != -1 && a != null)
            {
                _fsAttacker = unit; _fsX = a[0x4F]; _fsY = a[0x50]; _fsZ = a[0x51] >> 7;
                if (BattleLog.On) BattleLog.Write($"first strike: unit {r} strikes first against {BattleLog.Unit(a)}");
            }
        }
        catch (Exception e) { Off("first strike", e); }
        return r;
    }

    private int OnStep(int unit)
    {
        if (_off) return _step!.OriginalFunction(unit);
        try { StepCheck(unit); } catch (Exception e) { Off("first strike step", e); }
        return _step!.OriginalFunction(unit);
    }

    private void StepCheck(int unit)
    {
        byte* a = Unit(unit);
        if (*_fsFlag != 0 && unit == _fsAttacker && a != null)
        {
            _fsAttacker = -1;
            string? why = (a[0x61] & 0x60) != 0 || *(ushort*)(a + 0x30) == 0 ? "KO'd" : (a[0x62] & 0x80) != 0 ? "petrified"
                : (a[0x64] & 0x02) != 0 ? "stopped" : (a[0x65] & 0x34) != 0 ? "asleep, charmed or can't act"
                : a[0x4F] != _fsX || a[0x50] != _fsY || a[0x51] >> 7 != _fsZ ? "knocked out of place" : null;
            if (why == null)
            {
                *_fsFlag = 0;
                _resumed = unit; _resumedAt = Environment.TickCount64;
                if (BattleLog.On) BattleLog.Write($"first strike: {BattleLog.Unit(a)} survived and still acts");
            }
            else if (BattleLog.On) BattleLog.Write($"first strike: {BattleLog.Unit(a)}'s action is cancelled ({why})");
        }
    }
}
