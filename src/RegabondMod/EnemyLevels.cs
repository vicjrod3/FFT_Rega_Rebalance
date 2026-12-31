namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Enemy level options. Rewrites the level byte of enemy units in the game's ENTD files (battle_entd1-4: encounters
/// 0-511; event_btlevt_bin_entrydata_add_ent: WotL's 512-588) and puts the result in the mod's fftpack folder, which
/// the loader reads like any mod file. Vanilla copies of those files ship under Options\Encounters\Vanilla.
///
/// ENTD layout: 640 bytes per encounter = 16 units x 40 bytes. Byte 0 sprite set (0 = empty slot), byte 2 name
/// (0xFE/0xFF = generic), byte 3 level (1-99 fixed, 100+N = party level + N, 254 = party level), byte 24 flags with
/// team bits 0x30 (0x10 = enemy). Encounters 1-252 are random battles and Deep Dungeon floors, 253 and up story and
/// side battles (FFTPatcher's ENTD names, as listed in the Mod Studio's EncounterNames.txt).
///
/// Every enemy unit moves up: a fixed level (most story battles) by adding to it, a party-relative one by raising N.
/// Player and guest units (team bits not 0x10) are never touched. Named enemies (bosses) also get the boss bonus.
/// </summary>
public static class EnemyLevels
{
    private const int EntrySize = 640, UnitSize = 40, Units = 16, LastRandomBattle = 252;
    private static readonly string Fftpack = Path.Combine("FFTIVC", "data", "enhanced", "fftpack");
    private static readonly (string File, int FirstEntry)[] Files =
    {
        ("battle_entd1_ent.bin", 0), ("battle_entd2_ent.bin", 128), ("battle_entd3_ent.bin", 256),
        ("battle_entd4_ent.bin", 384), ("event_btlevt_bin_entrydata_add_ent.bin", 512),
    };

    public static int Bonus(EnemyLevel level) => level switch
    {
        EnemyLevel.Plus2 => 2, EnemyLevel.Plus4 => 4, EnemyLevel.Plus6 => 6, _ => 0,
    };

    public static int Bonus(BossBonus boss) => boss switch { BossBonus.Plus3 => 3, BossBonus.Plus6 => 6, _ => 0 };

    /// <summary>Fixed unit edits applied whatever the options (encounter, slot, byte offset, word). Regabond 2026-12-31:
    /// Elmdor in the Limberry Castle Keep fight (456) gets Safeguard (475) instead of Brawler (472) as his support, so
    /// his Genji set can't be stolen or broken; it is awarded when he is beaten (DenReturns.GenjiAward).</summary>
    private static readonly (int Entry, int Slot, int Offset, ushort Value)[] Fixed = { (456, 0, 14, 475) };

    /// <summary>Returns the files to write (relative path, bytes), or null when every option is at its default.</summary>
    public static List<(string Path, byte[]? Bytes)> Build(string modDir, Config config)
    {
        int story = Bonus(config.StoryEnemyLevel), random = Bonus(config.RandomEnemyLevel), boss = Bonus(config.BossBonus);
        var result = new List<(string, byte[]?)>();
        foreach (var (file, first) in Files)
        {
            string rel = Path.Combine(Fftpack, file);
            bool fixedHere = Fixed.Any(f => f.Entry >= first && f.Entry < first + 128);
            if (story == 0 && random == 0 && boss == 0 && !fixedHere)
            {
                result.Add((rel, null));
                continue;
            }
            byte[] bytes = File.ReadAllBytes(Path.Combine(modDir, "Options", "Encounters", "Vanilla", rel));
            for (int e = 0; e < bytes.Length / EntrySize; e++)
            {
                int bonus = first + e <= LastRandomBattle ? random : story;
                for (int u = 0; u < Units; u++)
                    Raise(bytes, e * EntrySize + u * UnitSize, bonus, boss);
            }
            foreach (var f in Fixed)
                if (f.Entry >= first && (f.Entry - first) * EntrySize < bytes.Length)
                {
                    int at = (f.Entry - first) * EntrySize + f.Slot * UnitSize + f.Offset;
                    bytes[at] = (byte)f.Value; bytes[at + 1] = (byte)(f.Value >> 8);
                }
            result.Add((rel, bytes));
        }
        return result;
    }

    private static void Raise(byte[] b, int at, int bonus, int boss)
    {
        if (b[at] == 0 || (b[at + 24] & 0x30) != 0x10)
            return;
        int add = bonus + (b[at + 2] is not (0xFE or 0xFF) ? boss : 0);
        int level = b[at + 3];
        if (add == 0)
            return;
        if (level == 254)
            b[at + 3] = (byte)(100 + add);
        else if (level > 100 && level < 200)
            b[at + 3] = (byte)Math.Min(199, level + add);
        else if (level is >= 1 and <= 99)
            b[at + 3] = (byte)Math.Min(99, level + add);
    }
}
