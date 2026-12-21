using System.Runtime.InteropServices;
using System.Text;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Live-number research, step 3 (Regabond, 2026-12-21). The game reads its text tables through one row lookup,
/// (table id, row index) -> row, whose fields hold self-relative offsets to the strings. This probe watches that lookup
/// and logs, once each: every table id the game reads, and every row that has one of our colored description lines,
/// with the time, so a test that opens a description shows which table, row and field the menu reads. It never
/// changes what the game gets back. The real hook can then hand the menu a row whose description holds the unit's numbers.
/// </summary>
internal sealed unsafe class TextLookupProbe
{
    private const string RowSig = "40 53 48 83 EC 20 8B DA 8B D1 48 8B 0D ?? ?? ?? ?? 48 85 C9 74 74 E8 ?? ?? ?? ?? 4C 8B C0 48 85 C0 74 67 8B 48 0C 83 E9 02 83 F9 01 77 5C 48 8B C8";
    private const int MaxLines = 120;

    [Function(CallingConventions.Microsoft)] public delegate nint RowFn(int table, int index);
    [DllImport("kernel32.dll")] private static extern bool ReadProcessMemory(nint process, nint address, byte[] buffer, nint size, out nint read);
    [DllImport("kernel32.dll")] private static extern nint GetCurrentProcess();

    private IHook<RowFn>? _hook;
    private RowFn? _fn;
    private readonly Action<string, bool> _log;
    private readonly HashSet<int> _tables = new();
    private readonly HashSet<long> _rows = new();
    private readonly byte[] _buf = new byte[420];
    private int _lines;

    private TextLookupProbe(Action<string, bool> log) { _log = log; }

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint p = exe.Find(RowSig);
        if (p == 0) { log("text lookup probe: row lookup not found.", true); return; }
        var h = new TextLookupProbe(log);
        h._hook = hooks.CreateHook<RowFn>(h._fn = h.OnRow, (long)p).Activate();
        keep.Add(h);
        log($"text lookup probe: watching the text row lookup (hook at 0x{p - baseAddress:X}); logs tables and rows with colored lines.", false);
    }

    private nint OnRow(int table, int index)
    {
        nint row = _hook!.OriginalFunction(table, index);
        if (_lines >= MaxLines) return row;
        try
        {
            lock (_rows) Watch(table, index, row);
        }
        catch { /* a probe must never disturb the game */ }
        return row;
    }

    private void Watch(int table, int index, nint row)
    {
        {
            if (_tables.Add(table)) Line($"table {table} first read (row {index})");
            if (row != 0 && _rows.Add(((long)table << 32) | (uint)index))
            {
                for (int off = 0; off <= 0x1C; off += 4)
                {
                    string? s = Text(row + off);
                    if (s != null && s.Contains("color=151")) { Line($"table {table} row {index} field +0x{off:X}: {Clip(s)}"); break; }
                }
            }
        }
    }

    private string? Text(nint field)
    {
        if (!ReadProcessMemory(GetCurrentProcess(), field, _buf, 4, out nint got) || got != 4) return null;
        int rel = BitConverter.ToInt32(_buf, 0);
        if (rel <= 0 || rel > 0x4000000) return null;
        if (!ReadProcessMemory(GetCurrentProcess(), field + rel, _buf, _buf.Length, out got) || got == 0) return null;
        int n = Array.IndexOf(_buf, (byte)0);
        if (n <= 0) n = (int)got;
        return Encoding.UTF8.GetString(_buf, 0, n);
    }

    private static string Clip(string s) => (s.Length > 110 ? s[..110] + "..." : s).Replace("\n", " / ");

    private void Line(string text)
    {
        _lines++;
        _log($"text lookup probe: {DateTime.Now:HH:mm:ss} {text}", false);
    }
}
