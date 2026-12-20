using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;
using Reloaded.Memory.SigScan.ReloadedII.Interfaces;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Two battle-code hooks in fft_enhanced.exe (found with capstone; notes in research/damage_code.md):
/// <list type="bullet">
/// <item>Guns (weapon formula 3): damage = WP x (GunBase + attacker level / GunLevelDivisor) instead of WP x WP.</item>
/// <item>Axes and flails: the game's random 1..PA roll is narrowed to 75-100% (axes) or 50-100% (flails) of PA.</item>
/// </list>
/// Every address comes from a byte signature and the functions' own instructions, so nothing is hard-coded. A signature
/// that isn't found leaves that part of the game unchanged and logs it.
/// The game's own random draws are left exactly as they were (same number, same order), so other mods that rely on the
/// battle being deterministic aren't disturbed.
/// </summary>
internal sealed unsafe class WeaponHooks
{
    public const int GunBase = 3, GunLevelDivisor = 5;
    private const byte TypeAxe = 6, TypeFlail = 9;

    // Formula 3's routine: XA = WP + bonus, YA = WP, then modifiers, critical, damage = XA x YA.
    private const string GunSig = "48 83 EC 28 0F B6 0D ?? ?? ?? ?? 0F B6 05 ?? ?? ?? ?? 66 03 C1 66 89 0D ?? ?? ?? ?? " +
                                  "66 89 05 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 83 C4 28 E9";
    // XA by weapon type (PA, (PA+Sp)/2, random 1..PA, ...), shared by weapon formulas 1, 2, 5 and 6.
    private const string WeaponXaSig = "40 53 48 83 EC 20 4C 8B 15 ?? ?? ?? ?? 0F B7 0D ?? ?? ?? ?? 45 0F B6 4A 3E " +
                                       "45 0F B6 5A 3F 41 0F B6 5A 2B E8 ?? ?? ?? ?? 0F B6 48 05 84 C9 75 3B 8B CB 66 44 89 0D";
    // Item id -> item data record (weapon type at +5).
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);

    private readonly IReloadedHooks _hooks;
    private readonly nint _base;
    private readonly Action<string, bool> _log;
    private readonly bool _gunOn, _axeFlailOn;

    private IHook<VoidFn>? _gunHook, _xaHook;
    private VoidFn? _gunFn, _xaFn, _modifiers, _critical, _damage;
    private ItemDataFn? _itemData;
    private nint _wp, _bonus, _xa, _ya, _attacker, _weaponId;

    public WeaponHooks(IStartupScanner scanner, IReloadedHooks hooks, nint baseAddress, bool gun, bool axeFlail,
                       Action<string, bool> log)
    {
        _hooks = hooks; _base = baseAddress; _log = log; _gunOn = gun; _axeFlailOn = axeFlail;
        if (!gun && !axeFlail) return;
        scanner.AddMainModuleScan(WeaponXaSig, r =>
        {
            if (!r.Found) { _log("weapon damage routine not found - guns, axes and flails keep the game's damage.", true); return; }
            nint w = _base + r.Offset;
            _attacker = Rel(w + 13, w + 9);
            _weaponId = Rel(w + 20, w + 16);
            _xa = Rel(w + 0x3A, w + 0x36);
            if (gun) scanner.AddMainModuleScan(GunSig, g => { if (g.Found) InstallGun(_base + g.Offset); else _log("gun routine not found - guns keep WP x WP.", true); });
            if (axeFlail) scanner.AddMainModuleScan(ItemDataSig, i => { if (i.Found) InstallAxeFlail(w, _base + i.Offset); else _log("item lookup not found - axes and flails keep 1..PA.", true); });
        });
    }

    private static nint Rel(nint insnEnd, nint dispAt) => insnEnd + *(int*)dispAt;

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
            _log($"guns: WP x ({GunBase} + level/{GunLevelDivisor}) (hook at 0x{g - _base:X}).", false);
        }
        catch (Exception e) { _log($"gun hook failed ({e.Message}) - guns keep WP x WP.", true); }
    }

    private void InstallAxeFlail(nint w, nint itemData)
    {
        try
        {
            _itemData = _hooks.CreateWrapper<ItemDataFn>((long)itemData, out _);
            _xaHook = _hooks.CreateHook<VoidFn>(_xaFn = OnWeaponXa, (long)w).Activate();
            _log($"axes 75-100% of PA, flails 50-100% (hook at 0x{w - _base:X}).", false);
        }
        catch (Exception e) { _log($"axe/flail hook failed ({e.Message}) - they keep 1..PA.", true); }
    }

    /// <summary>Replaces formula 3's routine: the same steps, with XA = base + level/divisor (+ the game's bonus).</summary>
    private void OnGun()
    {
        byte* attacker = *(byte**)_attacker;
        if (attacker == null) { _gunHook!.OriginalFunction(); return; }
        byte wp = *(byte*)_wp;
        *(short*)_ya = wp;
        *(short*)_xa = (short)(GunBase + attacker[0x29] / GunLevelDivisor + *(byte*)_bonus);
        _modifiers!(); // Attack Boost, Defense Boost, Protect, zodiac... as for any weapon
        _critical!();
        _damage!();    // XA x YA
    }

    /// <summary>After the game's roll of 1..PA, maps it evenly onto lo..PA. Uses no extra random draw.</summary>
    private void OnWeaponXa()
    {
        _xaHook!.OriginalFunction();
        ushort id = *(ushort*)_weaponId;
        if (id == 0) return;
        byte type = *(byte*)(_itemData!(id) + 5);
        if (type != TypeAxe && type != TypeFlail) return;
        byte* attacker = *(byte**)_attacker;
        if (attacker == null) return;
        int pa = attacker[0x3E];
        if (pa < 2) return;
        int roll = *(short*)_xa;
        *(short*)_xa = (short)Narrow(roll, pa, type == TypeAxe);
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
