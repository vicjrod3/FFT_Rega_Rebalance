using System.Runtime.InteropServices;
using System.Text;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Read-only experiment for live numbers in descriptions (research/planning_ui.md), step 2. Fire's and Cure's texts
/// carry a placeholder ("~###"). One minute after start, then every 20 seconds for 15 minutes, it lists where the
/// placeholder sits in memory and logs copies that appear or vanish, so a test that opens Fire's description shows
/// which copy the menu builds. It never writes anything.
/// </summary>
internal static class TextProbe
{
    private const string Needle = "~###";

    [StructLayout(LayoutKind.Sequential)]
    private struct MemInfo
    {
        public nint BaseAddress, AllocationBase; public uint AllocationProtect; public nint RegionSize;
        public uint State, Protect, Type;
    }
    [DllImport("kernel32.dll")] private static extern nint VirtualQuery(nint address, out MemInfo info, nint length);
    // ReadProcessMemory on our own process: a page freed meanwhile fails the call instead of crashing the game.
    [DllImport("kernel32.dll")] private static extern bool ReadProcessMemory(nint process, nint address, byte[] buffer, nint size, out nint read);
    [DllImport("kernel32.dll")] private static extern nint GetCurrentProcess();

    public static void Start(Action<string, bool> log)
    {
        var t = new Thread(() =>
        {
            Thread.Sleep(TimeSpan.FromMinutes(1));
            var known = new HashSet<long>();
            int lines = 0;
            for (int round = 0; round < 45 && lines < 40; round++)
            {
                try
                {
                    var found = Scan(out long scanned);
                    var now = new HashSet<long>(found.Keys);
                    var added = now.Where(x => !known.Contains(x)).OrderBy(x => x).ToList();
                    var gone = known.Where(x => !now.Contains(x)).ToList();
                    if (round == 0 || added.Count > 0 || gone.Count > 0)
                    {
                        string list = string.Join(", ", added.Take(6).Select(x => $"0x{x:X} {found[x]}"));
                        log($"text probe: {DateTime.Now:HH:mm:ss} \"{Needle}\" {now.Count} copies; new {added.Count}" +
                            (added.Count > 0 ? $" [{list}]" : "") + $"; gone {gone.Count} ({scanned >> 20} MB read).", false);
                        lines++;
                    }
                    known = now;
                }
                catch (Exception e) { log($"text probe: {e.Message}", true); }
                Thread.Sleep(TimeSpan.FromSeconds(20));
            }
            log("text probe: done.", false);
        }) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "Regabond text probe" };
        t.Start();
    }

    /// <summary>Address -> "utf8/utf16 rw|ro image|mapped|private" for every copy of the needle.</summary>
    private static Dictionary<long, string> Scan(out long scanned)
    {
        byte[] needle = Encoding.UTF8.GetBytes(Needle), utf16 = Encoding.Unicode.GetBytes(Needle);
        var found = new Dictionary<long, string>();
        scanned = 0;
        var buf = new byte[1 << 20];
        nint a = 0x10000;
        while (VirtualQuery(a, out var mi, Marshal.SizeOf<MemInfo>()) != 0)
        {
            long size = mi.RegionSize;
            bool readable = mi.State == 0x1000 && (mi.Protect & 0x100) == 0 && (mi.Protect & 0x01) == 0 &&
                            (mi.Protect & (0x02 | 0x04 | 0x20 | 0x40 | 0x08 | 0x80)) != 0;
            bool canWrite = (mi.Protect & (0x04 | 0x40 | 0x08 | 0x80)) != 0;
            string kind = (canWrite ? "rw " : "ro ") + (mi.Type == 0x1000000 ? "image" : mi.Type == 0x40000 ? "mapped" : "private");
            if (readable && size < (1L << 31))
            {
                for (long off = 0; off < size; off += buf.Length - 16)
                {
                    int n = (int)Math.Min(buf.Length, size - off);
                    if (!ReadProcessMemory(GetCurrentProcess(), mi.BaseAddress + (nint)off, buf, n, out nint got) || got != n) break;
                    scanned += n;
                    long at = (long)mi.BaseAddress + off;
                    Find(buf.AsSpan(0, n), needle, at, "utf8 " + kind, found);
                    Find(buf.AsSpan(0, n), utf16, at, "utf16 " + kind, found);
                    if (n < buf.Length) break;
                }
            }
            long next = (long)mi.BaseAddress + size;
            if (next <= (long)a || next >= 0x7FFF_FFFF_0000) break;
            a = (nint)next;
        }
        return found;
    }

    private static void Find(ReadOnlySpan<byte> hay, ReadOnlySpan<byte> needle, long at, string kind, Dictionary<long, string> found)
    {
        int pos = 0, i;
        while ((i = hay[pos..].IndexOf(needle)) >= 0) { found[at + pos + i] = kind; pos += i + needle.Length; }
    }

}
