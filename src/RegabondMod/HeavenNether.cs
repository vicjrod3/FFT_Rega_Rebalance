using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x Heaven's and Nether lines (abilities 169-180; Regabond 2026-12-30: "only randomize hits on available
/// targets within their aoe. But adjust the end result damage to be comparable with the randomness of vanilla").
/// Vanilla (skeewirt's fft-tic-reference: AnActionsStrikes, BattleRange_PickRandomTile):
/// <list type="bullet">
/// <item>Formulas 30 and 31 strike 1-10 times, weighted 5/5/10/10/20/20/10/10/5/5 % (5.5 on average).</item>
/// <item>Each strike lands on a random tile of the area (area 1: up to 5 tiles), so an empty tile wastes it. Every
/// unit in the area takes 5.5 / 5 = 1.1 strikes on average.</item>
/// </list>
/// Here:
/// <list type="bullet">
/// <item>Each strike picks only among area tiles that hold a unit (any team, as vanilla hits anyone there). With no
/// unit in the area it falls back to the game's own pick.</item>
/// <item>Each strike's damage is scaled by units / tiles of the area, so every unit still takes 1.1 strikes' worth on
/// average, as in vanilla; the spread is narrower.</item>
/// <item>The Heaven's line runs on formula 78 now (tools/unique_core.py), which the game strikes once; this hook gives it
/// the same weighted strike count. Nether keeps formula 31 and its own count.</item>
/// </list>
/// Event driven: once per action and once per strike, nothing per frame. Not during the forecast or the AI's practice
/// (the game only picks random tiles and throws the count outside them).</summary>
internal static unsafe class HeavenNether
{
    public const ushort First = 169, LastHeaven = 174, Last = 180;
    private const string BuildSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 56 41 57 48 83 EC 20 33 F6 66 C7 05 ?? ?? ?? ?? 01 00";
    private const string PickSig = "40 53 48 83 EC 20 B9 01 00 00 00 E8 ?? ?? ?? ?? 33 DB 8B C8 85 C0 79 15 33 C9 E8";
    private const int CountRva = 0x7B0762, TileXRva = 0x7B076C, AbilityRva = 0x7B0778, TilesRva = 0xD8DCB0, WidthRva = 0xC6AD6A,
                      SimulatingRva = 0x186AF80, WeightsRva = 0x9069D0;
    [Function(CallingConventions.Microsoft)] public delegate void BuildFn(byte* unit);
    [Function(CallingConventions.Microsoft)] public delegate byte* PickFn();
    private static IHook<BuildFn>? _build; private static BuildFn? _buildFn;
    private static IHook<PickFn>? _pick; private static PickFn? _pickFn;
    private static nint _b;
    private static readonly byte[] Weights = new byte[10];
    private static readonly Random Rng = new();
    private static readonly int[] Valid = new int[512];
    private static int _units, _tiles; // the last strike's pick: units and tiles in the area

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        _b = b;
        for (int i = 0; i < 10; i++) Weights[i] = *(byte*)(b + WeightsRva + i);
        nint p = exe.Find(PickSig), q = exe.Find(BuildSig);
        if (p == 0 || q == 0) { log("Heaven/Nether: a step was not found - their strikes keep the game's rules.", true); return; }
        _pick = hooks.CreateHook<PickFn>(_pickFn = OnPick, (long)p).Activate(); keep.Add(_pick);
        _build = hooks.CreateHook<BuildFn>(_buildFn = OnBuild, (long)q).Activate(); keep.Add(_build);
        log("Heaven/Nether: strikes pick only occupied tiles, damage x units / tiles.", false);
    }

    private static bool Simulating => *(int*)(_b + SimulatingRva) != 0;
    private static ushort Ability => *(ushort*)(_b + AbilityRva);
    private static bool Ours(ushort id) => id >= First && id <= Last;

    private static void OnBuild(byte* unit)
    {
        _build!.OriginalFunction(unit);
        try
        {
            ushort id = *(ushort*)(unit + 0x1A2);
            if (id < First || id > LastHeaven || Simulating || *(byte*)(_b + CountRva) != 1) return;
            int r = Rng.Next(100), n = 1;
            for (int i = 0; i < 10; i++) { if (r < Weights[i]) { n = i + 1; break; } r -= Weights[i]; }
            *(byte*)(_b + CountRva) = (byte)n;
            if (BattleLog.On) BattleLog.Write($"heaven/nether: ability {id} strikes {n}");
        }
        catch { }
    }

    private static byte* OnPick()
    {
        _units = _tiles = 0;
        ushort id = Ability;
        if (!Ours(id) || ReactionHooks.Units == null) return _pick!.OriginalFunction();
        int nv = 0, area = 0, w = 1;
        try
        {
            byte* tiles = (byte*)(_b + TilesRva);
            w = Math.Max(1, (int)*(byte*)(_b + WidthRva));
            for (int t = 0; t < 512; t++)
            {
                if ((tiles[t * 8 + 5] & 0x80) == 0) continue;
                area++;
                int x = (t & 0xFF) % w, y = (t & 0xFF) / w, lv = t >> 8;
                for (int k = 0; k < 21; k++)
                {
                    byte* u = ReactionHooks.Units + k * 0x200;
                    if (u[1] == 0xFF || (u[0x61] & 0x60) != 0) continue;
                    if (u[0x4F] == x && u[0x50] == y && (u[0x51] >> 7) == lv) { Valid[nv++] = t; break; }
                }
            }
        }
        catch { nv = 0; }
        byte* ret = _pick!.OriginalFunction();
        if (nv == 0 || area == 0) return ret;
        try
        {
            byte* tiles = (byte*)(_b + TilesRva);
            byte* xyz = (byte*)(_b + TileXRva);
            int c = Valid[Rng.Next(nv)];
            for (int t = 0; t < 512; t++) tiles[t * 8 + 5] &= 0x7F;
            tiles[c * 8 + 5] |= 0x80;
            xyz[0] = (byte)((c & 0xFF) % w); xyz[1] = (byte)((c & 0xFF) / w); xyz[2] = (byte)(c >> 8);
            _units = nv; _tiles = area;
            if (BattleLog.On) BattleLog.Write($"heaven/nether: strike on ({xyz[0]},{xyz[1]}) - {nv} unit(s) in {area} tile(s)");
        }
        catch { }
        return ret;
    }

    /// <summary>DamageCore: the strike's damage x units / tiles of the area (outside the forecast).</summary>
    public static int Scale(int dmg)
    {
        if (_tiles <= 0 || _units <= 0 || !Ours(Ability) || Simulating || dmg <= 0) return dmg;
        return Math.Max(1, (dmg * _units + _tiles / 2) / _tiles);
    }
}
