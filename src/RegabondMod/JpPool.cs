using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Split JP pool (Regabond, 2026-12-21: "True split pool"). Notes in research/jp_pool.md.
/// <list type="bullet">
/// <item>Earning: battle JP (the actor's, the allies' spillover, JP-granting effects) goes <see cref="PoolPercent"/>% to
///   the unit's pool and the rest to the job, through the game's AddJp. Crystal JP is not split.</item>
/// <item>Storage: the pool is JP slot 22, which the game never maps a job to. It is part of the roster record, so it
///   saves, loads and moves with the unit.</item>
/// <item>Spending: when an ability is bought and the job's JP is short, the difference comes out of the pool. The
///   learn lists see job JP + pool while they decide what is affordable; the JP numbers on screen stay the job's own.</item>
/// <item>Safety: checked on every use, so each loaded save is judged on its own. Off while Shared JP is loaded or the
///   save holds Shared JP's leftovers (its pool in slot 22 copied into the jobs' JP).</item>
/// </list>
/// </summary>
internal sealed unsafe class JpPool
{
    public const int PoolPercent = 25;
    private const int PoolSlot = 22, JpCap = 9999;
    private const int BattleJp = 0xF0, BattleTotal = 0x11E, MenuJp = 0xCA, MenuTotal = 0xF8, RecordJp = 0x80;
    private const int RosterCount = 0x36, RosterSize = 0x258;

    /// <summary>The pool's state at its last check (Missions' R8 gives GJP only when it's on).</summary>
    public static bool LastOn;
    [ThreadStatic] public static bool NoSplit; // set by our own AddJp calls (crystal JP)

    [Function(CallingConventions.Microsoft)] public delegate int AddJpFn(int unitIndex, int amount, int team, int slot);
    [Function(CallingConventions.Microsoft)] public delegate void PurchaseFn(int ability, int job);
    [Function(CallingConventions.Microsoft)] public delegate int CostFn(int ability);
    [Function(CallingConventions.Microsoft)] public delegate nint ListFn(nint a, nint b, nint c, nint d, nint e, nint f);

    private const string AddJpSig = "48 89 5C 24 08 57 48 83 EC 20 49 63 F9 85 D2 78 42 48 63 D9 48 8D 05 ?? ?? ?? ?? 48 C1 E3 09 48 03 D8 80 7B 01 FF 74 2B F6 43 61 60 75 25";
    // Learn screen's JP number (a UI callback: the selected unit's JP in the job being learned). Shows job JP + pool there,
    // so the job grid (raw job JP) and the learn screen (what can be spent) differ by the pool.
    private const string LearnJpSig = "48 0F BF 05 ?? ?? ?? ?? 48 8D 15 ?? ?? ?? ?? 48 0F BF 0D ?? ?? ?? ?? 48 8B 04 C2 0F B7 84 48 CA 00 00 00 C3";
    [Function(CallingConventions.Microsoft)] public delegate int LearnJpFn();
    private IHook<LearnJpFn>? _learnHook; private LearnJpFn? _learnFn;
    // Job grid's JP number (a UI callback, per tile). Hooked as a pass-through only, to time the UI text probe (2.8.5).
    private const string GridJpSig = "48 83 EC 28 48 63 C1 4C 8D 05 ?? ?? ?? ?? 41 0F B7 8C 40 00 F8 75 03 E8 ?? ?? ?? ?? 48 63 C8 48 0F BF 05 ?? ?? ?? ?? 49 8B 84 C0 50 0F 80 01 0F B7 84 48 CA 00 00 00";
    [Function(CallingConventions.Microsoft)] public delegate int GridJpFn(int listIndex);
    private IHook<GridJpFn>? _gridHook; private GridJpFn? _gridFn;
    // The learn screen's ability rows (new UI): RowFn(row, list, index, flag) fills a row with the ability's cost (+0x9C)
    // and the selected unit's JP in that job (+0xA0), which decide whether it can be bought. Run with GJP added (2.8.13).
    private const string RowSig = "48 89 5C 24 10 48 89 74 24 18 55 57 41 55 41 56 41 57 48 8D 6C 24 E0 48 81 EC 20 01 00 00 41 8B D8 4C 8B F2 48 8B F1 33 D2 41";
    [Function(CallingConventions.Microsoft)] public delegate nint RowFn(nint row, nint list, nint index, nint flag);
    private IHook<RowFn>? _rowHook; private RowFn? _rowFn;
    private const string PurchaseSig = "48 89 5C 24 08 57 48 83 EC 20 44 0F B7 C1 0F B7 FA 8B D9 E8 ?? ?? ?? ?? 8B CB E8 ?? ?? ?? ?? 0F B7 CF 44 0F B7 C8 E8 ?? ?? ?? ??";
    private const string CostSig = "40 53 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 8B D9 48 85 C0 75 20 48 8B 0D ?? ?? ?? ?? 48 85 C9 74 56";
    private const string List1Sig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 55 41 56 41 57 48 83 EC 30 33 F6 4C 0F BF D1 4D 8B F9 41 8B D8 8D 6E 01 39 6C 24 70";
    private const string List2Sig = "48 89 5C 24 10 48 89 6C 24 18 48 89 4C 24 08 56 57 41 54 41 55 41 57 48 83 EC 30 4C 0F BF E2 48 8D 3D ?? ?? ?? ?? 48 8B D9 41 0F B7 E8 4A 8B 84 E7 50 0F 80 01";
    private const string RosterSig = "32 D2 4C 8D 0D ?? ?? ?? ?? 41 BB 36 00 00 00 88 91 23 01 00 00 4C 8B D1 44 8A C2 41 8B CB 41 80 B9 DF FE FF FF FF";

    /// <summary>Tests\skip.txt names; JpPool.Add, .Buy, .List1, .List2 and .Row leave out one hook each.</summary>
    internal static ISet<string> Skip = new HashSet<string>();
    private static bool On(string hook) => !Skip.Contains("JpPool." + hook);
    private readonly Action<string, bool> _log;
    private byte* _battleUnits, _roster;
    private nint* _menuUnits;
    private short* _selected;
    private CostFn? _cost;
    private IHook<AddJpFn>? _addHook; private AddJpFn? _addFn;
    private IHook<PurchaseFn>? _buyHook; private PurchaseFn? _buyFn;
    private IHook<ListFn>? _list1Hook, _list2Hook; private ListFn? _list1Fn, _list2Fn;
    private bool? _state;
    private (short, int) _lastList = (-1, -1);
    private bool? _sharedJpLoaded;
    private DateTime _lastAward;

    public JpPool(ExeImage exe, IReloadedHooks hooks, nint exeBase, string modDir, bool sharedJpActive, Action<string, bool> log)
    {
        _log = log;
        if (sharedJpActive) { log("JP pool off: the Shared JP mod is active (untick it to use Regabond's split pool).", true); return; }
        nint add = exe.Find(AddJpSig), buy = exe.Find(PurchaseSig), cost = exe.Find(CostSig), l1 = exe.Find(List1Sig),
             l2 = exe.Find(List2Sig), roster = exe.Find(RosterSig);
        if (add == 0 || buy == 0 || cost == 0 || l1 == 0 || l2 == 0 || roster == 0)
        { log("JP pool off: some JP routines were not found.", true); return; }
        try
        {
            if (exe.ByteAt(buy + 0x2B) != 0x48 || exe.ByteAt(buy + 0x2E) != 0x0D || exe.ByteAt(buy + 0x33) != 0x48 || exe.ByteAt(buy + 0x35) != 0x15)
                throw new InvalidOperationException("the purchase routine is not as expected");
            _battleUnits = (byte*)(add + 0x1B + exe.Int32At(add + 0x17));
            _selected = (short*)(buy + 0x33 + exe.Int32At(buy + 0x2F));
            _menuUnits = (nint*)(buy + 0x3A + exe.Int32At(buy + 0x36));
            _roster = (byte*)(roster + 9 + exe.Int32At(roster + 5)) - 0x122;
            _cost = hooks.CreateWrapper<CostFn>((long)cost, out _);
            if (On("Add")) _addHook = hooks.CreateHook(_addFn = OnAddJp, (long)add).Activate();
            if (On("Buy")) _buyHook = hooks.CreateHook(_buyFn = OnPurchase, (long)buy).Activate();
            if (On("List1")) _list1Hook = hooks.CreateHook(_list1Fn = (a, b, c, d, e, f) => WithPool((short)a, () => _list1Hook!.OriginalFunction(a, b, c, d, e, f)), (long)l1).Activate();
            if (On("List2")) _list2Hook = hooks.CreateHook(_list2Fn = (a, b, c, d, e, f) => WithPool((short)b, () => _list2Hook!.OriginalFunction(a, b, c, d, e, f)), (long)l2).Activate();
            nint rowFn = exe.Find(RowSig);
            if (rowFn != 0 && On("Row")) _rowHook = hooks.CreateHook(_rowFn = (a, b, c, d) => WithPool(*_selected, () => _rowHook!.OriginalFunction(a, b, c, d), log: false), (long)rowFn).Activate();
            else log("GJP: the learn screen's ability rows weren't found; GJP can't be spent there.", true);
            UiTextProbe.SelectedPool = () => { byte* m = Enabled() ? SelectedMenuUnit() : null; return m == null ? -1 : *(ushort*)(m + MenuJp + 2 * PoolSlot); };
            // 2.8.4/2.8.5 hooked two JP callbacks (0x2B8FA8 job grid, 0x2B9384 learn screen); the 2.8.5 test showed the
            // menus never call them (classic UI only?), so they're gone. The UI text probe is timed by the learn lists
            // and the purchase instead.
            // The job grid's JP numbers stay the job's own JP (Regabond, 2026-12-21: the pool must be seen apart from it);
            // only the learn lists count job JP + pool when they decide what can be bought.
            log($"GJP: {PoolPercent}% of battle JP goes to a pool any job can spend (JP slot 22); turns on once a loaded save checks out.", false);
        }
        catch (Exception e) { log($"GJP off ({e.Message}).", true); }
    }

    /// <summary>Checked on every use, so each loaded save is judged on its own: the pool is on unless the save
    /// carries Shared JP's data (its pool in slot 22 and the same number copied into the jobs' JP), or Shared JP is
    /// loaded. Nothing is changed either way; the log notes each change of state.</summary>
    private bool Enabled()
    {
        bool on; string why;
        try
        {
            if (_sharedJpLoaded ??= AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name?.Equals("fftivc.mechanics.sharedjp", StringComparison.OrdinalIgnoreCase) == true))
            { on = false; why = "the Shared JP mod is loaded (untick it to use Regabond's split pool)"; }
            else
            {
                int units = 0; var dirty = new List<string>();
                for (int i = 0; i < RosterCount; i++)
                {
                    byte* r = _roster + i * RosterSize;
                    if (r[1] == 0xFF) continue;
                    units++;
                    ushort* jp = (ushort*)(r + RecordJp);
                    ushort pool = jp[PoolSlot];
                    if (pool == 0) continue;
                    int same = 0;
                    for (int s = 0; s < PoolSlot; s++) if (jp[s] == pool) same++;
                    if (same >= 10) dirty.Add($"roster {i}: {pool}");
                }
                if (units == 0) return false; // no save loaded
                on = dirty.Count == 0;
                why = on ? $"{units} units, no Shared JP data" : $"this save has Shared JP data ({string.Join(", ", dirty.Take(6))}); nothing was changed";
            }
        }
        catch (Exception e) { on = false; why = e.Message; }
        if (on != _state)
        {
            _log($"JP pool {(on ? "on" : "off")}: {why}.", !on);
            BattleLog.Write($"jp pool {(on ? "on" : "off")}: {why}");
            if (on) LogPools("pools");
        }
        _state = on; LastOn = on;
        return on;
    }

    /// <summary>One line per roster unit with a pool (battle log).</summary>
    private void LogPools(string title)
    {
        var parts = new List<string>();
        for (int i = 0; i < RosterCount; i++)
        {
            byte* r = _roster + i * RosterSize;
            if (r[1] == 0xFF) continue;
            ushort pool = *(ushort*)(r + RecordJp + 2 * PoolSlot);
            if (pool > 0) parts.Add($"roster {i} ({BattleLogName(r)}): {pool}");
        }
        BattleLog.Write($"{title}: " + (parts.Count == 0 ? "all 0" : string.Join("; ", parts)));
    }

    private static string BattleLogName(byte* record) => $"Lv{record[0x1D]} job {record[2]}";

    private int OnAddJp(int unitIndex, int amount, int team, int slot)
    {
        if (NoSplit || amount <= 1 || slot == PoolSlot || !Enabled())
            return _addHook!.OriginalFunction(unitIndex, amount, team, slot);
        if (DateTime.Now - _lastAward > TimeSpan.FromMinutes(2)) { LogPools("pools before this battle's first JP"); if (BattleLog.On) { int g = GilLog.Current; GilLog.MarkStart(g); BattleLog.Write($"gil: total {g} at this battle's first JP"); } }
        _lastAward = DateTime.Now;
        int pool = amount * PoolPercent / 100;
        int r = _addHook!.OriginalFunction(unitIndex, amount - pool, team, slot);
        if (r == -1 || pool <= 0) return r;
        try
        {
            byte* u = _battleUnits + (unitIndex << 9);
            ushort* cur = (ushort*)(u + BattleJp + 2 * PoolSlot), tot = (ushort*)(u + BattleTotal + 2 * PoolSlot);
            *cur = (ushort)Math.Min(JpCap, *cur + pool);
            *tot = (ushort)Math.Min(JpCap, *tot + pool);
            if (BattleLog.On) BattleLog.Write($"jp: unit {unitIndex} slot {slot} +{amount - pool}, pool +{pool} (pool {*cur})");
        }
        catch { }
        return r;
    }

    private static int SlotOf(int job) => job is >= 0x4A and <= 0x5D ? job - 0x4A : job is 0xA0 or 0xA1 ? job - 0x8C : 0;

    private byte* SelectedMenuUnit()
    {
        short sel = *_selected;
        return sel is >= 0 and < 64 ? (byte*)_menuUnits[sel] : null;
    }

    private int OnLearnJp()
    {
        int v = _learnHook!.OriginalFunction();
        try
        {
            byte* m = Enabled() ? SelectedMenuUnit() : null;
            if (m != null) v = Math.Min(JpCap, v + *(ushort*)(m + MenuJp + 2 * PoolSlot));
        }
        catch { }
        return v;
    }

    private void OnPurchase(int ability, int job)
    {
        try
        {
            byte* m = Enabled() ? SelectedMenuUnit() : null;
            int slot = SlotOf(job & 0xFFFF);
            if (m != null && slot != PoolSlot)
            {
                ushort* jp = (ushort*)(m + MenuJp + 2 * slot), pool = (ushort*)(m + MenuJp + 2 * PoolSlot);
                int cost = _cost!(ability & 0xFFFF);
                UiTextProbe.Request("purchase");
                BattleLog.Write($"jp buy: ability {ability & 0xFFFF} job {job & 0xFFFF} (slot {slot}) cost {cost}, job JP {*jp}, pool {*pool}");
                if (cost is > 0 and < 0xFFFF && *jp < cost && *pool > 0)
                {
                    int take = Math.Min(cost - *jp, (int)*pool);
                    *pool -= (ushort)take;
                    *jp += (ushort)take;
                    _log($"GJP: {take} JP from the pool for ability {ability & 0xFFFF} (GJP left {*pool}).", false);
                    BattleLog.Write($"gjp: ability {ability & 0xFFFF} cost {cost}, {take} from GJP, GJP left {*pool}");
                }
            }
        }
        catch (Exception e) { _log($"JP pool purchase: {e.Message}", true); }
        _buyHook!.OriginalFunction(ability, job);
    }

    /// <summary>Runs a learn-list builder with the pool added to every job's JP of that menu unit, then puts the
    /// exact values back (the builders only read JP to grey out what can't be afforded).</summary>
    private nint WithPool(short unitIndex, Func<nint> original, bool log = true)
    {
        byte* m = null;
        Span<ushort> added = stackalloc ushort[PoolSlot];
        try
        {
            if (unitIndex is >= 0 and < 64 && Enabled()) m = (byte*)_menuUnits[unitIndex];
            if (m != null)
            {
                int pool = *(ushort*)(m + MenuJp + 2 * PoolSlot);
                if (log) UiTextProbe.Request("learn list"); // finds the help line 0.4 s later, on a frame tick
                if (log && (unitIndex, pool) != _lastList)
                {
                    _lastList = (unitIndex, pool);
                    BattleLog.Write($"jp learn list: menu unit {unitIndex}, pool {pool}");
                }
                if (pool <= 0) m = null;
                else
                    for (int s = 0; s < PoolSlot; s++)
                    {
                        ushort* jp = (ushort*)(m + MenuJp + 2 * s);
                        added[s] = (ushort)Math.Max(0, Math.Min(JpCap, *jp + pool) - *jp);
                        *jp += added[s];
                    }
            }
        }
        catch { m = null; }
        try { return original(); }
        finally
        {
            if (m != null)
                for (int s = 0; s < PoolSlot; s++) *(ushort*)(m + MenuJp + 2 * s) -= added[s];
        }
    }
}
