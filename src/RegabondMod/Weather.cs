using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.31.0 weather (Regabond, 2026-12-28; research/proposals_2026-12-27.md "Weather"). Facts from skeewirt's
/// fft-tic-reference (CC BY 4.0): MapWeatherKind, ScenarioWeatherLevelAndNightFlag, Formula_SceneVarElemMod,
/// RandomEncounterRowByte22IsTheBattleMapId, MapVariationChosenBySceneVariables, PostEffectBlock.
/// <list type="bullet">
/// <item>The game's weather is scene variable 35 (0..4). A random battle uses whatever the world map holds; the map
/// load picks the map's lighting textures from it, the end of the load (EventCmd_Weather 0x8B) starts the rain, and
/// the effects read it live. Snow is a map property (dword 0x140D3A830 bit 0, set by the map's own block), so vanilla
/// random battles never snow.</item>
/// <item>Per-battle roll: when a random encounter is rolled (WorldEncounter_Roll returns 1), the battle map (row byte
/// 22) picks a row of Weather.txt (weights: clear, rain, storm, snow, fog) and variable 35 is set before the map loads.
/// Rain = level 2, storm = 3 or 4, snow = 2..4 with the snow bit (set just before the map's 0x8B weather command),
/// fog = level 1 plus a light colour tint and ranged weapons at 1 less range. Our own Random; the game's draws are
/// untouched. The world map keeps the rolled level afterwards (it drifts from there as usual).</item>
/// <item>Snow also cuts Fire to 3/4 (the game: Ice x5/4 only), in Formula_SceneVarElemMod after the game's step.</item>
/// </list>
/// Hooks run once per encounter, map load, spell or range build; nothing per frame.
/// </summary>
internal static unsafe class Weather
{
    private const string RollSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 54 41 56 48 83 EC 20 83 C1 E8 41 8A F0 44 8B DA";
    private const string RollMapSig = "43 0F B6 4C 26 16 89 0D ?? ?? ?? ??";
    private const string WeatherCmdSig = "48 89 5C 24 08 56 48 83 EC 20 83 3D ?? ?? ?? ?? 53 0F 84 ?? ?? ?? ?? 33 DB 8D 73 02 0F B6 C9 83 F9 7E";
    private const string ElemSig = "40 53 48 83 EC 20 8A 1D ?? ?? ?? ?? B9 23 00 00 00 E8 ?? ?? ?? ?? 8B 0D ?? ?? ?? ?? F6 C1 02 75 6C";
    private const string ReachSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 0F B6 79 50 BA FF 00 00 00 0F B6 71 4F BD 00 00 00 00";
    private const string WriteSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 30 48 8B 05 ?? ?? ?? ?? 85 D2 0F B6 DA 41 8A F0 0F 49 DA 8B F9 8B 28 83 F9 2C 75 0A B8 FF E0 F5 05";
    private const string TurnStartSig = "48 89 5C 24 08 57 48 83 EC 20 48 8D 9A BE 01 00 00 48 8B FA 48 8B CB E8";
    private const int RendererRva = 0x3CC96B8, BattleModeRva = 0x1853C08; // g_CharaRenderer (pointer), g_BattleModeFlag
    private const int PostBlock = 148512, LutColour = 4232, DepthLut = 4128;

    [Function(CallingConventions.Microsoft)] public delegate int RollFn(int location, int road, byte fixedRoll);
    [Function(CallingConventions.Microsoft)] public delegate void CmdFn(int code);
    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate void UnitFn(byte* unit);
    [Function(CallingConventions.Microsoft)] public delegate int ReadFn(int index);
    [Function(CallingConventions.Microsoft)] public delegate void WriteFn(int index, int value, byte flag, int extra);
    [Function(CallingConventions.Microsoft)] public delegate byte* WeaponFn(int item);
    [Function(CallingConventions.Microsoft)] public delegate int TurnFn(int ct, nint unit);

    private static IHook<RollFn>? _roll; private static RollFn? _rollFn;
    private static IHook<CmdFn>? _cmd; private static CmdFn? _cmdFn;
    private static IHook<VoidFn>? _elem; private static VoidFn? _elemFn;
    private static IHook<UnitFn>? _reach; private static UnitFn? _reachFn;
    private static IHook<TurnFn>? _turn; private static TurnFn? _turnFn;
    private static ReadFn? _read; private static WriteFn? _write; private static WeaponFn? _weapon;
    private static int* _rollMap; private static int* _bits; private static int* _mode;
    private static byte* _element; private static byte** _result; private static nint _base;
    private static Action<string, bool> _log = (_, _) => { };
    private static bool _off;

    public enum Kind { Clear, Rain, Storm, Snow, Fog, Firestorm } // Firestorm 2.39.1 (Regabond 2026-12-29): Fire +25%, Ice -25%
    private static readonly Dictionary<int, (string name, int[] w)> _table = new();
    private static readonly Random _rng = new();
    private static Kind? _pending, _active; private static int _pendingMap, _activeMap;
    private static Kind? _force;           // Tests\weather.txt: every random battle gets this weather
    private static string _forceFile = "", _probeFile = ""; // re-read at each encounter roll (once per encounter), so a test can switch kinds
    public static bool Probe;              // Tests\weatherprobe.txt: mid-battle change and tint probe (logging)
    private static int _turns; private static bool _probed, _retinted; private static int _cmdLogged;
    private static readonly object _reachLock = new();
    private static readonly HashSet<int> _fogLogged = new();

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, string modDir, Action<string, bool> log, List<object> keep)
    {
        _log = log; _base = baseAddress;
        string file = Path.Combine(modDir, "Weather.txt");
        if (!File.Exists(file)) { log("weather: Weather.txt not found - weather stays vanilla.", false); return; }
        Load(file);
        string force = Path.Combine(modDir, "Tests", "weather.txt");
        _forceFile = force;
        ReadForce();
        _probeFile = Path.Combine(modDir, "Tests", "weatherprobe.txt");
        Probe = File.Exists(_probeFile);
        bool probeHook = Probe || File.Exists(Path.Combine(modDir, "Tests", "weatherprobe-later.txt")); // test: turn the probe on between battles
        nint roll = exe.Find(RollSig), rm = exe.Find(RollMapSig), cmd = exe.Find(WeatherCmdSig), elem = exe.Find(ElemSig),
             reach = exe.Find(ReachSig), write = exe.Find(WriteSig);
        if (roll == 0 || rm == 0 || cmd == 0 || elem == 0 || reach == 0 || write == 0 || exe.ByteAt(reach + 0x62) != 0xE8 || exe.ByteAt(elem + 0x11) != 0xE8)
        { log("weather: game code not found - weather stays vanilla.", true); return; }
        _rollMap = (int*)(rm + 12 + exe.Int32At(rm + 8));
        _element = (byte*)(elem + 12 + exe.Int32At(elem + 8));
        _bits = (int*)(elem + 0x1C + exe.Int32At(elem + 0x18));
        _read = hooks.CreateWrapper<ReadFn>((long)(elem + 0x16 + exe.Int32At(elem + 0x12)), out _);
        _write = hooks.CreateWrapper<WriteFn>((long)write, out _);
        _weapon = hooks.CreateWrapper<WeaponFn>((long)(reach + 0x67 + exe.Int32At(reach + 0x63)), out _);
        _result = (byte**)(baseAddress + 0x186AF70);   // g_BattleActionBlock (the R of the formula blocks)
        _mode = (int*)(baseAddress + BattleModeRva);
        _roll = hooks.CreateHook<RollFn>(_rollFn = OnRoll, (long)roll).Activate();
        EncounterHooked = true;
        _cmd = hooks.CreateHook<CmdFn>(_cmdFn = OnWeatherCmd, (long)cmd).Activate();
        _elem = hooks.CreateHook<VoidFn>(_elemFn = OnElem, (long)elem).Activate();
        // Fog's -1 reach replaced 2027-01-01 by a miss chance from 3+ tiles (EvasionHooks.Fog); Tests\fogreach.txt keeps the old rule
        if (File.Exists(Path.Combine(modDir, "Tests", "fogreach.txt"))) { _reach = hooks.CreateHook<UnitFn>(_reachFn = OnReach, (long)reach).Activate(); keep.Add(_reach); }
        keep.Add(_roll); keep.Add(_cmd); keep.Add(_elem);
        try { InstallFlakes(exe, hooks); } catch (Exception e) { log($"weather: flakes swap off ({e.Message})", true); }
        {
            bool ok = true;
            for (int i = 0; i < EventVarReadStock.Length; i++) ok &= *(byte*)(baseAddress + EventVarReadRva + i) == EventVarReadStock[i];
            if (ok) _eventVar = hooks.CreateWrapper<ReadFn>((long)(baseAddress + EventVarReadRva), out _);
            else log("weather: seasons off - the calendar code isn't the stock code.", true);
        }
        try { InstallSnowGround(exe, hooks, baseAddress, modDir, keep); } catch (Exception e) { log($"weather: snowy ground off ({e.Message})", true); }
        {   // 2.40.0: always (the tint is set again at the first turn start; the probe also uses it)
            nint t = exe.Find(TurnStartSig);
            if (t != 0) { _turn = hooks.CreateHook<TurnFn>(_turnFn = OnTurn, (long)t).Activate(); keep.Add(_turn); }
        }
        log($"weather: per-battle rolls for {_table.Count} random-battle maps{(_force != null ? $" (TEST: always {_force})" : "")}{(Probe ? " + probe" : "")}; snow cuts Fire, fog adds a 20% miss from 3+ tiles (hooks 0x{roll - baseAddress:X}, 0x{cmd - baseAddress:X}).", false);
    }

    /// <summary>Weather.txt: "map clear rain storm snow fog [firestorm]  # name" (weights; the 6th is optional).</summary>
    private static void Load(string file)
    {
        foreach (var raw in File.ReadAllLines(file))
        {
            string line = raw; string name = "";
            int h = line.IndexOf('#'); if (h >= 0) { name = line[(h + 1)..].Trim(); line = line[..h]; }
            var p = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length < 6 || !int.TryParse(p[0], out int map)) continue;
            var w = new int[6];
            bool ok = true;
            for (int i = 0; i < 5; i++) ok &= int.TryParse(p[i + 1], out w[i]) && w[i] >= 0;
            if (p.Length > 6) ok &= int.TryParse(p[6], out w[5]) && w[5] >= 0;
            if (ok && w.Sum() > 0) _table[map] = (name, w);
        }
    }

    private static readonly Dictionary<int, (Kind a, Kind b)> _last = new(); // the last two rolls per map (session only)

    /// <summary>The weather the last random-battle roll picked (null: none rolled); read by the mission banner.</summary>
    public static Kind? ThisBattle { get; private set; }

    /// <summary>Fog is on in the battle now (read by EvasionHooks for fog's miss chance).</summary>
    public static bool FogNow => _active == Kind.Fog && !_off;

    // ---- seasons (Regabond 2027-01-01: "split the year into monthly seasons ... summer has rain chances while winter has
    // snow chances"). The calendar month is event variable 46 (1..12, skeewirt/fft-tic-reference CC BY 4.0:
    // TodaysCalendarDateIsHeldInEventVariables46And47), read through EventVar_Read (0x2E9898).
    private const int EventVarReadRva = 0x2E9898, MonthVar = 46;
    private static readonly byte[] EventVarReadStock = { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x74, 0x24, 0x10, 0x57, 0x48, 0x83, 0xEC, 0x30 };
    private static ReadFn? _eventVar;
    /// <summary>The season flips every month (Regabond: "each month it flips"): odd months (January, March, ...) are winter,
    /// even months summer, so January is winter and the story's spring start (April) is summer.</summary>
    public static bool IsWinterMonth(int month) => (month & 1) == 1;
    /// <summary>The season of the last roll (null: calendar not read).</summary>
    public static bool? Winter { get; private set; }

    /// <summary>Summer: the snow weight becomes rain. Winter: the rain weight becomes snow. Storm, fog, firestorm stay.</summary>
    private static int[] Season(int[] w0)
    {
        var w = (int[])w0.Clone();
        if (_eventVar == null) return w;
        int month = _eventVar(MonthVar);
        if (month < 1 || month > 12) return w;
        Winter = IsWinterMonth(month);
        if (Winter.Value) { w[3] += w[1]; w[1] = 0; } else { w[1] += w[3]; w[3] = 0; }
        if (BattleLog.On) BattleLog.Write($"weather: month {month}, {(Winter.Value ? "winter" : "summer")}");
        return w;
    }

    // ---- story battles (Regabond 2027-01-01: W5 picks 1-6 yes; "tie the summer missions to snow during the winter
    // months"). At the map load's last step of a story battle (mode not 1): a set weather for picked battles, and in a
    // winter month any rain (vanilla's or ours) becomes snow. The battle key is the one DenReturns reads (+0x1856930).
    private const int BattleKeyRva = 0x1856930, LoadedMapIdRva = 0x2FF9EB8;
    private static readonly Dictionary<int, Kind> StoryPicks = new()
    {
        [433] = Kind.Storm,                                          // 1 Riovanes Castle Roof
        [414] = Kind.Fog,                                            // 3 Golgollada Gallows
        [448] = Kind.Storm, [449] = Kind.Storm, [450] = Kind.Storm,  // 4 Fort Besselat (south, north, sluice)
        [453] = Kind.Fog,                                            // 5 Lake Poescas
    };
    private const int FinnathMap = 88;                              // 6 Finnath Creek (any story battle on its map): rain
    public static bool StoryOn = true;

    /// <summary>Regabond: "the chance would be lower for story missions to look different than random node battles get".
    /// In a winter month an outdoor story battle that isn't a pick and isn't a storm turns to snow 1 time in 4 (rolled once
    /// per battle, month and map, so the texture step and the weather step agree); otherwise it keeps its own weather.</summary>
    public const int StorySnowPercent = 25;
    private static readonly Dictionary<(int, int, int), bool> _storySnow = new();

    private static Kind? StoryKind(int key, int map, int level)
    {
        if (StoryPicks.TryGetValue(key, out var pick)) return pick;
        if (map == FinnathMap) return Kind.Rain;
        Kind? own = level is 3 or 4 ? Kind.Storm : level is 1 or 2 ? Kind.Rain : null;
        if (own == Kind.Storm || _eventVar == null) return own;
        int month = _eventVar(MonthVar);
        if (!IsWinterMonth(month)) return own;
        if (!_storySnow.TryGetValue((key, map, month), out bool snow))
            _storySnow[(key, map, month)] = snow = _rng.Next(100) < StorySnowPercent;
        return snow ? Kind.Snow : own;
    }

    private static void Story()
    {
        if (!StoryOn) return;
        int key = *(int*)(_base + BattleKeyRva), map = *(int*)(_base + LoadedMapIdRva), before = _read!(0x23);
        bool dry = (*_bits & 2) != 0;                               // the map says "no weather here" (halls)
        Kind? k = StoryKind(key, map, dry ? 0 : before);
        bool picked = StoryPicks.ContainsKey(key) || map == FinnathMap;
        // only our picks and our winter snow change anything: the game's own weather (its snow maps too) is left alone
        if (k == null || !picked && (dry || k != Kind.Snow || (*_bits & 1) != 0)) return;
        if (picked || k == Kind.Snow) _write!(0x23, k == Kind.Snow ? 2 : Level(k.Value), 0, 0);
        if (k is Kind.Snow or Kind.Firestorm) *_bits = (*_bits & ~2) | 1; else *_bits &= ~3;
        _active = k; _activeMap = map; _turns = 0; _retinted = false; _fogLogged.Clear();
        Winter = _eventVar != null ? IsWinterMonth(_eventVar(MonthVar)) : null;
        BattleLog.Write($"weather: story battle {key} (map {map}): level {before} -> {_read!(0x23)}, {k}{(picked ? " (set)" : "")}");
    }

    /// <summary>W4: the banner line for a weather and what it does ("" for clear).</summary>
    /// <summary>The weather's name for the battle menu's short objective ("Winter storm").</summary>
    public static string ShortName(Kind? k)
    {
        string n = k switch { Kind.Rain => "rain", Kind.Storm => "storm", Kind.Snow => "snow", Kind.Fog => "fog", Kind.Firestorm => "firestorm", _ => "" };
        if (n.Length == 0) return "";
        return Winter == true ? "Winter " + n : Winter == false ? "Summer " + n : char.ToUpper(n[0]) + n[1..];
    }

    public static string BannerText(Kind? k) => k is null or Kind.Clear ? "" : (Winter == true ? "Winter. " : Winter == false ? "Summer. " : "") + k switch
    {
        Kind.Rain => "Rain.",
        Kind.Storm => "Storm: Lightning +25%, Fire -25%, marsh slow.",
        Kind.Snow => "Snow: Ice +25%, Fire -25%.",
        Kind.Fog => "Fog: attacks from 3+ tiles miss +20%.",
        Kind.Firestorm => "Firestorm: Fire +25%, Ice -25%.",
        _ => "",
    };

    private static int Level(Kind k) => k switch
    {
        Kind.Rain => 2, Kind.Storm => _rng.Next(100) < 60 ? 3 : 4, Kind.Snow or Kind.Firestorm => 2 + _rng.Next(3), Kind.Fog => 1, _ => 0,
    };

    private static void ReadForce()
    {
        Probe = _probeFile.Length > 0 && File.Exists(_probeFile);
        try { _force = File.Exists(_forceFile) && Enum.TryParse<Kind>(File.ReadAllText(_forceFile).Trim(), true, out var fk) ? fk : null; }
        catch (IOException) { }
    }

    /// <summary>World-map encounters started since the game was launched (Missions: a random battle loaded with no new
    /// encounter is one resumed from a mid-battle save). EncounterHooked: the count is kept.</summary>
    public static int Encounters; public static bool EncounterHooked;

    private static int OnRoll(int location, int road, byte fixedRoll)
    {
        int r = _roll!.OriginalFunction(location, road, fixedRoll);
        if (r == 1) Encounters++;
        if (r != 1 || _off) return r;
        try
        {
            int map = *_rollMap;
            ThisBattle = null; Winter = null;
            if (!_table.TryGetValue(map, out var row)) { _pending = null; return r; }
            Kind k;
            ReadForce();
            if (_force != null) k = _force.Value;
            else
            {
                var w = Season(row.w);
                // W3 (Regabond 2027-01-01): a weather may come twice in a row on one battleground, never 3 times (clear excepted)
                if (_last.TryGetValue(map, out var last) && last.a == last.b && last.a != Kind.Clear && w.Sum() - w[(int)last.a] > 0) w[(int)last.a] = 0;
                int n = _rng.Next(w.Sum()), i = 0;
                while (n >= w[i]) { n -= w[i]; i++; }
                k = (Kind)i;
                if (BattleLog.On) BattleLog.Write($"weather: weights {string.Join(" ", w)}");
            }
            _last[map] = (_last.TryGetValue(map, out var pr) ? pr.b : (Kind)(-1), k);
            int before = _read!(0x23), level = Level(k);
            _write!(0x23, level, 0, 0);
            _pending = k; _pendingMap = map; _cmdLogged = 0; ThisBattle = k;
            BattleLog.Write($"weather: random battle at {row.name} (map {map}) rolls {k} (level {before} -> {level})");
        }
        catch (Exception e) { Off(e); }
        return r;
    }

    // The map load's last step (0x8B) starts the weather the level names; the snow bit is set just before it.
    private static void OnWeatherCmd(int code)
    {
        // 2.31.1 probe: the 2.31.0 run rolled Snow but never logged "map loaded with" (rain showed, no Fire cut);
        // log what reaches this step while a roll is pending, to see which check fails.
        if (_pending != null && !_off && _cmdLogged < 12) { _cmdLogged++; try { BattleLog.Write($"weather probe: cmd 0x{code:X} mode {*_mode} pending {_pending}"); } catch { } }
        // 2.32.1: the command code is a byte; the upper bits of the register are leftovers (2.32.0 probe: 0xC332008B),
        // so the old full-int compare never matched and Snow was never applied.
        if ((code & 0xFF) != 0x8B || _off) { _cmd!.OriginalFunction(code); return; }
        try
        {
            if (_pending != null && *_mode == 1)
            {
                _active = _pending; _activeMap = _pendingMap; _pending = null; _turns = 0; _probed = false; _retinted = false; _fogLogged.Clear();
                // Firestorm reuses the snow drops (the snow bit) - embers in place of flakes need the texture swap
                // (research/firestorm_visuals.md); until then the flakes fall under an orange light.
                if (_active is Kind.Snow or Kind.Firestorm) { *_bits = (*_bits & ~2) | 1; }
            }
            else
            {
                _active = null; _pending = null;
                if (*_mode != 1) Story();
            }
        }
        catch (Exception e) { Off(e); }
        _cmd!.OriginalFunction(code);
        try
        {
            if (_active == Kind.Fog) Tint(0.58f, 0.58f, 0.60f, "fog");
            if (_active == Kind.Firestorm) Tint(0.68f, 0.47f, 0.36f, "firestorm");
            SetFlakes(_active == Kind.Firestorm, "map load");
            if (_active != null) BattleLog.Write($"weather: map loaded with {_active} (level {_read!(0x23)}, map bits 0x{*_bits:X})");
        }
        catch (Exception e) { Off(e); }
    }

    private static void OnElem()
    {
        _elem!.OriginalFunction();
        if (_off) return;
        try
        {
            int bits = *_bits;
            if ((bits & 1) == 0 || (bits & 2) != 0) return;
            int v = _read!(0x23);
            if (v < 2) return;
            byte* r = *_result;
            if (r == null) return;
            short d = *(short*)(r + 6);
            int x;
            if (_active == Kind.Firestorm)
            {
                // the game has already given Ice its snow x5/4: x3/5 of that leaves x3/4; Fire gets x5/4
                if ((*_element & 0x80) != 0) x = d * 5 / 4;
                else if ((*_element & 0x20) != 0) x = d * 3 / 5;
                else return;
                *(short*)(r + 6) = (short)x;
                if (BattleLog.On) BattleLog.Write($"weather: firestorm {((*_element & 0x80) != 0 ? "boosts Fire" : "cuts Ice")} {d} -> {x}");
                return;
            }
            if ((*_element & 0x80) == 0) return;
            x = d * 3; x = (x + (x < 0 ? 3 : 0)) >> 2;      // the game's own x3/4 rounding
            *(short*)(r + 6) = (short)x;
            if (BattleLog.On) BattleLog.Write($"weather: snow cuts Fire {d} -> {x}");
        }
        catch (Exception e) { Off(e); }
    }

    // Fog: ranged weapons (reach 3 or more) reach 1 tile less. The weapon row's range byte is lowered for the length
    // of the game's call and put back (the lock keeps two callers from nesting on the same row).
    private static void OnReach(byte* unit)
    {
        if (_active != Kind.Fog || _off || unit == null) { _reach!.OriginalFunction(unit); return; }
        lock (_reachLock)
        {
            byte* w = null; byte old = 0;
            try
            {
                int item = (unit[0x63] & 2) != 0 ? 0 : *(ushort*)(unit + 0x20);
                if (item == 0xFF || item >= 0x105) { item = *(ushort*)(unit + 0x24); if (item == 0xFF || item >= 0x105) item = 0; }
                w = _weapon!(item);
                if (w != null && w[0] >= 3) { old = w[0]; w[0] = (byte)(old - 1); }
                else w = null;
                if (w != null && BattleLog.On && _fogLogged.Add(unit[1] * 1024 + item)) BattleLog.Write($"weather: fog - {BattleLog.Unit(unit)} weapon 0x{item:X} reach {old} -> {old - 1}");
            }
            catch (Exception e) { w = null; Off(e); }
            try { _reach!.OriginalFunction(unit); }
            finally { if (w != null) w[0] = old; }
        }
    }

    /// <summary>Sets the colour lookup (0.5 = unchanged per channel) at once, no fade, as the map variation load does.</summary>
    private static void Tint(float r, float g, float b, string why)
    {
        nint rend = *(nint*)(_base + RendererRva);
        if (rend == 0) return;
        float* c = (float*)(rend + PostBlock + LutColour);
        string before = $"{c[0]:0.###} {c[1]:0.###} {c[2]:0.###}";
        for (int i = 0; i < 3; i++) { c[i * 3] = r; c[i * 3 + 1] = g; c[i * 3 + 2] = b; }
        c[10] = -1f;
        BattleLog.Write($"weather: {why} tint {before} -> {r} {g} {b}");
    }

    // ---- probe (Tests\weatherprobe.txt): logs the post-effect values; at the 3rd real turn start of a rolled battle,
    // switches to a storm and calls the map's weather command again (does the rain start mid-battle?), then an orange tint.
    private static int OnTurn(int ct, nint unit)
    {
        int res = _turn!.OriginalFunction(ct, unit);
        if (_off || _active == null || (ReactionHooks.AutoPtr != null && *ReactionHooks.AutoPtr != 0)) return res;
        if (!_retinted)
        {   // 2.40.0: the map-load tint didn't show (2026-12-29 run); see whether the game reset it, and set it again
            _retinted = true;
            try
            {
                nint rend = *(nint*)(_base + RendererRva);
                if (rend != 0) { float* c = (float*)(rend + PostBlock + LutColour); BattleLog.Write($"weather: first turn, colour lookup reads {c[0]:0.###} {c[1]:0.###} {c[2]:0.###} / {c[3]:0.###} {c[4]:0.###} {c[5]:0.###} / {c[6]:0.###} {c[7]:0.###} {c[8]:0.###}, +9 {c[9]:0.###}, +10 {c[10]:0.###}"); }
                if (_active == Kind.Fog) Tint(0.58f, 0.58f, 0.60f, "fog (first turn)");
                if (_active == Kind.Firestorm) { Tint(0.68f, 0.47f, 0.36f, "firestorm (first turn)"); SetFlakes(true, "first turn"); }
            }
            catch (Exception e) { Off(e); }
        }
        if (!Probe || _probed) return res;
        try
        {
            if (++_turns < 3) return res;
            _probed = true;
            nint rend = *(nint*)(_base + RendererRva);
            if (rend != 0)
            {
                float* d = (float*)(rend + PostBlock + DepthLut);
                var sb = new System.Text.StringBuilder("weather probe: depth lut");
                for (int i = 0; i < 26; i++) sb.Append($" {d[i]:0.###}");
                BattleLog.Write(sb.ToString());
            }
            int before = _read!(0x23);
            _write!(0x23, 4, 0, 0);
            BattleLog.Write($"weather probe: level {before} -> 4, calling the weather command 0x8B mid-battle");
            _cmd!.OriginalFunction(0x8B);
            BattleLog.Write("weather probe: weather command returned");
            Tint(0.68f, 0.47f, 0.36f, "probe orange");
        }
        catch (Exception e) { Off(e); }
        return res;
    }

    // ---- 2.40.x firestorm flakes (Regabond 2026-12-30: some flakes as small bright embers, the rest grey ash).
    // bg/textures/weather_fire.tga (tools/firestorm_flakes.py) is loaded once with the game's own texture loader and put in
    // the renderer's weather-texture slot (CharaRenderer +0x24278 -> +0xC5F0, read at every bind) while a firestorm is on;
    // the snow texture goes back for any other weather. One pointer write per battle, no per-frame work.
    private const string FlakeSig = "48 8B 0D ?? ?? ?? ?? 48 8D 15 ?? ?? ?? ?? 48 89 83 E8 C5 00 00 E8 ?? ?? ?? ?? 48 89 83 F0 C5 00 00";
    private const int TexBlock = 0x24278, WeatherTexSlot = 0xC5F0;
    [Function(CallingConventions.Microsoft)] public delegate nint LoadTexFn(nint manager, nint name);
    private static LoadTexFn? _loadTex; private static nint* _texManager;
    private static nint _fireTex, _snowTex, _fireName; private static bool _fireTried;

    private static void InstallFlakes(ExeImage exe, IReloadedHooks hooks)
    {
        nint s = exe.Find(FlakeSig);
        if (s == 0) { _log("weather: weather texture code not found - firestorm keeps the snow flakes.", true); return; }
        _texManager = (nint*)(s + 7 + exe.Int32At(s + 3));
        _loadTex = hooks.CreateWrapper<LoadTexFn>((long)(s + 0x1A + exe.Int32At(s + 0x16)), out _);
        _fireName = System.Runtime.InteropServices.Marshal.StringToHGlobalAnsi("bg/textures/weather_fire.tga");
    }

    private static void SetFlakes(bool fire, string why)
    {
        if (_loadTex == null) return;
        nint rend = *(nint*)(_base + RendererRva);
        if (rend == 0) return;
        nint blk = *(nint*)(rend + TexBlock);
        if (blk == 0) return;
        nint* slot = (nint*)(blk + WeatherTexSlot);
        if (fire)
        {
            if (_fireTex == 0 && !_fireTried)
            {
                _fireTried = true;
                nint mgr = *_texManager;
                if (mgr != 0) _fireTex = _loadTex(mgr, _fireName);
                BattleLog.Write($"weather: firestorm flakes texture load -> 0x{(long)_fireTex:X} (snow texture 0x{(long)*slot:X})");
            }
            if (_fireTex != 0 && *slot != _fireTex) { _snowTex = *slot; *slot = _fireTex; BattleLog.Write($"weather: ember/ash flakes on ({why})"); }
        }
        else if (_fireTex != 0 && *slot == _fireTex && _snowTex != 0) { *slot = _snowTex; BattleLog.Write($"weather: snow flakes back ({why})"); }
    }

    private static void Off(Exception e)
    {
        if (_off) return;
        _off = true;
        _log($"weather: error ({e.GetType().Name}: {e.Message}) - off until restart.", true);
    }

    // ---- snowy ground (Regabond 2027-01-01, research/snow_maps.md route B): on a Snow roll the map's colour texture is
    // asked for as its _snow copy (made by tools/snow_textures.py, shipped under FFTIVC/data/enhanced/bg/textures/NNN).
    // MapTextures_NameOfFrame (0xCAA54, skeewirt/fft-tic-reference CC BY 4.0) builds each texture name once per map load;
    // the texture set's map id is at +0xC700. Frame 0 is the colour texture.
    private const int NameOfFrameRva = 0xCAA54, TexSetMapId = 0xC700;
    private static readonly byte[] NameOfFrameStock = { 0x40, 0x53, 0x55, 0x56, 0x57, 0x41, 0x56, 0x48, 0x83, 0xEC, 0x30 };
    [Function(CallingConventions.Microsoft)] public delegate nint NameFn(nint set, int slot, int frame, int source);
    private static IHook<NameFn>? _name; private static NameFn? _nameFn;
    private static readonly Dictionary<int, nint> _snowNames = new();

    private static void InstallSnowGround(ExeImage exe, IReloadedHooks hooks, nint b, string modDir, List<object> keep)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nosnowground.txt"))) { _log("weather: snowy ground off (Tests\\nosnowground.txt).", false); return; }
        string dir = Path.Combine(modDir, "FFTIVC", "data", "enhanced", "bg", "textures");
        for (int m = 71; m <= 90; m++) // every random map with a _snow copy in the mod folder
        {
            string n = $"gt_0_map{m:D3}_map_color_snow.tga";
            if (!File.Exists(Path.Combine(dir, m.ToString("D3"), n))) continue;
            _snowNames[m] = Marshal.StringToHGlobalAnsi(n);
        }
        if (_snowNames.Count == 0) { _log("weather: snowy ground off - no _snow textures in the mod folder (tools/snow_textures.py makes them).", false); return; }
        for (int i = 0; i < NameOfFrameStock.Length; i++)
            if (*(byte*)(b + NameOfFrameRva + i) != NameOfFrameStock[i]) { _log("weather: snowy ground off - the texture name code isn't the stock code.", true); return; }
        _name = hooks.CreateHook<NameFn>(_nameFn = OnName, (long)(b + NameOfFrameRva)).Activate();
        keep.Add(_name);
        _log($"weather: snowy ground on a Snow roll for maps {string.Join(", ", _snowNames.Keys)}.", false);
    }

    private static nint OnName(nint set, int slot, int frame, int source)
    {
        nint r = _name!.OriginalFunction(set, slot, frame, source);
        if (frame != 0 || r == 0 || _off) return r;
        try
        {
            int map = *(int*)(set + TexSetMapId);
            if (!_snowNames.TryGetValue(map, out nint snow)) return r;
            bool snowy = *_mode == 1 ? ThisBattle == Kind.Snow && (_pendingMap == map || _activeMap == map)
                                     : StoryOn && StoryKind(*(int*)(_base + BattleKeyRva), map, _read!(0x23)) == Kind.Snow;
            if (!snowy) return r;
            string? n = Marshal.PtrToStringAnsi(r);
            if (n == null || !n.EndsWith("_map_color.tga", StringComparison.OrdinalIgnoreCase)) return r;
            BattleLog.Write($"weather: snowy ground - map {map} slot {slot} texture {n} -> {Marshal.PtrToStringAnsi(snow)}");
            return snow;
        }
        catch (Exception e) { Off(e); return r; }
    }
}
