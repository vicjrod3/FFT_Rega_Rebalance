using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Evasion from any equipped item (Regabond, 2026-12-21: armor and helms can't grant evasion in the tables).
/// The game gathers the defender's evasion into one-byte slots before each hit roll (research/evasion_code.md):
/// class, accessory, right hand, left hand. Physical evasion is gathered by 0x3055F0, magical by 0x306D70; both then
/// call 0x305700. This adds the item bonuses from ItemEvasion.txt (per item id: physical, magical) to the accessory
/// slot, so they follow the mantle's rules (facing, statuses that remove evasion). The slot is capped at
/// <see cref="Cap"/>.
/// </summary>
internal sealed unsafe class EvasionHooks
{
    public const int Cap = 80;
    private const string PhysSig = "40 53 48 83 EC 20 4C 8B 1D ?? ?? ?? ?? 33 DB 41 F6 83 97 00 00 00 40 74 10 49 8B CB E8 ?? ?? ?? ?? 85 C0 8D 4B 01 0F 44 D9";
    private const string MagicSig = "40 53 48 83 EC 20 4C 8B 1D ?? ?? ?? ?? 33 DB C6 05 ?? ?? ?? ?? 64 89 1D ?? ?? ?? ?? 41 F6 43 06 20 75 69 41 0F B7 4B 1E";
    private const string AfterSig = "48 83 EC 28 4C 8B 15 ?? ?? ?? ?? 49 8B CA E8 ?? ?? ?? ?? 85 C0 75 20 41 F6 82 97 00 00 00 10 74 16 48 8B 05";

    // The unit's stored evasion values (what the status and equip menus show): +0x48 accessory physical, +0x4C accessory
    // magical. Filled from the equipment by this routine whenever the unit's stats are recomputed.
    private const string StoredSig = "40 53 48 83 EC 20 33 DB 4C 8B D9 48 89 59 44 66 89 59 4C 88 59 4E 80 79 03 A1 75 11 8A 81 EE 00 00 00 24 0F 3C 08 B8 A4 00 00 00 73 04 0F B6 41 03";
    [Function(CallingConventions.Microsoft)] public delegate void UnitFn(byte* unit);
    private IHook<UnitFn>? _storedHook;
    private UnitFn? _storedFn;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate int IntFn();

    private readonly Dictionary<ushort, (int phys, int magic)> _bonus;
    private readonly ExeImage _exe;
    private IHook<VoidFn>? _physHook, _afterHook;
    private IHook<IntFn>? _magicHook;
    private VoidFn? _physFn, _afterFn;
    private IntFn? _magicFn;
    private nint _defender, _attacker, _accEv;
    private bool _magic;
    private Action<string, bool> _log = (_, _) => { };
    private int _logged, _calls;
    private const int LogLimit = 8; // the first few rolls, so a test log shows the hook at work

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, string table, Action<string, bool> log, List<object> keep)
    {
        var bonus = Load(table, log);
        InitRanged(exe, log);
        if (File.Exists(Path.Combine(Path.GetDirectoryName(table)!, "Tests", "nop4.txt"))) P4On = false;
        LoadJobs(Path.Combine(Path.GetDirectoryName(table)!, "JobMagickEvasion.txt"), log);
        nint p = exe.Find(PhysSig), m = exe.Find(MagicSig), a = exe.Find(AfterSig);
        if (p == 0 || m == 0 || a == 0 || exe.ByteAt(m + 0x8C) != 0x48 || exe.ByteAt(m + 0x8D) != 0x8B || exe.ByteAt(m + 0x8E) != 0x05)
        {
            log("evasion code not found - armor/helm evasion bonuses are off.", true);
            return;
        }
        if (bonus.Count == 0 && !JobMEvOn)
        {
            log($"item evasion: code found (0x{p - baseAddress:X}, 0x{m - baseAddress:X}); no bonuses set in ItemEvasion.txt (Knight Parry still hooked).", false);
            var k = new EvasionHooks(exe, bonus) { _log = log };
            k._defender = k.Rel(p + 13, p + 9);
            k._accEv = k.Rel(p + 0x31, p + 0x2C);
            k._attacker = k.Rel(m + 0x93, m + 0x8F);
            k._physHook = hooks.CreateHook<VoidFn>(k._physFn = k.OnPhys, (long)p).Activate();
            keep.Add(k);
            return;
        }
        var h = new EvasionHooks(exe, bonus) { _log = log };
        h._defender = h.Rel(p + 13, p + 9);
        h._accEv = h.Rel(p + 0x31, p + 0x2C);
        h._attacker = h.Rel(m + 0x93, m + 0x8F);
        h._physHook = hooks.CreateHook<VoidFn>(h._physFn = h.OnPhys, (long)p).Activate();
        h._magicHook = hooks.CreateHook<IntFn>(h._magicFn = h.OnMagic, (long)m).Activate();
        h._afterHook = hooks.CreateHook<VoidFn>(h._afterFn = h.OnAfter, (long)a).Activate();
        nint st = exe.Find(StoredSig);
        if (st != 0) h._storedHook = hooks.CreateHook<UnitFn>(h._storedFn = h.OnStored, (long)st).Activate();
        keep.Add(h);
        log($"item evasion: {bonus.Count} items give evasion (cap {Cap}%); " +
            (st != 0 ? $"shown in the menus' accessory evasion (hook at 0x{st - baseAddress:X})." : "menu values not found, so the menus show only the game's evasion."), st == 0);
    }

    private EvasionHooks(ExeImage exe, Dictionary<ushort, (int, int)> bonus) { _exe = exe; _bonus = bonus; }
    private nint Rel(nint insnEnd, nint dispAt) => insnEnd + _exe.Int32At(dispAt);

    private static Dictionary<ushort, (int, int)> Load(string path, Action<string, bool> log)
    {
        var d = new Dictionary<ushort, (int, int)>();
        if (!File.Exists(path)) return d;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Split('#')[0].Trim();
            if (line.Length == 0) continue;
            string[] t = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length < 3 || !ushort.TryParse(t[0], out ushort id) || !int.TryParse(t[1], out int pe) || !int.TryParse(t[2], out int me))
            { log($"ItemEvasion.txt: skipped '{raw}'.", true); continue; }
            if (pe != 0 || me != 0) d[id] = (Math.Clamp(pe, 0, Cap), Math.Clamp(me, 0, Cap));
        }
        return d;
    }

    // Job magick evasion (Regabond 2027-01-02, "class magick evasion"): the game's magick gather fills the accessory
    // and hand slots and leaves the class slot (0x7B0784) at 0; this puts the defender's job value there. The gate's
    // own steps then apply (no facing step on the magick path, statuses clear it, only evadable abilities roll it).
    internal static readonly byte[] JobMEv = new byte[256];

    // P4 (Regabond 2027-01-02, option A). The action's weapon id word and the item record lookup, from Archer's Bane's
    // own category check in Reaction_RollHitEvades (movzx ecx,[weapon]; call Item_GetRecord; movzx ecx,[rax+5]; sub 0xB).
    private const string RangedSig = "0F B7 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 0F B6 48 05 83 E9 0B 74 05 83 F9 01 75";
    internal static ushort* WeaponWord;
    [Function(CallingConventions.Microsoft)] public delegate nint ItemRecFn(ushort id);
    internal static ItemRecFn? ItemRec;
    internal const byte CatGun = 10, CatCrossbow = 11, CatBow = 12, CatStar = 32;
    /// <summary>Archer's Bane's cloak-style bonus against ranged physical attacks (P4 a).</summary>
    public const int ArchersBaneEvade = 20;
    internal static bool P4On = true;
    internal static void InitRanged(ExeImage exe, Action<string, bool> log)
    {
        nint r = exe.Find(RangedSig);
        if (r == 0) { log("P4: Archer's Bane weapon check not found - Concentration and Archer's Bane stay vanilla.", true); P4On = false; return; }
        WeaponWord = (ushort*)(r + 7 + exe.Int32At(r + 3));
        ItemRec = Marshal.GetDelegateForFunctionPointer<ItemRecFn>(r + 12 + exe.Int32At(r + 8));
    }
    /// <summary>Item category (ItemData +5) of the action's weapon, or -1.</summary>
    internal static int WeaponCategory()
    {
        if (WeaponWord == null || ItemRec == null) return -1;
        ushort id = *WeaponWord;
        if (id == 0 || id == 0xFF || id >= 0x105) return -1;
        nint rec = ItemRec(id);
        return rec == 0 ? -1 : *(byte*)(rec + 5);
    }
    internal static bool IsRanged(int cat) => cat == CatGun || cat == CatCrossbow || cat == CatBow || cat == CatStar;
    private uint _savedSlots; private bool _physSaved;
    internal static bool JobMEvOn;
    private static void LoadJobs(string path, Action<string, bool> log)
    {
        Array.Clear(JobMEv);
        if (!File.Exists(path)) return;
        int n = 0;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Split('#')[0].Trim();
            if (line.Length == 0) continue;
            string[] t = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length < 2 || !byte.TryParse(t[0], out byte job) || !int.TryParse(t[1], out int v)) { log($"JobMagickEvasion.txt: skipped '{raw}'.", true); continue; }
            JobMEv[job] = (byte)Math.Clamp(v, 0, Cap);
            if (v > 0) n++;
        }
        bool off = File.Exists(Path.Combine(Path.GetDirectoryName(path)!, "Tests", "nojobmev.txt"));
        JobMEvOn = n > 0 && !off;
        log($"job magick evasion: {n} jobs have it{(off ? " (off: Tests\\nojobmev.txt)" : "")}.", false);
    }

    private void AddJob(byte* d)
    {
        if (!JobMEvOn) return;
        int v = JobMEv[d[3]];
        if (v == 0) return;
        byte* slot = (byte*)_accEv + 3;
        *slot = (byte)Math.Min(Cap, *slot + v);
        if (BattleLog.On) BattleLog.Write($"evasion: magick roll on {BattleLog.Unit(d)}: job {d[3]} magick evasion {v}% (class slot {*slot}%)");
    }

    private int Sum(byte* unit, bool magic)
    {
        int s = 0;
        for (int slot = 0; slot < 7; slot++)
        {
            ushort id = *(ushort*)(unit + 0x1A + 2 * slot);
            if (_bonus.TryGetValue(id, out var b)) s += magic ? b.magic : b.phys;
        }
        return s;
    }

    private void Add(byte* unit, bool magic)
    {
        int s = Sum(unit, magic);
        _calls++;
        if (s == 0)
        {
            if (_calls == 1) _log($"item evasion: first {(magic ? "magic" : "physical")} roll seen (defender wears no evasion items).", false);
            return;
        }
        byte* slot = (byte*)_accEv;
        int before = *slot;
        *slot = (byte)Math.Min(Cap, before + s);
        if (BattleLog.On) BattleLog.Write($"evasion: {(magic ? "magic" : "physical")} roll on {BattleLog.Unit(unit)}: items add {s}% (accessory {before}% -> {*slot}%)");
        if (_logged < LogLimit && !BattleLog.On)
        {
            _logged++;
            var ids = new List<string>();
            for (int i = 0; i < 7; i++) { ushort id = *(ushort*)(unit + 0x1A + 2 * i); if (_bonus.ContainsKey(id)) ids.Add(id.ToString()); }
            _log($"item evasion: {(magic ? "magic" : "physical")} roll, defender items {string.Join(", ", ids)} add {s}% (accessory evasion {before}% -> {*slot}%).", false);
        }
    }

    // Physical: the callers clear the slots afterwards when the attack can't be evaded, so adding here is safe.
    // 2.10.8: the Knight's Parry is given here by job, not as a job innate: an innate reaction in the job table replaces
    // the equipped reaction when the battle unit is built (Ramza as a Knight lost First Strike; the 2.10.5 log showed
    // reaction 0x1BF and only the Parry bit). Setting +0x97 bit 0x40 just for the game's own gather keeps its checks.
    internal static readonly HashSet<byte> ParryJobs = new() { 76 };
    internal static bool KnightParry = true; // follows the Generic innates option (Off = vanilla: no innates)

    private void OnPhys()
    {
        byte* d0 = *(byte**)_defender;
        bool lent = false;
        if (KnightParry && d0 != null && ParryJobs.Contains(d0[3]) && (d0[0x97] & 0x40) == 0) { d0[0x97] |= 0x40; lent = true; }
        try { _physHook!.OriginalFunction(); }
        finally { if (lent) d0[0x97] &= 0xBF; }
        byte* d = *(byte**)_defender;
        if (d != null && (d[6] & 0x20) == 0) Add(d, false);
        if (d != null) Fog(d);
        if (d != null && P4On && (d[6] & 0x20) == 0 && (d[0x97] & 0x02) != 0 && IsRanged(WeaponCategory()))
        {
            byte* slot = (byte*)_accEv; int before = *slot;
            *slot = (byte)Math.Min(Cap, before + ArchersBaneEvade);
            if (BattleLog.On) BattleLog.Write($"archer's bane: ranged attack on {BattleLog.Unit(d)}: accessory evasion {before}% -> {*slot}%");
        }
        _savedSlots = *(uint*)_accEv; _physSaved = true;
        // 2.9.6 check (research/multiple_reactions.md): is Parry on (reaction flags +0x97 bit 0x40, which the gather
        // above reads) next to the unit's equipped reaction (+0x14, as in the PSX unit layout)?
        if (d != null && BattleLog.On)
            BattleLog.Write($"parry: {BattleLog.Unit(d)} job {d[3]} parry {((d[0x97] & 0x40) != 0 || (lent && d == d0) ? "ON" : "off")}{(lent && d == d0 ? " (Knight)" : "")}, equipped reaction 0x{*(ushort*)(d + 0x14):X}, reaction flags {d[0x95]:X2} {d[0x96]:X2} {d[0x97]:X2}");
    }

    /// <summary>Fog (Regabond 2027-01-01, "miss chance by distance"): a physical attack from 3+ tiles away (Manhattan
    /// distance of the tiles, unit +0x4F x, +0x50 y) gets +20 in the accessory evasion slot, the slot that counts from
    /// every side: a 20% extra miss on its own roll. Both sides; spells use the magic gather and aren't touched.</summary>
    public const int FogMiss = 20, FogDistance = 3;
    private void Fog(byte* d)
    {
        if (!Weather.FogNow || _attacker == 0) return;
        byte* at = *(byte**)_attacker;
        if (at == null || at == d) return;
        int dist = Math.Abs(at[0x4F] - d[0x4F]) + Math.Abs(at[0x50] - d[0x50]);
        if (dist < FogDistance) return;
        byte* slot = (byte*)_accEv;
        int before = *slot;
        *slot = (byte)Math.Min(Cap, before + FogMiss);
        if (BattleLog.On) BattleLog.Write($"weather: fog - {BattleLog.Unit(at)} attacks from {dist} tiles: accessory evasion {before}% -> {*slot}%");
    }

    // Menus: the same bonus goes into the unit's stored accessory evasion. Battle rolls read the item records, not these.
    private void OnStored(byte* unit)
    {
        _storedHook!.OriginalFunction(unit);
        if (unit == null || (unit[6] & 0x20) != 0) return;
        int p = Sum(unit, false), m = Sum(unit, true);
        if (p != 0) unit[0x48] = (byte)Math.Min(Cap, unit[0x48] + p);
        if (m != 0) unit[0x4C] = (byte)Math.Min(Cap, unit[0x4C] + m);
    }

    private int OnMagic()
    {
        _magic = true;
        try { return _magicHook!.OriginalFunction(); }
        finally { _magic = false; }
    }

    // Magical: added once the gather (and its "can't evade" clear) is done, before the defender's status checks.
    private void OnAfter()
    {
        if (!_magic && _physSaved)
        {
            _physSaved = false;
            // P4 a: Concentration (attacker +0x99 bit 1) ignores only job (class) evasion: the caller cleared every slot,
            // so the accessory and hand slots come back; Transparent (+0x63 0x10) still clears them all.
            byte* at = *(byte**)_attacker;
            if (P4On && at != null && (at[0x99] & 1) != 0 && (at[0x63] & 0x10) == 0 && *(uint*)_accEv == 0)
            {
                *(uint*)_accEv = _savedSlots & 0x00FFFFFF;
                if (BattleLog.On && _savedSlots != 0) BattleLog.Write($"concentration: {BattleLog.Unit(at)} ignores job evasion only (slots {_savedSlots:X8} -> {*(uint*)_accEv:X8})");
            }
        }
        if (_magic)
        {
            _physSaved = false;
            _magic = false;
            byte* d = *(byte**)_defender, at = *(byte**)_attacker;
            if (d != null && (d[6] & 0x20) == 0 && (at == null || (at[0x63] & 0x10) == 0)) { Add(d, true); AddJob(d); }
        }
        _afterHook!.OriginalFunction();
    }
}
