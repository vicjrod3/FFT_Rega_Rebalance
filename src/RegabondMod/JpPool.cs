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
///   learn lists see job JP + pool while they decide what is affordable, and the menus' current-JP number shows it.</item>
/// <item>Safety: the pool turns on only after a check finds slot 22 at 0 for every unit of a loaded save (marker file
///   jp-pool-checked.txt), and never while the Shared JP mod is active.</item>
/// </list>
/// </summary>
internal sealed unsafe class JpPool
{
    public const int PoolPercent = 25;
    private const int PoolSlot = 22, JpCap = 9999;
    private const int BattleJp = 0xF0, BattleTotal = 0x11E, MenuJp = 0xCA, MenuTotal = 0xF8, RecordJp = 0x80;
    private const int RosterCount = 0x36, RosterSize = 0x258;

    [ThreadStatic] public static bool NoSplit; // set by our own AddJp calls (crystal JP)

    [Function(CallingConventions.Microsoft)] public delegate int AddJpFn(int unitIndex, int amount, int team, int slot);
    [Function(CallingConventions.Microsoft)] public delegate void PurchaseFn(int ability, int job);
    [Function(CallingConventions.Microsoft)] public delegate int CostFn(int ability);
    [Function(CallingConventions.Microsoft)] public delegate nint ListFn(nint a, nint b, nint c, nint d, nint e, nint f);
    [Function(CallingConventions.Microsoft)] public delegate int GetJpFn(int listIndex);

    private const string AddJpSig = "48 89 5C 24 08 57 48 83 EC 20 49 63 F9 85 D2 78 42 48 63 D9 48 8D 05 ?? ?? ?? ?? 48 C1 E3 09 48 03 D8 80 7B 01 FF 74 2B F6 43 61 60 75 25";
    private const string PurchaseSig = "48 89 5C 24 08 57 48 83 EC 20 44 0F B7 C1 0F B7 FA 8B D9 E8 ?? ?? ?? ?? 8B CB E8 ?? ?? ?? ?? 0F B7 CF 44 0F B7 C8 E8 ?? ?? ?? ??";
    private const string CostSig = "40 53 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 8B D9 48 85 C0 75 20 48 8B 0D ?? ?? ?? ?? 48 85 C9 74 56";
    private const string List1Sig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 55 41 56 41 57 48 83 EC 30 33 F6 4C 0F BF D1 4D 8B F9 41 8B D8 8D 6E 01 39 6C 24 70";
    private const string List2Sig = "48 89 5C 24 10 48 89 6C 24 18 48 89 4C 24 08 56 57 41 54 41 55 41 57 48 83 EC 30 4C 0F BF E2 48 8D 3D ?? ?? ?? ?? 48 8B D9 41 0F B7 E8 4A 8B 84 E7 50 0F 80 01";
    private const string GetJpSig = "48 83 EC 28 48 63 C1 4C 8D 05 ?? ?? ?? ?? 41 0F B7 8C 40 00 F8 75 03 E8 ?? ?? ?? ?? 48 63 C8 48 0F BF 05 ?? ?? ?? ?? 49 8B 84 C0 50 0F 80 01 0F B7 84 48 CA 00 00 00";
    private const string RosterSig = "32 D2 4C 8D 0D ?? ?? ?? ?? 41 BB 36 00 00 00 88 91 23 01 00 00 4C 8B D1 44 8A C2 41 8B CB 41 80 B9 DF FE FF FF FF";

    private readonly Action<string, bool> _log;
    private readonly string _marker;
    private byte* _battleUnits, _roster;
    private nint* _menuUnits;
    private short* _selected;
    private CostFn? _cost;
    private IHook<AddJpFn>? _addHook; private AddJpFn? _addFn;
    private IHook<PurchaseFn>? _buyHook; private PurchaseFn? _buyFn;
    private IHook<ListFn>? _list1Hook, _list2Hook; private ListFn? _list1Fn, _list2Fn;
    private IHook<GetJpFn>? _getHook; private GetJpFn? _getFn;
    private bool _checked, _on;

    public JpPool(ExeImage exe, IReloadedHooks hooks, nint exeBase, string modDir, bool sharedJpActive, Action<string, bool> log)
    {
        _log = log;
        _marker = Path.Combine(modDir, "jp-pool-checked.txt");
        if (sharedJpActive) { log("JP pool off: the Shared JP mod is active (untick it to use Regabond's split pool).", true); return; }
        nint add = exe.Find(AddJpSig), buy = exe.Find(PurchaseSig), cost = exe.Find(CostSig), l1 = exe.Find(List1Sig),
             l2 = exe.Find(List2Sig), get = exe.Find(GetJpSig), roster = exe.Find(RosterSig);
        if (add == 0 || buy == 0 || cost == 0 || l1 == 0 || l2 == 0 || get == 0 || roster == 0)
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
            _addHook = hooks.CreateHook(_addFn = OnAddJp, (long)add).Activate();
            _buyHook = hooks.CreateHook(_buyFn = OnPurchase, (long)buy).Activate();
            _list1Hook = hooks.CreateHook(_list1Fn = (a, b, c, d, e, f) => WithPool((short)a, () => _list1Hook!.OriginalFunction(a, b, c, d, e, f)), (long)l1).Activate();
            _list2Hook = hooks.CreateHook(_list2Fn = (a, b, c, d, e, f) => WithPool((short)b, () => _list2Hook!.OriginalFunction(a, b, c, d, e, f)), (long)l2).Activate();
            _getHook = hooks.CreateHook(_getFn = OnGetJp, (long)get).Activate();
            log($"JP pool: {PoolPercent}% of battle JP goes to a pool any job can spend (JP slot 22); turns on once a loaded save checks out.", false);
        }
        catch (Exception e) { log($"JP pool off ({e.Message}).", true); }
    }

    /// <summary>The first time a save with units is loaded: slot 22 must be 0 everywhere (or the marker says we
    /// checked before and the pool is ours).</summary>
    private bool Enabled(bool inBattle = false)
    {
        if (_checked) return _on;
        try
        {
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name?.Equals("fftivc.mechanics.sharedjp", StringComparison.OrdinalIgnoreCase) == true))
            {
                _checked = true; _on = false;
                _log("JP pool off: the Shared JP mod is loaded (untick it to use Regabond's split pool).", true);
                return false;
            }
            if (File.Exists(_marker)) { _checked = _on = true; return true; }
            // The check (and the one-time Shared JP migration) runs at the first JP award of a battle: then the
            // roster and the battle units are the only live copies of each unit's JP (no menu units to write back).
            if (!inBattle) return false;
            int units = 0, migrated = 0; var odd = new List<string>();
            for (int i = 0; i < RosterCount; i++)
            {
                byte* r = _roster + i * RosterSize;
                if (r[1] == 0xFF) continue;
                units++;
                string? m = MigrateSharedJp((ushort*)(r + RecordJp), $"roster {i}");
                if (m == "") continue;
                if (m != null) { migrated++; continue; }
                odd.Add($"roster {i}: {*(ushort*)(r + RecordJp + 2 * PoolSlot)}");
            }
            for (int i = 0; i < 21; i++)
            {
                byte* u = _battleUnits + (i << 9);
                if (u[1] == 0xFF || (u[0x1EE] & 0x30) != 0) continue;
                MigrateSharedJp((ushort*)(u + BattleJp), $"battle unit {i} (roster {u[2]})");
            }
            if (units == 0) return false; // no save loaded yet: decide later
            _checked = true;
            if (odd.Count > 0)
            {
                _on = false;
                _log($"JP pool off: JP slot 22 is in use in this save in a way that isn't Shared JP's ({string.Join(", ", odd.Take(6))}). Those units were not changed.", true);
                return false;
            }
            File.WriteAllText(_marker, $"Regabond JP pool: checked {units} units on {DateTime.Now:yyyy-MM-dd HH:mm} ({migrated} moved over from Shared JP). Delete this file to re-run the check.\r\n");
            _on = true;
            _log($"JP pool on: {units} units checked, {migrated} moved over from Shared JP (saved only when you save in game).", false);
            BattleLog.Write($"jp pool: check passed for {units} units, {migrated} migrated from Shared JP");
        }
        catch (Exception e) { _checked = true; _on = false; _log($"JP pool off ({e.Message}).", true); }
        return _on;
    }

    /// <summary>Shared JP's leftovers: its pool in slot 22 and the same number copied into the jobs' JP. Keeps the pool,
    /// zeroes the job copies. Returns "" when slot 22 is 0, a note when migrated, null when slot 22 is used otherwise.</summary>
    private string? MigrateSharedJp(ushort* jp, string who)
    {
        ushort pool = jp[PoolSlot];
        if (pool == 0) return "";
        int same = 0;
        for (int s = 0; s < PoolSlot; s++) if (jp[s] == pool) same++;
        if (same < 10) { _log($"JP pool: {who} has {pool} in slot 22 but only {same} job(s) match it - left alone.", true); return null; }
        var before = new System.Text.StringBuilder();
        for (int s = 0; s < PoolSlot; s++) before.Append(jp[s]).Append(s < PoolSlot - 1 ? "," : "");
        for (int s = 0; s < PoolSlot; s++) if (jp[s] == pool) jp[s] = 0;
        var after = new System.Text.StringBuilder();
        for (int s = 0; s < PoolSlot; s++) after.Append(jp[s]).Append(s < PoolSlot - 1 ? "," : "");
        string note = $"JP pool: {who} moved from Shared JP: pool {pool}; job JP before [{before}] after [{after}]";
        _log(note, false);
        BattleLog.Write(note);
        return note;
    }

    private int OnAddJp(int unitIndex, int amount, int team, int slot)
    {
        if (NoSplit || amount <= 1 || slot == PoolSlot || !Enabled(true))
            return _addHook!.OriginalFunction(unitIndex, amount, team, slot);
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
                if (cost is > 0 and < 0xFFFF && *jp < cost && *pool > 0)
                {
                    int take = Math.Min(cost - *jp, (int)*pool);
                    *pool -= (ushort)take;
                    *jp += (ushort)take;
                    _log($"JP pool: {take} JP from the pool for ability {ability & 0xFFFF} (pool left {*pool}).", false);
                    BattleLog.Write($"jp pool: ability {ability & 0xFFFF} cost {cost}, {take} from the pool, pool left {*pool}");
                }
            }
        }
        catch (Exception e) { _log($"JP pool purchase: {e.Message}", true); }
        _buyHook!.OriginalFunction(ability, job);
    }

    /// <summary>Runs a learn-list builder with the pool added to every job's JP of that menu unit, then puts the
    /// exact values back (the builders only read JP to grey out what can't be afforded).</summary>
    private nint WithPool(short unitIndex, Func<nint> original)
    {
        byte* m = null;
        Span<ushort> added = stackalloc ushort[PoolSlot];
        try
        {
            if (unitIndex is >= 0 and < 64 && Enabled()) m = (byte*)_menuUnits[unitIndex];
            if (m != null)
            {
                int pool = *(ushort*)(m + MenuJp + 2 * PoolSlot);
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

    /// <summary>The menus' current-JP number for a job: job JP + pool (what can be spent on that job).</summary>
    private int OnGetJp(int listIndex)
    {
        int v = _getHook!.OriginalFunction(listIndex);
        try
        {
            byte* m = Enabled() ? SelectedMenuUnit() : null;
            if (m != null) v = Math.Min(JpCap, v + *(ushort*)(m + MenuJp + 2 * PoolSlot));
        }
        catch { }
        return v;
    }
}
