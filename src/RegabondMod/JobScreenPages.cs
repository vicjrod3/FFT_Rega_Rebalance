using System;
using System.IO;
using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// B2: a second page on the job screen, so Dark Knight (160) and Onion Knight (161) can be picked (Regabond 2026-12-31).
/// Untested.
///
/// Adapted from cipherxof/FFTGenericJobs (MIT; Mod.cs, the vertical job paging). The unit's job list (Unit_JobListForMenu
/// 0x28662C) already holds the two hidden jobs after the 19 the screen shows. Scrolling down past the bottom row (or up
/// past the top row) switches pages: page two shows page one's bottom row on top, then the hidden jobs the list holds.
/// While a page is redrawn the game's own refresh (JobScreen_Build 0x368424) runs with five stores turned off, so it
/// draws our list instead of rebuilding it. Changes from GenericJobs: the hidden jobs are read from the unit's own list
/// (none, one or both, rather than always two), the unit's list is read again whenever page one is showing (so a second
/// unit never gets the first unit's jobs), and the effect / teleport fixes are left to WotL Characters, which has them.
/// Also from GenericJobs: Dark Knight's reaction / support / movement abilities can be set (the ability list builder's
/// job loop runs 21 times; its 21st job, 0x5E, is Dark Knight), and the job icon isn't cleared for jobs past 24.
///
/// The page logic works on the job screen's own list (0x3C51890, room for 48 entries) rather than the last list built.
///
/// B3, on by default since 2027-01-01 (Configure Mod "Prestige jobs"; Tests\noprestigelist.txt off): a generic's prestige jobs are listed after the hidden jobs once
/// their two job levels are met (see <see cref="Prestige"/>), so they show on page two. Their figures (PrestigeLooks,
/// B4) and names (tools/prestige_job_text.py, B5) are in.
///
/// Hooks run only while the job screen is used (opening it, moving the cursor, choosing); nothing per frame.
/// Every site is checked against the original bytes first (a hook site may already carry another Reloaded hook).
/// Tests\nojobpages.txt turns it off.
/// </summary>
internal static unsafe class JobScreenPages
{
    // game routines
    private const int SelectSlot = 0x131BF8, RefreshCursor = 0x132D6C, SlotVisible = 0x131B30, SlotRootsLea = 0x131C77;
    private const int Build = 0x368424, Navigate = 0x130DF0, ListWrap = 0x28662C, FillSlot = 0x12EC5C;
    private const int ScreenList = 0x3C51890, MenuUnits = 0x1800F50, UnitLevels = 0xBD;   // the job screen's list (48 words)
    private const int ReqPopup = 0x1321FC, ReqName = 0x29C9A8, Click = 0x12FC6C, MenuState = 0x115EA8;
    private const int RsmJob = 0x28A6E8, RsmLoopBound = 0x28A9BD, JobIcon = 0xFBFC9;

    private const int PerPage = 19, ListMax = 28, TopRow = 6, Hidden0 = 19, MaxExtra = PerPage - TopRow;
    private const int SlotCount = 19, SlotStride = 0x100, SlotUnit = 0x10, UiVisible = 0x1A0;
    private const int Cursor = 0x4A48, JobData = 0x2270, JobDataLen = 0xB00;

    private static readonly (int at, byte[] orig)[] HookSites =
    {
        (Build, new byte[] { 0x48, 0x8B, 0xC4, 0x48, 0x89, 0x58, 0x08 }),
        (Navigate, new byte[] { 0x48, 0x8B, 0xC4, 0x48, 0x89, 0x58, 0x08 }),
        (ListWrap, new byte[] { 0x48, 0x83, 0xEC, 0x28, 0x0F, 0xB6, 0xC1 }),
        (FillSlot, new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x6C }),
        (ReqPopup, new byte[] { 0x48, 0x8B, 0xC4, 0x48, 0x89, 0x58, 0x10 }),
        (ReqName, new byte[] { 0x40, 0x53, 0x48, 0x83, 0xEC, 0x20 }),
        (Click, new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x20, 0x55, 0x56, 0x57 }),
        (MenuState, new byte[] { 0x48, 0x8B, 0xC4, 0x48, 0x89, 0x58, 0x08 }),
    };
    private static readonly (int at, byte[] orig)[] CallSites =
    {
        (SelectSlot, new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x18, 0x57 }),
        (RefreshCursor, new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x74 }),
        (SlotVisible, new byte[] { 0x48, 0x85, 0xD2, 0x0F, 0x84 }),
        (SlotRootsLea, new byte[] { 0x45, 0x33, 0xD2, 0x4C, 0x8D, 0x99 }),
    };
    // stores that rebuild the list or reset the cursor, turned off while our page is drawn
    private static readonly (int at, byte[] orig)[] QuietStores =
    {
        (0x12ED58, new byte[] { 0x89, 0x83, 0x48, 0x4A, 0x00, 0x00 }),          // mov [rbx+0x4A48], eax
        (0x2865CF, new byte[] { 0x66, 0x89, 0x0E }),                            // mov [rsi], cx
        (0x12EC3E, new byte[] { 0x83, 0x8F, 0x48, 0x4A, 0x00, 0x00, 0xFF }),    // or dword [rdi+0x4A48], -1
        (0x2865E4, new byte[] { 0x66, 0x89, 0x1E }),                            // mov [rsi], bx
        (0x286515, new byte[] { 0x66, 0x45, 0x89, 0x0F }),                      // mov [r15], r9w
    };

    [Function(CallingConventions.Microsoft)] public delegate byte BuildFn();
    [Function(CallingConventions.Microsoft)] public delegate void NavFn(nint a1, nint a2, int a3, int a4);
    [Function(CallingConventions.Microsoft)] public delegate int ListFn(byte unit, nint list, int mode);
    [Function(CallingConventions.Microsoft)] public delegate void FillFn(nint a1, nint jobData, int index);
    [Function(CallingConventions.Microsoft)] public delegate byte PopupFn(nint a1);
    [Function(CallingConventions.Microsoft)] public delegate void NameFn(nint a1, nint a2);
    [Function(CallingConventions.Microsoft)] public delegate void ClickFn(nint a1, int a2, nint a3, nint a4);
    [Function(CallingConventions.Microsoft)] public delegate void StateFn(nint a1, nint a2, uint a3, short a4, int state);
    [Function(CallingConventions.Microsoft)] public delegate int RsmFn(short unit, ushort job, int a3, nint a4, int a5);
    [Function(CallingConventions.Microsoft)] public delegate void SelectFn(nint a1, int index, byte a3);
    [Function(CallingConventions.Microsoft)] public delegate void CursorFn(nint a1);
    [Function(CallingConventions.Microsoft)] public delegate byte VisibleFn(nint a1, nint slotRoot, byte visible, byte force);

    private static IHook<BuildFn>? _build;
    private static IHook<NavFn>? _nav;
    private static IHook<ListFn>? _list;
    private static IHook<FillFn>? _fill;
    private static IHook<PopupFn>? _popup;
    private static IHook<NameFn>? _name;
    private static IHook<ClickFn>? _click;
    private static IHook<StateFn>? _state;
    private static IHook<RsmFn>? _rsm;
    private static BuildFn? _buildFn; private static NavFn? _navFn; private static ListFn? _listFn; private static FillFn? _fillFn;
    private static PopupFn? _popupFn; private static NameFn? _nameFn; private static ClickFn? _clickFn; private static StateFn? _stateFn;
    private static RsmFn? _rsmFn;
    private static SelectFn? _select;
    private static CursorFn? _cursor;
    private static VisibleFn? _visible;

    private static nint _b;
    private static int _slotRoots;
    private static nint _jobList;
    private static readonly ushort[] _orig = new ushort[ListMax];
    private static int _hidden;                 // hidden jobs in the unit's list (0..2), shown on page two
    private static int _page;                   // 0 or 1
    private static bool _dontReset = true;
    private static nint _menu, _menuUi;
    private static int _menuState;
    private static readonly byte[] _pageOneData = new byte[JobDataLen];
    private static readonly byte[] _popupKeep = new byte[JobDataLen];
    private static bool _logOn, _quiet, _prestigeOn, _levelFix;
    internal static bool PrestigeOption = true;   // Configure Mod "Prestige jobs"
    private static nint _fillMenu;              // the menu FillSlot last drew into
    private static int _lastUnit = -1;          // the menu unit the screen's list was last built for
    private static Action<string, bool>? _log;

    public static void Install(nint b, IReloadedHooks? hooks, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nojobpages.txt"))) { log("Job screen page two: off (Tests\\nojobpages.txt).", false); return; }
        if (hooks == null) { log("Job screen page two: left off - no hooks library.", true); return; }
        foreach (var (at, orig) in HookSites)
            if (!Same(b + at, orig) && *(byte*)(b + at) != 0xE9) { log($"Job screen page two: left off - unexpected bytes at 0x{at:X}.", true); return; }
        foreach (var (at, orig) in CallSites)
            if (!Same(b + at, orig)) { log($"Job screen page two: left off - unexpected bytes at 0x{at:X}.", true); return; }
        foreach (var (at, orig) in QuietStores)
            if (!Same(b + at, orig)) { log($"Job screen page two: left off - unexpected bytes at 0x{at:X}.", true); return; }
        _b = b; _log = log; _logOn = File.Exists(Path.Combine(modDir, "Logs", "enable.txt"));
        _slotRoots = *(int*)(b + SlotRootsLea + 6);
        _jobList = b + ScreenList;
        _prestigeOn = PrestigeOption && !File.Exists(Path.Combine(modDir, "Tests", "noprestigelist.txt"));   // on by default since 2027-01-01 (was Tests\\prestigelist.txt)
        _levelFix = !File.Exists(Path.Combine(modDir, "Tests", "nohiddenlevel.txt"));

        _select = hooks.CreateWrapper<SelectFn>((long)(b + SelectSlot), out _);
        _cursor = hooks.CreateWrapper<CursorFn>((long)(b + RefreshCursor), out _);
        _visible = hooks.CreateWrapper<VisibleFn>((long)(b + SlotVisible), out _);
        _build = hooks.CreateHook<BuildFn>(_buildFn = () => { long t = T0(); try { return OnBuild(); } finally { T1(t); } }, (long)(b + Build)).Activate();
        _nav = hooks.CreateHook<NavFn>(_navFn = (a, b2, c, d) => { long t = T0(); try { OnNavigate(a, b2, c, d); } finally { T1(t); } }, (long)(b + Navigate)).Activate();
        _list = hooks.CreateHook<ListFn>(_listFn = (u, l, m) => { long t = T0(); try { return OnList(u, l, m); } finally { T1(t); } }, (long)(b + ListWrap)).Activate();
        _fill = hooks.CreateHook<FillFn>(_fillFn = (a, j, i) => { long t = T0(); try { OnFillSlot(a, j, i); } finally { T1(t); } }, (long)(b + FillSlot)).Activate();
        _popup = hooks.CreateHook<PopupFn>(_popupFn = OnReqPopup, (long)(b + ReqPopup)).Activate();
        _name = hooks.CreateHook<NameFn>(_nameFn = OnReqName, (long)(b + ReqName)).Activate();
        _click = hooks.CreateHook<ClickFn>(_clickFn = OnClick, (long)(b + Click)).Activate();
        _state = hooks.CreateHook<StateFn>(_stateFn = OnMenuState, (long)(b + MenuState)).Activate();

        string extra = "";
        // Dark Knight's reaction / support / movement abilities: the ability list builder's job loop 19 -> 21 times
        if (!File.Exists(Path.Combine(modDir, "Tests", "nodkrsm.txt"))
            && Same(b + RsmLoopBound, new byte[] { 0x83, 0xFB, 0x13 }) && Same(b + RsmJob, new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x08 }))
        {
            _rsm = hooks.CreateHook<RsmFn>(_rsmFn = OnRsmJob, (long)(b + RsmJob)).Activate();
            LookPoolWide.Write(b + RsmLoopBound + 2, new byte[] { 0x15 });
            extra += ", Dark Knight's reaction / support / movement abilities can be set";
        }
        // job icons past 24 aren't cleared (jbe -> jmp over the clear)
        if (Same(b + JobIcon, new byte[] { 0x76, 0x02 }))
        {
            LookPoolWide.Write(b + JobIcon, new byte[] { 0xEB, 0x02 });
            extra += ", their job icons show";
        }
        log($"Job screen page two: Dark Knight and Onion Knight on a second page (scroll past the bottom row){extra}.", false);
    }

    private static bool Same(nint at, byte[] orig)
    {
        for (int i = 0; i < orig.Length; i++) if (*(byte*)(at + i) != orig[i]) return false;
        return true;
    }

    private static void Log(string m) { if (_logOn) _log?.Invoke("job pages: " + m, false); }

    private static void Quiet(bool on)
    {
        _quiet = on;
        foreach (var (at, orig) in QuietStores)
        {
            if (on) { var nops = new byte[orig.Length]; Array.Fill(nops, (byte)0x90); LookPoolWide.Write(_b + at, nops); }
            else LookPoolWide.Write(_b + at, orig);
        }
    }

    // The unit's list as the game built it: 19 page-one jobs, then the hidden jobs (160 / 161, with flag bits) it holds.
    private static void ReadList()
    {
        ushort* list = (ushort*)_jobList;
        for (int i = 0; i < ListMax; i++) _orig[i] = list[i];
        _hidden = 0;
        for (int i = Hidden0; i < ListMax && _hidden < MaxExtra; i++)
        {
            if (_orig[i] == 0xFFFF || !IsExtra(_orig[i] & 0x3FF)) break;
            _hidden++;
        }
        for (int i = 0; i < Hidden0; i++) if (_orig[i] == 0xFFFF) { _hidden = 0; break; }   // short list: no page two
    }

    private static void DrawList()
    {
        ushort* list = (ushort*)_jobList;
        if (_page == 0) { for (int i = 0; i < ListMax; i++) list[i] = _orig[i]; return; }
        for (int i = 0; i < TopRow; i++) list[i] = _orig[PerPage - TopRow + i];
        for (int i = TopRow; i < ListMax; i++)
            list[i] = i - TopRow < _hidden ? _orig[Hidden0 + i - TopRow] : (ushort)0xFFFF;
    }

    // P8 (Regabond 2027-01-02): time spent in the job screen hooks (the game's own work inside them included), for the
    // timing line in UiTextProbe. Two clock reads per call; no per-frame work.
    internal static long Ticks, TickMax, Calls;
    private static long T0() => UiTextProbe._profClock.ElapsedTicks;
    private static void T1(long t0) { long d = UiTextProbe._profClock.ElapsedTicks - t0; Ticks += d; Calls++; if (d > TickMax) TickMax = d; }

    private static byte OnBuild()
    {
        // changing job or learning an ability while on page two: redraw page two
        if (_page > 0 && (_menuState == 1402 || _menuState == 1404))
        {
            Quiet(true);
            DrawList();
            _build!.OriginalFunction();
            SlotVisibility(_menu, false);
            Quiet(false);
            return 0;
        }
        if (!_dontReset && _page > 0) SlotVisibility(_menu, true);
        byte r = _build!.OriginalFunction();
        if (!_dontReset) { _page = 0; _menu = 0; }
        if (_page == 0 && _menuState != 1402 && _menuState != 1404 && _menuState != 1409) OpenOnCurrentJob();
        return r;
    }

    // The screen opens with the cursor on the unit's job; for a job on page two the game finds no cell for it, so
    // page two is drawn and the cursor put on that job (Regabond 2026-12-31: it used to land on page one).
    private static void OpenOnCurrentJob()
    {
        nint menu = _fillMenu;
        if (menu == 0 || _lastUnit < 0) return;
        nint u = *(nint*)(_b + MenuUnits + _lastUnit * 8);
        if (u == 0) return;
        int job = *(ushort*)(u + 0x24);
        ReadList();
        int k = -1;
        for (int i = 0; i < _hidden; i++) if ((_orig[Hidden0 + i] & 0x3FF) == job) { k = i; break; }
        if (k < 0) return;
        Marshal.Copy(menu + JobData, _pageOneData, 0, JobDataLen);
        int index = TopRow + k;
        Quiet(true);
        _page = 1;
        _menu = menu;
        DrawList();
        *(int*)(menu + Cursor) = index;
        _dontReset = true;
        _build!.OriginalFunction();
        _dontReset = false;     // as after SetPage: the next build of the screen starts again from page one
        _select!(menu, index, 0);
        *(int*)(menu + Cursor) = index;
        _cursor!(menu);
        SlotVisibility(menu, false);
        Quiet(false);
        Log($"opened on page 2 at the unit's job {job} (cursor {index})");
    }

    private static bool IsExtra(int job)
    {
        if (job == 0xA0 || job == 0xA1) return true;
        foreach (var r in Prestige) if (r.job == job) return true;
        return false;
    }

    // B3 (Regabond 2026-12-31): a prestige job is unlocked by two job levels (job index, level), read from the menu
    // unit's level nibbles (+0xBD, even index = high nibble, as the game's own job screen reads them).
    internal static readonly (int job, string name, int jobA, int levelA, int jobB, int levelB)[] Prestige =
    {
        // P9 (Regabond 2027-01-02): every unlock needs one more job level
        (142, "Holy Knight", 2, 7, 5, 7),       // Knight 7 + White Mage 7
        (143, "Divine Knight", 4, 7, 2, 7),     // Monk 7 + Knight 7
        (146, "Machinist", 3, 7, 1, 7),         // Archer 7 + Chemist 7
        (147, "Sacred Blade", 6, 6, 9, 5),      // Black Mage 6 + Thief 5
        (148, "Seer", 16, 5, 11, 5),            // Arithmetician 5 + Mystic 5
    };

    internal static int Level(byte* levels, int index) { byte v = levels[index / 2]; return (index & 1) == 0 ? v >> 4 : v & 0xF; }

    // The job screen's list is built by Unit_JobListForMenu (0x28662C: menu unit index, list, mode). While our page is
    // drawn the game's terminator store still runs, so our list is put back after it. Otherwise, with
    // Tests\prestigelist.txt, a generic's unlocked prestige jobs are added after the hidden jobs.
    private static int OnList(byte unit, nint list, int mode)
    {
        int n = _list!.OriginalFunction(unit, list, mode);
        if (list != _jobList) return n;
        if (_quiet) { DrawList(); return n; }
        _lastUnit = unit;
        if (_levelFix) HiddenLevelOne(unit);
        if (!_prestigeOn) return n;
        ushort* l = (ushort*)list;
        if ((l[0] & 0x3FF) != 0x4A || n < Hidden0 || n > 22) return n;     // generics only
        nint u = *(nint*)(_b + MenuUnits + unit * 8);
        if (u == 0) return n;
        byte* lv = (byte*)(u + UnitLevels);
        var added = new System.Text.StringBuilder();
        foreach (var r in Prestige)
        {
            if (Level(lv, r.jobA) < r.levelA || Level(lv, r.jobB) < r.levelB) continue;
            l[n++] = (ushort)r.job;
            added.Append(r.name).Append(' ');
        }
        l[n] = 0xFFFF;
        if (added.Length > 0) Log($"unit {unit}: prestige jobs listed: {added}");
        return n;
    }

    // An unlocked Dark Knight / Onion Knight that was never played has level 0 (the game packs levels from total JP
    // for job indices 0..19 only), so the Status header showed "Lv. --". It gets level 1, as every other unlocked job
    // has (Regabond 2026-12-31). Unlock bits at +0x78 (index i = bit 0x800000 >> i: 20 = 0x08, 21 = 0x04 of +0x7A).
    // Tests\nohiddenlevel.txt turns it off.
    private static void HiddenLevelOne(byte unit)
    {
        nint u = *(nint*)(_b + MenuUnits + unit * 8);
        if (u == 0) return;
        byte unlock = *(byte*)(u + 0x7A);
        // the party record is refilled from the save record (g_UnitSaveData 0x11A7D10 + 0x258 x party word +0x2C,
        // levels at +0x74; PartyUnit_FillFromWork), so both get the level
        short slot = *(short*)(u + 0x2C);
        byte* save = slot >= 0 && slot < 54 ? (byte*)(_b + 0x11A7D10 + 0x258 * slot + 0x74) : null;
        SetLevelOne((byte*)(u + UnitLevels), save, unlock, 0x08, 20, unit, "Dark Knight");
        SetLevelOne((byte*)(u + UnitLevels), save, unlock, 0x04, 21, unit, "Onion Knight");
    }

    private static void SetLevelOne(byte* party, byte* save, byte unlock, int bit, int index, byte unit, string name)
    {
        if ((unlock & bit) == 0) return;
        bool changed = false;
        foreach (var lv in new[] { (nint)party, (nint)save })
        {
            if (lv == 0) continue;
            byte* l = (byte*)lv;
            if (Level(l, index) != 0) continue;
            l[index / 2] = (index & 1) == 0 ? (byte)((l[index / 2] & 0x0F) | 0x10) : (byte)((l[index / 2] & 0xF0) | 0x01);
            changed = true;
        }
        if (changed) Log($"unit {unit}: {name} level 0 -> 1");
    }

    private static void SetPage(nint a1, nint a2, int page, int index)
    {
        Quiet(true);
        _page = page;
        _menu = a1;
        DrawList();
        *(int*)(a1 + Cursor) = index;
        _dontReset = true;
        _build!.OriginalFunction();
        _dontReset = false;
        _select!(a1, index, 0);
        *(int*)(a1 + Cursor) = index;
        *(int*)(a2 + 4) = index;
        *(byte*)(a2 + 8) = 1;
        SlotVisibility(a1, false);
        Quiet(false);
        Log($"page {page + 1}, cursor {index}, hidden jobs {_hidden}");
    }

    private static void SetCursor(nint a1, nint a2, int index)
    {
        *(int*)(a1 + Cursor) = index;
        _select!(a1, index, 0);
        *(int*)(a1 + Cursor) = index;
        *(int*)(a2 + 4) = index;
        *(byte*)(a2 + 8) = 1;
        _cursor!(a1);
        SlotVisibility(a1, false);
    }

    private static int PageTwoEntry(int column) => TopRow + Math.Clamp(column, 0, Math.Max(_hidden, 1) - 1);

    private static void OnNavigate(nint a1, nint a2, int a3, int a4)
    {
        _menu = a1;
        int cur = *(int*)(a1 + Cursor);
        ushort* list = (ushort*)_jobList;
        if (_jobList == 0 || (_page == 0 && list[1] == 0xFFFF))      // one-job trees (monsters, guests)
        {
            _nav!.OriginalFunction(a1, a2, a3, a4);
            return;
        }
        if (_page == 0) ReadList();                                   // page one shows the unit's own list
        _nav!.OriginalFunction(a1, a2, a3, a4);
        if (_hidden == 0 && _page == 0) return;
        int now = *(int*)(a1 + Cursor);

        // down from the bottom row (13-18) wrapped to the top row (0-5)
        if (cur >= 13 && cur <= 18 && now >= 0 && now < 6)
        {
            if (_page == 0) { Marshal.Copy(a1 + JobData, _pageOneData, 0, JobDataLen); SetPage(a1, a2, 1, PageTwoEntry(now)); return; }
            SetPage(a1, a2, 0, now); return;
        }
        // up from the top row (0-5) wrapped to the bottom rows (13-18)
        if (cur >= 0 && cur <= 5 && now >= 13 && now <= 18)
        {
            if (_page == 1) { SetPage(a1, a2, 0, now); return; }
            Marshal.Copy(a1 + JobData, _pageOneData, 0, JobDataLen); SetPage(a1, a2, 1, PageTwoEntry(cur)); return;
        }
        if (_page == 0) return;

        int firstEmpty = TopRow + _hidden;
        bool curHidden = cur >= TopRow && cur < firstEmpty;
        if (curHidden && now >= 13) { SetPage(a1, a2, 0, cur - TopRow); return; }        // down from a hidden job
        if (cur >= 0 && cur < TopRow && now >= firstEmpty && now < 13) { SetCursor(a1, a2, firstEmpty - 1); return; }
        if (now >= firstEmpty) { SetCursor(a1, a2, cur); return; }
        SlotVisibility(a1, false);
    }

    private static void OnFillSlot(nint a1, nint jobData, int index)
    {
        _fillMenu = a1;
        // an unlocked hidden job not yet played is level 0; the game shows its level as 1 (as GenericJobs does)
        if (_page > 0 && index >= TopRow && index < TopRow + _hidden && *(int*)(jobData + 0x44) < 1) *(int*)(jobData + 0x44) = 1;
        _fill!.OriginalFunction(a1, jobData, index);
    }

    private static void OnClick(nint a1, int a2, nint a3, nint a4)
    {
        if (_page == 1 && *(int*)(a1 + Cursor) >= TopRow + _hidden) return;
        _click!.OriginalFunction(a1, a2, a3, a4);
    }

    private static void OnMenuState(nint a1, nint a2, uint a3, short a4, int state)
    {
        nint ui = *(nint*)(a1 + 0x78);
        _menuState = state;
        // the Job Tree (state 1409) is built from page one
        if (ui != 0 && _page > 0 && state == 1409)
        {
            _page = 0;
            DrawList();
            _build!.OriginalFunction();
            SlotVisibility(ui, false);
        }
        _state!.OriginalFunction(a1, a2, a3, a4, state);
    }

    // The requirements popup reads page one's job data: page one's is put back while it runs.
    private static byte OnReqPopup(nint a1)
    {
        _menuUi = a1;
        Marshal.Copy(a1 + JobData, _popupKeep, 0, JobDataLen);
        byte r = _popup!.OriginalFunction(a1);
        Marshal.Copy(_popupKeep, 0, a1 + JobData, JobDataLen);
        _menuUi = 0;
        return r;
    }

    private static void OnReqName(nint a1, nint a2)
    {
        _name!.OriginalFunction(a1, a2);
        if (_menuUi != 0 && _page > 0) Marshal.Copy(_pageOneData, 0, _menuUi + JobData, JobDataLen);
    }

    // the ability list builder's 21st job (0x5E) is Dark Knight (unless the unit's own list starts with 0x5E)
    private static int OnRsmJob(short unit, ushort job, int a3, nint a4, int a5)
    {
        if (job == 0x5E && (_jobList == 0 || *(ushort*)_jobList != 0x5E)) job = 0xA0;
        return _rsm!.OriginalFunction(unit, job, a3, a4, a5);
    }

    private static void SlotVisibility(nint menu, bool showAll)
    {
        if (menu == 0 || _visible == null || _slotRoots == 0) return;
        int end = Math.Min(TopRow + _hidden, PerPage);
        for (int i = 0; i < SlotCount; i++)
        {
            bool on = showAll || _page == 0 || i < end;
            nint unitRoot = *(nint*)(menu + _slotRoots + i * SlotStride + SlotUnit);
            if (unitRoot == 0) continue;
            _visible(menu, unitRoot, on ? (byte)1 : (byte)0, 1);
            *(byte*)(unitRoot + UiVisible) = on ? (byte)1 : (byte)0;
        }
    }
}
