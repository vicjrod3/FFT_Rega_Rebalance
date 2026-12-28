using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using Reloaded.Memory.SigScan.ReloadedII.Interfaces;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Fallen units (Regabond, 2026-12-21). Notes in research/fallen_units.md.
/// <list type="bullet">
/// <item>Gear is never lost: when a fallen party member turns into a crystal or a chest, everything it had equipped
///   goes back to the inventory (the game's AddItem; a stack already at 99 keeps 99).</item>
/// <item>2.9.19 (Regabond): crystals are vanilla again (every ability the game rolls is offered, 3 turns). New: abilities of
///   the crystal that the picker already knows become JP in that job: each one's JP cost times the crystal's learn
///   chance (abilities offered / abilities the picker could learn from it; 1/2 when it offers none), when the picker
///   takes the abilities, or when the crystal had none to offer. The two items below are off (UseCapAndShare).</item>
/// <item>A fallen ally's crystal teaches at most 2 abilities (enemy crystals stay vanilla): the game rolls its usual list, then this keeps 2 of them (picked
///   from the units' own bytes, no extra random draw, so multiplayer copies stay alike).</item>
/// <item>Taking a fallen party member's crystal ("acquire abilities") also passes on JP: 60% of the total JP the
///   fallen unit earned in each job goes to the same job of the picker, through the game's own JP routine (job
///   levels and unlocks follow). JP for a job the picker hasn't unlocked, and JP past the 9,999 cap, goes to the
///   picker's current job instead.</item>
/// </list>
/// TurnCheck signature and the battle unit offsets come from the FFT Multiplayer mod (MIT-0, its FallenGame and
/// FallenRules); the rest is from our own disassembly.
/// </summary>
internal sealed unsafe class FallenHooks
{
    public const int JpSharePercent = 60;
    public const bool UseCapAndShare = false; // 2.9.4-2.9.18 crystal cap (2 abilities) and 60% JP share
    private const int ULearned = 0xA2;        // 3 bytes per job slot, as roster +0x32
    private int _offered = -1;                // abilities the current crystal offers (set by Build)
    public const int SkillsKept = 2;
    private const int JpCap = 9999;

    [Function(CallingConventions.Microsoft)] public delegate int TurnCheckFn(nint unused, nint unit);
    [Function(CallingConventions.Microsoft)] public delegate nint BuildFn(nint picker);
    [Function(CallingConventions.Microsoft)] public delegate int PickupFn(nint picker, int choice);
    [Function(CallingConventions.Microsoft)] public delegate int AddItemFn(int item, int delta);
    [Function(CallingConventions.Microsoft)] public delegate int AddJpFn(int unitIndex, int amount, int team, int job);
    [Function(CallingConventions.Microsoft)] public delegate int AbilityOfFn(int skillset, int index);

    // MIT-0 (FFT Multiplayer, FallenGame.CountSiteSig): the death count inside TurnCheck, 0xC9 past its entry.
    private const string CountSiteSig = "F6 47 05 04 0F 85 ?? ?? ?? ?? F6 47 06 09 0F 85 ?? ?? ?? ?? 8A 47 07 41 B8 01 00 00 00 41 2A C0 3C FF 74 0A 88 47 07";
    private const int CountSiteFromEntry = 0xC9;
    // The crystal's choice list builder (picker): finds the crystal under the picker and rolls its abilities.
    private const string BuildSig = "48 89 4C 24 08 53 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 78 44 0F B6 41 51 48 8B F1 0F B6 51 50 41 B1 41 0F B6 49 4F 41 C1 E8 07 E8 ?? ?? ?? ?? 83 F8 14 0F 87";
    // The crystal's choice applied (picker, choice bits: 1 abilities, 2 HP/MP, 4 chest item).
    private const string PickupSig = "48 89 5C 24 10 48 89 74 24 18 57 48 83 EC 40 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 30 48 8D B9 BE 01 00 00 48 8B D9 48 8B CF 8B F2 E8";
    private const string AddItemSig = "B8 FF 03 00 00 41 B8 03 01 00 00 66 23 C8 8D 41 FF 66 41 3B C0 77 1C";
    private const string AddJpSig = "48 89 5C 24 08 57 48 83 EC 20 49 63 F9 85 D2 78 42 48 63 D9 48 8D 05 ?? ?? ?? ?? 48 C1 E3 09 48 03 D8 80 7B 01 FF 74 2B F6 43 61 60 75 25";

    // Battle unit (0x200 bytes, 21 of them).
    private const int UnitSize = 0x200, UnitCount = 21;
    private const int UCharacter = 0x00, URoster = 0x02, UJob = 0x03, UDeathCounter = 0x07, UStatus = 0x61;
    private const int UEquip = 0x1A, EquipSlots = 7;      // head, body, accessory, right weapon, right shield, left weapon, left shield (u16)
    private const int UUnlockedJobs = 0x9F;               // 3 bytes, bit 0x800000 >> job index
    private const int UTotalJp = 0x11E, UJp = 0xF0, JobCount = 23;
    private const int UTeam = 0x1EE, UAddedStatus = 0x1BE + 0x1D, UResultKind = 0x1BE + 0x27;
    private const byte Ko = 0x20, Crystal = 0x40, Chest = 0x01;

    private readonly IReloadedHooks _hooks;
    private readonly nint _base;
    private readonly Action<string, bool> _log;

    private nint _countSite, _build, _pickup, _addItemAt, _addJpAt;
    private byte* _units, _crystalIndex, _area, _jobTable;
    private AbilityOfFn? _abilityOf;
    private AddItemFn? _addItem;
    private AddJpFn? _addJp;

    private IHook<TurnCheckFn>? _turnHook; private TurnCheckFn? _turnFn;
    private IHook<BuildFn>? _buildHook; private BuildFn? _buildFn;
    private IHook<PickupFn>? _pickupHook; private PickupFn? _pickupFn;

    public FallenHooks(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log)
    {
        _hooks = hooks; _base = baseAddress; _log = log; _exe = exe;
        var missing = new List<string>();
        nint Find(string name, string sig) { nint a = exe.Find(sig); if (a == 0) missing.Add(name); return a; }
        _countSite = Find("TurnCheck", CountSiteSig);
        _build = Find("crystal builder", BuildSig);
        _pickup = Find("crystal pickup", PickupSig);
        _addItemAt = Find("AddItem", AddItemSig);
        _addJpAt = Find("AddJp", AddJpSig);
        if (missing.Count > 0) { _log($"fallen units not changed (not found: {string.Join(", ", missing)}).", true); return; }
        Install();
    }

    private static bool At(nint a, params byte[] b) { for (int i = 0; i < b.Length; i++) if (((byte*)a)[i] != b[i]) return false; return true; }
    private ExeImage? _exe;
    private nint Rel(nint ins, int dispAt, int len) => ins + len + (_exe != null ? _exe.Int32At(ins + dispAt) : *(int*)(ins + dispAt));

    private void Install()
    {
        try
        {
            // Sites inside the builder (checked byte for byte before use).
            nint units = _build + 0x3D, store = _build + 0x52, area = _build + 0xE1, table = _build + 0x240, call = _build + 0x27F;
            if (!At(units, 0x48, 0x8D, 0x0D) || !At(store, 0x88, 0x05) || !At(area, 0x4C, 0x8D, 0x1D) ||
                !At(table, 0x0F, 0xB6, 0xB4, 0x01) || !At(call, 0xE8) || !At(_pickup + 0x8C, 0x48, 0x8D, 0x15))
                throw new InvalidOperationException("the crystal code is not as expected");
            _units = (byte*)Rel(units, 3, 7);
            _crystalIndex = (byte*)Rel(store, 2, 6);
            _area = (byte*)Rel(area, 3, 7);
            if ((byte*)Rel(_pickup + 0x8C, 3, 7) != _area + 0x18) throw new InvalidOperationException("crystal buffers disagree");
            _jobTable = (byte*)(_base + *(int*)(table + 4));
            _abilityOf = _hooks.CreateWrapper<AbilityOfFn>((long)Rel(call, 1, 5), out _);
            _addItem = _hooks.CreateWrapper<AddItemFn>((long)_addItemAt, out _);
            _addJp = _hooks.CreateWrapper<AddJpFn>((long)_addJpAt, out _);

            _turnHook = _hooks.CreateHook(_turnFn = TurnCheck, (long)(_countSite - CountSiteFromEntry)).Activate();
            _buildHook = _hooks.CreateHook(_buildFn = Build, (long)_build).Activate();
            _pickupHook = _hooks.CreateHook(_pickupFn = Pickup, (long)_pickup).Activate();
            _log("fallen units: gear returns to the inventory; crystals are vanilla, and abilities the picker already knows become JP.", false);
        }
        catch (Exception e) { _log($"fallen units not changed ({e.Message}).", true); }
    }

    private byte* Unit(int i) => _units + i * UnitSize;
    private int IndexOf(byte* u) { long d = u - _units; return d >= 0 && d < UnitCount * UnitSize && d % UnitSize == 0 ? (int)(d / UnitSize) : -1; }
    private static bool PartyMember(byte* u) => (u[UTeam] & 0x30) == 0 && u[URoster] < 0x32 && !(u[UCharacter] >= 1 && u[UCharacter] <= 3);

    // ---- Gear back to the inventory ----

    private int TurnCheck(nint unused, nint unit)
    {
        byte* u = (byte*)unit;
        bool watch = false;
        try
        {
            // 2.30.1 (hook audit, research/hook_audit.md): the AI plays turns forward on the live units with the simulation
            // flag (0x186AF80) set, and this routine runs in those trials; the inventory isn't restored after one, so gear
            // is only returned on a real turn start.
            watch = (ReactionHooks.AutoPtr == null || *ReactionHooks.AutoPtr == 0) && IndexOf(u) >= 0 && PartyMember(u) && u[UDeathCounter] == 0 &&
                    (u[UStatus] & Ko) != 0 && (u[UStatus] & Crystal) == 0 && (u[UStatus + 1] & Chest) == 0;
        }
        catch { }
        int result = _turnHook!.OriginalFunction(unused, unit);
        if (!watch) return result;
        try
        {
            if (result == 1 && u[UResultKind] == 8 && ((u[UAddedStatus] & Crystal) != 0 || (u[UAddedStatus + 1] & Chest) != 0))
            {
                int returned = 0;
                for (int s = 0; s < EquipSlots; s++)
                {
                    int item = *(ushort*)(u + UEquip + 2 * s) & 0x3FF;
                    if (item == 0 || item == 0xFE || item == 0xFF || item > 0x104) continue; // empty / unused ids / outside the bag
                    if (_addItem!(item, 0) >= 99) continue;
                    _addItem(item, 1); returned++;
                }
                _log($"a fallen ally's {returned} equipped item(s) went back to the inventory.", false);
                RememberUnique(u);
                if (u[UCharacter] >= 0x80) UniqueReturn.CopyFell(u); else UniqueReturn.RealFell(u[UCharacter]);
                if (BattleLog.On) BattleLog.Write($"fallen gear: {BattleLog.Unit(u)} returned {returned} item(s)");
            }
        }
        catch (Exception e) { _log($"fallen gear: {e.Message}", true); }
        return result;
    }

    // ---- Fallen uniques remembered (2.8.19; first step of their Guild return, research/guild_uniques.md) ----
    // A story character (character id below the generics' 0x80-0x82) who turns into a crystal or a chest: its roster
    // record (0x258 bytes, as it was when it fell) is appended to Fallen/uniques.jsonl in the mod folder. Nothing reads
    // it back yet: the Guild offer comes later, story-safe.
    public static string? Dir;
    private const string RosterSig = "32 D2 4C 8D 0D ?? ?? ?? ?? 41 BB 36 00 00 00 88 91 23 01 00 00 4C 8B D1 44 8A C2 41 8B CB 41 80 B9 DF FE FF FF FF";
    private const int RosterSize = 0x258, RosterCount = 0x36;
    private byte* _roster;

    private void RememberUnique(byte* u)
    {
        try
        {
            int id = u[UCharacter], slot = u[URoster];
            if (id >= 0x80 || id == 0 || slot >= RosterCount || Dir == null) return;
            if (_roster == null)
            {
                nint r = _exe?.Find(RosterSig) ?? 0;
                if (r == 0) { _log("fallen uniques: roster not found; not remembered.", true); return; }
                _roster = (byte*)(r + 9 + _exe!.Int32At(r + 5)) - 0x122;
            }
            byte* rec = _roster + slot * RosterSize;
            if (rec[0] != id) { _log($"fallen uniques: roster slot {slot} holds id 0x{rec[0]:X2}, not 0x{id:X2}; not remembered.", true); return; }
            var bytes = new byte[RosterSize];
            for (int i = 0; i < RosterSize; i++) bytes[i] = rec[i];
            string dir = Path.Combine(Dir, "Fallen");
            Directory.CreateDirectory(dir);
            string line = $"{{\"date\":\"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\",\"id\":{id},\"job\":{rec[2]},\"level\":{rec[0x1D]},\"slot\":{slot},\"record\":\"{Convert.ToHexString(bytes)}\"}}";
            File.AppendAllText(Path.Combine(dir, "uniques.jsonl"), line + Environment.NewLine);
            _log($"fallen uniques: character 0x{id:X2} (job {rec[2]}, level {rec[0x1D]}) remembered.", false);
            BattleLog.Write($"fallen unique remembered: id 0x{id:X2} job {rec[2]} level {rec[0x1D]} slot {slot}");
        }
        catch (Exception e) { _log($"fallen uniques: {e.Message}", true); }
    }

    // ---- Crystal: at most 2 abilities ----

    private nint Build(nint picker)
    {
        nint r = _buildHook!.OriginalFunction(picker);
        try
        {
            _offered = 0;
            if ((*(int*)_area & 1) == 0 || *(int*)_area == -1) return r; // no abilities to give (or no crystal)
            byte* rows0 = _area + 0x18;
            for (int row = 0; row < 19; row++)
                for (int b = 0; b < 24; b++)
                    if ((rows0[row * 3 + (b >> 3)] & (0x80 >> (b & 7))) != 0) _offered++;
            if (!UseCapAndShare) return r;
            int idx = *_crystalIndex;
            if (idx >= UnitCount || !PartyMember(Unit(idx))) return r; // enemy crystals stay vanilla (Regabond)
            byte* rows = _area + 0x18;
            var bits = new List<(int Row, int Bit)>();
            for (int row = 0; row < 19; row++)
                for (int b = 0; b < 24; b++)
                    if ((rows[row * 3 + (b >> 3)] & (0x80 >> (b & 7))) != 0) bits.Add((row, b));
            if (bits.Count <= SkillsKept) return r;
            // Deterministic pick from the two units' bytes (no random draw).
            byte* dead = Unit(idx), p = (byte*)picker;
            uint h = (uint)(idx * 73 + IndexOf(p) * 151 + dead[0x29] * 31 + p[0x29] * 17 + bits.Count * 7);
            int first = (int)(h % (uint)bits.Count);
            int second = (first + 1 + (int)((h / 7) % (uint)(bits.Count - 1))) % bits.Count;
            if (BattleLog.On)
            {
                string Ab((int Row, int Bit) x) => $"{_abilityOf!(_jobTable[_area[0x9E + x.Row] * 0x31], x.Bit) & 0xFFFF} (job {_area[0x9E + x.Row]})";
                BattleLog.Write($"crystal: {BattleLog.Unit(dead)} picked up by {BattleLog.Unit(p)}: {bits.Count} abilities on offer, " +
                                $"kept {Ab(bits[first])} and {Ab(bits[second])}");
            }
            for (int k = 0; k < bits.Count; k++)
            {
                if (k == first || k == second) continue;
                var (row, b) = bits[k];
                rows[row * 3 + (b >> 3)] &= (byte)~(0x80 >> (b & 7));
                int job = _area[0x9E + row];
                int ability = _abilityOf!(_jobTable[job * 0x31], b) & 0xFFFF;
                if (ability == 0 || ability > 0x1FF) continue;
                byte mask = (byte)~(1 << (ability & 7));
                _area[0x5E + (ability >> 3)] &= mask;
                _area[0xB1 + row * 0x40 + (ability >> 3)] &= mask;
            }
        }
        catch (Exception e) { _log($"crystal abilities: {e.Message}", true); }
        return r;
    }

    // ---- Crystal (2.9.19): abilities the picker already knows become JP ----

    private void KnownToJp(byte* p, byte* dead, int pi)
    {
        var careers = Careers.Current;
        int team = p[UTeam] & 0x30, known = 0, learnable = 0;
        var perJob = new int[20];
        for (int j = 0; j < 20; j++)
            for (int b = 0; b < 24; b++)
            {
                byte m = (byte)(0x80 >> (b & 7));
                if ((dead[ULearned + 3 * j + (b >> 3)] & m) == 0) continue;
                if ((p[ULearned + 3 * j + (b >> 3)] & m) != 0) { known++; perJob[j] += careers?.Cost(j, b) is int c and > 0 ? c : 150; }
                else learnable++;
            }
        if (known == 0) return;
        // Learn chance as the game rolled it for this crystal; 1/2 when it offered nothing (or nothing was learnable).
        int num = learnable > 0 && _offered > 0 ? Math.Min(_offered, learnable) : 1, den = learnable > 0 && _offered > 0 ? learnable : 2;
        int unlocked = (p[UUnlockedJobs] << 16) | (p[UUnlockedJobs + 1] << 8) | p[UUnlockedJobs + 2];
        int current = p[UJob] >= 0x4A && p[UJob] <= 0x5D ? p[UJob] - 0x4A : 0;
        int moved = 0;
        for (int j = 0; j < 20; j++)
        {
            int give = perJob[j] * num / den;
            if (give <= 0) continue;
            int slot = j == 0 || j == current || (unlocked & (0x800000 >> j)) != 0 ? j : current;
            give = Math.Min(give, Math.Max(0, JpCap - *(ushort*)(p + UJp + 2 * slot)));
            if (give <= 0) continue;
            JpPool.NoSplit = true;
            try { if (_addJp!(pi, give, team, slot) != -1) moved += give; } finally { JpPool.NoSplit = false; }
            if (BattleLog.On) BattleLog.Write($"crystal JP: job slot {slot}: +{give} for known abilities of job {j}");
        }
        _log($"crystal: {known} known abilities became {moved} JP (chance {num}/{den}).", false);
    }

    // ---- Crystal: JP from a fallen ally ----

    private int Pickup(nint picker, int choice)
    {
        int idx = *_crystalIndex;
        int r = _pickupHook!.OriginalFunction(picker, choice);
        try
        {
            byte* p = (byte*)picker, dead = idx < UnitCount ? Unit(idx) : null;
            int pi = IndexOf(p);
            if (!UseCapAndShare)
            {
                if ((choice & 4) == 0 && dead != null && pi >= 0 && ((choice & 1) != 0 || _offered == 0)) KnownToJp(p, dead, pi);
                _offered = -1;
                return r;
            }
            if ((choice & 4) != 0 || (choice & 1) == 0 || dead == null || pi < 0 || !PartyMember(dead) || (p[UTeam] & 0x30) != 0) return r;
            int team = p[UTeam] & 0x30;
            int unlocked = (p[UUnlockedJobs] << 16) | (p[UUnlockedJobs + 1] << 8) | p[UUnlockedJobs + 2];
            int current = p[UJob] >= 0x4A && p[UJob] <= 0x5D ? p[UJob] - 0x4A : 0;
            int moved = 0, spill = 0;
            for (int j = 0; j < JobCount; j++)
            {
                int share = *(ushort*)(dead + UTotalJp + 2 * j) * JpSharePercent / 100;
                if (share <= 0) continue;
                bool has = j == 0 || j == current || (j < 24 && (unlocked & (0x800000 >> j)) != 0);
                if (!has) { spill += share; continue; }
                int room = JpCap - *(ushort*)(p + UJp + 2 * j);
                int give = Math.Min(share, Math.Max(room, 0));
                JpPool.NoSplit = true;
                try { if (give > 0 && _addJp!(pi, give, team, j) != -1) moved += give; else give = 0; } finally { JpPool.NoSplit = false; }
                if (give > 0 && BattleLog.On) BattleLog.Write($"crystal JP: job slot {j}: +{give} (share {share})");
                spill += share - give;
            }
            if (spill > 0)
            {
                int room = JpCap - *(ushort*)(p + UJp + 2 * current);
                int give = Math.Min(spill, Math.Max(room, 0));
                JpPool.NoSplit = true;
                try { if (give > 0 && _addJp!(pi, give, team, current) != -1) moved += give; } finally { JpPool.NoSplit = false; }
            }
            _log($"crystal: {moved} JP passed on from a fallen ally.", false);
        }
        catch (Exception e) { _log($"crystal JP: {e.Message}", true); }
        return r;
    }
}
