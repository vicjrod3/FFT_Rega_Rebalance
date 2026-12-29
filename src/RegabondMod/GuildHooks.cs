using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Warriors' Guild recruits scale with the party (Regabond, 2026-12-20; version 2.7 work). Notes in
/// research/guild_uniques.md.
/// <para>The game rolls 15 candidates at level 1 when the Guild's list is made (0x2EFBE0). After it, each fresh
/// candidate is raised to the average level of the party's five highest-level units: its stats grow level by level
/// with the game's own rule (raw += raw / (job growth + level), the growth values from the game's job table) and its GJP (the split pool, slot 22) gains <see cref="JpPerLevel"/> per level gained (2.9.2; was Squire JP) (no
/// abilities are learned). The menu unit is then rebuilt with the game's routine so the list shows the new level.</para>
/// <para>The fee is left alone for now: the menu shows its own price, which isn't drawn from the routine that
/// charges it, so a changed fee wouldn't match what the player sees.</para>
/// </summary>
internal sealed unsafe class GuildHooks
{
    public const int JpPerLevel = 20, TopUnits = 5;
    public const int LevelSpreadPercent = 10, JpSpreadPercent = 25; // each recruit: level and bonus JP vary by up to this much
    private readonly Random _rng = new();
    private const int Candidates = 15, CandidateSize = 0x234, RosterCount = 0x36, RosterSize = 0x258, JpCap = 9999;
    // Record (roster / candidate) offsets.
    private const int RSlot = 0x01, RFlags = 0x04, RExp = 0x1C, RLevel = 0x1D, RRaw = 0x20, RJp = 0x80;
    private const int JobSize = 0x31, JGrowth = 0x0E; // job table: growth then multiplier for HP, MP, Speed, PA, MA
    private const int RJob = 0x02, RTotalJp = 0xAE, GjpSlot = 22;
    /// <summary>Core 3.0 step 1 test switch (Tests\recruitstats.txt): the first nine fresh candidates become Knight / Squire /
    /// Black Mage at Lv 10, 25 and 50 (job set before the levelling, no career), and the log prints raw and shown stats.</summary>
    public static bool RecruitStats;
    private static readonly int[] TestJobs = { 76, 74, 80 }, TestLevels = { 10, 25, 50 };
    private static readonly string[] StatNames = { "HP", "MP", "Sp", "PA", "MA" };

    [Function(CallingConventions.Microsoft)] public delegate void BuildFn();
    [Function(CallingConventions.Microsoft)] public delegate void MenuUnitFn(nint record, int index);
    [Function(CallingConventions.Microsoft)] public delegate int FeeFn(int index);
    [Function(CallingConventions.Microsoft)] public delegate int GetVarFn(int var);
    [Function(CallingConventions.Microsoft)] public delegate int ThresholdFn(int slot, int level);
    [Function(CallingConventions.Microsoft)] public delegate void SetupFn(nint self, nint widget);
    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint address, nuint size, uint protect, out uint old);

    // 2.12.3: the hire confirmation ("ComfirmWindowEmploy") is set up by a window routine (vtable 0x712538 slot,
    // 0x29E86C) that fills its two fee entries (TextBoardBuySell's Gil and the ReferralFee board) from a constant
    // 1500 in the code: mov dword [rsp+30h], 5DCh, twice. That constant is the confirm box's fee source; it is set to
    // the selected recruit's fee just before the routine runs, so the box is right on its first frame.
    private const string ConfirmSetupSig = "48 83 65 58 00 4C 8D 44 24 30 48 89 4D 40 0F 57 C0 BB 01 00 00 00 C7 44 24 30 DC 05 00 00";
    private IHook<SetupFn>? _setupHook; private SetupFn? _setupFn;
    private int* _confirmImm1, _confirmImm2;
    private void OnConfirmSetup(nint self, nint widget)
    {
        try
        {
            int i = *_selected, fee = 1500;
            if (_guildOpened && i >= 0 && i < Candidates && _candidates[i * CandidateSize + RSlot] != 0xFF) fee = Scaled(i, _feeOriginal!(i)); // not at boot (2.9.22)
            *_confirmImm1 = fee; *_confirmImm2 = fee;
            UiTextProbe.ConfirmFedAt = Environment.TickCount64;
            if (BattleLog.On) BattleLog.Write($"guild fee: confirm window set up with {fee} (recruit {i}) at the source");
        }
        catch { }
        _setupHook!.OriginalFunction(self, widget);
        _confirmSelf = self; _entryLast = 0;
        try { if (_guildOpened && _syncWant > 0) FeedEntries(_syncWant); } catch { }
    }

    // 2.12.5: the 2.12.4 log showed the window is set up once, when the Guild opens (with 1500), and reused. Its two
    // fee entries (0x108-byte records, value first) sit in two lists at window+0x268 and +0x338 (first at +8, last at
    // +0x10). They follow the selected recruit, so the box may have the fee when it opens. Written only while each
    // entry still holds 1500 or our last value.
    private nint _confirmSelf; private int _entryLast;
    private void FeedEntries(int fee)
    {
        if (_confirmSelf == 0 || fee <= 0) return;
        int wrote = 0;
        foreach (int off in new[] { 0x268, 0x338 })
        {
            nint list = _confirmSelf + off;
            if (!UiTextProbe.Writable(list, 0x20)) { _confirmSelf = 0; return; }
            byte* first = *(byte**)(list + 8), last = *(byte**)(list + 0x10);
            long span = last - first;
            if (first == null || span <= 0 || span % 0x108 != 0 || span / 0x108 > 4 || !UiTextProbe.Writable((nint)first, (int)span)) continue;
            for (byte* e = first; e < last; e += 0x108)
            {
                int v = *(int*)e;
                if (v != 1500 && v != _entryLast) continue;
                *(int*)e = fee; wrote++;
            }
        }
        if (wrote > 0) { _entryLast = fee; if (BattleLog.On) BattleLog.Write($"guild fee: confirm window entries set to {fee} ({wrote})"); }
    }
    // The game's "total JP a job level needs" (0x2CC008: job slot, level), read from its job-level table.
    private const string ThresholdSig = "48 89 5C 24 10 48 89 74 24 18 57 48 83 EC 20 48 8B 05 ?? ?? ?? ?? 33 F6 48 63 FA 8B D9 48 85 C0 75 22 48 8B 0D ?? ?? ??";
    private Careers? _careers;
    // The Guild menu's gil check (0x2EDEB5: GetVar(0x2C) compared with one stored price). Read-only, logged at each hire
    // to learn whether it holds the selected recruit's price (research/guild_afford.md).
    private const string GateSig = "B9 2C 00 00 00 E8 ?? ?? ?? ?? 3B 05 ?? ?? ?? ?? 7D 41 BE 03 00 00 00 B9 11 B8 00 00";
    private int* _gate;
    private int _gateVanilla, _gateLast = -1;
    // 2.9.18 read-only probe for the recruit "inspect" idea (research/recruit_inspect.md): logs each change of the menu
    // state (0x1848BB0) and selected index (0x1811428) with the selected menu unit pointer (0x1800F50[sel]), in the
    // Guild and in the party roster's unit / job / ability screens, to learn how those screens pick their unit.
    private const string MenuStateSig = "66 39 05 ?? ?? ?? ?? 75 14 48 8B 05 ?? ?? ?? ?? 48 39 98 90 10 00 00";
    private short* _menuState;
    private int _probeState = int.MinValue, _probeSel = int.MinValue, _probeLogs;
    private void Probe()
    {
        if (_menuState == null || _selected == null || _probeLogs >= 300 || !BattleLog.On) return;
        int st = *_menuState, sel = *_selected;
        if (st == _probeState && sel == _probeSel) return;
        _probeState = st; _probeSel = sel; _probeLogs++;
        nint mu = _menuUnits != null && sel is >= 0 and < 64 ? _menuUnits[sel] : 0;
        // Pointers only (never dereferenced here): a pointer inside the Guild's candidate menu units vs elsewhere is the answer.
        BattleLog.Write($"menu probe: state 0x{st & 0xFFFF:X4} sel {sel} unit 0x{(long)mu:X}");
    }

    // 2.24.1 probe (the 2.24.0 run: the returning unique's recruit page showed Dycedarg's face, which is the generic
    // female face formula job*2-0x33 for job 30): the record's and the menu unit's first bytes, to see which one the
    // face is read from.
    private void FaceProbe(byte* rec, int i)
    {
        try
        {
            if (!BattleLog.On) return;
            var sb = new System.Text.StringBuilder($"guild face probe: candidate {i} record");
            for (int k = 0; k < 8; k++) sb.Append($" {rec[k]:X2}");
            nint mu = _menuUnits != null ? _menuUnits[i] : 0;
            if (mu != 0 && UiTextProbe.ReadableAt(mu, 0x80))
            {
                sb.Append($"; menu unit 0x{(long)mu:X}:");
                for (int k = 0; k < 0x80; k++) sb.Append(k % 16 == 0 ? $" |{k:X2}:" : " ").Append($"{((byte*)mu)[k]:X2}");
                // 2.25.1: every candidate's menu unit has 0x20 at +0x2C, and the game's face routines (0x2B5644 and
                // its copies) take a roster index and read that slot's first byte (char id: <0x80 unique, 0x80/0x81
                // generic -> job*2-0x34/-0x33) and job (+2). If the recruit page stages the candidate in roster slot
                // +0x2C, that slot's bytes show why the face is a generic one.
                int slot = *(short*)((byte*)mu + 0x2C);
                if (slot is >= 0 and < RosterCount && _roster != null)
                {
                    byte* rs = _roster + slot * RosterSize;
                    sb.Append($"; roster slot {slot}:");
                    for (int k = 0; k < 8; k++) sb.Append($" {rs[k]:X2}");
                }
            }
            BattleLog.Write(sb.ToString());
        }
        catch { }
    }

    // 2.25.1 probe (Logs\enable.txt only): which of the game's face routines the recruit page uses, with which roster
    // index, and what face it returns. The four are the copies of the generic-face formula (job*2-0x34) that take a
    // roster index in ecx: the two small ones, 0x2B5644 and 0x32AB3C (0x300768/0x300D74 are whole screen builders whose
    // arguments aren't known, so they aren't hooked). Logged only while the Guild is open, 40 calls each.
    private static readonly (string name, string sig)[] FaceSigs =
    {
        ("0x2B5644", "48 89 5C 24 08 48 89 74 24 10 33 D2 48 8D 35 ?? ?? ?? ?? 44 8B D2 83 F9 36"),
        ("0x32AB3C", "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 57 48 83 EC 20 45 33 DB 4C 8D 3D ?? ?? ?? ??"),
    };
    private readonly List<IHook<PassFn>> _faceHooks = new();
    private readonly List<PassFn> _faceFns = new();
    private readonly int[] _faceLogs = new int[2];
    private void SetupFaceProbe(ExeImage exe, IReloadedHooks hooks, nint exeBase)
    {
        var found = new List<string>();
        for (int k = 0; k < FaceSigs.Length; k++)
        {
            nint a = exe.Find(FaceSigs[k].sig);
            if (a == 0) continue;
            int idx = k; IHook<PassFn>? h = null;
            PassFn fn = (p1, p2, p3, p4) =>
            {
                nint r = h!.OriginalFunction(p1, p2, p3, p4);
                try
                {
                    if (_guildOpened && _faceLogs[idx] < 40)
                    {
                        _faceLogs[idx]++;
                        int ri = (int)p1;
                        string slot = "";
                        if (ri is >= 0 and < RosterCount && _roster != null) { byte* rs = _roster + ri * RosterSize; slot = $" slot bytes {rs[0]:X2} {rs[1]:X2} {rs[2]:X2}"; }
                        BattleLog.Write($"guild face probe: {FaceSigs[idx].name}(ecx {ri}, rdx 0x{(long)p2:X}) -> {(short)r}{slot}; state 0x{(_menuState != null ? *_menuState & 0xFFFF : -1):X} sel {(_selected != null ? *_selected : -1)}");
                    }
                }
                catch { }
                return r;
            };
            h = hooks.CreateHook(fn, (long)a).Activate();
            _faceHooks.Add(h); _faceFns.Add(fn); found.Add($"{FaceSigs[k].name} at 0x{a - exeBase:X}");
        }
        BattleLog.Write($"guild face probe: hooks on {string.Join(", ", found)}");
    }

    /// <summary>2.9.17: the Guild's one fee value (shown in the title and the fee board, and the gil check before a hire;
    /// vanilla 1,500 for everyone) is set to the scaled fee of the selected recruit. With no recruit selected it goes
    /// back to the cheapest fee on the list, or vanilla.</summary>
    private void SyncGate()
    {
        // 2.10.2: the menu probe has its data (research/recruit_inspect.md) and is off; the fee is worked out only when the
        // cursor moves or the list is rebuilt, not every frame.
        if (!_guildOpened || _gate == null || _selected == null) return;
        int i = *_selected;
        if (i != _syncSel || _syncDirty)
        {
            _syncSel = i; _syncDirty = false;
            _syncWant = i >= 0 && i < Candidates && _candidates[i * CandidateSize + RSlot] != 0xFF ? Scaled(i, _feeOriginal!(i)) : _gateVanilla;
            // 2.12.4: the confirm window's fee constants follow the cursor too, in case the window is set up before
            // the hook sees the final selection.
            if (_confirmImm1 != null && _syncWant > 0) { *_confirmImm1 = _syncWant; *_confirmImm2 = _syncWant; }
            try { if (_syncWant > 0) FeedEntries(_syncWant); } catch { _confirmSelf = 0; }
        }
        int want = _syncWant;
        if (want != *_gate)
        {
            UiTextProbe.GateWrites++;
            *_gate = want;
            if (want != _gateLast && BattleLog.On) BattleLog.Write($"guild: fee value set to {want} (recruit {i})");
            _gateLast = want;
        }
    }

    // 2.9.1: the hire fee scales with the recruit's level: vanilla 1,000 + gear, plus FeePerLevel per level above 1.
    // The fee routine 0x2EEC2C has only the two hire callers; the Guild's fee board is rewritten to match (UiTextProbe).
    public const int FeePerLevel = 100;
    private const string FeeSig = "48 83 EC 28 48 63 C1 4C 8D 05 ?? ?? ?? ?? 41 B9 E8 03 00 00 41 BA 05 00 00 00";
    private const string HireSig = "0F BF 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? F7 D8 8B C8 E8 ?? ?? ?? ?? 8B 4C 24 50";
    private IHook<FeeFn>? _feeHook; private FeeFn? _feeFn;
    private GetVarFn _getVar = null!;
    private short* _selected;

    private int Scaled(int index, int vanilla)
    {
        if (index < 0 || index >= Candidates) return vanilla;
        byte* rec = _candidates + index * CandidateSize;
        int level = rec[RLevel];
        int fee = level is >= 2 and <= 99 ? vanilla + FeePerLevel * (level - 1) : vanilla;
        return index == UniqueReturn.ReturningIndex ? fee * UniqueReturn.FeeMultiplier : fee;
    }

    private int OnFee(int index)
    {
        int vanilla = _feeHook!.OriginalFunction(index);
        try
        {
            int fee = Scaled(index, vanilla);
            UniqueReturn.Hired(index);
            BattleLog.Write($"guild: hire fee {fee} (vanilla {vanilla}, level {_candidates[index * CandidateSize + RLevel]})" +
                            (_gate != null ? $"; menu gil check value {*_gate}" : ""));
            return fee;
        }
        catch { return vanilla; }
    }

    // Can't-afford check (Tests\guildafford.txt; research/guild_afford.md, research/test_run_2_21.md). GuildFrame
    // (0x2EEE30) switches on the menu state word (0x1848BB0). The 2.21.0 run showed the flow: 0x14 list, 0x2B grid,
    // 0x15 recruit page, 0x2C confirm box, 0x2E hire (fee taken ~170 ms later), 0x18 "Alliance Forged". Vanilla's only
    // gil check is the Recruit command's entry gate (0x2EDEB5: gil var 0x2C against the check value, message 0xB811
    // through 0x2D541C). 2.22.0: when the state turns 0x2E and gil is below the selected recruit's scaled fee, the
    // state goes back to the recruit page (0x15) before the hire runs, and the gate's own message is requested.
    // Every Guild state change is logged while the file is there. Cost: one word compare per Guild frame.
    public static bool AffordCheck;
    private const string GuildFrameSig = "48 8B C4 48 89 58 08 48 89 70 10 48 89 78 18 4C 89 68 20 55 41 56 41 57 48 8D 68 D8 48 81 EC 10 01 00 00 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 45 00 0F BF 15 ?? ?? ?? ?? 33 DB 8B CA 44 8D 6B 1A 41 2B CD 74 25 83 E9 11";
    private const string MessageSig = "4C 8B 0D ?? ?? ?? ?? 8D 41 01 F7 D8 48 1B C0 45 8B 81 08 70 00 00 83 E0 19 49 83 A1 10 70 00 00 00 49 89 81 00 70 00 00";
    // 2.23.2: the refusal goes to the game's own message state (0x18, where a hire shows "Alliance Forged" and then
    // returns to the list, 0x14) with the "not enough gil" message requested, instead of the recruit page (0x15),
    // which came back blank in the 2.23.1 run.
    private const int HireState = 0x2E, RefuseState = 0x18, NoGilMessage = 0xB811, ForgedMessage = 0xF821;
    // 2.23.4: the 2.23.3 run still showed a blank box in state 0x18. 0x2D541C writes the Guild command menu's message
    // slot (+0x7000, UI 0x148), which the recruit screens never draw. The recruit flow's box is 0x2C40BC(id, -1)
    // (slot +0x1000, UI 0x150), and it only knows its own ids (0xF820-0xF82B; 0xF821 is "Alliance Forged"). So the
    // refusal opens that box with 0xF821 while the text lookup 0x2DDBC8 hands back 0xB811's text (the entry gate's
    // "not enough gil") for 0xF821, until the state leaves 0x18. Text lookups only, a bool test when off.
    private const string ShowSig = "4C 8B 0D ?? ?? ?? ?? 48 63 C1 45 8B 81 08 10 00 00 49 83 A1 10 10 00 00 00 49 C7 81 00 10 00 00 19 00 00 00";
    private const int TextCallAt = 0x6C2; // call 0x2DDBC8 inside the box body (0x2C477E - 0x2C40BC)
    // 2.24.1: the 2.24.0 run still showed no box, and Continue went to the Guild menu. Writing the state word alone
    // doesn't tell the screens: the game changes state through 0x2C4880(state), which also calls the Guild UI's own
    // state change, and shows a recruit-flow message as 0x2C4880(S) then 0x2C40BC(id, S) (the 0xF82B and 0xF826 boxes,
    // 0x2EF2A0 and 0x2EF6FD). The refusal now does the same with S = the grid (0x2B), so the box opens over the grid
    // and Continue stays there.
    private const string SetStateSig = "83 F9 34 0F 8D ?? ?? ?? ?? 48 89 5C 24 08 57 48 83 EC 20 0F BF 15 ?? ?? ?? ?? 33 FF 44 0F BF 05 ?? ?? ?? ?? 44 8B C9 66 44 89 0D ?? ?? ?? ??";
    private const int GridState = 0x2B;
    // 2.25.1: the 2.25.0 run: the refusal ran (log: "state 0x2E -> 0x2B ... with the 0xB811 text", the box's text was
    // looked up) but the grid came back empty and no box showed; the next confirm went to the recruit page. Going to the
    // grid from the hire state skips the page's own teardown, so the grid isn't rebuilt. GuildFrame (static read) applies
    // a requested state as 0x2C4880(next) then 0x2C40BC(id, ...): the confirm box is (0xF826, current state) and the
    // hire's own box is 0x2C4880(0x14) then (0xF821, -1). The refusal now goes back to the recruit page (0x15, still
    // built under the confirm box) and opens the box as the hire does, (0xF821, -1); Continue stays on the page.
    private const int PageState = 0x15;
    // 2.25.3 (2.25.2 run: going to 0x15 left the recruit page without its middle panel and still no box): 0x15's screen
    // isn't rebuilt when it's entered from the hire state. The game's own way out of the hire state is 0x14 (the
    // Guild's in-between state: entered on the way into the grid and out of it, log 0xFFFF -> 0x14 -> 0x2B) with the
    // "Alliance forged" box (0xF821, -1) over it, which the text hook turns into "not enough gil". The refusal now does
    // exactly that, so the screen and box come back as after a real hire, minus the hire.
    private const int ListState = 0x14;
    [Function(CallingConventions.Microsoft)] public delegate void StateFn(int state);
    private StateFn? _setState;
    // 2.28.2 (Regabond, 2.28.1 run: message and buzzer right, but back on the Guild menu; vanilla stays on the page): the
    // refusal now happens when the confirm box asks for the hire state (0x2C -> 0x2E): it asks for the recruit page
    // instead, the way the box's own "No" leaves it, and the Ivalice message shows over the page. State changes are rare.
    private IHook<StateFn>? _stateHook; private StateFn? _stateFn;
    private const int ConfirmState = 0x2C;
    private void OnSetState(int state)
    {
        try
        {
            if (state == HireState && AffordCheck && _menuState != null && (*_menuState & 0xFFFF) == ConfirmState && _selected != null && _feeOriginal != null && _uiMessage != null)
            {
                int i = *_selected;
                if (i >= 0 && i < Candidates && _candidates[i * CandidateSize + RSlot] != 0xFF)
                {
                    int fee = Scaled(i, _feeOriginal(i)), gil = _getVar(0x2C);
                    if (gil < fee)
                    {
                        _stateHook!.OriginalFunction(PageState);
                        _pendingNoGil = true; _pendingAt = Environment.TickCount64;
                        string m = $"guild afford: hire refused at the confirm box (fee {fee}, gil {gil}, recruit {i}); state 0x2C -> 0x{*_menuState & 0xFFFF:X} (the recruit page, as \"No\" does), Ivalice message after the frame";
                        if (BattleLog.On) BattleLog.Write(m); else _log(m, false);
                        return;
                    }
                }
            }
        }
        catch { }
        _stateHook!.OriginalFunction(state);
    }
    private int _substState = -1; private long _substAt;
    [Function(CallingConventions.Microsoft)] public delegate byte* TextFn(int id);
    private MessageFn? _show;
    private IHook<TextFn>? _textHook; private TextFn? _textFn;
    private static bool _subst;
    private bool _textLogged;
    private byte* OnText(int id)
    {
        if (_subst && id == ForgedMessage)
        {
            byte* t = _textHook!.OriginalFunction(NoGilMessage);
            if (!_textLogged && t != null)
            {
                _textLogged = true;
                var sb = new System.Text.StringBuilder();
                for (int k = 0; k < 32 && t[k] != 0xFE; k++) sb.Append($"{t[k]:X2} ");
                if (BattleLog.On) BattleLog.Write($"guild afford: 0xB811 text bytes {sb}");
            }
            return t;
        }
        return _textHook!.OriginalFunction(id);
    }
    [Function(CallingConventions.Microsoft)] public delegate nint PassFn(nint a, nint b, nint c, nint d);
    [Function(CallingConventions.Microsoft)] public delegate void MessageFn(int id, int b);
    private IHook<PassFn>? _frameHook; private PassFn? _frameFn;
    private MessageFn? _message;
    // 2.27.4: every call of the game's message routine is logged (id, second argument, Guild state), to compare
    // vanilla's own "not enough gil" (gil below 1,500, Recruit on the Guild menu) with ours. Message calls are rare.
    private IHook<MessageFn>? _msgHook; private MessageFn? _msgFn;
    private void OnMessage(int id, int b)
    {
        if (BattleLog.On) { try { BattleLog.Write($"message routine: id 0x{id:X}, arg {b}, state 0x{(_menuState != null ? *_menuState & 0xFFFF : -1):X}"); } catch { } }
        _msgHook!.OriginalFunction(id, b);
    }
    private int _lastState = -1;

    private nint OnGuildFrame(nint a, nint b, nint c, nint d)
    {
        try
        {
            int st = *_menuState;
            if (_subst && Environment.TickCount64 - _substAt > 20000) _subst = false;
            if (st != _lastState)
            {
                if (BattleLog.On) BattleLog.Write($"guild afford: state 0x{_lastState & 0xFFFF:X} -> 0x{st & 0xFFFF:X}");
                if (st == HireState && _selected != null && _feeOriginal != null)
                {
                    int i = *_selected;
                    if (i >= 0 && i < Candidates && _candidates[i * CandidateSize + RSlot] != 0xFF)
                    {
                        int fee = Scaled(i, _feeOriginal(i)), gil = _getVar(0x2C);
                        if (gil < fee)
                        {
                            _subst = _textHook != null && _message == null;
                            string how;
                            if (_setState != null && _message != null)
                            {
                                // 2.25.4 (Regabond, 2.25.3 run: no box, back on the Guild menu): 0x14 is the Guild menu
                                // (Recruit/Rename). Vanilla's own "not enough gil" lives there: the Recruit command's
                                // entry gate shows 0xB811 through 0x2D541C(msg, -1). The refusal now goes to that menu
                                // and, once GuildFrame has run, asks for that same message the same way.
                                _setState(ListState); _pendingNoGil = true; _pendingAt = Environment.TickCount64;
                                st = *_menuState; _substState = st; _substAt = Environment.TickCount64;
                                how = $"state 0x{HireState:X} -> 0x{st & 0xFFFF:X} (the Guild menu) through the game's state change; vanilla's entry-gate message 0xB811 via 0x2D541C(msg, -1) after the frame";
                            }
                            else if (_setState != null && _show != null && _subst)
                            {
                                _setState(ListState); _show(ForgedMessage, -1);
                                st = *_menuState; _substState = st; _substAt = Environment.TickCount64;
                                how = $"state 0x{HireState:X} -> 0x{st & 0xFFFF:X} through the game's state change, recruit box (back the way the game leaves a hire: state 0x14 and its box (id, -1)) with the 0xB811 text";
                            }
                            else
                            {
                                try { if (_show != null && _subst) _show(ForgedMessage, -1); else _message?.Invoke(NoGilMessage, -1); } catch { }
                                *_menuState = RefuseState; st = RefuseState; _substState = RefuseState; _substAt = Environment.TickCount64;
                                how = $"state 0x{HireState:X} -> 0x{RefuseState:X} (state change routine not found), " +
                                      (_subst ? "recruit box with the 0xB811 text" : "message 0xB811 requested (box hook missing)");
                            }
                            string m = $"guild afford: hire refused (fee {fee}, gil {gil}, recruit {i}); {how}";
                            if (BattleLog.On) BattleLog.Write(m); else _log(m, false);
                        }
                    }
                }
                if (_subst && st != _substState && _lastState == _substState) _subst = false;
                _lastState = st;
            }
        }
        catch { }
        nint ret = _frameHook!.OriginalFunction(a, b, c, d);
        if (_pendingNoGil && _uiMessage != null && _uiMessageObj != null)
        {
            // 2.28.1: the Ivalice Chronicles Guild menu's own gate (0x1AE6D5: gil var 0x2C < 1,500 -> 0x152494(UI object,
            // 0x21D)) shows "not enough gil" through the new UI, not the old message routine (2.28.0 log: vanilla's
            // refusal never called 0x2D541C). The refusal calls the same thing once it is back on the Guild menu.
            _pendingNoGil = false;
            try
            {
                nint g = *_uiMessageObj; nint o = g != 0 ? *(nint*)(g + 0x10) : 0; nint ui = o != 0 ? *(nint*)(o + 0x98) : 0;
                if (ui != 0) { _uiMessage(ui, 0x21D); if (BattleLog.On) BattleLog.Write($"guild afford: Ivalice UI message 0x21D shown (UI 0x{ui:X})"); }
                else if (BattleLog.On) BattleLog.Write("guild afford: Ivalice UI object not ready - no message");
            }
            catch (Exception e) { if (BattleLog.On) BattleLog.Write($"guild afford: UI message failed ({e.Message})"); }
        }
        if (_pendingNoGil && _menuStepHook != null) { _pendingNoGil = false; if (!ReplayGate()) { try { _message!(NoGilMessage, -1); } catch { } } }
        if (_pendingNoGil && _menuStepHook == null)
        {
            _pendingNoGil = false;
            try { _message!(NoGilMessage, -1); if (BattleLog.On) BattleLog.Write($"guild afford: 0x2D541C(0xB811, -1) after the frame, state 0x{*_menuState & 0xFFFF:X}"); } catch { }
        }
        return ret;
    }
    private bool _pendingNoGil; private long _pendingAt;
    private const string UiGateSig = "BF 2C 00 00 00 8B CF E8 ?? ?? ?? ?? 3D DC 05 00 00 7D ?? 48 8B 05 ?? ?? ?? ?? BA 1D 02 00 00 48 8B 48 10 48 8B 89 98 00 00 00 E8";
    [Function(CallingConventions.Microsoft)] public delegate void UiMessageFn(nint ui, int id);
    private UiMessageFn? _uiMessage; private nint* _uiMessageObj;
    private const string GuildMenuSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 4C 89 60 20 41 56 48 83 EC 20 48 63 41 04 4C 8D 25 ?? ?? ?? ??";
    [Function(CallingConventions.Microsoft)] public delegate nint SoundFn(nint obj, int a, int b);
    private SoundFn? _sound; private nint* _soundObj;
    private IHook<PassFn>? _menuStepHook; private PassFn? _menuStepFn;
    private nint _guildMenu; private int _stepLogs;
    private nint OnGuildMenuStep(nint menu, nint b, nint c, nint d)
    {
        // 2.25.6: the menu object is kept from the Recruit command (the step that leads to the grid), so a refusal can
        // replay vanilla's gate at once; every call is logged (up to 80) to compare with vanilla's own refusal.
        int cmd = 0, step = 0, st = _menuState != null ? *_menuState & 0xFFFF : -1;
        try { if (menu != 0) { _guildMenu = menu; cmd = *(int*)(menu + 4); step = *(int*)(menu + 0xC); } } catch { }
        nint r = _menuStepHook!.OriginalFunction(menu, b, c, d);
        if (BattleLog.On && _stepLogs < 80)
        {
            _stepLogs++;
            int step2 = 0, st2 = _menuState != null ? *_menuState & 0xFFFF : -1; try { if (menu != 0) step2 = *(int*)(menu + 0xC); } catch { }
            BattleLog.Write($"guild menu step: menu 0x{menu:X} command {cmd} step {step} -> {step2}, state 0x{st:X} -> 0x{st2:X}");
        }
        return r;
    }
    // 2.25.7: the menu step routine is called through the game's menu dispatcher (0x246608): menu objects on a stack
    // (0x5C each, count word), each level's handler index into a handler table (0x2EDCC0 is index 10). The 2.25.6 hook
    // never logged a call (not even for vanilla's own refusal), so the Guild menu object is looked up on that stack.
    private const string MenuDispatchSig = "8B 05 ?? ?? ?? ?? 48 8D 15 ?? ?? ?? ?? FF C8 48 63 C8 49 63 84 8C ?? ?? ?? ?? 48 6B C9 5C 48 03 CA 41 FF 94 C4";
    private int* _menuCount; private byte* _menuStack; private int* _menuIndex; private nint* _menuTable; private nint _menuStepAddr;
    private nint FindGuildMenu()
    {
        if (_menuCount == null) return 0;
        int cnt = *_menuCount; string seen = "";
        nint found = 0;
        for (int lv = cnt - 1; lv >= 0 && lv >= cnt - 8; lv--)
        {
            int idx = _menuIndex[lv]; nint h = idx is >= 0 and < 46 ? _menuTable[idx] : 0;
            byte* obj = _menuStack + lv * 0x5C;
            seen += $" [{lv}: handler {idx}{(h == _menuStepAddr ? " (Guild)" : "")}, command {*(int*)(obj + 4)}, step {*(int*)(obj + 0xC)}]";
            if (found == 0 && h == _menuStepAddr) found = (nint)obj;
        }
        if (BattleLog.On) BattleLog.Write($"guild afford: menu stack {cnt} levels:{seen}");
        return found;
    }
    private bool ReplayGate()
    {
        nint menu = FindGuildMenu(); if (menu == 0) menu = _guildMenu;
        if (menu == 0 || _message == null) return false;
        try
        {
            _message(NoGilMessage, -1);
            *(int*)(menu + 0xC) = 3;
            if (_sound != null && _soundObj != null && *_soundObj != 0) _sound(*_soundObj, 0xA, 5);
            if (BattleLog.On) BattleLog.Write($"guild afford: vanilla gate replayed: message 0xB811, menu 0x{menu:X} step 3, buzzer");
            return true;
        }
        catch (Exception ex) { if (BattleLog.On) BattleLog.Write($"guild afford: gate replay failed ({ex.Message})"); return false; }
    }

    private const string BuildSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 54 41 55 41 56 41 57 48 83 EC 20 E8 ?? ?? ?? ?? 33 DB 44 8B F8 85 C0 0F 88 ?? ?? ?? ?? E8 ?? ?? ?? ?? 8B EB 4C 8D 2D ?? ?? ?? ?? 44 8B F3 48 8D 3D ?? ?? ?? ?? 44 8B E3 83 FD 08";
    private const string MenuUnitSig = "48 89 5C 24 18 55 56 57 41 56 41 57 48 81 EC 30 02 00 00 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 84 24 20 02 00 00 44 8A 41 01 48 8B E9 4C 63 F2 48 8B D1 48 8D 4C 24 20 C7 05 ?? ?? ?? ?? 01 00 00 00";
    // Copies a job's data onto a battle unit; its first lea is the job table (0x31 bytes per job).
    private const string JobSig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 80 39 4A 48 8B EA 48 8D 15 ?? ?? ?? ?? 48 8B D9 73 0D 0F B6 01 4C 6B C0 31 41 8A 04 10";
    private const string RosterSig = "32 D2 4C 8D 0D ?? ?? ?? ?? 41 BB 36 00 00 00 88 91 23 01 00 00 4C 8B D1 44 8A C2 41 8B CB 41 80 B9 DF FE FF FF FF";

    private readonly Action<string, bool> _log;
    private byte* _candidates, _roster, _jobs;
    private nint* _menuUnits;
    private MenuUnitFn? _menuUnit;
    private IHook<BuildFn>? _hook; private BuildFn? _fn;
    private IHook<MenuUnitFn>? _menuHook; private MenuUnitFn? _menuFn;
    private FeeFn? _feeOriginal;
    // 2.10.5: the shown-fee getter is a leaf that keeps r9-r11, which its callers may rely on: saved by RegSave.
    [Function(CallingConventions.Microsoft)] public delegate long LongFn();
    private const string FeeShownSig = "48 8B 0D ?? ?? ?? ?? 33 C0 44 8D 40 01 48 85 C9 75 05 41 8B C8 EB 03 8B 49 08 0F B7 15 ?? ?? ?? ?? 85 C9 B9 DC 05 00 00";
    private IHook<LongFn>? _shownHook; private LongFn? _shownFn;
    private long OnFeeShown()
    {
        long v = _shownHook!.OriginalFunction();
        UiTextProbe.FeeShownCalls++;
        try
        {
            if (v <= 0 || !_guildOpened || _selected == null) return v;
            int i = *_selected;
            if (i < 0 || i >= Candidates || _candidates[i * CandidateSize + RSlot] == 0xFF) return v;
            return i == _syncSel && !_syncDirty ? _syncWant : Scaled(i, _feeOriginal!(i));
        }
        catch { return v; }
    }

    /// <summary>The Guild list's menu units are (re)built: the list is opening. Only asks for the price probe.</summary>
    private void OnMenuUnit(nint record, int index)
    {
        _menuHook!.OriginalFunction(record, index);
        UiTextProbe.MenuUnitCalls++;
        // 2.9.22: SyncGate stays idle until the Guild list has been built once; at boot the fee routine's tables are not
        // loaded yet and calling it crashed the game on launch (access violation inside SyncGate).
        _guildOpened = true;
        _syncDirty = true;
        try { if (_gate != null && _gateVanilla <= 0) _gateVanilla = *_gate; } catch { }
        try { UiTextProbe.RequestGuild(); } catch { }
    }
    private volatile bool _guildOpened;
    private int _syncSel = int.MinValue, _syncWant; private volatile bool _syncDirty = true;

    public GuildHooks(ExeImage exe, IReloadedHooks hooks, nint exeBase, Action<string, bool> log)
    {
        _log = log;
        nint build = exe.Find(BuildSig), menu = exe.Find(MenuUnitSig), roster = exe.Find(RosterSig), jobs = exe.Find(JobSig);
        if (build == 0 || menu == 0 || roster == 0 || jobs == 0) { log("Guild recruit routines not found - recruits stay level 1.", true); return; }
        try
        {
            nint candLea = build + 0x35, arrayStore = menu + 0x7C;
            if (exe.ByteAt(candLea) != 0x4C || exe.ByteAt(candLea + 1) != 0x8D || exe.ByteAt(arrayStore) != 0x4B || exe.ByteAt(arrayStore + 1) != 0x89)
                throw new InvalidOperationException("the Guild code is not as expected");
            _candidates = (byte*)(candLea + 7 + exe.Int32At(candLea + 3));
            _menuUnits = (nint*)(exeBase + exe.Int32At(arrayStore + 4));
            _roster = (byte*)(roster + 9 + exe.Int32At(roster + 5)) - 0x122;
            _jobs = (byte*)(jobs + 0x21 + exe.Int32At(jobs + 0x1D));
            _menuHook = hooks.CreateHook<MenuUnitFn>(_menuFn = OnMenuUnit, (long)menu).Activate();
            _menuUnit = _menuHook.OriginalFunction;
            _hook = hooks.CreateHook(_fn = OnBuild, (long)build).Activate();
            if (BattleLog.On) SetupFaceProbe(exe, hooks, exeBase);
            nint fee = exe.Find(FeeSig), hire = exe.Find(HireSig);
            // Hire site: movsx ecx, [selected]; call fee; neg eax; mov ecx, eax; call AddGil (whose +0x0D calls GetVar).
            nint addGil = hire == 0 ? 0 : hire + 0x15 + exe.Int32At(hire + 0x11);
            if (fee != 0 && hire != 0 && hire + 12 + exe.Int32At(hire + 8) == fee && exe.ByteAt(addGil + 0x0D) == 0xE8)
            {
                _selected = (short*)(hire + 7 + exe.Int32At(hire + 3));
                _getVar = hooks.CreateWrapper<GetVarFn>((long)(addGil + 0x12 + exe.Int32At(addGil + 0x0E)), out _);
                _feeHook = hooks.CreateHook<FeeFn>(_feeFn = OnFee, (long)fee).Activate();
                _feeOriginal = _feeHook.OriginalFunction;
                UiTextProbe.SelectedIndex = () => *_selected;
                UiTextProbe.Selected = () => *_selected;
                UiTextProbe.CandidateLevel = k => k is >= 0 and < Candidates && _candidates[k * CandidateSize + RSlot] != 0xFF ? _candidates[k * CandidateSize + RLevel] : -1;
                UiTextProbe.CandidateGjp = k => k is >= 0 and < Candidates && _candidates[k * CandidateSize + RSlot] != 0xFF ? *(ushort*)(_candidates + k * CandidateSize + RJp + 2 * GjpSlot) : -1;
                UiTextProbe.GuildFeeOf = k => k is >= 0 and < Candidates && _candidates[k * CandidateSize + RSlot] != 0xFF ? Scaled(k, _feeOriginal!(k)) : -1;
                UiTextProbe.GuildFee = () =>
                {
                    int i = *_selected;
                    if (i < 0 || i >= Candidates || _candidates[i * CandidateSize + RSlot] == 0xFF) return null;
                    int v = _feeOriginal!(i);
                    return (v, Scaled(i, v), _getVar(0x2C));
                };
                log($"Guild fee: +{FeePerLevel} gil per recruit level above 1 (fee board matched).", false);
            }
            else log("Guild fee routine not found - fee stays vanilla.", true);
            nint ms = exe.Find(MenuStateSig);
            if (ms != 0) { _menuState = (short*)(ms + 7 + *(int*)(ms + 3)); UiTextProbe.MenuState = () => *_menuState; }
            nint gf = AffordCheck && _menuState != null && _feeOriginal != null ? exe.Find(GuildFrameSig) : 0;
            if (gf != 0) { nint mf = exe.Find(MessageSig); if (mf != 0) { _msgHook = hooks.CreateHook<MessageFn>(_msgFn = OnMessage, (long)mf).Activate(); _message = _msgHook.OriginalFunction; } }
            if (gf != 0)
            {
                nint sh = exe.Find(ShowSig);
                if (sh != 0 && exe.ByteAt(sh + TextCallAt) == 0xE8)
                {
                    nint tx = sh + TextCallAt + 5 + exe.Int32At(sh + TextCallAt + 1);
                    if (exe.ByteAt(tx) == 0x40 && exe.ByteAt(tx + 1) == 0x53 && exe.ByteAt(tx + 0xF) == 0xC1)
                    {
                        _show = hooks.CreateWrapper<MessageFn>((long)sh, out _);
                        nint ss = exe.Find(SetStateSig);
                        if (ss != 0) { _stateHook = hooks.CreateHook<StateFn>(_stateFn = OnSetState, (long)ss).Activate(); _setState = _stateHook.OriginalFunction; }
                        else log("Guild can't-afford: state change routine not found (old refusal path).", true);
                        _textHook = hooks.CreateHook<TextFn>(_textFn = OnText, (long)tx).Activate();
                    }
                }
                if (_textHook == null) log("Guild can't-afford: recruit message box not found (refusal shows no text).", true);
            }
            if (gf != 0 && _message != null)
            {
                // 2.25.5: the Guild menu's step routine (0x2EDCC0, rcx = its menu object), whose Recruit entry gate is
                // vanilla's own "not enough gil": 0x2D541C(0xB811, -1), menu step [obj+0xC] = 3 (the message step), and
                // the buzzer 0x1D80A8(sound object, 0xA, 5). The refusal replays exactly that on the menu's next step.
                nint gm = exe.Find(GuildMenuSig);
                if (gm != 0 && exe.ByteAt(gm + 0x221) == 0x48 && exe.ByteAt(gm + 0x222) == 0x8B && exe.ByteAt(gm + 0x223) == 0x0D && exe.ByteAt(gm + 0x22C) == 0xE8)
                {
                    _soundObj = (nint*)(gm + 0x228 + exe.Int32At(gm + 0x224));
                    _sound = hooks.CreateWrapper<SoundFn>((long)(gm + 0x231 + exe.Int32At(gm + 0x22D)), out _);
                    _menuStepHook = hooks.CreateHook<PassFn>(_menuStepFn = OnGuildMenuStep, (long)gm).Activate();
                    _menuStepAddr = gm;
                    nint md = exe.Find(MenuDispatchSig);
                    if (md != 0)
                    {
                        _menuCount = (int*)(md + 6 + exe.Int32At(md + 2));
                        _menuStack = (byte*)(md + 13 + exe.Int32At(md + 9));
                        _menuIndex = (int*)(exeBase + exe.Int32At(md + 0x16));
                        _menuTable = (nint*)(exeBase + exe.Int32At(md + 0x25));
                        log($"Guild can't-afford: menu stack found (dispatcher at 0x{md - exeBase:X}).", false);
                    }
                    else log("Guild can't-afford: menu dispatcher not found.", true);
                    log($"Guild can't-afford: vanilla's gate message replayed on the Guild menu (step at 0x{gm - exeBase:X}).", false);
                }
                else log("Guild can't-afford: Guild menu step not found (refusal shows no message).", true);
            }
            if (gf != 0)
            {
                nint ug = exe.Find(UiGateSig);
                if (ug != 0)
                {
                    _uiMessageObj = (nint*)(ug + 26 + exe.Int32At(ug + 22));
                    _uiMessage = hooks.CreateWrapper<UiMessageFn>((long)(ug + 47 + exe.Int32At(ug + 43)), out _);
                    log($"Guild can't-afford: the Guild menu's own message (gate at 0x{ug - exeBase:X}).", false);
                }
            }
            if (gf != 0) { _frameHook = hooks.CreateHook<PassFn>(_frameFn = OnGuildFrame, (long)gf).Activate(); log($"Guild can't-afford check on (GuildFrame at 0x{gf - exeBase:X}).", false); }
            else if (AffordCheck) log("Guild can't-afford check: GuildFrame not found.", true);
            nint gate = exe.Find(GateSig);
            if (gate != 0 && _feeOriginal != null)
            {
                _gate = (int*)(gate + 16 + *(int*)(gate + 12));
                _gateVanilla = *_gate;
                UiTextProbe.FrameTick += SyncGate;
                UiTextProbe.FrameTick += UniqueReturn.Tick;
                log($"Guild fee value at 0x{(nint)_gate - exeBase:X} ({_gateVanilla}) follows the selected recruit (title, fee board, gil check).", false);
            }
            // 2.10.2: the fee the Guild's screens show (the confirm screen's "Fee" board) comes from a getter that returns a
            // flat 1,500 (0x2EECF8, registered as the menu's value callback); it now returns the selected recruit's fee.
            nint fg = exe.Find(FeeShownSig);
            if (fg != 0 && _feeOriginal != null && _selected != null)
            {
                _shownHook = RegSave.CreateHook<LongFn>(hooks, _shownFn = OnFeeShown, (long)fg, 9, 10, 11).Activate();
                log($"Guild shown fee follows the selected recruit (hook at 0x{fg - exeBase:X}).", false);
            }
            else log("Guild shown-fee getter not found - the confirm screen shows 1,500.", true);
            nint cs = exe.Find(ConfirmSetupSig);
            if (cs != 0 && _feeOriginal != null && _selected != null && exe.ByteAt(cs - 0x119) == 0x48 && exe.ByteAt(cs - 0x119 + 10) == 0x55
                && exe.ByteAt(cs + 0x64) == 0xC7 && exe.Int32At(cs + 0x68) == 1500
                && VirtualProtect(cs + 0x1A, 0x52, 0x40, out _))
            {
                _confirmImm1 = (int*)(cs + 0x1A); _confirmImm2 = (int*)(cs + 0x68);
                _setupHook = hooks.CreateHook<SetupFn>(_setupFn = OnConfirmSetup, (long)(cs - 0x119)).Activate();
                UiTextProbe.ConfirmFedHooked = true;
                log($"Guild confirm window gets the recruit's fee at its source (0x{cs - 0x119 - exeBase:X}).", false);
            }
            else log("Guild confirm window setup not found - its fee is fixed after it draws.", true);
            nint th = exe.Find(ThresholdSig);
            if (th != 0)
            {
                var thf = hooks.CreateWrapper<ThresholdFn>((long)th, out _);
                _careers = Careers.Load(Path.Combine(FallenHooks.Dir ?? "", "Careers.txt"), (a, b) => thf(a, b), _rng, log);
            }
            else log("job level table routine not found - recruits get no career path.", true);
            if (_careers != null) log($"Guild careers: {Careers.JpPerLevel} JP per level, {Careers.GjpPercent}% GJP, the rest a career mostly spent on abilities; 1 in {Careers.BulkGjpOneIn} a rare bulk-GJP find.", false);
            log($"Guild recruits join at the party's top-{TopUnits} average level, +{JpPerLevel} GJP per level (hook at 0x{build - exeBase:X}).", false);
        }
        catch (Exception e) { log($"Guild recruit hook failed ({e.Message}) - recruits stay level 1.", true); }
    }

    /// <summary>Average level of the party's five highest-level units (roster records in use).</summary>
    private int PartyLevel()
    {
        var levels = new List<int>();
        for (int i = 0; i < RosterCount; i++)
        {
            byte* r = _roster + i * RosterSize;
            if (r[RSlot] != 0xFF && r[RLevel] is > 0 and < 100) levels.Add(r[RLevel]);
        }
        if (levels.Count == 0) return 1;
        levels.Sort((a, b) => b.CompareTo(a));
        int n = Math.Min(TopUnits, levels.Count), sum = 0;
        for (int i = 0; i < n; i++) sum += levels[i];
        return Math.Clamp(sum / n, 1, 99);
    }

    private void OnBuild()
    {
        _hook!.OriginalFunction();
        try
        {
            int party = PartyLevel();
            if (party <= 1) return;
            int low = 99, high = 0;
            int raised = 0;
            // 2.9.15 (Regabond: option A): sometimes one fresh candidate becomes a returning fallen unique (UniqueReturn).
            bool fresh = false;
            for (int i = 0; i < Candidates; i++) { byte* c = _candidates + i * CandidateSize; if (c[RSlot] != 0xFF && c[RLevel] == 1) fresh = true; }
            (int id, byte[] rec)? ret = null;
            if (fresh && _careers != null) { try { ret = UniqueReturn.Pick(_rng, _roster, RosterCount, RosterSize); } catch (Exception e) { _log($"Guild uniques: {e.Message}", true); } }
            int test = 0;
            for (int i = 0; i < Candidates; i++)
            {
                byte* rec = _candidates + i * CandidateSize;
                if (rec[RSlot] == 0xFF || rec[RLevel] != 1) continue; // empty, or already raised
                bool testUnit = RecruitStats && test < 9 && (rec[RFlags] & 0xC0) != 0;
                // 2.27.4 (Regabond: "lower their average levels by a few so they rarely come in at your same level"):
                // centred party - 10% (at least 3), spread 10%: Lv40 -> 32..40 (40 one in 9), Lv20 -> 15..19.
                int spread = Math.Max(1, party * LevelSpreadPercent / 100), below = Math.Max(3, party / 10);
                int level = Math.Clamp(party - below + _rng.Next(-spread, spread + 1), 2, Math.Max(2, party));
                string lv1 = "";
                if (testUnit)
                {
                    rec[RJob] = (byte)TestJobs[test % 3]; level = TestLevels[test / 3]; test++;
                    for (int s = 0; s < 5; s++) { byte* q = rec + RRaw + 3 * s; lv1 += $" {StatNames[s]} {(q[0] | q[1] << 8 | q[2] << 16) / 16384.0:F2}"; }
                }
                low = Math.Min(low, level); high = Math.Max(high, level);
                byte* job = _jobs + rec[RJob] * JobSize;
                bool growthKnown = true;
                for (int s = 0; s < 5; s++) if (job[JGrowth + 2 * s] < 2) growthKnown = false;
                if (!growthKnown) { _log($"Guild: candidate {i} (job {rec[RJob]}) has no growth values - left at level 1.", true); continue; }
                for (int s = 0; s < 5; s++)
                {
                    byte* p = rec + RRaw + 3 * s;
                    uint raw = (uint)(p[0] | p[1] << 8 | p[2] << 16);
                    int growth = job[JGrowth + 2 * s];
                    for (int l = 1; l < level; l++) raw = Math.Min(0xFFFFFFu, raw + raw / (uint)(growth + l));
                    p[0] = (byte)raw; p[1] = (byte)(raw >> 8); p[2] = (byte)(raw >> 16);
                }
                rec[RLevel] = (byte)level;
                rec[RExp] = 0;
                if (testUnit)
                {
                    string shown = "";
                    for (int s = 0; s < 5; s++)
                    {
                        byte* q = rec + RRaw + 3 * s; uint r = (uint)(q[0] | q[1] << 8 | q[2] << 16);
                        shown += $" {StatNames[s]} {r * job[JGrowth + 2 * s + 1] / 1638400}";
                    }
                    BattleLog.Write($"recruit stats: candidate {i} job {rec[RJob]} Lv{level}: Lv1 raw/16384{lv1}; shown (raw x job mult, before gear){shown}");
                    _menuUnit!((nint)rec, i);
                    raised++;
                    continue;
                }
                if ((rec[RFlags] & 0xC0) != 0) // humans (monsters have no JP)
                {
                    if (_careers != null)
                    {
                        // 2.9.11 (Regabond): a career path; the rest of the budget is GJP.
                        string path;
                        if (ret != null && UniqueReturn.GenderMatches(rec, ret.Value.rec))
                        {
                            byte* jobs = _jobs;
                            int target = UniqueReturn.Prepare(rec, ret.Value.rec, i, ret.Value.id, (j, st) => j >= 0 && j < 0xA0 ? jobs[j * JobSize + JGrowth + 2 * st] : 0);
                            path = $"returning unique 0x{ret.Value.id:X2} (was job {ret.Value.rec[2]}), fee x{UniqueReturn.FeeMultiplier}: " + _careers.Apply(rec, level, target, learn: false);
                            if (UniqueReturn.NativeJob >= 0) { rec[RJob] = (byte)UniqueReturn.NativeJob; path += $"; joins as job {UniqueReturn.NativeJob}"; }
                            _log($"Guild: fallen unique 0x{ret.Value.id:X2} offered as candidate {i} ({(UniqueReturn.NativeJob >= 0 ? "as itself" : "generic copy")}).", false);
                            ret = null;
                        }
                        else path = _careers.Apply(rec, level);
                        BattleLog.Write($"guild: candidate {i} Lv{level}: {path}");
                        _menuUnit!((nint)rec, i);
                        if (i == 0 || i == UniqueReturn.ReturningIndex) FaceProbe(rec, i);
                        raised++;
                        continue;
                    }
                    // 2.9.2 (Regabond): the jobs keep vanilla's JP; the level bonus goes to GJP (slot 22, current and total).
                    int bonus = JpPerLevel * (level - 1) * (100 + _rng.Next(-JpSpreadPercent, JpSpreadPercent + 1)) / 100;
                    ushort* gjp = (ushort*)(rec + RJp + 2 * GjpSlot), total = (ushort*)(rec + RTotalJp + 2 * GjpSlot);
                    *gjp = (ushort)Math.Min(JpCap, *gjp + bonus);
                    *total = (ushort)Math.Min(JpCap, *total + bonus);
                }
                _menuUnit!((nint)rec, i);
                raised++;
            }
            if (raised > 0)
            {
                _syncDirty = true;
                _log($"Guild: {raised} recruit(s) raised to levels {low}-{high} (party top-{TopUnits} average {party}).", false);
                BattleLog.Write($"guild: {raised} recruits raised to levels {low}-{high} (average {party})");
            }
        }
        catch (Exception e) { _log($"Guild recruits: {e.Message}", true); }
    }
}
