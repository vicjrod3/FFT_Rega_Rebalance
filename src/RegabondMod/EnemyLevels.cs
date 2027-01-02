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
    private static readonly (int Entry, int Slot, int Offset, ushort Value)[] Fixed =
    {
        (456, 0, 14, 475),
        (499, 0, 12, 435), (499, 0, 14, 482), (499, 0, 16, 486), // Valmafra (Sacred Blade): Magick Counter, Swiftspell, Movement +1
    };

    /// <summary>Fixed gear edits, one byte each (encounter, slot, byte offset, item). ENTD byte 19 is the body piece.
    /// Regabond 2027-01-01 (EG4b, research/enemy_gear_audit.md): Izlude in the Vaults 3rd fight (423) wears Golden Armor
    /// (halves Dark, boosts Holy) instead of Platinum Armor (Shell), and drops it as his trophy.</summary>
    private static readonly (int Entry, int Slot, int Offset, byte Item)[] Gear =
    {
        (423, 0, 19, 178),
    };

    /// <summary>N6 E3 (Regabond said yes 2026-12-31; research/battle_audit.md "E3 trophies"): story lieutenants drop one of
    /// the pieces they wear as their war trophy (ENTD byte 30), never a rare one (shop progress 16+). (encounter, slot,
    /// item). Only an empty trophy slot is filled.</summary>
    private static readonly (int Entry, int Slot, byte Item)[] Trophies =
    {
        (395, 2, 21),  // Brigands' Den, the Knight: Iron Sword
        (399, 1, 22),  // Lenalian Plateau, the Knight: Mythril Sword
        (400, 1, 22),  // Windmill Shed, the White Knight: Mythril Sword
        (401, 0, 78),  // Ziekden Fortress, the Knight: Knightslayer
        (423, 0, 178), // Vaults 3rd, Izlude: Golden Armor (EG4b, was Platinum Armor)
        (424, 0, 28),  // Vaults 1st, Wiegraf: Diamond Sword
        (432, 0, 179), // Riovanes Keep, Wiegraf: Diamond Armor
        (438, 0, 198), // Necrohol, Kletian: Black Garb
        (439, 0, 206), // Lost Halidom, Balk: Luminous Robe
        (443, 0, 181), // Bervenia, Meliadoul: Carabineer Mail
        (447, 0, 206), // Beddha, Balk: Luminous Robe
        (461, 2, 196), // Mullonde Nave, Kletian: Gaia Gear
    };

    /// <summary>P5 story choices (Regabond 2027-01-02, research/story_choices.md): units added to empty entries, copies of
    /// another entry of the same battle with their own job, tile, facing and unit id (encounter, slot, copy of slot, job, x,
    /// y, facing, unit id). Copies written at battle load never get a unit record (the 2027-01-02 Dorter probe), so they
    /// go into the files here; StoryChoices builds them hidden and brings them in on the answer that wants them.
    /// Araguay Woods (404): two Goblins and a Red Panther, copies of Goblin entry 3 (level 8), for the hard answer.</summary>
    internal static readonly (int Entry, int Slot, int From, byte Job, byte X, byte Y, byte Facing, byte Id)[] Added =
    {
        (404, 9, 3, 97, 9, 4, 3, 0x87), (404, 10, 3, 97, 10, 4, 3, 0x88), (404, 11, 3, 103, 9, 7, 3, 0x89),
    };

    /// <summary>Returns the files to write (relative path, bytes), or null when every option is at its default.</summary>
    public static List<(string Path, byte[]? Bytes)> Build(string modDir, Config config)
    {
        int story = Bonus(config.StoryEnemyLevel), random = Bonus(config.RandomEnemyLevel), boss = Bonus(config.BossBonus);
        var result = new List<(string, byte[]?)>();
        bool squads = !File.Exists(Path.Combine(modDir, "Tests", "vanillasquads.txt")); // N6 E8 (RandomSquads)
        foreach (var (file, first) in Files)
        {
            string rel = Path.Combine(Fftpack, file);
            bool fixedHere = Fixed.Any(f => f.Entry >= first && f.Entry < first + 128) || Gear.Any(g => g.Entry >= first && g.Entry < first + 128) || Added.Any(a => a.Entry >= first && a.Entry < first + 128) || Trophies.Any(t => t.Entry >= first && t.Entry < first + 128);
            bool squadsHere = squads && first < 256;
            if (story == 0 && random == 0 && boss == 0 && !fixedHere && !squadsHere)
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
            foreach (var g in Gear)
                if (g.Entry >= first && (g.Entry - first) * EntrySize < bytes.Length)
                {
                    int at = (g.Entry - first) * EntrySize + g.Slot * UnitSize;
                    if (bytes[at] != 0) bytes[at + g.Offset] = g.Item;
                }
            foreach (var a in Added)
                if (a.Entry >= first && (a.Entry - first) * EntrySize < bytes.Length)
                {
                    int e0 = (a.Entry - first) * EntrySize, at = e0 + a.Slot * UnitSize, src = e0 + a.From * UnitSize;
                    if (bytes[at] != 0 || bytes[src] == 0) continue;   // the slot is in use, or the source is gone (another mod)
                    Array.Copy(bytes, src, bytes, at, UnitSize);
                    bytes[at + 0x0A] = a.Job; bytes[at + 0x19] = a.X; bytes[at + 0x1A] = a.Y; bytes[at + 0x1B] = a.Facing; bytes[at + 0x20] = a.Id;
                }
            if (squadsHere) RandomSquads.Apply(bytes, first);
            foreach (var t in Trophies)
                if (t.Entry >= first && (t.Entry - first) * EntrySize < bytes.Length)
                {
                    int at = (t.Entry - first) * EntrySize + t.Slot * UnitSize;
                    if (bytes[at] != 0 && bytes[at + 30] == 0) bytes[at + 30] = t.Item;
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
