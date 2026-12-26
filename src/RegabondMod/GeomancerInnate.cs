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
/// </summary>
internal static unsafe class GeomancerInnate
{
    private const string DispatchSig = "48 83 EC 28 80 3D ?? ?? ?? ?? 07 0F 84 ?? ?? ?? ?? E8 ?? ?? ?? ?? 85 C0 0F 85 ?? ?? ?? ?? 48 8B 0D ?? ?? ?? ?? 8A 81 94 00 00 00";
    private const string RunnerSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 56 41 57 48 83 EC 20 44 8B 15 ?? ?? ?? ?? 4C 8B F1 41 83 FA FF";
    private const string CounterSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 48 63 1D ?? ?? ?? ?? 48 8D B9 A0 01 00 00";
    public const int GeomancerJob = 86, NatureWrath = 0x1B5, Queued = 0x1CE, Action = 0x1A0;
    public static bool On;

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
        _dispatch = hooks.CreateHook<VoidFn>(_dispatchFn = OnDispatch, (long)d).Activate();
        _runner = hooks.CreateHook<RunnerFn>(_runnerFn = OnRunner, (long)r).Activate();
        keep.Add(_dispatch); keep.Add(_runner);
        log($"Geomancer innate: a weapon hit also casts the tile's Geomancy (hooks at 0x{d - baseAddress:X}, 0x{r - baseAddress:X}).", false);
    }

    private static byte* Unit(int i) => ReactionHooks.Units + i * 0x200;

    // After the game's hit-reaction checks for a landed hit: note a real Geomancer weapon hit.
    private static void OnDispatch()
    {
        _dispatch!.OriginalFunction();
        if (_off) return;
        try
        {
            if (*ReactionHooks.AutoPtr != 0) return;             // a preview / forecast, not the real hit
            if (*ReactionHooks.InReactionPtr != 0 || *ReactionHooks.ActionAbility != 0) return; // plain Attack only, not a counter
            // 2.12.1: the attacker comes from the weapon routine's pointer; the 0x7B0770 byte isn't a unit index.
            byte* a = *WeaponHooks.AttackerGlobal, d = *ReactionHooks.DefenderPtr;
            if (!ReactionHooks.IsUnit(a) || !ReactionHooks.IsUnit(d) || d == a || a[3] != GeomancerJob || a[1] == 0xFF) return;
            long off = a - ReactionHooks.Units;
            if (off < 0 || off % 0x200 != 0 || off / 0x200 > 20) return;   // only units in the battle array
            int actor = (int)(off / 0x200);
            int victim = (int)((d - ReactionHooks.Units) / 0x200);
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
        try { r = _runner!.OriginalFunction(outId); }
        finally
        {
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
