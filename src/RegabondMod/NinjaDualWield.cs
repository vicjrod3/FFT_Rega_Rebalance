using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// 2.31.0 test (Tests\ninjadw.txt; off without it). Regabond, 2026-12-28, asked whether ninja blades can dual-wield
/// without the support ability. This builds it so it can be tried; it is not decided.
/// The game's Dual Wield is one bit, set by the innate or the equipped support ability:
/// <list type="bullet">
/// <item>Equip screen: the hand rule (sub_140288788) lets a second weapon in when both weapons have flag 0x08 and the
/// menu record's +0x16E bit 0x01 is set. The hook sets that bit only while the rule runs, and only when the item being
/// placed and the other hand's item are both ninja blades (item category 2). Then it puts the bit back.</item>
/// <item>Battle: the unit work record's +0x9A bit 0x01 gives a weapon Attack two strikes when two weapons are held.
/// Unit_BuildAbilityBits (0x276DF4) rebuilds that byte from the abilities, so after it runs the hook adds the bit for a
/// unit holding two ninja blades.</item>
/// </list>
/// Each runs when a unit is built or a menu pick is checked, never per frame.
/// </summary>
internal sealed unsafe class NinjaDualWield
{
    public static bool On;
    private const byte TypeNinja = 2;
    private const int URight = 0x20, ULeft = 0x24, UBits = 0x9A, MBits = 0x16E;

    private const string RuleSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 54 41 55 41 56 41 57 48 83 EC 20 " +
                                   "48 0F BF F9 41 0F B7 D8 8B CF 0F B7 F2 E8 ?? ?? ?? ?? 45 33 ED";
    private const string BitsSig = "40 53 48 83 EC 20 33 C0 4C 8D 59 0A 48 89 81 94 00 00 00 4C 8B D1 66 89 81 9C 00 00 00 " +
                                   "88 81 9E 00 00 00 8D 58 04";
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";

    [Function(CallingConventions.Microsoft)] public delegate long RuleFn(short unit, short slot, ushort id);
    [Function(CallingConventions.Microsoft)] public delegate short BitsFn(byte* unit);
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);

    private IHook<RuleFn>? _rule; private RuleFn? _ruleFn;
    private IHook<BitsFn>? _bits; private BitsFn? _bitsFn;
    private ItemDataFn? _itemData;
    private byte** _menu;
    private Action<string, bool> _log = (_, _) => { };

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        if (!On) return;
        nint r = exe.Find(RuleSig), b = exe.Find(BitsSig), i = exe.Find(ItemDataSig);
        if (r == 0 || b == 0 || i == 0 || exe.ByteAt(r + 0x4B) != 0x48) { log("ninja dual wield TEST: code not found - off.", true); return; }
        var n = new NinjaDualWield
        {
            _log = log,
            _menu = (byte**)(r + 0x52 + exe.Int32At(r + 0x4E)), // lea rax, [rip + menu record table]
            _itemData = hooks.CreateWrapper<ItemDataFn>((long)i, out _),
        };
        n._rule = hooks.CreateHook<RuleFn>(n._ruleFn = n.OnRule, (long)r).Activate();
        n._bits = hooks.CreateHook<BitsFn>(n._bitsFn = n.OnBits, (long)b).Activate();
        keep.Add(n);
        log($"ninja dual wield TEST ON: two ninja blades dual-wield without the support ability (hooks at 0x{r - baseAddress:X}, 0x{b - baseAddress:X}).", false);
    }

    private bool IsNinja(int id)
    {
        id &= 0x3FF;
        return id != 0 && id < 0xFF && *(byte*)(_itemData!((ushort)id) + 5) == TypeNinja;
    }

    private long OnRule(short unit, short slot, ushort id)
    {
        byte* m = null;
        if (slot is 0 or 1 && unit >= 0 && unit < 64 && IsNinja(id))
        {
            byte* rec = _menu[unit];
            // the other hand's word, as the rule reads it: +0x56 when placing in hand 0, +0x54 in hand 1
            if (rec != null && IsNinja(*(ushort*)(rec + (slot == 0 ? 0x56 : 0x54))) && (rec[MBits] & 1) == 0) m = rec;
        }
        if (m == null) return _rule!.OriginalFunction(unit, slot, id);
        m[MBits] |= 1;
        try { return _rule!.OriginalFunction(unit, slot, id); }
        finally { m[MBits] &= 0xFE; }
    }

    private short OnBits(byte* u)
    {
        short r = _bits!.OriginalFunction(u);
        if (u != null && IsNinja(*(ushort*)(u + URight)) && IsNinja(*(ushort*)(u + ULeft)) && (u[UBits] & 1) == 0)
        {
            u[UBits] |= 1;
            if (BattleLog.On) BattleLog.Write($"ninja dual wield: {BattleLog.Unit(u)} holds two ninja blades - Dual Wield on");
        }
        return r;
    }
}
