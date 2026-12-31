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
/// <item>Our Performer (job 91) serves both genders; the freed Dancer id (92) is never used. Dark Knight (job 160)
/// joins the Ch4 roster only when WotL Restoration is loaded, and only in the battle-load redraw. Arithmetician (Ch3+)
/// joins only in the battle-load redraw while AI3 (ArithAim) picks its Math Skill targets, and Mime is only picked when the formation has at least three human looks.</item>
/// <item>Battle-load redraw (coordinator's call 2026-12-31, for Regabond's review): <see cref="SquadRedraw"/> redraws a
/// random battle's squad by the CURRENT chapter as the battle loads; Tests\nosquadredraw.txt leaves the data squads.</item>
/// <item>Seeded per entry, so the files come out the same every time.</item>
/// </list></summary>
internal static unsafe class RandomSquads
{
    private const int EntrySize = 640, UnitSize = 40, Units = 16;
    private const int Squire = 74, Chemist = 75, Knight = 76, Archer = 77, Monk = 78, WhiteMage = 79, BlackMage = 80,
        TimeMage = 81, Summoner = 82, Thief = 83, Orator = 84, Mystic = 85, Geomancer = 86, Dragoon = 87, Samurai = 88,
        Ninja = 89, Arithmetician = 90, Performer = 91, Mime = 93, DarkKnight = 160;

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
        (Arithmetician, 1, 3), (Performer, 3, 4), (Mime, 1, 4), (DarkKnight, 2, 4),
    };

    /// <summary>WotL Restoration is loaded (its Dark Knight job, 160, exists). Set by Mod at load.</summary>
    public static bool Wotl;

    /// <summary>The data pass: every named random place, drawn by the chapter the place opens in, seeded per entry.
    /// Never uses Dark Knight (the shipped files must work without WotL Restoration).</summary>
    public static int Apply(byte[] bytes, int first)
    {
        int changed = 0;
        for (int e = 0; e < bytes.Length / EntrySize; e++)
        {
            int key = first + e, chapter = ChapterOf(key);
            if (chapter == 0) continue;
            fixed (byte* p = &bytes[e * EntrySize])
                changed += Remap(p, chapter, false, new Random(key * 7919 + 17));
        }
        return changed;
    }

    /// <summary>Is this battle key a named random place (the ones the squads change)?</summary>
    public static bool IsRandomPlace(int key) => key >= 1 && key <= 252 && ChapterOf(key) != 0;

    /// <summary>The place's opening chapter (0 when the squads leave it alone).</summary>
    public static int PlaceChapter(int key) => ChapterOf(key);

    /// <summary>Redraws the human jobs of one 640-byte entry block in place. Each distinct look (job, gender) of the
    /// formation maps to one new job, so the look count stays. Returns the number of units changed.</summary>
    public static int Remap(byte* block, int chapter, bool wotl, Random rng, bool runtime = false)
    {
        var looks = new List<(int job, bool female)>();
        for (int u = 0; u < Units; u++)
        {
            byte* x = block + u * UnitSize;
            if (x[0] == 0 || (x[24] & 0x30) != 0x10) continue;
            int job = x[10];
            if (!IsHuman(job)) continue;
            var look = (job, (x[1] & 0x40) != 0);
            if (!looks.Contains(look)) looks.Add(look);
        }
        if (looks.Count == 0) return 0;
        var map = new Dictionary<(int, bool), int>();
        var used = new HashSet<(int, bool)>();
        foreach (var look in looks)
        {
            var pool = new List<(int job, int w)>();
            foreach (var r in Roster)
            {
                if (r.From > chapter) continue;
                if (r.Job == DarkKnight && !wotl) continue;
                if (r.Job == Arithmetician && !(runtime && ArithAim.On)) continue; // only with AI3's aiming, at battle load
                if (r.Job == Mime && looks.Count < 3) continue;
                if (used.Contains((r.Job, look.female))) continue;
                pool.Add((r.Job, r.Weight));
            }
            if (pool.Count == 0) { map[look] = look.job; continue; }
            int total = pool.Sum(q => q.w), pick = rng.Next(total), job = pool[^1].job;
            foreach (var q in pool) { if (pick < q.w) { job = q.job; break; } pick -= q.w; }
            map[look] = job; used.Add((job, look.female));
        }
        int changed = 0;
        for (int u = 0; u < Units; u++)
        {
            byte* x = block + u * UnitSize;
            if (x[0] == 0 || (x[24] & 0x30) != 0x10) continue;
            int job = x[10];
            if (!IsHuman(job)) continue;
            int nj = map[(job, (x[1] & 0x40) != 0)];
            if (nj == job) continue;
            x[10] = (byte)nj;
            // the job-level byte (+8) names the job by its index from Squire; Dark Knight's index is 20 (JP slot 20)
            int oldIdx = JobIndex(job), newIdx = JobIndex(nj);
            if (oldIdx >= 0 && x[8] == oldIdx && newIdx >= 0) x[8] = (byte)newIdx;
            changed++;
        }
        return changed;
    }

    private static bool IsHuman(int job) => job >= Squire && job <= Mime || job == DarkKnight;
    private static int JobIndex(int job) => job >= Squire && job <= Mime ? job - Squire : job == DarkKnight ? 20 : -1;
}
