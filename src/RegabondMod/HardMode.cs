namespace FFT.Regabonds.Rebalance;

/// <summary>Hard (Tactician), Regabond 2026-12-31: "100/100, drop Speed bonus". Tactician has the same numbers as Knight
/// (normal); all its difficulty comes from extra and upgraded units (research/hard_mode.md). Untested.
/// <list type="bullet">
/// <item>Damage: row 2 of our difficultylevel.nxd is 100/100/100/100 (data, Options/Difficulty/Regabond).</item>
/// <item>Speed: the play-mode growth bonuses of story units (sub_1401EA910 adds element [play mode] of four
/// OverrideEntryData arrays) read element 0 on Tactician, so no Tactician-only Speed (or HP) bonus. Squire keeps its
/// own element.</item>
/// <item>Units: <see cref="Apply"/> runs from the battle-load call (PartyScale.BattleLoad) on the 16 entries in memory
/// before any unit is built, only on Tactician. Random battles: one "randomly present" entry on a tile of its own
/// becomes always present (+1 unit; the game's own unit and look budgets still apply), and one human generic without a
/// set secondary gets an upgraded loadout. Story battles: <see cref="StoryEdits"/> (empty until Regabond approves the
/// per-battle picks in research/battle_audit.md).</item>
/// </list>
/// Tests\nohard.txt turns all of it off. Play mode: byte +196 of the config record (g_ConfigData, image+0xC69690);
/// 0 Knight, 1 Squire, 2 Tactician (skeewirt/fft-tic-reference, CC BY 4.0: Battle_ScaleByDifficulty).</summary>
internal static unsafe class HardMode
{
    public const int Tactician = 2;
    private const int ConfigRva = 0xC69690, PlayModeOffset = 196, GrowthSite = 0x1EA93B;
    private const int EntrySize = 640, UnitSize = 40, Units = 16;
    private const ushort ThrowItems = 474, Swiftspell = 482;
    private static nint _b;
    public static bool On { get; private set; }

    /// <summary>Story Hard edits (battle, slot, byte offset, value; a 16-bit value for offsets 12/14/16). Empty until
    /// Regabond approves the picks.</summary>
    private static readonly (int Battle, int Slot, int Offset, ushort Value)[] StoryEdits = { };

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        _b = b;
        if (File.Exists(Path.Combine(modDir, "Tests", "nohard.txt"))) { log("Hard (Tactician) units and Speed fix off (Tests\\nohard.txt).", false); return; }
        On = true;
        // Speed/HP growth bonuses: element 0 on Tactician. Stock: movzx r10d, byte [rax+0xC4] (8 bytes).
        byte[] stock = { 0x44, 0x0F, 0xB6, 0x90, 0xC4, 0x00, 0x00, 0x00 };
        bool same = true;
        for (int i = 0; i < stock.Length; i++) if (*(byte*)(b + GrowthSite + i) != stock[i]) same = false;
        if (!same) { log("Hard: Speed fix left off - the game's code isn't the stock code.", true); }
        else
        {
            int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
            nint cave = LookPoolWide.AllocNear(b, imageSize, 0x100);
            if (cave == 0) log("Hard: Speed fix left off - no memory near the game's code.", true);
            else
            {
                var a = new LookPoolWide.Asm(cave);
                a.Raw(stock);                                   // movzx r10d, byte [rax+0xC4]
                a.Raw(0x41, 0x83, 0xFA, 0x02);                  // cmp r10d, 2
                a.Raw(0x75, 0x03);                              // jne +3
                a.Raw(0x45, 0x31, 0xD2);                        // xor r10d, r10d
                a.Jmp(b + GrowthSite + 8);
                a.Done();
                LookPoolWide.JumpTo(b + GrowthSite, 8, cave);
            }
        }
        log("Hard (Tactician): same numbers as normal; extra and upgraded units instead (untested).", false);
    }

    public static int PlayMode()
    {
        nint cfg = *(nint*)(_b + ConfigRva);
        return cfg == 0 ? -1 : *(byte*)(cfg + PlayModeOffset);
    }

    /// <summary>Called once per battle load with this battle's 16 entries (before any unit is built).</summary>
    public static void Apply(byte* e, int key)
    {
        if (!On || e == null || PlayMode() != Tactician) return;
        var done = new List<string>();
        if (RandomSquads.IsRandomPlace(key))
        {
            int extra = ExtraUnit(e);
            if (extra >= 0) done.Add($"entry {extra} always present, champion: {Champion(e, extra)}");
            int up = Upgrade(e, key);
            if (up >= 0) done.Add($"entry {up} upgraded loadout");
        }
        foreach (var s in StoryEdits)
        {
            if (s.Battle != key) continue;
            byte* x = e + s.Slot * UnitSize;
            if (s.Offset is 12 or 14 or 16) *(ushort*)(x + s.Offset) = s.Value; else x[s.Offset] = (byte)s.Value;
            done.Add($"slot {s.Slot} +{s.Offset} = {s.Value}");
        }
        if (BattleLog.On && done.Count > 0) BattleLog.Write($"Hard: battle {key}: {string.Join(", ", done)}");
    }

    /// <summary>One enemy entry that is "randomly present" (presence 0x40) on a tile no other entry uses becomes always
    /// present (0x80). Returns its index or -1.</summary>
    private static int ExtraUnit(byte* e)
    {
        for (int u = 0; u < Units; u++)
        {
            byte* x = e + u * UnitSize;
            if (x[0] == 0 || (x[24] & 0x30) != 0x10 || (x[24] & 0xC0) != 0x40) continue;
            bool shared = false;
            for (int v = 0; v < Units && !shared; v++)
            {
                if (v == u) continue;
                byte* y = e + v * UnitSize;
                if (y[0] != 0 && y[25] == x[25] && y[26] == x[26]) shared = true;
            }
            if (shared) continue;
            x[24] = (byte)((x[24] & 0x3F) | 0x80);
            return u;
        }
        return -1;
    }

    /// <summary>Hard level shift (Regabond 2026-12-31): the party level the game bases relative and random enemy levels on is
    /// raised by this on Tactician, so every relative/random enemy is 2 levels higher and the E5 floor of story generics
    /// becomes party level - 0. Fixed levels (bosses, named characters) get +2 too in PartyScale.Floor, so they keep their gap.</summary>
    public const int LevelShift = 2, ChampionAbove = 5;

    public static bool HardNow => On && PlayMode() == Tactician;

    /// <summary>The random battle's extra unit becomes a champion: the look and job of the battle's highest enemy job
    /// (a look the battle already loads, so no extra look budget), party level + 5 (with the shift), random gear by that
    /// level (shop tier), a synergy secondary and, for casters, Swiftspell.</summary>
    private static string Champion(byte* e, int extra)
    {
        byte* c = e + extra * UnitSize;
        int donor = -1;
        for (int u = 0; u < Units; u++)
        {
            byte* x = e + u * UnitSize;
            int j = x[10];
            if (x[0] == 0 || (x[24] & 0x30) != 0x10 || !(j >= 74 && j <= 93 || j == 160)) continue;
            if (donor < 0 || Rank(j) > Rank(e[donor * UnitSize + 10])) donor = u;
        }
        if (donor >= 0 && c[10] is >= 74 and <= 93 or 160)
        {
            byte* d = e + donor * UnitSize;
            c[0] = d[0]; c[1] = (byte)((c[1] & ~0x40) | (d[1] & 0x40)); c[10] = d[10];
        }
        c[3] = (byte)(100 + ChampionAbove - LevelShift);                    // party + 5 (the shift adds 2)
        for (int g = 18; g <= 22; g++) if (c[g] != 0 && c[g] != 255) c[g] = 254; // random gear by level
        int job = c[10];
        if (job is >= 74 and <= 93 or 160)
        {
            c[11] = job switch
            {
                74 => 7, 75 => 10, 76 => 9, 77 => 20, 78 => 7, 79 => 11, 80 => 12, 81 => 11, 82 => 12, 83 => 9,
                84 => 11, 85 => 11, 86 => 9, 87 => 7, 88 => 18, 89 => 14, 90 => 11, 91 => 12, _ => 9,
            };
            if (job is 79 or 80 or 81 or 82 or 84 or 85 or 90) *(ushort*)(c + 14) = Swiftspell;
        }
        return $"job {job}, level party+{ChampionAbove}, secondary {c[11]}";
    }

    /// <summary>Rough chapter rarity of a generic job (higher = rarer).</summary>
    private static int Rank(int job) => job switch
    {
        74 or 75 => 0, 76 or 77 => 1, 78 or 79 or 80 or 83 => 2, 81 or 82 or 84 or 85 => 3,
        86 or 87 or 91 => 4, 88 or 89 => 5, 90 or 160 => 6, _ => 0,
    };

    /// <summary>One human generic enemy with no set secondary gets a stronger loadout: casters a second magic
    /// skillset, the Chemist White Magicks, everyone else Items with Throw Items. Returns its index or -1.</summary>
    private static int Upgrade(byte* e, int key)
    {
        var rng = new Random(key * 31 + Environment.TickCount);
        var picks = new List<int>();
        for (int u = 0; u < Units; u++)
        {
            byte* x = e + u * UnitSize;
            int job = x[10];
            if (x[0] == 0 || (x[24] & 0x30) != 0x10 || !(job >= 74 && job <= 93 || job == 160)) continue;
            if (x[11] is not (0 or 254)) continue;
            picks.Add(u);
        }
        if (picks.Count == 0) return -1;
        int pick = picks[rng.Next(picks.Count)];
        byte* p = e + pick * UnitSize;
        switch (p[10])
        {
            case 79: case 82: case 84: case 85: p[11] = 12; break;   // White Mage, Summoner, Orator, Mystic: Time Magicks
            case 80: case 81: p[11] = (byte)(p[10] == 80 ? 12 : 11); break; // Black Mage: Time; Time Mage: Black
            case 75: p[11] = 10; break;                               // Chemist: White Magicks
            default: p[11] = 6; *(ushort*)(p + 14) = ThrowItems; break; // Items + Throw Items
        }
        return pick;
    }
}
