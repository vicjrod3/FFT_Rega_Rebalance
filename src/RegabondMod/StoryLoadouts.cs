namespace FFT.Regabonds.Rebalance;

/// <summary>Story loadouts, Ch1-4 (research/battle_audit.md; Regabond 2026-12-31: "Your ch1-4 revisions look good. Let's
/// use them."). The audit's job swaps, secondaries, reactions, supports, movement and seeded gear, written by
/// tools/story_loadouts.py into <see cref="Edits"/> (StoryLoadoutsData.cs), are applied to the battle's 16 entries in
/// memory at battle load (PartyScale.BattleLoad, before any unit is built and before Hard's edits), so the shipped
/// battle files stay as they are. A slot is only edited when it still holds the vanilla job the table was made for (another
/// mod's battle files, or a changed slot, leave it alone). Dark Knight (160) becomes Samurai without WotL Restoration;
/// a Performer swap on a woman is the Dancer without it. Once per battle load; nothing per frame.
/// Tests\nostoryloadouts.txt turns it off.</summary>
internal static unsafe partial class StoryLoadouts
{
    private const int UnitSize = 40;
    public static bool On { get; private set; }
    private static readonly Dictionary<int, List<(int Slot, int Offset, int Value)>> ByBattle = new();
    private static readonly Dictionary<(int, int), int> VanillaJob = new();

    public static void Install(string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nostoryloadouts.txt"))) { log("Story loadouts: off (Tests\\nostoryloadouts.txt).", false); return; }
        foreach (var (b, s, o, v) in Edits)
        {
            if (!ByBattle.TryGetValue(b, out var l)) ByBattle[b] = l = new();
            l.Add((s, o, v));
        }
        foreach (var (b, s, j) in Expected) VanillaJob[(b, s)] = j;
        On = true;
        log($"Story loadouts: {Edits.Length} edits in {ByBattle.Count} story battles (Ch1-4).", false);
    }

    /// <summary>Called once per battle load with this battle's 16 entries.</summary>
    public static void Apply(byte* e, int key)
    {
        if (!On || e == null || !ByBattle.TryGetValue(key, out var list)) return;
        int done = 0, skipped = 0;
        var bad = new HashSet<int>();
        foreach (var (slot, _, _) in list)
            if (slot < 0 || slot >= 16 || !VanillaJob.TryGetValue((key, slot), out int want) || e[slot * UnitSize + 0x0A] != want && !Mine(e, key, slot)) bad.Add(slot);
        foreach (var (slot, off, value) in list)
        {
            if (bad.Contains(slot)) { skipped++; continue; }
            byte* u = e + slot * UnitSize;
            if (off == 0x0A)
            {
                int job = value;
                if (job == 160 && !RandomSquads.Wotl) job = 88;
                if (job == 91 && !RandomSquads.Wotl && u[0] == 0x81) job = 92;
                u[off] = (byte)job;
            }
            else if (off is 0x0C or 0x0E or 0x10) *(ushort*)(u + off) = (ushort)value;
            else u[off] = (byte)value;
            done++;
        }
        if (BattleLog.On) BattleLog.Write($"story loadouts: battle {key}: {done} edits{(skipped > 0 ? $", {skipped} skipped (slot {string.Join(",", bad)} not the vanilla unit)" : "")}");
    }

    /// <summary>The slot already carries our job swap (the battle was loaded again from the same entries).</summary>
    private static bool Mine(byte* e, int key, int slot)
    {
        foreach (var (s, o, v) in ByBattle[key])
            if (s == slot && o == 0x0A) { int j = e[slot * UnitSize + 0x0A]; return j == v || j == 88 && v == 160 || j == 92 && v == 91; }
        return false;
    }
}
