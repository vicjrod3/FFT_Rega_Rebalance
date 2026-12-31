using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Gear family effects (2.31.0 test; default since 2.36.0, Tests\nogeareffects.txt turns them off): effects Regabond decided on 2026-12-28. The stat part is here;
/// the hit parts are in WeaponHooks and AxeCleave and check <see cref="On"/>.
/// <list type="bullet">
/// <item>Knives and the Ninja Blade: +1 Speed (once, also with two). Giant's Axe and Iron Sword: -1 Speed (2026-12-31).</item>
/// <item>Flails: -1 Speed. Their hit knocks the target back 40% of the time, instead of casting Rush (WeaponHooks).</item>
/// <item>Body armor (item category 23, the "Armor" kind; not clothing or robes): -1 Move, except the Linen Cuirass (2026-12-31).</item>
/// <item>Axes: the units on the two side tiles of the cleave take half damage (WeaponHooks, from AxeCleave's target tile).</item>
/// <item>Wizard's Rod: Fire, Thunder or Blizzard (the rods' cantrip is always the lowest tier).</item>
/// <item>Genji Gloves: Dual Wield (Regabond 2026-12-31). Sets the Dual Wield bit (+0x9A 0x01) of the unit's passive map after the
/// rebuild; every path that rebuilds the map calls this routine afterwards, so the bit follows the gloves.</item>
/// <item>Materia Blade: +30 max MP (B1a, 2026-12-31; weapons have no MP field). Added to max MP (+0x36, cap 999) after the
/// game's rebuild, which starts from the job's MP each call; a unit at full MP stays full.</item>
/// </list>
/// How: item bonuses are unsigned (ItemAttributes adds PA/MA/Speed capped at 255), so a minus can't come from the tables.
/// Unit_ApplyEquipment (0x2779EC) builds the totals (Speed +0x40 = min(base +0x3A + bonus, 50), Move +0x42 after the
/// items' Move bonus); after it returns, the hook adds or takes one from those totals. Every call rebuilds them from the
/// base, so nothing stacks. Called when a unit is built or its equipment changes, never per frame.
/// </summary>
internal sealed unsafe class GearEffects
{
    public static bool On;
    private const byte TypeKnife = 1, TypeFlail = 9, TypeArmor = 23;
    private const int USpeed = 0x40, UMove = 0x42, URight = 0x20, ULeft = 0x24, UBody = 0x1C;
    private const ushort NinjaBlade = 11, IronSword = 21, GiantsAxe = 49, LinenCuirass = 173, MateriaBlade = 32;
    private const int UMp = 0x34, UMaxMp = 0x36, MateriaBladeMp = 30;
    private const ushort GenjiGloves = 216;
    private const int UHandBits = 0x9A; // passive map byte: 0x01 Dual Wield (ability 0x9A bit, research/fft-tic-reference)

    private const string ApplySig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 55 41 56 48 83 EC 20 " +
                                    "66 83 61 3C 00 4C 8D 71 3B FF C2 41 C6 06 00 48 8B D9 E8";
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";

    [Function(CallingConventions.Microsoft)] public delegate nint ApplyFn(byte* unit, int mode, nint extra, nint d); // 2.40.x fix: r8 (extra) must pass through - Unit_ComputeStats adds the word at extra+0x80 to Speed, so a dropped r8 pushed every Speed to the cap 50
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);

    private IHook<ApplyFn>? _hook; private ApplyFn? _fn; private ItemDataFn? _itemData;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        if (!On) return;
        nint a = exe.Find(ApplySig), i = exe.Find(ItemDataSig);
        if (a == 0 || i == 0) { log("gear effects TEST: equipment routine not found - off.", true); return; }
        var g = new GearEffects { _itemData = hooks.CreateWrapper<ItemDataFn>((long)i, out _) };
        g._hook = hooks.CreateHook<ApplyFn>(g._fn = g.OnApply, (long)a).Activate();
        keep.Add(g);
        log($"gear effects TEST ON: knives +1 Speed, flails -1 Speed and knockback 40% (no Rush), body armor -1 Move, axe side tiles x0.5, " +
            $"Wizard's Rod tier 1 (hook at 0x{a - baseAddress:X}).", false);
    }

    private static bool HasGenjiGloves(byte* u)
    {
        for (int i = 0; i < 7; i++) if (*(ushort*)(u + 0x1A + 2 * i) == GenjiGloves) return true;
        return false;
    }

    private byte Type(ushort id) => id == 0 || id >= 0xFF ? (byte)0 : *(byte*)(_itemData!(id) + 5);

    private nint OnApply(byte* u, int mode, nint extra, nint d)
    {
        nint r = _hook!.OriginalFunction(u, mode, extra, d);
        if (u == null) return r;
        byte a = Type(*(ushort*)(u + URight)), b = Type(*(ushort*)(u + ULeft));
        ushort ra = *(ushort*)(u + URight), lb = *(ushort*)(u + ULeft);
        // bland list (Regabond 2026-12-31): the Ninja Blade's Speed +1 counts like a knife's (once, whatever the pair);
        // the heavy Giant's Axe and Iron Sword take one Speed (B7, B14; item bonuses can't be negative)
        bool quick = a == TypeKnife || b == TypeKnife || ra == NinjaBlade || lb == NinjaBlade;
        bool heavy = ra == GiantsAxe || lb == GiantsAxe || ra == IronSword || lb == IronSword;
        int speed = (quick ? 1 : 0) - (a == TypeFlail || b == TypeFlail ? 1 : 0) - (heavy ? 1 : 0);
        if (speed != 0) u[USpeed] = (byte)Math.Clamp(u[USpeed] + speed, 1, 50);
        ushort body = *(ushort*)(u + UBody);
        if (Type(body) == TypeArmor && body != LinenCuirass && u[UMove] > 1) u[UMove]--; // B4a: the Linen Cuirass is light
        if (HasGenjiGloves(u)) u[UHandBits] |= 0x01;
        if (ra == MateriaBlade || lb == MateriaBlade)
        {
            ushort max = *(ushort*)(u + UMaxMp), mp = *(ushort*)(u + UMp);
            ushort nmax = (ushort)Math.Min(999, max + MateriaBladeMp);
            *(ushort*)(u + UMaxMp) = nmax;
            if (mp >= max) *(ushort*)(u + UMp) = nmax; // full stays full (the game clamped current MP to the old max)
        }
        return r;
    }
}
