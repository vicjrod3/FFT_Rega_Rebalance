using System.Runtime.InteropServices;
using System.Text;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Menu text research, step 1 (2.8.8, read-only, the safer probe). The 2.8.6 version read every UI from inside the menu
/// build and crashed. This one: a request (learn list built, ability bought) only arms a timer; the read happens on
/// the game thread at the per-frame input update, 2.5 s later, outside any build. It walks only shown widgets and
/// visible nodes, checks every pointer, stops at 300 text lines or 250 ms, runs once per screen and at most 3 times a
/// session, and turns itself off on any error. Never writes to the game.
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
    private const int MaxDumps = 3, MaxLines = 700, WidgetShown = 0x1A0;
    // The action manager's per-frame input update (FFT Multiplayer's FrameHook.UpdateActionsSig; other mods chain it).
    private const string UpdateActionsSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 40 33 ED 48 8B FA 48 8B D9 40 38 A9 9F 35 00 00";
    [Reloaded.Hooks.Definitions.X64.Function(Reloaded.Hooks.Definitions.X64.CallingConventions.Microsoft)]
    public delegate void UpdateActionsFn(nint manager, nint pad);
    private static Reloaded.Hooks.Definitions.IHook<UpdateActionsFn>? _frameHook;
    private static UpdateActionsFn? _frameFn;
    private static string? _pending; private static DateTime _due; private static bool _off;
    private static System.Diagnostics.Stopwatch _clock = new();

    [StructLayout(LayoutKind.Sequential)]
    private struct Mbi { public nint Base, AllocBase; public uint AllocProtect; public nint Size; public uint State, Protect, Type; }
    [DllImport("kernel32.dll")] private static extern nint VirtualQuery(nint address, out Mbi info, nint length);

    private static nint* _registry;
    private static int _dumps;

    public static void Install(ExeImage exe, Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks hooks, Action<string, bool> log)
    {
        nint a = exe.Find(SetBoardSig), f = exe.Find(UpdateActionsSig);
        if (a == 0 || f == 0) { log("UI text probe: the UI registry or the frame update wasn't found; probe off.", true); return; }
        _registry = (nint*)(a + 0x0A + 7 + *(int*)(a + 0x0A + 3));
        nint t = exe.Find(SetTextSig);
        if (t == 0) { log("GJP line: the UI text setter wasn't found; line off.", true); return; }
        _setText = (delegate* unmanaged<byte*, byte*, void>)t;
        nint cl = exe.Find(CloneNodeSig), ins = exe.Find(InsertAfterSig);
        if (cl != 0 && ins != 0) { _cloneNode = (delegate* unmanaged<nint, byte*, byte, byte*>)cl; _insertAfter = (delegate* unmanaged<byte*, byte*, byte*, void>)ins; }
        else log("GJP: the UI node copy wasn't found; no GJP pieces.", true);
        _frameHook = hooks.CreateHook(_frameFn = OnFrame, (long)f).Activate();
        log("GJP line: on (job and learn screens' help line).", false);
    }

    // ---- 2.8.12: the GJP line ----------------------------------------------------------------------------
    // The 2.8.11 probe found the job screen's help line: widget "Status" > TextArea > Text (plain text, key 0), holding
    // "Change to a different job or learn new abilities." on the job grid and "Use a job's JP to learn abilities." on
    // the learn screen. The pool is appended to exactly those two strings, with the game's own text setter, on the
    // per-frame tick; any other text on that node is left alone, and any error turns the line off for the session.
    private const string SetTextSig = "40 53 48 83 EC 20 48 8B D9 48 85 D2 74 51 48 8D 81 D8 00 00 00 48 83 78 18 10 72 03";
    private static readonly string[] HelpLines = { "Change to a different job or learn new abilities.", "Use a job's JP to learn abilities." };
    private const string PoolTag = "   GJP: ";
    private static delegate* unmanaged<byte*, byte*, void> _setText;
    private static byte* _helpNode;
    private static DateTime _locateDue = DateTime.MaxValue;
    private static nint _buffer;
    /// <summary>The selected menu unit's pool, or -1 when the pool is off (set by JpPool).</summary>
    public static Func<int>? SelectedPool;

    /// <summary>From the learn-list/purchase hooks: the job or learn screen is up; find its help line shortly.</summary>
    public static void Request(string screen)
    {
        if (_off || _registry == null || _setText == null) return;
        if (_locateDue == DateTime.MaxValue) _locateDue = DateTime.Now.AddSeconds(0.4);
    }

    private static void OnFrame(nint manager, nint pad)
    {
        _frameHook!.OriginalFunction(manager, pad);
        if (_off) return;
        try
        {
            if (DateTime.Now >= _locateDue) { _locateDue = DateTime.MaxValue; Locate(); LocateValues(); }
            if (_helpNode != null) PoolLine();
            if (_copies.Count > 0) ValueLines();
        }
        catch (Exception e) { _off = true; _helpNode = null; BattleLog.Write($"GJP line: off ({e.Message})"); }
    }

    private static void Locate()
    {
        _pages.Clear(); _clock.Restart();
        byte* found = null;
        nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
        nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
        if (agents == 0) return;
        var seen = new HashSet<nint>();
        for (int k = 0; k < AgentSlots && found == null && _clock.ElapsedMilliseconds < 100; k++)
        {
            nint ag = Readable(agents + k * 8, 8) ? *(nint*)(agents + k * 8) : 0;
            if (ag == 0 || !Readable(ag, Fields * 8)) continue;
            for (int f = 0; f < Fields && found == null; f++)
            {
                nint p = *(nint*)(ag + f * 8);
                found = FindHelp(p, seen);
                if (found == null && Readable(p, Fields * 8))
                    for (int g = 0; g < Fields && found == null; g++) found = FindHelp(*(nint*)(p + g * 8), seen);
            }
        }
        if (found != _helpNode) BattleLog.Write(found != null ? $"GJP line: help line found ({_clock.ElapsedMilliseconds} ms)" : "GJP line: help line not found");
        _helpNode = found;
    }

    private static byte* FindHelp(nint p, HashSet<nint> seen)
    {
        if (!IsUi(p) || !seen.Add(p) || ((byte*)p)[UiShown] == 0) return null;
        byte** b = *(byte***)(p + UiWidgets), e = *(byte***)(p + UiWidgetsEnd);
        if (e - b > 1000) return null;
        for (byte** w = b; w < e && w - b < 2048; w++)
        {
            if (!Readable((nint)w, 8)) break;
            byte* wd = *w;
            if (wd == null || !Readable((nint)wd, 0x220) || wd[WidgetShown] == 0 || Str(*(byte**)(wd + WidgetName)) != "Status") continue;
            byte* area = Child(wd + WidgetRoot, "LayerRoot", LayerNode);
            byte* refArea = area == null ? null : Child(area, "TextArea", RefNode);
            byte* comp = refArea == null ? null : *(byte**)(refArea + RefCache);
            if (comp == null || !Readable((nint)comp, 0x220)) continue;
            byte* inner = Child(comp + WidgetRoot, "LayerRoot", LayerNode);
            byte* text = inner == null ? null : Child(inner, "Text", TextNode);
            if (text != null) return text;
        }
        return null;
    }

    private static byte* Child(byte* layer, string name, int type)
    {
        if (!Readable((nint)layer, LayerFirst + 8)) return null;
        int guard = 0;
        for (byte* n = *(byte**)(layer + LayerFirst); n != null && guard++ < 256 && Readable((nint)n, 0x140); n = *(byte**)(n + NodeNext))
            if (*(int*)(n + NodeType) == type && Str(*(byte**)(n + NodeName)) == name) return n;
        return null;
    }

    // ---- 2.8.15: GJP pieces of its own ----------------------------------------------------------------------
    // Copies of existing text pieces, made with the UI library's node copy and linked after the original (as the
    // FFT Multiplayer mod adds its rows), then given their own text with the game's setter:
    //  - every job card (the grid's pop-up card and the learn screen's card): a copy of the card's "JP" title
    //    (GroupJp/TitleJp), placed right of the JP value, reading "GJP N";
    //  - the header (job grid only, while no job card shows): a copy of the job's JP number (TextJobJp) one row
    //    lower, reading "GJP N". The game's own JP pieces are never changed.
    // Copies are checked every frame (still linked in their layer) and made again at the next screen visit if gone.
    private const string CloneNodeSig = "48 89 5C 24 20 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 30 48 8B E9 44 88 44 24 20 8B 4A 34 33 F6 45 8A E0 48 8B DA 83 F9 07";
    private const string InsertAfterSig = "48 89 5C 24 10 57 48 83 EC 20 48 83 62 20 00 48 8B DA 48 83 62 28 00 48 8B F9 48 89 4A 18 8B 41 30 89 42 30";
    private static delegate* unmanaged<nint, byte*, byte, byte*> _cloneNode;
    private static delegate* unmanaged<byte*, byte*, byte*, void> _insertAfter;
    private const int NodeParent = 0x18, NodeX = 0x38, NodeY = 0x3C, NodeW = 0x40, NodeH = 0x44, NodeOpacity = 0x6C, NodeDirty = 0x95;
    private const int CardGjpX = 290, HeaderRow = 30;
    private sealed class Copy { public nint Node, Parent, Original; public bool Header, Image, Value; public string Shown = ""; }
    private static readonly Dictionary<nint, (nint node, int x)> _cardValueX = new();
    private static readonly List<Copy> _copies = new();
    private static readonly List<nint> _cardTitles = new();
    // Each text piece's chain above it (layers, reference nodes and their components), for "is this card showing".
    private static readonly Dictionary<nint, nint[]> _ancestors = new();
    private static readonly Dictionary<nint, nint[]> _cardChains = new();
    private static readonly Stack<nint> _chain = new();
    private static bool _panelLogged;

    private static void LocateValues()
    {
        if (_cloneNode == null || _insertAfter == null) return;
        _pages.Clear(); _clock.Restart();
        var texts = new List<(nint node, string path, nint ui)>();
        _ancestors.Clear();
        nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
        nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
        if (agents == 0) return;
        var seen = new HashSet<nint>();
        for (int k = 0; k < AgentSlots && _clock.ElapsedMilliseconds < 150; k++)
        {
            nint ag = Readable(agents + k * 8, 8) ? *(nint*)(agents + k * 8) : 0;
            if (ag == 0 || !Readable(ag, Fields * 8)) continue;
            for (int f = 0; f < Fields; f++)
            {
                nint p = *(nint*)(ag + f * 8);
                Collect(p, seen, texts);
                if (!IsUi(p) && Readable(p, Fields * 8))
                    for (int g = 0; g < Fields; g++) Collect(*(nint*)(p + g * 8), seen, texts);
            }
        }
        _copies.RemoveAll(c => !Alive(c));
        _cardTitles.Clear(); _cardChains.Clear(); _cardValueX.Clear();
        int made = 0;
        foreach (var (n, path, ui) in texts)
        {
            bool card = path.EndsWith("/GroupJp/TitleJp") && *(int*)((byte*)n + TextKey) == 1034;
            bool header = path.Contains("Status/") && path.Contains("UnitInfoLeft=UnitInfoLeft/LayerAll/") && path.EndsWith("/TextJobJp");
            if (!card && !header) continue;
            if (card) { _cardTitles.Add(n); _cardChains[n] = _ancestors.TryGetValue(n, out var ch) ? ch : Array.Empty<nint>(); }
            if (_copies.Any(c => c.Original == n)) continue;
            byte* parent = *(byte**)((byte*)n + NodeParent);
            if (parent == null || !Readable((nint)parent, LayerFirst + 8)) continue;
            byte* copy = _cloneNode(ui, (byte*)n, 1);
            if (copy == null || !Readable((nint)copy, 0x140) || *(int*)(copy + NodeType) != TextNode) { BattleLog.Write($"GJP: copying {path} failed"); continue; }
            copy[NodeVisible] = 0;
            _insertAfter(parent, copy, (byte*)n);
            *(int*)(copy + TextKey) = 0; // our own text, not the game's "JP"
            int x = *(int*)((byte*)n + NodeX), y = *(int*)((byte*)n + NodeY);
            int cx = CardGjpX;
            if (card)
            {
                // Line up with the EXP row's "To Next Level" label (absolute x, through the card's layers).
                string prefix = path[..path.LastIndexOf("/GroupJp/", StringComparison.Ordinal)];
                var lvUp = texts.FirstOrDefault(t => t.path.StartsWith(prefix + "/GroupJobEXP/", StringComparison.Ordinal) && t.path.EndsWith("/Group04/TextLvUp"));
                if (lvUp.node != 0 && _ancestors.ContainsKey(lvUp.node) && _ancestors.ContainsKey(n))
                    cx = AbsX(lvUp.node) - AbsX(n) + x;
                var num = texts.FirstOrDefault(t => t.path.StartsWith(prefix + "/GroupJobEXP/", StringComparison.Ordinal) && t.path.Contains("/Group04/NumLvUp=") && t.path.EndsWith("/TextNum"));
                if (num.node != 0 && _ancestors.ContainsKey(num.node))
                    _cardValueX[n] = (num.node, AbsX(num.node) - AbsX(n) + x);
            }
            *(int*)(copy + NodeX) = card ? cx : x;
            *(int*)(copy + NodeY) = card ? y : y + HeaderRow;
            copy[NodeDirty] = 1;
            _copies.Add(new Copy { Node = (nint)copy, Parent = (nint)parent, Original = n, Header = header });
            if (card)
            {
                // The card's green bar left of "JP" (NineGrid04, 16 px left of the title): copied left of "GJP".
                byte* bar = null; int g = 0;
                for (byte* m = *(byte**)(parent + LayerFirst); m != null && g++ < 32 && Readable((nint)m, 0x48); m = *(byte**)(m + NodeNext))
                    if (Str(*(byte**)(m + NodeName)) == "NineGrid04" && *(int*)(m + NodeType) == 2) bar = m;
                if (bar != null)
                {
                    byte* barCopy = _cloneNode(ui, bar, 1);
                    if (barCopy != null && Readable((nint)barCopy, 0x140) && *(int*)(barCopy + NodeType) == 2)
                    {
                        barCopy[NodeVisible] = 0;
                        _insertAfter(parent, barCopy, bar);
                        *(int*)(barCopy + NodeX) = cx + (*(int*)(bar + NodeX) - x);
                        *(int*)(barCopy + NodeY) = *(int*)(bar + NodeY);
                        barCopy[NodeDirty] = 1;
                        _copies.Add(new Copy { Node = (nint)barCopy, Parent = (nint)parent, Original = (nint)bar, Image = true });
                    }
                }
                if (_cardValueX.TryGetValue(n, out var val))
                {
                    byte* vCopy = _cloneNode(ui, (byte*)val.node, 1);
                    if (vCopy != null && Readable((nint)vCopy, 0x140) && *(int*)(vCopy + NodeType) == TextNode)
                    {
                        vCopy[NodeVisible] = 0;
                        _insertAfter(parent, vCopy, copy);
                        *(int*)(vCopy + TextKey) = 0;
                        *(int*)(vCopy + NodeX) = val.x;
                        *(int*)(vCopy + NodeY) = 0; // the JP value's row (the Jp number sits at y 0 in this layer)
                        vCopy[NodeDirty] = 1;
                        _copies.Add(new Copy { Node = (nint)vCopy, Parent = (nint)parent, Original = val.node, Value = true });
                        BattleLog.Write($"GJP: card label x {cx}, value x {val.x}");
                    }
                }
            }
            made++;
            var sib = new StringBuilder();
            int guard = 0;
            for (byte* m = *(byte**)(parent + LayerFirst); m != null && guard++ < 32 && Readable((nint)m, 0x48); m = *(byte**)(m + NodeNext))
                sib.Append($" {Str(*(byte**)(m + NodeName))}({*(int*)(m + NodeX)},{*(int*)(m + NodeY)} {*(int*)(m + NodeW)}x{*(int*)(m + NodeH)})");
            BattleLog.Write($"GJP: copy of {path} at ({*(int*)(copy + NodeX)},{*(int*)(copy + NodeY)}); layer:{sib}");
        }
        BattleLog.Write($"GJP: {made} piece(s) made, {_copies.Count} in use, {_cardTitles.Count} job card(s) ({_clock.ElapsedMilliseconds} ms)");
    }

    private static bool Alive(Copy c)
    {
        byte* parent = (byte*)c.Parent;
        if (!Readable(c.Parent, LayerFirst + 8)) return false;
        int guard = 0;
        for (byte* n = *(byte**)(parent + LayerFirst); n != null && guard++ < 256 && Readable((nint)n, 0x40); n = *(byte**)(n + NodeNext))
            if (n == (byte*)c.Node) return true;
        return false;
    }

    /// <summary>X through every layer, reference node and component root above a piece (its recorded chain).</summary>
    private static int AbsX(nint node)
    {
        int x = *(int*)((byte*)node + NodeX);
        foreach (nint a in _ancestors[node])
            x += a < 0 ? *(int*)((byte*)(-a) + WidgetRoot + NodeX) : *(int*)((byte*)a + NodeX);
        return x;
    }

    private static string _headerState = "";

    /// <summary>A job card's "JP" title, every layer and reference node above it visible and not faded, and every
    /// component on the way shown.</summary>
    private static bool CardShowing(nint title)
    {
        if (!Showing((byte*)title)) return false;
        if (!_cardChains.TryGetValue(title, out var chain)) return false;
        foreach (nint a in chain)
        {
            if (a < 0)
            {
                byte* c = (byte*)(-a);
                if (!Readable((nint)c, 0x220) || c[WidgetShown] == 0) return false;
                continue;
            }
            byte* n = (byte*)a;
            if (!Readable(a, 0x140) || n[NodeVisible] == 0 || *(float*)(n + NodeOpacity) <= 0.01f) return false;
        }
        return true;
    }

    /// <summary>Shown: the piece and every layer above it visible and not faded out, and its component shown.</summary>
    private static bool Showing(byte* n)
    {
        for (int d = 0; d < 24 && n != null; d++)
        {
            if (!Readable((nint)n, 0x140)) return false;
            if (n[NodeVisible] == 0 || *(float*)(n + NodeOpacity) <= 0.01f) return false;
            byte* up = *(byte**)(n + NodeParent);
            if (up == null)
            {
                byte* comp = n - WidgetRoot; // a component's root layer
                return !Readable((nint)comp, 0x220) || comp[WidgetShown] != 0;
            }
            n = up;
        }
        return true;
    }

    private static void Collect(nint p, HashSet<nint> seen, List<(nint, string, nint)> texts)
    {
        if (!IsUi(p) || !seen.Add(p) || ((byte*)p)[UiShown] == 0) return;
        byte** b = *(byte***)(p + UiWidgets), e = *(byte***)(p + UiWidgetsEnd);
        if (e - b > 1000) return;
        int count = 0;
        for (byte** w = b; w < e && w - b < 2048 && _clock.ElapsedMilliseconds < 150; w++)
        {
            if (!Readable((nint)w, 8)) break;
            byte* wd = *w;
            if (wd == null || !Readable((nint)wd, 0x220) || wd[WidgetShown] == 0) continue;
            CollectLayer(wd + WidgetRoot, Str(*(byte**)(wd + WidgetName)), p, texts, ref count, 0);
        }
    }

    private static void CollectLayer(byte* layer, string path, nint ui, List<(nint, string, nint)> texts, ref int count, int depth)
    {
        if (depth > 10 || count > 4000 || !Readable((nint)layer, LayerFirst + 8)) return;
        int guard = 0;
        for (byte* n = *(byte**)(layer + LayerFirst); n != null && guard++ < 256 && Readable((nint)n, 0x140); n = *(byte**)(n + NodeNext))
        {
            int type = *(int*)(n + NodeType);
            string here = path + "/" + Str(*(byte**)(n + NodeName));
            if (type == TextNode)
            {
                count++; texts.Add(((nint)n, here, ui));
                if (here.EndsWith("/GroupJp/TitleJp") || here.EndsWith("/Group04/TextLvUp") || (here.Contains("/Group04/NumLvUp=") && here.EndsWith("/TextNum")))
                    _ancestors[(nint)n] = _chain.ToArray();
            }
            else if (type == LayerNode) { _chain.Push((nint)n); CollectLayer(n, here, ui, texts, ref count, depth + 1); _chain.Pop(); }
            else if (type == RefNode)
            {
                byte* c = *(byte**)(n + RefCache);
                if (c != null && Readable((nint)c, 0x220))
                {
                    _chain.Push((nint)n); _chain.Push(-(nint)c); // a component: negative = check its shown flag
                    CollectLayer(c + WidgetRoot, here + "=" + Str(*(byte**)(c + WidgetName)), ui, texts, ref count, depth + 1);
                    _chain.Pop(); _chain.Pop();
                }
            }
        }
    }

    private static void ValueLines()
    {
        _pages.Clear();
        int pool = SelectedPool?.Invoke() ?? -1;
        bool cardUp = _cardTitles.Any(CardShowing);
        bool grid = OnJobGrid();
        string state = $"grid {grid}, card {cardUp}";
        if (state != _headerState) { _headerState = state; BattleLog.Write($"GJP header: {state}"); }
        foreach (var c in _copies.ToArray())
        {
            if (!Alive(c)) { _copies.Remove(c); continue; }
            byte* n = (byte*)c.Node;
            bool show = pool >= 0 && (!c.Header || (grid && !cardUp));
            bool hasValue = !c.Header && !c.Value && _copies.Any(v => v.Value && v.Parent == c.Parent);
            string text = !show ? "" : c.Value ? pool.ToString() : c.Header || !hasValue ? $"GJP {pool}" : "GJP";
            if (n[NodeVisible] != (show ? 1 : 0)) { n[NodeVisible] = (byte)(show ? 1 : 0); n[NodeDirty] = 1; }
            if (show && !c.Image && c.Shown != text)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
                if (_buffer == 0) _buffer = Marshal.AllocHGlobal(512);
                Marshal.Copy(bytes, 0, _buffer, bytes.Length);
                _setText(n, (byte*)_buffer);
                c.Shown = text;
            }
        }
    }

    private static bool OnJobGrid()
    {
        byte* h = _helpNode;
        return h != null && Readable((nint)h, 0x140) && TextOf(h).StartsWith(HelpLines[0], StringComparison.Ordinal);
    }

    private static void PoolLine()
    {
        _pages.Clear();
        byte* n = _helpNode;
        if (!Readable((nint)n, 0x140) || *(int*)(n + NodeType) != TextNode) { _helpNode = null; return; }
        string now = TextOf(n);
        string? help = null;
        foreach (var h in HelpLines) if (now == h || now.StartsWith(h + PoolTag, StringComparison.Ordinal)) help = h;
        if (help == null) return; // another text (or a freed node): never touched
        int pool = SelectedPool?.Invoke() ?? -1;
        string want = help; // 2.8.14: the help line is vanilla again (GJP has its own spots); this only undoes our old suffix
        _ = pool;
        if (now == want) return;
        byte[] bytes = Encoding.UTF8.GetBytes(want + "\0");
        if (_buffer == 0) _buffer = Marshal.AllocHGlobal(512);
        if (bytes.Length > 512) return;
        Marshal.Copy(bytes, 0, _buffer, bytes.Length);
        _setText(n, (byte*)_buffer);
    }

    private static void Dump(string screen)
    {
        _dumps++;
        _clock.Restart();
        _pages.Clear(); _uis = _shownUis = _shownWidgets = 0;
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
            sb.Append($" ({_uis} UIs, {_shownUis} shown, {_shownWidgets} shown widgets, {lines} lines, {_clock.ElapsedMilliseconds} ms)");
            BattleLog.Write(sb.ToString().TrimEnd());
        }
        catch (Exception e) { _off = true; BattleLog.Write($"ui text ({screen}): {e.Message}; probe off"); }
    }

    private static bool TryUi(nint p, int agent, int field, HashSet<nint> seen, StringBuilder sb, ref int lines)
    {
        if (!IsUi(p)) return false;
        if (!seen.Contains(p)) { _uis++; if (((byte*)p)[UiShown] != 0) _shownUis++; }
        if (!seen.Add(p) || ((byte*)p)[UiShown] == 0 || lines >= MaxLines || _clock.ElapsedMilliseconds > 300) return true;
        byte** b = *(byte***)(p + UiWidgets), e = *(byte***)(p + UiWidgetsEnd);
        // 2.8.11: the battle HUD (~1400 widgets, kept "shown" in the menus) ate 2.8.10's whole budget; skip it, and give
        // each other UI at most 60 text lines so every shown UI gets listed.
        if (e - b > 1000) { sb.Append($" ui 0x{p:X}: {e - b} widgets, skipped (battle HUD)\n"); return true; }
        _uiStart = lines;
        sb.Append($" ui 0x{p:X} (agent +0x{agent * 8:X} field +0x{field * 8:X}), {e - b} widgets\n");
        var names = new StringBuilder();
        // All widgets (2.8.9 stopped at 64, and the menus' UI has ~1400); only text pieces that hold text are listed.
        for (byte** w = b; w < e && w - b < 2048; w++)
        {
            if (!Readable((nint)w, 8)) break;
            byte* wd = *w;
            if (wd == null || !Readable((nint)wd, 0x220) || wd[WidgetShown] == 0) continue;
            _shownWidgets++;
            string name = Str(*(byte**)(wd + WidgetName));
            if (names.Length < 1500) names.Append(name).Append(' ');
            if (lines - _uiStart < 60) Walk(wd + WidgetRoot, name, 0, sb, ref lines);
        }
        sb.Append($"  shown widgets: {names}\n");
        return true;
    }

    private static void Walk(byte* layer, string path, int depth, StringBuilder sb, ref int lines)
    {
        if (depth > 10 || lines >= MaxLines || _clock.ElapsedMilliseconds > 300 || !Readable((nint)layer, LayerFirst + 8)) return;
        int guard = 0;
        for (byte* n = *(byte**)(layer + LayerFirst); n != null && guard++ < 256 && Readable((nint)n, 0x140); n = *(byte**)(n + NodeNext))
        {
            if (lines >= MaxLines || lines - _uiStart >= 80) return;
            if (n[NodeVisible] == 0) continue;
            int type = *(int*)(n + NodeType);
            string here = path + "/" + Str(*(byte**)(n + NodeName));
            if (type == TextNode)
            {
                if (*(ulong*)(n + TextSize) == 0) continue;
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

    private static readonly Dictionary<long, bool> _pages = new();
    private static int _uis, _shownUis, _shownWidgets, _uiStart;

    /// <summary>Committed, readable, not a guard page; per 4 KB page, cached for one read.</summary>
    private static bool Readable(nint p, int len)
    {
        if (p < 0x10000 || p > 0x7FFFFFFFFFFF || len <= 0) return false;
        for (long page = (long)p >> 12, last = ((long)p + len - 1) >> 12; page <= last; page++)
        {
            if (!_pages.TryGetValue(page, out bool ok))
            {
                ok = VirtualQuery((nint)(page << 12), out var m, Marshal.SizeOf<Mbi>()) != 0
                     && m.State == 0x1000 && (m.Protect & 0xEE) != 0 && (m.Protect & 0x100) == 0;
                _pages[page] = ok;
            }
            if (!ok) return false;
        }
        return true;
    }
}
