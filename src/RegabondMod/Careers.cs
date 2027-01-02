namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Recruit career paths (Regabond, 2026-12-22; 2.9.11; notes in research/recruit_careers.md). Each Guild recruit spends a
/// level-scaled JP budget on a career: a target job, the job levels its unlock chain needs (earned as total JP in each job,
/// part of it spent on random abilities of that job), and random abilities of the target job. The recruit joins as the
/// target job. What isn't spent goes to GJP. Rarely (<see cref="BulkGjpOneIn"/>) a recruit skips the career and keeps the
/// whole budget as GJP instead.
/// Record layout (roster / candidate): +0x02 job, +0x04 gender (0x80 male, 0x40 female), +0x0E equipment (7 words),
/// +0x2F unlocked jobs (24 bits, big-endian; bit 23 - j = job index j), +0x32 learned abilities (3 bytes per job: 16 action
/// bits then 8 reaction/support/movement bits, highest bit first), +0x74 job levels (a nibble per job, even j = high),
/// +0x80 JP and +0xAE total JP (a word per job; slot 22 = GJP). Found in the game's AddJp (0x283664) and unlock (0x348684).
/// </summary>
internal sealed unsafe class Careers
{
    // 2.9.11 constants (Regabond, 2026-12-22: careers mustn't go overboard; recruits keep a bundle of GJP).
    public const int JpPerLevel = 150, SpreadPercent = 25, JpCap = 9999;
    public const int CareerPercent = 55;              // (2.9.11-2.9.18; unused since 2.9.19)
    // 2.9.19 (Regabond: recruits had almost no abilities in their prerequisite jobs and lots of unspent JP; closer to the
    // game's random units, with enough GJP for a couple of abilities, and none that can't function): GJP is a fixed
    // share of the budget, the whole rest is the career (earned in the chain and target jobs and mostly spent on
    // abilities there), and the job JP every recruit starts with is mostly spent too.
    public const int GjpPercent = 20, SpendPercent = 85, TargetSharePercent = 55;
    public const int BulkGjpOneIn = 16, BulkCareerPercent = 15, BulkGjpPercent = 125; // rare finds: light career, bulk GJP
    public const int MinTargetAbilities = 2, MaxTargetAbilities = 4;
    private const int Jobs = 20, GjpSlot = 22, FirstJob = 74;
    private const int RSecondary = 0x07, RReaction = 0x08, RSupport = 0x0A, RMovement = 0x0C;
    private const int RJob = 0x02, RGender = 0x04, REquip = 0x0E, RUnlock = 0x2F, RLearned = 0x32, RLevels = 0x74, RJp = 0x80, RTotal = 0xAE;
    private static readonly string[] Names = { "Squire", "Chemist", "Knight", "Archer", "Monk", "White Mage", "Black Mage", "Time Mage",
        "Summoner", "Thief", "Orator", "Mystic", "Geomancer", "Dragoon", "Samurai", "Ninja", "Arithmetician", "Bard", "Dancer", "Mime" };

    private sealed class Job
    {
        public int Index, Id, Cmd;
        public int[] Need = new int[Jobs];
        public (int Id, int Cost)[] Act = Array.Empty<(int, int)>(), Rsm = Array.Empty<(int, int)>();
        public HashSet<int> Items = new();
    }

    private readonly Job[] _jobs = new Job[Jobs];
    private readonly Func<int, int, int> _threshold; // (job slot, level) -> total JP the level needs (the game's 0x2CC008)
    private readonly Random _rng;

    public static Careers? Load(string path, Func<int, int, int> threshold, Random rng, Action<string, bool> log)
    {
        if (!File.Exists(path)) { log("Careers.txt missing - recruits get no career path.", true); return null; }
        var c = new Careers(threshold, rng);
        foreach (string raw in File.ReadAllLines(path))
        {
            string[] t = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (t.Length < 3 || t[0] != "job") continue;
            var j = new Job { Index = int.Parse(t[1]), Id = int.Parse(t[2]) };
            int ci = Array.IndexOf(t, "cmd");
            if (ci > 0) j.Cmd = int.Parse(t[ci + 1]);
            int at = Array.IndexOf(t, "need");
            for (int k = 0; k < Jobs; k++) j.Need[k] = int.Parse(t[at + 1 + k]);
            (int, int)[] Pairs(string key)
            {
                int i = Array.IndexOf(t, key);
                return i < 0 || i + 1 >= t.Length ? Array.Empty<(int, int)>() : t[i + 1].Split(',').Select(p => p.Split(':'))
                    .Select(p => (int.Parse(p[0]), int.Parse(p[1]))).ToArray();
            }
            j.Act = Pairs("act"); j.Rsm = Pairs("rsm");
            int it = Array.IndexOf(t, "items");
            if (it >= 0 && it + 1 < t.Length) foreach (string s in t[it + 1].Split(',')) if (int.TryParse(s, out int v)) j.Items.Add(v);
            if (j.Index is >= 0 and < Jobs) c._jobs[j.Index] = j;
        }
        if (c._jobs.Any(j => j == null)) { log("Careers.txt incomplete - recruits get no career path.", true); return null; }
        Current = c;
        return c;
    }

    public static Careers? Current { get; private set; }

    /// <summary>JP cost of a generic job's ability by its learned-bit index (0-15 actions, 16-23 reaction/support/movement),
    /// or 0 when unknown.</summary>
    public int Cost(int job, int bit)
    {
        if (job < 0 || job >= Jobs) return 0;
        var j = _jobs[job];
        return bit < 16 ? (bit < j.Act.Length ? j.Act[bit].Cost : 0) : (bit - 16 < j.Rsm.Length ? j.Rsm[bit - 16].Cost : 0);
    }

    private Careers(Func<int, int, int> threshold, Random rng) { _threshold = threshold; _rng = rng; }

    /// <summary>The one gender rule (Regabond, 2026-12-22: the gender locks are to go; drop this when they do).
    /// Performer (2.9.11) is one job on two ids: 91 for men, 92 for women.</summary>
    public static bool GenderAllows(int job, byte gender) => job switch { 17 => (gender & 0x80) != 0, 18 => (gender & 0x40) != 0, _ => true };

    private int Level(int slot, int total)
    {
        int lv = 0;
        for (int l = 1; l <= 8; l++) if (total >= _threshold(slot, l)) lv++;
        return Math.Max(1, lv);
    }

    /// <summary>P10 (Regabond 2027-01-02: "Guild recruits showed up as Summoners and Dragoons at party average level 2"):
    /// a job's tier is the number of other jobs its whole unlock chain needs (Squire, Chemist 0; Knight, Archer, White
    /// and Black Mage 1; Monk, Thief, Time Mage, Mystic 2; Summoner, Orator, Geomancer 3; Dragoon, Samurai 4; Ninja,
    /// Arithmetician 6, Bard, Dancer 8). A picked career's tier may be at most <see cref="MaxTier"/> for the recruit's
    /// level (about the party's average): levels 1-7 tier 1, 8-14 tier 2, 15-21 tier 3, 22-29 tier 4, 30+ any.
    /// Returning uniques keep their own job.</summary>
    public static int Tier(int[] chain, int job) { int n = 0; for (int k = 0; k < chain.Length; k++) if (chain[k] >= 2 && k != job) n++; return n; } // a need of 1 is the free Squire level every chain gets
    public static int MaxTier(int level) => level < 8 ? 1 : level < 15 ? 2 : level < 22 ? 3 : level < 30 ? 4 : 99;

    /// <summary>All the job levels the target's unlock needs, following each needed job's own needs too.</summary>
    private int[] Chain(int target)
    {
        var need = new int[Jobs];
        var todo = new Stack<int>(); todo.Push(target);
        while (todo.Count > 0)
        {
            int j = todo.Pop();
            for (int k = 0; k < Jobs; k++)
                if (_jobs[j].Need[k] > need[k]) { need[k] = _jobs[j].Need[k]; todo.Push(k); }
        }
        if (target != 0 && need[0] < 1) need[0] = 1;
        return need;
    }

    /// <param name="forceTarget">A job index to use as the target (returning uniques), or -1 to pick one.</param>
    /// <param name="learn">False: job levels are earned but no abilities are learned (returning uniques).</param>
    public string Apply(byte* rec, int level, int forceTarget = -1, bool learn = true)
    {
        byte gender = rec[RGender];
        ushort* jp = (ushort*)(rec + RJp), total = (ushort*)(rec + RTotal);
        int budget = JpPerLevel * level * (100 + _rng.Next(-SpreadPercent, SpreadPercent + 1)) / 100;
        bool rare = forceTarget < 0 && _rng.Next(BulkGjpOneIn) == 0;
        int gjpShare = rare ? budget * BulkGjpPercent / 100 : budget * GjpPercent / 100;
        int cap = forceTarget >= 0 ? budget : rare ? budget * BulkCareerPercent / 100 : budget - gjpShare;
        int abilities = rare ? _rng.Next(1, 3) : Math.Clamp(MinTargetAbilities + level / 30, MinTargetAbilities, MaxTargetAbilities);
        // Targets: every generic job whose unlock chain fits in 80% of the career share (no Mime, which equips nothing,
        // and no Dark/Onion Knight). Pricier careers are likelier, so higher levels lean to deeper jobs.
        if (!learn) abilities = 0;
        var options = new List<(int job, int[] chain, int cost)>();
        for (int j = 0; j < Jobs - 1; j++)
        {
            if (!GenderAllows(j, gender)) continue;
            int[] chain = Chain(j);
            int cost = 0;
            for (int k = 0; k < Jobs; k++) if (chain[k] > 1 && k != j) cost += Math.Max(0, _threshold(k, chain[k]) - total[k]);
            if (forceTarget < 0 && Tier(chain, j) > MaxTier(level)) continue; // P10 tier gate
            if (forceTarget >= 0 ? j == forceTarget : cost <= cap * 80 / 100) options.Add((j, chain, cost));
        }
        if (options.Count == 0)
        {
            int all = rare ? gjpShare : budget;
            jp[GjpSlot] = (ushort)Math.Min(JpCap, jp[GjpSlot] + all); total[GjpSlot] = (ushort)Math.Min(JpCap, total[GjpSlot] + all);
            return $"no career fits (budget {budget}); {all} GJP";
        }
        // 2.27.4 (Regabond: lean to jobs a party would likely have at this level/chapter; rarer jobs less often): the
        // weight falls with the job's unlock cost against the career share (a cheap chain for this level is common, one
        // that barely fits is ~1/4 as likely) and with its chain depth (each prerequisite job: x4/5). Was 100 + cost/4,
        // which made the deepest jobs the likeliest.
        int Weight((int job, int[] chain, int cost) o)
        {
            int depth = 0; for (int k = 0; k < Jobs; k++) if (o.chain[k] > 0 && k != o.job && k != 0) depth++;
            double w = 1000.0 / (100 + o.cost * 300.0 / Math.Max(1, cap));
            for (int k = 0; k < depth; k++) w *= 0.8;
            return Math.Max(1, (int)(w * 10));
        }
        int sum = options.Sum(Weight), pick = _rng.Next(sum);
        var (target, need, _) = options[0];
        foreach (var o in options) { pick -= Weight(o); if (pick < 0) { (target, need, _) = o; break; } }

        int left = cap, careerSpent = 0;
        var learned = new List<string>();
        // The chain: earn each needed job's level, then spend that job's JP on random abilities, keeping its vanilla leftover.
        for (int k = 0; k < Jobs; k++)
        {
            if (k == target || need[k] <= 1) continue;
            int add = Math.Max(0, _threshold(k, need[k]) - total[k]);
            add = Math.Min(add, left); left -= add; careerSpent += add;
            int keep = jp[k];
            total[k] = (ushort)Math.Min(JpCap, total[k] + add); jp[k] = (ushort)Math.Min(JpCap, jp[k] + add);
            int spent = 0, n = learn ? Learn(rec, k, jp[k] - keep, out spent, weight: false) : 0;
            jp[k] = (ushort)(jp[k] - spent);
            learned.Add($"{Names[k]} Lv{need[k]} ({n} learned)");
        }
        int tn, unspent;
        if (!learn || forceTarget >= 0 && !learn)
        {
            tn = 0;
            unspent = Math.Max(0, budget - careerSpent);
        }
        else
        {
            // 2.9.19: the target earns its share of what's left (abilities first, cheaper ones likelier; the rest stays
            // as its job JP); the remainder is spread over the chain jobs and Squire as extra earned JP.
            int share = left * TargetSharePercent / 100;
            tn = Learn(rec, target, share, out int tspent, weight: true, max: Math.Max(abilities, 99));
            total[target] = (ushort)Math.Min(JpCap, total[target] + share);
            jp[target] = (ushort)Math.Min(JpCap, jp[target] + share - tspent);
            careerSpent += share; left -= share;
            var spread = Enumerable.Range(0, Jobs).Where(k => k != target && (need[k] > 0 || k == 0)).ToList();
            for (int i = 0; i < spread.Count && left > 0; i++)
            {
                int k = spread[i], add = i == spread.Count - 1 ? left : left / (spread.Count - i);
                total[k] = (ushort)Math.Min(JpCap, total[k] + add); jp[k] = (ushort)Math.Min(JpCap, jp[k] + add);
                left -= add; careerSpent += add;
            }
            // Every job's JP (career and the JP the game gave the recruit) is mostly spent on its abilities.
            int extra = 0;
            for (int k = 0; k < Jobs; k++)
            {
                if (jp[k] == 0) continue;
                int n = Learn(rec, k, jp[k] * SpendPercent / 100, out int sp, weight: k == target);
                jp[k] = (ushort)(jp[k] - sp);
                if (k == target) tn += n; else extra += n;
            }
            if (extra > 0) learned.Add($"{extra} more learned across jobs");
            learned.Add(Functional(rec, target, need));
            unspent = gjpShare;
        }
        jp[GjpSlot] = (ushort)Math.Min(JpCap, jp[GjpSlot] + unspent); total[GjpSlot] = (ushort)Math.Min(JpCap, total[GjpSlot] + unspent);

        // Job levels from total JP (never lowered), then unlocks as the game works them out (only ever added).
        for (int k = 0; k < Jobs; k++)
        {
            int lv = Level(k, total[k]);
            byte* b = rec + RLevels + k / 2;
            int old = (k & 1) == 0 ? *b >> 4 : *b & 0xF;
            if (lv <= old) continue;
            *b = (k & 1) == 0 ? (byte)((*b & 0x0F) | lv << 4) : (byte)((*b & 0xF0) | lv);
        }
        int unlock = rec[RUnlock] << 16 | rec[RUnlock + 1] << 8 | rec[RUnlock + 2];
        unlock |= 1 << 23;
        for (int j = 1; j < Jobs; j++)
        {
            if (!GenderAllows(j, gender)) continue;
            bool ok = true;
            for (int k = 0; k < Jobs && ok; k++) if (_jobs[j].Need[k] > JobLevel(rec, k)) ok = false;
            if (ok) unlock |= 1 << (23 - j);
        }
        rec[RUnlock] = (byte)(unlock >> 16); rec[RUnlock + 1] = (byte)(unlock >> 8); rec[RUnlock + 2] = (byte)unlock;

        // Join as the target job; gear the job can't use comes off (item 0 = nothing).
        rec[RJob] = (byte)(FirstJob + target);
        var removed = new List<int>();
        for (int s = 0; s < 7; s++)
        {
            ushort* e = (ushort*)(rec + REquip + 2 * s);
            int id = *e & 0x3FF;
            if (id != 0 && id < 0xFE && !_jobs[target].Items.Contains(id)) { removed.Add(id); *e = 0; }
        }
        string kit = Kit(rec, target);
        return $"{(rare ? "rare find, light career " : "")}{Names[target]} (budget {budget}, career {careerSpent}): {(learned.Count > 0 ? string.Join(", ", learned) + "; " : "")}" +
               $"{Names[target]} {tn} learned, Lv{JobLevel(rec, target)}; {unspent} to GJP" + (removed.Count > 0 ? $"; gear removed {string.Join(",", removed)}" : "") + kit;
    }

    /// <summary>Sets the secondary skillset and the reaction / support / movement from what the recruit has learned
    /// (record +0x07 skillset id, +0x08 / +0x0A / +0x0C ability ids, as the game copies them from unit +0x13..+0x19).
    /// Only learned abilities are used, so nothing is equipped that the unit couldn't pick itself.</summary>
    private string Kit(byte* rec, int target)
    {
        var secondary = new List<int>();
        var react = new List<int>(); var support = new List<int>(); var move = new List<int>();
        for (int k = 0; k < Jobs; k++)
        {
            byte* bits = rec + RLearned + 3 * k;
            int unlocked = rec[RUnlock] << 16 | rec[RUnlock + 1] << 8 | rec[RUnlock + 2];
            if (k != target && _jobs[k].Cmd != 0 && (bits[0] | bits[1]) != 0 && (unlocked & (1 << (23 - k))) != 0) secondary.Add(k);
            for (int i = 0; i < _jobs[k].Rsm.Length && i < 8; i++)
            {
                int id = _jobs[k].Rsm[i].Id;
                if (id == 0 || (bits[2] & (0x80 >> i)) == 0) continue;
                (id < 454 ? react : id < 486 ? support : move).Add(id);
            }
        }
        var parts = new List<string>();
        if (secondary.Count > 0) { int k = secondary[_rng.Next(secondary.Count)]; rec[RSecondary] = (byte)_jobs[k].Cmd; parts.Add($"secondary {Names[k]}"); }
        void Set(List<int> l, int off, string what) { if (l.Count == 0) return; int id = l[_rng.Next(l.Count)]; *(ushort*)(rec + off) = (ushort)id; parts.Add($"{what} {id}"); }
        Set(react, RReaction, "reaction"); Set(support, RSupport, "support"); Set(move, RMovement, "movement");
        return parts.Count > 0 ? "; " + string.Join(", ", parts) : "";
    }

    /// <summary>2.9.19: no recruit that can't function. If no job other than the target has a learned action ability
    /// (no secondary skillset), the cheapest action of the best-levelled chain job (else Squire) is learned; if no reaction
    /// or support is learned anywhere, the cheapest of the chain's / target's is. Free: these are a gift.</summary>
    private string Functional(byte* rec, int target, int[] need)
    {
        var notes = new List<string>();
        bool hasAction = false, hasRs = false;
        for (int k = 0; k < Jobs; k++)
        {
            byte* bits = rec + RLearned + 3 * k;
            if (k != target && _jobs[k].Cmd != 0 && (bits[0] | bits[1]) != 0) hasAction = true;
            for (int i = 0; i < _jobs[k].Rsm.Length && i < 8; i++)
                if (_jobs[k].Rsm[i].Id is > 0 and < 486 && (bits[2] & (0x80 >> i)) != 0) hasRs = true;
        }
        if (!hasAction)
        {
            int k = Enumerable.Range(0, Jobs).Where(j => j != target && (need[j] > 0 || j == 0) && _jobs[j].Cmd != 0)
                .OrderByDescending(j => JobLevel(rec, j)).DefaultIfEmpty(0).First();
            int best = -1;
            for (int i = 0; i < _jobs[k].Act.Length && i < 16; i++)
                if (_jobs[k].Act[i].Id != 0 && _jobs[k].Act[i].Cost > 0 && (best < 0 || _jobs[k].Act[i].Cost < _jobs[k].Act[best].Cost)) best = i;
            if (best >= 0) { rec[RLearned + 3 * k + best / 8] |= (byte)(0x80 >> (best % 8)); notes.Add($"gift: a {Names[k]} action"); }
        }
        if (!hasRs)
        {
            int bk = -1, bi = -1;
            for (int k = 0; k < Jobs; k++)
            {
                if (k != target && need[k] == 0 && k != 0) continue;
                for (int i = 0; i < _jobs[k].Rsm.Length && i < 8; i++)
                {
                    var (id, cost) = _jobs[k].Rsm[i];
                    if (id is > 0 and < 486 && cost > 0 && (bk < 0 || cost < _jobs[bk].Rsm[bi].Cost)) { bk = k; bi = i; }
                }
            }
            if (bk >= 0) { rec[RLearned + 3 * bk + 2] |= (byte)(0x80 >> bi); notes.Add($"gift: {Names[bk]} R/S {_jobs[bk].Rsm[bi].Id}"); }
        }
        return notes.Count > 0 ? string.Join(", ", notes) : "functional";
    }

    private static int JobLevel(byte* rec, int k) { byte b = rec[RLevels + k / 2]; return (k & 1) == 0 ? b >> 4 : b & 0xF; }

    /// <summary>Learns random not-yet-learned abilities of job k within the JP given; returns how many.</summary>
    private int Learn(byte* rec, int k, int jp, out int spent, bool weight, int max = int.MaxValue)
    {
        spent = 0;
        byte* bits = rec + RLearned + 3 * k;
        var pool = new List<(int bit, int cost)>();
        for (int i = 0; i < _jobs[k].Act.Length && i < 16; i++) if (_jobs[k].Act[i].Id != 0 && _jobs[k].Act[i].Cost > 0) pool.Add((i, _jobs[k].Act[i].Cost));
        for (int i = 0; i < _jobs[k].Rsm.Length && i < 8; i++) if (_jobs[k].Rsm[i].Id != 0 && _jobs[k].Rsm[i].Cost > 0) pool.Add((16 + i, _jobs[k].Rsm[i].Cost));
        pool.RemoveAll(p => (bits[p.bit / 8] & (0x80 >> (p.bit % 8))) != 0);
        int n = 0;
        while (n < max)
        {
            int room = jp - spent;
            var can = pool.Where(p => p.cost <= room).ToList();
            if (can.Count == 0) break;
            // Cheaper abilities likelier for the target job; even odds along the chain.
            int total = can.Sum(p => weight ? 100000 / (p.cost + 50) : 1), r = _rng.Next(Math.Max(1, total));
            var pickd = can[0];
            foreach (var p in can) { r -= weight ? 100000 / (p.cost + 50) : 1; if (r < 0) { pickd = p; break; } }
            bits[pickd.bit / 8] |= (byte)(0x80 >> (pickd.bit % 8));
            spent += pickd.cost; n++;
            pool.Remove(pickd);
        }
        return n;
    }
}
