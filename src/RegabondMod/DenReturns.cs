using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Broken and stolen gear comes back (Regabond, 2026-12-21/24; research/poachers_den.md, research/test_run_2_21.md). At
/// battle end the game's roster update (0x2C60E4) copies each party unit back into its roster record; just before it
/// runs, the record still holds the gear the unit went into battle with (+0x0E, 7 words) and the battle unit holds
/// what it has now (+0x1A, same order). A slot that went from an item to empty was broken or stolen (Steal, Rend,
/// Break, monster abilities). Equip Change swaps an item, it never empties a slot, and gear of a fallen unit is left
/// on the unit (FallenHooks returns it), so neither counts.
/// 2.22.0: this game's Poachers' Den has no shop (it only processes and buys carcasses), so a lost item was "found by
/// the poachers" after <see cref="BattlesAway"/> battles. Fallen/den.txt keeps "id battles-left" lines.
/// 2.23.0 (Regabond, 2026-12-26; research/lost_gear_repair.md): stolen and destroyed are told apart. The game's
/// Steal-equipment formula (0x307FCC, formula 38) marks a successful steal in the target's result record
/// ([0x186AF70] +0x12 = 0x10, item at +0x04, slot bit at +0x1B); a real (not forecast) steal from a unit is noted.
/// At battle end:
/// <list type="bullet">
/// <item>destroyed gear goes on the shops' Repair rows at 35% (<see cref="ShopRepair"/>);</item>
/// <item>stolen gear comes straight back on a win (any party unit still standing);</item>
/// <item>stolen gear on a defeat or retreat: rare items (no shop availability, item data +0x0A = 0) go on the Repair
/// rows at 100%; shop items are gone (they can be bought again).</item>
/// </list>
/// Items the Buy list can't show (ids 0x100 and up) keep the 3-battle return.
/// One hook call per battle; nothing per frame.
/// </summary>
internal sealed unsafe class DenReturns
{
    private const string BattleEndSig = "48 89 5C 24 18 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 20 33 F6 4C 8D 3D ?? ?? ?? ?? 89 35 ?? ?? ?? ?? 8B EE 89 74 24 68 41 B9 FF 00 00 00 66 89 35 ?? ?? ?? ?? 4C 8D 25 ?? ?? ?? ?? 44 8D 76 01";
    private const string RosterSig = "32 D2 4C 8D 0D ?? ?? ?? ?? 41 BB 36 00 00 00 88 91 23 01 00 00 4C 8B D1 44 8A C2 41 8B CB 41 80 B9 DF FE FF FF FF";
    private const string UnitsSig = "48 83 EC 48 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 38 BA 14 00 00 00 4C 8B C1 44 8B CA " +
                                    "48 8D 4C 24 20 E8 ?? ?? ?? ?? 0F B6 44 24 20 3C 15 0F 83"; // AxeCleave's area routine
    private const int RosterSize = 0x258, RosterCount = 0x36, REquip = 0x0E, UEquip = 0x1A, Slots = 7, UnitSize = 0x200,
                      Units = 21, UTeam = 0x1EE;
    [Function(CallingConventions.Microsoft)] public delegate nint PassFn(nint a, nint b, nint c, nint d);
    public const int BattlesAway = 3;
    private const string AddItemSig = "B8 FF 03 00 00 41 B8 03 01 00 00 66 23 C8 8D 41 FF 66 41 3B C0 77 1C";
    [Function(CallingConventions.Microsoft)] public delegate int AddItemFn(int item, int delta);
    private static AddItemFn? _addItem;
    private const string StealSig = "48 83 EC 28 E8 ?? ?? ?? ?? 85 C0 74 37 E8 ?? ?? ?? ?? 4C 8B 05 ?? ?? ?? ?? 41 80 38 00 41 C6 40 02 07 0F 85 ?? ?? ?? ?? 83 3D ?? ?? ?? ?? 00 0F 85 ?? ?? ?? ??";
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";
    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(int item);
    private static IHook<VoidFn>? _steal; private static VoidFn? _stealFn; private static ItemDataFn? _itemData;
    private static nint* _result, _target; private static int* _auto;
    private static byte* _unitsS;
    private static readonly List<(int unit, int id)> _stolen = new();
    private static bool _lastStanding; private static int _lastFoes;
    private IHook<PassFn>? _hook; private PassFn? _fn;
    private byte* _roster, _units;
    private static string? _file;
    private static Action<string, bool> _log = (_, _) => { };

    /// <summary>The kept list: (item id, battles left).</summary>
    public static List<(int id, int left)> Pending()
    {
        var d = new List<(int, int)>();
        if (_file == null || !File.Exists(_file)) return d;
        foreach (var line in File.ReadAllLines(_file))
        {
            var p = line.Split(' ');
            if (p.Length >= 2 && int.TryParse(p[0], out int id) && int.TryParse(p[1], out int n)) d.Add((id, n));
        }
        return d;
    }

    private static void Save(List<(int id, int left)> d)
    {
        if (_file == null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllLines(_file, d.Select(e => $"{e.id} {e.left}"));
    }

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, string modDir, Action<string, bool> log, List<object> keep)
    {
        _log = log;
        nint e = exe.Find(BattleEndSig), r = exe.Find(RosterSig), a = exe.Find(UnitsSig);
        if (e == 0 || r == 0 || a == 0) { log("Den returns: battle-end code not found - lost gear isn't tracked.", true); return; }
        var h = new DenReturns
        {
            _roster = (byte*)(r + 9 + exe.Int32At(r + 5)) - 0x122,
            _units = (byte*)(baseAddress + *(int*)(a + 0x46) - 1),
        };
        _file = Path.Combine(modDir, "Fallen", "den.txt");
        if (File.Exists(Path.Combine(modDir, "Tests", "nomasamune.txt"))) GenjiSet = GenjiSet.Where(id => id != Masamune).ToArray();
        if (!File.Exists(Path.Combine(modDir, "Tests", "noribbonaward.txt")))
        {   // Regabond 2027-01-01: the Ribbon is earned at Riovanes Castle Roof (ENTD 433), once per save
            _ribbonKey = RibbonBattle;
            log($"Ribbon award: a win at Riovanes Castle Roof (battle {RibbonBattle}) lists the Ribbon.", false);
        }
        nint ai = exe.Find(AddItemSig);
        if (ai != 0) _addItem = hooks.CreateWrapper<AddItemFn>((long)ai, out _);
        h._hook = hooks.CreateHook<PassFn>(h._fn = h.OnBattleEnd, (long)e).Activate();
        _unitsS = h._units;
        nint st = exe.Find(StealSig), idt = exe.Find(ItemDataSig);
        if (idt != 0) _itemData = hooks.CreateWrapper<ItemDataFn>((long)idt, out _);
        if (st != 0)
        {
            _result = (nint*)(st + 0x12 + 7 + exe.Int32At(st + 0x15));
            _target = _result - 1;                                // [0x186AF68], the target unit, sits just before
            _auto = (int*)(st + 0x28 + 7 + exe.Int32At(st + 0x2A));
            _steal = hooks.CreateHook<VoidFn>(_stealFn = OnSteal, (long)st).Activate();
            keep.Add(_steal);
        }
        else log("Den returns: Steal formula not found - stolen gear counts as destroyed.", true);
        keep.Add(h);
        log($"Lost gear: destroyed -> shop Repair rows, stolen -> back on a win (rare ones to Repair at 100% on a defeat); {Pending().Count} item(s) on the 3-battle return.", false);
    }

    // The Steal-equipment formula: after it, a real steal that worked is noted (target unit, item).
    private static void OnSteal()
    {
        _steal!.OriginalFunction();
        try
        {
            if (*_auto != 0) return;
            byte* r = (byte*)*_result, t = (byte*)*_target;
            if (r == null || t == null || *(ushort*)(r + 0x12) != 0x10 || r[0x1B] == 0xFE) return;
            int id = *(ushort*)(r + 4) & 0x3FF;
            long off = t - _unitsS;
            if (id == 0 || off < 0 || off % UnitSize != 0 || off / UnitSize >= Units) return;
            _stolen.Add(((int)(off / UnitSize), id));
            if (BattleLog.On) BattleLog.Write($"steal: {BattleLog.Unit(t)} loses item 0x{id:X} (slot bit 0x{r[0x1B]:X2})");
        }
        catch (Exception e) { _log($"Den returns: steal note off ({e.Message})", true); }
    }

    /// <summary>True for items no shop sells (Legendary, story gear). Item record +0x0A is the story progress a shop
    /// lists the item from (skeewirt's ItemRecord.shop_progress): stock values 0..15, and 20 ("Unknown20") = never.
    /// Fixed 2026-12-31: this used to test == 0, which matched no rare item. Unknown -> rare.</summary>
    internal static byte* ItemRecord(int id) => _itemData == null || id <= 0 || id >= 0x100 ? null : (byte*)_itemData((ushort)id);

    internal static bool IsRare(int id) => _itemData == null || id >= 0x100 || *(byte*)(_itemData(id) + 0x0A) >= 16;

    private static bool Empty(int item) => item == 0 || item == 0xFE || item == 0xFF || item == 0x3FF;

    /// <summary>Genji set (Regabond 2026-12-31: Legendary, not sold, easier than stealing each piece): when a battle ends
    /// with Elmdor (job 27) on the enemy side wearing the Genji Helm or Armor and beaten (KO, crystal, chest or critical HP),
    /// the four pieces go to the inventory. Only the Limberry Castle Keep fight (ENTD 456) has him in that gear, and a
    /// story battle is won once per playthrough (reloading a save also reloads the inventory), so it is once per save.
    /// Leaving the battle through the menu leaves him standing: no award. Safeguard (ENTD) keeps the set from being stolen.
    /// The set is listed on the victory screen through <see cref="ExtraSpoils"/>; only when that hook is missing does the
    /// battle-end fallback below put it straight into the inventory.</summary>
    public static void GenjiSpoils(nint units, Func<int, bool> tryAdd)
    {
        if (!ElmdorBeaten((byte*)units)) return;
        foreach (int id in GenjiSet) if (tryAdd(id)) _genjiListed.Add(id);
    }
    private static readonly List<int> _genjiListed = new();

    /// <summary>Ribbon (Regabond 2027-01-01: earned, no longer sold; "Riovanes Castle Roof (Ch3)"): a win in that story
    /// battle (the assassins' rooftop fight, ENTD 433) lists the Ribbon on the victory page. A story battle is won once per
    /// save (a loss there is a game over), so it's once per save. If no victory page listed it, the battle-end hook gives
    /// it directly. Poaching still gives it too. Tests\noribbonaward.txt turns it off.</summary>
    public static void RibbonSpoils(nint units, Func<int, bool> tryAdd)
    {
        if (_ribbonKey < 0 || KeyBase == 0 || *(int*)(KeyBase + 0x1856930) != _ribbonKey) return;
        if (!tryAdd(Ribbon)) return;
        _ribbonListed = true;
        if (BattleLog.On) BattleLog.Write($"Ribbon award: battle {_ribbonKey} won - Ribbon on the victory list.");
    }
    private static bool _ribbonListed;
    /// <summary>The battle key at the last battle load (Missions.Apply).</summary>
    public static int LoadedKey = -1;

    private static void RibbonAward()
    {
        bool listed = _ribbonListed; _ribbonListed = false;
        int key = LoadedKey; LoadedKey = -1;                          // this hook runs from the next scene's init
        if (_ribbonKey < 0 || key != _ribbonKey || listed || _addItem == null) return;
        _addItem(Ribbon, 1);
        if (BattleLog.On) BattleLog.Write($"Ribbon award: battle {_ribbonKey} over - Ribbon given directly (no victory list).");
    }
    private static int _ribbonKey = -1;
    private const int Ribbon = 171, RibbonBattle = 433;
    internal static nint KeyBase;                                 // battle key at +0x1856930 (as DynamicLoot)

    /// <summary>Victory list: gear stolen from party units this battle (Regabond 2026-12-31). Listed items are noted so the
    /// battle-end hook doesn't give them again; the rest keep the old path there.</summary>
    public static void StolenSpoils(nint units, Func<int, bool> tryAdd)
    {
        foreach (var (unit, id) in _stolen)
        {
            byte* u = (byte*)units + unit * UnitSize;
            if (u[1] == 0xFF || (u[UTeam] & 0x30) != 0) continue;   // only the party's losses
            if (tryAdd(id)) _stolenListed.Add((unit, id));
        }
    }
    private static readonly List<(int unit, int id)> _stolenListed = new();

    private static bool ElmdorBeaten(byte* units)
    {
        for (int k = 0; k < Units; k++)
        {
            byte* u = units + k * UnitSize;
            if (u[1] == 0xFF || u[3] != ElmdorJob || (u[UTeam] & 0x30) == 0) continue;
            bool genji = false;
            for (int s = 0; s < Slots; s++) { int id = *(ushort*)(u + UEquip + s * 2) & 0x3FF; if (id == 155 || id == 183) genji = true; }
            if (!genji) continue;
            int hp = *(ushort*)(u + 0x30), max = *(ushort*)(u + 0x32);
            return (u[0x61] & 0x60) != 0 || (u[0x62] & 0x01) != 0 || hp * 5 <= max;
        }
        return false;
    }

    private static void GenjiAward(byte* units)
    {
        var listed = new List<int>(_genjiListed); _genjiListed.Clear();
        if (!ElmdorBeaten(units) || _addItem == null) return;
        var given = GenjiSet.Where(id => !listed.Remove(id)).ToList();
        foreach (int id in given) _addItem(id, 1);
        if (BattleLog.On)
            BattleLog.Write(given.Count == 0 ? "Genji set: Elmdor beaten - all pieces (and the Masamune unless switched off) were on the victory list."
                : $"Genji set: Elmdor beaten - {given.Count} piece(s) given directly ({(ExtraSpoils.On ? "victory list full or not shown" : "victory-list hook missing")}).");
    }

    private const byte ElmdorJob = 27;
    // The Genji set, plus his Masamune (46; Regabond 2026-12-31: Safeguard keeps it from being stolen and no other source
    // can be reached, so it comes with the set). Tests\nomasamune.txt leaves the Masamune out.
    private static int[] GenjiSet = { 140, 155, 183, 216, Masamune };
    private const int Masamune = 46;

    private nint OnBattleEnd(nint a, nint b, nint c, nint d)
    {
        try { GenjiAward(_units); } catch (Exception e) { _log($"Genji award: {e.Message}", true); }
        try { RibbonAward(); } catch (Exception e) { _log($"Ribbon award: {e.Message}", true); }
        try { Missions.BattleEnd(); } catch (Exception e) { _log($"mission bonus: {e.Message}", true); }
        try
        {
            var lost = new List<(int unit, int id)>();
            bool standing = false; int foes = 0;
            for (int k = 0; k < Units; k++)
            {
                byte* u = _units + k * UnitSize;
                if (u[1] != 0xFF && (u[UTeam] & 0x30) != 0 && (u[0x61] & 0x60) == 0 && (u[0x62] & 0x01) == 0) foes++;
                if (u[1] == 0xFF || (u[UTeam] & 0x30) != 0) continue;
                if ((u[0x61] & 0x60) == 0 && (u[0x62] & 0x01) == 0) standing = true;   // not KO / crystal / chest
                int slot = u[2];
                if (slot >= RosterCount) continue;
                byte* rec = _roster + slot * RosterSize;
                if (rec[0] != u[0]) continue;                     // not this unit's record
                for (int s = 0; s < Slots; s++)
                {
                    int was = *(ushort*)(rec + REquip + s * 2) & 0x3FF, now = *(ushort*)(u + UEquip + s * 2) & 0x3FF;
                    if (!Empty(was) && Empty(now)) lost.Add((k, was));
                }
            }
            var p = Pending();
            var back = new List<int>();
            for (int i = p.Count - 1; i >= 0; i--)
            {
                var (id, left) = p[i];
                if (left > 1 || id > 0x104 || _addItem == null) { if (left > 1) p[i] = (id, left - 1); continue; }
                _addItem(id, 1); back.Add(id); p.RemoveAt(i);
            }
            var parts = new List<string>();
            bool changed = back.Count > 0;
            foreach (var (k, id) in lost)
            {
                int si = _stolen.FindIndex(x => x.unit == k && x.id == id);
                bool stolen = si >= 0;
                if (stolen) _stolen.RemoveAt(si);
                string what;
                if (!stolen)
                {
                    if (ShopRepair.Add(id, ShopRepair.DestroyedPercent)) what = $"destroyed 0x{id:X} -> Repair at {ShopRepair.DestroyedPercent}%";
                    else { p.Add((id, BattlesAway)); changed = true; what = $"destroyed 0x{id:X} -> back in {BattlesAway} battles"; }
                }
                else if (standing && _stolenListed.Remove((k, id)))
                    what = $"stolen 0x{id:X} -> recovered on the victory list";
                else if (standing)
                {
                    if (id <= 0x104 && _addItem != null) { _addItem(id, 1); what = $"stolen 0x{id:X} -> recovered (battle won; given directly: {(ExtraSpoils.On ? "victory list full or not shown" : "victory-list hook missing")})"; }
                    else { p.Add((id, BattlesAway)); changed = true; what = $"stolen 0x{id:X} -> back in {BattlesAway} battles"; }
                }
                else
                {
                    bool rare = _itemData != null && id < 0x100 && IsRare(id);
                    if (rare && ShopRepair.Add(id, ShopRepair.RareStolenPercent)) what = $"stolen 0x{id:X} (rare) -> Repair at {ShopRepair.RareStolenPercent}% (battle lost)";
                    else what = $"stolen 0x{id:X} -> gone (battle lost; a shop item, buy it again)";
                }
                parts.Add($"unit {k}: {what}");
            }
            _stolen.Clear();
            _stolenListed.Clear();
            if (changed) Save(p);
            if (lost.Count > 0 || back.Count > 0)
            {
                string msg = "Lost gear: " + (parts.Count > 0 ? string.Join("; ", parts) + ". " : "") +
                             (back.Count > 0 ? $"Back after {BattlesAway} battles: {string.Join(", ", back.Select(x => $"0x{x:X}"))}." : "");
                if (BattleLog.On) BattleLog.Write(msg); else _log(msg, false);
            }
            _lastStanding = standing; _lastFoes = foes;
        }
        catch (Exception e) { _log($"Den returns: {e.Message}", true); }
        nint rv = _hook!.OriginalFunction(a, b, c, d);
        // 2.23.0 retreat probe (Regabond: a retreat counts as a loss for stolen items). Logged once per battle end.
        try
        {
            if (BattleLog.On)
            {
                var now = GilLog.ReadVars(); var was = GilLog.StartVars;
                var diff = new List<string>();
                if (now != null && was != null) for (int i = 0; i < now.Length; i++) if (now[i] != was[i] && i != 0x2C) diff.Add($"0x{i:X}:{was[i]}->{now[i]}");
                BattleLog.Write($"battle end probe: roster update returned {(long)rv}; party standing {_lastStanding}; foes standing {_lastFoes}; " +
                                $"game vars changed since the first JP ({diff.Count}): {string.Join(" ", diff.Take(40))}");
            }
        }
        catch (Exception e) { BattleLog.Write($"battle end probe: off ({e.Message})"); }
        return rv;
    }
}
