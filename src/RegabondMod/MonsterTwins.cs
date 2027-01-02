namespace FFT.Regabonds.Rebalance;

/// <summary>
/// MR3 (Regabond 2027-01-02, research/monster_review.md): job rows 169-173 are a second Red Panther, Goblin, Black
/// Goblin, Bomb and Chocobo with their own stats. In the game's battle entries only 169 is used (battles 513 and 527);
/// 170-173 appear in none. At battle load (Battle_PlaceEntryUnits, once per battle, from PartyScale) every entry on one of
/// these rows takes its main row (103, 97, 98, 100, 94), so those units play like their twins and the five rows are free
/// for other use. Entry byte +0x0A is the job (fft-tic-reference BattleSpawnEntry, CC BY 4.0).
/// Tests\nomonstertwins.txt turns it off.
/// </summary>
internal static unsafe class MonsterTwins
{
    public static bool On = true;
    private const int Units = 16, UnitSize = 40, Job = 0x0A;
    private static readonly Dictionary<byte, byte> Main = new() { [169] = 103, [170] = 97, [171] = 98, [172] = 100, [173] = 94 };

    public static void Apply(byte* e, int key)
    {
        if (!On || e == null) return;
        for (int u = 0; u < Units; u++)
        {
            byte* x = e + u * UnitSize;
            if (x[0] == 0 || !Main.TryGetValue(x[Job], out byte to)) continue;
            if (BattleLog.On) BattleLog.Write($"monster twins: battle {key} entry {u} job {x[Job]} -> {to}");
            x[Job] = to;
        }
    }
}
