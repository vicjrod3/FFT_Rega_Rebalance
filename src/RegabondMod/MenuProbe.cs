using System.Runtime.InteropServices;
using System.Text;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.10.8 read-only probe for recruit inspect (research/recruit_inspect.md): which game variable tells the roster's job
/// grid, job card and Learn list apart (the menu state 0x1848BB0 reads 0 on all of them). On while Tests\menuprobe.txt
/// exists and the battle log is on. Each time a screen settles after a command (UiTextProbe's gate), a 512 KB block of
/// the game's data around the menu variables is compared with the previous settle, and the changed bytes are logged
/// (bytes that change on most settles are left out as noise). No per-frame work; nothing is written.
/// </summary>
internal static unsafe class MenuProbe
{
    private const long Start = 0x1800000, Size = 0x80000;
    private static byte* _base; private static byte[]? _last; private static int[]? _hits;
    private static int _snaps, _lines;
    public static bool On { get; private set; }

    public static void Init(nint exeBase, string modDir)
    {
        if (!File.Exists(Path.Combine(modDir, "Tests", "menuprobe.txt")) || !BattleLog.On) return;
        _base = (byte*)(exeBase + (nint)Start);
        On = true;
        BattleLog.Write($"menu probe: on - logs what changes in exe+0x{Start:X}..+0x{Start + Size:X} each time a screen settles");
    }

    [DllImport("kernel32.dll")] private static extern bool IsBadReadPtr(nint p, nuint size);

    public static void Settled()
    {
        if (!On || _lines > 400) return;
        try
        {
            if (IsBadReadPtr((nint)_base, (nuint)Size)) { On = false; BattleLog.Write("menu probe: block not readable - off"); return; }
            var now = new byte[Size];
            Marshal.Copy((nint)_base, now, 0, (int)Size);
            _hits ??= new int[Size];
            if (_last != null)
            {
                _snaps++;
                var sb = new StringBuilder();
                int shown = 0, changed = 0;
                for (int i = 0; i < Size; i++)
                {
                    if (now[i] == _last[i]) continue;
                    changed++;
                    if (++_hits[i] > 3 && _hits[i] * 2 > _snaps) continue; // changes on most settles: a counter
                    if (shown < 48) { sb.Append($" +0x{Start + i:X}:{_last[i]:X2}>{now[i]:X2}"); shown++; }
                }
                _lines++;
                BattleLog.Write($"menu probe {_snaps}: {changed} byte(s) changed;{sb}");
                // 2.12.6: which screens are up (shown UIs and their shown widgets), to tell the roster's job screens apart
                string ms = UiTextProbe.MenuState != null ? $"0x{UiTextProbe.MenuState() & 0xFFFF:X4}" : "?";
                BattleLog.Write($"menu probe {_snaps} screens: state {ms}, sel {UiTextProbe.Selected?.Invoke() ?? -1};{UiTextProbe.ShownWidgets()}");
            }
            _last = now;
        }
        catch (Exception e) { On = false; BattleLog.Write($"menu probe: off ({e.Message})"); }
    }
}
