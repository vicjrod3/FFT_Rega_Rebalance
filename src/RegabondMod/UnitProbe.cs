using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.12.8 read-only probe for recruit inspect (research/recruit_inspect.md): which game routines rebuild the shared
/// menu-unit list (0x1800F50) when the party menu and the Guild open, and which screen commands the party menu's
/// controller receives. On only while Tests\unitprobe.txt exists and the battle log is on; otherwise nothing is hooked.
/// Each hook logs its arguments and the menu context, calls the game's routine unchanged, then logs which list entries
/// it changed. Nothing is written; no per-frame work (these routines run on menu changes).
/// </summary>
internal static unsafe class UnitProbe
{
    [Function(CallingConventions.Microsoft)] public delegate nint Fn4(nint a, nint b, nint c, nint d);

    // 0x284F6C: the general menu-unit builder (25 callers: the party menu's dispatcher 0x2BC720, the Guild 0x2EEE30, ...).
    private const string BuildSig = "48 89 5C 24 10 55 56 57 41 54 41 55 41 56 41 57 48 81 EC 40 02 00 00 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 30 02 00 00";
    // 0x285C30: a second writer of the list (called from the builder and the Jobs screen family).
    private const string WriterSig = "48 89 5C 24 10 48 89 6C 24 18 48 89 74 24 20 57 41 54 41 55 41 56 41 57 48 83 EC 30 45 33 E4 89 54 24 24 8B EA 45 8A FC";
    // 0x2846C0: a Guild-only writer (two calls from GuildFrame).
    private const string GuildWriterSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 20 40 32 FF 4C 8D 35 ?? ?? ?? ?? BB 01 00 00 00";
    // 0xEBF88: the party menu controller's "go to screen command" setter (object, command).
    private const string CommandSig = "48 83 EC 28 81 B9 8C 34 00 00 E8 03 00 00 89 91 88 34 00 00 75 1F 48 8B 05 ?? ?? ?? ?? 48 8B 48 10 48 8B 41 58 48 8B 48 40";

    public static short* Selected;
    public static nint* MenuUnits;
    private const int Slots = 0x38;
    private static IHook<Fn4>? _build, _writer, _guildWriter, _command;
    private static Fn4? _fb, _fw, _fg, _fc;
    private static int _lines;
    private static string? _lastLine; private static int _repeat;
    public static bool On { get; private set; }

    public static void Init(ExeImage exe, IReloadedHooks hooks, string modDir, Action<string, bool> log)
    {
        if (!File.Exists(Path.Combine(modDir, "Tests", "unitprobe.txt")) || !BattleLog.On) return;
        nint b = exe.Find(BuildSig), w = exe.Find(WriterSig), g = exe.Find(GuildWriterSig), c = exe.Find(CommandSig);
        if (b == 0 || w == 0 || g == 0 || c == 0 || MenuUnits == null) { log("unit probe: routines not found - off", true); return; }
        On = true;
        _build = hooks.CreateHook<Fn4>(_fb = (x, y, z, v) => Around("build", _build!, x, y, z, v), (long)b).Activate();
        _writer = hooks.CreateHook<Fn4>(_fw = (x, y, z, v) => Around("writer", _writer!, x, y, z, v), (long)w).Activate();
        _guildWriter = hooks.CreateHook<Fn4>(_fg = (x, y, z, v) => Around("guildwriter", _guildWriter!, x, y, z, v), (long)g).Activate();
        _command = hooks.CreateHook<Fn4>(_fc = OnCommand, (long)c).Activate();
        BattleLog.Write("unit probe: on - logs menu-unit list rebuilds and party menu commands");
    }

    private static string Context()
    {
        string ms = UiTextProbe.MenuState != null ? $"0x{UiTextProbe.MenuState() & 0xFFFF:X4}" : "?";
        int screen = Selected != null ? *(int*)((byte*)Selected - 4) : -1;
        return $"state {ms} screen 0x{screen:X} sel {(Selected != null ? *Selected : -1)}";
    }

    private static void Write(string line)
    {
        if (line == _lastLine) { _repeat++; return; }
        if (_repeat > 0) BattleLog.Write($"unit probe: (previous line x{_repeat + 1})");
        _repeat = 0; _lastLine = line;
        if (++_lines <= 600) BattleLog.Write(line);
    }

    private static nint Around(string name, IHook<Fn4> hook, nint a, nint b, nint c, nint d)
    {
        nint[]? before = null;
        try { if (_lines <= 600) { before = new nint[Slots]; for (int i = 0; i < Slots; i++) before[i] = MenuUnits[i]; } } catch { before = null; }
        nint r = hook.OriginalFunction(a, b, c, d);
        if (before == null) return r;
        try
        {
            int changed = 0, first = -1, last = -1;
            for (int i = 0; i < Slots; i++) if (MenuUnits[i] != before[i]) { changed++; if (first < 0) first = i; last = i; }
            Write($"unit probe: {name}(0x{a & 0xFFFF:X}, 0x{b & 0xFFFFFFFF:X}, 0x{c & 0xFFFFFFFF:X}) {Context()}; list entries changed {changed}" +
                  (changed > 0 ? $" ({first}..{last}; [0] 0x{(long)before[0]:X} -> 0x{(long)MenuUnits[0]:X}, [54] 0x{(long)before[0x36]:X} -> 0x{(long)MenuUnits[0x36]:X})" : ""));
        }
        catch { }
        return r;
    }

    private static nint OnCommand(nint self, nint cmd, nint c, nint d)
    {
        try { Write($"unit probe: command 0x{cmd & 0xFFFFFFFF:X} (current 0x{*(int*)(self + 0x348C):X}) {Context()}"); } catch { }
        return _command!.OriginalFunction(self, cmd, c, d);
    }
}
