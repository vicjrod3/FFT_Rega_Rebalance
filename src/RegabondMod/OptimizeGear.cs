using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>Optimize Equipment (Regabond 2027-01-01: OE2 and OE4, research/enemy_gear_audit.md section 5).
/// <list type="bullet">
/// <item>The game's item sort (sub_14028B180) orders Optimize, a job change, the Outfitter's Optimal Fitting and the
/// equip list by key field 2 first. For accessories that key is the item level (they have no other list number), so the
/// level-50 Winged Boots (800 gil, Ch3 Start) always won and units got Float.</item>
/// <item>OE2: for accessories (equip types 26-31: shoes, armguards, rings, armlets, cloaks, perfumes) field 2 returns
/// the price instead (the game's own field 1), doubled.</item>
/// <item>OE4: while Optimize or a job change picks for a party unit (sub_1402875A4), the accessory the unit already
/// wears gets +1, so it wins a tie. The unit's accessory word is party record +0x5C (the hands are +0x54/+0x56, then
/// head, body, accessory).</item>
/// <item>Weapons (WP), shields (physical evasion), helmets and body gear (HP) keep the game's key.</item>
/// <item>Both hooks run only when a menu sorts items: no per-frame work. Tests\nooptimize.txt turns it off.</item>
/// </list></summary>
internal static unsafe class OptimizeGear
{
    private const string KeySig = "48 89 5C 24 10 57 48 83 EC 20 33 DB 8B F9 85 D2 0F 84 82 01 00 00 83 EA 01 0F 84 6E 01 00 00 83 EA 01 0F 84 5E 01 00 00";
    private const string PickSig = "48 89 5C 24 18 55 56 57 41 54 41 55 41 56 41 57 48 8D AC 24 50 FF FF FF 48 81 EC B0 01 00 00 48 8B 05 ?? ?? ?? ?? 48 33 C4";
    private const int PartyUnitsRva = 0x1800F50, AccessoryWord = 0x5C;

    [Function(CallingConventions.Microsoft)] public delegate int KeyFn(int id, int field, int order);
    [Function(CallingConventions.Microsoft)] public delegate void PickFn(int party, nint output);
    private static IHook<KeyFn>? _key; private static KeyFn? _keyFn;
    private static IHook<PickFn>? _pick; private static PickFn? _pickFn;
    private static nint _base; private static int _worn = -1;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, string modDir, Action<string, bool> log, List<object> keep)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nooptimize.txt"))) { log("Optimize: game's order (Tests\\nooptimize.txt).", false); return; }
        _base = b;
        nint k = exe.Find(KeySig);
        if (k == 0) { log("Optimize: sort key not found - game's order kept.", true); return; }
        _key = hooks.CreateHook<KeyFn>(_keyFn = OnKey, (long)k).Activate(); keep.Add(_key);
        nint p = exe.Find(PickSig);
        if (p != 0) { _pick = hooks.CreateHook<PickFn>(_pickFn = OnPick, (long)p).Activate(); keep.Add(_pick); }
        log($"Optimize: accessories by price{(p != 0 ? ", the worn one wins a tie" : "")}.", false);
    }

    private static int OnKey(int id, int field, int order)
    {
        if (field == 2)
        {
            try
            {
                int type = _key!.OriginalFunction(id, 0, order);
                if (type >= 26 && type <= 31)
                    return 2 * _key.OriginalFunction(id, 1, order) + ((id & 0x3FF) == _worn ? 1 : 0);
            }
            catch { }
        }
        return _key!.OriginalFunction(id, field, order);
    }

    private static void OnPick(int party, nint output)
    {
        _worn = -1;
        try
        {
            short i = (short)party;
            if (i >= 0 && i < 64)
            {
                byte* u = *(byte**)(_base + PartyUnitsRva + 8 * i);
                if (u != null) _worn = *(ushort*)(u + AccessoryWord) & 0x3FF;
            }
        }
        catch { }
        try { _pick!.OriginalFunction(party, output); }
        finally { _worn = -1; }
    }
}
