using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Axe cleave (Regabond, 2026-12-24; tested from 2.16.0, always on from 2.19.0): a weapon Attack with an axe hits the
/// tile in front and the tiles on both sides of the attacker, like the Hydras' Tri-Attack; since 2.25.9 allies too.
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
/// <item>2.18.1: that hook only drives the targeting screen. When the attack runs (0x281CE8, also the AI's forecast
/// 0x283C00), the area comes from 0x281C24, which sends class-8 attacks to 0x280170 (one tile) instead of 0x27FFE8;
/// its unit list (0x282754) then takes every unit on a marked tile. The 2.18.0 test hit only the target for that
/// reason. So 0x281C24 is hooked too, with the same Tri-Attack area, and every foe on the 3 tiles is hit.</item>
/// </list>
/// 2.19.0: the cleave replaces the axes' old Ashura cast (their ItemWeaponData rows are back to formula 1, no option).
/// Sagittarius pierce (Regabond 2026-12-31, B1k): an Attack with the Sagittarius Bow also marks the tile right behind the
/// target, one step further along the line from the archer (the larger axis of the offset; both on an exact diagonal),
/// on whatever level the unit standing there is. Allies there are hit too, like the cleave. WeaponHooks halves the
/// damage of every unit not on the chosen tile (<see cref="PierceX"/>). Same two hooks, so no per-frame work.
/// </summary>
internal sealed unsafe class AxeCleave
{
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
    private const string ExecAreaSig = "48 89 5C 24 08 48 89 74 24 10 48 89 7C 24 18 41 56 48 83 EC 20 0F B6 41 01 48 8B F9 " +
                                       "48 8D 0D ?? ?? ?? ?? C6 02 00 45 32 C0 40 32 F6 4C 8B F2";
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";

    [Function(CallingConventions.Microsoft)] public delegate int AreaFn(byte* record);
    [Function(CallingConventions.Microsoft)] public delegate int ExecAreaFn(byte* record, byte* flags);
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);

    private IHook<ExecAreaFn>? _execHook; private ExecAreaFn? _execFn;
    private IHook<AreaFn>? _hook; private AreaFn? _fn, _abilityArea; private ItemDataFn? _itemData;
    private byte* _units, _kindClass, _width, _tiles;
    /// <summary>The chosen target tile of the last axe cleave (x, y), for the side-tile half damage test.</summary>
    public static int MainX = -1, MainY = -1;
    /// <summary>The chosen target tile of the last Sagittarius Attack (x, y), for the tile-behind half damage.</summary>
    public static int PierceX = -1, PierceY = -1;
    private const ushort Sagittarius = 274;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint a = exe.Find(AreaSig), b = exe.Find(AbilityAreaSig), t = exe.Find(TileSig), i = exe.Find(ItemDataSig),
             x = exe.Find(ExecAreaSig);
        if (a == 0 || b == 0 || t == 0 || i == 0 || x == 0) { log("axe cleave: area code not found - axes hit one tile.", true); return; }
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
        h._execHook = hooks.CreateHook<ExecAreaFn>(h._execFn = h.OnExecArea, (long)x).Activate();
        keep.Add(h);
        log($"axe cleave: axe attacks hit every unit in front and on both sides, allies included (area hooks at 0x{a - baseAddress:X}, 0x{x - baseAddress:X}).", false);
    }

    private bool HoldsAxe(byte* u)
    {
        return IsAxe(*(ushort*)(u + URight)) || IsAxe(*(ushort*)(u + ULeft));
    }

    private bool IsAxe(ushort id) => id != 0 && id < 0x100 && *(byte*)(_itemData!(id) + 5) == TypeAxe;

    /// <summary>The unit of an axe weapon Attack, or null.</summary>
    private byte* AxeAttacker(byte* rec)
    {
        int unit = rec[0];
        if (unit >= Units || _kindClass[rec[1]] != ClassWeaponAttack) return null;
        byte* u = _units + unit * UnitSize;
        return u[1] == 0xFF || !HoldsAxe(u) ? null : u;
    }

    /// <summary>Marks Tri-Attack's area for the record and unmarks allies' tiles; 0x280B40's result (-1: out of reach).</summary>
    private int Cleave(byte* rec, byte* u, string where)
    {
        byte* copy = stackalloc byte[20];
        for (int k = 0; k < 20; k++) copy[k] = rec[k];
        *(ushort*)(copy + 2) = TriAttack;
        int r = _abilityArea!(copy);
        if (r == -1) return r;
        int unit = rec[0], team = u[UTeam] & 0x30, cleared = 0, hit = 0;
        for (int k = 0; k < Units; k++)
        {
            byte* o = _units + k * UnitSize;
            if (o[1] == 0xFF) continue;
            int tile = o[0x4F] + o[0x50] * *_width + ((o[0x51] >> 7) << 8);
            byte* mark = _tiles + tile * 8 + 5;
            if ((*mark & 0x80) == 0) continue;
            // 2.25.9 (Regabond: "other weapons don't care if a friendly is in the way and the axe shouldn't care either"):
            // allies in the arc are hit too; only the attacker's own tile is left out.
            if (k != unit) { hit++; continue; }
            *mark &= 0x7F; cleared++;
        }
        // 2.25.3 (2.25.2 run: two swings at an adjacent Red Panther two and three height levels below logged "0 foe(s)"
        // and did no damage): Tri-Attack's area has a height limit, so a target on a different level got no mark and the
        // swing hit nothing. The chosen target's tile (record +0xC x, +0xE level, +0x10 y) is always marked now, as a
        // plain Attack's one tile would be; the side tiles keep Tri-Attack's limit.
        int tx = *(short*)(rec + 0xC), tl = *(short*)(rec + 0xE), ty = *(short*)(rec + 0x10);
        MainX = tx; MainY = ty; // 2.31.0 test (GearEffects): the units on the other tiles take half damage
        bool forced = false;
        if (tx >= 0 && ty >= 0 && tx < *_width && tl is 0 or 1)
        {
            byte* tm = _tiles + (tx + ty * *_width + (tl << 8)) * 8 + 5;
            if ((*tm & 0x80) == 0) { *tm |= 0x80; forced = true; }
        }
        if (BattleLog.On) BattleLog.Write($"axe cleave ({where}): {BattleLog.Unit(u)} attacks 3 tiles, {hit} unit(s) in the area (allies included){(forced ? $"; target tile ({tx},{ty},{tl}) marked (out of the area's height reach)" : "")}");
        return r;
    }

    /// <summary>The unit of a Sagittarius Bow weapon Attack, or null.</summary>
    private byte* PierceAttacker(byte* rec)
    {
        int unit = rec[0];
        if (unit >= Units || _kindClass[rec[1]] != ClassWeaponAttack) return null;
        byte* u = _units + unit * UnitSize;
        return u[1] == 0xFF || (*(ushort*)(u + URight) != Sagittarius && *(ushort*)(u + ULeft) != Sagittarius) ? null : u;
    }

    /// <summary>After the game marked the target tile: marks the tile of a unit standing right behind it.</summary>
    private void Pierce(byte* rec, byte* u, string where)
    {
        int tx = *(short*)(rec + 0xC), ty = *(short*)(rec + 0x10);
        PierceX = tx; PierceY = ty;
        int dx = tx - u[0x4F], dy = ty - u[0x50];
        int sx = Math.Sign(dx), sy = Math.Sign(dy);
        if (Math.Abs(dx) > Math.Abs(dy)) sy = 0; else if (Math.Abs(dy) > Math.Abs(dx)) sx = 0;
        if (sx == 0 && sy == 0) return;
        int bx = tx + sx, by = ty + sy, hit = 0;
        if (bx < 0 || by < 0 || bx >= *_width) return;
        for (int k = 0; k < Units; k++)
        {
            byte* o = _units + k * UnitSize;
            if (o[1] == 0xFF || o[0x4F] != bx || o[0x50] != by || k == rec[0]) continue;
            int tile = bx + by * *_width + ((o[0x51] >> 7) << 8);
            _tiles[tile * 8 + 5] |= 0x80; hit++;
        }
        if (BattleLog.On) BattleLog.Write($"sagittarius pierce ({where}): {BattleLog.Unit(u)} shoots ({tx},{ty}); tile behind ({bx},{by}) holds {hit} unit(s)");
    }

    private int OnArea(byte* rec)
    {
        int res = Area(rec);
        if (AreaPreview.On) AreaPreview.Seen(rec, res, _units, _tiles, _width); // 2.20.0 probe (Tests\areapreview.txt)
        return res;
    }

    private int Area(byte* rec)
    {
        byte* u = AxeAttacker(rec);
        if (u == null)
        {
            int o = _hook!.OriginalFunction(rec);
            byte* p = PierceAttacker(rec);
            if (p != null && o != -1) Pierce(rec, p, "target");
            return o;
        }
        int r = Cleave(rec, u, "target");
        if (r == -1) return _hook!.OriginalFunction(rec); // not a place Tri-Attack can reach: plain one-tile attack
        return r == 0 ? 1 : 0; // as the game's area routine maps its sub-routines' results
    }

    /// <summary>0x281C24 (the area when an action runs): for an axe Attack the same area instead of 0x280170's one tile.
    /// It returns -1 for "no area" and otherwise what the area routine gave; class 8 leaves *flags 0.</summary>
    private int OnExecArea(byte* rec, byte* flags)
    {
        byte* u = AxeAttacker(rec);
        if (u == null)
        {
            int o = _execHook!.OriginalFunction(rec, flags);
            byte* p = PierceAttacker(rec);
            if (p != null && o != -1) Pierce(rec, p, "hit");
            return o;
        }
        *flags = 0;
        int r = Cleave(rec, u, "hit");
        return r == -1 ? _execHook!.OriginalFunction(rec, flags) : 0;
    }
}
