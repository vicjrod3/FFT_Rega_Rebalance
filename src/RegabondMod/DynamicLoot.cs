namespace FFT.Regabonds.Rebalance;

/// <summary>
/// N6 E1 (2026-12-31, research/encounters_n6.md): loot that follows the enemies fought. On a won battle, each defeated
/// human enemy rolls once (<see cref="ChancePercent"/>); a hit picks one of its equipped pieces at random. Rare items
/// (not sold anywhere: Legendary, story gear) never drop. At most <see cref="MaxDrops"/> per battle. The drops go on
/// the victory list through <see cref="ExtraSpoils"/> after the Genji set and recovered stolen gear, so the game shows
/// and gives them; when the list is full they are simply not dropped. Runs once per won battle; nothing per frame.
/// </summary>
internal static unsafe class DynamicLoot
{
    public const int ChancePercent = 15, MaxDrops = 2;
    private const int Units = 21, UnitSize = 0x200, UTeam = 0x1EE, UEquip = 0x1A, Slots = 7;
    private static readonly Random Rng = new();

    public static void Provide(nint unitsPtr, Func<int, bool> tryAdd)
    {
        byte* units = (byte*)unitsPtr;
        int drops = 0; var log = new List<string>();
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
            if (pool.Count == 0) continue;                                              // monsters, bare-handed
            if (Rng.Next(100) >= ChancePercent) continue;
            int pick = pool[Rng.Next(pool.Count)];
            if (!tryAdd(pick)) break;
            drops++; log.Add($"unit {k} (job {u[3]}): 0x{pick:X}");
        }
        if (drops > 0 && BattleLog.On) BattleLog.Write($"enemy loot: {string.Join(", ", log)}");
    }
}
