using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// On by default since 2027-01-01 (Configure Mod "Brave/Faith stacks"; Tests\nobravestacks.txt off; was the 2.32.0 test Tests\bravestacks.txt): temporary Brave/Faith in battle, nothing kept after it
/// (Regabond, 2026-12-28; research/brave_faith_plan.md, "Change of direction").
/// <list type="bullet">
/// <item>Each event moves the unit's battle Brave (+0x2B) or Faith (+0x2D) by 3 (Valor / Shaken / Devotion / Doubt).</item>
/// <item>At the end of each of its own turns a unit's battle Brave and Faith drift 2 back toward its drift target:
/// the kept value (+0x2A / +0x2C) plus its KO locks.</item>
/// <item>Landing the KO on an enemy: +3 Brave locked for the battle (raises the drift target), up to 4 locks.</item>
/// <item>Events can move a stat at most 12 away from the drift target; battle Brave never drops below 10 from them.</item>
/// <item>After the battle nothing is kept: the battle values are set back to the kept ones before the vanilla
/// carry-over (AfterBattle_ListBraveFaithWarnings) runs, so it moves nothing and lists no warnings (Mediator too).</item>
/// </list>
/// <item>2.39.1 gear (option 4, Regabond 2026-12-29): helmets (item type 20) +3 Brave, hats (21) and robes (25) +3 Faith
/// while worn; Bracers +1 Brave, Japa Mala +1 Faith, Cursed Ring -1 Faith at the end of each of the unit's turns, up to
/// 6 for the battle. Gear moves the drift target too (like a KO lock), so it doesn't drift back. Flat gear is applied at
/// the unit's first turn (battle units are built after Battle_Init).</item>
/// Hooks: Battle_ApplyActionResult (per target of an action), the turn start, BattleTurn_EndEventCheck (end of a
/// turn), Battle_Init (clear) and the after-battle carry-over. All skip the AI's trial runs (0x186AF80). No per-frame work.
/// </summary>
internal sealed unsafe class BraveStacks
{
    public static bool On;
    private const int Step = 3, Drift = 2, MaxAway = 12, MaxLocks = 4, Near = 3;
    // 2.32.4 (Regabond 12-29): Shaken "hung back" = ends its turn with no enemy within 5 tiles (was: idle with an enemy within 3).
    private const int HungBackRange = 5;
    private const int UKeptBrave = 0x2A, UBrave = 0x2B, UKeptFaith = 0x2C, UFaith = 0x2D, UHp = 0x30, UX = 0x4F, UY = 0x50,
                      UFacing = 0x51, UStatus = 0x61, UResult = 0x1BE, UTeam = 0x1EE;
    private const int ActionWordRva = 0x186AFF0, ActorSlotRva = 0x186AFF4, TurnSlotRva = 0x7B0708, FormulaAbilityRva = 0x7B0778;

    // buffs a Dispel-like removal takes away (status bytes +0..+4 of a 5-byte set): Float, Reraise / Regen, Protect,
    // Shell, Haste / Faith, Reflect
    private static readonly byte[] BuffMask = { 0, 0, 0x60, 0x78, 0x82 };

    private const string ApplySig = "48 89 5C 24 08 48 89 6C 24 18 48 89 74 24 20 57 41 54 41 55 41 56 41 57 48 83 EC 30 33 DB 4C 63 F1";
    private const string EndTurnSig = "40 53 48 83 EC 30 48 8B 0D ?? ?? ?? ?? 33 D2 83 25 ?? ?? ?? ?? 00 E8 ?? ?? ?? ?? E8 ?? ?? ?? ??";
    private const string AfterSig = "48 89 5C 24 18 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 20 4C 8B 25 ?? ?? ?? ??";
    private const string InitSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 20 33 FF BD 58 01 00 00";
    private const string GetRecSig = "40 53 48 83 EC 20 48 63 D9 81 FB 6F 01 00 00 77 26 80 3D ?? ?? ?? ?? 00";
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";
    private const int UHead = 0x1A, UBody = 0x1C, UAccessory = 0x1E;
    private const byte TypeHelmet = 20, TypeHat = 21, TypeRobe = 25;
    private const ushort Bracers = 218, CursedRing = 222, JapaMala = 226;
    private const int GearFlat = 3, GearTickMax = 6;
    private const string TurnStartSig = "48 89 5C 24 08 57 48 83 EC 20 48 8D 9A BE 01 00 00 48 8B FA 48 8B CB E8";

    [Function(CallingConventions.Microsoft)] public delegate int SlotFn(int slot);
    [Function(CallingConventions.Microsoft)] public delegate nint LongFn();
    [Function(CallingConventions.Microsoft)] public delegate int IntFn();
    [Function(CallingConventions.Microsoft)] public delegate nint RecFn(uint id);
    [Function(CallingConventions.Microsoft)] public delegate int TurnStartFn(int ct, nint unit);

    private static IHook<SlotFn>? _apply; private static SlotFn? _applyFn;
    private static IHook<LongFn>? _end, _init; private static LongFn? _endFn, _initFn;
    private static IHook<IntFn>? _after; private static IntFn? _afterFn;
    private static IHook<TurnStartFn>? _turn; private static TurnStartFn? _turnFn;
    private static RecFn? _rec;
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);
    private static ItemDataFn? _itemData;
    // per battle slot: how far gear (and later the battle items) moved the drift target; ticks given by per-turn gear
    private static readonly int[] ShiftB = new int[21], ShiftF = new int[21], Ticks = new int[21];
    private static readonly bool[] Geared = new bool[21];
    private static short* _actionWord; private static ushort* _formulaAbility; private static int* _actorSlot, _turnSlot;
    private static bool _off; private static int _diag;

    // per battle slot
    private static readonly int[] Locks = new int[21];
    private static readonly int[] Once = new int[21];     // event bits used this turn of the unit
    private static readonly bool[] Open = new bool[21], Acted = new bool[21];
    private static readonly int[] TurnsEnded = new int[21]; // turns this unit has ended this battle (Shaken hung back skips the first)
    private const int OValor = 1, OShaken = 2, ODevotion = 4, ODoubt = 8, OCast = 16, OHealed = 32, OCrit = 64, OBehind = 128;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        if (!On) return;
        nint a = exe.Find(ApplySig), e = exe.Find(EndTurnSig), f = exe.Find(AfterSig), i = exe.Find(InitSig), g = exe.Find(GetRecSig), t = exe.Find(TurnStartSig);
        if (a == 0 || e == 0 || f == 0 || i == 0 || g == 0 || t == 0 || ReactionHooks.Units == null || ReactionHooks.AutoPtr == null)
        { log($"Brave/Faith stacks TEST: game code not found ({a != 0}{e != 0}{f != 0}{i != 0}{g != 0}{t != 0}) - off.", true); return; }
        _actionWord = (short*)(baseAddress + ActionWordRva);
        _formulaAbility = (ushort*)(baseAddress + FormulaAbilityRva);
        _actorSlot = (int*)(baseAddress + ActorSlotRva);
        _turnSlot = (int*)(baseAddress + TurnSlotRva);
        _rec = hooks.CreateWrapper<RecFn>((long)g, out _);
        nint itemData = exe.Find(ItemDataSig);
        if (itemData != 0) _itemData = hooks.CreateWrapper<ItemDataFn>((long)itemData, out _);
        else log("Brave/Faith gear: item table not found - gear gives no Brave/Faith.", true);
        _apply = hooks.CreateHook<SlotFn>(_applyFn = OnApply, (long)a).Activate();
        _end = hooks.CreateHook<LongFn>(_endFn = OnEndTurn, (long)e).Activate();
        _after = hooks.CreateHook<IntFn>(_afterFn = OnAfter, (long)f).Activate();
        _init = hooks.CreateHook<LongFn>(_initFn = OnInit, (long)i).Activate();
        _turn = hooks.CreateHook<TurnStartFn>(_turnFn = OnTurnStart, (long)t).Activate();
        keep.Add(_apply); keep.Add(_end); keep.Add(_after); keep.Add(_init); keep.Add(_turn);
        log($"Brave/Faith stacks on: events move battle Brave/Faith by {Step}, drift {Drift} per turn, enemy KO locks +{Step} Brave, nothing kept " +
            $"(hooks 0x{a - baseAddress:X}, 0x{e - baseAddress:X}, 0x{f - baseAddress:X}).", false);
    }

    private static void Off(string where, Exception e)
    {
        _off = true;
        try { BattleLog.Write($"brave stacks: off after an error in {where}: {e.Message}"); } catch { }
    }

    private static bool Trial => *ReactionHooks.AutoPtr != 0;
    private static byte* Unit(int i) => ReactionHooks.Units + i * 0x200;
    private static bool Present(byte* u) => u[1] != 0xFF && (u[UStatus] & 0x60) == 0; // in the battle, not KO'd or crystal
    private static bool Enemies(byte* a, byte* b) => (a[UTeam] & 0x30) != (b[UTeam] & 0x30);
    private static int Dist(byte* a, byte* b) => Math.Abs(a[UX] - b[UX]) + Math.Abs(a[UY] - b[UY]);

    /// <summary>0 front, 1 side, 2 back (the rule of Formula_EvadeByAttackSide: facing 0 = -y, 1 = -x, 2 = +y, 3 = +x).</summary>
    private static int Side(byte* attacker, byte* target)
    {
        int dx = attacker[UX] - target[UX], dy = attacker[UY] - target[UY]; // toward the attacker
        if (dx == 0 && dy == 0) return 2;
        int f = target[UFacing] & 3;
        int fx = f == 1 ? -1 : f == 3 ? 1 : 0, fy = f == 0 ? -1 : f == 2 ? 1 : 0;
        int dot = fx * dx + fy * dy;
        if (Math.Abs(dx) == Math.Abs(dy)) return dot > 0 ? 0 : 1;
        bool alongX = Math.Abs(dx) > Math.Abs(dy);
        int major = alongX ? fx * Math.Sign(dx) : fy * Math.Sign(dy);
        return major > 0 ? 0 : major < 0 ? 2 : 1;
    }

    /// <summary>A Brave event from another system (Dread March): the stacks' limits when the test is on, else battle
    /// Brave moves directly (floor 10, cap 100).</summary>
    public static void Event(int slot, int delta, string why)
    {
        if (On && !_off) { Move(slot, false, delta, why); return; }
        byte* u = Unit(slot); int old = u[UBrave], now = Math.Clamp(old + delta, 10, 100);
        if (now == old) return;
        u[UBrave] = (byte)now;
        if (BattleLog.On) BattleLog.Write($"brave: unit {slot} {why}: Brave {old} -> {now}");
    }

    /// <summary>A Brave bonus that comes and goes (Stand Fast's aura): with the stacks test on it moves the drift target
    /// with the value (as gear does), so drift doesn't eat it; else battle Brave directly (10..100). Returns what to pass
    /// later to take it back exactly (the shift with the test on, the change actually made without).</summary>
    public static int Adjust(int slot, int delta, string why)
    {
        byte* u = Unit(slot); int old = u[UBrave];
        if (On && !_off) { Shift(slot, false, delta, why); return delta; }
        else
        {
            int now = Math.Clamp(old + delta, 10, 100);
            if (now != old) { u[UBrave] = (byte)now; if (BattleLog.On) BattleLog.Write($"brave: unit {slot} {why}: Brave {old} -> {now}"); }
        }
        return u[UBrave] - old;
    }

    private static void Move(int slot, bool faith, int delta, string why)
    {
        byte* u = Unit(slot);
        int target = Target(slot, faith);
        int old = u[faith ? UFaith : UBrave];
        int lo = Math.Max(faith ? 0 : 10, target - MaxAway), hi = Math.Min(100, target + MaxAway);
        int now = old + delta;
        if (delta > 0) now = Math.Min(now, Math.Max(hi, old)); else now = Math.Max(now, Math.Min(lo, old));
        now = Math.Clamp(now, 0, 100);
        if (now == old) return;
        u[faith ? UFaith : UBrave] = (byte)now;
        BattleLog.Write($"brave stacks: unit {slot} {why}: {(faith ? "Faith" : "Brave")} {old} -> {now}");
    }

    /// <summary>Where a stat drifts back to: the kept value, plus KO locks (Brave) and gear/items.</summary>
    private static int Target(int slot, bool faith)
    {
        byte* u = Unit(slot);
        int t = faith ? u[UKeptFaith] + ShiftF[slot] : u[UKeptBrave] + Locks[slot] * Step + ShiftB[slot];
        return Math.Clamp(t, faith ? 0 : 10, 100);
    }

    private static byte ItemType(ushort id) => _itemData == null || id == 0 || id >= 0xFF ? (byte)0 : *(byte*)(_itemData(id) + 5);

    /// <summary>Moves the drift target and the battle value together (gear, battle items).</summary>
    private static void Shift(int slot, bool faith, int delta, string why)
    {
        if (delta == 0) return;
        byte* u = Unit(slot);
        if (faith) ShiftF[slot] += delta; else ShiftB[slot] += delta;
        int o = faith ? UFaith : UBrave, old = u[o], now = Math.Clamp(old + delta, faith ? 0 : 10, 100);
        if (now != old) u[o] = (byte)now;
        BattleLog.Write($"brave stacks: unit {slot} {why}: {(faith ? "Faith" : "Brave")} {old} -> {now} (target {Target(slot, faith)})");
    }

    /// <summary>N1 Brave/Faith items: the game already moved the battle value; the drift target follows it, so the item
    /// lasts the battle.</summary>
    public static void ItemShift(int slot, bool faith, int moved)
    {
        if (!On || _off || moved == 0 || slot < 0 || slot > 20) return;
        if (faith) ShiftF[slot] += moved; else ShiftB[slot] += moved;
        BattleLog.Write($"brave stacks: unit {slot} item moved the {(faith ? "Faith" : "Brave")} target by {moved} (target {Target(slot, faith)})");
    }

    private static void FlatGear(int s)
    {
        if (Geared[s]) return;
        Geared[s] = true;
        byte* u = Unit(s);
        byte head = ItemType(*(ushort*)(u + UHead)), body = ItemType(*(ushort*)(u + UBody));
        if (head == TypeHelmet) Shift(s, false, GearFlat, "wears a helmet");
        if (head == TypeHat) Shift(s, true, GearFlat, "wears a hat");
        if (body == TypeRobe) Shift(s, true, GearFlat, "wears a robe");
    }

    private static void TickGear(int s)
    {
        if (Ticks[s] >= GearTickMax) return;
        ushort acc = *(ushort*)(Unit(s) + UAccessory);
        if (acc == Bracers) { Ticks[s]++; Shift(s, false, 1, "Bracers"); }
        else if (acc == JapaMala) { Ticks[s]++; Shift(s, true, 1, "Japa Mala"); }
        else if (acc == CursedRing) { Ticks[s]++; Shift(s, true, -1, "Cursed Ring"); }
    }

    private static bool First(int slot, int bit) { if ((Once[slot] & bit) != 0) return false; Once[slot] |= bit; return true; }

    private static int OnApply(int slot)
    {
        if (_off || Trial || slot < 0 || slot > 20) return _apply!.OriginalFunction(slot);
        int actor = -1, hpBefore = 0; bool watchKo = false; byte* u = null, a = null;
        try
        {
            u = Unit(slot); actor = *_actorSlot;
            if (actor >= 0 && actor <= 20 && u[1] != 0xFF)
            {
                a = Unit(actor);
                if (actor == *_turnSlot) Acted[actor] = true;
                byte* r = u + UResult;
                // 2.32.2: the action word (0x186AFF0) reads 0 when a charged spell goes off (2.32.1 test: Flare looked like an
                // Attack); the formula block's ability word (g_FormulaBlock +8) is the one the action was worked out with.
                int ab = *_formulaAbility & 0xFFFF;
                byte* rec = ab <= 0x16F ? (byte*)_rec!((uint)ab) : null;
                bool spell = rec != null && (rec[5] & 0x20) != 0;            // refused under Silence: a chanted spell
                bool weapon = ab == 0 || (rec != null && (rec[3] & 0x20) != 0); // Attack, or reach is the weapon's
                bool hit = r[0] != 0, foe = Enemies(a, u), self = actor == slot;
                int dmg = *(short*)(r + 6), heal = *(short*)(r + 8);
                hpBefore = *(ushort*)(u + UHp);
                ushort flags = *(ushort*)(r + 0x12);
                // 2.39.x (test 3): every action ends with an empty apply on the actor (hit 0, no damage, no heal, kind 0). When the
                // action itself touched no one (a Cyclone with no one adjacent), the formula block still holds the last worked-out
                // ability - there it was another unit's charging Cure - so that empty apply read as "cast a spell". Martial Arts
                // themselves carry no Silence bit (rec5 0x00). Spell checks skip the empty self-apply.
                if (self && !hit && dmg == 0 && heal == 0 && r[39] == 0) spell = false;
                if (_diag < 60) { _diag++; BattleLog.Write($"brave stacks diag: apply on unit {slot} by unit {actor} (turn {*_turnSlot}) ability {ab} (word {*_actionWord}) rec5 0x{(rec != null ? rec[5] : 0):X2} rec3 0x{(rec != null ? rec[3] : 0):X2} hit {r[0]} why {r[2]} dmg {dmg} heal {heal} kind 0x{r[39]:X2}"); }

                if (spell && First(actor, OCast)) Move(actor, true, Step, "cast a spell (Devotion)");
                if (spell && !hit && !self)
                {
                    if (First(slot, ODoubt)) Move(slot, true, -Step, "a spell on it missed (Doubt)");
                    if (First(actor, ODoubt)) Move(actor, true, -Step, "its spell missed (Doubt, D6)");
                }
                if (spell && !self && (r[2] == 5 || (flags & 0x0400) != 0) && First(actor, ODoubt))
                    Move(actor, true, -Step, "its spell was nullified or absorbed (Doubt, D2)");
                if (spell && hit && !foe && !self && (heal > 0 || (r[39] & 0x08) != 0) && dmg == 0 && First(slot, OHealed))
                    Move(slot, true, Step, "healed or buffed by a spell (Devotion)");
                if (hit && foe && !self)
                {
                    bool removes = false;
                    for (int k = 0; k < 5; k++) if ((r[34 + k] & u[UStatus + k] & BuffMask[k]) != 0) removes = true;
                    if (removes && First(slot, ODoubt)) Move(slot, true, -Step, "lost its buffs (Doubt, D4)");
                }
                if (weapon && hit && foe && !self && dmg > 0)
                {
                    if (Side(a, u) == 2) { if (First(slot, OBehind)) Move(slot, false, -Step, "hit from behind (Shaken)"); }
                    else if (First(actor, OValor)) Move(actor, false, Step, "front/side hit (Valor)");
                }
                watchKo = hit && foe && !self && dmg > 0 && hpBefore > 0 && (u[UStatus] & 0x20) == 0;
                if (hit && r[1] != 0 && dmg > 0 && dmg < hpBefore && First(slot, OCrit)) Move(slot, false, Step, "survived a critical (Valor)");
            }
        }
        catch (Exception e) { Off("apply", e); }
        int res = _apply!.OriginalFunction(slot);
        PerformerHooks.AfterApply(slot, actor);
        if (!watchKo || _off) return res;
        try
        {
            if (*(ushort*)(u + UHp) == 0 || (u[UStatus] & 0x20) != 0)
            {
                if (Locks[actor] < MaxLocks)
                {
                    Locks[actor]++;
                    BattleLog.Write($"brave stacks: unit {actor} KO'd unit {slot}: lock {Locks[actor]} (+{Step} Brave for the battle)");
                    Move(actor, false, Step, "KO (Valor, locked)");
                }
                for (int k = 0; k < 21; k++)
                {
                    byte* o = Unit(k);
                    if (k == slot || !Present(o) || Enemies(o, u) || Dist(o, u) > Near) continue;
                    Move(k, false, -Step, $"ally unit {slot} KO'd nearby (Shaken)");
                }
            }
        }
        catch (Exception e) { Off("apply (KO)", e); }
        return res;
    }

    private static int OnTurnStart(int ct, nint unit)
    {
        int res = _turn!.OriginalFunction(ct, unit);
        if (_off || Trial) return res;
        try
        {
            long d = (long)unit - (long)ReactionHooks.Units;
            if (d >= 0 && d < 21 * 0x200 && d % 0x200 == 0)
            {
                int s = (int)(d / 0x200);
                if (!Open[s]) { Open[s] = true; Acted[s] = false; Once[s] = 0; }
                if (Present(Unit(s))) FlatGear(s);
            }
        }
        catch (Exception e) { Off("turn start", e); }
        return res;
    }

    private static nint OnEndTurn()
    {
        if (!_off && !Trial)
        {
            try
            {
                int s = *_turnSlot;
                if (s >= 0 && s <= 20 && !Open[s] && _diag < 60) { _diag++; BattleLog.Write($"brave stacks diag: end of turn for unit {s} with no turn start seen"); }
                if (s >= 0 && s <= 20 && Open[s])
                {
                    Open[s] = false;
                    byte* u = Unit(s);
                    if (Present(u))
                    {
                        bool allyNear = false, allyNext = false, foeNear = false, foeClose = false;
                        for (int k = 0; k < 21; k++)
                        {
                            byte* o = Unit(k);
                            if (k == s || !Present(o)) continue;
                            int dist = Dist(o, u);
                            if (Enemies(o, u)) { if (dist <= HungBackRange) foeNear = true; if (dist <= Near) foeClose = true; }
                            else { if (dist <= Near) allyNear = true; if (dist == 1) allyNext = true; }
                        }
                        // drift first, then this turn's end events
                        TickGear(s); // 2.39.1: per-turn gear moves the target before the drift
                        int kb = Target(s, false), kf = Target(s, true); // 2.32.2: the target stops at 100 (was logged as 102)
                        int b = u[UBrave], f = u[UFaith];
                        int nb = b > kb ? Math.Max(kb, b - Drift) : Math.Min(kb, b + Drift);
                        int nf = f > kf ? Math.Max(kf, f - Drift) : Math.Min(kf, f + Drift);
                        if (nb != b || nf != f)
                        {
                            u[UBrave] = (byte)Math.Clamp(nb, 0, 100); u[UFaith] = (byte)Math.Clamp(nf, 0, 100);
                            BattleLog.Write($"brave stacks: unit {s} drift: Brave {b} -> {nb}, Faith {f} -> {nf}");
                        }
                        if (!foeNear && TurnsEnded[s] > 0) Move(s, false, -Step, "hung back, no enemy within 5 (Shaken)"); // 2.32.6: never on a unit's first turn of the battle
                        TurnsEnded[s]++;
                        if (allyNext) Move(s, true, Step, "next to an ally (Devotion)");
                        else if (!allyNear && foeClose) Move(s, true, -Step, "isolated near an enemy (Doubt, D1)"); // 2.32.5 (Regabond 12-29): only with an enemy within 3
                    }
                }
            }
            catch (Exception e) { Off("end of turn", e); }
        }
        return _end!.OriginalFunction();
    }

    private static nint OnInit()
    {
        Array.Clear(Locks); Array.Clear(Once); Array.Clear(Open); Array.Clear(Acted); Array.Clear(TurnsEnded); _diag = 0;
        Array.Clear(ShiftB); Array.Clear(ShiftF); Array.Clear(Ticks); Array.Clear(Geared);
        return _init!.OriginalFunction();
    }

    private static int OnAfter()
    {
        if (!_off)
        {
            try
            {
                int n = 0;
                for (int k = 0; k < 21; k++)
                {
                    byte* u = Unit(k);
                    if (u[1] == 0xFF) continue;
                    if (u[UBrave] != u[UKeptBrave] || u[UFaith] != u[UKeptFaith]) n++;
                    u[UBrave] = u[UKeptBrave]; u[UFaith] = u[UKeptFaith];
                }
                BattleLog.Write($"brave stacks: battle over, nothing kept ({n} units set back to their own Brave/Faith)");
            }
            catch (Exception e) { Off("after battle", e); }
        }
        Array.Clear(Locks); Array.Clear(ShiftB); Array.Clear(ShiftF); Array.Clear(Ticks); Array.Clear(Geared);
        return _after!.OriginalFunction();
    }
}
