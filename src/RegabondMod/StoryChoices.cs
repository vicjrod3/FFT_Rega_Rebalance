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
/// <para>Enemy lists (built 2027-01-02, needs the reinforcement reveal of <see cref="Missions"/>): the choice is made in the
/// battle's opening scene, after the units are placed, so the units that depend on the answer are built hidden at load
/// (presence 0xC0: look loaded, not placed, not counted for victory) and the first real turn start puts them on the field
/// (the game's ScenePreview_ClaimForUnit, as event opcode 0x44 does) when the answer wants them. Otherwise they stay off.</para>
/// <list type="bullet">
/// <item>389: a Squire (entry 6) and the Red Panther (entry 7) come in on the merciful answer (Regabond: the hard answer drops them).</item>
/// <item>404: two more Goblins at (9,4), (10,4) and a Red Panther at (9,7) come in on the hard answer. They are entries 9-11 of
/// the battle entries the mod writes at start (EnemyLevels.Added): copies written at load got no unit record (2027-01-02 Dorter probe).</item>
/// <item>407: the opening event reveals the Knights itself (opcodes 0x45/0x44), so nothing can wait hidden; on the hard answer
/// the first turn start takes Knight entry 4 off the field instead, with event opcode 0x3E's steps (Missions.TakeOff).</item>
/// </list>
/// Tests\nostoryenemies.txt turns the enemy lists off (the rewards stay).
/// </summary>
internal static unsafe class StoryChoices
{
    private const int KeyRva = 0x1856930, Var24Rva = 0xD400C0; // battle entry key; event variable 24 (store 0x140D40060 + 24 * 4)
    public static nint Base;
    public static bool On, EnemiesOn;
    private const int UnitSize = 40;
    private static readonly List<int> _wait = new(), _takeOff = new();
    private static int _wantAnswer = -1, _key;
    /// <summary>True from a story-choice battle's load until its first real turn start.</summary>
    public static bool Waiting;
    /// <summary>Tests\\storychoiceprobe.txt: in Dorter (key 385) a copy of entry 8 is added hidden at (1,2) and comes in at the first turn, so the path can be tested without reaching the three battles.</summary>
    public static bool Probe;

    /// <summary>Araguay Woods' hard-answer units in the shipped entries (entry, job, unit id).</summary>
    private static readonly (int slot, byte job, byte id)[] AraguayAdded = { (9, 97, 0x87), (10, 97, 0x88), (11, 103, 0x89) };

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
        EnemiesOn = !File.Exists(Path.Combine(modDir, "Tests", "nostoryenemies.txt"));
        Probe = File.Exists(Path.Combine(modDir, "Tests", "storychoiceprobe.txt"));
        ExtraSpoils.Providers.Add(Provide);
        ExtraSpoils.GilHooks.Add(Gil);
        log("story choice rewards: on (Mandalia, Araguay Woods, Zaland: the second answer adds its reward to the victory page)" +
            (EnemiesOn ? "; enemy lists on (Mandalia, Araguay Woods, Zaland)." : "; enemy lists off (Tests\\nostoryenemies.txt)."), false);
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

    /// <summary>At battle load (PartyScale, after Hard mode): builds the answer-dependent units hidden.</summary>
    public static void Apply(byte* e, int key)
    {
        Waiting = false; _wait.Clear(); _takeOff.Clear(); _wantAnswer = -1; _key = key;
        if (e == null) return;
        if (!On || !EnemiesOn || !Missions.CanReveal)
        {
            // the story choices can't manage Araguay Woods' added entries: they stay off the field (the vanilla list)
            if (key == 404) foreach (var a in AraguayAdded) { byte* d = e + a.slot * UnitSize; if (d[0] != 0 && d[0x0A] == a.job && d[0x20] == a.id) Hide(e, a.slot); }
            return;
        }
        if (key == 389)
        {
            foreach (int u in new[] { 6, 7 }) if (Hide(e, u)) _wait.Add(u);
            _wantAnswer = 1;
        }
        else if (key == 404)
        {
            // the three units are in the battle entries the mod writes at start (EnemyLevels.Added): entries the game built.
            // Checked by job and unit id, so another mod's entries (or Encounters = Vanilla) are left alone.
            foreach (var a in AraguayAdded)
            {
                byte* d = e + a.slot * UnitSize;
                if (d[0] == 0 || d[0x0A] != a.job || d[0x20] != a.id) continue;
                if (Hide(e, a.slot)) _wait.Add(a.slot);
            }
            _wantAnswer = 0;
        }
        else if (key == 407 && Missions.CanTakeOff)
        {
            // Zaland: the opening event reveals the Knights itself, so nothing is hidden at load; on the hard answer the
            // first turn start takes Knight entry 4 off the field instead (event opcode 0x3E's steps, Missions.TakeOff)
            byte* k = e + 4 * UnitSize;
            if (k[0] != 0 && k[0x0A] == 76 && k[0x20] == 0x83) { _takeOff.Add(4); _wantAnswer = 0; }
        }
        else if (Probe && key == 385)
        {
            // Dorter: every enemy there is placed by the opening event, so the probe adds a copy of entry 8 (Black Mage) in
            // entry 9 with a unit id no event uses (0xF0), at the free tile (1,2), built hidden - the Araguay Woods case
            byte* src = e + 8 * UnitSize, d = e + 9 * UnitSize;
            if (src[0] != 0 && d[0] == 0)
            {
                Buffer.MemoryCopy(src, d, UnitSize, UnitSize);
                d[0x19] = 1; d[0x1A] = 2; d[0x1B] &= 0x7F; d[0x20] = 0xF0;   // lower layer
                if (Hide(e, 9)) _wait.Add(9);
            }
            _wantAnswer = int.MinValue; // any answer
        }
        Waiting = _wait.Count > 0 || _takeOff.Count > 0;
        if (Waiting && BattleLog.On) BattleLog.Write($"story choice: battle {key} entries {string.Join(",", _wait)} built hidden, entries {string.Join(",", _takeOff)} to take off - on answer {_wantAnswer}");
    }

    private static bool Hide(byte* e, int u)
    {
        byte* x = e + u * UnitSize;
        if (x[0] == 0) return false;
        x[24] = (byte)((x[24] & 0x3F) | 0xC0);
        return true;
    }

    /// <summary>The first real turn start of the battle (Missions' turn hook): the answer is known now.</summary>
    public static void OnFirstTurn()
    {
        Waiting = false;
        if (*(int*)(Base + KeyRva) != _key) return;
        int v = *(int*)(Base + Var24Rva);
        bool come = v == _wantAnswer || _wantAnswer == int.MinValue;
        if (BattleLog.On) BattleLog.Write($"story choice: battle {_key}, event variable 24 = {v} - entries {string.Join(",", _wait)} {(come ? "come in" : "stay off")}");
        if (come && _wait.Count > 0) Missions.RevealEntries(_wait);
        if (come) foreach (int s in _takeOff) Missions.TakeOff(s);
        else if (_takeOff.Count > 0 && BattleLog.On) BattleLog.Write($"story choice: battle {_key} entries {string.Join(",", _takeOff)} stay");
    }
}
