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
/// 2.22.0: this game's Poachers' Den has no shop (it only processes and buys carcasses), so a lost item is "found by
/// the poachers" instead: it goes back to the inventory (the game's AddItem) after <see cref="BattlesAway"/> more
/// battles. Fallen/den.txt keeps "id battles-left" lines across sessions. Items outside the bag (WotL ids above
/// 0x104) stay listed. A Process Carcasses entry for lost gear is the later plan once the carcass list is read.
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
        nint ai = exe.Find(AddItemSig);
        if (ai != 0) _addItem = hooks.CreateWrapper<AddItemFn>((long)ai, out _);
        h._hook = hooks.CreateHook<PassFn>(h._fn = h.OnBattleEnd, (long)e).Activate();
        keep.Add(h);
        log($"Den returns: broken and stolen gear is kept for the Poachers' Den and comes back {BattlesAway} battles later ({Pending().Count} item(s) on the way).", false);
    }

    private static bool Empty(int item) => item == 0 || item == 0xFE || item == 0xFF || item == 0x3FF;

    private nint OnBattleEnd(nint a, nint b, nint c, nint d)
    {
        try
        {
            var lost = new List<int>();
            for (int k = 0; k < Units; k++)
            {
                byte* u = _units + k * UnitSize;
                if (u[1] == 0xFF || (u[UTeam] & 0x30) != 0) continue;
                int slot = u[2];
                if (slot >= RosterCount) continue;
                byte* rec = _roster + slot * RosterSize;
                if (rec[0] != u[0]) continue;                     // not this unit's record
                for (int s = 0; s < Slots; s++)
                {
                    int was = *(ushort*)(rec + REquip + s * 2) & 0x3FF, now = *(ushort*)(u + UEquip + s * 2) & 0x3FF;
                    if (!Empty(was) && Empty(now)) lost.Add(was);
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
            foreach (int id in lost) p.Add((id, BattlesAway));
            if (lost.Count > 0 || back.Count > 0)
            {
                Save(p);
                string msg = (lost.Count > 0 ? $"Den returns: {lost.Count} broken or stolen item(s) lost, back in {BattlesAway} battles: {string.Join(", ", lost)}. " : "Den returns: ") +
                             (back.Count > 0 ? $"The poachers found {back.Count} item(s), back in the inventory: {string.Join(", ", back)}." : "");
                _log(msg, false);
                if (BattleLog.On) BattleLog.Write(msg);
            }
        }
        catch (Exception e) { _log($"Den returns: {e.Message}", true); }
        return _hook!.OriginalFunction(a, b, c, d);
    }
}
