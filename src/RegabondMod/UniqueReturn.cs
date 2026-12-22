namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Fallen story characters come back through the Warriors' Guild (Regabond, 2026-12-22: option A, "generic copy").
/// FallenHooks.RememberUnique keeps each fallen unique's roster record in Fallen/uniques.jsonl. When the Guild list is
/// rolled, sometimes (<see cref="OfferOneIn"/>) one candidate of the same gender becomes a returning unique:
///   - it stays a generic unit (character id 0x80/0x81), so no story event can see it;
///   - its job is the generic job closest to the unique's (<see cref="JobFor"/>; unknown jobs fall back to a plain
///     generic recruit and the offer is skipped), with the job levels it needs earned but no abilities learned;
///   - its Brave and Faith are the unique's; gear is removed; level and JP follow the party like any recruit;
///   - its fee is <see cref="FeeMultiplier"/>× the scaled fee.
/// The unique's own sprite and name can't come along: for story units the sprite follows the character id, which is
/// exactly what would let story events fire (research/guild_uniques.md). Hired ids go to Fallen/returned.txt and
/// aren't offered again; ids alive in the current roster are skipped (an older save).
/// </summary>
internal static unsafe class UniqueReturn
{
    public const int OfferOneIn = 3, FeeMultiplier = 3;
    private const int RId = 0x00, RSlot = 0x01, RJob = 0x02, RGender = 0x04, REquip = 0x0E, RBrave = 0x1E, RFaith = 0x1F;
    private static readonly HashSet<int> Never = new() { 1, 2, 3, 4, 5, 6, 12, 17, 20, 23, 44, 48, 72 };

    /// <summary>Generic job index (0 Squire .. 19 Mime) for a story job id, or -1.</summary>
    public static int JobFor(int job) => job switch
    {
        >= 74 and <= 93 => job - 74,
        3 or 5 or 30 or 52 or 13 or 36 or 37 or 42 or 47 or 31 or 166 or 50 or 61 or 32 or 40 or 8 or 27 or 51 or 9 => 2, // knights -> Knight
        22 or 34 or 43 or 63 => 3,            // Machinist -> Archer
        25 or 41 => 12,                       // Skyseer -> Geomancer
        18 or 26 or 70 => 11,                 // Netherseer -> Mystic
        15 => 13,                             // Dragonkin -> Dragoon
        21 or 68 => 7,                        // Astrologer -> Time Mage
        16 or 167 or 20 or 44 or 48 => 5,     // Celebrant, Cleric -> White Mage
        17 or 23 or 165 => 2,                 // Fell Knight -> Knight
        38 or 45 or 46 => 15,                 // Nightblade, Assassin -> Ninja
        39 or 66 => 6,                        // Sorcerer -> Black Mage
        71 => 8,
        162 => 9,                             // Sky Pirate -> Thief
        163 or 1 or 2 or 4 or 7 => 0,         // Game Hunter, Squire -> Squire
        _ => -1,
    };

    public static int ReturningIndex = -1, ReturningId = -1;

    private static string Dir => Path.Combine(FallenHooks.Dir ?? "", "Fallen");

    /// <summary>Picks a remembered unique to offer, or null.</summary>
    public static (int id, byte[] rec)? Pick(Random rng, byte* roster, int rosterCount, int rosterSize)
    {
        ReturningIndex = ReturningId = -1;
        string file = Path.Combine(Dir, "uniques.jsonl");
        if (FallenHooks.Dir == null || !File.Exists(file) || rng.Next(OfferOneIn) != 0) return null;
        var returned = new HashSet<int>();
        string rf = Path.Combine(Dir, "returned.txt");
        if (File.Exists(rf)) foreach (string l in File.ReadAllLines(rf)) if (int.TryParse(l.Trim(), out int v)) returned.Add(v);
        var alive = new HashSet<int>();
        for (int i = 0; i < rosterCount; i++) { byte* r = roster + i * rosterSize; if (r[RSlot] != 0xFF) alive.Add(r[RId]); }
        var latest = new Dictionary<int, byte[]>();
        foreach (string line in File.ReadAllLines(file))
        {
            int ip = line.IndexOf("\"id\":", StringComparison.Ordinal), rp = line.IndexOf("\"record\":\"", StringComparison.Ordinal);
            if (ip < 0 || rp < 0) continue;
            int id = int.Parse(new string(line.Skip(ip + 5).TakeWhile(char.IsDigit).ToArray()));
            string hex = new string(line.Skip(rp + 10).TakeWhile(c => c != '"').ToArray());
            if (hex.Length < 0x40 * 2) continue;
            latest[id] = Convert.FromHexString(hex);
        }
        var ok = latest.Where(kv => !Never.Contains(kv.Key) && !returned.Contains(kv.Key) && !alive.Contains(kv.Key) && JobFor(kv.Value[RJob]) >= 0).ToList();
        if (ok.Count == 0) return null;
        var pick = ok[rng.Next(ok.Count)];
        return (pick.Key, pick.Value);
    }

    /// <summary>Turns candidate rec into the returning copy (before the career runs). Returns the target job index.</summary>
    public static int Prepare(byte* rec, byte[] u, int index, int id)
    {
        rec[RBrave] = u[RBrave]; rec[RFaith] = u[RFaith];
        for (int s = 0; s < 7; s++) *(ushort*)(rec + REquip + 2 * s) = 0;
        ReturningIndex = index; ReturningId = id;
        return JobFor(u[RJob]);
    }

    public static bool GenderMatches(byte* rec, byte[] u) => (rec[RGender] & 0xC0) == (u[RGender] & 0xC0);

    /// <summary>Called at the hire of candidate index: records the id so it isn't offered again.</summary>
    public static void Hired(int index)
    {
        if (index != ReturningIndex || ReturningId < 0) return;
        try { Directory.CreateDirectory(Dir); File.AppendAllText(Path.Combine(Dir, "returned.txt"), ReturningId + Environment.NewLine); } catch { }
        BattleLog.Write($"guild: returning unique 0x{ReturningId:X2} hired");
        ReturningIndex = ReturningId = -1;
    }
}
