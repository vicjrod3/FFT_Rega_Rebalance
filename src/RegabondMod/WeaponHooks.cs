using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;
using Reloaded.Memory.SigScan.ReloadedII.Interfaces;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Battle-code hooks in fft_enhanced.exe (found with capstone; notes in research/damage_code.md):
/// <list type="bullet">
/// <item>Guns (weapon formula 3): damage = WP x (GunBase + attacker level / GunLevelDivisor) instead of WP x WP.</item>
/// <item>Axes, flails and bags: the game's random 1..PA roll is narrowed to 75-100% (axes) or 50-100% (flails, bags) of PA.</item>
/// <item>Rods and staves with a spell (weapon formula 2) cast it on every hit (the game: 19%).</item>
/// <item>Status procs on damaging abilities (the game's fixed 19%): an ability with formula 36 (Geomancy) and a
/// non-zero X gets min(80, X + 5 x PA) as its proc chance. X is otherwise unused by that formula.</item>
/// <item>Talk skills: Insult and Condemn use the caster's Brave / 5 in place of MA; Entice uses (100 - Brave) / 5.</item>
/// <item>The target's Brave: x80% at Brave 70, x60%..x100% at Brave 0 and 100, linear on each side. Berserk, Doom
/// and Confuse rise with Brave; Charm, Traitor and Sleep fall. Applies to hit-chance rolls and procs.</item>
/// </list>
/// Every address comes from a byte signature and the functions' own instructions, so nothing is hard-coded. A signature
/// that isn't found leaves that part of the game unchanged and logs it.
/// The game's own random draws are left exactly as they were (same number, same order), so other mods that rely on the
/// battle being deterministic aren't disturbed.
/// </summary>
internal sealed unsafe class WeaponHooks
{
    public const int GunBase = 6, GunLevelDivisor = 20; // Regabond, 2026-12-21: WP does the heavy lifting, level is a light term
    private const byte TypeAxe = 6, TypeRod = 7, TypeFlail = 9, TypeBag = 0x11, TypeGun = 10;
    /// <summary>Magic guns (Regabond, 2026-12-21): weapon formula 2 (the gun damage below, then a chance to cast their
    /// spell), the chance being the wielder's Faith / MagicGunFaithDivisor.</summary>
    private static readonly HashSet<ushort> MagicGuns = new() { 74, 75, 76 };
    public const int MagicGunFaithDivisor = 3; // bags roll like flails (Regabond, 2026-12-21)

    // Formula 3's routine: XA = WP + bonus, YA = WP, then modifiers, critical, damage = XA x YA.
    private const string GunSig = "48 83 EC 28 0F B6 0D ?? ?? ?? ?? 0F B6 05 ?? ?? ?? ?? 66 03 C1 66 89 0D ?? ?? ?? ?? " +
                                  "66 89 05 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 83 C4 28 E9";
    // XA by weapon type (PA, (PA+Sp)/2, random 1..PA, ...), shared by weapon formulas 1, 2, 5 and 6.
    private const string WeaponXaSig = "40 53 48 83 EC 20 4C 8B 15 ?? ?? ?? ?? 0F B7 0D ?? ?? ?? ?? 45 0F B6 4A 3E " +
                                       "45 0F B6 5A 3F 41 0F B6 5A 2B E8 ?? ?? ?? ?? 0F B6 48 05 84 C9 75 3B 8B CB 66 44 89 0D";
    // Item id -> item data record (weapon type at +5).
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";

    // The proc check after a damaging hit: rolls 19% (Crushing Blow: MA difference + 45), returns 1 if the status lands.
    private const string ProcSig = "40 53 48 83 EC 20 83 3D ?? ?? ?? ?? 00 BB 00 02 00 00 4C 8B 1D ?? ?? ?? ?? 75 45 " +
                                   "B8 DB 00 00 00 66 39 05 ?? ?? ?? ?? 75 1F 48 8B 05 ?? ?? ?? ?? 0F B6 48 3F 48 8B 05 ?? ?? ?? ?? " +
                                   "0F B6 50 3F 2B D1 83 C2 2D 78 23 EB 05 BA 13 00 00 00 B9 64 00 00 00 E8";
    // The hit-chance roll: chance in the result record at +6, rolled against 100 when below 100.
    private const string HitRollSig = "40 53 48 83 EC 20 4C 8B 1D ?? ?? ?? ?? 33 DB 41 0F BF 43 06 44 8D 4B 64 66 41 89 5B 06 66 41 3B C1 7D 4A";
    // Hit sum: chance = XA (the caster's stat) + YA (the ability's X, after the zodiac step). Formula 42 calls it once.
    private const string HitSumSig = "40 53 48 83 EC 20 66 83 3D ?? ?? ?? ?? 41 0F B7 1D ?? ?? ?? ?? 74 2A 0F B7 05 ?? ?? ?? ?? " +
                                     "66 89 05 ?? ?? ?? ?? E8";
    // Weapon formula 1/2's damage routine: XA, modifiers, damage, element, then the proc check (tail jump).
    private const string WeaponDamageSig = "48 83 EC 28 E8 ?? ?? ?? ?? 0F B6 05 ?? ?? ?? ?? 66 01 05 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? " +
        "E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 8A 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 80 38 00 75 0A B8 01 00 00 00 48 83 C4 28 C3 " +
        "E8 ?? ?? ?? ?? 48 83 C4 28 E9";
    // Clears a hit's status part when its proc failed (formula 1's handler calls it).
    private const string ProcClearSig = "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 40 8A 70 02 0F B7 78 2C 8A 18 E8";
    /// <summary>Guns with an on-hit status (Regabond, 2026-12-21: Stoneshooter, Stone at 19%). Guns have no proc step in the
    /// game; for these the gun hook runs formula 1's tail: element, result, proc check, clear on a failed proc.</summary>
    private static readonly HashSet<ushort> ProcGuns = new() { 73, 263 }; // Stoneshooter (Stone), Ras Algethi (Slow, bland list 2026-12-31)
    /// <summary>Spell + status on one weapon (2.18.0 test, Tests\procstack.txt): a formula-2 weapon (it casts a spell)
    /// also rolls a status from a second status record: weapon id -> (status record id, chance). The game's status step
    /// (0x306944, which formula 1 runs after a landed proc) is run with that record in the hit's status slot (0x7B07B0),
    /// then the slot is put back. Test pairing: Flame Rod (casts Fire) + Oil (the Flail of Flame's record 101) at 19%.</summary>
    public static bool ProcStackOn;
    private static readonly Dictionary<ushort, (byte rec, int chance)> ExtraStatus = new() { [53] = (101, 19) };
    // The hit routine loads the weapon's 6-byte status record from this table (lea r8, [base + table]).
    private const string StatusTableSig = "3C 69 44 88 3D ?? ?? ?? ?? 0F B6 05 ?? ?? ?? ?? 4D 8D 84 24 ?? ?? ?? ?? 0F 47 FB";
    private byte* _statusTable, _statusSlot;
    /// <summary>Spellblades (Regabond, 2026-12-21): Coral Sword and Icebrand hit with (PA + MA) / 2 x WP, like books.</summary>
    private static readonly HashSet<ushort> Spellblades = new() { 24, 29 };
    [Function(CallingConventions.Microsoft)] public delegate void ByteFn(byte b);
    private ByteFn? _element;
    private VoidFn? _finalize, _procClear;
    private IntFn? _procCall;
    private nint _elementByte;

    private const int DefaultProc = 19;
    private const byte FormulaTalk = 42;
    public const int AverageBrave = 70;
    private const ushort Entice = 116;
    private static readonly HashSet<ushort> TalkOnBrave = new() { 122, 124 }; // Condemn, Insult
    // Regabond's groups, by the target's Brave (abilities whose statuses all fall in one group, from the tables):
    // RisesWithBrave - Berserk, Doom, Confuse land more on brave units; FallsWithBrave - Charm, Traitor, Sleep land less.
    private static readonly HashSet<ushort> RisesWithBrave = new() { 53, 55, 82, 104, 122, 124, 130, 133, 156, 159, 192,
                                                                     227, 241, 243, 288, 304, 310 };
    private static readonly HashSet<ushort> FallsWithBrave = new() { 58, 109, 116, 125, 132, 201, 228, 246, 251, 297, 311, 360 };
    private static readonly HashSet<byte> ProcFromX = new() { 36 };

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate int IntFn();
    [Function(CallingConventions.Microsoft)] public delegate int RollFn(int range, int chance);
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);

    private readonly IReloadedHooks _hooks;
    private readonly nint _base;
    private readonly Action<string, bool> _log;

    private IHook<VoidFn>? _gunHook, _xaHook;
    private VoidFn? _gunFn, _xaFn, _modifiers, _critical, _damage;
    private ItemDataFn? _itemData;
    private nint _wp, _bonus, _xa, _ya, _attacker, _weaponId;
    // 2.12.1: the game's "unit making this attack" pointer, for the Geomancer innate.
    internal static byte** AttackerGlobal;
    private IHook<IntFn>? _procHook;
    private IntFn? _procFn;
    private RollFn? _roll;
    private nint _bypass, _result, _abilityId, _defender, _formula, _x;
    private IHook<VoidFn>? _hitHook, _zodiacHook;
    private VoidFn? _hitFn, _zodiacFn;

    public WeaponHooks(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log)
    {
        _hooks = hooks; _base = baseAddress; _log = log; _exe = exe;
        nint w = exe.Find(WeaponXaSig);
        if (w == 0) { _log("weapon damage routine not found - guns, axes, flails and procs keep the game's rules.", true); return; }
        _attacker = Rel(w + 13, w + 9);
        AttackerGlobal = (byte**)_attacker;
        _weaponId = Rel(w + 20, w + 16);
        _xa = Rel(w + 0x3A, w + 0x36);
        nint g = exe.Find(GunSig);
        if (g != 0) InstallGun(g); else _log("gun routine not found - guns keep WP x WP.", true);
        nint i = exe.Find(ItemDataSig);
        if (i != 0) InstallAxeFlail(w, i); else _log("item lookup not found - axes and flails keep 1..PA.", true);
        nint p = exe.Find(ProcSig);
        if (p == 0) { _log("proc check not found - status procs and Brave rules keep the game's.", true); return; }
        InstallProc(p);
        if (_procHook == null) return;
        nint h = exe.Find(HitRollSig);
        if (h != 0) InstallHitRoll(h); else _log("hit roll not found - target Brave doesn't change status chances.", true);
        {   // flails (GearEffects) and Heave (MR12) use the game's knockback step
            nint kb = exe.Find(KnockbackSig);
            if (kb != 0) _knockback = _hooks.CreateWrapper<VoidFn>((long)kb, out _);
            else _log("knockback step not found - flails keep Rush, Heave keeps its KO.", true);
        }
        InstallGunProc(exe, p);
        InstallProcStack(exe);
        InstallMageMasher(exe);
        nint bst = exe.Find(BoostSig);
        if (bst != 0) InstallBoost(bst); else _log("damage boost step not found - Brawler stays x1.5, Doublehand x2.", true);
        nint z = exe.Find(HitSumSig);
        if (z != 0) InstallHitSum(z); else _log("hit sum not found - Talk skills keep MA.", true);
    }

    private ExeImage? _exe;
    // Displacements are read from the exe file, so another mod's patch at a function's start can't skew them.
    private nint Rel(nint insnEnd, nint dispAt) => insnEnd + (_exe != null ? _exe.Int32At(dispAt) : *(int*)dispAt);

    private void InstallGun(nint g)
    {
        try
        {
            _wp = Rel(g + 11, g + 7);
            _bonus = Rel(g + 18, g + 14);
            _ya = Rel(g + 28, g + 24);
            if (Rel(g + 35, g + 31) != _xa) { _log("gun routine doesn't match the weapon routine - guns keep WP x WP.", true); return; }
            _modifiers = _hooks.CreateWrapper<VoidFn>((long)Rel(g + 40, g + 36), out _);
            _critical = _hooks.CreateWrapper<VoidFn>((long)Rel(g + 45, g + 41), out _);
            _damage = _hooks.CreateWrapper<VoidFn>((long)Rel(g + 54, g + 50), out _);
            _gunHook = _hooks.CreateHook<VoidFn>(_gunFn = OnGun, (long)g).Activate();
            _log(DamageCore.On ? $"guns: WP x ({CoreGunBase} + 0.15 x level), then the damage core (hook at 0x{g - _base:X})."
                               : $"guns: WP x ({GunBase} + level/{GunLevelDivisor}) (hook at 0x{g - _base:X}).", false);
        }
        catch (Exception e) { _log($"gun hook failed ({e.Message}) - guns keep WP x WP.", true); }
    }

    private void InstallAxeFlail(nint w, nint itemData)
    {
        try
        {
            _itemData = _hooks.CreateWrapper<ItemDataFn>((long)itemData, out _);
            s_itemData = _itemData; s_weaponId = _weaponId;
            _xaHook = _hooks.CreateHook<VoidFn>(_xaFn = OnWeaponXa, (long)w).Activate();
            _log(DamageCore.On ? $"weapon stat by family (damage core): PA; MA; (PA+MA)/2; PA x (Brave+{CoreBraveAdd})/{CoreBraveDiv}; guns and crossbows {CoreGunBase} + 0.15 x level (hook at 0x{w - _base:X})."
                               : $"axes 75-100% of PA, flails 50-100%, fists PA x (Brave + {FistBraveAdd}) / {FistDivisor} (hook at 0x{w - _base:X}).", false);
        }
        catch (Exception e) { _log($"axe/flail hook failed ({e.Message}) - they keep 1..PA.", true); }
    }

    private void InstallProc(nint p)
    {
        try
        {
            _bypass = Rel(p + 13, p + 8);
            _result = Rel(p + 25, p + 21);
            _abilityId = Rel(p + 39, p + 35);
            _defender = Rel(p + 48, p + 44);
            if (Rel(p + 0x3B, p + 0x37) != _attacker) { _log("proc check doesn't match the weapon routine - status procs stay 19%.", true); return; }
            _formula = _xa + 0x18; // the calc block: formula id at XA + 0x18, the ability's X at XA + 0x2D
            _x = _xa + 0x2D;
            _roll = _hooks.CreateWrapper<RollFn>((long)Rel(p + 0x57, p + 0x53), out _);
            _procHook = _hooks.CreateHook<IntFn>(_procFn = OnProc, (long)p).Activate();
            _log($"Geomancy procs: min({ProcCap}, X + {ProcPaFactor} x PA) (hook at 0x{p - _base:X}).", false);
        }
        catch (Exception e) { _log($"proc hook failed ({e.Message}) - status procs stay 19%.", true); }
    }

    private void InstallProcStack(ExeImage exe)
    {
        nint t = exe.Find(StatusTableSig);
        if (t == 0 || _procClear == null || _procHook == null) { _log("weapon status table not found - extra statuses (Mage Masher Poison) off.", true); return; }
        _statusTable = (byte*)(_base + *(int*)(t + 20));
        _statusSlot = (byte*)(_abilityId + 0x38); // 0x7B0778 + 0x38 = 0x7B07B0, the hit's status record
        if (ProcStackOn) _log($"spell + status TEST ON: {string.Join(", ", ExtraStatus.Select(e => $"weapon {e.Key} + status record {e.Value.rec} at {e.Value.chance}%"))}.", false);
    }

    /// <summary>2.37.0 (Regabond, 2026-12-29): the Mage Masher keeps its MP drain (formula 47, which has no status step) and
    /// also rolls Poison 19% on a landed hit, with the weapon status record the Dagger uses (22), applied by the same
    /// status step as the extra-status code below.</summary>
    private const string MageMasherFormulaSig = "48 83 EC 28 E8 ?? ?? ?? ?? 85 C0 75 34 48 8B 05 ?? ?? ?? ?? 0F B6 48 3E 0F B6 05 ?? ?? ?? ?? " +
        "66 89 05 ?? ?? ?? ?? 66 89 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 83 C4 28 C3 CC CC " +
        "48 83 EC 28 E8 ?? ?? ?? ?? 85 C0 75 34";
    private const ushort MageMasher = 4; private const byte PoisonRecord = 22;
    private IHook<VoidFn>? _f47Hook; private VoidFn? _f47Fn;
    private void InstallMageMasher(ExeImage exe)
    {
        if (_statusTable == null) return;
        nint f = exe.Find(MageMasherFormulaSig);
        if (f == 0) { _log("formula 47 not found - the Mage Masher keeps no Poison.", true); return; }
        _f47Hook = _hooks.CreateHook<VoidFn>(_f47Fn = OnFormula47, (long)f).Activate();
        _log($"Mage Masher: MP drain + Poison {DefaultProc}% (hook at 0x{f - _base:X}).", false);
    }

    private void OnFormula47()
    {
        _f47Hook!.OriginalFunction();
        try
        {
            if (*(ushort*)_weaponId != MageMasher || *(byte*)_formula != 47) return;
            byte* r = *(byte**)_result;
            if (r == null || r[0] == 0) return;
            RollStatusRecord(PoisonRecord, DefaultProc, "Mage Masher Poison");
        }
        catch { }
    }

    private void RollStatusRecord(byte rec, int chance, string what)
    {
        bool landed = _roll!(100, ScaleByTargetBrave(chance)) == 0;
        if (landed)
        {
            byte* save = stackalloc byte[6];
            for (int k = 0; k < 6; k++) { save[k] = _statusSlot[k]; _statusSlot[k] = _statusTable[rec * 6 + k]; }
            try { _procClear!(); }
            finally { for (int k = 0; k < 6; k++) _statusSlot[k] = save[k]; }
        }
        if (BattleLog.On) LogAction($"{what}: status record {rec} ({chance}%) {(landed ? "landed" : "missed")}");
    }

    /// <summary>After a formula-2 weapon's hit (its spell decision is separate), rolls the weapon's extra status.</summary>
    private void ExtraStatusRoll()
    {
        if (_statusTable == null || *(byte*)_formula != 2) return;
        ushort w = *(ushort*)_weaponId;
        if (!ExtraStatus.TryGetValue(w, out var e)) return;
        bool landed = _roll!(100, ScaleByTargetBrave(e.chance)) == 0;
        if (landed)
        {
            byte* save = stackalloc byte[6];
            for (int k = 0; k < 6; k++) { save[k] = _statusSlot[k]; _statusSlot[k] = _statusTable[e.rec * 6 + k]; }
            try { _procClear!(); }
            finally { for (int k = 0; k < 6; k++) _statusSlot[k] = save[k]; }
        }
        if (BattleLog.On) LogAction($"extra status record {e.rec} ({e.chance}%) {(landed ? "landed" : "missed")}");
    }

    private void InstallGunProc(ExeImage exe, nint p)
    {
        try
        {
            nint d = exe.Find(WeaponDamageSig), c = exe.Find(ProcClearSig);
            if (d == 0 || c == 0 || _gunHook == null || Rel(d + 0x3D, d + 0x39) != _result || Rel(d + 0x5A, d + 0x56) != p)
            { _log("gun proc step not found - the Stoneshooter keeps no on-hit status.", true); return; }
            _elementByte = Rel(d + 0x31, d + 0x2D);
            _element = _hooks.CreateWrapper<ByteFn>((long)Rel(d + 0x36, d + 0x32), out _);
            _finalize = _hooks.CreateWrapper<VoidFn>((long)Rel(d + 0x51, d + 0x4D), out _);
            _procCall = _hooks.CreateWrapper<IntFn>((long)p, out _);
            _procClear = _hooks.CreateWrapper<VoidFn>((long)c, out _);
            _log($"gun procs: item(s) {string.Join(", ", ProcGuns)} get their on-hit status at {DefaultProc}%.", false);
        }
        catch (Exception e) { _log($"gun proc step failed ({e.Message}) - the Stoneshooter keeps no on-hit status.", true); _procCall = null; }
    }

    private void InstallHitRoll(nint h)
    {
        try
        {
            if (Rel(h + 13, h + 9) != _result) { _log("hit roll doesn't match - target Brave doesn't change status chances.", true); return; }
            _hitHook = _hooks.CreateHook<VoidFn>(_hitFn = OnHitRoll, (long)h).Activate();
            _log($"target Brave changes Berserk/Charm/Traitor and Sleep/Confuse/Doom chances (hook at 0x{h - _base:X}).", false);
        }
        catch (Exception e) { _log($"hit roll hook failed ({e.Message}).", true); }
    }

    // 2.10 (Regabond): the boost step after XA (0x306E34) doubles XA for Doublehand, then Attack Boost x4/3, then Brawler x1.5
    // on bare hands. A hook in front pre-scales XA so that Doublehand comes out x1.5 and Brawler grows with level, from
    // x1.5 to x(1.5 + level/100) (about x2.5 at Lv99). Brawler is the Monk's innate support (attacker +0x9A bit 0x20).
    private const string BoostSig = "48 83 EC 28 8A 05 ?? ?? ?? ?? 24 05 3C 04 75 1C 80 3D ?? ?? ?? ?? 00 74 13 0F B7 15 ?? ?? ?? ?? 66 03 D2";
    public const int DoublehandPercent = 150;
    private IHook<VoidFn>? _boostHook; private VoidFn? _boostFn;
    private nint _bFlags, _bTwoHands, _bXa, _bAttacker, _bWeapon;
    private void InstallBoost(nint b)
    {
        try
        {
            if (_exe!.ByteAt(b + 0x33) != 0x4C || _exe.ByteAt(b + 0x34) != 0x8B || _exe.ByteAt(b + 0x5F) != 0x66 || _exe.ByteAt(b + 0x60) != 0x83)
            { _log("damage boost step doesn't match - Brawler stays x1.5, Doublehand x2.", true); return; }
            _bFlags = Rel(b + 10, b + 6); _bTwoHands = Rel(b + 23, b + 18); _bXa = Rel(b + 32, b + 28);
            _bAttacker = Rel(b + 0x3A, b + 0x36); _bWeapon = Rel(b + 0x67, b + 0x62);
            if (_bXa != _xa) { _log("damage boost step reads another XA - Brawler stays x1.5, Doublehand x2.", true); return; }
            _boostHook = _hooks.CreateHook<VoidFn>(_boostFn = OnBoost, (long)b).Activate();
            _log($"Doublehand x{DoublehandPercent / 100.0:0.0#}; Brawler {(DamageCore.On ? "x1.5 (the game's)" : "x1.5 rising to x2.5 at Lv99")} (hook at 0x{b - _base:X}).", false);
        }
        catch (Exception e) { _log($"damage boost hook failed ({e.Message}).", true); }
    }

    private void OnBoost()
    {
        try
        {
            short* xa = (short*)_bXa;
            int v = *xa;
            if ((*(byte*)_bFlags & 5) == 4 && *(byte*)_bTwoHands != 0)
                v = v * DoublehandPercent / 200; // the game doubles it next
            byte* a = *(byte**)_bAttacker;
            if (!DamageCore.On && *(ushort*)_bWeapon == 0 && a != null && (a[0x9A] & 0x20) != 0)
            {
                int lv = Math.Clamp((int)a[0x29], 1, 99);
                v = v * (150 + lv) / 150; // the game's x1.5 follows: x(1.5 + level/100) in all
            }
            if (v != *xa) *xa = (short)Math.Max(1, v);
        }
        catch { }
        short before = BattleLog.On ? *(short*)_bXa : (short)0;
        _boostHook!.OriginalFunction();
        // 2.10.8: the final XA after Doublehand / Attack Boost / Brawler (the "action:" line is written before them)
        try
        {
            if (BattleLog.On && *(short*)_bXa != before)
            {
                byte* a = *(byte**)_bAttacker;
                BattleLog.Write($"boost: {BattleLog.Unit(a)} XA {before} -> {*(short*)_bXa} (Doublehand, Attack Boost, Brawler{(a != null && (a[0x9A] & 0x20) != 0 && *(ushort*)_bWeapon == 0 ? $" Lv{a[0x29]}" : "")})");
            }
        }
        catch { }
    }

    private void InstallHitSum(nint z)
    {
        try
        {
            if (Rel(z + 14, z + 9) != _abilityId || Rel(z + 21, z + 17) != _xa) { _log("hit sum doesn't match - Talk skills keep MA.", true); return; }
            _zodiacHook = _hooks.CreateHook<VoidFn>(_zodiacFn = OnHitSum, (long)z).Activate();
            _log($"Insult/Condemn use Brave, Entice low Brave (hook at 0x{z - _base:X}).", false);
        }
        catch (Exception e) { _log($"hit sum hook failed ({e.Message}) - Talk skills keep MA.", true); }
    }

    /// <summary>Formula 42 has XA = MA (zodiac applied) here: for the Brave Talk skills, XA becomes a Brave value.</summary>
    private void OnHitSum()
    {
        if (*(byte*)_formula == FormulaTalk)
        {
            ushort id = *(ushort*)_abilityId;
            byte* atk = *(byte**)_attacker;
            if (atk != null && (id == Entice || TalkOnBrave.Contains(id)))
            {
                int brave = atk[0x2B];
                *(short*)_xa = (short)((id == Entice ? 100 - brave : brave) / 5);
                if (BattleLog.On) BattleLog.Write($"talk: ability {id} by {BattleLog.Unit(atk)}: XA from Brave {brave} = {*(short*)_xa}");
            }
        }
        _zodiacHook!.OriginalFunction();
    }

    private void OnHitRoll()
    {
        short* chance = (short*)(*(byte**)_result + 6);
        int c = *chance;
        if (c > 0 && c < 100)
        {
            *chance = (short)ScaleByTargetBrave(c);
            if (BattleLog.On && *chance != c)
                BattleLog.Write($"target Brave: ability {*(ushort*)_abilityId} on {BattleLog.Unit(*(byte**)_defender)}: {c}% -> {*chance}%");
        }
        _hitHook!.OriginalFunction();
    }

    /// <summary>Berserk/Doom/Confuse land more on brave targets, Charm/Traitor/Sleep less (by the target's Brave).</summary>
    private int ScaleByTargetBrave(int chance)
    {
        ushort id = *(ushort*)_abilityId;
        bool bravado = RisesWithBrave.Contains(id), fear = FallsWithBrave.Contains(id);
        if (!bravado && !fear) return chance;
        byte* def = *(byte**)_defender;
        if (def == null) return chance;
        int brave = Math.Clamp((int)def[0x2B], 0, 100);
        // Regabond: x80% at Brave 70, x60% / x100% at the ends of the Brave range (Brave 0 and 100), linear in between.
        int rise = brave <= AverageBrave ? 20 * brave / AverageBrave - 20 : (brave - AverageBrave) * 2 / 3; // -20..+20
        int pct = Math.Clamp(80 + (bravado ? rise : -rise), 60, 100);
        return Math.Clamp(chance * pct / 100, 1, 100);
    }

    /// <summary>The game's proc check, step for step; only the chance differs.</summary>
    private int OnProc()
    {
        ushort* flags = (ushort*)(*(byte**)_result + 0x12);
        int bypass = *(int*)_bypass;
        // Wizard's Rod (Regabond, 2.17.0): casts Firaga, Thundaga or Blizzaga. Formula 2 reads the spell from the weapon
        // option byte ([0x7B077D], ability id + 5) after this check, so the pick goes there; it comes from the hit's
        // damage, not a new random draw, so the game's own draws stay as they were.
        if (*(byte*)_formula == 2 && *(ushort*)_weaponId == WizardsRod)
        {
            byte[] spells = GearEffects.On || DamageCore.On ? WizardsRodTier1 : WizardsRodSpells; // the cantrip is always tier 1 (step 3, 2.35.0)
            *(byte*)(_abilityId + 5) = spells[Math.Max(0, Damage()) % spells.Length];
        }
        // MR12 (Regabond 2027-01-02): the Behemoths' Heave always knocks the target back and no longer rolls its KO. The
        // game's own knockback step does the push and its checks, as for flails.
        if (bypass != 2 && HeaveOn && _knockback != null && *(ushort*)_abilityId == Heave)
        {
            _knockback();
            if (BattleLog.On) LogAction("Heave knockback (100%, no KO)");
            return 1;
        }
        if (bypass != 2 && GearEffects.On && _knockback != null && IsFlailAttack())
        {
            // Flails knock the target back 40% of the time instead of casting Rush (Regabond, 2026-12-28). The game's own
            // knockback step (the one a critical runs) does the push and its checks. 2.37.0: every flail knocks back
            // (Flail of Flame too, which has no status now); the Scorpion Tail then still rolls its Poison.
            int kb = *(ushort*)_weaponId == Vesper ? VesperKnockback : FlailKnockback; // B12 (2026-12-31): Vesper 80%
            bool push = _roll!(100, kb) == 0;
            if (push) _knockback();
            if (BattleLog.On) LogAction($"flail knockback {kb}% {(push ? "rolled" : "missed")}");
            if (bypass == 0 && !StatusFlails.Contains(*(ushort*)_weaponId)) return 1;
        }
        if (bypass == 0)
        {
            int chance;
            if (*(ushort*)_abilityId == 0xDB) // Crushing Blow: attacker MA - defender MA + 45; below 0 skips the roll
            {
                chance = (*(byte**)_attacker)[0x3F] - (*(byte**)_defender)[0x3F] + 45;
                if (chance < 0) return (*flags & 0x200) != 0 ? 0 : 1;
            }
            else
            {
                chance = ProcChance();
                if (MagicGunChance(out int faith)) chance = faith;
                else if (!ProcFromX.Contains(*(byte*)_formula)) chance = ScaleByTargetBrave(chance); // Geomancy is exempt (Regabond)
            }
            bool landed = _roll!(100, chance) == 0;
            if (landed) *flags |= 0x200;
            if (BattleLog.On) LogAction($"proc {chance}% {(landed ? "landed" : "missed")}");
        }
        else if (BattleLog.On) LogAction(bypass == 2 ? "proc skipped" : "no proc roll");
        if (bypass == 2) return 0;
        if (bypass == 0 && ProcStackOn) ExtraStatusRoll();
        return (*flags & 0x200) != 0 ? 0 : 1;
    }

    public const int FistBraveAdd = 40, FistDivisor = 30;
    public const int ProcPaFactor = 5, ProcCap = 80, AxeFlailProc = 50, RodStaffCast = 100, GoldenStaffCast = 25;
    private const ushort GoldenStaff = 64, WizardsRod = 56;
    private static readonly byte[] WizardsRodSpells = { 18, 22, 26 }; // Firaga, Thundaga, Blizzaga
    private static readonly byte[] WizardsRodTier1 = { 16, 20, 24 }; // Fire, Thunder, Blizzard
    public const int FlailKnockback = 40, VesperKnockback = 80;
    private const ushort Vesper = 273, Francisca = 265;
    private VoidFn? _knockback;
    private const string KnockbackSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 BD 01 00 00 00 40 38 2D ?? ?? ?? ?? " +
                                        "0F 85 ?? ?? ?? ?? 48 8B 35 ?? ?? ?? ??";

    private static readonly HashSet<ushort> StatusFlails = new() { 69, 70 }; // Morning Star (Immobilize, 2026-12-31), Scorpion Tail (Poison, 2026-12-29): knockback and their status
    private const ushort Heave = 331;
    /// <summary>MR12 Heave knockback; Tests\\noheaveknockback.txt turns it off (set in Mod).</summary>
    public static bool HeaveOn = true;

    private bool IsFlailAttack()
    {
        byte f = *(byte*)_formula;
        ushort id = *(ushort*)_weaponId;
        return (f == 1 || f == 2) && id != 0 && id < 0xFF && _itemData != null && *(byte*)(_itemData(id) + 5) == TypeFlail;
    }

    private int Damage() { byte* r = *(byte**)_result; return r == null ? -1 : *(short*)(r + 6); }

    /// <summary>Battle log: one line per formula that reaches the proc check (weapon hits, Geomancy, status skills...).</summary>
    private void LogAction(string proc)
    {
        byte f = *(byte*)_formula;
        string weapon = f is 1 or 2 ? $" weapon {*(ushort*)_weaponId}" : "";
        BattleLog.Write($"action: {BattleLog.Unit(*(byte**)_attacker)} -> {BattleLog.Unit(*(byte**)_defender)} ability {*(ushort*)_abilityId} " +
                        $"formula {f}{weapon}; XA {*(short*)_xa} x YA {*(short*)(_xa + 2)}, damage {Damage()}; {proc}");
    }

    private bool MagicGunChance(out int chance)
    {
        chance = 0;
        if (*(byte*)_formula != 2 || !MagicGuns.Contains(*(ushort*)_weaponId)) return false;
        byte* a = *(byte**)_attacker;
        chance = a == null ? DefaultProc : a[0x2D] / MagicGunFaithDivisor;
        return true;
    }

    /// <summary>Flail weapon attacks: 50%. Rod/staff spell casts (formula 2): 100%. Formula 36 (Geomancy) with X set: min(ProcCap, X + ProcPaFactor x PA). Otherwise the game's 19%.</summary>
    private int ProcChance()
    {
        byte f = *(byte*)_formula;
        if ((f == 1 || f == 2) && _itemData != null)
        {
            byte type = *(byte*)(_itemData((ushort)*(ushort*)_weaponId) + 5);
            if (type == 9) return AxeFlailProc; // flails cast Rush (Regabond: 50%); axes cleave instead (AxeCleave, 2.19.0)
            if (f == 2 && *(ushort*)_weaponId == GoldenStaff) return GoldenStaffCast; // Holy stays a chance (Regabond, 2.15.0)
            if (f == 2 && (type == 7 || type == 8)) return RodStaffCast; // rods and staves always cast their spell (Regabond, 2.14.0)
        }
        byte x = *(byte*)_x;
        if (x == 0 || !ProcFromX.Contains(f)) return DefaultProc;
        byte* atk = *(byte**)_attacker;
        return Math.Min(ProcCap, x + ProcPaFactor * (atk == null ? 0 : atk[0x3E]));
    }

    /// <summary>Replaces formula 3's routine: the same steps, with XA = base + level/divisor (+ the game's bonus).</summary>
    private void OnGun()
    {
        byte* attacker = *(byte**)_attacker;
        if (attacker == null) { _gunHook!.OriginalFunction(); return; }
        byte wp = *(byte*)_wp;
        *(short*)_ya = wp;
        *(short*)_xa = DamageCore.On ? (short)ChargedStat(CoreGunStat(attacker[0x29]), *(byte*)_bonus)
                                     : (short)(GunBase + attacker[0x29] / GunLevelDivisor + *(byte*)_bonus);
        _modifiers!(); // Attack Boost, Defense Boost, Protect, zodiac... as for any weapon
        _critical!();
        _damage!();    // XA x YA
        if (BattleLog.On)
            BattleLog.Write($"gun: {BattleLog.Unit(attacker)} -> {BattleLog.Unit(*(byte**)_defender)} weapon {*(ushort*)_weaponId} " +
                            $"WP {wp} x {GunBase + attacker[0x29] / GunLevelDivisor + *(byte*)_bonus}; after modifiers XA {*(short*)_xa} x YA {*(short*)_ya} = damage {Damage()}");
        if (_procCall != null && ProcGuns.Contains(*(ushort*)_weaponId))
        {
            _element!(*(byte*)_elementByte);
            if (**(byte**)_result != 0)
            {
                _finalize!();
                if (_procCall() == 0) _procClear!();
            }
        }
    }

    /// <summary>After the game's roll of 1..PA, maps it evenly onto lo..PA. Uses no extra random draw.</summary>
    /// <summary>Default since 2.36.0 (Tests\nodwpenalty.txt turns it off): each hit of a Dual Wield attack (the strike count at 0x7B0762 is 2)
    /// does x DualWieldPercent / 100. Regabond asked whether this can be done (2026-12-28); not decided.</summary>
    public static bool DwPenaltyOn;
    public const int DualWieldPercent = 80, StrikeCountRva = 0x7B0762;

    private void OnWeaponXa()
    {
        OnWeaponXaInner();
        if (!DwPenaltyOn || *(byte*)(_base + StrikeCountRva) != 2) return;
        short before = *(short*)_xa;
        *(short*)_xa = (short)Math.Max(1, (before * DualWieldPercent + 50) / 100);
        if (BattleLog.On) BattleLog.Write($"dual wield: XA {before} -> {*(short*)_xa} ({DualWieldPercent}%)");
    }

    private static ItemDataFn? s_itemData;
    private static nint s_weaponId;
    /// <summary>The weapon type (item data +5) of the weapon in the current action, -1 if unknown (DamageCore's spread).</summary>
    internal static ushort WeaponIdNow() => s_weaponId == 0 ? (ushort)0 : *(ushort*)s_weaponId;
    internal static int WeaponTypeNow()
    {
        if (s_itemData == null || s_weaponId == 0) return -1;
        ushort id = *(ushort*)s_weaponId;
        return id == 0 ? 0 : *(byte*)(s_itemData(id) + 5);
    }

    // Core 3.0 (DamageCore): the family stat as XA; YA stays the weapon power. The finish step then applies x0.65 x spread.
    public const int CoreBraveAdd = 130, CoreBraveDiv = 200, CoreFistPower = 3; // fists x3, Brawler's x1.5 -> 4.5
    // N3 M1 (Regabond 2026-12-30): monsters (unit +6 bit 0x20) hit with a natural weapon of power 5.5 instead of the fist's 3,
    // with their PA raised to about 110% of a human's (JobData). A Squire of the same level then takes about 6 attacks.
    public const int MonsterFistPower10 = 55;
    /// <summary>The bare-hand XA: PA x (Brave + 130) / 200 x power / 2 (YA 2); power 3, or 5.5 for monsters.</summary>
    public static int FistXa(byte* a)
    {
        int p10 = (a[6] & 0x20) != 0 ? MonsterFistPower10 : CoreFistPower * 10;
        return Math.Max(1, a[0x3E] * (a[0x2B] + CoreBraveAdd) * p10 / (CoreBraveDiv * 20));
    }
    public const int CoreGunBase = 5, CoreGunPerLv20 = 3;                       // guns and crossbows: 5 + 0.15 x level
    private const byte TypeKnife = 1, TypeNinja = 2, TypeKnightSword = 4, TypeKatana = 5, TypeCrossbow = 11, TypeBow = 12,
                       TypeStar = 32, TypeBomb = 33, TypeFellSword = 35;
    public static int CoreGunStat(int level) => CoreGunBase + level * CoreGunPerLv20 / 20;

    /// <summary>Sets XA for the core and returns true; false leaves the game's XA (types whose vanilla stat is already
    /// the family stat: PA for swords, spears; MA for staves, poles; (PA+MA)/2 for books, harps, cloths).</summary>
    private bool CoreXa(ushort id, byte* a)
    {
        int pa = a[0x3E];
        if (id == 0 || (_itemData != null && *(byte*)(_itemData(id) + 5) == 0))
        {
            *(short*)_xa = (short)FistXa(a);
            *(short*)(_xa + 2) = 2;
            return true;
        }
        if (Spellblades.Contains(id)) { *(short*)_xa = (short)((pa + a[0x3F]) / 2); return true; }
        byte type = *(byte*)(_itemData!(id) + 5);
        short v;
        switch (type)
        {
            case TypeKnife: case TypeNinja: case TypeBow: case TypeStar:
            case TypeAxe: case TypeFlail: case TypeBag: v = (short)pa; break;
            case TypeKnightSword: case TypeKatana: case TypeFellSword: v = (short)(pa * (a[0x2B] + CoreBraveAdd) / CoreBraveDiv); break;
            case TypeGun: case TypeCrossbow: v = (short)CoreGunStat(a[0x29]); break;
            case TypeRod: v = a[0x3F]; break; // P11 (Regabond 2027-01-02): every rod scales on MA (the plain Rod and Dragon Rod are WP 1; the spell rods' hit is 1 anyway)
            case TypeBomb: v = (short)ThrowAim.BombStat(a[0x29]); break; // N2 / AT3: if a bomb ever resolves on a weapon formula
            default: return false;
        }
        *(short*)_xa = Math.Max((short)1, v);
        HalfIfPierced(id);
        if (type == TypeAxe && id != Francisca && _defender != 0) // step 3 (2.35.0): the cleave's side tiles take half, allies too; B1c (2026-12-31): Francisca hits them in full
        {
            byte* d = *(byte**)_defender;
            if (d != null && AxeCleave.MainX >= 0 && (d[0x4F] != AxeCleave.MainX || d[0x50] != AxeCleave.MainY))
            {
                *(short*)_xa = (short)Math.Max(1, (*(short*)_xa + 1) / 2);
                if (BattleLog.On) BattleLog.Write($"axe side tile: {BattleLog.Unit(d)} takes half (XA {*(short*)_xa})");
            }
        }
        return true;
    }

    /// <summary>B1k (2026-12-31): a unit hit by a Sagittarius Attack off the chosen tile (the tile behind) takes half.</summary>
    private void HalfIfPierced(ushort id)
    {
        if (id != Sagittarius || _defender == 0 || AxeCleave.PierceX < 0) return;
        byte* d = *(byte**)_defender;
        if (d == null || (d[0x4F] == AxeCleave.PierceX && d[0x50] == AxeCleave.PierceY)) return;
        *(short*)_xa = (short)Math.Max(1, (*(short*)_xa + 1) / 2);
        if (BattleLog.On) BattleLog.Write($"sagittarius pierce: {BattleLog.Unit(d)} behind the target takes half (XA {*(short*)_xa})");
    }
    private const ushort Sagittarius = 274;

    private void OnWeaponXaInner()
    {
        _xaHook!.OriginalFunction();
        ushort id = *(ushort*)_weaponId;
        if (DamageCore.On)
        {
            byte* ca = *(byte**)_attacker;
            if (ca != null) CoreXa(id, ca);
            ChargeAsPercent();
            return;
        }
        if (id == 0 || (_itemData != null && *(byte*)(_itemData(id) + 5) == 0))
        {
            // Bare hands (Regabond, 2026-12-21): PA x (Brave + 40) / 30 instead of PA x PA x Brave/100, so fists grow
            // linearly with PA like weapons. Written as XA = PA x (Brave + 40) / 60 and YA = 2 (YA sits right after
            // XA), so Martial Arts (+50%) and Attack Boost, which raise XA afterwards, keep their full effect.
            byte* a = *(byte**)_attacker;
            if (a != null)
            {
                *(short*)_xa = (short)Math.Max(1, a[0x3E] * (a[0x2B] + FistBraveAdd) / (FistDivisor * 2));
                *(short*)(_xa + 2) = 2;
            }
            return;
        }
        if (Spellblades.Contains(id))
        {
            byte* a = *(byte**)_attacker;
            if (a != null) *(short*)_xa = (short)((a[0x3E] + a[0x3F]) / 2);
            return;
        }
        HalfIfPierced(id);
        byte type = *(byte*)(_itemData!(id) + 5);
        if (type == TypeGun) // guns on a weapon formula (magic guns): the same multiplier as the gun routine; YA is WP
        {
            byte* g = *(byte**)_attacker;
            if (g != null) *(short*)_xa = (short)(GunBase + g[0x29] / GunLevelDivisor);
            return;
        }
        if (type != TypeAxe && type != TypeFlail && type != TypeBag) return;
        byte* attacker = *(byte**)_attacker;
        if (attacker == null) return;
        int pa = attacker[0x3E];
        if (pa < 2) return;
        int roll = *(short*)_xa;
        *(short*)_xa = (short)Narrow(roll, pa, type == TypeAxe);
        if (type == TypeAxe && id != Francisca && GearEffects.On && _defender != 0)
        {
            // 2.31.0 test (Regabond's card, 2026-12-28: "Full target, 50% sides"): a unit not on the chosen tile takes half.
            byte* d = *(byte**)_defender;
            if (d != null && AxeCleave.MainX >= 0 && (d[0x4F] != AxeCleave.MainX || d[0x50] != AxeCleave.MainY))
            {
                *(short*)_xa = (short)Math.Max(1, (*(short*)_xa + 1) / 2);
                if (BattleLog.On) BattleLog.Write($"axe side tile: {BattleLog.Unit(d)} takes half (XA {*(short*)_xa})");
            }
        }
    }

    /// <summary>N2 (2026-12-30): Aim's +K (1, 2, 3, 4, 5, 7, 10, 20) counts as +10% per point of the attack stat instead of
    /// +K flat, so Charge +20 is 3x an attack at every level. Flat +K was 4.3x at Lv10 and 2.7x at Lv50 with a bow; 3x
    /// is vanilla's ratio for a mid-game Archer, the same rule as Jump.</summary>
    public const int ChargePercentPerPoint = 10;
    /// <summary>+20 comes only from ability 413, which yuz's Overwatch mod turns into Overwatch (a normal Attack, "no Aim
    /// power"): never touched, so Overwatch behaves exactly as its author made it.</summary>
    public const int OverwatchBonus = 20;
    public static int ChargedStat(int stat, int k) => k <= 0 || k >= OverwatchBonus ? stat + Math.Max(0, k) : Math.Max(1, stat * (100 + k * ChargePercentPerPoint) / 100);

    /// <summary>The weapon formulas add the charge byte to XA right after this routine: set XA so that XA + K equals the
    /// charged stat.</summary>
    private void ChargeAsPercent()
    {
        if (_bonus == 0) return;
        int k = *(byte*)_bonus;
        if (k <= 0 || k >= OverwatchBonus) return; // 413 / Overwatch: the game's own value
        int xa = *(short*)_xa;
        *(short*)_xa = (short)(ChargedStat(xa, k) - k);
        if (BattleLog.On) BattleLog.Write($"charge: +{k} as +{k * ChargePercentPerPoint}%: XA {xa} -> {ChargedStat(xa, k)} after the game adds {k}");
    }

    /// <summary>Roll 1..pa -> lo..pa, lo = 3/4 PA (axes) or 1/2 PA (flails), rounded.</summary>
    public static int Narrow(int roll, int pa, bool axe)
    {
        if (pa < 2) return roll;
        int lo = Math.Max(1, axe ? (pa * 3 + 2) / 4 : (pa + 1) / 2);
        int v = lo + ((Math.Clamp(roll, 1, pa) - 1) * (pa - lo) + (pa - 1) / 2) / (pa - 1);
        return Math.Clamp(v, lo, pa);
    }
}
