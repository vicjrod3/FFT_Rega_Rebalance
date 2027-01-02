using System.Runtime.InteropServices;
using System.Text;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Missions for random battles (Regabond 2026-12-31: "R1 through R10 sound great to do"; research/encounter_missions.md).
/// About 1 random battle in 3 (Regabond 2026-12-31) gets one primary mission, picked when the battle loads; the game's own rules and screens do
/// the rest (skeewirt/fft-tic-reference, CC BY 4.0):
/// <list type="bullet">
/// <item>R1 Defeat the leader: one enemy gets the key-unit bits (entry byte 24 |= 3). Battle_CheckOutcome ends the battle
/// as won when a key enemy is down. It is 2 levels higher and wears the game's boss marker (unit flag +504 bit 4,
/// target_boss: the 'TargetBoss' marker, a stop of the opening camera tour, the turn panel's tag).</item>
/// <item>R2 Protect the VIP: one enemy unit becomes an AI-run ally (team 0, no control bit) with the key bits, so its KO
/// loses the battle. It carries the rescue marker (bit 2, target_rescue) under an objective row that shows targets, and
/// the enemy AI scores it at half worth (AiTuning's AI2 cave), so enemies hit it when it's exposed but prefer
/// fighters.</item>
/// <item>R3 Survive: hold out for <see cref="SurviveTurns"/> turns of the party's first unit to act; enemies are 2 levels
/// higher.</item>
/// <item>R6 Rout: the battle is won once half of the enemies on the field are down.</item>
/// </list>
/// The objective banner (BattleStart_ObjectiveTask: event opcode 0x78, mode 8 + row) shows the mission line: a stub at the
/// row read swaps row 0 ("Defeat all enemies!") for the mission's row, and a hook on BattleObjective_GetText gives that
/// row the mission's text. Event-driven: one battle-load call, one call per action (the outcome check), one per turn
/// start, one per objective text; nothing per frame. Missions skip story battles and Rendezvous. Tests\nomissions.txt
/// turns all of it off; Tests\nomission_r1.txt (r2, r3, r6) one mission; Tests\missionsalways.txt gives every random
/// battle a mission (for the P1/P2 probes). A battle resumed from a mid-battle save keeps its key units, but the banner
/// text goes back to the stock line.
/// </summary>
internal static unsafe class Missions
{
    private const int UnitSize = 40, Units = 0x1853CE0, URec = 0x200, UFlags = 504, USide = 0x1EE;
    private const int BannerWaitRva = 0x2CA58B; private const byte BannerFrames = 240;
    private const int ObjRead = 0x2CA3E9, GetTextRva = 0xFB5B0, PlaceRva = 0x27128C, OutcomeRva = 0x30FC00;
    private static readonly byte[] ObjReadOrig = { 0x8B, 0x3C, 0xD0, 0x83, 0xEF, 0x08 };            // mov edi,[rax+rdx*8]; sub edi,8
    private static readonly byte[] GetTextOrig = { 0x48, 0x89, 0x5C, 0x24, 0x18, 0x57, 0x48, 0x83, 0xEC, 0x20 };
    private static readonly byte[] PlaceOrig = { 0x48, 0x8B, 0xC4, 0x4C, 0x89, 0x48, 0x20, 0x4C, 0x89, 0x40, 0x18 };
    private static readonly byte[] OutcomeOrig = { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x7C, 0x24, 0x10, 0x41, 0x57 };
    private const int ClaimRva = 0x2731E8, SceneList = 0xD3A410;           // ScenePreview_ClaimForUnit, the scene object list head
    private static readonly byte[] ClaimOrig = { 0x48, 0x83, 0xEC, 0x28, 0xE8 };
    private const string TurnStartSig = "48 89 5C 24 08 57 48 83 EC 20 48 8D 9A BE 01 00 00 48 8B FA 48 8B CB E8";
    public const int HoldTurns = 4, SurviveTurns = 6, OneIn = 3, ProtectRow = 6;   // row 6 ("Protect the chocobo!") shows targets

    [Function(CallingConventions.Microsoft)] public delegate nint GetTextFn(uint id, int* style);
    [Function(CallingConventions.Microsoft)] public delegate int PlaceFn(nint entries, nint a2, nint dwords, nint rows);
    [Function(CallingConventions.Microsoft)] public delegate int OutcomeFn();
    [Function(CallingConventions.Microsoft)] public delegate int TurnStartFn(int ct, nint unit);
    [Function(CallingConventions.Microsoft)] public delegate long ClaimFn(short key);
    private static ClaimFn? _claim;
    // SceneUnit_Release (fft-tic-reference, 0x14026E0F4): frees a drawn unit's scene unit and unlinks its node; event opcode
    // 0x3E (take a unit off) calls it, then sets the record's slot byte to 0xFF and its on-field byte to 0 (parked).
    private const int ReleaseRva = 0x26E0F4;
    private static readonly byte[] ReleaseOrig = { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x0F, 0xB6, 0x41, 0x08 };
    [Function(CallingConventions.Microsoft)] public delegate void ReleaseFn(nint node);
    private static ReleaseFn? _release;
    private static bool _reinforce;
    internal static bool EnemiesOneHp;
    public const int WaveTurn = 3, WaveSize = 2;
    private static IHook<GetTextFn>? _getText; private static GetTextFn? _getTextFn;
    private static IHook<PlaceFn>? _place; private static PlaceFn? _placeFn;
    private static IHook<OutcomeFn>? _outcome; private static OutcomeFn? _outcomeFn;
    private static IHook<TurnStartFn>? _turn; private static TurnStartFn? _turnFn;

    public enum Kind { None, Leader, Vip, Survive, Rout, Treasure, Hold }
    public static bool On { get; private set; }
    private static readonly List<Kind> Enabled = new();
    private static bool _always;
    private static readonly Random Rng = new();
    private static nint _b;
    private static int* _override;                 // the row the banner shows instead of row 0 (0 = none)
    private static readonly Dictionary<string, nint> Texts = new();

    // this battle
    private static Kind _kind;
    private static int _row, _slot = -1, _turns, _turnUnit = -1, _startEnemies;
    private static nint _text, _menuText, _bannerText;
    private static bool _turnsStarted;
    private static readonly List<int> _wave = new();
    private static bool _waveDue, _survived;
    private static int _lastTurn = -1;

    // Secondary objectives R7-R9 (research/encounter_missions.md): a bonus on top of the win, rolled on its own.
    public enum Bonus { None, NoKo, Quick, LeaderFirst, Spare, Reach }
    public const int BonusOneIn = 3, NoKoGilPercent = 25, QuickJp = 100;
    private static readonly List<Bonus> BonusEnabled = new();
    private static bool _bonusAlways;
    private static Bonus _bonus;
    private static bool _bonusLost, _leaderFirst;
    private static int _quickTurns, _gilStart = -1;
    private static bool _noKoOwed;
    private static int _lastEncounter;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, string modDir, Action<string, bool> log, List<object> keep)
    {
        string tests = Path.Combine(modDir, "Tests");
        RamzaHp = File.Exists(Path.Combine(tests, "ramzahp.txt"));
        if (RamzaHp) log("Test: Ramza's max HP x5 (up to 9999 with Tests\\hpcap.txt, else 999) in every battle (Tests\\ramzahp.txt).", true);
        if (File.Exists(Path.Combine(tests, "nomissions.txt"))) { log("Missions: off (Tests\\nomissions.txt).", false); return; }
        _b = b;
        foreach (var (k, f) in new[] { (Kind.Leader, "r1"), (Kind.Vip, "r2"), (Kind.Survive, "r3"), (Kind.Rout, "r6"), (Kind.Treasure, "r5"), (Kind.Hold, "r14") })
            if (!File.Exists(Path.Combine(tests, $"nomission_{f}.txt"))) Enabled.Add(k);
        // test: Tests\missionkind.txt names one kind (e.g. "Treasure") that every mission roll takes
        try { string mk = Path.Combine(tests, "missionkind.txt"); if (File.Exists(mk) && Enum.TryParse<Kind>(File.ReadAllText(mk).Trim(), true, out var only) && only != Kind.None) { Enabled.Clear(); Enabled.Add(only); } } catch { }
        _always = File.Exists(Path.Combine(tests, "missionsalways.txt"));
        _reinforce = !File.Exists(Path.Combine(tests, "noreinforcements.txt"));
        EnemiesOneHp = File.Exists(Path.Combine(tests, "enemies1hp.txt"));
        if (EnemiesOneHp) log("TEST: enemies1hp.txt - every enemy drops to 1 HP at each turn start.", true);
        if (!File.Exists(Path.Combine(tests, "nobonus.txt")))
            foreach (var (k, f) in new[] { (Bonus.NoKo, "r7"), (Bonus.Quick, "r8"), (Bonus.LeaderFirst, "r9"), (Bonus.Spare, "r10"), (Bonus.Reach, "r4") })
                if (!File.Exists(Path.Combine(tests, $"nobonus_{f}.txt"))) BonusEnabled.Add(k);
        _bonusAlways = File.Exists(Path.Combine(tests, "bonusalways.txt"));
        if (!Same(b + ObjRead, ObjReadOrig) || !Same(b + GetTextRva, GetTextOrig) || !Same(b + PlaceRva, PlaceOrig) || !Same(b + OutcomeRva, OutcomeOrig))
        { log("Missions: left off - the game's code isn't the stock code (another mod or a game update).", true); return; }
        if (_reinforce && Same(b + ClaimRva, ClaimOrig)) _claim = hooks.CreateWrapper<ClaimFn>((long)(b + ClaimRva), out _);
        else if (_reinforce) { _reinforce = false; log("Missions: reinforcements left off - unexpected bytes at the reveal routine.", true); }
        if (Same(b + ReleaseRva, ReleaseOrig)) _release = hooks.CreateWrapper<ReleaseFn>((long)(b + ReleaseRva), out _);
        nint turnStart = exe.Find(TurnStartSig);
        if (turnStart == 0) { log("Missions: left off - the turn-start routine wasn't found.", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x80);
        if (cave == 0) { log("Missions: left off - no memory near the game's code.", true); return; }
        _override = (int*)(cave + 0x40);
        *_override = 0;
        var a = new LookPoolWide.Asm(cave);
        a.Raw(ObjReadOrig);                                    // mov edi,[rax+rdx*8]; sub edi,8 (edi = the objective row)
        a.Raw(0x85, 0xFF);                                     // test edi, edi
        a.Raw(0x75, 0x06);                                     // jnz +6 (a story row: keep it)
        a.Raw(0x8B, 0x3D);                                     // mov edi, [override]
        a.Raw(BitConverter.GetBytes(checked((int)((long)(cave + 0x40) - (long)(a.Here + 4)))));
        a.Jmp(b + ObjRead + ObjReadOrig.Length);
        a.Done();
        LookPoolWide.JumpTo(b + ObjRead, ObjReadOrig.Length, cave);
        _getText = hooks.CreateHook<GetTextFn>(_getTextFn = OnGetText, (long)(b + GetTextRva)).Activate();
        _place = hooks.CreateHook<PlaceFn>(_placeFn = OnPlace, (long)(b + PlaceRva)).Activate();
        _outcome = hooks.CreateHook<OutcomeFn>(_outcomeFn = OnOutcome, (long)(b + OutcomeRva)).Activate();
        _turn = hooks.CreateHook<TurnStartFn>(_turnFn = OnTurnStart, (long)turnStart).Activate();
        keep.Add(_getText); keep.Add(_place); keep.Add(_outcome); keep.Add(_turn);
        // Regabond 2027-01-01 "extend the objective banner timing to 4 seconds": BattleStart_ObjectiveTask waits 60 frames
        // (mov ebx, 3Ch at 0x2CA58B, one frame per loop) before it moves on; 240 frames = 4 s. Tests\\nobannerwait.txt.
        if (!File.Exists(Path.Combine(tests, "nobannerwait.txt")))
        {
            if (Same(b + BannerWaitRva, new byte[] { 0xBB, 0x3C, 0x00, 0x00, 0x00 })) { LookPoolWide.Write(b + BannerWaitRva + 1, new byte[] { BannerFrames }); log($"Objective banner: stays {BannerFrames} frames (was 60).", false); }
            else log("Objective banner: wait left as it is - unexpected bytes.", true);
        }
        if (BonusEnabled.Count > 0 && ExtraSpoils.On)
        {
            ExtraSpoils.GilHooks.Add(OnVictoryGil);
            ExtraSpoils.Providers.Add(LeaderSpoils);
            log($"Mission bonuses (untested): {(_bonusAlways ? "every" : $"1 in {BonusOneIn}")} random battle gets one of {string.Join(", ", BonusEnabled)} " +
                $"(no KO: +{NoKoGilPercent}% gil; quick win: +{QuickJp} GJP each; leader first: a piece of its gear).", false);
        }
        else if (BonusEnabled.Count > 0) log("Mission bonuses: left off - the victory list hook isn't there.", true);
        On = true;
        log($"Missions (untested): {(_always ? "every" : $"1 in {OneIn}")} random battle gets one of {string.Join(", ", Enabled)}" +
            (_reinforce ? $"; R13 reinforcements ({WaveSize}) with Leader (at half HP) and Survive (party turn {WaveTurn})." : "."), false);
    }

    /// <summary>Called once per battle load with this battle's 16 entries, after Hard's edits.</summary>
    public static void Apply(byte* e, int key)
    {
        DenReturns.LoadedKey = key;
        if (!On) return;
        _ramzaDone = false;
        _kind = Kind.None; _turnsStarted = false; _row = 0; _slot = -1; _turns = 0; _turnUnit = -1; _startEnemies = 0; _text = 0;
        _wave.Clear(); _waveDue = false; _survived = false; _lastTurn = -1; _hold = 0; _holdAt = (-1, -1); _held = false; _menuRest = null;
        ZodiacMarks.HoldTile = -1;
        _bonus = Bonus.None; _bonusLost = false; _leaderFirst = false; _quickTurns = 0; _noKoOwed = false;
        _gilStart = GilLog.Current; _found = 0; _lost = 0; _treasureWon = false; _fieldChests.Clear(); _chests.Clear();
        *_override = 0;
        GameFiles.Run();
        if (e == null || !RandomSquads.IsRandomPlace(key)) return;
        // a random battle continued from a mid-battle save has no new world-map encounter: no mission, bonus or chests
        // (2027-01-01: a Continue rolled a treasure hunt again and slew 3 of the resumed battle's units)
        if (Weather.EncounterHooked && Weather.Encounters == _lastEncounter)
        { if (BattleLog.On) BattleLog.Write($"mission: battle {key} continued from a save - no mission"); return; }
        _lastEncounter = Weather.Encounters;
        if (Enabled.Count > 0 && (_always || Rng.Next(OneIn) == 0))
        {
            var kinds = new List<Kind>(Enabled);
            while (kinds.Count > 0 && _kind == Kind.None)
            {
                Kind k = kinds[Rng.Next(kinds.Count)];
                kinds.Remove(k);
                if (Set(e, k)) _kind = k;
            }
            if (_kind != Kind.None)
            {
                *_override = _row;
                if (_reinforce && _kind is Kind.Leader or Kind.Survive) Hide(e);
                if (BattleLog.On) BattleLog.Write($"mission: battle {key}: {_kind}{(_slot >= 0 ? $" (entry {_slot})" : "")}, banner row {_row}" +
                                                  (_wave.Count > 0 ? $", reinforcements: entries {string.Join(",", _wave)}" : ""));
            }
        }
        if (BonusEnabled.Count > 0 && (_bonusAlways || Rng.Next(BonusOneIn) == 0))
        {
            var fit = BonusEnabled.Where(k => k switch
            {
                Bonus.LeaderFirst => _kind == Kind.Leader && e[_slot * UnitSize + 0x0A] < 0x5E,
                // R10 needs a battle that can end with foes still up (a mission win) and a human foe to spare
                Bonus.Reach => _kind != Kind.Treasure,
                Bonus.Spare => _kind is Kind.Leader or Kind.Survive or Kind.Rout or Kind.Treasure &&
                               Spots(e).Any(l => l.Any(u => !_fieldChests.Contains(u) && !_wave.Contains(u) && e[u * UnitSize] is 0x80 or 0x81)),
                _ => true
            }).ToList();
            if (fit.Count > 0)
            {
                _bonus = fit[Rng.Next(fit.Count)];
                // R4 (Regabond 2027-01-01: "R4 should be a bonus"): one more chest behind the enemy lines, made as the
                // treasure hunt's are; opening it is the reward (the gear inside). No room for it: no bonus this battle
                if (_bonus == Bonus.Reach && !MakeChests(e, Spots(e), 1, true)) _bonus = Bonus.None;
                if (_bonus == Bonus.Quick)
                {   // Regabond 2027-01-01 "define Win Fast": the limit is set here and shown; enemies = the spots that field one
                    int foes = Spots(e).Count(l => !l.Any(u => _fieldChests.Contains(u) || _wave.Contains(u)));
                    _quickTurns = Math.Max(4, foes + 2);
                }
                string line = _bonus switch { Bonus.Reach => "open the chest behind their lines", Bonus.NoKo => "nobody falls", Bonus.Quick => $"win within {_quickTurns} turns", Bonus.Spare => "spare a foe", _ => "leader falls first" };
                string head = _kind == Kind.None ? "Defeat all enemies!" : Marshal.PtrToStringUTF8(_text) ?? "";
                _text = Text($"{head}\nBonus: {line}");   // Regabond 2027-01-01: one part per line (one line was unreadable)
                if (BattleLog.On) BattleLog.Write($"mission bonus: battle {key}: {_bonus}");
            }
        }
        // W4: the weather and what it does, after any mission text
        string wt = Weather.BannerText(Weather.ThisBattle);
        if (wt.Length > 0)
        {
            string head = _text != 0 ? Marshal.PtrToStringUTF8(_text) ?? "" : "Defeat all enemies!";
            _text = Text($"{head}\n{wt}");
            if (BattleLog.On) BattleLog.Write($"mission: banner weather line \"{wt}\"");
        }
        // Regabond 2027-01-01: the battle menu's Objective box fits two lines, not three. Once the first turn starts, the
        // text reads at most two lines: the mission, then the bonus and the weather's short name.
        _menuText = 0; _bannerText = 0;
        if (_text != 0)
        {
            var lines = (Marshal.PtrToStringUTF8(_text) ?? "").Split('\n');
            // Regabond 2027-01-01 "blank spacing above and below so it fits nicer inside the banner": the start banner
            // gets an empty line above and below; the battle menu keeps the plain text
            // Regabond 2027-01-01: the weather line goes below the frame, after blank lines ("more line breaks so the
            // weather effects are listed under and outside of the banner")
            bool weatherLast = wt.Length > 0 && lines.Length > 1 && lines[^1] == wt;
            string inside = string.Join("\n", weatherLast ? lines[..^1] : lines);
            // the text is centred on the frame: as many blank lines above as the weather part takes below
            _bannerText = Text(weatherLast ? "\n\n\n\n" + inside + "\n\n\n\n" + wt : "\n" + inside + "\n");
            if (_kind == Kind.Hold) _menuRest = lines.Length > 1 ? (lines[1].StartsWith("Bonus:") ? lines[1] + (Weather.ShortName(Weather.ThisBattle) is { Length: > 0 } sw ? " \u00b7 " + sw : "") : lines[1]) : null;
            if (lines.Length > 2)
            {
                string w = Weather.ShortName(Weather.ThisBattle);
                string second = lines[1].StartsWith("Bonus:") ? lines[1] + (w.Length > 0 ? " \u00b7 " + w : "") : lines[1];
                _menuText = Text($"{lines[0]}\n{second}");
            }
        }
    }

    /// <summary>Random formations put pairs of coin-flip enemies (presence 0x40) on one tile, and the game drops the later
    /// record of two units on one tile (Unit_CheckSpawnTile). A spot is one tile's enemies; the count of spots is the
    /// count of enemies that stand on the field.</summary>
    private static List<List<int>> Spots(byte* e)
    {
        var spots = new List<List<int>>();
        for (int u = 0; u < 16; u++)
        {
            byte* x = e + u * UnitSize;
            if (x[0] == 0 || (x[24] & 0x30) != 0x10 || (x[24] & 0xC0) is not (0x80 or 0x40)) continue;
            var s = spots.Find(l => e[l[0] * UnitSize + 25] == x[25] && e[l[0] * UnitSize + 26] == x[26]);
            if (s == null) spots.Add(new List<int> { u }); else s.Add(u);
        }
        return spots;
    }

    /// <summary>Gives entry u its new byte 24 and parks the coin-flip enemies sharing its tile (presence 0x00: built, off
    /// the field), so u is the one that stands there.</summary>
    private static void Claim(byte* e, int u, byte b24)
    {
        byte* x = e + u * UnitSize;
        x[24] = b24;
        for (int v = 0; v < 16; v++)
        {
            if (v == u) continue;
            byte* y = e + v * UnitSize;
            if (y[0] != 0 && (y[24] & 0x30) == 0x10 && (y[24] & 0xC0) == 0x40 && y[25] == x[25] && y[26] == x[26])
                y[24] = (byte)(y[24] & 0x3F);
        }
    }

    /// <summary>R13: one enemy of each of the formation's last spots (not the leader's) is built hidden (presence 0xC0:
    /// built, look loaded, not placed, not counted) while at least 3 other spots stay on the field.</summary>
    private static void Hide(byte* e)
    {
        var spots = Spots(e);
        if (_slot >= 0) spots.RemoveAll(l => l.Contains(_slot) || e[l[0] * UnitSize + 25] == e[_slot * UnitSize + 25] && e[l[0] * UnitSize + 26] == e[_slot * UnitSize + 26]);
        for (int i = spots.Count - 1; i >= 0 && _wave.Count < WaveSize && spots.Count - _wave.Count > 3; i--)
        {
            int u = spots[i][0];
            Claim(e, u, (byte)((e[u * UnitSize + 24] & 0x3F) | 0xC0));
            _wave.Add(u);
        }
    }

    private static bool Set(byte* e, Kind k)
    {
        var spots = Spots(e);
        var foes = new List<int>();
        foreach (var l in spots) foes.AddRange(l);
        switch (k)
        {
            case Kind.Leader:
            {
                if (spots.Count < 3) return false;
                int best = -1;
                foreach (int u in foes)
                    if (best < 0 || Level(e[u * UnitSize + 3]) > Level(e[best * UnitSize + 3])) best = u;
                byte* x = e + best * UnitSize;
                Claim(e, best, (byte)((x[24] & 0x3C) | 0x80 | 0x03));   // always present, key unit
                if (x[3] >= 100 && x[3] <= 251) x[3] += 2;
                _slot = best; _row = 0; _text = Text("Defeat the leader!");
                return true;
            }
            case Kind.Vip:
            {
                if (spots.Count < 4) return false;
                int pick = -1;
                foreach (int u in foes)
                {
                    int j = e[u * UnitSize + 0x0A];
                    bool human = j >= 74 && j <= 93 || j == 160;
                    bool support = j is 75 or 79 or 84 or 74;
                    if (human && (pick < 0 || support)) { pick = u; if (support) break; }
                }
                if (pick < 0) return false;
                byte* x = e + pick * UnitSize;
                Claim(e, pick, 0x80 | 0x03);                          // present, team 0, AI-run (no control bit), key unit
                x[0x1E] = 0; x[0x1F] = 0;                             // no spoils from an ally
                _slot = pick; _row = ProtectRow; _text = Text("Protect the VIP!");
                return true;
            }
            case Kind.Survive:
            {
                if (spots.Count < 2) return false;
                foreach (int u in foes)
                {
                    byte* x = e + u * UnitSize;
                    if (x[3] >= 100 && x[3] <= 251) x[3] += 2;
                }
                _row = 0; _text = Text($"Survive {SurviveTurns} turns!");
                return true;
            }
            case Kind.Treasure:
                if (!MakeChests(e, spots, FieldChests, false)) return false;
                _row = 0; _text = Text($"Open all {FieldChests} treasure chests!");
                return true;
            case Kind.Hold:
            {
                // R14 (Regabond 2027-01-01 "Holding a tile for 4 turns could be a good objective"): one free ground tile
                // near the middle, a little toward the enemies, drawn with a yellow-green outline (the game's tile mark kind 9, ZodiacMarks)
                if (!ZodiacMarks.On || spots.Count < 2) return false;
                var t = HoldTileAt(e, spots);
                if (t.x < 0) return false;
                _holdAt = t;
                ZodiacMarks.HoldTile = t.x + t.y * *(byte*)(_b + MapSizeRva);
                _row = 0; _text = Text($"Hold the outlined tile for {HoldTurns} turns!");
                if (BattleLog.On) BattleLog.Write($"mission: hold the tile at ({t.x},{t.y}) for {HoldTurns} party turns");
                return true;
            }
            case Kind.Rout:
                if (spots.Count < 4) return false;
                _row = 0; _text = Text("Defeat half of the enemies!");
                return true;
        }
        return false;
    }

    private static int Level(byte v) => v >= 100 && v <= 253 ? v - 100 + 1000 : v == 0xFE || v == 0 ? 999 : v;

    private static nint Text(string s)
    {
        if (!Texts.TryGetValue(s, out nint p))
        {
            byte[] u = Encoding.UTF8.GetBytes(s + "\0");
            p = Marshal.AllocHGlobal(u.Length);
            Marshal.Copy(u, 0, p, u.Length);
            Texts[s] = p;
        }
        return p;
    }

    private static nint OnGetText(uint id, int* style)
    {
        if (_text != 0 && id == _row)
        {
            if (style != null) *style = 0;
            return _turnsStarted ? (_menuText != 0 ? _menuText : _text) : (_bannerText != 0 ? _bannerText : _text);
        }
        return _getText!.OriginalFunction(id, style);
    }

    /// <summary>After the game builds the 16 entry units: the mission unit gets its marker bit.</summary>
    private static int OnPlace(nint entries, nint a2, nint dwords, nint rows)
    {
        int r = _place!.OriginalFunction(entries, a2, dwords, rows);
        try
        {
            if (HasChests) foreach (int c in _fieldChests) SlayChest(c);
            if (_slot >= 0 && _kind is Kind.Leader or Kind.Vip)
            {
                int* flags = (int*)(_b + Units + _slot * URec + UFlags);
                *flags |= _kind == Kind.Leader ? 0x10 : 0x04;
            }
            if (_bonus == Bonus.Quick)
            {
                int foes = 0;
                for (int i = 0; i < 16; i++)
                {
                    byte* u = (byte*)(_b + Units + i * URec);
                    if (u[1] != 0xFF && (u[USide] & 0x30) != 0 && !_fieldChests.Contains(i)) foes++;
                }
                if (BattleLog.On) BattleLog.Write($"mission bonus: win within {_quickTurns} party turns (shown in the objective; {foes} enemies on the field)");
            }
            if (_kind == Kind.Rout)
            {
                _startEnemies = 0;
                for (int i = 0; i < 16; i++)
                {
                    byte* u = (byte*)(_b + Units + i * URec);
                    if (u[1] != 0xFF && (u[USide] & 0x30) != 0) _startEnemies++;
                }
            }
        }
        catch { }
        return r;
    }

    private static int OnOutcome()
    {
        int r = _outcome!.OriginalFunction();
        if (_bonus is Bonus.NoKo or Bonus.LeaderFirst && !_bonusLost) try { Track(); } catch { }
        if (r == 1 && _kind == Kind.Leader && _wave.Count > 0 && !_waveDue)
        {
            byte* l = (byte*)(_b + Units + _slot * URec);
            ushort hp = *(ushort*)(l + 0x30), max = *(ushort*)(l + 0x32);
            if (l[1] != 0xFF && max > 0 && hp * 2 <= max) { _waveDue = true; if (BattleLog.On) BattleLog.Write($"mission: leader at {hp}/{max} HP - calls reinforcements"); }
        }
        if (HasChests) try { KeepSlain(); } catch { }
        if (r == 1 && HasChests)
        {
            try { CheckChests(); } catch { }
            if (_treasureWon) { if (BattleLog.On) BattleLog.Write($"mission: treasure hunt - {_found} chests opened - won"); return 0; }
        }
        if (r == 1 && _kind == Kind.Hold && _held) { if (BattleLog.On) BattleLog.Write($"mission: held the tile {HoldTurns} turns - won"); return 0; }
        if (r != 1 || _kind is not (Kind.Survive or Kind.Rout)) return r;
        try
        {
            if (_kind == Kind.Survive && _survived)
            {
                if (BattleLog.On) BattleLog.Write($"mission: survived {_turns} turns - won");
                return 0;
            }
            if (_kind == Kind.Rout)
            {
                int on = 0, up = 0;
                for (int i = 0; i < 21; i++)
                {
                    byte* u = (byte*)(_b + Units + i * URec);
                    if (u[1] == 0xFF || (u[USide] & 0x30) == 0) continue;
                    on++;
                    if (*(ushort*)(u + 0x30) > 0) up++;
                }
                if (_startEnemies == 0) _startEnemies = on;
                if (_startEnemies >= 2 && up * 2 <= _startEnemies)
                {
                    if (BattleLog.On) BattleLog.Write($"mission: rout - {up} of {_startEnemies} enemies standing - won");
                    return 0;
                }
            }
        }
        catch { }
        return r;
    }

    // ---- R5 treasure hunt. A chest is the game's own: status 15 (Chest) put in the unit's pending add set (result block
    // +446, add set +29: byte +476 bit 0x01) and applied by Battle_StatusResolve(slot, 1), as the event status command and
    // the KO countdown do (skeewirt/fft-tic-reference CC BY 4.0: EventUnitStatus_SetBit, CrystalStatusMakesACrystalFromAnyUnit,
    // ChestItemWhenNothingIsHeld: a chest holds one of the unit's 7 equipment items). Opening: a unit steps on it (the game's
    // pickup); the chest unit then leaves the field, and whoever stands on its tile opened it.
    private static bool HasChests => _kind == Kind.Treasure || _bonus == Bonus.Reach;
    private static int Need => TreasureNeed;
    public const int TreasureNeed = 3, FieldChests = 3, LootBelowMin = 3, LootBelowMax = 10;
    private static int _found, _lost; private static bool _treasureWon;
    private static readonly List<int> _fieldChests = new();
    private static readonly Dictionary<int, (byte x, byte y)> _chests = new();

    /// <summary>A piece of gear a little under the party's level that the job can wear: level (party - 10) .. (party - 3),
    /// not Rare, sold somewhere; the window widens downward when nothing fits. Item record (12 bytes, fft-tic-reference
    /// Item_GetRecord): level +2, slot bits +3 (0x80 weapon, 0x40 shield, 0x20 head, 0x10 body, 0x08 accessory), equipment
    /// category +5, a bit of the job row's 5 class bytes (+9, high bit first, as SignatureGear reads them).</summary>
    private static int Loot(byte job, int belowMin, int belowMax)
    {
        int party = PartyScale.PartyLevel();
        if (party <= 0) return 0;
        byte* row = (byte*)(_b + PrestigeJobs.JobTable + PrestigeJobs.JobRow * job);
        for (int widen = 0; widen <= 40; widen += 10)
        {
            var pick = new List<int>();
            for (int id = 1; id < 0xFE; id++)
            {
                byte* r = DenReturns.ItemRecord(id);
                if (r == null || r[5] == 0 || (r[3] & 0xF8) == 0 || (r[3] & 0x02) != 0 || DenReturns.IsRare(id)) continue;
                int c = r[5];
                if (c >= 40 || (row[9 + c / 8] & (0x80 >> (c % 8))) == 0) continue;   // the job can't wear it
                int lv = r[2];
                if (lv >= party - belowMax - widen && lv <= party - belowMin) pick.Add(id);
            }
            if (pick.Count > 0) return pick[Rng.Next(pick.Count)];
        }
        return 0;
    }
    private static readonly Dictionary<int, int> _chestLoot = new();

    /// <summary>The slot an item is worn in (unit +0x1A, 7 words: head, body, accessory, right weapon, right shield, left
    /// weapon, left shield).</summary>
    private static int SlotOf(int id)
    {
        byte* r = DenReturns.ItemRecord(id);
        if (r == null) return 3;
        return (r[3] & 0x80) != 0 ? 3 : (r[3] & 0x40) != 0 ? 4 : (r[3] & 0x20) != 0 ? 0 : (r[3] & 0x10) != 0 ? 1 : 2;
    }

    private const int TileTableRva = 0xD8DCB0, MapSizeRva = 0xC6AD6A;

    /// <summary>R5 (Regabond 2027-01-01: "treasure hunt shouldn't reduce the number of enemies on the field") and R4: the
    /// chests are extra units, built in empty entries as copies of an enemy (same look, so no new sprite for the 4-look
    /// budget of a random battle; 11 placed units at most) on free tiles near the enemies, and turned into chests at the
    /// first turn. Tiles: g_BattleTileTable (8 bytes a tile, index x + y * width), standable (byte 6 bits 0x83 clear), no
    /// water (byte 3 bits 5..7), surface not 0x3F (fft-tic-reference BattleTileRecord).</summary>
    private static bool MakeChests(byte* e, List<List<int>> spots, int n, bool far)
    {
        var empty = new List<int>();
        for (int u = 0; u < 16; u++) if (e[u * UnitSize] == 0) empty.Add(u);
        if (empty.Count < n || spots.Count < 2 || spots.Count + n > 11)
        { if (BattleLog.On) BattleLog.Write($"mission: no chests - {empty.Count} empty entries, {spots.Count} enemy spots"); return false; }
        var tiles = ChestTiles(e, spots, n, far);
        if (tiles.Count < n) { if (BattleLog.On) BattleLog.Write($"mission: no chests - only {tiles.Count} free tiles"); return false; }
        // Regabond 2027-01-01: the treasure corpses are humans of random generic jobs. A look is gender + job (as in
        // RandomSquads); a new look is added only while the formation has fewer than 4, else a human look already there is
        // reused; with neither, no chests (another mission is rolled)
        var looks = new HashSet<(byte, byte)>();
        for (int u = 0; u < 16; u++) if (e[u * UnitSize] != 0) looks.Add((e[u * UnitSize], e[u * UnitSize + 0x0A]));
        var human = spots.SelectMany(l => l).Where(u => e[u * UnitSize] is 0x80 or 0x81 && e[u * UnitSize + 0x0A] is >= 0x4A and <= 0x5C).ToList();
        var bodies = new List<(byte g, byte job)>();
        for (int i = 0; i < n; i++)
        {
            if (looks.Count < 4)
            {
                byte g = (byte)(Rng.Next(2) == 0 ? 0x80 : 0x81), job;
                do job = (byte)(0x4A + Rng.Next(0x5C - 0x4A + 1)); while (job == 0x5B && g == 0x81 || job == 0x5C && g == 0x80);
                looks.Add((g, job)); bodies.Add((g, job));
            }
            else if (looks.Any(l => l.Item1 is 0x80 or 0x81 && l.Item2 is >= 0x4A and <= 0x5C))
            {
                var hl = looks.Where(l => l.Item1 is 0x80 or 0x81 && l.Item2 is >= 0x4A and <= 0x5C).ToList();
                bodies.Add(hl[Rng.Next(hl.Count)]);
            }
            else
            {   // no room for a human look (4 looks, all monsters): the body is one of the formation's own monsters; the
                // worn item is still picked as for a random generic job, and the chest gives it
                int m = spots[Rng.Next(spots.Count)][0];
                bodies.Add((e[m * UnitSize], e[m * UnitSize + 0x0A]));
            }
        }
        int tpl = human.Count > 0 ? human[Rng.Next(human.Count)] : spots[0][0];
        _chestLoot.Clear();
        for (int i = 0; i < n; i++)
        {
            int u = empty[i];
            byte* x = e + u * UnitSize, t = e + tpl * UnitSize;
            for (int q = 0; q < UnitSize; q++) x[q] = t[q];
            x[0] = bodies[i].g; x[0x0A] = bodies[i].job;
            byte lj = bodies[i].g is 0x80 or 0x81 ? bodies[i].job : (byte)(0x4A + Rng.Next(0x5A - 0x4A + 1));
            _chestLoot[u] = far ? Loot(lj, 0, 3) : Loot(lj, LootBelowMin, LootBelowMax);   // R4's a bit better
            x[24] = (byte)((t[24] & 0x3F) | 0x80);                             // always placed
            x[25] = (byte)tiles[i].x; x[26] = (byte)tiles[i].y; x[27] = (byte)(t[27] & 0x7F);
            x[0x1E] = 0; x[0x1F] = 0; x[0x20] = 0xFF;                           // no spoils, own unit id
            for (int q = 0x21; q <= 0x27; q++) x[q] = 0;                         // no AI orders
            _fieldChests.Add(u);
        }
        if (BattleLog.On) BattleLog.Write($"mission: {(far ? "reach" : "treasure hunt")} - chests in entries {string.Join(",", _fieldChests)} at {string.Join(" ", tiles.Take(n).Select(p => $"({p.x},{p.y})"))} (bodies {string.Join(" ", bodies.Select(b => $"{b.g:X}/{b.job:X}"))})");
        return true;
    }

    /// <summary>Regabond 2027-01-01 "in the enemy back lines and scattered. 2 moves shouldn't normally let you get them":
    /// free ground tiles at or behind the enemies' line, seen from the map's middle (the party starts on the other side),
    /// ChestFromParty+ tiles from the party's side (the point opposite the enemies), ChestSpread+ apart; each limit is
    /// eased step by step on small maps.</summary>
    private static List<(int x, int y)> ChestTiles(byte* e, List<List<int>> spots, int n, bool far)
    {
        var res = new List<(int x, int y)>();
        int w = *(byte*)(_b + MapSizeRva), h = *(byte*)(_b + MapSizeRva + 1);
        if (w == 0 || h == 0 || w * h > 256) return res;
        byte* T = (byte*)(_b + TileTableRva);
        var taken = new HashSet<(int, int)>();
        for (int u = 0; u < 16; u++) if (e[u * UnitSize] != 0) taken.Add((e[u * UnitSize + 25], e[u * UnitSize + 26]));
        var foes = spots.Select(l => (x: (int)e[l[0] * UnitSize + 25], y: (int)e[l[0] * UnitSize + 26])).ToList();
        double cx = (w - 1) / 2.0, cy = (h - 1) / 2.0, fx = foes.Average(f => f.x), fy = foes.Average(f => f.y);
        double dx = fx - cx, dy = fy - cy, len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 0.5) { dx = 0; dy = 1; len = 1; }                        // enemies in the middle: any side
        dx /= len; dy /= len;
        double line = (fx - cx) * dx + (fy - cy) * dy;                    // the enemies' line, along the axis
        (double x, double y) party = (cx - dx * Math.Max(len, Math.Min(w, h) / 3.0), cy - dy * Math.Max(len, Math.Min(w, h) / 3.0));
        var cand = new List<(int x, int y, double depth, double fromParty)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte* r = T + 8 * (x + y * w);
                if ((r[0] & 0x3F) == 0x3F || (r[6] & 0x83) != 0 || (r[3] >> 5) != 0 || taken.Contains((x, y))) continue;
                if (foes.Min(f => Math.Abs(f.x - x) + Math.Abs(f.y - y)) < 1) continue;
                cand.Add((x, y, (x - cx) * dx + (y - cy) * dy - line, Math.Abs(x - party.x) + Math.Abs(y - party.y)));
            }
        for (int ease = 0; ease <= 6 && res.Count < n; ease++)
        {
            res.Clear();
            double minDepth = -1 - ease, minParty = ChestFromParty - ease;
            int spread = Math.Max(2, ChestSpread - ease / 2);
            var ok = cand.Where(c => c.depth >= minDepth && c.fromParty >= minParty).OrderBy(_ => Rng.Next()).ToList();
            foreach (var c in ok)
            {
                if (res.Any(p => Math.Abs(p.x - c.x) + Math.Abs(p.y - c.y) < spread)) continue;
                res.Add((c.x, c.y));
                if (res.Count == n) break;
            }
        }
        return res.Count >= n ? res : new List<(int x, int y)>();
    }
    private const int ChestFromParty = 9, ChestSpread = 4;

    /// <summary>Backstop for "what if someone casts revive on the corpses" (Regabond 2027-01-01): after each action, a
    /// treasure unit that isn't a chest yet and was brought back (HP above 0 or KO gone) lies slain again, countdown done,
    /// so its next turn still makes the chest.</summary>
    private static void KeepSlain()
    {
        foreach (int s in _fieldChests)
        {
            byte* u = (byte*)(_b + Units + s * URec);
            if (u[1] == 0xFF || IsChest(u) || _chests.ContainsKey(s)) continue;
            if (*(ushort*)(u + 0x30) == 0 && (u[0x61] & 0x20) != 0) continue;
            *(ushort*)(u + 0x30) = 0; u[0x61] |= 0x20; u[0x1EF] |= 0x20; u[0x07] = 0; u[0x41] = 100;
            if (BattleLog.On) BattleLog.Write($"mission: treasure unit {s} was brought back - it lies slain again");
        }
    }

    /// <summary>R14's tile: free standable ground (as the chests'), not next to an enemy spot, among the 5 nearest to a
    /// point a quarter of the way from the map's middle toward the enemies.</summary>
    private static (int x, int y) HoldTileAt(byte* e, List<List<int>> spots)
    {
        int w = *(byte*)(_b + MapSizeRva), h = *(byte*)(_b + MapSizeRva + 1);
        if (w == 0 || h == 0 || w * h > 256) return (-1, -1);
        byte* T = (byte*)(_b + TileTableRva);
        var taken = new HashSet<(int, int)>();
        for (int u = 0; u < 16; u++) if (e[u * UnitSize] != 0) taken.Add((e[u * UnitSize + 25], e[u * UnitSize + 26]));
        var foes = spots.Select(l => (x: (int)e[l[0] * UnitSize + 25], y: (int)e[l[0] * UnitSize + 26])).ToList();
        double cx = (w - 1) / 2.0, cy = (h - 1) / 2.0;
        double px = cx + (foes.Average(f => f.x) - cx) / 4, py = cy + (foes.Average(f => f.y) - cy) / 4;
        var cand = new List<(int x, int y, double d)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte* r = T + 8 * (x + y * w);
                if ((r[0] & 0x3F) == 0x3F || (r[6] & 0x83) != 0 || (r[3] >> 5) != 0 || taken.Contains((x, y))) continue;
                if (foes.Min(f => Math.Abs(f.x - x) + Math.Abs(f.y - y)) < 2) continue;
                cand.Add((x, y, Math.Abs(x - px) + Math.Abs(y - py)));
            }
        if (cand.Count == 0) return (-1, -1);
        var near = cand.OrderBy(c => c.d).Take(5).ToList();
        var pick = near[Rng.Next(near.Count)];
        return (pick.x, pick.y);
    }

    /// <summary>R14, at each turn of the party's lead unit (the end of a round): a party unit on the tile counts one more
    /// turn held, nobody there starts the count over. The battle menu's Objective line shows the count.</summary>
    private static void HoldCheck()
    {
        bool on = false;
        for (int i = 0; i < 21 && !on; i++)
        {
            byte* u = (byte*)(_b + Units + i * URec);
            if (u[1] == 0xFF || (u[USide] & 0x30) != 0 || Down(u)) continue;
            on = u[0x4F] == _holdAt.x && u[0x50] == _holdAt.y && (u[0x51] & 0x80) == 0;
        }
        int was = _hold;
        _hold = on ? _hold + 1 : 0;
        if (_hold >= HoldTurns) _held = true;
        if (_hold != was)
        {
            string head = $"Hold the outlined tile: {Math.Min(_hold, HoldTurns)}/{HoldTurns}";
            _menuText = Text(_menuRest == null ? head : head + "\n" + _menuRest);
        }
        if (BattleLog.On) BattleLog.Write($"mission: hold - {(on ? "a party unit is on the tile" : "nobody on the tile")} ({_hold}/{HoldTurns})");
    }
    private static int _hold; private static (int x, int y) _holdAt; private static bool _held; private static string? _menuRest;

    private static bool IsChest(byte* u) => (u[0x62] & 0x01) != 0;

    /// <summary>As the formation is built (no sprites yet): the treasure unit lies KO'd from the start, HP 0, its countdown
    /// done, holding the loot. Only bits are set here: the status routines draw, and there is nothing to draw on yet
    /// (2027-01-01 run: calling them here crashed the game).</summary>
    private static void SlayChest(int slot)
    {
        byte* u = (byte*)(_b + Units + slot * URec);
        if (u[1] == 0xFF) return;
        int loot = _chestLoot.TryGetValue(slot, out int l) ? l : 0;
        // the item is simply worn; with every other slot empty, the chest (one of the worn items) is that item
        for (int w = 0; w < 7; w++) *(ushort*)(u + 0x1A + w * 2) = 0xFF;
        if (loot > 0) *(ushort*)(u + 0x1A + SlotOf(loot) * 2) = (ushort)loot;
        // Regabond 2027-01-01 "what if someone casts revive on the corpses in the first round?": the treasure units take
        // the first turns (CT 100, Speed 50), so the game turns them into chests before anyone acts
        u[0x41] = 100; u[0x3A] = 50; u[0x40] = 50;
        // KO'd from the start with its KO countdown done: at its first turn the game itself turns it into a chest, with its
        // own animation, and ChestNotCrystal makes sure it is a chest (2027-01-01 runs: every way of putting Chest on from
        // here left the unit's sprite as it was, and a unit stepping on it hung the battle)
        *(ushort*)(u + 0x30) = 0;
        u[0x61] |= 0x20; u[0x1EF] |= 0x20;                       // KO, in the effective and the applied sets
        u[0x07] = 0;                                             // KO countdown done
        if (BattleLog.On) BattleLog.Write($"mission: treasure hunt - unit {slot} lies KO'd at ({u[0x4F]},{u[0x50]}), item 0x{loot:X}");
    }

    /// <summary>Right after the game's turn-start status step (BTurn_OnTurnStartStatus) for a treasure unit whose KO
    /// countdown is done: the game queued a Crystal (block +29 = 0x40) or a Chest (+30 = 0x01), or, for an Undead unit,
    /// getting up (KO in the removes +34, a heal at +8). It is always a Chest.</summary>
    private static int ChestNotCrystal(nint unit, int r)
    {
        long d = (long)unit - (long)(_b + Units);
        if (d < 0 || d >= 16 * URec || d % URec != 0 || !_fieldChests.Contains((int)(d / URec))) return r;
        byte* u = (byte*)unit, b = u + 0x1BE;
        if ((u[0x61] & 0x20) == 0 || u[0x07] != 0) return r;
        if ((b[29] & 0x40) != 0 || (b[34] & 0x20) != 0 || (b[30] & 0x01) != 0)
        {
            b[29] &= 0xBF; b[34] &= 0xDF; *(ushort*)(b + 8) = 0;
            b[30] |= 0x01; b[39] = 0x08;
            if (BattleLog.On) BattleLog.Write($"mission: treasure hunt - unit {d / URec} turns into a chest at ({u[0x4F]},{u[0x50]})");
            return 1;
        }
        return r;
    }

    // Regabond 2027-01-01 "increase Ramza's HP for the next test run": Tests\ramzahp.txt. At the first turn of a battle,
    // Ramza (character id 1-3, unit +0) in records 16-20 gets max HP x5 (up to 9999 while Tests\hpcap.txt lifts the cap, else 999) and full HP. Battle only: the save
    // record is not touched.
    private static bool RamzaHp, _ramzaDone;
    private static void BoostRamza()
    {
        _ramzaDone = true;
        for (int i = 16; i <= 20; i++)
        {
            byte* u = (byte*)(_b + Units + i * URec);
            if (u[1] == 0xFF || u[0] < 1 || u[0] > 3) continue;
            ushort max = *(ushort*)(u + 0x32), hp = (ushort)Math.Min(HpCapTest.Lifted ? HpCapTest.Cap : 999, max * 5);
            *(ushort*)(u + 0x32) = hp; *(ushort*)(u + 0x30) = hp;
            if (BattleLog.On) BattleLog.Write($"test: Ramza (unit {i}) max HP {max} -> {hp}");
        }
    }

    private static void Chests()
    {
        foreach (int s in _fieldChests)
        {
            byte* u = (byte*)(_b + Units + s * URec);
            if (!_chests.ContainsKey(s) && u[1] != 0xFF && IsChest(u)) _chests[s] = (u[0x4F], u[0x50]);
        }
        CheckChests();
    }

    /// <summary>A chest that left the field was opened by the unit on its tile: the party's count toward the win, an
    /// enemy's is lost (when too few are left to win, the battle is back to "defeat all").</summary>
    private static void CheckChests()
    {
        foreach (var (s, at) in _chests.ToList())
        {
            byte* u = (byte*)(_b + Units + s * URec);
            if (u[1] != 0xFF && IsChest(u)) continue;
            _chests.Remove(s);
            bool party = false;
            for (int i = 0; i < 21; i++)
            {
                byte* o = (byte*)(_b + Units + i * URec);
                if (i == s || o[1] == 0xFF || o[0x4F] != at.x || o[0x50] != at.y) continue;
                party = (o[USide] & 0x30) == 0;
                break;
            }
            if (party) _found++; else _lost++;
            if (_kind == Kind.Treasure && _found >= Need) _treasureWon = true;
            if (BattleLog.On) BattleLog.Write($"mission: treasure hunt - chest at ({at.x},{at.y}) opened by {(party ? "the party" : "an enemy")} ({_found}/{Need}, lost {_lost})");
        }
    }

    /// <summary>R3 counts the turns of the party's first unit to act (the next party unit takes over if it falls).</summary>
    private static int OnTurnStart(int ct, nint unit)
    {
        int r = _turn!.OriginalFunction(ct, unit);
        if (HasChests) try { r = ChestNotCrystal(unit, r); } catch { }
        if (RamzaHp && !_ramzaDone) try { BoostRamza(); } catch { }
        // Tests\\enemies1hp.txt (test only, off by default): every enemy on the field drops to 1 HP at each turn start, so a
        // test run can reach a battle's end quickly
        if (EnemiesOneHp)
            try
            {
                for (int i = 0; i < 16; i++)
                {
                    byte* e1 = (byte*)(_b + Units + i * URec);
                    if (e1[1] == 0xFF || (e1[USide] & 0x30) == 0) continue;
                    ushort* hp = (ushort*)(e1 + 0x30);
                    if (*hp > 1) *hp = 1;
                }
            }
            catch { }
        // P5 story choices (Regabond 2027-01-02): the answer's units come in at the first real turn after the opening scene
        if (StoryChoices.Waiting || _kind == Kind.None && _waveDue && _wave.Count > 0)
            try
            {
                int* au = ReactionHooks.AutoPtr;
                if (au == null || *au == 0)
                {
                    if (StoryChoices.Waiting) StoryChoices.OnFirstTurn();
                    else if (_kind == Kind.None) Reveal();
                }
            }
            catch { }
        if (_kind == Kind.None) return r;
        try
        {
            int* auto = ReactionHooks.AutoPtr;
            if (auto != null && *auto != 0) return r;                 // an AI trial, not a real turn
            long d = (long)unit - (long)(_b + Units);
            if (d < 0 || d >= 21 * URec || d % URec != 0) return r;
            int s = (int)(d / URec);
            if (s == _lastTurn) return r;                             // the same turn met again (2026-12-31 run: turns 4-6 came 5 s apart)
            _lastTurn = s;
            _turnsStarted = true;
            if (_waveDue && _wave.Count > 0) Reveal();
            if (HasChests) Chests();
            if (_kind != Kind.Survive && _kind != Kind.Hold && _bonus != Bonus.Quick) return r;
            if (_kind == Kind.Survive && _turns >= SurviveTurns) { _survived = true; return r; }   // the Nth turn is over
            byte* u = (byte*)unit;
            if ((u[USide] & 0x38) != 0x08) return r;                  // party side, player-controlled
            if (_turnUnit < 0) _turnUnit = s;
            else if (s != _turnUnit)
            {
                byte* t = (byte*)(_b + Units + _turnUnit * URec);
                if (t[1] != 0xFF && *(ushort*)(t + 0x30) > 0) return r;
                _turnUnit = s;
            }
            _turns++;
            if (_kind == Kind.Hold) HoldCheck();
            if (BattleLog.On) BattleLog.Write(_kind == Kind.Survive ? $"mission: survive turn {_turns}/{SurviveTurns} (unit {s})" : $"mission bonus: party turn {_turns}/{_quickTurns} (unit {s})");
            if (_kind == Kind.Survive && _turns == WaveTurn && _wave.Count > 0) _waveDue = true;   // revealed at the next turn start
        }
        catch { }
        return r;
    }

    private static bool Down(byte* u) => *(ushort*)(u + 0x30) == 0 || (u[0x61] & 0x60) != 0 || (u[0x62] & 0x01) != 0;

    /// <summary>After each action: R7 fails when a player-controlled unit is down; R9 is decided by the first enemy down.</summary>
    private static void Track()
    {
        bool leaderDown = false, otherDown = false;
        for (int i = 0; i < 21; i++)
        {
            byte* u = (byte*)(_b + Units + i * URec);
            if (u[1] == 0xFF || !Down(u)) continue;
            if (_bonus == Bonus.NoKo && (u[USide] & 0x38) == 0x08) { _bonusLost = true; if (BattleLog.On) BattleLog.Write($"mission bonus: unit {i} fell - no bonus"); return; }
            if (_bonus == Bonus.LeaderFirst && (u[USide] & 0x30) != 0) { if (i == _slot) leaderDown = true; else otherDown = true; }
        }
        if (_bonus != Bonus.LeaderFirst || _leaderFirst || !(leaderDown || otherDown)) return;
        if (leaderDown) _leaderFirst = true; else _bonusLost = true;
        if (BattleLog.On) BattleLog.Write(leaderDown ? "mission bonus: the leader fell first" : "mission bonus: another enemy fell before the leader - no bonus");
    }

    /// <summary>Victory list (a won battle only; ExtraSpoils): R7 adds to the battle's gil, R8 gives GJP to the party's
    /// units on the field (before the game stores them back into the roster).</summary>
    private static int OnVictoryGil(int gil)
    {
        try
        {
            if (_bonus == Bonus.NoKo && !_bonusLost)
            {
                Track();
                if (_bonusLost) return gil;
                // the battle's gil isn't in the spoils block here (2027-01-01 run: 0, the game paid 18,700 later), so the
                // bonus is paid at the battle's end from the gil gained since the battle loaded
                _noKoOwed = true;
                if (BattleLog.On) BattleLog.Write("mission bonus: nobody fell - the gil bonus comes at the battle's end");
                return gil;
            }
            if (_bonus == Bonus.Spare) Spare();
            if (_bonus == Bonus.Quick && _turns <= _quickTurns)
            {
                if (!JpPool.LastOn) { if (BattleLog.On) BattleLog.Write("mission bonus: quick win, but the JP pool is off - no GJP"); return gil; }
                int n = 0;
                for (int i = 0; i < 21; i++)
                {
                    byte* u = (byte*)(_b + Units + i * URec);
                    if (u[1] == 0xFF || (u[USide] & 0x38) != 0x08 || Down(u)) continue;
                    ushort* cur = (ushort*)(u + 0xF0 + 2 * 22), tot = (ushort*)(u + 0x11E + 2 * 22);
                    *cur = (ushort)Math.Min(9999, *cur + QuickJp); *tot = (ushort)Math.Min(9999, *tot + QuickJp);
                    n++;
                }
                if (BattleLog.On) BattleLog.Write($"mission bonus: won in {_turns} of {_quickTurns} party turns - {QuickJp} GJP to {n} unit(s)");
            }
        }
        catch { }
        return gil;
    }

    /// <summary>R10 (Regabond 2027-01-01): a won battle that ends with a human foe (generic, character byte 0x80/0x81)
    /// asleep, stopped, charmed or petrified, instead of down: that foe asks to join. It gets bit 0x10 of battle unit +6,
    /// the stock "offered" bit, so the game's own after-battle pass (AfterBattle_StoreUnits) lists it on the 'New Party
    /// Member' screen, Recruit / Refuse (skeewirt/fft-tic-reference CC BY 4.0: AfterBattleUnitsJoinOrStayAsGuestsByTheirFlags;
    /// seen there for an enemy put on the player's side in a random battle). Status bytes: +0x62 0x80 Petrify, +0x64 0x02
    /// Stop, +0x65 0x20 Charm, 0x10 Sleep.</summary>
    private static void Spare()
    {
        int pick = -1, best = -1;
        for (int i = 0; i < 16; i++)
        {
            byte* u = (byte*)(_b + Units + i * URec);
            if (u[1] == 0xFF || (u[USide] & 0x30) == 0 || u[0] is not (0x80 or 0x81) || _fieldChests.Contains(i) || Down(u)) continue;
            if ((u[0x62] & 0x80) == 0 && (u[0x64] & 0x02) == 0 && (u[0x65] & 0x30) == 0) continue;
            if (u[0x29] > best) { best = u[0x29]; pick = i; }   // the highest level
        }
        if (pick < 0) { if (BattleLog.On) BattleLog.Write("mission bonus: no foe spared (asleep, stopped, charmed or petrified) - no bonus"); return; }
        byte* p = (byte*)(_b + Units + pick * URec);
        p[6] = (byte)((p[6] | 0x10) & ~0x01);
        if (BattleLog.On) BattleLog.Write($"mission bonus: unit {pick} was spared - it asks to join after the battle");
    }

    /// <summary>R7's pay-out, from DenReturns' battle-end hook (AfterBattle_StoreUnits, after the game has paid the battle's
    /// gil): +25% of the gil gained since the battle loaded, at least 100, through the game's AddGil.</summary>
    public static void BattleEnd()
    {
        if (!_noKoOwed) return;
        _noKoOwed = false;
        int now = GilLog.Current, gain = _gilStart >= 0 && now >= 0 ? now - _gilStart : 0;
        int add = Math.Max(100, gain * NoKoGilPercent / 100);
        if (GilLog.Adder == null) return;
        GilLog.Adder(add);
        if (BattleLog.On) BattleLog.Write($"mission bonus: nobody fell - battle gil {gain}, bonus +{add}");
    }

    /// <summary>R9: a won battle where the leader fell first lists one piece of its gear (not Rare).</summary>
    private static void LeaderSpoils(nint units, Func<int, bool> tryAdd)
    {
        if (_bonus != Bonus.LeaderFirst || !_leaderFirst || _slot < 0) return;
        byte* u = (byte*)units + _slot * URec;
        var pool = new List<int>();
        for (int k = 0; k < 7; k++)
        {
            int id = *(ushort*)(u + 0x1A + k * 2) & 0x3FF;
            if (id != 0 && id < 0xFE && id <= ExtraSpoils.MaxId && !DenReturns.IsRare(id)) pool.Add(id);
        }
        if (pool.Count == 0) { if (BattleLog.On) BattleLog.Write("mission bonus: the leader had no gear to give"); return; }
        int pick = pool[Rng.Next(pool.Count)];
        if (tryAdd(pick) && BattleLog.On) BattleLog.Write($"mission bonus: leader's item 0x{pick:X} on the victory list");
    }

    /// <summary>R13: puts each waiting hidden enemy on the field the way event opcode 0x44 does
    /// (ScenePreview_ClaimForUnit: draws its scene unit and calls BattleUnit_RevealOnField). An entry whose tile is taken,
    /// or that the game dropped (on-field byte not 0), waits for a later turn start.</summary>
    private static void Reveal()
    {
        if (_claim == null) { _wave.Clear(); return; }
        for (int i = _wave.Count - 1; i >= 0; i--)
        {
            int s = _wave[i];
            byte* u = (byte*)(_b + Units + s * URec);
            if (u[1] != 0xFF) { _wave.RemoveAt(i); if (BattleLog.On) BattleLog.Write($"reveal: entry {s} is already on the field"); continue; }
            if (u[0x1B5] != 0) { _wave.RemoveAt(i); if (BattleLog.On) BattleLog.Write($"reveal: entry {s} was dropped by the game (+0x1B5 = {u[0x1B5]}, record tile ({u[79]},{u[80]}) layer {u[81] >> 7}, slot byte {u[1]})"); continue; }
            if (Taken(s, u[79], u[80], u[81] & 0x80)) continue;
            nint node = Node((nint)u);
            if (node == 0) { _wave.RemoveAt(i); if (BattleLog.On) BattleLog.Write($"mission: reinforcement entry {s} has no scene unit"); continue; }
            long ok = _claim((short)(*(byte*)(node + 8)));
            _wave.RemoveAt(i);
            if (BattleLog.On) BattleLog.Write($"mission: reinforcement entry {s} at ({u[79]},{u[80]}) - {(ok != 0 && u[1] != 0xFF ? "on the field" : "reveal failed")}");
        }
        if (_wave.Count == 0) _waveDue = false;
    }

    /// <summary>P5: puts these hidden entries on the field now (the R13 reveal); one whose tile is taken waits for the next
    /// turn start.</summary>
    internal static void RevealEntries(IEnumerable<int> slots)
    {
        foreach (int s in slots) if (!_wave.Contains(s)) _wave.Add(s);
        _waveDue = true;
        Reveal();
    }

    internal static bool CanReveal => _claim != null;
    internal static bool CanTakeOff => _release != null;

    /// <summary>P5 (Zaland): takes an entry's unit off the field the way event opcode 0x3E does: SceneUnit_Release on its
    /// scene object, then slot byte 0xFF and on-field byte 0 (parked: not on the field, not counted).</summary>
    internal static bool TakeOff(int s)
    {
        if (_release == null || s < 0 || s > 15) return false;
        byte* u = (byte*)(_b + Units + s * URec);
        if (u[1] == 0xFF) return false;
        nint node = Node((nint)u);
        if (node != 0) _release(node);
        u[1] = 0xFF; u[0x1B5] = 0;
        if (BattleLog.On) BattleLog.Write($"story choice: entry {s} taken off the field (scene unit {(node != 0 ? "released" : "none")})");
        return true;
    }

    private static bool Taken(int self, int x, int y, int layer)
    {
        for (int i = 0; i < 21; i++)
        {
            if (i == self) continue;
            byte* u = (byte*)(_b + Units + i * URec);
            if (u[1] != 0xFF && u[79] == x && u[80] == y && (u[81] & 0x80) == layer) return true;
        }
        return false;
    }

    /// <summary>The scene object whose battle record (+0x148) is this unit (the list ScenePreview_ClaimForUnit walks).</summary>
    private static nint Node(nint unit)
    {
        nint n = *(nint*)(_b + SceneList);
        for (int guard = 0; n != 0 && guard < 512; guard++, n = *(nint*)n)
            if (*(nint*)(n + 0x148) == unit) return n;
        return 0;
    }

    private static bool Same(nint at, byte[] orig)
    {
        for (int i = 0; i < orig.Length; i++) if (*(byte*)(at + i) != orig[i]) return false;
        return true;
    }
}
