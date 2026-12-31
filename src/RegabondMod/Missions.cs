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
    private const int ObjRead = 0x2CA3E9, GetTextRva = 0xFB5B0, PlaceRva = 0x27128C, OutcomeRva = 0x30FC00;
    private static readonly byte[] ObjReadOrig = { 0x8B, 0x3C, 0xD0, 0x83, 0xEF, 0x08 };            // mov edi,[rax+rdx*8]; sub edi,8
    private static readonly byte[] GetTextOrig = { 0x48, 0x89, 0x5C, 0x24, 0x18, 0x57, 0x48, 0x83, 0xEC, 0x20 };
    private static readonly byte[] PlaceOrig = { 0x48, 0x8B, 0xC4, 0x4C, 0x89, 0x48, 0x20, 0x4C, 0x89, 0x40, 0x18 };
    private static readonly byte[] OutcomeOrig = { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x7C, 0x24, 0x10, 0x41, 0x57 };
    private const int ClaimRva = 0x2731E8, SceneList = 0xD3A410;           // ScenePreview_ClaimForUnit, the scene object list head
    private static readonly byte[] ClaimOrig = { 0x48, 0x83, 0xEC, 0x28, 0xE8 };
    private const string TurnStartSig = "48 89 5C 24 08 57 48 83 EC 20 48 8D 9A BE 01 00 00 48 8B FA 48 8B CB E8";
    public const int SurviveTurns = 6, OneIn = 3, ProtectRow = 6;   // row 6 ("Protect the chocobo!") shows targets

    [Function(CallingConventions.Microsoft)] public delegate nint GetTextFn(uint id, int* style);
    [Function(CallingConventions.Microsoft)] public delegate int PlaceFn(nint entries, nint a2, nint dwords, nint rows);
    [Function(CallingConventions.Microsoft)] public delegate int OutcomeFn();
    [Function(CallingConventions.Microsoft)] public delegate int TurnStartFn(int ct, nint unit);
    [Function(CallingConventions.Microsoft)] public delegate long ClaimFn(short key);
    private static ClaimFn? _claim;
    private static bool _reinforce;
    public const int WaveTurn = 3, WaveSize = 2;
    private static IHook<GetTextFn>? _getText; private static GetTextFn? _getTextFn;
    private static IHook<PlaceFn>? _place; private static PlaceFn? _placeFn;
    private static IHook<OutcomeFn>? _outcome; private static OutcomeFn? _outcomeFn;
    private static IHook<TurnStartFn>? _turn; private static TurnStartFn? _turnFn;

    public enum Kind { None, Leader, Vip, Survive, Rout }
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
    private static nint _text;
    private static readonly List<int> _wave = new();
    private static bool _waveDue, _survived;
    private static int _lastTurn = -1;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, string modDir, Action<string, bool> log, List<object> keep)
    {
        string tests = Path.Combine(modDir, "Tests");
        if (File.Exists(Path.Combine(tests, "nomissions.txt"))) { log("Missions: off (Tests\\nomissions.txt).", false); return; }
        _b = b;
        foreach (var (k, f) in new[] { (Kind.Leader, "r1"), (Kind.Vip, "r2"), (Kind.Survive, "r3"), (Kind.Rout, "r6") })
            if (!File.Exists(Path.Combine(tests, $"nomission_{f}.txt"))) Enabled.Add(k);
        _always = File.Exists(Path.Combine(tests, "missionsalways.txt"));
        _reinforce = !File.Exists(Path.Combine(tests, "noreinforcements.txt"));
        if (!Same(b + ObjRead, ObjReadOrig) || !Same(b + GetTextRva, GetTextOrig) || !Same(b + PlaceRva, PlaceOrig) || !Same(b + OutcomeRva, OutcomeOrig))
        { log("Missions: left off - the game's code isn't the stock code (another mod or a game update).", true); return; }
        if (_reinforce && Same(b + ClaimRva, ClaimOrig)) _claim = hooks.CreateWrapper<ClaimFn>((long)(b + ClaimRva), out _);
        else if (_reinforce) { _reinforce = false; log("Missions: reinforcements left off - unexpected bytes at the reveal routine.", true); }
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
        On = true;
        log($"Missions (untested): {(_always ? "every" : $"1 in {OneIn}")} random battle gets one of {string.Join(", ", Enabled)}" +
            (_reinforce ? $"; R13 reinforcements ({WaveSize}) with Leader (at half HP) and Survive (party turn {WaveTurn})." : "."), false);
    }

    /// <summary>Called once per battle load with this battle's 16 entries, after Hard's edits.</summary>
    public static void Apply(byte* e, int key)
    {
        if (!On) return;
        _kind = Kind.None; _row = 0; _slot = -1; _turns = 0; _turnUnit = -1; _startEnemies = 0; _text = 0;
        _wave.Clear(); _waveDue = false; _survived = false; _lastTurn = -1;
        *_override = 0;
        if (e == null || Enabled.Count == 0 || !RandomSquads.IsRandomPlace(key)) return;
        if (!_always && Rng.Next(OneIn) != 0) return;
        var kinds = new List<Kind>(Enabled);
        while (kinds.Count > 0 && _kind == Kind.None)
        {
            Kind k = kinds[Rng.Next(kinds.Count)];
            kinds.Remove(k);
            if (Set(e, k)) _kind = k;
        }
        if (_kind == Kind.None) return;
        *_override = _row;
        if (_reinforce && _kind is Kind.Leader or Kind.Survive) Hide(e);
        if (BattleLog.On) BattleLog.Write($"mission: battle {key}: {_kind}{(_slot >= 0 ? $" (entry {_slot})" : "")}, banner row {_row}" +
                                          (_wave.Count > 0 ? $", reinforcements: entries {string.Join(",", _wave)}" : ""));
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
        if (_kind != Kind.None && _text != 0 && id == _row)
        {
            if (style != null) *style = 0;
            return _text;
        }
        return _getText!.OriginalFunction(id, style);
    }

    /// <summary>After the game builds the 16 entry units: the mission unit gets its marker bit.</summary>
    private static int OnPlace(nint entries, nint a2, nint dwords, nint rows)
    {
        int r = _place!.OriginalFunction(entries, a2, dwords, rows);
        try
        {
            if (_slot >= 0 && _kind is Kind.Leader or Kind.Vip)
            {
                int* flags = (int*)(_b + Units + _slot * URec + UFlags);
                *flags |= _kind == Kind.Leader ? 0x10 : 0x04;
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
        if (r == 1 && _kind == Kind.Leader && _wave.Count > 0 && !_waveDue)
        {
            byte* l = (byte*)(_b + Units + _slot * URec);
            ushort hp = *(ushort*)(l + 0x30), max = *(ushort*)(l + 0x32);
            if (l[1] != 0xFF && max > 0 && hp * 2 <= max) { _waveDue = true; if (BattleLog.On) BattleLog.Write($"mission: leader at {hp}/{max} HP - calls reinforcements"); }
        }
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

    /// <summary>R3 counts the turns of the party's first unit to act (the next party unit takes over if it falls).</summary>
    private static int OnTurnStart(int ct, nint unit)
    {
        int r = _turn!.OriginalFunction(ct, unit);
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
            if (_waveDue && _wave.Count > 0) Reveal();
            if (_kind != Kind.Survive) return r;
            if (_turns >= SurviveTurns) { _survived = true; return r; }   // the Nth turn is over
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
            if (BattleLog.On) BattleLog.Write($"mission: survive turn {_turns}/{SurviveTurns} (unit {s})");
            if (_turns == WaveTurn && _wave.Count > 0) _waveDue = true;   // revealed at the next turn start
        }
        catch { }
        return r;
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
            if (u[1] != 0xFF) { _wave.RemoveAt(i); continue; }       // already on the field
            if (u[0x1B5] != 0) { _wave.RemoveAt(i); continue; }      // dropped by the game
            if (Taken(s, u[79], u[80], u[81] & 0x80)) continue;
            nint node = Node((nint)u);
            if (node == 0) { _wave.RemoveAt(i); if (BattleLog.On) BattleLog.Write($"mission: reinforcement entry {s} has no scene unit"); continue; }
            long ok = _claim((short)(*(byte*)(node + 8)));
            _wave.RemoveAt(i);
            if (BattleLog.On) BattleLog.Write($"mission: reinforcement entry {s} at ({u[79]},{u[80]}) - {(ok != 0 && u[1] != 0xFF ? "on the field" : "reveal failed")}");
        }
        if (_wave.Count == 0) _waveDue = false;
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
