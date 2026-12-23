using System.Text;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Test log (Regabond, 2026-12-21): one line per battle event our hooks see, written to Logs/battle-YYYYMMDD-HHMM.txt
/// in the mod folder. On while Logs/enable.txt exists (a plain file flag, not a Configure Mod option). Lines are
/// buffered and written once a second by a background thread; a session's file stops at about 5 MB.
/// Hooks only call <see cref="Write"/>; nothing here touches game memory.
/// </summary>
internal static unsafe class BattleLog
{
    private const long MaxBytes = 5L << 20;
    private static readonly object Gate = new();
    private static readonly StringBuilder Pending = new();
    private static string? _path;
    private static long _written;
    private static nint _units; // the 21 battle units, 0x200 bytes each

    public static bool On => _path != null;

    public static void Init(string modDir, nint exeBase, Action<string, bool> log)
    {
        string dir = Path.Combine(modDir, "Logs");
        if (!File.Exists(Path.Combine(dir, "enable.txt"))) return;
        _path = Path.Combine(dir, $"battle-{DateTime.Now:yyyyMMdd-HHmm}.txt");
        _units = exeBase + 0x1853CE0;
        var t = new Thread(() => { while (true) { Thread.Sleep(1000); Flush(); } })
        { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Regabond battle log" };
        t.Start();
        log($"battle log: writing {Path.GetRelativePath(modDir, _path)} (delete Logs\\enable.txt to stop).", false);
        Write("session start");
    }

    /// <summary>2.10.7: a $"..." line is only built when the log is on (the handler tells the compiler to skip the
    /// formatting, and the holes' expressions, otherwise): no cost in the battle hooks during normal play.</summary>
    public static void Write([System.Runtime.CompilerServices.InterpolatedStringHandlerArgument] ref Line line)
    {
        if (line.Ok) Write(line.Text);
    }

    [System.Runtime.CompilerServices.InterpolatedStringHandler]
    public ref struct Line
    {
        private readonly StringBuilder? _sb;
        public readonly bool Ok;
        public Line(int literalLength, int formattedCount, out bool ok)
        {
            Ok = ok = _path != null;
            _sb = ok ? new StringBuilder(literalLength + formattedCount * 8) : null;
        }
        public void AppendLiteral(string s) => _sb!.Append(s);
        public void AppendFormatted<T>(T value) => _sb!.Append(value);
        public void AppendFormatted<T>(T value, string? format) => _sb!.Append(value is IFormattable f ? f.ToString(format, null) : value?.ToString());
        public void AppendFormatted<T>(T value, int alignment)
        { string t = value?.ToString() ?? ""; _sb!.Append(alignment < 0 ? t.PadRight(-alignment) : t.PadLeft(alignment)); }
        public void AppendFormatted<T>(T value, int alignment, string? format)
        { string t = value is IFormattable f ? f.ToString(format, null) : value?.ToString() ?? ""; _sb!.Append(alignment < 0 ? t.PadRight(-alignment) : t.PadLeft(alignment)); }
        public readonly string Text => _sb?.ToString() ?? "";
    }

    public static void Write(string line)
    {
        if (_path == null) return;
        lock (Gate)
        {
            if (_written + Pending.Length > MaxBytes) return;
            Pending.Append(DateTime.Now.ToString("HH:mm:ss.fff")).Append(' ').Append(line).Append("\r\n");
        }
    }

    /// <summary>"unit 3 (job 74 Lv43 PA7 MA12 Sp9 Br60 Fa65)" for a battle unit pointer.</summary>
    public static string Unit(byte* u)
    {
        if (u == null) return "nobody";
        long i = ((long)u - (long)_units) / 0x200;
        bool inArray = _units != null && (long)u >= (long)_units && i >= 0 && i < 21 && ((long)u - (long)_units) % 0x200 == 0;
        // 2.9.19: only units in the battle array are read; any other pointer (a stale or small value, as in the
        // 2.9.16 crash during a Vigilance roll) is printed, never dereferenced.
        if (!inArray) return $"unit@{(long)u:X}";
        string id = $"unit {i}";
        return $"{id} (job {u[3]} Lv{u[0x29]} PA{u[0x3E]} MA{u[0x3F]} Sp{u[0x40]} Br{u[0x2B]} Fa{u[0x2D]})";
    }

    private static void Flush()
    {
        string text;
        lock (Gate)
        {
            if (Pending.Length == 0 || _path == null) return;
            text = Pending.ToString();
            Pending.Clear();
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            using (var f = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) f.Write(bytes);
            _written += bytes.Length;
            if (_written >= MaxBytes)
                using (var f = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                    f.Write(Encoding.UTF8.GetBytes("--- 5 MB reached, logging stops for this session ---\r\n"));
        }
        catch { /* the log must never disturb the game */ }
    }
}
