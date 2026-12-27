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
/// exactly what would let story events fire (research/guild_uniques.md). The name does: each return is named with
/// its generation (Regabond, 2026-12-22): "Mustadio II", then "Mustadio III" if that copy falls too.
/// Fallen/returned.txt keeps "hired id gen name" and "fallen id gen" lines: a unique is offered again only when its
/// latest copy has fallen. Ids alive in the current roster are skipped (an older save).
/// The name field (record +0xDC, unit +0x14C, 0x40 bytes, from the game's unit-to-roster copy 0x274EB8) is written in
/// the encoding the generic candidate's own name uses (UTF-16 or UTF-8, detected); if it isn't recognized, the
/// name is left alone and the log says so.
/// </summary>
internal static unsafe class UniqueReturn
{
    public const int OfferOneIn = 3, FeeMultiplier = 3, MaxNameChars = 15;
    private const int RName = 0xDC, UName = 0x14C, NameBytes = 0x40;
    private static readonly Dictionary<int, string> BaseName = new()
    {
        [13] = "Orlandeau", [15] = "Reis", [18] = "Marach", [26] = "Marach", [22] = "Mustadio", [34] = "Mustadio",
        [25] = "Rapha", [41] = "Rapha", [30] = "Agrias", [52] = "Agrias", [31] = "Beowulf", [42] = "Meliadoul",
        [47] = "Meliadoul", [50] = "Cloud",
    };
    public static int ReturningGen = 0; public static string? ReturningName;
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
    /// <summary>2.21.0 Tests\uniquetest.txt: every Guild list offers a returning unique, picked from the uniques now in
    /// the roster (as if one had fallen), so the offer, name, Brave/Faith and 3x fee can be checked in one visit with no
    /// story character lost. Nothing is written to Fallen/ for such an offer; don't hire it (that copy would be real).</summary>
    public static bool TestMode;

    public static (int id, byte[] rec)? Pick(Random rng, byte* roster, int rosterCount, int rosterSize)
    {
        ReturningIndex = ReturningId = -1;
        _roster = roster; _rosterCount = rosterCount; _rosterSize = rosterSize; _pendingName = null;
        // 2.25.6: returning uniques are off (Regabond: the Guild preview shows young Ramza's face for any unique, and that
        // path wasn't found; "if we can't nail that down, we'll need to abandon bringing specials back"). The code stays
        // dormant: Tests\uniquetest.txt still offers one for testing; Fallen/ records are still kept.
        if (!TestMode) return null;
        if (TestMode)
        {
            var mine = new List<(int, byte[])>();
            for (int i = 0; i < rosterCount; i++)
            {
                byte* r = roster + i * rosterSize;
                if (r[RSlot] == 0xFF || r[RId] == 0 || r[RId] >= 0x80 || Never.Contains(r[RId]) || JobFor(r[RJob]) < 0) continue;
                var b = new byte[rosterSize]; for (int k = 0; k < rosterSize; k++) b[k] = r[k];
                mine.Add((r[RId], b));
            }
            if (mine.Count > 0) return mine[rng.Next(mine.Count)];
        }
        string file = Path.Combine(Dir, "uniques.jsonl");
        if (FallenHooks.Dir == null || !File.Exists(file) || rng.Next(OfferOneIn) != 0) return null;
        var (hired, fell) = History();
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
        // Offered when no copy is out there: never hired back, or its latest copy fell too.
        bool Free(int id) => !hired.TryGetValue(id, out int g) || (fell.TryGetValue(id, out int f) && f >= g);
        var ok = latest.Where(kv => !Never.Contains(kv.Key) && Free(kv.Key) && !alive.Contains(kv.Key) && JobFor(kv.Value[RJob]) >= 0).ToList();
        if (ok.Count == 0) return null;
        var pick = ok[rng.Next(ok.Count)];
        return (pick.Key, pick.Value);
    }

    private static (Dictionary<int, int> hired, Dictionary<int, int> fell) History()
    {
        var hired = new Dictionary<int, int>(); var fell = new Dictionary<int, int>();
        string rf = Path.Combine(Dir, "returned.txt");
        if (!File.Exists(rf)) return (hired, fell);
        foreach (string l in File.ReadAllLines(rf))
        {
            string[] t = l.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length < 3 || !int.TryParse(t[1], out int id) || !int.TryParse(t[2], out int g)) continue;
            var d = t[0] == "hired" ? hired : t[0] == "fallen" ? fell : null;
            if (d != null) d[id] = Math.Max(d.TryGetValue(id, out int o) ? o : 0, g);
        }
        return (hired, fell);
    }

    private static string Roman(int n)
    {
        string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
        return n <= 10 ? r[n] : n.ToString();
    }

    /// <summary>Reads a name field: (text, utf16) or null when it doesn't look like a name.</summary>
    private static (string text, bool utf16)? ReadName(byte* p)
    {
        if (p[0] < 0x20) return null;
        if (p[1] == 0)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i + 1 < NameBytes; i += 2) { char c = (char)(p[i] | p[i + 1] << 8); if (c == 0) break; if (c < 0x20) return null; sb.Append(c); }
            return (sb.ToString(), true);
        }
        int n = 0; while (n < NameBytes && p[n] != 0) n++;
        if (n == NameBytes) return null;
        try { return (System.Text.Encoding.UTF8.GetString(p, n), false); } catch { return null; }
    }

    private const int CandidateBytes = 0x234;
    /// <summary>2.22.0: the candidate's name text isn't at the roster's +0xDC (2.21.0 run). Looks for it: the record's
    /// first run of 3-15 letters (UTF-16 or UTF-8) that starts with a capital, +0xDC first.</summary>
    private static int FindName(byte* rec, int size)
    {
        if (Plausible(rec + RName)) return RName;
        for (int o = 0; o + NameBytes <= size; o++) if (Plausible(rec + o)) return o;
        return -1;
    }
    private static bool Plausible(byte* p)
    {
        var n = ReadName(p);
        if (n == null) return false;
        string t = n.Value.text;
        if (t.Length < 3 || t.Length > MaxNameChars || !char.IsUpper(t[0])) return false;
        foreach (char c in t) if (!char.IsLetter(c) && c != ' ' && c != '\'') return false;
        return true;
    }

    // 2.22.0 fallback: after a hire, the roster slot that just filled gets the returning name (checked each UI tick
    // until it appears, at most ~30 s).
    private static string? _pendingName; private static bool[]? _occupied; private static int _pendingTicks;
    private static byte* _roster; private static int _rosterCount, _rosterSize;
    public static void Tick()
    {
        if (_occupied == null || _roster == null) return;
        try
        {
            if (++_pendingTicks > 1800) { BattleLog.Write("guild: returning name not written (no new roster entry seen)"); _occupied = null; return; }
            for (int i = 0; i < _rosterCount; i++)
            {
                byte* r = _roster + i * _rosterSize;
                if (_occupied[i] || r[RSlot] == 0xFF) continue;
                var cur = ReadName(r + RName);
                if (cur == null) continue; // not copied yet
                string name = _pendingName!;
                bool ok = WriteName(r + RName, name, cur.Value.utf16);
                BattleLog.Write(ok ? $"guild: roster slot {i} renamed \"{cur.Value.text}\" -> \"{name}\"" : $"guild: roster slot {i} name too long for {name}");
                _occupied = null; return;
            }
        }
        catch { _occupied = null; }
    }

    private static bool WriteName(byte* p, string name, bool utf16)
    {
        byte[] b = utf16 ? System.Text.Encoding.Unicode.GetBytes(name) : System.Text.Encoding.UTF8.GetBytes(name);
        if (b.Length + (utf16 ? 2 : 1) > NameBytes) return false;
        for (int i = 0; i < NameBytes; i++) p[i] = i < b.Length ? b[i] : (byte)0;
        return true;
    }

    /// <summary>Names candidate rec for its generation. Returns the name used, or null when left alone.</summary>
    private static string? Name(byte* rec, int id, out string why)
    {
        var (hired, _) = History();
        ReturningGen = (hired.TryGetValue(id, out int g) ? g : 1) + 1;
        why = "";
        if (!BaseName.TryGetValue(id, out string? bn)) { why = "no base name for this id"; return null; }
        string suffix = " " + Roman(ReturningGen);
        string name = (bn.Length + suffix.Length > MaxNameChars ? bn[..(MaxNameChars - suffix.Length)] : bn) + suffix;
        _pendingName = name; // 2.22.0: also written into the roster after the hire, if the candidate has no name text
        // 2.23.3: generic units carry a name id (+0x230, 0x100.. men, 0x200.. women, rolled by 0x275310) and an empty
        // name text (+0xDC). The game's name getter (0x1E8B7C(name id, text)) shows the text instead of the table name
        // when the text isn't empty and the name entry allows a custom name (generic names do). The text is UTF-8.
        if (rec[RName] == 0)
        {
            if (!WriteName(rec + RName, name, false)) { why = "name too long for the field"; return null; }
            return name;
        }
        int at = FindName(rec, CandidateBytes);
        if (at < 0) { why = "candidate name field not recognized; the name goes on after the hire"; return null; }
        var cur = ReadName(rec + at)!;
        if (!WriteName(rec + at, name, cur.Value.utf16)) { why = "name too long for the field"; return null; }
        if (at != RName) BattleLog.Write($"guild: candidate name text found at +0x{at:X} (\"{cur.Value.text}\")");
        return name;
    }

    /// <summary>Called when a generic party member falls: if it's a returned copy (by its name), the next return is free.</summary>
    public static void CopyFell(byte* unit)
    {
        try
        {
            var n = ReadName(unit + UName);
            if (n == null || FallenHooks.Dir == null) return;
            string rf = Path.Combine(Dir, "returned.txt");
            if (!File.Exists(rf)) return;
            foreach (string l in File.ReadAllLines(rf))
            {
                string[] t = l.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length == 4 && t[0] == "hired" && t[3] == n.Value.text)
                {
                    File.AppendAllText(rf, $"fallen {t[1]} {t[2]}" + Environment.NewLine);
                    BattleLog.Write($"fallen unique copy: {t[3]} fell; the next return is generation {int.Parse(t[2]) + 1}");
                    return;
                }
            }
        }
        catch { }
    }

    // 2.24.0 (Regabond, 2026-12-26: "the actual character portrait and sprite and their actual scaled stats, no
    // placeholder generics"): the returning copy is the real character again. It takes the unique's character id
    // (portrait, sprite, name and story identity all follow it), gender, birthday bytes (+0x05/+0x06), name id
    // (+0x230), Brave/Faith, its own job (story jobs: job id = character id), and its raw stats as they were when it
    // fell, grown (or shrunk) to the party's level with that job's growth by the game's level-up rule. No gear, no
    // learned abilities; the generic job levels its career needs are earned as before. Story safety: it is offered only
    // after the original fell (so after it joined), never while that id is in the roster, never for the "Never" ids;
    // with the copy in the party the game sees what vanilla sees when that character never fell.
    public static bool RealCopy = true;
    public static int NativeJob = -1;
    private const int RLevelAt = 0x1D, RRawAt = 0x20, RNameId = 0x230;

    /// <summary>The unique's own job: story jobs have the character's id; otherwise the job it had.</summary>
    private static int OwnJob(int id, int job) => JobFor(id) >= 0 && id < 0x4A ? id : job;

    /// <summary>Turns candidate rec into the returning copy (before the career runs). Returns the target job index.</summary>
    public static int Prepare(byte* rec, byte[] u, int index, int id, Func<int, int, int>? growth = null)
    {
        rec[RBrave] = u[RBrave]; rec[RFaith] = u[RFaith];
        for (int s = 0; s < 7; s++) *(ushort*)(rec + REquip + 2 * s) = 0;
        ReturningIndex = index; ReturningId = id; NativeJob = -1;
        if (RealCopy && growth != null && u.Length >= RNameId + 2)
        {
            int job = OwnJob(id, u[RJob]), from = Math.Max(1, (int)u[RLevelAt]), to = Math.Max(1, (int)rec[RLevelAt]);
            var st = new System.Text.StringBuilder();
            for (int s = 0; s < 5; s++)
            {
                int g = growth(job, s);
                if (g < 2) { st.Clear(); break; }
                long raw = u[RRawAt + 3 * s] | u[RRawAt + 3 * s + 1] << 8 | u[RRawAt + 3 * s + 2] << 16;
                if (to > from) for (int l = from; l < to; l++) raw = Math.Min(0xFFFFFF, raw + raw / (g + l));
                else for (int l = from - 1; l >= to; l--) raw = raw * (g + l) / (g + l + 1);
                byte* p = rec + RRawAt + 3 * s; p[0] = (byte)raw; p[1] = (byte)(raw >> 8); p[2] = (byte)(raw >> 16);
                st.Append(s == 0 ? "" : "/").Append(raw);
            }
            if (st.Length > 0)
            {
                rec[RId] = u[RId]; rec[RGender] = u[RGender]; rec[5] = u[5]; rec[6] = u[6];
                // 2.24.1: the candidate keeps its generic name id. A story name id (0x1E for Agrias) shows the table
                // name and ignores the name text (2.24.0 run: "Agrias", no "II"); a generic id shows the text.
                NativeJob = job;
                BattleLog.Write($"guild: returning unique 0x{id:X2} as itself: job {job}, raw HP/MP/Sp/PA/MA {st} (Lv{from} -> Lv{to}), name id 0x{*(ushort*)(rec + RNameId):X}");
            }
            else BattleLog.Write($"guild: returning unique 0x{id:X2}: job {job} has no growth values; generic copy instead");
        }
        ReturningName = Name(rec, id, out string why);
        BattleLog.Write(ReturningName != null ? $"guild: returning unique 0x{id:X2} named {ReturningName}" : $"guild: returning unique 0x{id:X2} keeps its generic name ({why})");
        return JobFor(u[RJob]);
    }

    public static bool GenderMatches(byte* rec, byte[] u) => (rec[RGender] & 0xC0) == (u[RGender] & 0xC0);

    /// <summary>2.24.0: a returned copy carries the unique's id, so it falls as that unique: its generation is closed.</summary>
    public static void RealFell(int id)
    {
        try
        {
            if (FallenHooks.Dir == null) return;
            var (hired, fell) = History();
            if (!hired.TryGetValue(id, out int g) || (fell.TryGetValue(id, out int f) && f >= g)) return;
            File.AppendAllText(Path.Combine(Dir, "returned.txt"), $"fallen {id} {g}" + Environment.NewLine);
            BattleLog.Write($"fallen unique copy: 0x{id:X2} (generation {g}) fell; the next return is generation {g + 1}");
        }
        catch { }
    }

    /// <summary>Called at the hire of candidate index: records the id so it isn't offered again.</summary>
    public static void Hired(int index)
    {
        if (index != ReturningIndex || ReturningId < 0) return;
        if (ReturningName == null && _pendingName != null && _roster != null)
        {
            _occupied = new bool[_rosterCount]; _pendingTicks = 0;
            for (int i = 0; i < _rosterCount; i++) _occupied[i] = _roster[i * _rosterSize + RSlot] != 0xFF;
            ReturningName = _pendingName;
        }
        if (!TestMode) try { Directory.CreateDirectory(Dir); File.AppendAllText(Path.Combine(Dir, "returned.txt"), $"hired {ReturningId} {ReturningGen} {ReturningName ?? "?"}" + Environment.NewLine); } catch { }
        BattleLog.Write($"guild: returning unique 0x{ReturningId:X2} hired ({ReturningName ?? "generic name"}, generation {ReturningGen})");
        ReturningIndex = ReturningId = -1;
    }
}
