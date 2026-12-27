using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.23.0 Repair rows in the shops' Buy list (Regabond, 2026-12-26; research/lost_gear_repair.md). Lost gear waits in
/// Fallen/repair.txt ("id percent copies"): destroyed gear at <see cref="DestroyedPercent"/>% of its price, rare stolen
/// gear lost on a defeat at <see cref="RareStolenPercent"/>%. Every shop shows these rows on the matching tab, through the
/// game's own list and buy path:
/// <list type="bullet">
/// <item>Buy list builder (0x288E54(-1, shop, kind, list, 0, 0)): it fills the Buy list's item ids into 0x1811470
/// (0xFFFF-terminated). The shop's first open (0x36A9D8), tab changes (0x36C3EC) and refreshes all call it; the Den
/// calls it with mode 1 and is left alone. (2.23.3 hooked only the tab routine, so the first open had no repair rows
/// until a refresh.) After it, each repair entry whose category (0x2890C0) matches the kind is appended as id | marker
/// (0x2000 = destroyed rate, 0x1000 = full price). Every reader masks ids with 0x3FF.</item>
/// <item>Row push (0x199BC8(widget, row)): the row fill 0x36B2D0 builds one 0x24-byte row from list[index] (+0x08 =
/// index) and hands it to the list widget, which stores it at that index (vector +0xB00/+0xB08) and draws it. For a
/// marked word, the row's price (+0x18) becomes the repair price and it's flagged new (+0x21) before the widget sees
/// it. (2.23.0 changed the stored row after the push, so the first draw still showed the full price.)</item>
/// <item>Buy (0x36B71C, states 0x3A/0x40): it charges quantity (+0xAE0) x row price and adds the items. The quantity is
/// held to the copies waiting; the copies are taken off the list, and a used-up row is taken out of 0x1811470 before
/// the game rebuilds the rows.</item>
/// </list>
/// Hooks run only on shop list builds and buys; nothing per frame.
/// </summary>
internal static unsafe class ShopRepair
{
    public const int DestroyedPercent = 35, RareStolenPercent = 100;
    private const ushort MarkDestroyed = 0x2000, MarkRare = 0x1000;
    private const int MaxWords = 0x90;
    private const string TabSig = "48 83 EC 38 45 33 C9 44 8B C1 84 D2 74 3A 85 C9 74 10 83 E9 01 74 0B 83 F9 04 75 0A 45 8D 41 07 EB 04 41 83 C0 05 0F B7 15 ?? ?? ?? ??";
    private const string BuildSig = "4C 89 4C 24 20 66 89 4C 24 08 53 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 28 33 C0 0F BF EA 4D 8B E9 44 8B F0";
    private const string FillSig = "48 89 5C 24 18 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 20 48 63 EA 41 8B F0 8B D5 48 8B D9 E8 ?? ?? ?? ?? 4C 8D 3D ?? ?? ?? ?? 41 B8 FF 03 00 00";
    private const string PushSig = "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 4C 63 42 08 48 8B DA 48 8B F9 45 85 C0 0F 88 ?? ?? ?? ??";
    private const string BuySig = "48 89 5C 24 10 48 89 7C 24 18 55 41 54 41 55 41 56 41 57 48 8D AC 24 D0 E1 FF FF B8 30 1F 00 00 E8 ?? ?? ?? ?? 48 2B E0 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 85 20 1E 00 00";
    private const string CategorySig = "48 83 EC 28 44 0F B7 D9 B8 FF 03 00 00 66 44 23 D8 33 D2 41 0F B7 CB E8 ?? ?? ?? ?? 45 33 D2 85 C0 75 7F";
    private const int ListLeaAt = 0x3A, RootMovAt = 0x176; // lea r9,[list] in the tab routine; mov r13,[ui root] in the row fill

    [Function(CallingConventions.Microsoft)] public delegate int BuildFn(short who, short shop, short kind, ushort* list, int arg, byte mode);
    [Function(CallingConventions.Microsoft)] public delegate void PushFn(nint widget, nint row);
    [Function(CallingConventions.Microsoft)] public delegate void BuyFn(nint state);
    [Function(CallingConventions.Microsoft)] public delegate int CategoryFn(int item);
    private static IHook<BuildFn>? _tab; private static IHook<PushFn>? _push; private static IHook<BuyFn>? _buy;
    private static BuildFn? _tabFn; private static PushFn? _pushFn; private static BuyFn? _buyFn;
    private static CategoryFn? _category;
    private static ushort* _list; private static nint* _root;
    private static string? _file;
    private static bool _off; private static bool _dumped;
    private static Action<string, bool> _log = (_, _) => { };
    // Rows of the widget that are repair rows: row index -> (item, percent).
    private static readonly Dictionary<int, (int id, int pct)> _rows = new();

    public static bool Ready => _list != null && !_off;
    // Item names (ItemNames.txt, "id<TAB>name", from the mod's own item text) for the repair rows' labels.
    private static Dictionary<int, string>? _names; private static string _dir = "";
    private static string Name(int id)
    {
        if (_names == null)
        {
            _names = new();
            try { foreach (var l in File.ReadAllLines(Path.Combine(_dir, "ItemNames.txt"))) { var t = l.Split('\t'); if (t.Length == 2 && int.TryParse(t[0], out int k)) _names[k] = t[1]; } }
            catch { }
        }
        return _names.TryGetValue(id, out var n) ? n : $"Item {id}";
    }

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, string modDir, Action<string, bool> log, List<object> keep)
    {
        _log = log;
        _file = Path.Combine(modDir, "Fallen", "repair.txt"); _dir = modDir;
        nint t = exe.Find(TabSig), bl = exe.Find(BuildSig), f = exe.Find(FillSig), pu = exe.Find(PushSig), b = exe.Find(BuySig), c = exe.Find(CategorySig);
        if (t == 0 || bl == 0 || f == 0 || pu == 0 || b == 0 || c == 0 || exe.ByteAt(t + ListLeaAt) != 0x4C || exe.ByteAt(f + RootMovAt) != 0x4C || exe.ByteAt(f + RootMovAt + 2) != 0x2D)
        { log("Repair: shop list code not found - lost gear goes back after 3 battles instead.", true); return; }
        _list = (ushort*)(t + ListLeaAt + 7 + exe.Int32At(t + ListLeaAt + 3));
        _root = (nint*)(f + RootMovAt + 7 + exe.Int32At(f + RootMovAt + 3));
        _category = hooks.CreateWrapper<CategoryFn>((long)c, out _);
        _tab = hooks.CreateHook<BuildFn>(_tabFn = OnBuild, (long)bl).Activate();
        _push = hooks.CreateHook<PushFn>(_pushFn = OnPush, (long)pu).Activate();
        _buy = hooks.CreateHook<BuyFn>(_buyFn = OnBuy, (long)b).Activate();
        keep.Add(_tab); keep.Add(_push); keep.Add(_buy);
        // Test switch (Tests\repairtest.txt): with an empty list, one Dagger (0x01) at 35% and one Mythril Knife (0x02)
        // at 100%, so the Outfitter's weapon tab shows both kinds of row.
        if (File.Exists(Path.Combine(modDir, "Tests", "repairtest.txt")) && Load().Count == 0)
        { Save(new() { (1, DestroyedPercent, 1), (2, RareStolenPercent, 1) }); log("Repair TEST: Dagger at 35% and Mythril Knife at 100% put on the list.", false); }
        int n = Load().Sum(e => e.n);
        log($"Repair: lost gear shows in the shops' Buy lists ({DestroyedPercent}% destroyed, {RareStolenPercent}% rare stolen; {n} waiting; list 0x{bl - baseAddress:X}, rows 0x{pu - baseAddress:X}, buy 0x{b - baseAddress:X}).", false);
    }

    public static List<(int id, int pct, int n)> Load()
    {
        var d = new List<(int, int, int)>();
        if (_file == null || !File.Exists(_file)) return d;
        foreach (var line in File.ReadAllLines(_file))
        {
            var p = line.Split(' ');
            if (p.Length >= 3 && int.TryParse(p[0], out int id) && int.TryParse(p[1], out int pct) && int.TryParse(p[2], out int n) && n > 0) d.Add((id, pct, n));
        }
        return d;
    }

    private static void Save(List<(int id, int pct, int n)> d)
    {
        if (_file == null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllLines(_file, d.Where(e => e.n > 0).Select(e => $"{e.id} {e.pct} {e.n}"));
    }

    /// <summary>Puts one copy of an item on the repair list. Only bag items the Buy list can show (ids below 0x100).</summary>
    public static bool Add(int id, int pct)
    {
        if (!Ready || id <= 0 || id >= 0x100) return false;
        var d = Load();
        int i = d.FindIndex(e => e.id == id && e.pct == pct);
        if (i >= 0) d[i] = (id, pct, d[i].n + 1); else d.Add((id, pct, 1));
        Save(d);
        return true;
    }

    private static nint Widget()
    {
        nint r = *_root; if (r == 0) return 0;
        nint a = *(nint*)(r + 0x10); if (a == 0) return 0;
        nint s = *(nint*)(a + 0x140); if (s == 0) return 0;
        return *(nint*)(s + 0x70);
    }

    // The two item categories the list builder 0x288E54 picks from its kind (r8) argument.
    private static (int, int) Cats(int k)
    {
        return k <= 1 ? (0, 1) : k switch { 2 => (2, 2), 3 => (3, 3), 4 => (4, 4), 5 => (0, 0), 6 => (1, 1), _ => (5, 5) };
    }

    private static int OnBuild(short who, short shop, short kind, ushort* list, int arg, byte mode)
    {
        int n = _tab!.OriginalFunction(who, shop, kind, list, arg, mode);
        if (_off || list != _list || who != -1 || mode != 0 || arg != 0) return n;
        try
        {
            var d = Load();
            if (d.Count == 0) return n;
            int p = 0;
            while (p < MaxWords && _list[p] != 0xFFFF) p++;
            if (p >= MaxWords) return n;
            var (a, b) = Cats(kind);
            var added = new List<string>();
            foreach (var (id, pct, cnt) in d)
            {
                if (p >= MaxWords - 1) break;
                int c = _category!(id);
                if (c != a && c != b) continue;
                _list[p++] = (ushort)(id | (pct >= RareStolenPercent ? MarkRare : MarkDestroyed));
                added.Add($"0x{id:X} x{cnt} at {pct}%");
            }
            _list[p] = 0xFFFF;
            if (added.Count > 0 && BattleLog.On) BattleLog.Write($"repair: list kind {kind}: {added.Count} row(s) added to the Buy list: {string.Join(", ", added)}");
            return n + added.Count;
        }
        catch (Exception e) { Off(e); return n; }
    }

    private static void OnPush(nint widget, nint rowp)
    {
        try
        {
            if (!_off && rowp != 0)
            {
                byte* row = (byte*)rowp;
                int index = *(int*)(row + 8);
                if (index == 0) { _rows.Clear(); if (UiTextProbe.ShopLabels.Count > 0) { UiTextProbe.ShopLabels.Clear(); UiTextProbe.ShopLabelsChanged(); } }
                if (index >= 0 && index < MaxWords && widget == Widget())
                {
                    ushort w = _list[index];
                    int id = w & 0x3FF;
                    if (w != 0xFFFF && (w & (MarkDestroyed | MarkRare)) != 0 && *(int*)row == id)
                    {
                        int pct = (w & MarkRare) != 0 ? RareStolenPercent : DestroyedPercent;
                        int full = *(int*)(row + 0x18), price = Math.Max(1, full * pct / 100);
                        *(int*)(row + 0x18) = price;
                        row[0x21] = 1;
                        _rows[index] = (id, pct);
                        // 2.29.2 (Regabond): "(Repair)" for destroyed gear, "(Recovered)" for rare gear lost on a defeat.
                        string label = $"{Name(id)} ({(pct == DestroyedPercent ? "Repair" : "Recovered")})";
                        int rank = 0; // earlier rows of the same item at the same price (the shop's own row when pct is 100)
                        for (int j = 0; j < index; j++)
                        {
                            ushort wj = _list[j];
                            if (wj == 0xFFFF || (wj & 0x3FF) != id) continue;
                            bool mj = (wj & (MarkDestroyed | MarkRare)) != 0;
                            if (mj ? ((wj & MarkRare) != 0) == (pct != DestroyedPercent) : pct == 100) rank++;
                        }
                        UiTextProbe.ShopLabels.Add((price.ToString(System.Globalization.CultureInfo.InvariantCulture), Name(id), label, rank));
                        UiTextProbe.ShopLabelsChanged();
                        if (BattleLog.On) BattleLog.Write($"repair: row {index}: item 0x{id:X} priced {price} ({pct}% of {full})");
                        // 2.28.3 (Regabond: tell repair rows apart by name, e.g. "(Repair)"): the row carries no text (the list
                        // draws the name from the id), so the shop screen's text nodes are dumped once to find the name's node.
                        if (!_dumped) { _dumped = true; UiTextProbe.RowDumpPrefix = "ListItemEquipAbility"; UiTextProbe.RequestDump("shop Buy list with a repair row (2.28.4: whole row trees)"); }
                    }
                    else _rows.Remove(index);
                }
            }
        }
        catch (Exception e) { Off(e); }
        _push!.OriginalFunction(widget, rowp);
    }

    private static void OnBuy(nint state)
    {
        if (_off || _rows.Count == 0) { _buy!.OriginalFunction(state); return; }
        int bought = 0, id = 0, pct = 0, price = 0;
        try
        {
            int st = *(int*)state;
            nint wd = st == 0x3A || st == 0x40 ? Widget() : 0;
            if (wd != 0)
            {
                int sel = *(int*)(wd + 0xD8);
                nint beg = *(nint*)(wd + 0xB00), end = *(nint*)(wd + 0xB08);
                if (sel >= 0 && sel < (end - beg) / 0x24 && _rows.TryGetValue(sel, out var r) && *(int*)(beg + sel * 0x24) == r.id)
                {
                    (id, pct) = r;
                    price = *(int*)(beg + sel * 0x24 + 0x18);
                    var d = Load();
                    int i = d.FindIndex(e => e.id == id && e.pct == pct);
                    int have = i >= 0 ? d[i].n : 0;
                    int qty = *(int*)(wd + 0xAE0);
                    if (qty > have) *(int*)(wd + 0xAE0) = qty = have;
                    bought = qty;
                    if (i >= 0) { d[i] = (id, pct, have - qty); Save(d); }
                    if (have - qty <= 0) Remove(id, pct);
                }
            }
        }
        catch (Exception e) { Off(e); }
        _buy!.OriginalFunction(state);
        if (bought > 0)
        {
            string msg = $"repair: bought item 0x{id:X} x{bought} at {price} each ({pct}%)";
            if (BattleLog.On) BattleLog.Write(msg); else _log(msg, false);
        }
    }

    // Takes a used-up repair row out of the list words, so the game's rebuild after the buy leaves it out.
    private static void Remove(int id, int pct)
    {
        ushort want = (ushort)(id | (pct >= RareStolenPercent ? MarkRare : MarkDestroyed));
        int p = 0;
        while (p < MaxWords && _list[p] != 0xFFFF && _list[p] != want) p++;
        if (p >= MaxWords || _list[p] == 0xFFFF) return;
        for (; p < MaxWords - 1 && _list[p] != 0xFFFF; p++) _list[p] = _list[p + 1];
    }

    private static void Off(Exception e)
    {
        _off = true;
        _log($"Repair: off for this session ({e.Message}).", true);
        if (BattleLog.On) BattleLog.Write($"repair: off ({e.Message})");
    }
}
