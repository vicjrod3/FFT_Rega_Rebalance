using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>P15 (Regabond 2027-01-02, "S3 + c"): prices sit near 40% of vanilla, so gil comes in slower too.
/// <list type="bullet">
/// <item><b>Starting gil</b> 7,500 -> <see cref="StartGil"/>: the new-game reset (GameState_ResetParty, skeewirt's
/// fft-tic-reference, CC BY 4.0) sets game variable 44 with <c>mov edx, 7500</c> (0x284629); its immediate is patched.
/// Only a new game is affected.</item>
/// <item><b>Battle gil</b> x<see cref="BattlePercent"/>%: the victory page's spoils step (BattleSpoils_Collect,
/// 0x2726CC, once per won battle) sums the battle's gil into its spoils block (0x376CEE0: +44 the units' gil, +48 and
/// +52 the level bonuses). After it runs, the three sums are scaled, so the victory page shows and pays the new amount.
/// Treasure, selling and steals are unchanged.</item>
/// </list>
/// No per-frame work. Tests\skip.txt: "GilEconomy.Start" or "GilEconomy.Battle" (or "GilEconomy" for both).</summary>
internal static unsafe class GilEconomy
{
    public const int StartGil = 2500, BattlePercent = 50;
    private const int StartImm = 0x28462A, CollectRva = 0x2726CC, SpoilsRva = 0x376CEE0;
    private static readonly byte[] StartStock = { 0xB9, 0x2C, 0x00, 0x00, 0x00, 0xBA, 0x4C, 0x1D, 0x00, 0x00 };
    private static readonly byte[] CollectStock = { 0x48, 0x89, 0x5C, 0x24, 0x10, 0x48, 0x89, 0x74, 0x24, 0x18, 0x57, 0x48, 0x83, 0xEC, 0x20 };

    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint a, nuint size, uint prot, out uint old);
    [Function(CallingConventions.Microsoft)] public delegate nint CollectFn(nint a, nint b, nint c, nint d);
    private static IHook<CollectFn>? _hook; private static CollectFn? _fn;
    private static nint _base;

    public static void Install(IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep, ISet<string> skip)
    {
        _base = b;
        if (!skip.Contains("GilEconomy.Start"))
        {
            byte* p = (byte*)(b + StartImm - 6);
            bool stock = true; for (int i = 0; i < StartStock.Length; i++) if (p[i] != StartStock[i]) stock = false;
            if (!stock) log("Starting gil: left at 7,500 - the game's code isn't the stock code.", true);
            else if (!VirtualProtect(b + StartImm, 4, 0x40, out uint old)) log("Starting gil: left at 7,500 - memory is protected.", true);
            else { *(int*)(b + StartImm) = StartGil; VirtualProtect(b + StartImm, 4, old, out _); log($"Starting gil: {StartGil:N0} on a new game (was 7,500).", false); }
        }
        if (!skip.Contains("GilEconomy.Battle"))
        {
            if (ExtraSpoils.On)
            {
                // ExtraSpoils already hooks BattleSpoils_Collect (a second hook there fails the stock-byte check), so
                // the scaling runs first in its gil list, before mission and story-choice bonuses are added
                ExtraSpoils.GilHooks.Insert(0, Scale);
                log($"Battle gil: {BattlePercent}% of the game's victory gil (through the extra-spoils hook).", false);
                return;
            }
            byte* c = (byte*)(b + CollectRva);
            for (int i = 0; i < CollectStock.Length; i++) if (c[i] != CollectStock[i]) { log("Battle gil: left at 100% - the game's code isn't the stock code.", true); return; }
            _hook = hooks.CreateHook<CollectFn>(_fn = OnCollect, (long)(b + CollectRva)).Activate();
            keep.Add(_hook); keep.Add(_fn);
            log($"Battle gil: {BattlePercent}% of the game's victory gil.", false);
        }
    }

    private static int Scale(int units)
    {
        try
        {
            byte* s = (byte*)(_base + SpoilsRva);
            int g1 = *(int*)(s + 48), g2 = *(int*)(s + 52);
            *(int*)(s + 48) = g1 * BattlePercent / 100;
            *(int*)(s + 52) = g2 * BattlePercent / 100;
            int r = units * BattlePercent / 100;
            if (BattleLog.On) BattleLog.Write($"battle gil x{BattlePercent}%: units {units} level {g1} gap {g2} -> {r} {*(int*)(s + 48)} {*(int*)(s + 52)}");
            return r;
        }
        catch { return units; }
    }

    private static nint OnCollect(nint a, nint b, nint c, nint d)
    {
        nint r = _hook!.OriginalFunction(a, b, c, d);
        try
        {
            byte* s = (byte*)(_base + SpoilsRva);
            int g0 = *(int*)(s + 44), g1 = *(int*)(s + 48), g2 = *(int*)(s + 52);
            *(int*)(s + 44) = g0 * BattlePercent / 100;
            *(int*)(s + 48) = g1 * BattlePercent / 100;
            *(int*)(s + 52) = g2 * BattlePercent / 100;
            if (BattleLog.On) BattleLog.Write($"battle gil x{BattlePercent}%: units {g0} level {g1} gap {g2} -> {*(int*)(s + 44)} {*(int*)(s + 48)} {*(int*)(s + 52)}");
        }
        catch { }
        return r;
    }
}
