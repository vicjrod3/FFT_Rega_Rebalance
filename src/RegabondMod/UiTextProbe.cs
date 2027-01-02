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
        _guildMode = false; _titleNode = null; _titles.Clear();
        if (_locateDue == DateTime.MaxValue) _locateDue = DateTime.Now.AddSeconds(0.4);
    }

    // 2.8.19: Guild price probe (read-only). The Guild's recruit list draws its own price, not from the routine that
    // charges the fee; a dump of the Guild screen's number texts shows which piece holds it.
    private static DateTime _dumpDue = DateTime.MaxValue;
    private static string _dumpScreen = "";
    private static bool _digitsOnly;
    // 2.9.1: the Guild's fee boards (found by the 2.9.0 dump: TextBoardReferralFee and TextBoardGillTotal, each
    // widget's LayerRoot/Title). While the Guild shows them, a fee equal to the vanilla fee of the selected recruit is
    // rewritten to the scaled fee, and the total after hiring moves by the same difference.
    public static Func<(int vanilla, int scaled, int gil)?>? GuildFee;
    /// <summary>Called every frame (GuildHooks keeps the game's Guild fee value in step with the selected recruit).</summary>
    public static Action? FrameTick;
    private static DateTime _guildDue = DateTime.MaxValue;
    private static byte* _feeNode, _totalNode;
    private static string _totalWritten = "";
    public static void RequestGuild()
    {
        if (_off || _registry == null || _setText == null || GuildFee == null) return;
        _guildMode = true; _guildTries = 0; _lastSel = int.MinValue;
        if (_guildDue == DateTime.MaxValue) _guildDue = DateTime.Now.AddSeconds(1.0);
    }

    private static void LocateGuild()
    {
        _pages.Clear(); _clock.Restart();
        var texts = new List<(nint node, string path, nint ui)>();
        nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
        nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
        if (agents == 0) return;
        var seen = new HashSet<nint>();
        for (int k = 0; k < AgentSlots && _clock.ElapsedMilliseconds < (_confirmLook ? 450 : 150); k++)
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
        // 2.10.2: the second pass over the big UIs (≈250 ms on the frame thread) only looked for the title's fee, which
        // the title no longer has (UI text 2018); dropped - it was the Guild screen's animation stutter.
        _feeNode = _totalNode = null; _feeAll.Clear();
        foreach (var (n, path, nui) in texts)
        {
            if (TextOf((byte*)n).Contains("Fee:", StringComparison.Ordinal) && !_titles.Any(t => t.Node == n))
            { _titles.Add(new Title { Node = n }); _titleNode = (byte*)n; BattleLog.Write($"guild fee: title {path} \"{TextOf((byte*)n)}\""); }
            if (path.StartsWith("TextBoardReferralFee/", StringComparison.Ordinal)) { if (path.EndsWith("/Title")) _feeNode = (byte*)n; if (!_feeAll.Contains(n)) _feeAll.Add(n); }
            if (path.StartsWith("TextBoardGillTotal/", StringComparison.Ordinal) && path.EndsWith("/Title")) _totalNode = (byte*)n;
            // 2.11.3: the hire confirmation's "Fee 1500" isn't on the board above; any short text with the vanilla fee is one
            else if (_confirmLook && !_feeAll.Contains(n)) { string t = TextOf((byte*)n); if (_confirmLogged < 60 && t.Length > 0 && t.Length < 60) { _confirmLogged++; BattleLog.Write($"guild fee: confirm text {path} \"{Printable(t)}\""); }
                if (t.Length < 60 && NumberIn(t) == 1500) { _feeAll.Add(n); int sl = path.IndexOf('/'); _confirmWidget ??= sl > 0 ? path[..sl] : path; _confirmNodes.Add((n, nui)); BattleLog.Write($"guild fee: confirm piece {path} \"{t}\""); } }
        }
        BattleLog.Write($"guild fee: board {(_feeNode != null ? $"found (\"{TextOf(_feeNode)}\")" : "not found")}, total {(_totalNode != null ? $"found (\"{TextOf(_totalNode)}\")" : "not found")} ({_clock.ElapsedMilliseconds} ms)");
    }

    // While in the Guild: when the cursor moves to another recruit (or every 3 s), look again (at most 8 times) until
    // the fee title and a GJP row for the unit panel are in place.
    private static int _guildTries, _lastSel = int.MinValue;
    private static DateTime _guildNext = DateTime.MinValue;
    private static byte* _titleNode;
    public static Func<int>? SelectedIndex;
    public static Func<int, int>? GuildFeeOf, CandidateLevel, CandidateGjp;
    // 2.9.17 (Regabond): each recruit's GJP on the fee line, right-aligned in the card's column (approximate: the copy's
    // text is left-aligned, so its x moves left by a character width per character).
    // 2.10.7 (Regabond: smaller, and gJP pulled in): both lines at 7/8 size (the game's inline scale code; its numbers'
    // comma code is scaled to match), gJP right-aligned near the end of the card's name area. Measured: a full-size
    // character is about 16-17 px wide, so 14 at 7/8 (a comma about half).
    // 2.12.2 (Regabond: still crowding the next card): right edge 300 -> 265 px from the card's text start.
    private const int ListGjpLabelX = 160, ListGjpRight = 265, ListGjpCharW = 14, ListGjpGap = 8, ListCoinSize = 28, ListLabelDrop = 2, BannerLabelW = 40, ListSmallDrop = 6, ListLabelCharW = 11;
    // 2.23.4 (Regabond, 2.23.3 screenshot): the values (fee and gJP) a little smaller (7/8 -> 25/32), the "gil" and "gJP"
    // labels a size below them (5/8) and both grey; pieces placed from width estimates at those sizes so nothing
    // overlaps. Full-size widths from the screenshot: digit ~19 px, comma ~9; "gJP" drew ~50 px wide, so that is
    // kept as its room in case the label's size code isn't applied.
    // 2.24.1 (Regabond, 2.24.0 run: "lowered the vertical alignment ... but didn't actually change the font size"): the
    // inline scale codes only moved the text down. The pieces' own size field is set instead: +0x4C holds the text
    // size (the game's grey "Next" label 16 vs its white number 19, matching their drawn heights), +0x48 a size that
    // goes with it (30 vs 32). Values are ListValuePct of the row's "Lv." text size, labels ListLabelPct.
    private const string ListLabelScale = "";
    private const string ListScale = "", ListComma = ",";
    private const int ListLabelRoom = 50, ListGilRoom = 44, ListValuePct = 72, ListLabelPct = 50; // 2.25.6: labels one more notch (56); 2.25.5: one more notch (78/62); 2.25.4 (Regabond): a space after "gil", both a notch smaller (were 36 / 86% / 70%)
    private const int NodeSizeA = 0x48, NodeSizeB = 0x4C;
    private static bool _jobBoxDumped;
    private static string Hex(byte* p, int n) { var sb = new System.Text.StringBuilder(); for (int o = 0; o < n; o++) { if (o % 16 == 0) sb.Append($"|{o:X2}:"); sb.Append($"{p[o]:X2} "); } return sb.ToString(); }
    private static int _sizeLogs; private static bool _sizeLogged => _sizeLogs >= 4;
    private static void SetSize(byte* node, byte* src, int pct, string what)
    {
        int a = *(int*)(src + NodeSizeA), b = *(int*)(src + NodeSizeB);
        if (b < 8 || b > 64 || a < 8 || a > 96) { if (!_sizeLogged) { _sizeLogs++; BattleLog.Write($"guild list: {what} size fields look wrong ({a}, {b}); size left"); } return; }
        int nb = Math.Max(8, (b * pct + 50) / 100), na = Math.Max(8, (a * pct + 50) / 100);
        *(int*)(node + NodeSizeA) = na; *(int*)(node + NodeSizeB) = nb; node[NodeDirty] = 1;
        if (!_sizeLogged) { _sizeLogs++; BattleLog.Write($"guild list: {what} size {a}/{b} -> {na}/{nb}"); }
    }
    private static int LabelDrop(byte* src) { int b = *(int*)(src + NodeSizeB); return b is >= 8 and <= 64 ? (b * (ListValuePct - ListLabelPct) + 50) / 100 : 3; }
    private const int ListFeeDrop = 30, ListTextW = 260; // 2.10.2: the copies kept TextLv's narrow width, so long text was squeezed
    private static int x0(nint n) => *(int*)((byte*)n + NodeX);
    private static void GuildWatch()
    {
        int sel = SelectedIndex?.Invoke() ?? -1;
        // 2.10.2: ready once this screen's pieces exist (the list's fee lines, or the status page's gJP row); the title
        // isn't waited for any more, and at most 3 looks per visit (each look is a ~150 ms walk of the UI tree).
        bool ready = _copies.Any(c => (c.Kind == 'F' || c.Header) && c.Owner != 0 && Showing((byte*)c.Owner));
        if (!ready && _guildTries < 3 && _guildDue == DateTime.MaxValue && (sel != _lastSel || DateTime.Now >= _guildNext))
        { _lastSel = sel; _guildNext = DateTime.Now.AddSeconds(3); _guildDue = DateTime.Now.AddSeconds(0.3); }
        if (_titleNode != null) TitleFee();
    }

    /// <summary>"… Fee: 1,500 gil" in the Guild's title: the number becomes the fee the selected recruit costs.</summary>
    private sealed class Title { public nint Node; public string Game = "", Written = ""; }
    private static readonly List<Title> _titles = new();
    private static string _boardGame = "", _boardWritten = "";

    /// <summary>Regabond (2.9.5): the recruit list's title shows no fee; on a recruit's own screen (its unit header is up)
    /// the title and the fee board show the fee that recruit costs, the one that's charged.</summary>
    private static void TitleFee()
    {
        var fee = GuildFee?.Invoke();
        bool detail = _copies.Any(c => c.Header && c.Owner != 0 && Showing((byte*)c.Owner) && OwnerUiShown(c.Owner));
        foreach (var t in _titles.ToArray())
        {
            byte* n = (byte*)t.Node;
            if (!Readable(t.Node, 0x140) || *(int*)(n + NodeType) != TextNode) { _titles.Remove(t); continue; }
            string now = TextOf(n);
            if (now.Contains(" / ")) continue; // a line break: don't write that back
            if (now != t.Written) t.Game = now;  // the game wrote it
            int at = t.Game.IndexOf("Fee:", StringComparison.Ordinal);
            if (at < 0) continue;
            string want = detail && fee != null ? t.Game[..(at + 4)] + Formatted(fee.Value.scaled, t.Game[(at + 4)..]) : t.Game[..at].TrimEnd();
            if (now != want) { Write(n, want); t.Written = want; }
        }
        if (_titles.Count == 0) _titleNode = null;
    }

    /// <summary>The number in a text (digits only, separators and format codes skipped); -1 if none.</summary>
    private static long NumberIn(string t)
    {
        long v = 0; bool any = false;
        foreach (char ch in t) if (ch >= '0' && ch <= '9') { v = v * 10 + (ch - '0'); any = true; if (v > 1_000_000_000) return -1; }
        return any ? v : -1;
    }

    /// <summary>A number written like the game's own: digit groups joined by whatever the original put between
    /// them (its comma and format codes), or a plain comma.</summary>
    private static string Formatted(long v, string like)
    {
        string join = ",";
        int c = like.IndexOf(',');
        if (c > 0)
        {
            int a = c, b = c;
            while (a > 0 && !char.IsDigit(like[a - 1])) a--;
            while (b < like.Length - 1 && !char.IsDigit(like[b + 1])) b++;
            join = like.Substring(a, b - a + 1);
        }
        string digits = v.ToString();
        var sb = new StringBuilder();
        int first = digits.Length % 3 == 0 ? 3 : digits.Length % 3;
        sb.Append(digits, 0, first);
        for (int i = first; i < digits.Length; i += 3) sb.Append(join).Append(digits, i, 3);
        int lead = 0; while (lead < like.Length && !char.IsDigit(like[lead])) lead++;
        int tail = like.Length; while (tail > 0 && !char.IsDigit(like[tail - 1])) tail--;
        return like[..lead] + sb + like[tail..];
    }

    // Every text piece of the fee board ("Fee" and its number): whichever holds a number shows the scaled fee
    // (the game's board says 1,500 for every recruit).
    private static readonly List<nint> _feeAll = new();
    private static readonly Dictionary<nint, (string game, string written)> _feeText = new();
    private static void GuildLines()
    {
        // 2.25.3 (2.25.2 run: Slasher's Equipped/Held column in the equip list read "020,400"): the fee pieces were kept
        // and rewritten after the Guild closed, and the game reuses text pieces for other screens. They are only written
        // while the Guild's recruit screens are up (its state word 0x10-0x3F) and are forgotten when it isn't.
        int gs = MenuState == null ? 0x20 : MenuState() & 0xFFFF;
        if (gs is < 0x10 or >= 0x40) { if (_feeAll.Count > 0) { _feeAll.Clear(); _feeText.Clear(); } return; }
        var fee = GuildFee?.Invoke();
        if (fee == null) return;
        // 2.25.2: skipped while the fee, the selection and the screen are unchanged (full pass at least every 12 frames)
        long gp = HashCode.Combine(fee.Value.scaled, SelectedIndex?.Invoke() ?? -1, MenuState?.Invoke() ?? -1, _feeAll.Count);
        if (gp == _glPrint && ++_glSkip < 12) return;
        long gscreen = HashCode.Combine(gs, _feeAll.Count); bool gchanged = gscreen != _glScreen; _glScreen = gscreen;
        _glPrint = gp; _glSkip = 0;
        if (gchanged || ++_glPasses >= 60) { _pages.Clear(); _glPasses = 0; }
        foreach (nint a in _feeAll.ToArray())
        {
            byte* n = (byte*)a;
            if (!Readable(a, 0x140) || *(int*)(n + NodeType) != TextNode) { _feeAll.Remove(a); continue; }
            string now = TextOf(n);
            var st = _feeText.TryGetValue(a, out var v) ? v : ("", "");
            if (now != st.Item2) st.Item1 = now;
            if (NumberIn(st.Item1) < 0 || now.Contains(" / ")) { _feeText[a] = st; continue; }
            string want = Formatted(fee.Value.scaled, st.Item1);
            if (now != want) { Write(n, want); st.Item2 = want; }
            _feeText[a] = st;
        }
    }

    private static void Write(byte* n, string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
        if (bytes.Length > 512) return;
        if (_buffer == 0) _buffer = Marshal.AllocHGlobal(512);
        Marshal.Copy(bytes, 0, _buffer, bytes.Length);
        long w0 = _profClock.ElapsedTicks;
        _setText(n, (byte*)_buffer);
        _p8Writes++; _p8WriteTicks += _profClock.ElapsedTicks - w0;
    }
    // P8 (Regabond 2027-01-02, job menu speed): finer parts of the values pass for the timing line: the node-liveness walk
    // (AliveCached), the game's set-text calls, and the job screen hooks' own time (JobScreenPages.Ticks).
    internal static long _p8Writes, _p8WriteTicks, _p8WalkTicks, _p8WalkMax;

    // 2.24.0 area damage in the game's forecast box (AreaPreview.Wanted): the box's damage text piece
    // (AttackInfo/.../TextDamage) is found once (a walk of the battle HUD, then cached) and, while it shows one of the
    // area's forecast numbers (the game's own write for the cursor unit), gets the whole list instead.
    public static void Poke() => _active = SettleFrames;
    private static byte* _dmgNode; private static long _dmgLook; private static bool _dmgLogged;
    private static void AreaBox()
    {
        if (Environment.TickCount64 - AreaPreview.WantedAt > 60000) { AreaPreview.Wanted = null; return; }
        string want = AreaPreview.Wanted!;
        if (_dmgNode != null && (!Readable((nint)_dmgNode, 0x140) || *(int*)(_dmgNode + NodeType) != TextNode || Str(*(byte**)(_dmgNode + NodeName)) != "TextDamage")) _dmgNode = null;
        if (_dmgNode == null)
        {
            if (Environment.TickCount64 - _dmgLook < 2000) return;
            _dmgLook = Environment.TickCount64;
            _dmgNode = FindHudText("AttackInfo", "TextDamage");
            if (BattleLog.On && !_dmgLogged) { _dmgLogged = true; BattleLog.Write(_dmgNode != null ? $"area box: forecast damage piece found (0x{(nint)_dmgNode:X})" : "area box: forecast damage piece not found"); }
            if (_dmgNode == null) return;
        }
        if (_dmgNode[NodeVisible] == 0) return;
        string cur = TextOf(_dmgNode);
        if (cur == want) return;
        if (!int.TryParse(cur.Trim(), out int v) || AreaPreview.WantedValues == null || !AreaPreview.WantedValues.Contains(v)) return;
        Write(_dmgNode, want);
        if (BattleLog.On) BattleLog.Write($"area box: \"{cur}\" -> \"{Printable(want)}\"");
    }

    private static byte* FindHudText(string widget, string node)
    {
        nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
        nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
        if (agents == 0) return null;
        var seen = new HashSet<nint>();
        for (int k = 0; k < AgentSlots; k++)
        {
            nint ag = Readable(agents + k * 8, 8) ? *(nint*)(agents + k * 8) : 0;
            if (ag == 0 || !Readable(ag, Fields * 8)) continue;
            for (int f = 0; f < Fields; f++)
            {
                nint p = *(nint*)(ag + f * 8);
                byte* r = FindInUi(p, seen, widget, node);
                if (r != null) return r;
                if (!Readable(p, Fields * 8)) continue;
                for (int g = 0; g < Fields; g++) { r = FindInUi(*(nint*)(p + g * 8), seen, widget, node); if (r != null) return r; }
            }
        }
        return null;
    }

    private static byte* FindInUi(nint p, HashSet<nint> seen, string widget, string node)
    {
        if (!IsUi(p) || !seen.Add(p)) return null;
        byte** b = *(byte***)(p + UiWidgets), e = *(byte***)(p + UiWidgetsEnd);
        for (byte** w = b; w < e && w - b < 2048; w++)
        {
            if (!Readable((nint)w, 8)) break;
            byte* wd = *w;
            if (wd == null || !Readable((nint)wd, 0x220)) continue;
            string name = Str(*(byte**)(wd + WidgetName));
            byte* r = FindNode(wd + WidgetRoot, name == widget, widget, node, 0);
            if (r != null) return r;
        }
        return null;
    }

    private static byte* FindNode(byte* layer, bool inside, string widget, string node, int depth)
    {
        if (depth > 10 || !Readable((nint)layer, LayerFirst + 8)) return null;
        int guard = 0;
        for (byte* n = *(byte**)(layer + LayerFirst); n != null && guard++ < 256 && Readable((nint)n, 0x140); n = *(byte**)(n + NodeNext))
        {
            int type = *(int*)(n + NodeType);
            if (type == TextNode) { if (inside && Str(*(byte**)(n + NodeName)) == node) return n; }
            else if (type == LayerNode) { byte* r = FindNode(n, inside, widget, node, depth + 1); if (r != null) return r; }
            else if (type == RefNode)
            {
                byte* c = *(byte**)(n + RefCache);
                if (c != null && Readable((nint)c, 0x220))
                {
                    byte* r = FindNode(c + WidgetRoot, inside || Str(*(byte**)(c + WidgetName)) == widget, widget, node, depth + 1);
                    if (r != null) return r;
                }
            }
        }
        return null;
    }

    public static void RequestDump(string screen, bool hud = false)
    {
        if (_off || _registry == null || _dumps >= MaxDumps || _dumpDue != DateTime.MaxValue) return;
        _dumpScreen = screen; _dumpHud = hud; _dumpDue = DateTime.Now.AddSeconds(hud ? 0.5 : 1.5);
    }
    private static bool _dumpHud; // 2.20.0 (area preview probe): this dump walks the battle HUD's number pieces too

    // 2.10.7 (Regabond): no UI work every frame. The UI pieces are only looked at after something that can change a
    // screen - an input (the action state the frame update fills in, the mouse), a menu state change or a new selected
    // recruit - and for a short settle window after it (screens fade in and build over several frames). Any other
    // frame only does these compares. Tests\uigate-off.txt turns the gate off (every frame, as before) for comparing.
    public static Func<int>? MenuState, Selected;
    private const int SettleFrames = 45, PadBytes = 0x80;
    private static readonly byte[] _padLast = new byte[PadBytes];
    private static readonly int[] _padChanges = new int[PadBytes];
    private static readonly bool[] _padMask = new bool[PadBytes];
    private static nint _padSeen; private static bool _padOk;
    private static int _active, _msLast = int.MinValue, _selLast = int.MinValue, _maskFrames;
    private static int _mouseX, _mouseY, _mouseB, _trigInput, _trigMouse, _trigMenu, _beat;
    private const int HeartbeatFrames = 30; // a light look twice a second, in case an input isn't seen
    public static bool GateOff, HudOn;
    private static long _beatPrint = long.MinValue;
    [StructLayout(LayoutKind.Sequential)] private struct Pt { public int X, Y; }
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Pt p);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

    private static bool Changed(nint pad)
    {
        bool changed = false;
        if (pad != _padSeen) { _padSeen = pad; _pages.Clear(); _padOk = Readable(pad, PadBytes); changed = true; }
        if (_padOk)
        {
            byte* b = (byte*)pad;
            for (int i = 0; i < PadBytes; i++)
                if (b[i] != _padLast[i]) { _padLast[i] = b[i]; _padChanges[i]++; if (!_padMask[i]) { if (!changed) _trigInput++; changed = true; } }
            // a byte that changes on nearly every frame is a timer or an analog value, not an input: left out
            if (++_maskFrames >= 300)
            {
                var masked = new List<string>();
                for (int i = 0; i < PadBytes; i++)
                {
                    if (!_padMask[i] && _padChanges[i] > 270) { _padMask[i] = true; masked.Add($"+0x{i:X}"); }
                    _padChanges[i] = 0;
                }
                _maskFrames = 0;
                if (masked.Count > 0) BattleLog.Write($"ui gate: input bytes left out (change every frame): {string.Join(" ", masked)}");
            }
        }
        if (GetCursorPos(out var pt) && (pt.X != _mouseX || pt.Y != _mouseY)) { _mouseX = pt.X; _mouseY = pt.Y; _trigMouse++; changed = true; }
        int mb = (GetAsyncKeyState(1) < 0 ? 1 : 0) | (GetAsyncKeyState(2) < 0 ? 2 : 0);
        if (mb != _mouseB) { _mouseB = mb; _trigMouse++; changed = true; }
        int ms = MenuState?.Invoke() ?? 0, sel = Selected?.Invoke() ?? 0;
        if (ms != _msLast) { if (_guildMode && ms == 0x15 && _msLast == 0x2B) DetailOpened(); // 2.11.8: 0x15 is a recruit's detail page (from the grid 0x2B)
            if (_guildMode && ms == 0x2C) { // 2.11.5: 0x2C is the hire confirmation (2.11.3/2.11.4 runs); other states cost a 340 ms look each
                 if (BattleLog.On) BattleLog.Write($"guild: menu state 0x{ms:X}"); ConfirmOpened(); } _msLast = ms; _trigMenu++; changed = true; }
        if (sel != _selLast)
        {
            // 2.10.7 (Regabond): hovering on the Guild grid (menu state 0x2B) changes no text of ours - every card shows its
            // fee and gJP already; a new unit on a status page (Q/E) does.
            _selLast = sel;
            if (ms != 0x2B) { _trigMenu++; changed = true; }
        }
        return changed;
    }

    /// <summary>2.10.7: the hire confirmation builds its own fee board (it said 1,500); look for its pieces once.</summary>
    private static void ConfirmOpened()
    {
        _confirmLook = true;
        if (_guildDue == DateTime.MaxValue) _guildDue = DateTime.Now.AddSeconds(0.6);
    }
    private static bool _confirmLook, _detailLook;
    // 2.12.3: set by GuildHooks when the confirm window got the fee at its source; the text overwrite is then skipped.
    public static volatile bool ConfirmFedHooked; public static long ConfirmFedAt;
    private static bool ConfirmFed() => ConfirmFedHooked && Environment.TickCount64 - ConfirmFedAt < 3000;
    private static void DetailOpened()
    {
        _detailLook = true;
        if (_guildDue == DateTime.MaxValue) _guildDue = DateTime.Now.AddSeconds(0.3);
    }
    private static int _confirmLogged;
    private static string? _confirmWidget;
    private static readonly List<(nint node, nint ui)> _confirmNodes = new();
    /// <summary>2.11.5 found the confirm's fee pieces; they stay in place, so later confirms reuse them (no walk).</summary>
    private static bool ReuseConfirm()
    {
        if (_confirmNodes.Count == 0) return false;
        foreach (var (n, ui) in _confirmNodes)
            if (!IsUi(ui) || !Readable(n, 0x140) || *(int*)((byte*)n + NodeType) != TextNode) { _confirmNodes.Clear(); return false; }
        foreach (var (n, _) in _confirmNodes) if (!_feeAll.Contains(n)) _feeAll.Add(n);
        if (BattleLog.On) BattleLog.Write($"guild fee: confirm pieces reused ({_confirmNodes.Count})");
        return true;
    }
    private static string Printable(string t) { var b = new StringBuilder(); foreach (char ch in t) b.Append(ch < 0x20 || char.IsSurrogate(ch) ? '·' : ch); return b.ToString(); }

    // timing log (battle log on): every 5 s while UI work ran, the mod's share of the frame and the frame gaps
    internal static readonly System.Diagnostics.Stopwatch _profClock = System.Diagnostics.Stopwatch.StartNew();
    private static long _profLastFrame, _profSince, _profWork, _profWorkMax, _profGapMax, _profFrames, _profActive;
    private static int _profLines;
    private static long _secTick, _secLocate, _secGuild, _secValues, _secHud;
    public static int MenuUnitCalls, FeeCalls, FeeShownCalls, GateWrites;
    private static long _vqCalls; // 2.25.3: pointer checks that went to VirtualQuery (timing line)

    private static void OnFrame(nint manager, nint pad)
    {
        _frameHook!.OriginalFunction(manager, pad);
        long t0 = _profClock.ElapsedTicks;
        if (ReactionHooks.FrameThread == 0) ReactionHooks.FrameThread = Environment.CurrentManagedThreadId;
        try { FrameTick?.Invoke(); } catch { FrameTick = null; }
        if (_off) return;
        bool worked = false;
        long t1 = _profClock.ElapsedTicks;
        _secTick = Math.Max(_secTick, t1 - t0);
        try
        {
            if (Changed(pad)) _active = SettleFrames;
            bool due = _locateDue != DateTime.MaxValue || _dumpDue != DateTime.MaxValue || _guildDue != DateTime.MaxValue;
            bool beat = ++_beat >= HeartbeatFrames;
            if (beat) _beat = 0;
            // 2.11.4: the heartbeat (no input seen) only compares a few cheap values; the full UI pass (7 ms in the
            // 2.11.3 timing) runs only when one of them changed since the last heartbeat.
            if (beat && _active == 0 && !due && !GateOff)
            {
                long print = HashCode.Combine(SelectedPool?.Invoke() ?? -1, _helpNode != null && OnJobGrid(), _copies.Count, _feeAll.Count, _titles.Count, _guildMode, SelectedIndex?.Invoke() ?? -1);
                if (print == _beatPrint) { beat = false; if (_guildMode) GuildWatch(); } else { _beatPrint = print; _active = SettleFrames; }
            }
            if (_active > 0 || GateOff || due || beat)
            {
                worked = true;
                if (_active > 0 && --_active == 0 && MenuProbe.On) MenuProbe.Settled(); // 2.10.8: the screen has settled
                if (due)
                {
                    DateTime now = DateTime.Now;
                    if (now >= _locateDue) { _locateDue = DateTime.MaxValue; Locate(); LocateValues(); }
                    if (now >= _dumpDue) { _dumpDue = DateTime.MaxValue; _digitsOnly = true; Dump(_dumpScreen); _dumpHud = false; }
                    if (now >= _guildDue) { _guildDue = DateTime.MaxValue; // 2.11.6: the values pass runs on the confirm's look too - it makes the recruit page's gJP line (2.11.5 skipped it)
                        bool conf = _confirmLook, detail = _detailLook && !conf; _detailLook = false;
                        _active = SettleFrames; // 2.11.10: write the new pieces' text now, not at the next input
                        if (detail) { ReuseConfirm(); LocateValues(true); } // the gJP line only (and the known fee pieces)
                        else { if (!conf) LocateGuild(); else if (ConfirmFed()) { if (BattleLog.On) BattleLog.Write("guild fee: confirm box fed at the source - no text fix"); } else if (!ReuseConfirm()) LocateGuild(); LocateValues(conf); if (conf) _confirmLook = false; else _guildTries++; } }
                }
                long s0 = _profClock.ElapsedTicks;
                if (_guildMode) GuildWatch();
                if (_feeAll.Count > 0) GuildLines();
                long s1 = _profClock.ElapsedTicks;
                if (_helpNode != null) PoolLine();
                if (_copies.Count > 0) ValueLines();
                if (ShopLabels.Count > 0) try { ShopLabelPass(); } catch (Exception e) { ShopLabels.Clear(); BattleLog.Write($"shop labels: off ({e.Message})"); }
                long s2 = _profClock.ElapsedTicks;
                if (AreaPreview.Wanted != null) try { AreaBox(); } catch (Exception e) { AreaPreview.Wanted = null; _dmgNode = null; BattleLog.Write($"area box: {e.Message}"); }
                if (HudOn && BattleLog.On && _hudLogs < HudLogLimit)
                    try { HudWatch(); } catch (Exception e) { _hudLogs = HudLogLimit; BattleLog.Write($"hud layout: off ({e.Message})"); }
                long s3 = _profClock.ElapsedTicks;
                // 2.11.3: per-section maxima for the timing line (the 2.11.1 run showed an 18 ms frame in every 5 s window)
                _secLocate = Math.Max(_secLocate, s0 - t1); _secGuild = Math.Max(_secGuild, s1 - s0);
                _secValues = Math.Max(_secValues, s2 - s1); _secHud = Math.Max(_secHud, s3 - s2);
            }
        }
        catch (Exception e) { _off = true; _helpNode = null; BattleLog.Write($"GJP line: off ({e.Message})"); }
        Profile(t0, worked);
    }

    private static void Profile(long t0, bool worked)
    {
        if (!BattleLog.On || _profLines >= 400) return;
        long now = _profClock.ElapsedTicks, work = now - t0;
        if (_profLastFrame != 0) _profGapMax = Math.Max(_profGapMax, t0 - _profLastFrame);
        _profLastFrame = t0;
        _profFrames++; _profWork += work; _profWorkMax = Math.Max(_profWorkMax, work);
        if (worked) _profActive++;
        if (_profSince == 0) _profSince = now;
        double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if ((now - _profSince) * f < 5000) return;
        if (_profActive > 12 || _guildMode || _profWorkMax * f > 8) // 2.11.3: quiet heartbeat-only windows aren't logged
        {
            _profLines++;
            BattleLog.Write($"ui timing: {_profFrames} frames ({(now - _profSince) * f / _profFrames:F1} ms avg, longest gap {_profGapMax * f:F0} ms), " +
                $"UI work on {_profActive}; mod time per frame avg {_profWork * f / _profFrames:F3} ms, max {_profWorkMax * f:F1} ms; " +
                $"max by part: tick {_secTick * f:F1}, locate {_secLocate * f:F1}, guild {_secGuild * f:F1}, values {_secValues * f:F1}, hud {_secHud * f:F1} ms; " +
                $"page checks {_vqCalls}; text writes {_p8Writes} ({_p8WriteTicks * f:F1} ms), liveness walks {_p8WalkTicks * f:F1} ms (max {_p8WalkMax * f:F1}), job screen hooks {JobScreenPages.Ticks * f:F1} ms (max {JobScreenPages.TickMax * f:F1}, {JobScreenPages.Calls} calls); gate {(GateOff ? "OFF" : "on")} (changes seen: input {_trigInput}, mouse {_trigMouse}, menu {_trigMenu}){(_guildMode ? $"; guild hooks: menu unit {MenuUnitCalls}, fee {FeeCalls}, shown fee {FeeShownCalls}, fee value writes {GateWrites}" : "")}");
        }
        _profSince = now; _profFrames = _profActive = _profWork = _profWorkMax = _profGapMax = 0;
        _secTick = _secLocate = _secGuild = _secValues = _secHud = 0; _vqCalls = 0;
        _p8Writes = _p8WriteTicks = _p8WalkTicks = _p8WalkMax = 0; JobScreenPages.Ticks = JobScreenPages.TickMax = JobScreenPages.Calls = 0;
        MenuUnitCalls = FeeCalls = FeeShownCalls = GateWrites = 0; _trigInput = _trigMouse = _trigMenu = 0;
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

    /// <summary>2.12.6 probe (recruit inspect): the shown UIs and their shown widgets' names, one line.</summary>
    internal static string ShownWidgets()
    {
        _pages.Clear();
        var sb = new StringBuilder();
        nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
        nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
        if (agents == 0) return "(no registry)";
        var seen = new HashSet<nint>();
        void One(nint p)
        {
            if (!IsUi(p) || !seen.Add(p) || ((byte*)p)[UiShown] == 0) return;
            byte** b = *(byte***)(p + UiWidgets), e = *(byte***)(p + UiWidgetsEnd);
            var names = new List<string>();
            int total = 0;
            for (byte** w = b; w < e && w - b < 4096; w++)
            {
                if (!Readable((nint)w, 8)) break;
                byte* wd = *w; total++;
                if (wd == null || !Readable((nint)wd, 0x220) || wd[WidgetShown] == 0) continue;
                string nm = Str(*(byte**)(wd + WidgetName));
                if (names.Count < 24 && !names.Contains(nm)) names.Add(nm);
            }
            sb.Append($" [ui {p:X} {total}w: {string.Join(",", names)}]");
        }
        for (int k = 0; k < AgentSlots; k++)
        {
            nint ag = Readable(agents + k * 8, 8) ? *(nint*)(agents + k * 8) : 0;
            if (ag == 0 || !Readable(ag, Fields * 8)) continue;
            for (int f = 0; f < Fields; f++) { nint q = *(nint*)(ag + f * 8); One(q); if (!IsUi(q) && Readable(q, Fields * 8)) for (int g = 0; g < Fields; g++) One(*(nint*)(q + g * 8)); }
        }
        return sb.ToString();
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
    private const int CardGjpX = 290, HeaderRow = 34;
    private sealed class Copy { public nint Node, Parent, Original, Measure, Owner, Ui; public bool Header, Panel, Strip, RightBox; public char Kind; public int BaseX, DigitW, SizeA, SizeB; public int[]? Style; public string Shown = ""; public string? Fixed; public int Index; }
    private static bool _makingPanel; private static nint _makingOwner;
    private static readonly Dictionary<nint, (nint node, int x)> _cardValueX = new();
    private static readonly List<Copy> _copies = new();
    private static readonly Dictionary<nint, int> _movedNext = new();
    private static readonly List<nint> _cardTitles = new();
    // Each text piece's chain above it (layers, reference nodes and their components), for "is this card showing".
    private static readonly Dictionary<nint, nint[]> _ancestors = new();
    private static readonly Dictionary<nint, nint[]> _cardChains = new();
    private static readonly Stack<nint> _chain = new();
    private static readonly Dictionary<nint, nint> _uiOf = new();
    private static nint _curUi;
    private static bool _panelLogged;

    // 2.11.7: the recruit detail page's UI (where its gJP line was made); later detail pages walk only that UI.
    private static nint _headerUi;

    private static void LocateValues(bool headerOnly = false)
    {
        if (_cloneNode == null || _insertAfter == null) return;
        _pages.Clear(); _clock.Restart();
        if (headerOnly && _headerUi != 0 && IsUi(_headerUi) && _copies.Any(c => c.Header && c.Ui == _headerUi && Alive(c)))
        { if (BattleLog.On) BattleLog.Write($"GJP: detail page line in place ({_clock.ElapsedMilliseconds} ms)"); return; }
        var texts = new List<(nint node, string path, nint ui)>();
        _ancestors.Clear(); _uiOf.Clear();
        nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
        nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
        if (agents == 0) return;
        var seen = new HashSet<nint>();
        bool focused = headerOnly && _headerUi != 0 && IsUi(_headerUi);
        if (focused) Collect(_headerUi, seen, texts);
        for (int k = 0; !focused && k < AgentSlots && _clock.ElapsedMilliseconds < 150; k++)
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
        _cardTitles.Clear(); _cardChains.Clear();
        int made = 0;
        try { FindCoinAndGrey(texts); } catch (Exception e) { BattleLog.Write($"GJP: coin/grey search failed: {e.Message}"); }
        foreach (var (n, path, ui) in texts)
        {
            bool card = path.EndsWith("/GroupJp/TitleJp") && *(int*)((byte*)n + TextKey) == 1034;
            bool header = path.Contains("Status/") && path.Contains("UnitInfoLeft=UnitInfoLeft/LayerAll/") && path.EndsWith("/TextJobJp");
            // 2.9.2: the unit panel beside the Guild's recruit list (and other unit lists): its own GJP row, shown while
            // its JP number shows.
            bool panel = !header && path.StartsWith("Widget/LayerUnitInfoLeft/", StringComparison.Ordinal) && path.Contains("UnitInfoLeft=UnitInfoLeft/LayerAll/") && path.EndsWith("/TextJobJp");
            if (panel) continue; // 2.10.2 (Regabond): no GJP in the unit banner (Guild grid hover); only the status page and the grid
            // 2.12.5 (Regabond): the job box on Units > Status > Equipment ("Geomancer Lv. 5 Next 479 |JP371") gets
            // "|gJP N" to the right of its JP: copies of that JP's own bar, label and number, inside the same board.
            if (path.EndsWith(EquipJpNum, StringComparison.Ordinal) && !_copies.Any(c => c.Original == n))
            { made += EquipJobGjp(ui, (byte*)n, path); continue; }
            _makingPanel = panel; _makingOwner = n;
            if (header && !HeaderGjp) continue;
            if (header) { _headerUi = ui; if (_copies.Any(c => c.Header && c.Original == n && Alive(c))) continue; } // already has its line
            // 2.9.5 (Regabond): each recruit's own fee under its name on the Guild list: a copy of the row's "Lv." text,
            // one line lower. Row k (TeamListListItem, #1, #2 ...) is candidate k; checked against the candidate's level.
            const string row = "Widget/All=All/LayerRoot/TeamListListItem";
            if (!card && !header && path.StartsWith(row, StringComparison.Ordinal) && path.EndsWith("/LayerLv/TextLv") && GuildFeeOf != null && _copies.All(c => c.Original != n))
            {
                string rest = path[row.Length..];
                int k = rest.StartsWith("#") && int.TryParse(rest[1..rest.IndexOf('=')], out int kk) ? kk : rest.StartsWith("=") ? 0 : -1;
                int lv = (int)NumberIn(TextOf((byte*)n));
                if (k < 0 || CandidateLevel == null || CandidateLevel(k) != lv) { BattleLog.Write($"guild list: row {k} (\"{TextOf((byte*)n)}\") doesn't match candidate {k}'s level; no fee shown"); continue; }
                byte* rowLayer = *(byte**)((byte*)n + NodeParent);
                if (rowLayer == null) continue;
                _makingPanel = false; _makingOwner = n;
                // 2.12.5 (Regabond): the gil coin first, like a "$", then the amount; "gJP" (grey, as the banner's labels)
                // before its amount. The coin is a copy of the game's own coin beside the gil total, when that piece is
                // in this same UI; otherwise the line keeps the word "gil".
                int fy = *(int*)((byte*)n + NodeY) + ListFeeDrop, fx = x0(n);
                bool coin = false;
                // 2.12.6: the coin sits in the title bar's UI (TextBoardGill/IconGil in the 2.12.5 log), not the grid's;
                // it is copied across (Regabond wants the game's own coin).
                // 2.12.7: 2.12.6 crashed the game on the grid when this copied the title bar's coin (another UI) - copies
                // stay within one UI.
                if (_coinSrc != null && _coinUi == ui && Readable((nint)_coinSrc, 0x48))
                {
                    int cw = Math.Min(*(int*)(_coinSrc + NodeW), ListCoinSize), ch = Math.Min(*(int*)(_coinSrc + NodeH), ListCoinSize);
                    int th = *(int*)((byte*)n + NodeH);
                    var cc = Dup(ui, _coinSrc, rowLayer, (byte*)n, fx, fy + Math.Max(0, (th - ch) / 2), new Copy { Kind = 'C', Original = n, Index = k, Owner = n });
                    if (cc != null) { *(int*)(cc + NodeW) = cw; *(int*)(cc + NodeH) = ch; coin = true; fx += cw + 6; made++; }
                }
                // 2.24.1 (Regabond): "gil" before its amount, like "gJP 1,800"; both smaller than the name line.
                var f = Dup(ui, (byte*)n, rowLayer, (byte*)n, coin ? fx : fx + ListGilRoom, fy, new Copy { Kind = 'F', Original = n, Index = k, Owner = n, Fixed = coin ? "coin" : null });
                if (f != null) { *(int*)(f + NodeW) = ListTextW; SetSize(f, (byte*)n, ListValuePct, "gil value"); made++; }
                if (f != null && !coin)
                {
                    var gl = Dup(ui, (byte*)n, rowLayer, (byte*)n, fx, fy + LabelDrop((byte*)n), new Copy { Kind = 'H', Original = n, Index = k, Owner = n });
                    if (gl != null)
                    {
                        *(int*)(gl + NodeW) = ListTextW; SetSize(gl, (byte*)n, ListLabelPct, "gil label"); Grey(gl); made++;
                        var fc = _copies.LastOrDefault(c => c.Kind == 'F' && c.Owner == n);
                        if (fc != null) fc.Fixed = "gilpiece";
                    }
                }
                if (CandidateGjp != null)
                {
                    var g = Dup(ui, (byte*)n, rowLayer, (byte*)n, x0(n) + ListGjpRight, fy, new Copy { Kind = 'G', Original = n, Index = k, Owner = n, BaseX = x0(n) + ListGjpLabelX, Fixed = "label" });
                    if (g != null) { *(int*)(g + NodeW) = ListTextW; SetSize(g, (byte*)n, ListValuePct, "gJP value"); made++; }
                    // 2.12.6 (Regabond): "gJP" formatted as the unit banner's "|JP 224": copies of that banner's own grey JP
                    // label and green bar (small, grey), the number at its current size. Fallback: the grid's text, tinted.
                    int th2 = *(int*)((byte*)n + NodeH);
                    if (_jpLabelSrc != null && _jpUi == ui && Readable((nint)_jpLabelSrc, 0x48))
                    {
                        int lh = *(int*)(_jpLabelSrc + NodeH);
                        var kl = Dup(ui, _jpLabelSrc, rowLayer, (byte*)n, x0(n) + ListGjpRight, fy + LabelDrop((byte*)n), new Copy { Kind = 'K', Original = n, Index = k, Owner = n, Fixed = "banner" });
                        if (kl != null) { *(int*)(kl + NodeW) = *(int*)(_jpLabelSrc + NodeW) * 2 + 8; SetSize(kl, (byte*)n, ListLabelPct, "gJP label"); made++; }
                        if (_jpBarSrc != null && Readable((nint)_jpBarSrc, 0x48))
                        {
                            int bh = *(int*)(_jpBarSrc + NodeH);
                            if (Dup(ui, _jpBarSrc, rowLayer, (byte*)n, x0(n) + ListGjpRight, fy + (th2 - bh) / 2 + ListLabelDrop, new Copy { Kind = 'B', Original = n, Index = k, Owner = n }) != null) made++;
                        }
                    }
                    else
                    {
                        var kl = Dup(ui, (byte*)n, rowLayer, (byte*)n, x0(n) + ListGjpRight, fy + LabelDrop((byte*)n), new Copy { Kind = 'K', Original = n, Index = k, Owner = n });
                        if (kl != null) { *(int*)(kl + NodeW) = ListTextW; SetSize(kl, (byte*)n, ListLabelPct, "gJP label"); Grey(kl); made++; }
                    }
                }
                continue;
            }
            if (!card && !header) continue;
            if (card) { _cardTitles.Add(n); _cardChains[n] = _ancestors.TryGetValue(n, out var ch) ? ch : Array.Empty<nint>(); }
            if (_copies.Any(c => c.Original == n)) continue;
            byte* parent = *(byte**)((byte*)n + NodeParent);
            if (parent == null || !Readable((nint)parent, LayerFirst + 8)) continue;
            int x = *(int*)((byte*)n + NodeX), y = *(int*)((byte*)n + NodeY);
            if (card)
            {
                // Label "GJP" under the EXP row's "To Next Level" label; the green bar the same distance left of it as
                // JP's bar is left of "JP"; the value right-aligned with the "To Next" number (same piece, copied).
                int cx = CardGjpX;
                string prefix = path[..path.LastIndexOf("/GroupJp/", StringComparison.Ordinal)];
                var lvUp = texts.FirstOrDefault(t => t.path.StartsWith(prefix + "/GroupJobEXP/", StringComparison.Ordinal) && t.path.EndsWith("/Group04/TextLvUp"));
                if (lvUp.node != 0 && _ancestors.ContainsKey(lvUp.node) && _ancestors.ContainsKey(n)) cx = AbsX(lvUp.node) - AbsX(n) + x;
                var label = Dup(ui, (byte*)n, parent, (byte*)n, cx, y, new Copy { Kind = 'L', Original = n, Fixed = GjpLabel });
                if (label == null) continue;
                // 2.9.5: the G is its own piece, copied from the EXP row's small "To Next Level" text (with the same
                // leading code the game puts on that text), placed just left of "JP".
                if (label != null) *(int*)(label + NodeW) = Math.Max(*(int*)(label + NodeW), 80);
                byte* bar = ChildNamed(parent, "NineGrid04");
                if (bar != null && IsImage(bar))
                    Dup(ui, bar, parent, bar, cx + (*(int*)(bar + NodeX) - x), *(int*)(bar + NodeY), new Copy { Kind = 'I', Original = (nint)bar });
                var num = texts.FirstOrDefault(t => t.path.StartsWith(prefix + "/GroupJobEXP/", StringComparison.Ordinal) && t.path.Contains("/Group04/NumLvUp=") && t.path.EndsWith("/TextNum"));
                if (num.node != 0 && _ancestors.ContainsKey(num.node))
                {
                    // 2.12.4 (Regabond): the "To Next Level" number and the gJP number move one digit right so a 4-digit
                    // value fits (overlapping the job art a little is fine). The vanilla number is moved once.
                    { byte* nn = (byte*)num.node; int cur = *(int*)(nn + NodeX); if (!_movedNext.TryGetValue(num.node, out int mx) || mx != cur) { cur += CardDigitW; *(int*)(nn + NodeX) = cur; nn[NodeDirty] = 1; _movedNext[num.node] = cur; } }
                    int vx = AbsX(num.node) - AbsX(n) + x + CardValueNudge; // 2.8.17 screenshot: about 7 px short of 275's right edge
                    Dup(ui, (byte*)num.node, parent, label, vx, 0, new Copy { Kind = 'V', Original = num.node, Measure = num.node, BaseX = vx, DigitW = CardDigitW });
                }
                made++;
                LogLayer(path, parent);
            }
            else
            {
                // Header (job grid only): "GJP" from the "JP" label piece, the value from the JP number piece
                // (right-aligned with it), the green bar from JobJp, and a copy of the row's translucent banner.
                byte* labRef = ChildNamed(parent, "TextBoardJp"), bar = ChildNamed(parent, "JobJp");
                if (labRef == null || *(int*)(labRef + NodeType) != RefNode) { BattleLog.Write("GJP: the header's JP label wasn't found"); continue; }
                byte* labComp = *(byte**)(labRef + RefCache);
                byte* lab = labComp == null || !Readable((nint)labComp, 0x220) ? null : FirstText(labComp + WidgetRoot, 0);
                if (lab == null) { BattleLog.Write("GJP: the header's JP label has no text piece"); continue; }
                byte* labLayer = *(byte**)(lab + NodeParent);
                if (labLayer == null) continue;
                // The label copy stays inside the label's own component (as the original), shifted left and one row down.
                var labelCopy = Dup(ui, lab, labLayer, lab, *(int*)(lab + NodeX) - HeaderLabelShift - HeaderLabelLeft, *(int*)(lab + NodeY) + HeaderRow, new Copy { Kind = 'L', Original = (nint)lab, Header = true, BaseX = *(int*)(lab + NodeX) - HeaderLabelShift - HeaderLabelLeft });
                if (labelCopy != null) *(int*)(labelCopy + NodeW) = *(int*)(lab + NodeW) + HeaderLabelShift + 14;
                if (_ancestors.ContainsKey(n)) Banner(ui, n, parent, *(int*)((bar != null ? bar : labRef) + NodeX) - LabelShift);
                Dup(ui, (byte*)n, parent, (byte*)n, x, y + HeaderRow, new Copy { Kind = 'V', Original = n, Header = true, Measure = n, BaseX = x, DigitW = HeaderDigitW });
                made++;
                LogLayer(path, parent);
            }
        }
        BattleLog.Write($"GJP: {made} piece(s) made, {_copies.Count} in use, {_cardTitles.Count} job card(s){(focused ? ", detail page only" : "")} ({_clock.ElapsedMilliseconds} ms)");
    }

    // The job grid header's GJP row: off until it is tested with a later feature batch (2.8.17 crashed there by
    // setting text on a copied reference node; 2.8.18 fixes that, but the row also never showed).
    private const bool HeaderGjp = true; // 2.9.0: back on for the bundled test (2.8.18 fixes)
    private const int CardValueNudge = 6;
    // 2.9.4 (Regabond: a smaller G): the game's text has inline scale codes (its own numbers use U+F0080 before a
    // comma and U+F0100 after it: 128/256 then 256/256; "To Next Level" starts at U+F00CC). G at 75%, then JP at 100%.
    private const int HeaderCharW = 15, MeasuredDigitW = 17;
    private const string GjpLabel = "gJP"; // 2.10.2 (Regabond): a plain lowercase g instead of the scaled G
    private const int BarExtra = 20; // 2.9.2-2.9.4: the header bar sat on the G
    private const int CardGWidth = 11, CardGDrop = 2; // 2.9.19: the G sat too low (was 12 / 4)
    private const string SmallG = "\U000FFF10\U000F00CCG";
    private const int LabelShift = 10, CardDigitW = 17, HeaderDigitW = 13;
    // 2.9.19 (Regabond's screenshots: the header bar sat on the G, and "1002" ran into the P): the header label moves
    // only 4 px left of "JP" (clear of the bar, which stays where the game draws it), and the value is right-aligned
    // with JP's number, with a half-width comma and shrunk to fit once it has 4+ digits.
    // 2.12.1 moved the label 42 left (HeaderLabelLeft); Regabond's 2.12.2 screenshot of the recruit page shows that put
    // "gJP" 42 px left of "JP", so 2.12.3 is back at the JP label's own place. The bar copy sits BarBeforeLabel further
    // left than in 2.11 so it is in front of "gJP" as the JP row's bar is in front of "JP" (it was behind the P).
    private const int HeaderLabelShift = 4, HeaderLabelLeft = 0, BarBeforeLabel = 37, HeaderValueRoom = 40;
    private static (string text, int width) FitValue(int v, int digitW, int room)
    {
        _ = room;
        string d = v.ToString();
        int commas = (d.Length - 1) / 3;
        // 2.11.3: starts with the 100% scale code. Without it the game dropped the digit before the first mid-text code
        // ("gJP , 108" for 1,108 on the recruit status page); the grid's text, which starts with a code, was fine.
        // 2.11.8: no comma, as the game writes the JP number right above it ("JP 1116"). Every comma form tried
        // ("1 , 599", "gJP1 ,128") was drawn with a gap the width estimate didn't match.
        var sb = new StringBuilder();
        for (int i = 0; i < d.Length; i++)
        {
            sb.Append(d[i]);
        }
        _ = commas;
        return (sb.ToString(), d.Length * digitW);
    }


    // 2.12.5: the gil coin beside the Guild's gil total (a copy goes on each recruit card), and the grey of the unit
    // banner's labels ("Next"), found by comparing that label with the white JP number beside it.
    private static byte* _coinSrc, _jpLabelSrc, _jpBarSrc; private static nint _coinUi, _jpUi; private static bool _coinLogged;
    // 2.24.1: the grey is known from the 2.12.5+ logs (+0x64 and +0xC4, FF8CA0A5), so the labels are grey on the first
    // draw (2.24.0 run: they turned grey only after a unit card had been shown, where the colour was measured).
    private static int _greyOff = 0x64; private static readonly byte[] _grey = { 0xA5, 0xA0, 0x8C, 0xFF, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }; private static bool _greyLogged;
    private static void FindCoinAndGrey(List<(nint node, string path, nint ui)> texts)
    {
        if (_coinSrc == null || !Readable((nint)_coinSrc, 0x48))
        {
            _coinSrc = null;
            int gil = GuildFee?.Invoke()?.gil ?? 0;
            if (gil > 0)
                foreach (var (n, path, ui) in texts)
                {
                    if (NumberIn(TextOf((byte*)n)) != gil) continue;
                    byte* layer = *(byte**)((byte*)n + NodeParent);
                    if (layer == null || !Readable((nint)layer, LayerFirst + 8)) continue;
                    int tx = x0(n), ty = *(int*)((byte*)n + NodeY), bestD = int.MaxValue; byte* best = null; int g = 0;
                    var seen = new StringBuilder();
                    for (byte* m = *(byte**)(layer + LayerFirst); m != null && g++ < 64 && Readable((nint)m, 0x48); m = *(byte**)(m + NodeNext))
                    {
                        if (!IsImage(m)) continue;
                        int mx = *(int*)(m + NodeX), my = *(int*)(m + NodeY), w = *(int*)(m + NodeW), h = *(int*)(m + NodeH);
                        seen.Append($" {Str(*(byte**)(m + NodeName))}({mx},{my} {w}x{h})");
                        if (w < 16 || w > 64 || h < 16 || h > 64 || mx >= tx || Math.Abs(my - ty) > 40) continue;
                        if (tx - mx < bestD) { bestD = tx - mx; best = m; }
                    }
                    if (!_coinLogged) BattleLog.Write($"GJP: gil total {path} \"{TextOf((byte*)n)}\" ({tx},{ty}); images beside it:{seen}");
                    if (best != null) { _coinSrc = best; _coinUi = ui; BattleLog.Write($"GJP: gil coin {Str(*(byte**)(best + NodeName))} {*(int*)(best + NodeW)}x{*(int*)(best + NodeH)} (ui {ui:X})"); break; }
                }
            if (_coinSrc == null && gil > 0 && !_coinLogged) BattleLog.Write("GJP: no gil coin found beside the gil total; recruit cards keep \"gil\"");
            if (gil > 0) _coinLogged = true;
        }
        if (_jpLabelSrc == null || !Readable((nint)_jpLabelSrc, 0x48))
        {
            _jpLabelSrc = _jpBarSrc = null;
            foreach (var (n, path, ui) in texts)
            {
                if (!path.StartsWith("Widget/LayerUnitInfoLeft/", StringComparison.Ordinal) || !path.EndsWith("/TextBoardJp=TextBoardJp/Title", StringComparison.Ordinal)) continue;
                _jpLabelSrc = (byte*)n; _jpUi = ui;
                byte* layer = *(byte**)((byte*)n + NodeParent); int g = 0;
                if (layer != null && Readable((nint)layer, LayerFirst + 8))
                    for (byte* m = *(byte**)(layer + LayerFirst); m != null && g++ < 32 && Readable((nint)m, 0x48); m = *(byte**)(m + NodeNext))
                        if (IsImage(m) && *(int*)(m + NodeW) <= 24) { _jpBarSrc = m; break; }
                BattleLog.Write($"GJP: banner JP label {path} ({x0(n)},{*(int*)((byte*)n + NodeY)} {*(int*)((byte*)n + NodeW)}x{*(int*)((byte*)n + NodeH)}), bar {(_jpBarSrc == null ? "none" : $"{Str(*(byte**)(_jpBarSrc + NodeName))} ({*(int*)(_jpBarSrc + NodeX)},{*(int*)(_jpBarSrc + NodeY)} {*(int*)(_jpBarSrc + NodeW)}x{*(int*)(_jpBarSrc + NodeH)})")}");
                break;
            }
        }
        if (_greyOff < 0 && !_greyLogged)
            foreach (var (n, path, ui) in texts)
            {
                const string nextTitle = "/TextBoardNext=TextBoardNext/Title";
                if (!path.EndsWith(nextTitle, StringComparison.Ordinal)) continue;
                string pre = path[..^nextTitle.Length];
                var white = texts.FirstOrDefault(t => t.path == pre + "/TextJobJp");
                if (white.node == 0) continue;
                byte* a = (byte*)n, b = (byte*)white.node;
                var diff = new StringBuilder();
                for (int o = 0x48; o < 0xD0; o += 4)
                {
                    if (o == NodeX || o == NodeY || o == NodeW || o == NodeH || o == NodeParent || o == NodeNext) continue;
                    uint va = *(uint*)(a + o), vb = *(uint*)(b + o);
                    if (va == vb) continue;
                    diff.Append($" +0x{o:X}:{va:X8}/{vb:X8}");
                    // bytes: white FF FF FF, grey r~g~b below F0, same alpha
                    byte* pa = a + o; byte* pb = b + o;
                    bool bytesColour = pb[0] >= 0xF0 && pb[1] >= 0xF0 && pb[2] >= 0xF0 && pa[3] == pb[3] && pa[0] < 0xF0
                                       && Math.Abs(pa[0] - pa[1]) < 32 && Math.Abs(pa[1] - pa[2]) < 48;
                    float fa = *(float*)pa, fb = *(float*)pb;
                    bool floatColour = fb > 0.95f && fb <= 1.0f && fa > 0.2f && fa < 0.95f && o + 12 <= 0xD0
                                       && Math.Abs(*(float*)(pa + 4) - fa) < 0.15f && *(float*)(pb + 4) > 0.95f;
                    // 2.12.6: the 2.12.5 log: +0x64 and +0xC4 FF8CA0A5 (grey) vs FFCDEBF0 (white); the white isn't pure
                    bool argb = pa[3] == 0xFF && pb[3] == 0xFF && pa[0] < pb[0] && pa[1] < pb[1] && pa[2] < pb[2];
                    if (argb) { if (_greyOff < 0) { _greyOff = o; _greyLen = 4; fixed (byte* g = _grey) Buffer.MemoryCopy(pa, g, 16, 4); } else if (_greyOff2 < 0) _greyOff2 = o; continue; }
                    if (_greyOff < 0 && (bytesColour || floatColour))
                    { _greyOff = o; _greyLen = floatColour ? 12 : 4; fixed (byte* g = _grey) Buffer.MemoryCopy(pa, g, 16, _greyLen); }
                }
                BattleLog.Write($"GJP: grey label (Next) vs white number, differing bytes:{diff}; colour at {(_greyOff < 0 ? "none found" : $"+0x{_greyOff:X} ({_greyLen} bytes)")}");
                _greyLogged = true;
                break;
            }
    }
    private static int _greyLen = 4, _greyOff2 = 0xC4;
    private static void Grey(byte* node)
    {
        if (_greyOff < 0) return;
        fixed (byte* g = _grey) { Buffer.MemoryCopy(g, node + _greyOff, _greyLen, _greyLen); if (_greyOff2 >= 0) Buffer.MemoryCopy(g, node + _greyOff2, 4, 4); }
        node[NodeDirty] = 1;
    }


    private const string EquipJpNum = "/ButtonJob=ButtonJob/LayerRoot/TextBoardNextJp=TextBoardNextJp/TextBoardJp=TextBoardJp/Num";
    private const int EquipDigitW = 19, EquipGap = 20;
    private static int EquipJobGjp(nint ui, byte* num, string path)
    {
        byte* layer = *(byte**)(num + NodeParent);
        if (layer == null || !Readable((nint)layer, LayerFirst + 8)) return 0;
        byte* title = ChildNamed(layer, "Title"), bar = null;
        var seen = new StringBuilder();
        int g = 0;
        for (byte* m = *(byte**)(layer + LayerFirst); m != null && g++ < 32 && Readable((nint)m, 0x48); m = *(byte**)(m + NodeNext))
        {
            seen.Append($" {Str(*(byte**)(m + NodeName))}[{*(int*)(m + NodeType)}]({*(int*)(m + NodeX)},{*(int*)(m + NodeY)} {*(int*)(m + NodeW)}x{*(int*)(m + NodeH)})");
            if (bar == null && IsImage(m) && *(int*)(m + NodeW) <= 24) bar = m;
        }
        BattleLog.Write($"GJP: equipment job box {path}; layer:{seen}");
        if (title == null || *(int*)(title + NodeType) != TextNode) { BattleLog.Write("GJP: equipment job box has no JP label piece"); return 0; }
        // 2.12.6: the JP number is right-aligned in its box (Num 40,1 80x32 in the 2.12.5 log), so the gJP group starts
        // after the box's right edge; the 2.12.5 shift (from the digits) put the bar on the number's last digit.
        int left = bar != null ? *(int*)(bar + NodeX) : *(int*)(title + NodeX);
        int shift = *(int*)(num + NodeX) + *(int*)(num + NodeW) + EquipGap - left;
        int made = 0;
        _makingPanel = false; _makingOwner = (nint)num;
        if (bar != null && Dup(ui, bar, layer, bar, *(int*)(bar + NodeX) + shift, *(int*)(bar + NodeY), new Copy { Kind = 'I', Original = (nint)bar }) != null) made++;
        var l = Dup(ui, title, layer, title, *(int*)(title + NodeX) + shift, *(int*)(title + NodeY), new Copy { Kind = 'L', Original = (nint)title, Fixed = "gJP" });
        if (l != null) { *(int*)(l + NodeW) = *(int*)(title + NodeW) + EquipDigitW; made++; }  // "gJP" is a letter longer than "JP"
        // the number starts after "gJP" (the label box is the JP label's width plus a letter)
        int vx = *(int*)(title + NodeX) + shift + *(int*)(title + NodeW) + EquipDigitW + 6;
        // 2.25.1 (2.25.0 run: "JP 8803" and an empty "gJP" on the recruit and Status pages; 371 and 173 drawn over each
        // other): the number copy was drawn on the JP number's own spot, right-aligned in the same box, whatever its x.
        // The TextBoard lays out its own "Num" piece, so the copy now goes into the first ancestor that isn't a
        // TextBoard, at the same place on screen (x/y plus the boards' offsets). The label and bar copies drew where
        // placed and stay in the board.
        // 2.25.4 (Regabond, 2.25.3 run: moved out to ButtonJob's layer, the number drew at the start of the line,
        // "6743Machinist"): both containers place their pieces themselves, whatever x is written. Only one kind of piece
        // stayed where it was put: the "Title" copy (the "gJP" label). So the number is now a copy of that label piece too,
        // in the same board, set to the JP number's size, right after "gJP".
        // 2.25.5 (Regabond, 2.25.4: "gJ209", the number started on the label's "P", and in the label's size): one more
        // character of room after "gJP", and the JP number's size, held each pass (the board may restyle its pieces).
        // 2.25.7 (Regabond, 2.25.6: the gap after "gJP" a little too wide once the number was left-aligned): no extra room.
        int na = *(int*)(num + NodeSizeA), nb = *(int*)(num + NodeSizeB);
        // 2.25.6 (Regabond, 2.25.5: Status spacing right, Recruit page "gJP   7342" too wide; number still the label's
        // size): the number is left-aligned where it starts (the title copy's own box and alignment), so the gap no
        // longer grows with the digit count. Size: the JP number's size fields alone changed nothing, so the node's style
        // block (0x48..0x68) is copied from the JP number when both are text nodes; both nodes are dumped once.
        var vc = new Copy { Kind = 'V', Original = (nint)num, BaseX = vx, DigitW = EquipDigitW };
        var v = Dup(ui, title, layer, title, vx, *(int*)(title + NodeY), vc);
        if (v != null)
        {
            if (!_jobBoxDumped) { _jobBoxDumped = true; BattleLog.Write("GJP: job box nodes: JP number " + Hex(num, 0xA0) + " | label " + Hex(title, 0xA0)); }
            if (*(int*)(num + NodeType) == *(int*)(v + NodeType))
            {
                for (int o = 0x48; o < 0x68; o += 4) *(int*)(v + o) = *(int*)(num + o);
                v[NodeDirty] = 1;
                // 2.25.7: the 2.25.6 dumps differ in the float block: the JP number has 40.0 at +0x74 and 1.0 at +0x78 where
                // the title holds FLT_MAX (unset), so those two (the text size and its scale) come along too.
                *(int*)(v + 0x74) = *(int*)(num + 0x74); *(int*)(v + 0x78) = *(int*)(num + 0x78);
                vc.Style = new int[10]; for (int o = 0; o < 8; o++) vc.Style[o] = *(int*)(v + 0x48 + 4 * o);
                vc.Style[8] = *(int*)(v + 0x74); vc.Style[9] = *(int*)(v + 0x78);
            }
            else BattleLog.Write($"GJP: job box JP number type {*(int*)(num + NodeType)} vs copy {*(int*)(v + NodeType)}; style left");
        }
        if (v != null) made++;
        return made;
    }

    private static bool IsImage(byte* n) { int t = *(int*)(n + NodeType); return t == 2 || t == 4; }

    private static byte* ChildNamed(byte* layer, string name)
    {
        int g = 0;
        for (byte* m = *(byte**)(layer + LayerFirst); m != null && g++ < 64 && Readable((nint)m, 0x48); m = *(byte**)(m + NodeNext))
            if (Str(*(byte**)(m + NodeName)) == name) return m;
        return null;
    }

    /// <summary>Copies a piece, links it after <paramref name="after"/>, hidden, at (x, y); registers it.</summary>
    private static byte* Dup(nint ui, byte* src, byte* parent, byte* after, int x, int y, Copy c)
    {
        byte* copy = _cloneNode(ui, src, 1);
        if (copy == null || !Readable((nint)copy, 0x140) || *(int*)(copy + NodeType) != *(int*)(src + NodeType))
        { BattleLog.Write($"GJP: copying {Str(*(byte**)(src + NodeName))} failed"); return null; }
        copy[NodeVisible] = 0;
        _insertAfter(parent, copy, after);
        if (*(int*)(copy + NodeType) == TextNode && c.Kind != 'I') *(int*)(copy + TextKey) = 0;
        *(int*)(copy + NodeX) = x; *(int*)(copy + NodeY) = y;
        copy[NodeDirty] = 1;
        c.Node = (nint)copy; c.Parent = (nint)parent; c.Ui = ui;
        if (c.Header) { c.Panel = _makingPanel; c.Owner = _makingOwner; }
        _copies.Add(c);
        return copy;
    }

    private static int AbsUp(byte* n, out byte* root)
    {
        int x = 0; root = n;
        for (int d = 0; d < 24 && n != null && Readable((nint)n, 0x48); d++) { x += *(int*)(n + NodeX); root = n; n = *(byte**)(n + NodeParent); }
        return x;
    }
    private static int AbsUpY(byte* n)
    {
        int y = 0;
        for (int d = 0; d < 24 && n != null && Readable((nint)n, 0x48); d++) { y += *(int*)(n + NodeY); n = *(byte**)(n + NodeParent); }
        return y;
    }

    private static byte* FirstText(byte* layer, int d)
    {
        if (d > 6 || !Readable((nint)layer, LayerFirst + 8)) return null;
        int g = 0;
        for (byte* m = *(byte**)(layer + LayerFirst); m != null && g++ < 64 && Readable((nint)m, 0x140); m = *(byte**)(m + NodeNext))
        {
            int t = *(int*)(m + NodeType);
            if (t == TextNode) return m;
            if (t == LayerNode) { var r = FirstText(m, d + 1); if (r != null) return r; }
        }
        return null;
    }

    /// <summary>The header row's translucent banner: the smallest image behind the JP number anywhere in its top
    /// widget (references followed), copied in its own layer one row lower, starting just left of the GJP bar.</summary>
    private static void Banner(nint ui, nint jp, byte* layer, int barLocalX)
    {
        var chain = _ancestors[jp];
        if (chain.Length == 0 || chain[^1] >= 0) return;
        byte* top = (byte*)(-chain[^1]);
        int ax = AbsX(jp), ay = AbsY(jp) + 15;
        int layerAbsX = ax - *(int*)((byte*)jp + NodeX);   // jp's layer origin, same frame
        byte* best = null; long bestArea = long.MaxValue; int bestAbs = 0;
        byte* bar = null; int barAbs = int.MinValue;
        var log = new StringBuilder();
        void Walk(byte* l, int ox, int oy, int d)
        {
            if (d > 10 || !Readable((nint)l, LayerFirst + 8)) return;
            int g = 0;
            for (byte* m = *(byte**)(l + LayerFirst); m != null && g++ < 128 && Readable((nint)m, 0x140); m = *(byte**)(m + NodeNext))
            {
                int t = *(int*)(m + NodeType), mx = ox + *(int*)(m + NodeX), my = oy + *(int*)(m + NodeY);
                if (t == LayerNode) Walk(m, mx, my, d + 1);
                else if (t == RefNode)
                {
                    byte* c = *(byte**)(m + RefCache);
                    if (c != null && Readable((nint)c, 0x220)) Walk(c + WidgetRoot, mx + *(int*)(c + WidgetRoot + NodeX), my + *(int*)(c + WidgetRoot + NodeY), d + 1);
                }
                else if (t == 2 || t == 4)
                {
                    int w = *(int*)(m + NodeW), h = *(int*)(m + NodeH);
                    if (Math.Abs(my - ay) < 80) log.Append($" {Str(*(byte**)(m + NodeName))}[{t}]({mx},{my} {w}x{h})");
                    if (w >= 60 && h >= 20 && h <= 60 && mx <= ax && mx + w >= ax + 40 && my <= ay && my + h >= ay && (long)w * h < bestArea)
                    { best = m; bestArea = (long)w * h; bestAbs = mx; }
                    // The JP row's green bar: a narrow nine-grid on the row, just left of the JP label.
                    if (t == 4 && w <= 24 && h >= 20 && h <= 40 && my <= ay && my + h >= ay && mx < ax && mx > ax - 80 && mx > barAbs)
                    { bar = m; barAbs = mx; }
                }
            }
        }
        Walk(top + WidgetRoot, *(int*)(top + WidgetRoot + NodeX), *(int*)(top + WidgetRoot + NodeY), 0);
        BattleLog.Write($"GJP: header images near the JP number ({ax},{ay}):{log}");
        // 2.12.2 (Regabond): the green bar is back (2.11.10 dropped it); 2.12.3: placed in front of the label.
        if (bar != null && *(byte**)(bar + NodeParent) != null)
        {
            Dup(ui, bar, *(byte**)(bar + NodeParent), bar, *(int*)(bar + NodeX) - LabelShift - BarExtra - BarBeforeLabel, *(int*)(bar + NodeY) + HeaderRow, new Copy { Kind = 'I', Original = (nint)bar, Header = true });
            BattleLog.Write($"GJP: header bar from {Str(*(byte**)(bar + NodeName))} at {barAbs}");
        }
        else BattleLog.Write("GJP: no green bar on the header JP row found");
        if (best == null) { BattleLog.Write("GJP: no banner behind the header JP found"); return; }
        byte* bp = *(byte**)(best + NodeParent);
        if (bp == null) return;
        int left = layerAbsX + barLocalX - 6, right = bestAbs + *(int*)(best + NodeW);
        int stripW = Math.Max(40, right - left);
        var copy = Dup(ui, best, bp, best, *(int*)(best + NodeX) + (left - bestAbs), *(int*)(best + NodeY) + HeaderRow, new Copy { Kind = 'I', Original = (nint)best, Header = true, Strip = true, BaseX = stripW });
        if (copy != null) { *(int*)(copy + NodeW) = stripW; BattleLog.Write($"GJP: banner from {Str(*(byte**)(best + NodeName))}, {left}..{right}"); }
    }

    private static void LogLayer(string path, byte* parent)
    {
        var sib = new StringBuilder();
        int guard = 0;
        for (byte* m = *(byte**)(parent + LayerFirst); m != null && guard++ < 32 && Readable((nint)m, 0x48); m = *(byte**)(m + NodeNext))
            sib.Append($" {Str(*(byte**)(m + NodeName))}[{*(int*)(m + NodeType)}]({*(int*)(m + NodeX)},{*(int*)(m + NodeY)} {*(int*)(m + NodeW)}x{*(int*)(m + NodeH)})");
        BattleLog.Write($"GJP: pieces for {path}; layer:{sib}");
    }

    /// <summary>Digits in a text piece's current string (the game's std::string at +0xD8).</summary>
    private static int Digits(nint node)
    {
        byte* n = (byte*)node;
        if (!Readable(node, 0xF8)) return 0;
        long size = *(long*)(n + 0xE8), cap = *(long*)(n + 0xF0);
        if (size <= 0 || size > 64) return 0;
        byte* data = cap >= 16 ? *(byte**)(n + 0xD8) : n + 0xD8;
        if (data == null || !Readable((nint)data, (int)size)) return 0;
        int d = 0;
        for (int i = 0; i < size; i++) if (data[i] >= (byte)'0' && data[i] <= (byte)'9') d++;
        return d;
    }

    private static bool Alive(Copy c)
    {
        // 2.10.4: a copy belongs to the screen (UI) it was made in, and is freed with it. Once that UI is gone the copy
        // must never be touched again: writing its visible/dirty bytes into freed memory corrupted the heap (the
        // crashes during enemy turns after a status screen had been opened in battle).
        if (c.Ui == 0 || !IsUi(c.Ui)) return false;
        byte* parent = (byte*)c.Parent;
        if (!Readable(c.Parent, LayerFirst + 8)) return false;
        int guard = 0;
        for (byte* n = *(byte**)(parent + LayerFirst); n != null && guard++ < 256 && Readable((nint)n, 0x40); n = *(byte**)(n + NodeNext))
            if (n == (byte*)c.Node) return true;
        return false;
    }

    /// <summary>X through every layer, reference node and component root above a piece (its recorded chain).</summary>
    private static int AbsY(nint node)
    {
        int y = *(int*)((byte*)node + NodeY);
        foreach (nint a in _ancestors[node])
            y += a < 0 ? *(int*)((byte*)(-a) + WidgetRoot + NodeY) : *(int*)((byte*)a + NodeY);
        return y;
    }

    private static int AbsX(nint node)
    {
        int x = *(int*)((byte*)node + NodeX);
        foreach (nint a in _ancestors[node])
            x += a < 0 ? *(int*)((byte*)(-a) + WidgetRoot + NodeX) : *(int*)((byte*)a + NodeX);
        return x;
    }

    private static string _headerState = "";
    private static bool _gridRaw, _gridStable; private static DateTime _gridSince;
    private static bool _guildMode;

    private static bool OwnerUiShown(nint owner)
    {
        if (!Readable(owner, 0x140) || *(int*)((byte*)owner + NodeType) != TextNode) return false;
        return !_uiOf.TryGetValue(owner, out nint u) || (Readable(u, UiShown + 1) && ((byte*)u)[UiShown] != 0);
    }

    /// <summary>A job card's "JP" title, every layer and reference node above it visible and not faded, and every
    /// component on the way shown.</summary>
    private static bool CardShowing(nint title)
    {
        if (!Showing((byte*)title)) return false;
        if (!_cardChains.TryGetValue(title, out var chain)) return false;
        if (_uiOf.TryGetValue(title, out nint u) && (!Readable(u, UiShown + 1) || ((byte*)u)[UiShown] == 0)) return false;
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

    private static bool _bigToo;
    private static void Collect(nint p, HashSet<nint> seen, List<(nint, string, nint)> texts)
    {
        if (!IsUi(p) || !seen.Add(p) || ((byte*)p)[UiShown] == 0) return;
        byte** b = *(byte***)(p + UiWidgets), e = *(byte***)(p + UiWidgetsEnd);
        // 2.11.5: the hire confirmation's fee board lives in one of the big UIs (>1000 widgets), which the walk skips.
        // On the confirm's look they're walked too - all of them once (a single hitch), afterwards only the widget
        // the fee was found in.
        bool big = e - b > 1000;
        if (big && !_bigToo && !_confirmLook) return;
        int count = 0, budget = _confirmLook ? 450 : 150;
        for (byte** w = b; w < e && w - b < 4096 && _clock.ElapsedMilliseconds < budget; w++)
        {
            if (!Readable((nint)w, 8)) break;
            byte* wd = *w;
            if (wd == null || !Readable((nint)wd, 0x220) || wd[WidgetShown] == 0) continue;
            string wname = Str(*(byte**)(wd + WidgetName));
            if (big && _confirmLook && _confirmWidget != null && wname != _confirmWidget) continue;
            _chain.Clear(); _chain.Push(-(nint)wd); _curUi = p;
            CollectLayer(wd + WidgetRoot, wname, p, texts, ref count, 0);
            _chain.Clear();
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
                if (here.EndsWith(EquipJpNum) || here.EndsWith("/GroupJp/TitleJp") || here.EndsWith("/Group04/TextLvUp") || (here.Contains("/Group04/NumLvUp=") && here.EndsWith("/TextNum")) || here.EndsWith("/TextJobJp"))
                {
                    // The same piece is reached through each component listed as a widget of its own; keep the
                    // fullest chain (2.9.2's shortest one missed the hidden card's outer reference: "card open" stuck).
                    if (!_ancestors.TryGetValue((nint)n, out var had) || had.Length < _chain.Count)
                    { _ancestors[(nint)n] = _chain.ToArray(); _uiOf[(nint)n] = _curUi; }
                }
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

    // 2.25.2 (Regabond's no-performance-impact rule; the 2.24.1 and 2.25.0 logs had this pass at up to 25 ms a frame on
    // the recruit and Status pages, 4-8 ms average): the pass ran in full on every active frame, and each copy redid
    // the same work: a page-cache reset (so every pointer check was a VirtualQuery again), a walk of its parent's whole
    // child list, its owner's 24-level visibility walk, and the game's fee routine. Now the page cache is kept between
    // passes only as long as one pass, each parent's child list, owner visibility and
    // fee/gJP are worked out once per pass, and the pass is skipped while nothing it reads has changed (with a full pass
    // at least every 12 frames, so fades still follow).
    private static long _vlPrint, _glPrint, _vlScreen, _glScreen; private static int _vlSkip, _glSkip, _vlPasses, _glPasses;
    private static readonly Dictionary<nint, HashSet<nint>> _vlKids = new();
    private static readonly Dictionary<nint, bool> _vlShown = new();
    private static readonly Dictionary<int, int> _vlFee = new(), _vlGjp = new();
    private static bool AliveCached(Copy c)
    {
        if (c.Ui == 0 || !IsUi(c.Ui)) return false;
        if (!_vlKids.TryGetValue(c.Parent, out var kids))
        {
            long k0 = _profClock.ElapsedTicks;
            kids = new HashSet<nint>();
            byte* parent = (byte*)c.Parent;
            if (Readable(c.Parent, LayerFirst + 8))
            {
                int guard = 0;
                for (byte* n = *(byte**)(parent + LayerFirst); n != null && guard++ < 256 && Readable((nint)n, 0x40); n = *(byte**)(n + NodeNext)) kids.Add((nint)n);
            }
            _vlKids[c.Parent] = kids;
            long kt = _profClock.ElapsedTicks - k0; _p8WalkTicks += kt; _p8WalkMax = Math.Max(_p8WalkMax, kt);
        }
        return kids.Contains(c.Node);
    }
    private static bool OwnerShown(nint owner)
    {
        if (!_vlShown.TryGetValue(owner, out bool v)) _vlShown[owner] = v = Showing((byte*)owner) && OwnerUiShown(owner);
        return v;
    }
    private static int FeeOf(int i) { if (!_vlFee.TryGetValue(i, out int v)) _vlFee[i] = v = GuildFeeOf!(i); return v; }
    private static int GjpOf(int i) { if (!_vlGjp.TryGetValue(i, out int v)) _vlGjp[i] = v = CandidateGjp!(i); return v; }

    private static void ValueLines()
    {
        int pool = SelectedPool?.Invoke() ?? -1;
        long vprint = HashCode.Combine(pool, SelectedIndex?.Invoke() ?? -1, MenuState?.Invoke() ?? -1, _guildMode, _copies.Count, _helpNode != null ? (nint)_helpNode : 0);
        if (vprint == _vlPrint && ++_vlSkip < 12) return;
        // 2.25.3 (2.25.2 run: a full pass still cost ~16 ms, every 12th frame): the pointer-check cache is now reset only
        // when the screen or selection changes (or every 60 full passes), not on every refresh pass; a refresh with a
        // warm cache makes no VirtualQuery calls. The timing line counts the calls that were made.
        // 2.25.4 (2.25.3 log: ~100-400 VirtualQuery calls and ~18 ms on each cursor move): a new selection no longer
        // resets the cache, only a new screen (menu state, copies, help line) or 60 passes.
        long screen = HashCode.Combine(MenuState?.Invoke() ?? -1, _copies.Count, _helpNode != null ? (nint)_helpNode : 0);
        bool changed = screen != _vlScreen; _vlScreen = screen;
        _vlPrint = vprint; _vlSkip = 0;
        if (changed || ++_vlPasses >= 60) { _pages.Clear(); _vlPasses = 0; }
        _vlKids.Clear(); _vlShown.Clear(); _vlFee.Clear(); _vlGjp.Clear();
        bool cardUp = _cardTitles.Any(CardShowing);
        bool gridNow = OnJobGrid();
        if (gridNow != _gridRaw) { _gridRaw = gridNow; _gridSince = DateTime.Now; }
        if (gridNow != _gridStable && (DateTime.Now - _gridSince).TotalMilliseconds >= 300) _gridStable = gridNow;
        bool grid = _gridStable;
        string state = $"grid {grid}, card {cardUp}";
        if (state != _headerState)
        {
            _headerState = state;
            string which = cardUp ? string.Join(",", _cardTitles.Where(CardShowing).Select(t => _uiOf.TryGetValue(t, out var u) ? $"ui {u:X}" : "?")) : "";
            BattleLog.Write($"GJP header: {state} {which}");
        }
        foreach (var c in _copies.ToArray())
        {
            if (!AliveCached(c)) { _copies.Remove(c); continue; }
            byte* n = (byte*)c.Node;
            if (c.Kind == 'G')
            {
                bool on = _guildMode && OwnerShown(c.Owner) && FeeOf(c.Index) > 0;
                int gjp = on ? GjpOf(c.Index) : -1;
                on &= gjp >= 0;
                if (n[NodeVisible] != (on ? 1 : 0)) { n[NodeVisible] = (byte)(on ? 1 : 0); n[NodeDirty] = 1; }
                string gt = on ? ListScale + Formatted(gjp, "1" + ListComma + "000") + (c.Fixed == "label" ? "" : " gJP") : "";
                if (on)
                {
                    int chars = 0, commas = 0;
                    foreach (char ch in gt) { if (ch == ',') commas++; else if (ch >= 0x20 && ch < 0xD800) chars++; }
                    // 2.23.2 (Regabond: the number drew over "gJP"): left-aligned from a fixed label place, so the number
                    // starts after the label whatever the digits' drawn width (the old right-aligned estimate ran short).
                    _ = chars; _ = commas;
                    int labelX = c.BaseX, labelW = ListLabelRoom;
                    foreach (var kc in _copies)
                        if (kc.Kind == 'K' && kc.Owner == c.Owner && kc.Node != 0)
                        {
                            byte* kn = (byte*)kc.Node;
                            if (kc.Fixed == "banner") labelW = BannerLabelW;
                            if (*(int*)(kn + NodeX) != labelX) { *(int*)(kn + NodeX) = labelX; kn[NodeDirty] = 1; }
                        }
                    int nx = labelX + labelW + ListGjpGap;
                    if (*(int*)(n + NodeX) != nx) { *(int*)(n + NodeX) = nx; n[NodeDirty] = 1; }
                    foreach (var bc in _copies)
                        if (bc.Kind == 'B' && bc.Owner == c.Owner && bc.Node != 0)
                        {
                            byte* bn = (byte*)bc.Node; int bx = labelX - *(int*)(bn + NodeW) - 2;
                            if (*(int*)(bn + NodeX) != bx) { *(int*)(bn + NodeX) = bx; bn[NodeDirty] = 1; }
                        }
                }
                if (on && c.Shown != gt && *(int*)(n + NodeType) == TextNode) { Write(n, gt); c.Shown = gt; }
                continue;
            }
            if (c.Kind == 'H')
            {
                bool on = _guildMode && OwnerShown(c.Owner) && FeeOf(c.Index) > 0;
                if (n[NodeVisible] != (on ? 1 : 0)) { n[NodeVisible] = (byte)(on ? 1 : 0); n[NodeDirty] = 1; }
                string ht = ListLabelScale + "Gil"; // 2.25.7 (Regabond): "Gil"
                if (on && c.Shown != ht && *(int*)(n + NodeType) == TextNode) { Write(n, ht); Grey(n); c.Shown = ht; }
                continue;
            }
            if (c.Kind == 'C' || c.Kind == 'K' || c.Kind == 'B')
            {
                bool on = _guildMode && OwnerShown(c.Owner) && FeeOf(c.Index) > 0
                          && (c.Kind == 'C' || (GjpOf(c.Index) >= 0));
                if (c.Kind == 'K' && c.Fixed == "banner" && on && c.Shown != "gJP" && *(int*)(n + NodeType) == TextNode) { Write(n, "gJP"); c.Shown = "gJP"; }
                if (n[NodeVisible] != (on ? 1 : 0)) { n[NodeVisible] = (byte)(on ? 1 : 0); n[NodeDirty] = 1; }
                string kt = c.Fixed == "banner" ? "gJP" : ListLabelScale + "gJP";
                if (on && c.Kind == 'K' && c.Fixed != "banner" && c.Shown != kt && *(int*)(n + NodeType) == TextNode) { Write(n, kt); Grey(n); c.Shown = kt; }
                continue;
            }
            if (c.Kind == 'F')
            {
                bool on = _guildMode && OwnerShown(c.Owner);
                int feeK = on ? FeeOf(c.Index) : -1;
                on &= feeK > 0;
                if (n[NodeVisible] != (on ? 1 : 0)) { n[NodeVisible] = (byte)(on ? 1 : 0); n[NodeDirty] = 1; }
                string ft = on ? ListScale + Formatted(feeK, "1" + ListComma + (c.Fixed == "coin" || c.Fixed == "gilpiece" ? "000" : "000 gil")) : "";
                if (on && c.Shown != ft && *(int*)(n + NodeType) == TextNode) { Write(n, ft); c.Shown = ft; }
                continue;
            }
            bool show = pool >= 0 && (c.Panel ? OwnerShown(c.Owner)
                                              : !c.Header || (grid && !cardUp) || (_guildMode && OwnerShown(c.Owner)));
            // 2.11.9: on the status pages the label piece carries the whole line, "gJP 1293", left-aligned where the
            // label sits; the separate right-aligned number overlapped the label (the copies' widths aren't measured).
            // 2.12.0: back to label + number pieces (the one-string line sat too far right: the piece's alignment isn't
            // known); the number keeps the start a vanilla-width number has, growing right (see below).
            string text = !show ? "" : c.Kind == 'L' ? c.Fixed ?? GjpLabel : c.Kind == 'V' ? pool.ToString() : "";
            if (false)
            {
                if (c.BaseX != 0 && *(int*)(n + NodeX) != c.BaseX) { *(int*)(n + NodeX) = c.BaseX; n[NodeDirty] = 1; }
                // 2.11.10: the label piece is right-aligned in its box: the box is sized to the text so it starts at the label's x
                int bw = text.Length * HeaderCharW + 8;
                if (*(int*)(n + NodeW) != bw) { *(int*)(n + NodeW) = bw; n[NodeDirty] = 1; }
            }
            int width = text.Length * c.DigitW;
            if (show && c.Kind == 'V' && c.Header && pool >= 0) (text, width) = FitValue(pool, c.DigitW, HeaderValueRoom);
            if (n[NodeVisible] != (show ? 1 : 0)) { n[NodeVisible] = (byte)(show ? 1 : 0); n[NodeDirty] = 1; }
            if (show && c.Kind == 'V' && c.Style != null)
            {
                bool ch = false; for (int o = 0; o < 8; o++) if (*(int*)(n + 0x48 + 4 * o) != c.Style[o]) { *(int*)(n + 0x48 + 4 * o) = c.Style[o]; ch = true; }
                if (*(int*)(n + 0x74) != c.Style[8] || *(int*)(n + 0x78) != c.Style[9]) { *(int*)(n + 0x74) = c.Style[8]; *(int*)(n + 0x78) = c.Style[9]; ch = true; }
                if (*(int*)(n + NodeX) != c.BaseX) { *(int*)(n + NodeX) = c.BaseX; ch = true; }
                if (ch) n[NodeDirty] = 1;
            }
            if (show && c.Kind == 'V' && c.RightBox && c.BaseX != 0)
            {
                // 2.12.6: a right-aligned number box placed so its digits start at BaseX (Equipment job box)
                int bx = c.BaseX + text.Length * c.DigitW - *(int*)(n + NodeW);
                if (*(int*)(n + NodeX) != bx) { *(int*)(n + NodeX) = bx; n[NodeDirty] = 1; }
                if (c.SizeB != 0 && (*(int*)(n + NodeSizeA) != c.SizeA || *(int*)(n + NodeSizeB) != c.SizeB)) { *(int*)(n + NodeSizeA) = c.SizeA; *(int*)(n + NodeSizeB) = c.SizeB; n[NodeDirty] = 1; }
            }
            if (show && c.Kind == 'V' && c.Measure != 0)
            {
                int refDigits = Digits(c.Measure);
                if (refDigits == 0) refDigits = 3;
                // 2.12.0: the number piece is right-aligned; each digit past the vanilla number's count moves it right by a
                // measured digit width (17 px), so the number starts where "JP 298"'s does and never covers "gJP".
                // 2.12.6 (Regabond): the party Status/Jobs header's layout is the right one; the recruit page's 4-digit pools
                // moved the number and strip further right. No per-digit shift any more: one layout for every header.
                int extra = c.Header ? 0 : Math.Max(0, pool.ToString().Length - refDigits) * MeasuredDigitW;
                // 2.12.4: "gJP" is one character longer than "JP", so the header number starts one character further
                // right than JP's, and the row's dark strip grows by the same amount (Regabond: it may stick out).
                int nx = c.Header ? c.BaseX + extra + HeaderCharW : c.BaseX + refDigits * c.DigitW - width;
                if (c.Header)
                    foreach (var st in _copies)
                        if (st.Strip && st.Owner == c.Owner && st.Ui == c.Ui && st.Node != 0)
                        {
                            byte* sn = (byte*)st.Node; int sw = st.BaseX + extra + HeaderCharW;
                            if (*(int*)(sn + NodeW) != sw) { *(int*)(sn + NodeW) = sw; sn[NodeDirty] = 1; }
                        }
                if (*(int*)(n + NodeX) != nx) { *(int*)(n + NodeX) = nx; n[NodeDirty] = 1; }
                if (*(int*)(n + NodeW) < width + 32) { *(int*)(n + NodeW) = width + 32; n[NodeDirty] = 1; } // 2.10.2: room for 4+ digits, no squeeze
                // 2.10.7: a value wider than the vanilla number ("1,039" vs "966") grows left; its label moves left with it
                // instead of being drawn over (the "gUP, 039" on the recruit status page).
                if (c.Header)
                {
                    int over = Math.Max(0, width - refDigits * c.DigitW);
                    foreach (var l in _copies)
                    {
                        if (l.Kind != 'L' || !l.Header || l.Owner != c.Owner || l.Ui != c.Ui || l.BaseX == 0) continue;
                        byte* ln = (byte*)l.Node;
                        int lx = l.BaseX; _ = over; // 2.12.0: the label stays put
                        if (*(int*)(ln + NodeX) != lx) { *(int*)(ln + NodeX) = lx; ln[NodeDirty] = 1; }
                    }
                }
            }
            if (show && c.Kind != 'I' && c.Shown != text && *(int*)(n + NodeType) == TextNode)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
                if (_buffer == 0) _buffer = Marshal.AllocHGlobal(512);
                Marshal.Copy(bytes, 0, _buffer, bytes.Length);
                long w0 = _profClock.ElapsedTicks;
                _setText(n, (byte*)_buffer);
                _p8Writes++; _p8WriteTicks += _profClock.ElapsedTicks - w0;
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
        byte* n = _helpNode;
        // 2.25.3: only this node's pages are checked afresh (it ran a full cache reset every active frame, so the values
        // pass after it always started cold)
        if (n != null) { _pages.Remove((long)n >> 12); _pages.Remove(((long)n + 0x13F) >> 12); }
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

    // 2.9.10, read-only layout log for the area-damage preview (research/area_preview.md): watches the big UIs (the
    // battle HUD and the menus, >1000 widgets, which Dump skips) and logs the shown widgets whenever that set changes,
    // with the text of the ones just shown. Up to HudLogLimit changes per session; writes nothing to the game.
    private const int HudLogLimit = 200;
    private static int _hudLogs;
    private static DateTime _hudNext, _hudFind;
    private static readonly List<nint> _huds = new();
    private static HashSet<nint> _hudShown = new();
    private static readonly Dictionary<nint, string> _hudNames = new();

    private static void HudWatch()
    {
        if (DateTime.Now < _hudNext) return;
        _hudNext = DateTime.Now.AddMilliseconds(400);
        _clock.Restart();
        if (DateTime.Now >= _hudFind)
        {
            _hudFind = DateTime.Now.AddSeconds(5);
            _pages.Clear(); _huds.Clear();
            nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
            nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
            if (agents == 0) return;
            for (int k = 0; k < AgentSlots && _clock.ElapsedMilliseconds < 100; k++)
            {
                nint ag = Readable(agents + k * 8, 8) ? *(nint*)(agents + k * 8) : 0;
                if (ag == 0 || !Readable(ag, Fields * 8)) continue;
                for (int f = 0; f < Fields; f++)
                {
                    nint p = *(nint*)(ag + f * 8);
                    if (IsUi(p) && *(byte***)(p + UiWidgetsEnd) - *(byte***)(p + UiWidgets) > 1000 && !_huds.Contains(p)) _huds.Add(p);
                }
            }
        }
        var shown = new HashSet<nint>();
        foreach (nint ui in _huds)
        {
            if (!IsUi(ui) || ((byte*)ui)[UiShown] == 0) continue;
            byte** b = *(byte***)(ui + UiWidgets), e = *(byte***)(ui + UiWidgetsEnd);
            if (!Readable((nint)b, (int)((e - b) * 8))) continue;
            for (byte** w = b; w < e; w++)
            {
                byte* wd = *w;
                if (wd == null || !Readable((nint)wd, 0x220) || wd[WidgetShown] == 0) continue;
                shown.Add((nint)wd);
                if (!_hudNames.ContainsKey((nint)wd)) _hudNames[(nint)wd] = Str(*(byte**)(wd + WidgetName));
            }
        }
        if (shown.SetEquals(_hudShown)) return;
        var added = shown.Where(x => !_hudShown.Contains(x)).ToList();
        var gone = _hudShown.Where(x => !shown.Contains(x)).ToList();
        _hudShown = shown;
        if (_hudLogs == 0 || added.Count + gone.Count > 0)
        {
            _hudLogs++;
            var sb = new StringBuilder($"hud layout #{_hudLogs}: {shown.Count} shown; +{added.Count}: {string.Join(' ', added.Select(x => _hudNames[x]).Take(40))}; -{gone.Count}: {string.Join(' ', gone.Select(x => _hudNames.TryGetValue(x, out var n) ? n : "?").Take(40))}\n");
            int lines = 0; _uiStart = 0; _digitsOnly = false;
            foreach (nint wd in added.Take(12))
            {
                byte* w = (byte*)wd;
                sb.Append($"  widget {_hudNames[wd]} 0x{wd:X}\n");
                if (lines < 80) Walk(w + WidgetRoot, _hudNames[wd], 0, sb, ref lines);
            }
            BattleLog.Write(sb.ToString().TrimEnd());
        }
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
        if (e - b > 1000 && !_dumpHud) { sb.Append($" ui 0x{p:X}: {e - b} widgets, skipped (battle HUD)\n"); return true; }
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
            if (lines - _uiStart < (_digitsOnly ? 200 : 60)) Walk(wd + WidgetRoot, name, 0, sb, ref lines);
            if (RowDumpPrefix != null && _rowDumps < 2 && name.StartsWith(RowDumpPrefix)) { _rowDumps++; WalkAll(wd + WidgetRoot, name, 0, sb); }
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
            if (lines >= MaxLines || lines - _uiStart >= (_digitsOnly ? 200 : 80)) return;
            if (n[NodeVisible] == 0) continue;
            int type = *(int*)(n + NodeType);
            string here = path + "/" + Str(*(byte**)(n + NodeName));
            if (type == TextNode)
            {
                if (*(ulong*)(n + TextSize) == 0) continue;
                if (_digitsOnly && !TextOf(n).Any(char.IsDigit)) continue;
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

    // 2.28.4 (repair label): one shop row's whole node tree (every node, any type, shown or not), to find the name's node.
    public static string? RowDumpPrefix; private static int _rowDumps;
    private static void WalkAll(byte* layer, string path, int depth, StringBuilder sb)
    {
        if (depth > 8 || !Readable((nint)layer, LayerFirst + 8)) return;
        int guard = 0;
        for (byte* n = *(byte**)(layer + LayerFirst); n != null && guard++ < 64 && Readable((nint)n, 0x140); n = *(byte**)(n + NodeNext))
        {
            int type = *(int*)(n + NodeType);
            string here = path + "/" + Str(*(byte**)(n + NodeName));
            string text = type == TextNode && Readable((nint)n, TextKey + 4) ? $" key {*(int*)(n + TextKey)} \"{TextOf(n)}\"" : "";
            sb.Append($"  row node {here} type {type} vis {n[NodeVisible]}{text} 0x{(nint)n:X}\n");
            if (type == LayerNode) WalkAll(n, here, depth + 1, sb);
            else if (type == RefNode)
            {
                byte* c = *(byte**)(n + RefCache);
                if (c != null && Readable((nint)c, 0x220)) WalkAll(c + WidgetRoot, here + "=" + Str(*(byte**)(c + WidgetName)), depth + 1, sb);
            }
        }
    }

    // 2.29.2 (Regabond: repair rows named "(Repair)" / "(Recovered)"): ShopRepair lists each repair row's price text and
    // label; the shop list's row widgets (ListItemEquipAbility*, found once per list build by a walk) are matched by
    // their TextPrice text, and the row's NameEquip text piece gets "<name> (Repair)". Rows are rechecked on the
    // screen-change frames only (scrolling reuses row widgets).
    public static readonly List<(string price, string name, string label, int rank)> ShopLabels = new();
    public static bool ShopLabelsDirty;
    private static readonly List<nint> _shopRows = new();
    private static int _shopLogs;
    public static void ShopLabelsChanged() { ShopLabelsDirty = true; Poke(); }
    private static byte* Child(byte* layer, string name)
    {
        if (layer == null || !Readable((nint)layer, LayerFirst + 8)) return null;
        int guard = 0;
        for (byte* n = *(byte**)(layer + LayerFirst); n != null && guard++ < 64 && Readable((nint)n, 0x140); n = *(byte**)(n + NodeNext))
            if (Str(*(byte**)(n + NodeName)) == name) return n;
        return null;
    }
    private static void ShopLabelPass()
    {
        if (ShopLabelsDirty || _shopRows.Count == 0)
        {
            ShopLabelsDirty = false; _shopRows.Clear();
            nint reg = Readable((nint)_registry, 8) ? *_registry : 0;
            nint agents = Readable(reg + RegistryAgents, 8) ? *(nint*)(reg + RegistryAgents) : 0;
            if (agents == 0) return;
            var seen = new HashSet<nint>();
            void Ui(nint u)
            {
                if (!IsUi(u) || !seen.Add(u) || ((byte*)u)[UiShown] == 0) return;
                byte** b = *(byte***)(u + UiWidgets), e = *(byte***)(u + UiWidgetsEnd);
                if (e - b > 1000) return;
                for (byte** w = b; w < e; w++)
                {
                    byte* wd = *w;
                    if (wd == null || !Readable((nint)wd, 0x220)) continue;
                    if (Str(*(byte**)(wd + WidgetName)).StartsWith("ListItemEquipAbility")) _shopRows.Add((nint)wd);
                }
            }
            for (int k = 0; k < AgentSlots; k++)
            {
                nint ag = Readable(agents + k * 8, 8) ? *(nint*)(agents + k * 8) : 0;
                if (ag == 0 || !Readable(ag, Fields * 8)) continue;
                for (int f = 0; f < Fields; f++)
                {
                    nint q = *(nint*)(ag + f * 8);
                    Ui(q);
                    if (!IsUi(q) && Readable(q, Fields * 8)) for (int g = 0; g < Fields; g++) Ui(*(nint*)(q + g * 8));
                }
            }
            // row widgets in list order (ListItemEquipAbility#N: N follows the row index)
            _shopRows.Sort((x, y) => Suffix((byte*)x).CompareTo(Suffix((byte*)y)));
            if (BattleLog.On) BattleLog.Write($"shop labels: {_shopRows.Count} row widgets, {ShopLabels.Count} repair row(s)");
        }
        var seenCount = new Dictionary<int, int>();
        foreach (nint w in _shopRows)
        {
            byte* wd = (byte*)w;
            if (!Readable(w, 0x220) || wd[WidgetShown] == 0) continue;
            byte* eq = Child(wd + WidgetRoot, "LayerEquip");
            byte* price = Child(Child(eq, "LayerTextPrice"), "TextPrice"), name = Child(eq, "NameEquip");
            if (price == null || name == null || *(int*)(price + NodeType) != TextNode || *(int*)(name + NodeType) != TextNode) continue;
            string pt = Digits(TextOf(price)), nt = TextOf(name);
            if (pt.Length == 0) continue;
            // 2.29.3: matched by price digits and item name; the same item at the same price (a 100% "Recovered" row next
            // to the shop's own) by its rank among those rows in list order.
            int hit = -1;
            for (int i = 0; i < ShopLabels.Count; i++)
            {
                var L = ShopLabels[i];
                if (L.price != pt || (nt != L.name && nt != L.label)) continue;
                int key = i, c = seenCount.TryGetValue(key, out int v) ? v : 0;
                seenCount[key] = c + 1;
                if (c == L.rank) { hit = i; break; }
            }
            if (_shopLogs < 12 && BattleLog.On)
            {
                _shopLogs++;
                var raw = new StringBuilder();
                for (int o = 0xC0; o < 0x140 && Readable((nint)(name + o), 8); o += 8) raw.Append($"{*(ulong*)(name + o):X16} ");
                BattleLog.Write($"shop labels: row {Str(*(byte**)(wd + WidgetName))} price \"{pt}\" name \"{nt}\" key {*(int*)(name + TextKey)}{(hit >= 0 ? " <- repair" : "")}; name node {raw}");
            }
            if (hit < 0) { foreach (var L in ShopLabels) if (nt == L.label) Write(name, L.name); continue; } // a reused row widget
            string want = ShopLabels[hit].label;
            if (nt != want) Write(name, want);
        }
    }

    private static int Suffix(byte* wd) { string n = Str(*(byte**)(wd + WidgetName)); int h = n.LastIndexOf('#'); return h >= 0 && int.TryParse(n[(h + 1)..], out int k) ? k : 0; }
    private static string Digits(string t) { var b = new StringBuilder(); foreach (char c in t) if (c >= '0' && c <= '9') b.Append(c); return b.ToString(); }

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
    /// <summary>2.12.5: committed, writable memory (no page cache), for GuildHooks' confirm-window entries.</summary>
    internal static bool Writable(nint p, int len)
    {
        if (p < 0x10000 || p > 0x7FFFFFFFFFFF || len <= 0) return false;
        for (long page = (long)p >> 12, last = ((long)p + len - 1) >> 12; page <= last; page++)
            if (VirtualQuery((nint)(page << 12), out var m, Marshal.SizeOf<Mbi>()) == 0 || m.State != 0x1000
                || (m.Protect & 0xCC) == 0 || (m.Protect & 0x100) != 0) return false;
        return true;
    }
    public static bool ReadableAt(nint p, int len) => Readable(p, len);
    private static bool Readable(nint p, int len)
    {
        if (p < 0x10000 || p > 0x7FFFFFFFFFFF || len <= 0) return false;
        for (long page = (long)p >> 12, last = ((long)p + len - 1) >> 12; page <= last; page++)
        {
            if (!_pages.TryGetValue(page, out bool ok))
            {
                _vqCalls++;
                ok = VirtualQuery((nint)(page << 12), out var m, Marshal.SizeOf<Mbi>()) != 0
                     && m.State == 0x1000 && (m.Protect & 0xEE) != 0 && (m.Protect & 0x100) == 0;
                _pages[page] = ok;
            }
            if (!ok) return false;
        }
        return true;
    }
}
