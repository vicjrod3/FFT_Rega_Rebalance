namespace FFT.Regabonds.Rebalance;

/// <summary>
/// P5 story choices, rewards half (Regabond 2027-01-02, research/story_choices.md). Three battles open with a two-line
/// choice balloon; the answer is event variable 24 (0 = first line, 1 = second; fft-tic-reference behaviors/
/// StoryChoiceBalloon.md, CC BY 4.0). The merciful answer (the second line) earns a reward, listed on the victory page
/// through <see cref="ExtraSpoils"/> (items) and its gil hook (gil), so the game shows and gives them itself.
/// <list type="bullet">
/// <item>389 Mandalia Plain, "We must rescue their captive!": Phoenix Down x2 and 800 gil.</item>
/// <item>404 Araguay Woods, "Perhaps we could use it...": High Potion x2 and Ether x2.</item>
/// <item>407 Zaland, "We cannot stand by and watch!": Romandan Pistol.</item>
/// </list>
/// Read once per won battle (at the victory page), nothing per frame. Tests\nostorychoice.txt turns it off.
/// The enemy-list half is not built: the choice is made in the battle's opening scene, after the units are placed.
/// </summary>
internal static unsafe class StoryChoices
{
    private const int KeyRva = 0x1856930, Var24Rva = 0xD400C0; // battle entry key; event variable 24 (store 0x140D40060 + 24 * 4)
    public static nint Base;
    public static bool On;

    private static readonly Dictionary<int, (int[] items, int gil, string what)> Rewards = new()
    {
        [389] = (new[] { 253, 253 }, 800, "Phoenix Down x2, 800 gil"),
        [404] = (new[] { 241, 241, 243, 243 }, 0, "High Potion x2, Ether x2"),
        [407] = (new[] { 71 }, 0, "Romandan Pistol"),
    };

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nostorychoice.txt"))) { log("story choice rewards: off (Tests\\nostorychoice.txt).", false); return; }
        if (!ExtraSpoils.On) { log("story choice rewards: off - the victory-list hook isn't in.", true); return; }
        Base = b; On = true;
        ExtraSpoils.Providers.Add(Provide);
        ExtraSpoils.GilHooks.Add(Gil);
        log("story choice rewards: on (Mandalia, Araguay Woods, Zaland: the second answer adds its reward to the victory page).", false);
    }

    private static bool Merciful(out int key, out (int[] items, int gil, string what) r)
    {
        key = *(int*)(Base + KeyRva); r = default;
        if (!Rewards.TryGetValue(key, out r)) return false;
        int v = *(int*)(Base + Var24Rva);
        if (BattleLog.On) BattleLog.Write($"story choice: battle {key}, event variable 24 = {v}");
        return v == 1;
    }

    private static int Gil(int gil)
    {
        if (!On) return gil;
        try { if (Merciful(out _, out var r) && r.gil > 0) return gil + r.gil; } catch { }
        return gil;
    }

    private static void Provide(nint units, Func<int, bool> tryAdd)
    {
        if (!On) return;
        try
        {
            if (!Merciful(out int key, out var r)) return;
            int n = 0;
            foreach (int id in r.items) if (tryAdd(id)) n++;
            if (BattleLog.On) BattleLog.Write($"story choice: battle {key} reward {r.what}: {n} of {r.items.Length} item(s) listed");
        }
        catch { }
    }
}
