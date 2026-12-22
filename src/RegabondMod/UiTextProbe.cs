using System.Runtime.InteropServices;
using System.Text;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Menu text research, step 1 (2.8.5, read-only). Lists every text piece of the UIs shown at that moment (node path,
/// text, text key, visible) in the battle log, so a later build can put "JP Pool: N" on the right one. Called on the
/// game thread from the job grid's and the learn screen's JP callbacks. Never writes to the game.
///
/// The UI layout (registry -> agents -> UIs -> widgets -> layers of nodes; text nodes keep a std::string at +0xD8 and
/// a text key at +0xF8) is from the FFT Multiplayer mod's source (MIT-0), Native/UiNodes.cs and UiProbe.cs.
/// </summary>
internal static unsafe class UiTextProbe
{
    // SetFastForwardBoard: +0x0A mov rax, [rip+registry] (FFT Multiplayer's SetBoardSig).
    private const string SetBoardSig = "48 89 5C 24 08 57 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 48 8B F9 0F B6 DA 4C 8B 48 10 49 8B 41 68 48 8B 48 40 48 85 C9 74 ?? 8D 53 FF E8";
    private const int RegistryAgents = 0x10, AgentSlots = 0x60, Fields = 0x40;
    private const int UiShown = 0x4A, UiWidgets = 0x68, UiWidgetsEnd = 0x70;
    private const int WidgetName = 0x118, WidgetUi = 0x1F0, WidgetRoot = 0x110;
    private const int LayerNode = 1, TextNode = 3, RefNode = 0xC;
    private const int NodeName = 0x08, NodeNext = 0x20, NodeType = 0x34, NodeVisible = 0x90, LayerFirst = 0xD0, RefCache = 0x130;
    private const int TextString = 0xD8, TextSize = 0xE8, TextCapacity = 0xF0, TextKey = 0xF8;
    private const int MaxDumps = 6;

    [StructLayout(LayoutKind.Sequential)]
    private struct Mbi { public nint Base, AllocBase; public uint AllocProtect; public nint Size; public uint State, Protect, Type; }
    [DllImport("kernel32.dll")] private static extern nint VirtualQuery(nint address, out Mbi info, nint length);

    private static nint* _registry;
    private static int _dumps;
    private static readonly Dictionary<string, DateTime> _last = new();

    public static void Install(ExeImage exe, Action<string, bool> log)
    {
        nint a = exe.Find(SetBoardSig);
        if (a == 0) { log("UI text probe: the UI registry wasn't found.", true); return; }
        _registry = (nint*)(a + 0x0A + 7 + *(int*)(a + 0x0A + 3));
        log("UI text probe: on (read-only); lists the job and learn screens' text in the battle log.", false);
    }

    /// <summary>Once per screen visit (10 s apart), at most 6 times a session.</summary>
    public static void Dump(string screen)
    {
        if (_registry == null || _dumps >= MaxDumps) return;
        var now = DateTime.Now;
        if (_last.TryGetValue(screen, out var t) && now - t < TimeSpan.FromSeconds(10)) { _last[screen] = now; return; }
        _last[screen] = now;
        _dumps++;
        try
        {
            var sb = new StringBuilder();
            sb.Append($"ui text ({screen}):\n");
            nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
            nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
            if (agents == 0) { BattleLog.Write($"ui text ({screen}): no UI registry yet"); return; }
            var seen = new HashSet<nint>();
            int lines = 0;
            for (int k = 0; k < AgentSlots; k++)
            {
                nint ag = Readable(agents + k * 8, 8) ? *(nint*)(agents + k * 8) : 0;
                if (ag == 0 || !Readable(ag, Fields * 8)) continue;
                for (int f = 0; f < Fields; f++)
                {
                    nint p = *(nint*)(ag + f * 8);
                    if (TryUi(p, k, f, seen, sb, ref lines)) continue;
                    if (!Readable(p, Fields * 8)) continue;
                    for (int g = 0; g < Fields; g++) TryUi(*(nint*)(p + g * 8), k, f, seen, sb, ref lines);
                }
            }
            BattleLog.Write(sb.ToString().TrimEnd());
        }
        catch (Exception e) { BattleLog.Write($"ui text ({screen}): {e.Message}"); }
    }

    private static bool TryUi(nint p, int agent, int field, HashSet<nint> seen, StringBuilder sb, ref int lines)
    {
        if (!IsUi(p)) return false;
        if (!seen.Add(p) || ((byte*)p)[UiShown] == 0) return true;
        byte** b = *(byte***)(p + UiWidgets), e = *(byte***)(p + UiWidgetsEnd);
        sb.Append($" ui 0x{p:X} (agent +0x{agent * 8:X} field +0x{field * 8:X}), {e - b} widgets\n");
        for (byte** w = b; w < e && w - b < 64; w++)
        {
            byte* wd = *w;
            if (wd == null || !Readable((nint)wd, 0x220)) continue;
            Walk(wd + WidgetRoot, Str(*(byte**)(wd + WidgetName)), 0, sb, ref lines);
        }
        return true;
    }

    private static void Walk(byte* layer, string path, int depth, StringBuilder sb, ref int lines)
    {
        if (depth > 10 || lines > 1500 || !Readable((nint)layer, LayerFirst + 8)) return;
        int guard = 0;
        for (byte* n = *(byte**)(layer + LayerFirst); n != null && guard++ < 256 && Readable((nint)n, 0x140); n = *(byte**)(n + NodeNext))
        {
            int type = *(int*)(n + NodeType);
            string here = path + "/" + Str(*(byte**)(n + NodeName));
            if (type == TextNode)
            {
                lines++;
                sb.Append($"  {here} vis {n[NodeVisible]} key {*(int*)(n + TextKey)} \"{TextOf(n)}\" 0x{(nint)n:X}\n");
            }
            else if (type == LayerNode) Walk(n, here, depth + 1, sb, ref lines);
            else if (type == RefNode)
            {
                byte* c = *(byte**)(n + RefCache);
                if (c != null && Readable((nint)c, 0x220)) Walk(c + WidgetRoot, here + "=" + Str(*(byte**)(c + WidgetName)), depth + 1, sb, ref lines);
            }
        }
    }

    private static bool IsUi(nint p)
    {
        if (!Readable(p + UiWidgets, 16)) return false;
        byte** b = *(byte***)(p + UiWidgets), e = *(byte***)(p + UiWidgetsEnd);
        if (b == null || e <= b || e - b > 2048 || !Readable((nint)b, 8)) return false;
        byte* w = *b;
        return w != null && Readable((nint)w, 0x220) && *(nint*)(w + WidgetUi) == p;
    }

    private static string TextOf(byte* n)
    {
        ulong size = *(ulong*)(n + TextSize), cap = *(ulong*)(n + TextCapacity);
        if (size == 0 || size > 512) return "";
        byte* s = cap >= 16 ? *(byte**)(n + TextString) : n + TextString;
        if (s == null || !Readable((nint)s, (int)size)) return "";
        return Encoding.UTF8.GetString(s, (int)size).Replace("\n", " / ");
    }

    private static string Str(byte* s)
    {
        if (s == null || !Readable((nint)s, 1)) return "?";
        var sb = new StringBuilder();
        for (int k = 0; k < 48 && Readable((nint)(s + k), 1) && s[k] != 0; k++) sb.Append((char)s[k]);
        return sb.ToString();
    }

    private static bool Readable(nint p, int len)
    {
        if (p < 0x10000 || p > 0x7FFFFFFFFFFF) return false;
        nint at = p, end = p + len;
        while (at < end)
        {
            if (VirtualQuery(at, out var m, Marshal.SizeOf<Mbi>()) == 0) return false;
            if (m.State != 0x1000 || (m.Protect & 0xEE) == 0 || (m.Protect & 0x100) != 0) return false; // committed, readable, not guard
            at = m.Base + m.Size;
        }
        return true;
    }
}
