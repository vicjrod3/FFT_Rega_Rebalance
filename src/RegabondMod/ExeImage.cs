using System.Diagnostics;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Finds code signatures in the game's exe file on disk, mapped to runtime addresses. Unlike a scan of the running
/// game, this still finds a function that another mod has already hooked (its first bytes patched in memory);
/// Reloaded hooks chain with such hooks.
/// </summary>
internal sealed class ExeImage
{
    private readonly byte[] _text;
    private readonly int _textRva;
    private readonly nint _base;

    public ExeImage(nint baseAddress, string? path = null)
    {
        _base = baseAddress;
        path ??= Process.GetCurrentProcess().MainModule!.FileName!;
        byte[] f = File.ReadAllBytes(path);
        int pe = BitConverter.ToInt32(f, 0x3C);
        int sections = BitConverter.ToUInt16(f, pe + 6), optSize = BitConverter.ToUInt16(f, pe + 20);
        int sec = pe + 24 + optSize;
        for (int i = 0; i < sections; i++, sec += 40)
        {
            string name = System.Text.Encoding.ASCII.GetString(f, sec, 8).TrimEnd('\0');
            if (name != ".text") continue;
            int vsize = BitConverter.ToInt32(f, sec + 8), rva = BitConverter.ToInt32(f, sec + 12);
            int rawSize = BitConverter.ToInt32(f, sec + 16), raw = BitConverter.ToInt32(f, sec + 20);
            _textRva = rva;
            _text = new byte[Math.Min(vsize, rawSize)];
            Array.Copy(f, raw, _text, 0, _text.Length);
            return;
        }
        throw new InvalidOperationException("no .text section in the exe");
    }

    /// <summary>The exe file's int at a runtime address in .text (unaffected by other mods' patches).</summary>
    public int Int32At(nint address) => BitConverter.ToInt32(_text, (int)(address - _base - _textRva));

    /// <summary>The exe file's byte at a runtime address in .text.</summary>
    public byte ByteAt(nint address) => _text[(int)(address - _base - _textRva)];

    /// <summary>Runtime address of the signature's first match, or 0.</summary>
    public nint Find(string sig)
    {
        string[] t = sig.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var b = new byte[t.Length]; var known = new bool[t.Length];
        for (int i = 0; i < t.Length; i++) if (t[i] != "??") { b[i] = Convert.ToByte(t[i], 16); known[i] = true; }
        // Anchor on the longest run of known bytes.
        int best = 0, bestLen = 0;
        for (int i = 0; i < t.Length;)
        {
            if (!known[i]) { i++; continue; }
            int j = i; while (j < t.Length && known[j]) j++;
            if (j - i > bestLen) { best = i; bestLen = j - i; }
            i = j;
        }
        var anchor = new ReadOnlySpan<byte>(b, best, bestLen);
        ReadOnlySpan<byte> text = _text;
        for (int from = 0; from < text.Length;)
        {
            int k = text[from..].IndexOf(anchor);
            if (k < 0) return 0;
            int start = from + k - best;
            if (start >= 0 && start + t.Length <= text.Length)
            {
                bool ok = true;
                for (int i = 0; i < t.Length && ok; i++) if (known[i] && text[start + i] != b[i]) ok = false;
                if (ok) return _base + _textRva + start;
            }
            from += k + 1;
        }
        return 0;
    }
}
