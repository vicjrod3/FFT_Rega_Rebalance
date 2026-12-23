using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.12.9 EXPERIMENT for recruit inspect (research/recruit_inspect.md), on only while Tests\inspect.txt exists (and the
/// battle log is on); otherwise nothing is hooked. Test saves only.
/// The Guild can't open the party menu's screens (separate menu systems), and the party menu rebuilds its unit list from
/// the roster each time it opens. So: the last recruit selected in the Guild is shown in the FIRST party slot the next
/// time the party menu opens, by running the Guild's own menu-unit builder (0x28B7D0) on that recruit after each of the
/// party menu's rebuilds (0x284F6C). The vanilla unit list, status, Jobs grid, job cards and Learn list then show the
/// recruit. Read-only guards while it is shown: job changes (0x2888E8) are refused; the first roster record and the
/// recruit's record are snapshotted at the start and written back after every rebuild and when the menu closes, so
/// anything the menu commits to them is undone. Equipping moves items in the inventory, which isn't restored: don't.
/// One use per Guild visit (the menu closing ends it).
/// </summary>
internal static unsafe class InspectExperiment
{
    [Function(CallingConventions.Microsoft)] public delegate nint Fn4(nint a, nint b, nint c, nint d);
    private const string BuildSig = "48 89 5C 24 10 55 56 57 41 54 41 55 41 56 41 57 48 81 EC 40 02 00 00 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 30 02 00 00";
    private const string CommandSig = "48 83 EC 28 81 B9 8C 34 00 00 E8 03 00 00 89 91 88 34 00 00 75 1F 48 8B 05 ?? ?? ?? ?? 48 8B 48 10 48 8B 41 58 48 8B 48 40";
    private const string JobChangeSig = "48 89 5C 24 10 48 89 6C 24 18 48 89 74 24 20 57 41 54 41 56 48 83 EC 40 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 30 48";
    private const int RosterSize = 0x258, CandidateSize = 0x234;
    private const int CmdOpen = 0x3E8, CmdClose = 0x0;

    // Set by GuildHooks.
    public static Action<int>? BuildCandidate;      // the Guild's menu-unit builder on candidate k into list slot 0
    public static Func<int, nint>? CandidateRecord; // candidate k's record, 0 if empty
    public static byte* Roster;                     // roster record 0
    public static volatile int Pending = -1;        // last recruit selected in the Guild

    private static IHook<Fn4>? _build, _command, _jobChange;
    private static Fn4? _fb, _fc, _fj;
    private static bool _armed, _active;
    private static int _shown = -1;
    private static byte[]? _rosterSnap, _candSnap; private static nint _candRec;
    public static bool On { get; private set; }

    public static void Init(ExeImage exe, IReloadedHooks hooks, string modDir, Action<string, bool> log)
    {
        if (!File.Exists(Path.Combine(modDir, "Tests", "inspect.txt")) || !BattleLog.On) return;
        nint b = exe.Find(BuildSig), c = exe.Find(CommandSig), j = exe.Find(JobChangeSig);
        if (b == 0 || c == 0 || j == 0 || BuildCandidate == null || CandidateRecord == null || Roster == null)
        { log("inspect experiment: routines not found - off", true); return; }
        On = true;
        _build = hooks.CreateHook<Fn4>(_fb = OnBuild, (long)b).Activate();
        _command = hooks.CreateHook<Fn4>(_fc = OnCommand, (long)c).Activate();
        _jobChange = hooks.CreateHook<Fn4>(_fj = OnJobChange, (long)j).Activate();
        BattleLog.Write("inspect: EXPERIMENT on - the last recruit selected in the Guild shows in the first party slot");
    }

    private static nint OnCommand(nint self, nint cmd, nint c, nint d)
    {
        int k = (int)cmd;
        try
        {
            if (k == CmdOpen && !_active && Pending >= 0) { _armed = true; BattleLog.Write($"inspect: party menu opening, recruit {Pending} armed"); }
            else if (k == CmdClose && _active) BattleLog.Write("inspect: party menu closing");
        }
        catch { }
        return _command!.OriginalFunction(self, cmd, c, d);
    }

    private static nint OnBuild(nint a, nint b, nint c, nint d)
    {
        nint r = _build!.OriginalFunction(a, b, c, d);
        try
        {
            int mode = (int)(b & 0xFFFFFFFF);
            if (_armed && !_active && mode == 0) Start();
            if (!_active) return r;
            Restore();
            if (mode == 0) { BuildCandidate!(_shown); BattleLog.Write($"inspect: recruit {_shown} put in the first party slot"); }
            else if ((mode & 0xFF) == 0xFF) Stop(); // the close sequence's last rebuild
        }
        catch (Exception e) { BattleLog.Write($"inspect: error {e.Message} - stopped"); _active = false; _armed = false; }
        return r;
    }

    private static void Start()
    {
        _armed = false;
        int k = Pending;
        _candRec = CandidateRecord!(k);
        if (_candRec == 0) { BattleLog.Write($"inspect: recruit {k} empty - not shown"); return; }
        _rosterSnap = new byte[RosterSize]; _candSnap = new byte[CandidateSize];
        for (int i = 0; i < RosterSize; i++) _rosterSnap[i] = Roster[i];
        for (int i = 0; i < CandidateSize; i++) _candSnap[i] = ((byte*)_candRec)[i];
        _shown = k; _active = true;
    }

    private static void Restore()
    {
        if (_rosterSnap == null || _candSnap == null) return;
        int fixedR = 0, fixedC = 0;
        for (int i = 0; i < RosterSize; i++) if (Roster[i] != _rosterSnap[i]) { Roster[i] = _rosterSnap[i]; fixedR++; }
        for (int i = 0; i < CandidateSize; i++) if (((byte*)_candRec)[i] != _candSnap[i]) { ((byte*)_candRec)[i] = _candSnap[i]; fixedC++; }
        if (fixedR + fixedC > 0) BattleLog.Write($"inspect: undid {fixedR} byte(s) written to the first roster record, {fixedC} to the recruit's");
    }

    private static void Stop()
    {
        Restore();
        _active = false; _shown = -1; Pending = -1; _rosterSnap = null; _candSnap = null;
        BattleLog.Write("inspect: ended (the party menu rebuilds the first slot from the roster next time)");
    }

    private static nint OnJobChange(nint slot, nint job, nint apply, nint d)
    {
        if (_active && (short)slot == 0) { try { BattleLog.Write($"inspect: job change to {job & 0xFFFF} refused (recruit shown)"); } catch { } return 1; }
        return _jobChange!.OriginalFunction(slot, job, apply, d);
    }
}
