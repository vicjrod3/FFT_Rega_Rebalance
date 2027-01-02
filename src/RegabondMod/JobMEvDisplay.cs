using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Shows job magick evasion (Regabond 2027-01-02) in the status screens' job M-Ev cell, which the game always fills
/// with 0. Three fills write that 0 (the cell has no unit field behind it):
/// <list type="bullet">
/// <item>PartyUnit_FillFromWork (0x284A08, party record +0x4E: the menus' Status screens), </item>
/// <item>PartyUnit_FillFromWorkRecord (0x360048, the same field for battle roster copies),</item>
/// <item>sub_140226E44 (the battle stats block word 0x1407832FE; the actor's job id is copied to 0x1407DCF92).</item>
/// </list>
/// Each hook runs the original, then puts the job's value (<see cref="EvasionHooks.JobMEv"/>) in that word. They run
/// when a record is built or a panel opens, never per frame. Nothing is written for a job at 0.
/// </summary>
internal sealed unsafe class JobMEvDisplay
{
    private const string FillSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 56 41 57 48 83 EC 20 48 8B DA 49 8B F8 48 8B F1 33 D2";
    private const string RecordSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 54 41 55 41 56 41 57 48 81 EC 80 00 00 00 48 8B DA 48 8B F9 48 8B CB";
    private const string PanelSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 56 41 57 48 83 EC 20 48 0F BF 05 ?? ?? ?? ?? " +
        "48 8D 35 ?? ?? ?? ?? BF 14 00 00 00 3B C7 77 18 48 8B C8 48 C1 E1 09 48 03 CE 74 0C 48 8D 15 ?? ?? ?? ?? E8 ?? ?? ?? ?? " +
        "48 0F BF 05 ?? ?? ?? ?? 66 3B C7 0F 87 4B 03 00 00 48 8B D8";
    // the zero writes checked before hooking: party record +0x4E (mov [rbx+4E],bp / r13w), panel word (mov [rip+x],r14w)
    private const int FillZeroAt = 0x194, RecordZeroAt = 0x222, PanelJobAt = 0x81, PanelZeroAt = 0x148;

    [Function(CallingConventions.Microsoft)] public delegate int FillFn(byte* work, byte* party, byte* save);
    [Function(CallingConventions.Microsoft)] public delegate void RecordFn(byte* work, byte* party);
    [Function(CallingConventions.Microsoft)] public delegate void PanelFn();

    private IHook<FillFn>? _fill; private FillFn? _fillFn;
    private IHook<RecordFn>? _rec; private RecordFn? _recFn;
    private IHook<PanelFn>? _panel; private PanelFn? _panelFn;
    private nint _jobWord, _cellWord;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        if (!EvasionHooks.JobMEvOn) { log("job magick evasion display: no job has a value, not hooked.", false); return; }
        var h = new JobMEvDisplay();
        nint f = exe.Find(FillSig), r = exe.Find(RecordSig), p = exe.Find(PanelSig);
        int ok = 0;
        if (f != 0 && exe.ByteAt(f + FillZeroAt) == 0x66 && exe.ByteAt(f + FillZeroAt + 1) == 0x89 && exe.ByteAt(f + FillZeroAt + 2) == 0x6B && exe.ByteAt(f + FillZeroAt + 3) == 0x4E)
        { h._fill = hooks.CreateHook<FillFn>(h._fillFn = h.OnFill, (long)f).Activate(); ok++; }
        if (r != 0 && exe.ByteAt(r + RecordZeroAt) == 0x66 && exe.ByteAt(r + RecordZeroAt + 1) == 0x44 && exe.ByteAt(r + RecordZeroAt + 3) == 0x6B && exe.ByteAt(r + RecordZeroAt + 4) == 0x4E)
        { h._rec = hooks.CreateHook<RecordFn>(h._recFn = h.OnRecord, (long)r).Activate(); ok++; }
        if (p != 0 && exe.ByteAt(p + PanelJobAt) == 0x66 && exe.ByteAt(p + PanelJobAt + 1) == 0x89 && exe.ByteAt(p + PanelJobAt + 2) == 0x05
            && exe.ByteAt(p + PanelZeroAt) == 0x66 && exe.ByteAt(p + PanelZeroAt + 1) == 0x44 && exe.ByteAt(p + PanelZeroAt + 2) == 0x89 && exe.ByteAt(p + PanelZeroAt + 3) == 0x35)
        {
            h._jobWord = p + PanelJobAt + 7 + exe.Int32At(p + PanelJobAt + 3);
            h._cellWord = p + PanelZeroAt + 8 + exe.Int32At(p + PanelZeroAt + 4);
            h._panel = hooks.CreateHook<PanelFn>(h._panelFn = h.OnPanel, (long)p).Activate(); ok++;
        }
        keep.Add(h);
        log($"job magick evasion display: {ok} of 3 status fills hooked" + (ok < 3 ? $" (party {f != 0}, roster {r != 0}, battle panel {p != 0})." : "."), ok < 3);
    }

    private static void Put(byte* work, byte* party)
    {
        if (work == null || party == null) return;
        byte v = EvasionHooks.JobMEv[work[3]];
        if (v != 0) *(ushort*)(party + 0x4E) = v;
    }

    private int OnFill(byte* work, byte* party, byte* save) { int r = _fill!.OriginalFunction(work, party, save); Put(work, party); return r; }
    private void OnRecord(byte* work, byte* party) { _rec!.OriginalFunction(work, party); Put(work, party); }

    private void OnPanel()
    {
        _panel!.OriginalFunction();
        int job = *(short*)_jobWord;
        if (job >= 0 && job < 256 && EvasionHooks.JobMEv[job] != 0) *(ushort*)_cellWord = EvasionHooks.JobMEv[job];
    }
}
