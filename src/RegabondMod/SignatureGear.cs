using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.41.x signature weapons (Regabond 2026-12-30; research/unique_signature_gear.md): each unique character
/// keeps their signature weapon type(s) in any job.
/// <list type="bullet">
/// <item>Hooked at the game's Unit_ApplyEquipAbilities (skeewirt's fft-tic-reference, CC BY 4.0: 0x27788C). That is
/// the one place where the Equip support abilities add item classes to the unit work record's 5-byte equipable-class
/// mask (+0x52..+0x56). Every build calls it: from the save (the party menus copy the mask to the party record +115,
/// which the equip list and the shops test), the battle build, the equip preview and the job-row reloads.</item>
/// <item>After the game's own bits, the unit's identity marker (work +0, the character id) picks the extra classes.
/// No per-frame work: it runs only when a unit is built.</item>
/// <item>Enemy copies of a unique get the same mask. Their gear comes from the battle entry, so this only matters if
/// an entry asks for automatic gear.</item>
/// </list></summary>
internal static unsafe class SignatureGear
{
    private const string Sig = "8A 81 98 00 00 00 84 C0 79 04 80 49 54 09 B2 10 A8 40 74 03 08 51 54";
    public const int NinjaBlade = 2, Sword = 3, KnightSword = 4, Katana = 5, Rod = 7, Gun = 10, Pole = 16;
    private const int Mask = 0x52;

    /// <summary>Character id (unit marker) -> extra item classes.</summary>
    public static readonly Dictionary<int, int[]> Classes = new()
    {
        [1] = new[] { Sword }, [2] = new[] { Sword }, [3] = new[] { Sword },                 // Ramza
        [22] = new[] { Gun }, [34] = new[] { Gun },                                           // Mustadio
        [30] = new[] { Sword, KnightSword }, [52] = new[] { Sword, KnightSword },             // Agrias
        [42] = new[] { Sword, KnightSword }, [47] = new[] { Sword, KnightSword },             // Meliadoul
        [13] = new[] { Sword, KnightSword },                                                  // Orlandeau
        [31] = new[] { Sword },                                                               // Beowulf
        [25] = new[] { Rod }, [41] = new[] { Rod },                                           // Rapha
        [18] = new[] { Pole }, [26] = new[] { Pole },                                         // Marach
        [50] = new[] { Sword, KnightSword, Katana, NinjaBlade },                              // Cloud: every sword (Regabond)
        [162] = new[] { Gun },                                                                // Balthier
        [163] = new[] { Sword },                                                              // Luso
    };

    [Function(CallingConventions.Microsoft)] public delegate byte ApplyFn(nint work);
    private static IHook<ApplyFn>? _hook; private static ApplyFn? _fn;
    private static bool _off;
    private static Action<string, bool>? _log;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        _log = log;
        nint a = exe.Find(Sig);
        if (a == 0) { log("Signature weapons: game code not found - off.", true); return; }
        // The routine is a leaf that only changes al and dl, and two callers (0x275C4B, 0x2760B6) pass rcx on to the next
        // call without reloading it. A managed hook clobbers rcx, so the work pointer became stack garbage and opening the
        // party menu crashed (2026-12-31 test run). The stub keeps rcx and r8-r11 as the game expects.
        _hook = RegSave.CreateHook<ApplyFn>(hooks, _fn = OnApply, (long)a, 1, 8, 9, 10, 11).Activate();
        keep.Add(_hook);
        log($"Signature weapons: unique characters keep their weapon types in any job (hook at 0x{a - baseAddress:X}).", false);
    }

    private static byte OnApply(nint work)
    {
        byte r = _hook!.OriginalFunction(work);
        if (_off || work == 0) return r;
        try
        {
            byte* w = (byte*)work;
            if (Classes.TryGetValue(w[0], out int[]? cs))
                foreach (int c in cs) w[Mask + c / 8] |= (byte)(0x80 >> (c % 8));
        }
        catch (Exception e) { _off = true; _log?.Invoke($"Signature weapons: {e.Message} - off.", true); }
        return r;
    }
}
