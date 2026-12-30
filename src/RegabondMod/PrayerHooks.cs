using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x Prayer (ability 40, White Magicks; Regabond 2026-12-29: yes to Brave/Faith abilities): one ally gains
/// Faith +10. Its action row copies Steel (formula 58: always lands, writes Brave + Y into the target's result record
/// +0x18, tools/prayer.py); this hook moves that change to the Faith byte (+0x19) when the formula runs for ability 40,
/// so the forecast and the result both show Faith. The stock aux record of id 40 is empty, so its AI flags (the u32 at
/// +4) are copied from Steel's (151) once at load.
/// 2.40.x Inner Calm (ability 115, was the Thief's Steal EXP; Regabond 2026-12-30): the Monk calms itself, Brave +10 and
/// Faith -10 for the battle. Same formula 58 row (self, tools/inner_calm.py); this hook adds the Faith loss (+0x19 without
/// the raise bit). Steal EXP's AI flags, animation and effect (a theft aimed at a foe) are replaced by Steel's at load.</summary>
internal static unsafe class PrayerHooks
{
    public const ushort Prayer = 40, Steel = 151, InnerCalm = 115;
    public const int InnerCalmFaithLoss = 10;
    // Formula_58_Steel (0x306044, skeewirt): mov cl,[Y]; mov rax,[result]; or cl,80h; mov [rax+18h],cl; mov byte [rax+27h],1; ret
    private const string F58Sig = "8A 0D ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 80 C9 80 88 48 18 C6 40 27 01 C3";
    private const int AuxRva = 0x787F80, AnimRva = 0x672DA0, EffectRva = 0x683500, FormulaAbilityRva = 0x7B0778;

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    private static IHook<VoidFn>? _hook; private static VoidFn? _fn;
    private static byte** _result; private static ushort* _ability;

    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint a, nint size, uint prot, out uint old);

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, Action<string, bool> log, List<object> keep)
    {
        nint f = exe.Find(F58Sig);
        if (f == 0) { log("Prayer: formula 58 not found - Prayer raises Brave instead of Faith.", true); return; }
        _result = (byte**)(f + 13 + *(int*)(f + 9));
        _ability = (ushort*)(b + FormulaAbilityRva);
        _hook = hooks.CreateHook<VoidFn>(_fn = OnSteel, (long)f).Activate(); keep.Add(_hook);
        uint* aux40 = (uint*)(b + AuxRva + 8 * Prayer + 4), aux151 = (uint*)(b + AuxRva + 8 * Steel + 4);
        if (*aux40 == 0 && VirtualProtect((nint)aux40, 4, 0x04, out uint old))
        { *aux40 = *aux151; VirtualProtect((nint)aux40, 4, old, out _); }
        Copy(b + AuxRva + 8 * InnerCalm + 4, b + AuxRva + 8 * Steel + 4, 4);
        Copy(b + AnimRva + 3 * InnerCalm, b + AnimRva + 3 * Steel, 3);
        Copy(b + EffectRva + 2 * InnerCalm, b + EffectRva + 2 * Steel, 2);
        log($"Prayer: ability 40 gives Faith (formula 58 hook at 0x{f - b:X}; AI flags 0x{*aux40:X8}).", false);
    }

    private static void Copy(nint dst, nint src, int n)
    {
        if (!VirtualProtect(dst, n, 0x04, out uint old)) return;
        Buffer.MemoryCopy((void*)src, (void*)dst, n, n);
        VirtualProtect(dst, n, old, out _);
    }

    private static void OnSteel()
    {
        _hook!.OriginalFunction();
        try
        {
            if (*_ability == StandFast.Id) { byte* q = *_result; if (q != null && !StandFast.Simulating) q[0x18] = 0; StandFast.Brace(*((byte**)_result - 1)); return; } // the target slot sits just before the result pointer
            if (*_ability == InnerCalm) { byte* q = *_result; if (q != null) q[0x19] = InnerCalmFaithLoss; return; } // Faith -10 (no raise bit)
            if (*_ability != Prayer) return;
            byte* r = *_result;
            if (r == null) return;
            r[0x19] = r[0x18]; r[0x18] = 0;
        }
        catch { }
    }
}
