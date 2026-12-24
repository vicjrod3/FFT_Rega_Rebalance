using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Axe cleave (Regabond, 2026-12-24; 2.16.0, test switch Tests\axecleave.txt): a weapon Attack with an axe hits the
/// tile in front and the tiles on both sides of the attacker, like the Hydras' Tri-Attack, and never allies.
/// How (fft_enhanced.exe, research/equipment_audit.md "Axe cleave"):
/// <list type="bullet">
/// <item>The area routine 0x27FFE8 takes a 20-byte action record (+0 unit, +1 action kind, +2 ability id, +0xA target
/// kind, +0xC/+0xE/+0x10 target x/level/y). Action kinds map to classes through a byte table; class 8 is the weapon
/// Attack, whose area is the one target tile (0x280A98).</item>
/// <item>Abilities (class 0/6) go through 0x280B40, which reads the ability's action row; Flags2 0x02 there
/// ("3 directions", only Tri-Attack and Tri-Breath have it) makes the area start at the caster: front + both sides.</item>
/// <item>So for an axe Attack the hook runs 0x280B40 on a copy of the record whose ability is Tri-Attack (340: range 1,
/// area 1, 3 directions), then clears the area mark (tile +5 bit 0x80) on tiles that hold the attacker's allies
/// (same team bits, unit +0x1EE and 0x30).</item>
/// </list>
/// The proc that axes had (Ashura at 50%) is off while this is on (WeaponHooks.ProcChance).
/// </summary>
internal sealed unsafe class AxeCleave
{
    public static bool On;
    private const ushort TriAttack = 340;
    private const byte ClassWeaponAttack = 8, TypeAxe = 6;
    private const int UnitSize = 0x200, Units = 21, UTeam = 0x1EE, URight = 0x20, ULeft = 0x24;

    private const string AreaSig = "48 83 EC 48 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 38 BA 14 00 00 00 4C 8B C1 44 8B CA " +
                                   "48 8D 4C 24 20 E8 ?? ?? ?? ?? 0F B6 44 24 20 3C 15 0F 83";
    private const string AbilityAreaSig = "48 89 5C 24 10 48 89 6C 24 18 56 57 41 54 41 55 41 56 48 83 EC 40 48 8B 05 ?? ?? ?? ?? " +
                                          "48 33 C4 48 89 44 24 38 BA 14 00 00 00 4C 8B C1 44 8B CA 48 8D 4C 24 20 E8 ?? ?? ?? ?? " +
                                          "44 0F B6 6C 24 20 0F BF 4C 24 22";
    private const string TileSig = "48 83 EC 48 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 38 BA 14 00 00 00 4C 8B C1 44 8B CA " +
                                   "48 8D 4C 24 20 E8 ?? ?? ?? ?? 0F B6 0D ?? ?? ?? ?? 38 4C 24 2C 73";
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";

    [Function(CallingConventions.Microsoft)] public delegate int AreaFn(byte* record);
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);

    private IHook<AreaFn>? _hook; private AreaFn? _fn, _abilityArea; private ItemDataFn? _itemData;
    private byte* _units, _kindClass, _width, _tiles;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        if (!On) return;
        nint a = exe.Find(AreaSig), b = exe.Find(AbilityAreaSig), t = exe.Find(TileSig), i = exe.Find(ItemDataSig);
        if (a == 0 || b == 0 || t == 0 || i == 0) { log("axe cleave: area code not found - axes hit one tile.", true); return; }
        var h = new AxeCleave
        {
            _units = (byte*)(baseAddress + *(int*)(a + 0x46) - 1),   // cmp byte [rdx+r8+units+1], 0xFF
            _kindClass = (byte*)(baseAddress + *(int*)(a + 0x6D)),   // movzx ecx, byte [rax+r8+table]
            _width = (byte*)(t + 47 + *(int*)(t + 43)),               // movzx ecx, byte [rip+width]
            _tiles = (byte*)(t + 83 + *(int*)(t + 79)),               // lea r8, [rip+tiles]
        };
        h._abilityArea = hooks.CreateWrapper<AreaFn>((long)b, out _);
        h._itemData = hooks.CreateWrapper<ItemDataFn>((long)i, out _);
        h._hook = hooks.CreateHook<AreaFn>(h._fn = h.OnArea, (long)a).Activate();
        keep.Add(h);
        log($"axe cleave TEST ON: axe attacks hit front and both sides, never allies (area hook at 0x{a - baseAddress:X}).", false);
    }

    private bool HoldsAxe(byte* u)
    {
        return IsAxe(*(ushort*)(u + URight)) || IsAxe(*(ushort*)(u + ULeft));
    }

    private bool IsAxe(ushort id) => id != 0 && id < 0x100 && *(byte*)(_itemData!(id) + 5) == TypeAxe;

    private int OnArea(byte* rec)
    {
        int unit = rec[0];
        if (unit >= Units || _kindClass[rec[1]] != ClassWeaponAttack) return _hook!.OriginalFunction(rec);
        byte* u = _units + unit * UnitSize;
        if (u[1] == 0xFF || !HoldsAxe(u)) return _hook!.OriginalFunction(rec);
        byte* copy = stackalloc byte[20];
        for (int k = 0; k < 20; k++) copy[k] = rec[k];
        *(ushort*)(copy + 2) = TriAttack;
        int r = _abilityArea!(copy);
        if (r == -1) return _hook!.OriginalFunction(rec); // not a place Tri-Attack can reach: plain one-tile attack
        int team = u[UTeam] & 0x30, cleared = 0, hit = 0;
        for (int k = 0; k < Units; k++)
        {
            byte* o = _units + k * UnitSize;
            if (o[1] == 0xFF) continue;
            int tile = o[0x4F] + o[0x50] * *_width + ((o[0x51] >> 7) << 8);
            byte* mark = _tiles + tile * 8 + 5;
            if ((*mark & 0x80) == 0) continue;
            if (k != unit && (o[UTeam] & 0x30) != team) { hit++; continue; }
            *mark &= 0x7F; cleared++;
        }
        if (BattleLog.On) BattleLog.Write($"axe cleave: {BattleLog.Unit(u)} attacks 3 tiles, {hit} foe(s) in the area, {cleared} ally tile(s) left out");
        return r == 0 ? 1 : 0; // as the game's area routine maps its sub-routines' results
    }
}
