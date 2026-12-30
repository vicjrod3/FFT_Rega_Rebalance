using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.39.1, option 6 (Regabond 2026-12-29): Speed no longer drives Ninja Throw or the Aimed Shots.
/// <list type="bullet">
/// <item>Throw (formula 99, vanilla Speed x WP): PA x WP, and the damage core scales it (x0.65 x spread) like a weapon.</item>
/// <item>Bombs (N2 / AT3, Regabond 2026-12-30): a thrown bomb (item type 33: Throw Bombs 393 or a Ninja's Throw) uses
/// <see cref="BombStat"/> (the thrower's level only, never PA or MA) in place of PA. It follows our PA growth curve,
/// so a bomb takes about 6.2-7.1 hits on a same-level Squire at every level, whoever throws it. Element and procs are
/// the bomb's own.</item>
/// <item>Aimed Shot (formula 63, Leg Shot / Arm Shot, vanilla hit Speed + X): hit = the equipped weapon's family stat
/// (the one the core uses for its damage: PA; MA for staves and poles; (PA+MA)/2 for books, instruments and cloths;
/// PA x (Brave+130)/200 for knight swords, katanas and fell swords; 5 + 0.15 x level for guns and crossbows) + X.</item>
/// </list>
/// How: both routines read the caster's Speed byte (+0x40) once, as XA. The hook puts the new stat in that byte while
/// the game's own routine runs and puts Speed back right after (nothing else in them reads Speed), so every other step
/// (Doublehand, Attack Boost, Protect, zodiac, the catch reaction, forecasts) is the game's own. Once per resolved
/// target, no per-frame work.
/// </summary>
internal sealed unsafe class ThrowAim
{
    public static bool On = true;
    private const string AimSig = "48 83 EC 28 48 8B 05 ?? ?? ?? ?? 0F B6 48 40 0F B6 05 ?? ?? ?? ?? 66 89 05 ?? ?? ?? ?? 66 89 0D ?? ?? ?? ?? " +
                                  "E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8B 05";
    private const string ThrowSig = "48 83 EC 28 E8 ?? ?? ?? ?? 4C 8B 1D ?? ?? ?? ?? 85 C0 75 75 48 8B 05 ?? ?? ?? ?? 80 78 03 5D 74 68";
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";
    private const int USpeed = 0x40, UPa = 0x3E, UMa = 0x3F, UBrave = 0x2B, ULevel = 0x29, URight = 0x20, ULeft = 0x24;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);
    private static IHook<VoidFn>? _aim, _throw; private static VoidFn? _aimFn, _throwFn;
    private static ItemDataFn? _itemData;
    private static byte** _attacker;
    private static ushort* _item;           // g_FormulaBlock +0x0A (0x7B077A): the thrown item
    private const int ItemWordRva = 0x7B077A, TypeBomb = 33;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        if (!On) return;
        nint a = exe.Find(AimSig), t = exe.Find(ThrowSig), i = exe.Find(ItemDataSig);
        if (a == 0 || t == 0 || i == 0) { log($"Throw/Aimed Shot stats: game code not found ({a != 0}{t != 0}{i != 0}) - Speed stays.", true); return; }
        _attacker = (byte**)(a + 0xB + exe.Int32At(a + 7));
        _item = (ushort*)(baseAddress + ItemWordRva);
        _itemData = hooks.CreateWrapper<ItemDataFn>((long)i, out _);
        _aim = hooks.CreateHook<VoidFn>(_aimFn = () => WithSpeed(AimStat, _aim!, "aimed shot"), (long)a).Activate();
        _throw = hooks.CreateHook<VoidFn>(_throwFn = () => WithSpeed(ThrowStat, _throw!, "throw"), (long)t).Activate();
        keep.Add(_aim); keep.Add(_throw);
        log($"Throw: PA x WP (bombs: level stat); Aimed Shot: weapon stat + X (hooks 0x{a - baseAddress:X}, 0x{t - baseAddress:X}).", false);
    }

    private static int PaStat(byte* u) => u[UPa];

    private static int ThrowStat(byte* u) => _item != null && Type(*_item) == TypeBomb ? BombStat(u[ULevel]) : u[UPa];

    /// <summary>The bomb stat: the PA a unit with PA multiplier 95% would have at this level (base 6, growth C 40: the
    /// same rule as tools/formula_curves.py). Lv1 5, Lv30 9, Lv50 12, Lv99 19.</summary>
    public const int BombPaPercent = 95;
    public static int BombStat(int level)
    {
        long raw = 6 * 16384;
        for (int lv = 1; lv < Math.Clamp(level, 1, 99); lv++) raw += raw / (40 + lv);
        return (int)Math.Max(1, raw * BombPaPercent / 1638400);
    }

    private static byte Type(ushort id) => id == 0 || id >= 0xFF ? (byte)0 : *(byte*)(_itemData!(id) + 5);

    private static int AimStat(byte* u)
    {
        ushort w = *(ushort*)(u + URight);
        if (w == 0 || w >= 0xFF) w = *(ushort*)(u + ULeft);
        int pa = u[UPa], ma = u[UMa];
        return Type(w) switch
        {
            8 or 16 => ma,                                          // staves, poles
            13 or 14 or 18 => (pa + ma) / 2,                        // instruments, books, cloths
            4 or 5 or 35 or 0 => pa * (u[UBrave] + WeaponHooks.CoreBraveAdd) / WeaponHooks.CoreBraveDiv, // knight swords, katanas, fell swords, fists
            10 or 11 => WeaponHooks.CoreGunStat(u[ULevel]),         // guns, crossbows
            _ => pa,
        };
    }

    private static void WithSpeed(StatFn stat, IHook<VoidFn> h, string what)
    {
        byte* u = null; byte speed = 0;
        try
        {
            u = *_attacker;
            if (u != null)
            {
                speed = u[USpeed];
                u[USpeed] = (byte)Math.Clamp(stat(u), 1, 255);
                if (BattleLog.On) BattleLog.Write($"{what}: {BattleLog.Unit(u)} uses {u[USpeed]} in place of Speed {speed}");
            }
        }
        catch { u = null; }
        try { h.OriginalFunction(); }
        finally { if (u != null) u[USpeed] = speed; }
    }

    private delegate int StatFn(byte* u);
}
