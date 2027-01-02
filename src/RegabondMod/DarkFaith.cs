using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Dark Knight low Faith (Regabond 2027-01-02): an ability cast from the Dark Knight's command (skillset 224) uses low
/// Faith, (100 - Faith), for the caster and the target, in place of Faith. Keyed to the command, not the job: a Dark
/// Knight's secondary skillset stays normal, a unit with the Dark Knight command as its secondary gets low Faith, and
/// Meliadoul's Spellblade (the same ability ids, her own command) is untouched.
/// The only Faith terms in the command are its six Spellblade spells (Blind, Silence, Sleep, Break, Dispel, Zombie:
/// formula 10, hit = (MA + X) x caster Faith x target Faith / 10000); Sanguine Sword and the other Darkness moves
/// use the target's Brave, not Faith.
/// How: Battle_ResolveAction copies the caster's and the target's Faith to the formula block (+5, +4) before the
/// formula runs; Formula_FaithScale turns them to 100 (Faith status) or 0 (Atheist) and multiplies. A hook on formula
/// 10's handler, when the caster's action command (+0x1A1) is 224, applies the statuses itself, writes 100 - Faith, and
/// hides the two status bits for the call (restored after), so Faith status gives 0 here and Atheist 100, as in
/// Formula_31 (Nether Iaido). The forecast and the AI run the same handler. Once per resolved target; nothing per frame.
/// Tests\nodkfaith.txt turns it off.
/// </summary>
internal sealed unsafe class DarkFaith
{
    public const byte DarkKnightCommand = 224;
    private const int UCommand = 0x1A1, UStatus = 0x65; // status byte: 0x80 Faith, 0x40 Atheist
    // Formula_10 (0x3074EC) and Formula_FaithScale (0x306258), stock bytes with their call/rip offsets
    private const string F10Sig = "48 83 EC 28 E8 7B F8 FF FF 85 C0 75 0E E8 2A FB FF FF 85 C0 75 05 E8 85 F4 FF FF 48 83 C4 28 C3";
    private const string ScaleSig = "4C 8B 05 19 4D 56 01 45 33 C9 B0 64 41 8A 50 65 84 D2 79 0E 88 05 03 A5 4A 00 8A C8 41 8A 50 65 EB 06 " +
                                    "8A 0D F5 A4 4A 00 4C 8B 05 E1 4C 56 01";

    [Function(CallingConventions.Microsoft)] public delegate void FormulaFn();
    private IHook<FormulaFn>? _hook; private FormulaFn? _fn;
    private nint _casterPtr, _targetPtr; private byte* _casterFaith, _targetFaith;
    private Action<string, bool>? _log; private bool _logOn; private int _logged;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, string modDir, Action<string, bool> log, List<object> keep)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nodkfaith.txt"))) { log("Dark Knight low Faith: off (Tests\\nodkfaith.txt).", false); return; }
        nint f = exe.Find(F10Sig), s = exe.Find(ScaleSig);
        if (f == 0 || s == 0) { log("Dark Knight low Faith: formula 10 or the Faith step not found - off.", true); return; }
        var h = new DarkFaith
        {
            _casterPtr = s + 7 + *(int*)(s + 3),            // mov r8,[caster record]
            _casterFaith = (byte*)(s + 26 + *(int*)(s + 22)), // mov [block+5],al
            _targetPtr = s + 47 + *(int*)(s + 43),           // mov r8,[target record]
            _log = log,
            _logOn = File.Exists(Path.Combine(modDir, "Logs", "enable.txt")),
        };
        h._targetFaith = h._casterFaith - 1;                  // block +4
        h._hook = hooks.CreateHook<FormulaFn>(h._fn = h.OnFormula, (long)f).Activate();
        keep.Add(h);
        log($"Dark Knight low Faith: on - the Dark Knight command's Faith terms use 100 - Faith (formula 10 at 0x{f - baseAddress:X}).", false);
    }

    private static int Effective(byte* u, int stored)
    {
        byte st = u[UStatus];
        if ((st & 0x80) != 0) stored = 100;
        if ((st & 0x40) != 0) stored = 0;
        return stored;
    }

    private void OnFormula()
    {
        byte* c = *(byte**)_casterPtr, t = *(byte**)_targetPtr;
        if (c == null || t == null || c[UCommand] != DarkKnightCommand) { _hook!.OriginalFunction(); return; }
        int fc = Effective(c, *_casterFaith), ft = Effective(t, *_targetFaith);
        *_casterFaith = (byte)(100 - Math.Clamp(fc, 0, 100));
        *_targetFaith = (byte)(100 - Math.Clamp(ft, 0, 100));
        byte sc = (byte)(c[UStatus] & 0xC0), stt = (byte)(t[UStatus] & 0xC0);
        c[UStatus] &= 0x3F; t[UStatus] &= 0x3F;
        try { _hook!.OriginalFunction(); }
        finally
        {
            t[UStatus] = (byte)((t[UStatus] & 0x3F) | stt);
            c[UStatus] = (byte)((c[UStatus] & 0x3F) | sc);
        }
        if (_logOn && _logged < 20) { _logged++; _log!($"Dark Knight low Faith: caster Faith {fc} -> {100 - fc}, target {ft} -> {100 - ft}.", false); }
    }
}
