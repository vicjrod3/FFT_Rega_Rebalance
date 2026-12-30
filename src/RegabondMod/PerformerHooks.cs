using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Performer rework (Regabond, 2026-12-29; research/performer_rework.md, P-numbers there). Songs are formula 28 and
/// dances formula 29; both pick their effect by ability id after the X% roll (TIC reference, skeewirt). These hooks
/// run the game's formula, then change the result of a landed hit:
/// <list type="bullet">
/// <item>P1 Seraph Song (86): HP MA + Y when the target's HP is below max, else MP MA + Y/2.</item>
/// <item>P4 Battle Chant (89): Brave or Faith +3 (random per target), not PA +1. P12 Heathen Frolick (97): Brave or
/// Faith -3, not MA -1. P11 Magick Melody (96, was Polka): Faith +3 on allies, not PA -1. Result bytes +0x18 / +0x19,
/// which Battle_ApplyActionResult applies (bit 7 = raise).</item>
/// <item>P7 Finale (92): the target ally's next critical roll (any weapon attack) always lands; not CT +127.</item>
/// <item>P8 Witch Hunt (93): MP damage 15% of the target's max MP, drained to the performer (Formula_DrainMP).</item>
/// <item>P10 Slow Dance (95): 1 in 4: CT -25; else the status step with row 30 (Sleep/Stop/Slow at random).</item>
/// <item>P14 Last Waltz (99): the status step with row 31 (Doom), not CT -127.</item>
/// <item>P19a Encore Step: after its move, allies within 2 regain 5% of max HP. P21 Swift Feet: allies that start
/// their turn within 2 of a Performer with it set get Move +1 for that turn.</item>
/// <item>Probe (Logs): every charge-state change (Unit_SetChargeStateBits) of a Performing unit is logged, and a song
/// used while dancing keeps the dance (the clear is skipped). Untested; the log shows whether the hook point is right.</item>
/// </list>
/// The AI's trial runs (0x186AF80) see the game's own result; nothing here runs during them.
/// </summary>
internal sealed unsafe class PerformerHooks
{
    private const string F28Sig = "40 53 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 33 DB 48 8B 0D ?? ?? ?? ?? F6 40 65 10 74 0A 88 19 C6 41 02 07 66 89 59 2C 38 19 0F 84 A0 00";
    private const string F29Sig = "40 53 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 33 DB 48 8B 0D ?? ?? ?? ?? F6 40 65 10 74 0A 88 19 C6 41 02 07 66 89 59 2C 38 19 0F 84 97 00";
    private const string CritSig = "48 83 EC 28 E8 ?? ?? ?? ?? 6B C8 64 81 F9 00 00";
    private const string ChargeSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 56 41 57 48 83 EC 20 44 8A 71 61";
    private const string TurnStartSig = "48 89 5C 24 08 57 48 83 EC 20 48 8D 9A BE 01 00 00 48 8B FA 48 8B CB E8";

    // Movement ids (equipped id at unit +0x18). Encore Step uses 508 (vanilla A508, unused): the movement lists only take
    // 486..509, so 510 never showed. Swift Feet has no free movement slot yet (481 is a support id that Rampart, by yuz,
    // also uses), so it is off the Performer's list until Regabond picks a slot; its code waits on id 0, which never matches.
    public const ushort EncoreStep = 508, SwiftFeet = 488; // 2.39.1: Swift Feet takes Movement +3 (its +3 Move is held back, OnMoveBonus)
    private const int Step = 3, UHp = 0x30, UMaxHp = 0x32, UMaxMp = 0x36, UMove = 0x42, UStatus = 0x61, UX = 0x4F, UY = 0x50,
                      UCharged = 0x1A2, UTeam = 0x1EE, UMoveAbility = 0x18;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    // BattleDialog_SetDialog (0x14D4CC, skeewirt): loads a UIDialog row into the battle dialog. Probe only (logs the row
    // and the turn unit's state when a dialog opens); nothing is changed.
    private const string DialogSig = "48 89 5C 24 08 57 48 83 EC 20 83 A1 B8 01 00 00 00 48 8B F9 48 83 C1 40 45 33 C9 41 B0 01 8B DA E8";
    [Function(CallingConventions.Microsoft)] public delegate int DialogFn(nint dlg, int row);
    private static IHook<DialogFn>? _dialog; private static DialogFn? _dialogFn;
    private static int OnDialog(nint dlg, int row)
    {
        try
        {
            int t = _turnSlot != null ? *_turnSlot : -1; byte* u = t >= 0 && t < 21 ? Unit(t) : null;
            if (BattleLog.On) BattleLog.Write($"performer probe: battle dialog row {row} (0x{row:X}); turn unit {t}" +
                (u != null ? $" status 0x{u[UStatus]:X2} charged {*(ushort*)(u + UCharged)} +0x154 0x{u[0x154]:X2}" : ""));
        }
        catch { }
        return _dialog!.OriginalFunction(dlg, row);
    }
    [Function(CallingConventions.Microsoft)] public delegate void ChargeFn(byte* unit, int state);
    [Function(CallingConventions.Microsoft)] public delegate int TurnStartFn(int ct, nint unit);
    [Function(CallingConventions.Microsoft)] public delegate void MoveBonusFn(byte* unit, int keepHpMp);
    // Unit_ApplyMoveJumpBonuses (0x277C58, skeewirt): adds Move/Jump from the bits of +0x9C (0x20 = Movement +3).
    private const string MoveBonusSig = "4C 8B D9 85 D2 75 10 0F B7 41 32 66 89 41 30 0F B7 41 36 66 89 41 34 44 8A 91 9C 00 00 00";
    private static IHook<MoveBonusFn>? _moveBonus; private static MoveBonusFn? _moveBonusFn;
    // AbilityAction_GetRecord (0x2BAD8C area, skeewirt): the ~40 readers of an ability's range, formula and cost.
    private const string GetRecSig = "40 53 48 83 EC 20 48 63 D9 81 FB 6F 01 00 00 77 26 80 3D ?? ?? ?? ?? 00";
    [Function(CallingConventions.Microsoft)] public delegate byte* RecFn(uint id);
    private static IHook<RecFn>? _rec; private static RecFn? _recFn;
    private const int PerformFirst = 86, PerformLast = 99, PerformerRange = 2, TurnSlotRva = 0x7B0708;
    private static readonly byte[] BaseRange = new byte[PerformLast - PerformFirst + 1];
    private static bool _rangesRead, _rangesUp; private static int* _turnSlot;

    private static IHook<VoidFn>? _f28, _f29, _crit; private static VoidFn? _f28Fn, _f29Fn, _critFn, _f56, _drainMp;
    private static IHook<ChargeFn>? _charge; private static ChargeFn? _chargeFn;
    private static IHook<TurnStartFn>? _turn; private static TurnStartFn? _turnFn;
    public const int SeraphHp = 6, SeraphMp = 3;
    private static byte** _target, _attacker, _result; private static ushort* _ability, _a;
    private static readonly bool[] CritNext = new bool[21];
    private static int _swiftSlot = -1, _swiftMove;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        nint f28 = exe.Find(F28Sig), f29 = exe.Find(F29Sig), crit = exe.Find(CritSig), ch = exe.Find(ChargeSig), ts = exe.Find(TurnStartSig);
        if (f28 == 0 || f29 == 0 || ReactionHooks.Units == null || ReactionHooks.AutoPtr == null)
        { log("Performer: song/dance code not found - songs and dances stay vanilla.", true); return; }
        _target = (byte**)(f28 + 13 + *(int*)(f28 + 9));      // 0x186AF68
        _result = (byte**)(f28 + 22 + *(int*)(f28 + 18));     // 0x186AF70
        _attacker = _target + 2;                                // 0x186AF78
        _actionTable = (byte*)(b + 0x78B2E0);
        _ability = (ushort*)(b + 0x7B0778); _a = (ushort*)(b + 0x7B0770);
        // the status step and the MP drain: the tail jump of formula 28 (ability 91) and formula 47's last call
        nint f56 = f28 + 0x9E + *(int*)(f28 + 0x9A), f47 = exe.Find("48 83 EC 28 E8 ?? ?? ?? ?? 85 C0 75 34 48 8B 05 ?? ?? ?? ?? 0F B6 48 3E");
        if (f56 - b != 0x30698C) log($"Performer: status step at 0x{f56 - b:X} (expected 0x30698C).", true);
        _f56 = hooks.CreateWrapper<VoidFn>((long)f56, out _);
        if (f47 != 0) _drainMp = hooks.CreateWrapper<VoidFn>((long)(f47 + 0x41 + *(int*)(f47 + 0x3D)), out _);
        _f28 = hooks.CreateHook<VoidFn>(_f28Fn = OnSong, (long)f28).Activate();
        _f29 = hooks.CreateHook<VoidFn>(_f29Fn = OnDance, (long)f29).Activate();
        keep.Add(_f28); keep.Add(_f29);
        if (crit != 0) { _crit = hooks.CreateHook<VoidFn>(_critFn = OnCrit, (long)crit).Activate(); keep.Add(_crit); }
        if (ch != 0) { _charge = hooks.CreateHook<ChargeFn>(_chargeFn = OnCharge, (long)ch).Activate(); keep.Add(_charge); }
        nint mb = exe.Find(MoveBonusSig);
        if (mb != 0) { _moveBonus = hooks.CreateHook<MoveBonusFn>(_moveBonusFn = OnMoveBonus, (long)mb).Activate(); keep.Add(_moveBonus); }
        else log("Performer: Move/Jump bonus step not found - Swift Feet (488) still gives Movement +3's +3 Move.", true);
        nint gr = exe.Find(GetRecSig);
        _turnSlot = (int*)(b + TurnSlotRva);
        if (gr != 0) { _rec = hooks.CreateHook<RecFn>(_recFn = OnGetRec, (long)gr).Activate(); keep.Add(_rec); }
        else log("Performer: ability record reader not found - no +2 range for the Performer job.", true);
        if (ts != 0) { _turn = hooks.CreateHook<TurnStartFn>(_turnFn = OnTurnStart, (long)ts).Activate(); keep.Add(_turn); }
        nint dlg = exe.Find(DialogSig); // probe: which battle dialog row is the "cancels the performance" notice
        if (dlg != 0) { _dialog = hooks.CreateHook<DialogFn>(_dialogFn = OnDialog, (long)dlg).Activate(); keep.Add(_dialog); }
        log($"Performer: songs/dances reworked (0x{f28 - b:X}, 0x{f29 - b:X}); Finale {(crit != 0 ? "on" : "off")}, " +
            $"song-during-dance {(ch != 0 ? "on (untested)" : "off")}, Swift Feet {(ts != 0 ? "on" : "off")}.", false);
    }

    /// <summary>2.39.1 (Regabond): the Performer job (91/92) reaches 2 tiles farther with every Perform ability (86..99).
    /// The working records are shared by all units, so their range bytes are raised while the unit in play (the acting
    /// unit, else the turn unit) is a Performer and put back when it isn't; they are only written when that changes.</summary>
    private static byte* OnGetRec(uint id)
    {
        byte* r = _rec!.OriginalFunction(id);
        try
        {
            if (_actionTable == null) return r;
            if (!_rangesRead)
            {
                if (id > 367 || r == null) return r; // the working copy is built by the first call
                for (int i = 0; i < BaseRange.Length; i++) BaseRange[i] = _actionTable[(PerformFirst + i) * 20];
                _rangesRead = true;
            }
            if (id < PerformFirst || id > PerformLast) return r;
            byte* u = *_attacker;
            if (u == null || Slot(u) < 0) { int t = *_turnSlot; u = t >= 0 && t < 21 ? Unit(t) : null; }
            if (u != null && (u[UStatus] & 0x01) != 0) // a battle resumed mid-turn skips our turn start: note the dance here,
            {                                        // while the Perform list is read and before a song replaces +0x1A2
                int ds = Slot(u); ushort c = *(ushort*)(u + UCharged);
                if (ds >= 0 && ds < DanceOf.Length && c >= 93 && c <= 99) DanceOf[ds] = c;
            }
            bool up = u != null && u[1] != 0xFF && (u[3] == 91 || u[3] == 92);
            if (up != _rangesUp)
            {
                _rangesUp = up;
                for (int i = 0; i < BaseRange.Length; i++)
                    if (BaseRange[i] != 0) _actionTable[(PerformFirst + i) * 20] = (byte)(BaseRange[i] + (up ? PerformerRange : 0));
                if (!_rangesLogged) { _rangesLogged = true; Log("Perform ranges +2 for Performers: switching works (logged once; the AI flips it many times a turn)"); }
            }
        }
        catch { }
        return r;
    }

    private static bool _rangesLogged;
    private static bool Trial => *ReactionHooks.AutoPtr != 0;
    private static byte* Unit(int i) => ReactionHooks.Units + i * 0x200;
    private static int Slot(byte* u) { long d = u - ReactionHooks.Units; return d >= 0 && d < 21 * 0x200 && d % 0x200 == 0 ? (int)(d / 0x200) : -1; }
    private static bool Present(byte* u) => u[1] != 0xFF && (u[UStatus] & 0x60) == 0;
    private static bool Allies(byte* a, byte* b) => (a[UTeam] & 0x30) == (b[UTeam] & 0x30);
    private static int Dist(byte* a, byte* b) => Math.Abs(a[UX] - b[UX]) + Math.Abs(a[UY] - b[UY]);
    private static void Log(string s) { if (BattleLog.On) BattleLog.Write("performer: " + s); }

    private static bool Landed(out byte* r)
    {
        r = *_result;
        return !Trial && r != null && r[0] != 0;
    }

    private static void BraveOrFaith(byte* r, bool raise, string what)
    {
        bool faith = Random.Shared.Next(2) == 1;
        r[faith ? 0x19 : 0x18] = (byte)(Step | (raise ? 0x80 : 0)); r[0x27] |= 1;
        Log($"{what}: {(faith ? "Faith" : "Brave")} {(raise ? "+" : "-")}{Step}");
    }

    private static void OnSong()
    {
        _f28!.OriginalFunction();
        try
        {
            byte* a = *_attacker; int sa = a != null ? Slot(a) : -1;
            // The game runs this once per target and picks the formula from the charged ability, so the dance
            // goes back only at the next dance tick (OnCharge) or turn start - seen live: putting it back here
            // turned the song's later targets into Slow Dance targets.
            if (!Trial && sa >= 0 && sa < SongDone.Length && PendingDance[sa] != 0) SongDone[sa] = true;
            // Finale carries no CT change in the forecast either (the preview showed "CT = 100"), nor in the AI's trials.
            if (*_ability == 92 && *_result != null) { byte* f = *_result; f[0x15] = 0; f[0x27] &= 0xFE; }
            if (!Landed(out byte* r)) return;
            byte* t = *_target;
            switch (*_ability)
            {
                case 86: // Seraph Song: HP or MP, at random per target (Regabond, 2026-12-29; was HP if hurt, else MP)
                    // 2.40.x healing pass (Regabond: 1.5-2 hits): HP MA x 6, MP MA x 3 (was MA + 20, MP MA + 10)
                    int amount = *_a * SeraphHp;
                    if (t != null && Random.Shared.Next(2) == 0)
                    { *(short*)(r + 8) = (short)amount; *(short*)(r + 0xC) = 0; r[0x27] = (byte)((r[0x27] & ~0x10) | 0x40); Log($"Seraph Song HP +{amount}"); }
                    else { *(short*)(r + 0xC) = (short)(*_a * SeraphMp); Log($"Seraph Song MP +{*(short*)(r + 0xC)}"); }
                    break;
                case 89: r[0x16] = 0; BraveOrFaith(r, true, "Battle Chant"); break;
                case 92:
                    // No CT change at all: with only +0x15 cleared the CT kind bit (0x27 & 0x01) still went through,
                    // and Regabond saw a charging Black Mage's spell fizzle after Finale (2026-12-29). Spells keep charging.
                    Log($"Finale result: ct 0x{r[0x15]:X2} kind 0x{r[0x27]:X2} add {r[0x1D]:X2}{r[0x1E]:X2}{r[0x1F]:X2}{r[0x20]:X2}{r[0x21]:X2} remove {r[0x22]:X2}{r[0x23]:X2}{r[0x24]:X2}{r[0x25]:X2}{r[0x26]:X2}" +
                        (t != null ? $"; target status 0x{t[UStatus]:X2}" : ""));
                    r[0x15] = 0; r[0x27] &= 0xFE;
                    for (int k = 0x1D; k <= 0x26; k++) r[k] = 0; // no status added or removed (a charge must survive)
                    int s = t != null ? Slot(t) : -1;
                    if (s >= 0) { CritNext[s] = true; Log($"Finale: unit {s}'s next weapon attack is a critical"); }
                    break;
            }
        }
        catch (Exception e) { Log($"song error {e.Message}"); }
    }

    private static void OnDance()
    {
        _f29!.OriginalFunction();
        try
        {
            if (!Landed(out byte* r)) return;
            byte* t = *_target;
            switch (*_ability)
            {
                case 93: // Witch Hunt: 15% of max MP, drained
                    if (t == null || _drainMp == null) break;
                    int mp = Math.Max(1, *(ushort*)(t + UMaxMp) * 15 / 100);
                    *(short*)(r + 0xA) = 0; *(short*)(r + 6) = (short)mp; r[0x27] = 0x80;
                    _drainMp(); // moves +6 to MP damage and gives the performer the MP
                    Log($"Witch Hunt drains {mp} MP");
                    break;
                case 95: // Slow Dance
                    r[0x14] = 0;
                    if (Random.Shared.Next(4) == 0) { r[0x15] = 25; Log("Slow Dance CT -25"); }
                    else { _f56!(); Log("Slow Dance status (Sleep/Stop/Slow)"); }
                    break;
                case 96: r[0x16] = 0; r[0x19] = 0x80 | Step; Log($"Magick Melody Faith +{Step}"); break;
                case 97: r[0x17] = 0; BraveOrFaith(r, false, "Heathen Frolick"); break;
                case 99: r[0x15] = 0; _f56!(); Log("Last Waltz Doom"); break;
            }
        }
        catch (Exception e) { Log($"dance error {e.Message}"); }
    }

    private static void OnCrit()
    {
        _crit!.OriginalFunction();
        try
        {
            if (Trial) return;
            byte* a = *_attacker, r = *_result;
            int s = a != null ? Slot(a) : -1;
            if (s < 0 || !CritNext[s] || r == null) return;
            CritNext[s] = false;
            if (r[1] == 0) { r[1] = 1; *_a = (ushort)(*_a + *_a / 2); }
            Log($"Finale: unit {s} lands its critical");
        }
        catch { }
    }

    private static readonly ushort[] DanceOf = new ushort[32]; // battle slot -> the dance it is performing
    private static readonly ushort[] PendingDance = new ushort[32];
    private static readonly bool[] SongDone = new bool[32];
    private static readonly long[] PendingAt = new long[32];
    private static byte* _actionTable; // the game's working action records (0x78B2E0, 20 bytes each, charge time +12)

    /// <summary>Songs (86..92). 2.39.1 (Regabond, 2026-12-29 08:47): a song keeps a dance going for any unit using
    /// Perform abilities; every other action ends the dance, the Performer's included.</summary>
    private static bool Song(int id) => id >= 86 && id <= 92;

    private static void RestoreDance(byte* u, int slot)
    {
        *(ushort*)(u + UCharged) = PendingDance[slot];
        Log($"action done: unit {slot} back to its dance ({PendingDance[slot]})");
        PendingDance[slot] = 0; SongDone[slot] = false;
    }

    private static void OnCharge(byte* u, int state)
    {
        try
        {
            if (!Trial && u != null && (u[UStatus] & 0x01) != 0) // Performing
            {
                ushort charged = *(ushort*)(u + UCharged), now = *_ability;
                int slot = Slot(u);
                Log($"charge state {state & 0xFF} for unit {slot}: performing {charged}, current ability {now}");
                if (slot >= 0 && slot < DanceOf.Length)
                {
                    // The song's own setup calls this with state 255 right after the clear: put the dance back only
                    // once the song has landed (the next call is the dance tick, which reads +0x1A2 after this).
                    // An action's own setup can call this again within a few ms; a later call (the dance tick) is safe.
                    if (PendingDance[slot] != 0 && (SongDone[slot] || Environment.TickCount64 - PendingAt[slot] > 300))
                    { RestoreDance(u, slot); charged = *(ushort*)(u + UCharged); }
                    if (charged >= 93 && charged <= 99) DanceOf[slot] = charged;
                    // Seen live (2.39.0): by the time a song asks for the clear, the song has already replaced the
                    // charged ability (+0x1A2). Putting the dance back here made the game run the dance instead of the
                    // song, so skip the clear now and put the dance back once the song lands (OnSong).
                    if ((byte)state == 0 && Song(now) && DanceOf[slot] != 0)
                    {
                        PendingDance[slot] = DanceOf[slot]; PendingAt[slot] = Environment.TickCount64;
                        Log($"song {now} while dancing: the dance ({DanceOf[slot]}) goes on");
                        return;
                    }
                    if ((byte)state == 0) DanceOf[slot] = 0;
                }
            }
        }
        catch { }
        _charge!.OriginalFunction(u, state);
    }

    /// <summary>Swift Feet sits on 488 (Movement +3): hold back the +0x9C bit 0x20 while the game adds the Move bonus.</summary>
    private static void OnMoveBonus(byte* u, int keep)
    {
        bool hide = false;
        try { hide = u != null && *(ushort*)(u + UMoveAbility) == SwiftFeet && (u[0x9C] & 0x20) != 0; } catch { }
        if (hide) u[0x9C] &= 0xDF;
        _moveBonus!.OriginalFunction(u, keep);
        if (hide) u[0x9C] |= 0x20;
    }

    public static bool HurtAllies; // Tests\hurtallies.txt (2.40.x test setup)
    public static bool EncoreApply; // Tests\encoreapply.txt: Encore Step applies each ally's record itself (untested)
    private static int OnTurnStart(int ct, nint unit)
    {
        int res = _turn!.OriginalFunction(ct, unit);
        try { StandFast.TurnStart((byte*)unit); } catch { } // 2.40.x: Stand Fast's brace ends at the unit's next turn
        if (Trial) return res;
        ZodiacMarks.TurnStart((byte*)unit); // N7 / Z1: compatibility squares with this unit
        try
        {
            if (_swiftSlot >= 0) // the last bonus ends with that unit's turn
            {
                byte* o = Unit(_swiftSlot);
                if (o[UMove] == _swiftMove) o[UMove]--;
                _swiftSlot = -1;
            }
            if (_encore.Count > 0) EncoreCheck();
            byte* u = (byte*)unit; int s = Slot(u);
            if (s < 0 || !Present(u)) return res;
            if (HurtAllies && s >= 16 && s <= 20 && *(ushort*)(u + UHp) == *(ushort*)(u + UMaxHp))
            {   // Tests\hurtallies.txt: a player unit starting its turn at full HP drops to 70% (battle copy only), so Encore
                // Step and healing have someone to heal
                *(ushort*)(u + UHp) = (ushort)Math.Max(1, *(ushort*)(u + UMaxHp) * 7 / 10);
                Log($"test: unit {s} HP set to {*(ushort*)(u + UHp)} (hurtallies.txt)");
            }
            for (int k = 0; k < 21; k++) if (PendingDance[k] != 0) RestoreDance(Unit(k), k); // the action is over by now
            { ushort c = *(ushort*)(u + UCharged); if ((u[UStatus] & 0x01) != 0 && c >= 93 && c <= 99) DanceOf[s] = c; } // also after a reload
            for (int k = 0; k < 21; k++)
            {
                byte* p = Unit(k);
                if (SwiftFeet == 0 || k == s || !Present(p) || !Allies(p, u) || *(ushort*)(p + UMoveAbility) != SwiftFeet || Dist(p, u) > 2) continue;
                u[UMove]++; _swiftSlot = s; _swiftMove = u[UMove];
                Log($"Swift Feet: unit {s} Move +1 (Performer unit {k})");
                break;
            }
        }
        catch { }
        return res;
    }

    /// <summary>From BraveStacks' per-unit apply, after the game applied it. The acting unit's own result is applied
    /// last, so a song sung mid-dance is over by then: the dance goes back now, and the turn list shows it again.</summary>
    public static void AfterApply(int slot, int actor)
    {
        try
        {
            if (Trial || slot != actor || slot < 0 || slot >= SongDone.Length || PendingDance[slot] == 0 || !SongDone[slot]) return;
            RestoreDance(Unit(slot), slot);
        }
        catch { }
    }

    // Encore Step heals ride each ally's own result record (+0x1BE), as the after-move step writes Lifefont into the
    // mover's, so the game shows its green number. Test (2.40.0): if the game doesn't apply an ally's record after a
    // move, the next turn start heals it directly and logs "fallback".
    private sealed class EncoreHeal { public int Slot, Hp0, Heal; }
    private static readonly List<EncoreHeal> _encore = new();
    private const int UResult = 0x1BE;

    /// <summary>Encore Step, from the after-move step (MoveHooks).</summary>
    public static void AfterMove(byte* u)
    {
        if (_f28 == null || u == null || Trial || *(ushort*)(u + UMoveAbility) != EncoreStep) return;
        try
        {
            for (int k = 0; k < 21; k++)
            {
                byte* o = Unit(k);
                if (o == u || !Present(o) || !Allies(o, u) || Dist(o, u) > 2) continue;
                int max = *(ushort*)(o + UMaxHp), hp = *(ushort*)(o + UHp), heal = Math.Min(max - hp, Math.Max(1, max / 20));
                if (heal <= 0) continue;
                byte* r = o + UResult;
                if (r[0x27] == 0)
                {
                    r[0] = 1; *(short*)(r + 8) = (short)heal; r[0x27] = 0x40;
                    if (EncoreApply && *(short*)(r + 0x2C) == 0) *(short*)(r + 0x2C) = 100; // as the caster path sets it
                    _encore.Add(new EncoreHeal { Slot = k, Hp0 = hp, Heal = heal });
                    Log($"Encore Step: unit {k} +{heal} HP (in its result record)");
                    if (EncoreApply) ApplyNow(k, o);
                }
                else { *(ushort*)(o + UHp) = (ushort)(hp + heal); Log($"Encore Step: unit {k} +{heal} HP (record busy: direct)"); }
            }
        }
        catch { }
    }

    // Test switch: apply the ally's record now with the game's own routine, the way the caster routine does for the actor
    // (target and record globals pointed at the unit, then Battle_ApplyResult(slot)). The globals are put back after.
    private static void ApplyNow(int k, byte* o)
    {
        var f = GeomancerInnate.ApplyResult;
        if (f == null || GeomancerInnate.TargetPtr == null || GeomancerInnate.RecordPtr == null || GeomancerInnate.SlotByte == null) return;
        nint t0 = *GeomancerInnate.TargetPtr, r0 = *GeomancerInnate.RecordPtr; byte s0 = *GeomancerInnate.SlotByte;
        int hp0 = *(ushort*)(o + UHp);
        try
        {
            *GeomancerInnate.TargetPtr = (nint)o; *GeomancerInnate.RecordPtr = (nint)(o + UResult); *GeomancerInnate.SlotByte = (byte)k;
            f(k);
        }
        finally { *GeomancerInnate.TargetPtr = t0; *GeomancerInnate.RecordPtr = r0; *GeomancerInnate.SlotByte = s0; }
        Log($"Encore Step: unit {k} record applied by the game's routine (HP {hp0} -> {*(ushort*)(o + UHp)}) [encoreapply.txt]");
    }

    private static void EncoreCheck()
    {
        foreach (var e in _encore)
        {
            byte* o = Unit(e.Slot); byte* r = o + UResult; int hp = *(ushort*)(o + UHp);
            if (hp > e.Hp0) { Log($"Encore Step: unit {e.Slot} heal was applied by the game ({e.Hp0} -> {hp})"); continue; }
            if ((r[0x27] & 0x40) != 0 && *(short*)(r + 8) == e.Heal) { r[0x27] &= 0xBF; *(short*)(r + 8) = 0; if (r[0x27] == 0) r[0] = 0; }
            if (Present(o)) *(ushort*)(o + UHp) = (ushort)Math.Min(*(ushort*)(o + UMaxHp), hp + e.Heal);
            Log($"Encore Step: unit {e.Slot} fallback +{e.Heal} HP (the game didn't apply the record)");
        }
        _encore.Clear();
    }
}
