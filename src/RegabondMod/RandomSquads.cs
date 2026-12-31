namespace FFT.Regabonds.Rebalance;

/// <summary>N6 E8, revised by Regabond 2026-12-31: random-battle human squads are drawn from the full roster of jobs a
/// party could plausibly have reached in the chapter its place opens, weighted toward the jobs vanilla rarely fields.
/// Applied to the ENTD files when the mod writes them (EnemyLevels.Build); Tests\vanillasquads.txt keeps the vanilla
/// squads. Untested.
/// <list type="bullet">
/// <item>Only the named random places (Mandalia .. Mount Germinas) change. Tutorials, the Deep Dungeon and unnamed
/// entries stay vanilla.</item>
/// <item>Monsters stay. Each distinct human look of a formation (job + gender) maps to one new job, so the formation
/// keeps exactly its look count (the 4-look random budget holds without the E14 test).</item>
/// <item>The slot's job-level byte (ENTD +8, the job index for its unlocked levels) follows the new job.</item>
/// <item>Bard is male-only and Dancer female-only. Arithmetician stays out (the AI aims Math Skill badly), and Mime
/// is only picked when the formation has at least two other human looks.</item>
/// <item>Seeded per entry, so the files come out the same every time.</item>
/// </list></summary>
internal static class RandomSquads
{
    private const int EntrySize = 640, UnitSize = 40, Units = 16;
    private const int Squire = 74, Chemist = 75, Knight = 76, Archer = 77, Monk = 78, WhiteMage = 79, BlackMage = 80,
        TimeMage = 81, Summoner = 82, Thief = 83, Orator = 84, Mystic = 85, Geomancer = 86, Dragoon = 87, Samurai = 88,
        Ninja = 89, Bard = 91, Dancer = 92, Mime = 93;

    /// <summary>The chapter each random place opens in.</summary>
    private static int ChapterOf(int key) => key switch
    {
        >= 157 and <= 168 or 155 => 1,                   // Mandalia Plains
        >= 25 and <= 32 or 132 => 1,                     // The Siedge Weald
        >= 61 and <= 68 or 84 => 1,                      // Lenalian Plateau
        >= 13 and <= 24 or 130 => 1,                     // Fovoham Windflats
        >= 49 and <= 60 or 156 => 1,                     // Zeklaus Desert
        >= 1 and <= 8 or 93 => 2,                        // Dorvauldar Marsh
        >= 97 and <= 104 or 107 => 2,                    // Araguay Woods
        >= 133 and <= 144 or 82 => 2,                    // Zeirchele Falls
        >= 145 and <= 152 or 83 => 2,                    // Balias Tor
        >= 73 and <= 80 or 154 => 2,                     // Tchigolith Fenlands
        >= 181 and <= 192 or 96 => 2,                    // Balias Swale
        >= 109 and <= 120 or 94 => 3,                    // Grogh Heights
        >= 85 and <= 92 or 108 => 3,                     // The Yuguewood
        >= 193 and <= 200 or 105 => 3,                   // Finnath Creek
        >= 121 and <= 129 => 4,                          // Beddha Sandwaste
        >= 169 and <= 176 or 131 => 4,                   // Dugeura Pass
        >= 205 and <= 212 or 153 => 4,                   // Lake Poescas
        >= 217 and <= 224 or 106 => 4,                   // Mount Germinas
        >= 37 and <= 44 or 95 => 4,                      // Mount Bervenia
        _ => 0,                                          // tutorials, Deep Dungeon, unnamed: unchanged
    };

    /// <summary>(job, weight, first chapter). Vanilla's common random jobs (Archer, Black Mage, Knight) weigh less.</summary>
    private static readonly (int Job, int Weight, int From)[] Roster =
    {
        (Squire, 3, 1), (Chemist, 3, 1), (Knight, 2, 1), (Archer, 1, 1), (Monk, 3, 1), (WhiteMage, 3, 1),
        (BlackMage, 1, 1), (Thief, 3, 1),
        (TimeMage, 2, 2), (Mystic, 3, 2), (Orator, 2, 2), (Geomancer, 3, 2), (Dragoon, 3, 2), (Summoner, 1, 2),
        (Samurai, 3, 3), (Ninja, 2, 3),
        (Bard, 2, 4), (Dancer, 2, 4), (Mime, 1, 4),
    };

    public static int Apply(byte[] bytes, int first)
    {
        int changed = 0;
        for (int e = 0; e < bytes.Length / EntrySize; e++)
        {
            int key = first + e, chapter = ChapterOf(key);
            if (chapter == 0) continue;
            int at0 = e * EntrySize;
            // distinct human looks of the formation: (job, female)
            var looks = new List<(int job, bool female)>();
            for (int u = 0; u < Units; u++)
            {
                int at = at0 + u * UnitSize;
                if (bytes[at] == 0 || (bytes[at + 24] & 0x30) != 0x10) continue;
                int job = bytes[at + 10];
                if (job < Squire || job > Mime) continue;
                var look = (job, (bytes[at + 1] & 0x40) != 0);
                if (!looks.Contains(look)) looks.Add(look);
            }
            if (looks.Count == 0) continue;
            var rng = new Random(key * 7919 + 17);
            var map = new Dictionary<(int, bool), int>();
            var used = new HashSet<(int, bool)>();
            foreach (var look in looks)
            {
                var pool = new List<(int job, int w)>();
                foreach (var r in Roster)
                {
                    if (r.From > chapter) continue;
                    if (r.Job == Bard && look.female || r.Job == Dancer && !look.female) continue;
                    if (r.Job == Mime && looks.Count < 3) continue;
                    if (used.Contains((r.Job, look.female))) continue;
                    pool.Add((r.Job, r.Weight));
                }
                if (pool.Count == 0) { map[look] = look.job; continue; }
                int total = pool.Sum(p => p.w), pick = rng.Next(total), job = pool[^1].job;
                foreach (var p in pool) { if (pick < p.w) { job = p.job; break; } pick -= p.w; }
                map[look] = job; used.Add((job, look.female));
            }
            for (int u = 0; u < Units; u++)
            {
                int at = at0 + u * UnitSize;
                if (bytes[at] == 0 || (bytes[at + 24] & 0x30) != 0x10) continue;
                int job = bytes[at + 10];
                if (job < Squire || job > Mime) continue;
                int nj = map[(job, (bytes[at + 1] & 0x40) != 0)];
                if (nj == job) continue;
                bytes[at + 10] = (byte)nj;
                if (bytes[at + 8] == job - Squire) bytes[at + 8] = (byte)(nj - Squire);
                changed++;
            }
        }
        return changed;
    }
}
