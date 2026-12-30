using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.41.x (Regabond 2026-12-30: "D1 + E2", "A2"). Two small hooks that lend the game's own passive bits for one
/// call each, so the game's own code does the rest (skeewirt's fft-tic-reference, CC BY 4.0: PassiveAbilitiesAreAPerUnitBitMap,
/// Unit_ListBattleCommands). Passive id n is bit 0x80 >> ((n - 422) &amp; 7) of unit byte +0x94 + ((n - 422) >> 3).
/// <list type="bullet">
/// <item><b>Defend for every unit (D1):</b> while the battle command list is built (Unit_ListBattleCommands, 0x30E010) the
/// unit's Evasive Stance bit (479, +0x9B 0x40) reads as set, so every unit gets the Evasive Stance command with the
/// game's own stance (Evading, status 6). Only the menu is changed: the AI still picks the stance only when 479 is its
/// equipped support word (AiEvasiveStanceReadsTheSupportWord), so enemies don't start defending every turn.</item>
/// <item><b>E2</b> (DamageCore): a unit in the stance (+0x61 0x02) takes 25% less HP damage.</item>
/// <item><b>Guardian (A2):</b> support 483 (was the unused "A483"). The game's Safeguard test (0x30647C, run when a
/// break or steal resolves) reads the target's Safeguard bit (475, +0x9A 0x04). If the target lacks it but it, or a
/// living ally directly next to it (1 tile), has Guardian (+0x9B 0x04), the bit is lent for that one call.</item>
/// </list>
/// Both run only when a menu is built or an action resolves; no per-frame work.</summary>
internal static unsafe class SquireGuard
{
    public const ushort GuardianId = 483;
    public const int DefendPercent = 75, GuardRange = 1;
    private const string ListSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 20 4C 8B C2 8B E9 E8 ?? ?? ?? ?? 4C 8B C8 48 85 C0 75 08 83 C8 FF";
    private const string SafeSig = "48 8B 05 ?? ?? ?? ?? 45 33 C9 48 8B 15 ?? ?? ?? ?? 45 0F B6 C1 F6 80 9A 00 00 00 04";
    private const int UStatus = 0x61, UX = 0x4F, UY = 0x50, UTeam = 0x1EE;

    [Function(CallingConventions.Microsoft)] public delegate long ListFn(uint slot, nint output);
    /// <summary>The Safeguard test is a leaf, and one caller (0x307F8D) keeps r10 across the call, which a managed hook
    /// clobbers (that crashed test 5). The hook therefore points at a small native stub that saves r10 and r11 around
    /// the managed handler.</summary>
    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    private static IHook<ListFn>? _list; private static ListFn? _listFn;
    private static IHook<VoidFn>? _safe; private static VoidFn? _safeFn;
    private static byte** _target; private static int* _simulating;
    public static bool DefendOn;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        _simulating = (int*)(b + 0x186AF80);
        nint l = exe.Find(ListSig);
        if (l != 0) { _list = hooks.CreateHook<ListFn>(_listFn = OnList, (long)l).Activate(); keep.Add(_list); DefendOn = true;
                      log($"Defend: every unit has the Evasive Stance command, {100 - DefendPercent}% less damage in the stance (hook at 0x{l - b:X}).", false); }
        else log("Defend: command list not found - only Evasive Stance users get the command.", true);
        nint s = exe.Find(SafeSig);
        if (s != 0)
        {
            _target = (byte**)(s + 7 + exe.Int32At(s + 3));
            nint stub = SaveR10R11(Marshal.GetFunctionPointerForDelegate(_safeFn = OnSafeguard));
            if (stub == 0) { log("Guardian: no memory for the hook stub - Guardian does nothing.", true); return; }
            _safe = hooks.CreateHook<VoidFn>((void*)stub, (long)s).Activate(); keep.Add(_safe); keep.Add(_safeFn);
            log($"Guardian: support {GuardianId} gives Safeguard to its unit and adjacent allies (hook at 0x{s - b:X}).", false);
        }
        else log("Guardian: Safeguard test not found - Guardian does nothing.", true);
    }

    [DllImport("kernel32.dll")] private static extern nint VirtualAlloc(nint addr, nuint size, uint type, uint protect);

    /// <summary>push r10; push r11; sub rsp,28h; mov rax,target; call rax; add rsp,28h; pop r11; pop r10; ret.
    /// Entry rsp is 8 mod 16, so after two pushes and 28h the call is made 16-aligned with its shadow space.</summary>
    private static nint SaveR10R11(nint target)
    {
        var c = new List<byte> { 0x41, 0x52, 0x41, 0x53, 0x48, 0x83, 0xEC, 0x28, 0x48, 0xB8 };
        c.AddRange(BitConverter.GetBytes((long)target));
        c.AddRange(new byte[] { 0xFF, 0xD0, 0x48, 0x83, 0xC4, 0x28, 0x41, 0x5B, 0x41, 0x5A, 0xC3 });
        nint stub = VirtualAlloc(0, (nuint)c.Count, 0x3000, 0x40);
        if (stub != 0) Marshal.Copy(c.ToArray(), 0, stub, c.Count);
        return stub;
    }

    private static long OnList(uint slot, nint output)
    {
        byte* u = slot <= 20 && ReactionHooks.Units != null ? ReactionHooks.Units + slot * 0x200 : null;
        bool lent = false;
        try { if (u != null && u[1] != 0xFF && (u[0x9B] & 0x40) == 0) { u[0x9B] |= 0x40; lent = true; } } catch { }
        try { return _list!.OriginalFunction(slot, output); }
        finally { if (lent) u[0x9B] &= 0xBF; }
    }

    private static bool Guardian(byte* u) => (u[0x9B] & 0x04) != 0;

    /// <summary>The unit k (0..20) whose Guardian covers t, or -1.</summary>
    private static int Guard(byte* t)
    {
        if (Guardian(t)) return (int)((t - ReactionHooks.Units) / 0x200);
        for (int k = 0; k < 21; k++)
        {
            byte* g = ReactionHooks.Units + k * 0x200;
            if (g == t || g[1] == 0xFF || (g[UStatus] & 0x60) != 0 || !Guardian(g)) continue;
            if ((g[UTeam] & 0x30) != (t[UTeam] & 0x30)) continue;
            if (Math.Abs(g[UX] - t[UX]) + Math.Abs(g[UY] - t[UY]) <= GuardRange) return k;
        }
        return -1;
    }

    private static void OnSafeguard()
    {
        byte* t = null; bool lent = false; int by = -1;
        try
        {
            t = *_target;
            if (ReactionHooks.IsUnit(t) && (t[0x9A] & 0x04) == 0 && (by = Guard(t)) >= 0) { t[0x9A] |= 0x04; lent = true; }
        }
        catch { }
        try { _safe!.OriginalFunction(); }
        finally
        {
            if (lent)
            {
                t[0x9A] &= 0xFB;
                if (BattleLog.On && (_simulating == null || *_simulating == 0))
                    BattleLog.Write($"Guardian: {BattleLog.Unit(t)} safeguarded by unit {by} (Safeguard lent for the break/steal check)");
            }
        }
    }
}
