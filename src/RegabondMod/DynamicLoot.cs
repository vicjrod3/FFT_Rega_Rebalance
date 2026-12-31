namespace FFT.Regabonds.Rebalance;

/// <summary>
/// N6 E1 (2026-12-31, research/encounters_n6.md): loot that follows the enemies fought. On a won battle, each defeated
/// human enemy rolls once (<see cref="ChancePercent"/>); a hit picks one of its equipped pieces at random. Rare items
/// (not sold anywhere: Legendary, story gear) never drop. At most <see cref="MaxDrops"/> per battle. The drops go on
/// the victory list through <see cref="ExtraSpoils"/> after the Genji set and recovered stolen gear, so the game shows
/// and gives them; when the list is full they are simply not dropped. Runs once per won battle; nothing per frame.
/// <para>E4 (2026-12-31): in the Deep Dungeon's floors (ENTD 177-180, 201-204, 213-216, 225-252) the roll is
/// <see cref="DeepChancePercent"/>.</para>
/// <para>E2 (2026-12-31): a defeated monster rolls <see cref="MonsterChancePercent"/> for its job's common poach item
/// (Job row +0x24, as Poach_GiveResult reads it; skeewirt/fft-tic-reference, CC BY 4.0), added to the Poachers' Den
/// stock through the game's PoachStock_Add, inside the same per-battle cap. Poach items aren't inventory items, so
/// they don't show on the victory list; the battle log names them. Poaching stays the way to get the rare one.</para>
/// </summary>
internal static unsafe class DynamicLoot
{
    public const int ChancePercent = 15, DeepChancePercent = 25, MonsterChancePercent = 10, MaxDrops = 2;
    private const int KeyRva = 0x1856930, JobTableCache = 0x3CDA2D8, NxdRegistry = 0x3CD9CD0, JobTableId = 46;
    private const int NxdFind = 0x3D325C, NxdRowById = 0x3D3AE8, NxdGetRow = 0x3D2FD8, PoachAdd = 0xD6FB0, PoachCount = 0x11A7A1A;
    private static readonly int[] Deep = { 177, 178, 179, 180, 201, 202, 203, 204, 213, 214, 215, 216 };
    internal static nint Base;

    private static bool IsDeep(int key) => Array.IndexOf(Deep, key) >= 0 || (key >= 225 && key <= 252);

    /// <summary>The common poach item of a job (PoachItem row id), or 0.</summary>
    private static int PoachOf(int job)
    {
        if (Base == 0) return 0;
        nint t = *(nint*)(Base + JobTableCache);
        if (t == 0)
        {
            nint reg = *(nint*)(Base + NxdRegistry);
            if (reg == 0) return 0;
            t = ((delegate* unmanaged<nint, int, nint>)(Base + NxdFind))(reg, JobTableId);
            if (t == 0) return 0;
        }
        nint e = ((delegate* unmanaged<nint, uint, nint>)(Base + NxdRowById))(t, (uint)job);
        if (e == 0 || *(long*)e < 0) return 0;
        nint row = ((delegate* unmanaged<nint, nint>)(Base + NxdGetRow))(e);
        return row == 0 ? 0 : *(int*)(row + 0x24);
    }
    private const int Units = 21, UnitSize = 0x200, UTeam = 0x1EE, UEquip = 0x1A, Slots = 7;
    private static readonly Random Rng = new();

    public static void Provide(nint unitsPtr, Func<int, bool> tryAdd)
    {
        byte* units = (byte*)unitsPtr;
        int drops = 0; var log = new List<string>();
        int key = Base != 0 ? *(int*)(Base + KeyRva) : -1;
        int chance = IsDeep(key) ? DeepChancePercent : ChancePercent;
        for (int k = 0; k < Units && drops < MaxDrops; k++)
        {
            byte* u = units + k * UnitSize;
            if (u[1] == 0xFF || (u[UTeam] & 0x30) != 0x10) continue;                    // enemies only
            if ((u[0x61] & 0x60) == 0 && (u[0x62] & 0x01) == 0) continue;               // defeated: KO, crystal, chest
            var pool = new List<int>();
            for (int s = 0; s < Slots; s++)
            {
                int id = *(ushort*)(u + UEquip + s * 2) & 0x3FF;
                if (id == 0 || id >= 0xFE || id > ExtraSpoils.MaxId) continue;
                if (DenReturns.IsRare(id)) continue;
                pool.Add(id);
            }
            if (pool.Count == 0)                                                        // monsters, bare-handed
            {
                if (u[3] < 0x5E || Rng.Next(100) >= MonsterChancePercent) continue;     // E2: monster jobs only
                int poach;
                try { poach = PoachOf(u[3]); } catch { poach = 0; }
                if (poach < 1 || poach > 96 || *(byte*)(Base + PoachCount + poach) >= 99) continue;
                ((delegate* unmanaged<nint, uint, int, void>)(Base + PoachAdd))(0, (uint)poach, 1);
                drops++; log.Add($"unit {k} (monster job {u[3]}): poach item {poach} to the Poachers' Den");
                continue;
            }
            if (Rng.Next(100) >= chance) continue;
            int pick = pool[Rng.Next(pool.Count)];
            if (!tryAdd(pick)) break;
            drops++; log.Add($"unit {k} (job {u[3]}): 0x{pick:X}");
        }
        if (drops > 0 && BattleLog.On) BattleLog.Write($"enemy loot (battle {key}, {chance}%): {string.Join(", ", log)}");
    }
}
