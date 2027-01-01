using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Files made from the player's own game data (Regabond 2027-01-01, "Build them on first launch": no download holds game
/// art). When one is missing from the mod folder, the mod reads the game's file through the game's own file reader
/// (the pack-first virtual file read, fft-tic-reference sub_14006C6F4) at the first world-map encounter or battle load,
/// then writes the result in the background:
/// - the snowy ground textures: bg/textures/NNN/gt_0_mapNNN_map_color_snow.tga for every random map that can snow, the
///   same filter as tools/snow_textures.py (grass and light paths turn white);
/// - the prestige face part lists: ui/ffto/common/face/textureparts/wldface_SSS_RR_uitx.utexpt for every prestige face
///   texture the mod ships (the stock list wldface_115_08's, with its texture name changed).
/// One pass a session at most, nothing a frame. The game's file layer indexes the mod folder at startup, so new files
/// take effect at the next launch (a file made later is not served: a map asking for one drew black, 2027-01-01).
/// Tests\nogamefiles.txt: off.
/// </summary>
internal static unsafe class GameFiles
{
    // the read: int Read(vfs, PathKey*, void* buffer, size_t max, int flag) -> status (negative = error)
    private const string ReadSig = "40 55 53 56 57 41 56 48 8D AC 24 30 E9 FF FF B8 D0 17 00 00 E8";
    // a caller's load of the file layer: mov rcx, [rip+vfs]; lea rdx, [rsp+40]; movsxd r9, r15d; mov r8, r13; mov [rsp+20], esi; call Read
    private const string VfsSig = "48 8B 0D ?? ?? ?? ?? 48 8D 54 24 40 4D 63 CF 4D 8B C5 89 74 24 20 E8";
    // the same caller's path text allocator: mov rsi, [rip+heap]; lea eax, [rdi+rbx]; movzx r14d, ax; add rsi, 0x868
    private const string HeapSig = "48 8B 35 ?? ?? ?? ?? 8D 04 1F 44 0F B7 F0 48 81 C6 68 08 00 00";
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ReadFn(nint vfs, nint key, nint buffer, nint max, int flag);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint AllocFn(nint heap, nint size);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void FreeFn(nint heap, nint p, nint zero);

    public static readonly int[] SnowMaps = { 71, 72, 74, 77, 78, 79, 80, 81, 83, 84, 85, 86, 87, 88, 89, 90 };
    private const string StockParts = "ui/ffto/common/face/textureparts/wldface_115_08_uitx.utexpt";
    private const int MaxBytes = 32 << 20;   // the largest map colour texture is 16 MiB + 44 bytes

    private static ReadFn? _read; private static nint* _vfs, _heapPtr;
    private static string _dir = "", _tex = "", _parts = "", _faceTex = "";
    private static Action<string, bool> _log = (_, _) => { };
    private static int _tries; private static bool _done;
    private static readonly List<int> _snowMissing = new();
    private static readonly List<string> _facesMissing = new();

    public static void Install(ExeImage exe, nint b, string modDir, Action<string, bool> log)
    {
        _log = log;
        if (File.Exists(Path.Combine(modDir, "Tests", "nogamefiles.txt"))) { log("game files: off (Tests\\nogamefiles.txt).", false); return; }
        _dir = Path.Combine(modDir, "FFTIVC", "data", "enhanced");
        _tex = Path.Combine(_dir, "bg", "textures");
        _faceTex = Path.Combine(_dir, "ui", "ffto", "common", "face", "texture");
        _parts = Path.Combine(_dir, "ui", "ffto", "common", "face", "textureparts");
        foreach (int m in SnowMaps)
            if (!File.Exists(SnowPath(m))) _snowMissing.Add(m);
        if (Directory.Exists(_faceTex))
            foreach (string f in Directory.GetFiles(_faceTex, "wldface_*_uitx.tex"))
            {
                string n = Path.GetFileNameWithoutExtension(f);                       // wldface_088_08_uitx
                if (!File.Exists(Path.Combine(_parts, n + ".utexpt"))) _facesMissing.Add(n.Substring(8, 6)); // 088_08
            }
        if (_snowMissing.Count == 0 && _facesMissing.Count == 0) { _done = true; return; }
        nint read = exe.Find(ReadSig), v = exe.Find(VfsSig), hp = exe.Find(HeapSig);
        if (read == 0 || v == 0 || hp == 0) { log("game files: the game's file reader wasn't found - snowy ground and prestige face parts stay missing.", true); _done = true; return; }
        _read = Marshal.GetDelegateForFunctionPointer<ReadFn>(read);
        _vfs = (nint*)(v + 7 + exe.Int32At(v + 3));
        _heapPtr = (nint*)(hp + 7 + exe.Int32At(hp + 3));
        log($"game files: {_snowMissing.Count} snowy ground textures and {_facesMissing.Count} prestige face part lists to make from "
            + "the game's own files at the first encounter or battle (they show from the next launch).", false);
    }

    public static string SnowPath(int m) => Path.Combine(_tex, m.ToString("D3"), $"gt_0_map{m:D3}_map_color_snow.tga");

    /// <summary>Called on the game thread at a world-map encounter roll and at battle load: reads what is missing once
    /// (the file layer is up by then) and hands the work to a background thread.</summary>
    public static void Run()
    {
        if (_done || _read == null) return;
        if (*_vfs == 0 || *_heapPtr == 0) return;
        if (++_tries > 3) { _done = true; return; }
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var snow = new List<(int map, byte[] tga)>();
        byte[]? parts = null;
        string err = "";
        nint buf = Marshal.AllocHGlobal(MaxBytes);
        try
        {
            foreach (int m in _snowMissing)
            {
                int n = ReadFile($"bg/textures/{m:D3}/gt_0_map{m:D3}_map_color.tga", buf, out string e);
                if (n < 0) { err += (err.Length > 0 ? "; " : "") + e; continue; }
                byte[] d = new byte[18];
                Marshal.Copy(buf, d, 0, 18);
                int w = d[12] | d[13] << 8, h = d[14] | d[15] << 8, size = 18 + d[0] + w * h * (d[16] / 8);
                if (d[2] != 2 || d[1] != 0 || (d[16] != 24 && d[16] != 32) || size > MaxBytes) { err += (err.Length > 0 ? "; " : "") + $"map {m}: not a plain TGA (type {d[2]}, {d[16]} bpp, {size} bytes)"; continue; }
                // the TGA 2.0 footer (26 bytes: two offsets, "TRUEVISION-XFILE.\0") right after the texels
                if (size + 26 <= MaxBytes && Marshal.PtrToStringAnsi(buf + size + 8, 16) == "TRUEVISION-XFILE") size += 26;
                var t = new byte[size];
                Marshal.Copy(buf, t, 0, size);
                snow.Add((m, t));
            }
            if (_facesMissing.Count > 0)
            {
                int n = ReadFile(StockParts, buf, out string e, 0x10000);
                if (n < 0) err = e;
                else
                {
                    var p = new byte[0x10000];
                    Marshal.Copy(buf, p, 0, p.Length);
                    int end = p.Length; while (end > 0 && p[end - 1] == 0) end--;     // the list ends with "All\0"
                    parts = p.AsSpan(0, end + 1).ToArray();
                }
            }
        }
        catch (Exception e) { err = e.Message; }
        finally { Marshal.FreeHGlobal(buf); }
        long readMs = sw.ElapsedMilliseconds;
        if (snow.Count == 0 && parts == null)
        {
            if (BattleLog.On) BattleLog.Write($"game files: nothing read yet (try {_tries}: {err})");
            return;
        }
        _done = true;
        var faces = _facesMissing.ToArray();
        new Thread(() => Write(snow, parts, faces, readMs, err)) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Regabond game files" }.Start();
    }

    /// <summary>The game's path key, built as the callers of the read build it inline: {+0 allocator (the game's),
    /// +8 text, +16 u16 length, +18 u16 half (length + 1), +20 u16 where the base name starts in the second half,
    /// +22 u8 base name length}. The text holds the lower-case path, then a copy cut into directory and base name.</summary>
    private static int ReadFile(string path, nint buffer, out string err, int max = MaxBytes)
    {
        err = "";
        path = path.Replace('\\', '/').ToLowerInvariant();
        int len = path.Length, half = len + 1, slash = path.LastIndexOf('/'), dot = path.LastIndexOf('.');
        nint heap = *_heapPtr + 0x868, vt = *(nint*)heap;
        nint text = Marshal.GetDelegateForFunctionPointer<AllocFn>(*(nint*)(vt + 0x10))(heap, half * 2), key = Marshal.AllocHGlobal(32);
        if (text == 0) { Marshal.FreeHGlobal(key); err = "no memory for the path"; return -1; }
        try
        {
            byte* t = (byte*)text;
            for (int i = 0; i < len; i++) t[i] = t[half + i] = (byte)path[i];
            t[len] = 0; t[half + len] = 0;
            int start = slash + 1;
            if (slash >= 0) t[half + slash] = 0;                  // the copy: directory \0 base name
            byte* k = (byte*)key;
            new Span<byte>(k, 32).Clear();
            *(nint*)k = heap;
            *(nint*)(k + 8) = text;
            *(ushort*)(k + 16) = (ushort)len;
            *(ushort*)(k + 18) = (ushort)half;
            if (dot > start)
            {
                t[half + dot] = 0;                                // base name \0 extension
                *(ushort*)(k + 20) = (ushort)(half + start);
                k[22] = (byte)(dot - start);
            }
            new Span<byte>((void*)buffer, Math.Min(max, MaxBytes)).Clear();
            int r = _read!(*_vfs, key, buffer, max, 0);
            if (r < 0) { err = $"{path}: error 0x{r:X8}"; return -1; }
            return 0;
        }
        finally
        {   // as the game's release (StringHandle_Release): the allocator's free, slot 3
            Marshal.GetDelegateForFunctionPointer<FreeFn>(*(nint*)(vt + 0x18))(heap, *(nint*)((byte*)key + 8), 0);
            Marshal.FreeHGlobal(key);
        }
    }

    private static void Write(List<(int map, byte[] tga)> snow, byte[]? parts, string[] faces, long readMs, string err)
    {
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var made = new List<int>();
            foreach (var (m, d) in snow)
            {
                Snow(d);
                string dst = SnowPath(m);
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                File.WriteAllBytes(dst + ".tmp", d);
                File.Move(dst + ".tmp", dst, true);
                made.Add(m);                                           // not told to Weather: the file layer only serves
                                                                       // files that were there at startup (a map asking
                                                                       // for a newer one draws black, seen 2027-01-01)
            }
            int faceCount = 0;
            if (parts != null)
            {
                byte[] stock = System.Text.Encoding.ASCII.GetBytes("wldface_115_08");
                int at = parts.AsSpan().IndexOf(stock);
                if (at < 0) err = "the stock face part list names no wldface_115_08";
                else
                {
                    Directory.CreateDirectory(_parts);
                    foreach (string f in faces)                            // "088_08"
                    {
                        var p = (byte[])parts.Clone();
                        System.Text.Encoding.ASCII.GetBytes("wldface_" + f).CopyTo(p, at);
                        File.WriteAllBytes(Path.Combine(_parts, $"wldface_{f}_uitx.utexpt"), p);
                        faceCount++;
                    }
                }
            }
            _log($"game files: made {made.Count} snowy ground textures ({string.Join(", ", made)}) and {faceCount} prestige face part lists "
                 + $"from the game's files (read {readMs} ms on the game thread, written in {sw.ElapsedMilliseconds} ms in the background)"
                 + (err.Length > 0 ? $"; not made: {err}" : "") + ". They show from the next launch.", err.Length > 0);
        }
        catch (Exception e) { _log($"game files failed: {e.Message}", true); }
    }

    /// <summary>tools/snow_textures.py's filter, in place on a true-colour TGA (BGR[A] texels).</summary>
    private static void Snow(byte[] d)
    {
        int w = d[12] | d[13] << 8, h = d[14] | d[15] << 8, bp = d[16] / 8, off = 18 + d[0];
        var cache = new Dictionary<int, int>();
        for (int p = off, end = off + w * h * bp; p < end; p += bp)
        {
            int key = d[p] | d[p + 1] << 8 | d[p + 2] << 16;
            if (!cache.TryGetValue(key, out int v))
            {
                int b = d[p], g = d[p + 1], r = d[p + 2];
                double k;
                if (g > r * 1.02 && g > b * 1.1) k = Math.Min(1.0, (g - Math.Max(r, b * 1.1)) / 18 + 0.55);
                else if (r > g && g > b && r - b > 50 && r + g + b > 330) k = 0.6;
                else k = 0;
                k *= 0.92;
                v = k == 0 ? -1 : (int)(b * (1 - k) + (246 + b * .04) * k) | (int)(g * (1 - k) + (234 + g * .08) * k) << 8
                                  | (int)(r * (1 - k) + (228 + r * .1) * k) << 16;
                cache[key] = v;
            }
            if (v < 0) continue;
            d[p] = (byte)v; d[p + 1] = (byte)(v >> 8); d[p + 2] = (byte)(v >> 16);
        }
    }
}
