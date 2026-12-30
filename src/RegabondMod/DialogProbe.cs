using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Research probe (Tests\dialogprobe.txt, 2.40.x): which of the five battle message routines that load UIDialog row 100
/// (the generic message window) shows the "unit is performing" notice, and with which message fields. Logs only when a
/// routine is entered with something to show, and only when those fields change. Changes nothing.
/// </summary>
internal static unsafe class DialogProbe
{
    [Function(CallingConventions.Microsoft)] public delegate long Fn4(nint a, nint b, nint c, nint d, nint e, nint f); // 6: two stack args pass through untouched
    private static readonly (string name, string sig)[] Targets =
    {
        ("msgA 0xEE640", "48 89 5C 24 10 55 48 8D 6C 24 A0 48 81 EC 60 01 00 00 48 8B 05 D7 D9 68"),
        ("msgB 0xEEC18", "48 89 5C 24 10 48 89 74 24 18 48 89 7C 24 20 55 48 8D 6C 24"),
        ("msgC 0xEF12C", "48 89 7C 24 10 55 48 8D 6C 24 A0 48 81 EC 60 01"),
        ("msgD 0xEF5DC", "48 89 5C 24 10 48 89 74 24 18 55 48 8D 6C 24 A0"),
        ("msgE 0xEF9EC", "40 53 48 83 EC 50 48 8B 05 37 C6 68 00 48 33 C4"),
    };
    private static readonly IHook<Fn4>?[] _hooks = new IHook<Fn4>?[5];
    private static readonly Fn4?[] _fns = new Fn4?[5];
    private static readonly string[] _last = new string[5];
    private static int _lines;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, string modDir, Action<string, bool> log, List<object> keep)
    {
        if (!File.Exists(Path.Combine(modDir, "Tests", "dialogprobe.txt"))) return;
        for (int i = 0; i < Targets.Length; i++)
        {
            nint a = exe.Find(Targets[i].sig);
            if (a == 0) { log($"dialog probe: {Targets[i].name} not found", true); continue; }
            int k = i;
            _fns[k] = (p, q, r, s, t, u) => On(k, p, q, r, s, t, u);
            _hooks[k] = hooks.CreateHook<Fn4>(_fns[k]!, (long)a).Activate();
            keep.Add(_hooks[k]!); keep.Add(_fns[k]!);
        }
        log("dialog probe ON (Tests\\dialogprobe.txt): logs the battle message routines that open the generic window.", false);
    }

    private static long On(int k, nint a, nint b, nint c, nint d, nint e, nint f)
    {
        try
        {
            if (_lines < 80 && BattleLog.On && a != 0)
            {
                byte* o = (byte*)a;
                if (o[0x3514] != 0 || k == 4)
                {
                    string s = $"st {o[0x3514]} {o[0x3515]} {o[0x3516]} ids 0x{*(int*)(o + 0x3518):X} 0x{*(int*)(o + 0x351C):X} 0x{*(int*)(o + 0x3520):X} 0x{*(int*)(o + 0x3524):X} 0x{*(int*)(o + 0x3528):X} args 0x{(long)b:X} 0x{(long)c:X} 0x{(long)d:X}";
                    if (k == 4 && b != 0) { byte* r = (byte*)b; s += $" rec {*(int*)r:X} {*(int*)(r + 4):X} {*(int*)(r + 8):X} {*(ushort*)(r + 0xC):X}"; }
                    if (s != _last[k]) { _last[k] = s; _lines++; BattleLog.Write($"dialog probe: {Targets[k].name} {s}"); }
                }
            }
        }
        catch { }
        return _hooks[k]!.OriginalFunction(a, b, c, d, e, f);
    }
}
