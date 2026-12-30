using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// After-move abilities stack (Regabond, 2026-12-22; 2.9.8): Lifefont, Manafont, Accrue EXP and Accrue JP all apply
/// when a unit has more than one (equipped plus innate). The game's after-move step (0x30C5A0) applies only the first
/// of them it finds. It writes the effect into the unit's result record, whose fields are separate (HP heal +0x08,
/// MP heal +0x0C, EXP +0x2A, JP +0x2B) and whose +0x27 is a bit set of effect kinds (0x40 HP heal, 0x10 MP heal,
/// 1 EXP/JP). Chakra heals HP and MP at once the same way. After the game's step, this fills in the others.
/// Movement bits: battle unit +0x9C bit 0x01 Lifefont, +0x9D 0x80 Manafont, 0x40 Accrue EXP, 0x20 Accrue JP.
/// Notes in research/multiple_reactions.md.
/// </summary>
internal sealed unsafe class MoveHooks
{
    private const string AfterMoveSig = "40 53 48 83 EC 20 8A 81 BC 01 00 00 48 8B D9 48 89 0D ?? ?? ?? ?? 48 81 C1 BE 01 00 00 48 89 0D";
    private const string GainSig = "8A 05 ?? ?? ?? ?? 41 B0 01 3C FE 75 61 8B 05 ?? ?? ?? ?? 8B 15 ?? ?? ?? ?? C1 E2 0B 33 15 ?? ??";

    [Function(CallingConventions.Microsoft)] public delegate int AfterMoveFn(byte* unit);
    [Function(CallingConventions.Microsoft)] public delegate byte GainFn();
    // The stop-tile flags (0x271AC0, skeewirt's Battle_ComputeStopTileFlags): bit 2 asks for the after-move step, and
    // the game sets it only from the four after-move bits, so Encore Step (no bit of its own) adds it itself.
    private const string StopFlagsSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 20 44 0F B6 41 51 48 8B F1 0F B6 51 50 41 B1 41";
    [Function(CallingConventions.Microsoft)] public delegate uint StopFlagsFn(byte* unit);
    private IHook<StopFlagsFn>? _stop; private StopFlagsFn? _stopFn;

    private IHook<AfterMoveFn>? _hook; private AfterMoveFn? _fn; private GainFn? _gain;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint after = exe.Find(AfterMoveSig), gain = exe.Find(GainSig);
        if (after == 0 || gain == 0) { log("after-move code not found - Lifefont/Manafont/Accrue don't stack.", true); return; }
        var h = new MoveHooks();
        h._gain = hooks.CreateWrapper<GainFn>((long)gain, out _);
        h._hook = hooks.CreateHook<AfterMoveFn>(h._fn = h.OnAfterMove, (long)after).Activate();
        nint stop = exe.Find(StopFlagsSig);
        if (stop != 0) h._stop = hooks.CreateHook<StopFlagsFn>(h._stopFn = h.OnStopFlags, (long)stop).Activate();
        else log("stop-tile flags not found - Encore Step won't trigger.", true);
        keep.Add(h);
        log($"after-move abilities stack (Lifefont, Manafont, Accrue EXP/JP; hook at 0x{after - baseAddress:X}).", false);
    }

    private uint OnStopFlags(byte* u)
    {
        uint f = _stop!.OriginalFunction(u);
        try { if (u != null && (*(ushort*)(u + 0x18) == PerformerHooks.EncoreStep || DreadMarch.Count(u) > 0 || StandFast.AnyBraced)) f |= 2; } catch { } // 2.40.x: + Dread March
        return f;
    }

    private int OnAfterMove(byte* u)
    {
        int r = _hook!.OriginalFunction(u);
        if (u != null && BattleLog.On && *(ushort*)(u + 0x18) == PerformerHooks.EncoreStep) BattleLog.Write($"after move: unit {u[1]} movement ability {*(ushort*)(u + 0x18)}, step result {r}");
        try { StandFast.Refresh(); } catch { } // 2.40.x: Stand Fast's aura follows every move
        if (r == 0) { PerformerHooks.AfterMove(u); DreadMarch.AfterMove(u); } // Encore Step (2.38.0), Dread March (2.40.x)
        if (r != 0 || u == null) return r;
        bool life = (u[0x9C] & 0x01) != 0, mana = (u[0x9D] & 0x80) != 0, exp = (u[0x9D] & 0x40) != 0, jp = (u[0x9D] & 0x20) != 0;
        if ((life ? 1 : 0) + (mana ? 1 : 0) + (exp ? 1 : 0) + (jp ? 1 : 0) < 2) return r;
        byte* s = u + 0x1BE; // the unit's result record, as the game's step uses it
        var added = new List<string>();
        if (life && (s[0x27] & 0x40) == 0) { *(ushort*)(s + 8) = (ushort)((*(ushort*)(u + 0x32) + 9) / 10); s[0x27] |= 0x40; added.Add($"Lifefont +{*(ushort*)(s + 8)} HP"); }
        if (mana && (s[0x27] & 0x10) == 0) { *(ushort*)(s + 0xC) = (ushort)((*(ushort*)(u + 0x36) + 9) / 10); s[0x27] |= 0x10; added.Add($"Manafont +{*(ushort*)(s + 0xC)} MP"); }
        if (exp && s[0x2A] == 0)
        {
            int v = _gain!();
            if ((u[0x99] & 0x20) != 0) v *= 2;
            s[0x2A] = (byte)Math.Min(255, v); s[0x27] |= 1; added.Add($"Accrue EXP +{s[0x2A]}");
        }
        if (jp && s[0x2B] == 0)
        {
            int v = _gain!();
            if ((u[0x99] & 0x40) != 0 || (*(int*)(u + 0x1F8) & 0x800) != 0) v *= 2;
            s[0x2B] = (byte)Math.Min(255, v); s[0x27] |= 1; added.Add($"Accrue JP +{s[0x2B]}");
        }
        if (added.Count > 0 && BattleLog.On) BattleLog.Write($"after move: {BattleLog.Unit(u)} also gets {string.Join(", ", added)} (vanilla applies only the first)");
        return r;
    }
}
