using System.Runtime.InteropServices;
using System.Text;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Read-only experiment for live damage numbers in descriptions (research/planning_ui.md). Three times after start
/// (1, 3 and 6 minutes), it searches the game's memory for a description line Regabond adds, and logs how many copies
/// it finds and whether their pages are writable. If the loaded text sits in writable memory, the DLL can later
/// rewrite a number inside it for the selected unit. It never writes anything.
/// </summary>
internal static class TextProbe
{
    private const string Needle = "Less likely to land on brave targets.";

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
            foreach (int minutes in new[] { 1, 2, 3 })
            {
                Thread.Sleep(TimeSpan.FromMinutes(minutes));
                try { log(Probe(), false); } catch (Exception e) { log($"text probe: {e.Message}", true); }
            }
        }) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "Regabond text probe" };
        t.Start();
    }

    private static string Probe()
    {
        byte[] needle = Encoding.UTF8.GetBytes(Needle), utf16 = Encoding.Unicode.GetBytes(Needle);
        int u8 = 0, u16 = 0, writable = 0; long scanned = 0;
        var buf = new byte[1 << 20];
        nint a = 0x10000;
        while (VirtualQuery(a, out var mi, Marshal.SizeOf<MemInfo>()) != 0)
        {
            long size = mi.RegionSize;
            bool readable = mi.State == 0x1000 && (mi.Protect & 0x100) == 0 && (mi.Protect & 0x01) == 0 &&
                            (mi.Protect & (0x02 | 0x04 | 0x20 | 0x40 | 0x08 | 0x80)) != 0;
            bool canWrite = (mi.Protect & (0x04 | 0x40 | 0x08 | 0x80)) != 0;
            if (readable && size < (1L << 31))
            {
                for (long off = 0; off < size; off += buf.Length - 128) // 128-byte overlap: counts are approximate
                {
                    int n = (int)Math.Min(buf.Length, size - off);
                    if (!ReadProcessMemory(GetCurrentProcess(), mi.BaseAddress + (nint)off, buf, n, out nint got) || got != n) break;
                    scanned += n;
                    var span = buf.AsSpan(0, n);
                    int c8 = Count(span, needle), c16 = Count(span, utf16);
                    u8 += c8; u16 += c16;
                    if (canWrite) writable += c8 + c16;
                    if (n < buf.Length) break;
                }
            }
            long next = (long)mi.BaseAddress + size;
            if (next <= (long)a || next >= 0x7FFF_FFFF_0000) break;
            a = (nint)next;
        }
        return $"text probe: \"{Needle}\" found {u8}x as UTF-8 and {u16}x as UTF-16, {writable} in writable memory ({scanned >> 20} MB read).";
    }

    private static int Count(ReadOnlySpan<byte> hay, ReadOnlySpan<byte> needle)
    {
        int c = 0, i;
        while ((i = hay.IndexOf(needle)) >= 0) { c++; hay = hay[(i + needle.Length)..]; }
        return c;
    }
}
