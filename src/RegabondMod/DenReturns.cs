using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Broken and stolen gear for the Poachers' Den (Regabond, 2026-12-21/24; research/poachers_den.md), step 1: noticing
/// what was lost. At battle end the game's roster update (0x2C60E4) copies each party unit back into its roster
/// record; just before it runs, the record still holds the gear the unit went into battle with (+0x0E, 7 words) and
/// the battle unit holds what it has now (+0x1A, same order). A slot that went from an item to empty was broken or
/// stolen (Steal, Rend, Break, monster abilities). Equip Change swaps an item, it never empties a slot, and gear of a
/// fallen unit is left on the unit (FallenHooks returns it), so neither counts.
/// Each lost item is added to Fallen/den.txt ("id count" lines, kept across sessions). Step 2 puts them into the
/// Den's stock once that array is found (Tests\denprobe.txt logs it on the next run); until then the list is only
/// kept and logged. One hook call per battle; nothing per frame.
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
    private IHook<PassFn>? _hook; private PassFn? _fn;
    private byte* _roster, _units;
    private static string? _file;
    private static Action<string, bool> _log = (_, _) => { };

    /// <summary>The kept list: item id -> count.</summary>
    public static Dictionary<int, int> Pending()
    {
        var d = new Dictionary<int, int>();
        if (_file == null || !File.Exists(_file)) return d;
        foreach (var line in File.ReadAllLines(_file))
        {
            var p = line.Split(' ');
            if (p.Length >= 2 && int.TryParse(p[0], out int id) && int.TryParse(p[1], out int n) && n > 0) d[id] = n;
        }
        return d;
    }

    private static void Save(Dictionary<int, int> d)
    {
        if (_file == null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllLines(_file, d.Where(kv => kv.Value > 0).OrderBy(kv => kv.Key).Select(kv => $"{kv.Key} {kv.Value}"));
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
        h._hook = hooks.CreateHook<PassFn>(h._fn = h.OnBattleEnd, (long)e).Activate();
        keep.Add(h);
        log($"Den returns: broken and stolen gear is kept for the Poachers' Den ({Pending().Values.Sum()} item(s) kept so far).", false);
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
            if (lost.Count > 0)
            {
                var p = Pending();
                foreach (int id in lost) p[id] = Math.Min(99, p.GetValueOrDefault(id) + 1);
                Save(p);
                string msg = $"Den returns: {lost.Count} broken or stolen item(s) kept for the Poachers' Den: {string.Join(", ", lost)}";
                _log(msg, false);
                if (BattleLog.On) BattleLog.Write(msg);
            }
        }
        catch (Exception e) { _log($"Den returns: {e.Message}", true); }
        return _hook!.OriginalFunction(a, b, c, d);
    }
}
