using System;
using System.IO;
using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Job Tree panels for Dark Knight (160) and Onion Knight (161) (Regabond 2026-12-31). Untested.
///
/// The tree's code side is adapted from cipherxof/FFTGenericJobs (MIT; JobTree.cs, PR #2 "Job tree support" by
/// TriggerHappy with Dana Crysalis): the tree object (0x2FD8 bytes) is enlarged to 0x3C90 and its per-job records moved to
/// the new end, every 20 / 19 bound of the tree code becomes 22 / 21, the slot-to-node-name switch answers "DarkKnight" and
/// "OnionKnight" for slots 20 and 21, a panel is filled by its job rather than its list position, confirm on one of the two
/// returns to the unit's current job, and the Job Help art isn't hidden for them. Each patch is checked against the
/// original bytes first; if any differs, nothing is written.
///
/// What GenericJobs gets from an edited ffto_job_tree.uib (not published) is made here at runtime instead: right after
/// the tree finds its JobTree piece (JobTree_RefreshAddon 0x1335F4, before its node lookup loop), the layouts' own copy
/// of a box (0x3FAD88, as the game copies boxes it shows more than once) copies the Squire box twice, renames the copies
/// "DarkKnight" and "OnionKnight", moves them to the free top corners and adds them to the same layer. The game's own loop
/// then finds them by name like its 20. Idea from the Ivalice Chronicles Mod Studio Framework's job boxes (Zodi-ark); no
/// code copied. Cursor neighbours and requirement lists come from generaljob.nxd rows 20 and 21 (tools/job_tree_rows.py).
///
/// All work happens at load (patches) and when the tree is built (two box copies); nothing runs per frame.
/// Tests\nojobtree.txt turns it all off; Tests\nostalearrows.txt and Tests\nonewarrows.txt the arrow parts (nonewarrows also drops the new arrows' bridges). (skeewirt/fft-tic-reference, CC BY 4.0, for the tree's layout in memory.)
/// </summary>
internal static unsafe class JobTreePanels
{
    private const int DarkKnightSlot = 20, OnionKnightSlot = 21;
    // the free top corners of the tree (the 20 boxes' origins are 200..1628 x 89..850; 404,90 Squire and 1424,89 Chemist)
    private const int DarkKnightX = 1628, DarkKnightY = 90, OnionKnightX = 200, OnionKnightY = 90;

    // game functions (layouts) and the strings pool
    private const int PieceCopy = 0x3FAD88, PieceMove = 0x3EF684, PieceAdd = 0x3F0654, BoxNamed = 0x3F0794;
    private const int StringMake = 0x3D87BC, StringAssign = 0x3D87F4, StringRelease = 0x3D8D1C, StringPool = 0x3CDA2A0;
    private const int BoxName = 8, BoxParent = 0x18, BoxKind = 0x34, ReferenceKind = 0x0C, PieceTree = 0x110;
    private const int TreeLayouts = 0x18;

    // hook sites
    private const int InitPieceStore = 0x13368D, InitPieceStoreBack = 0x133694;   // mov [rsi+0x2F78], rdi
    private const int NodeStem = 0x134980, NodeStemBack = 0x134986;              // add edx,0x4A; cmp edx,0x54
    private const int Populate = 0x13420C, PopulateBack = 0x13421B;              // three movs of the prologue
    private const int Confirm = 0x1341CE, ConfirmBack = 0x1341D4;                // mov eax,[rbx+0x2FC8]
    private const int ArtHidden = 0xFBF08, ArtHiddenBack = 0xFBF1C;              // hidden = job outside 74..93

    private static readonly (int fn, int off, byte[] orig, byte[] patched)[] Patches =
    {
        (0x113E16, 0x1,  new byte[] { 0xD8, 0x2F, 0, 0 }, new byte[] { 0x90, 0x3C, 0, 0 }),     // new(0x2FD8) -> 0x3C90
        (0x13349C, 0x1A, new byte[] { 0xD8, 0x2F, 0, 0 }, new byte[] { 0x90, 0x3C, 0, 0 }),     // sized delete
        (0x133368, 0x29, new byte[] { 0x14 }, new byte[] { 0x16 }),                              // ctor loops
        (0x133368, 0x67, new byte[] { 0xE8, 0x23, 0, 0 }, new byte[] { 0xD8, 0x2F, 0, 0 }),     // records base
        (0x133574, 0x49, new byte[] { 0x14 }, new byte[] { 0x16 }),                              // dtor loop
        (0x133574, 0x50, new byte[] { 0x08, 0x24, 0, 0 }, new byte[] { 0x98, 0x27, 0, 0 }),     // entries end
        (0x1335F4, 0x350, new byte[] { 0x14 }, new byte[] { 0x16 }),                             // node lookup loop
        (0x1335F4, 0x4C2, new byte[] { 0x13 }, new byte[] { 0x15 }),                             // line target bound
        (0x1335F4, 0x77E, new byte[] { 0x14 }, new byte[] { 0x16 }),                             // generaljob row loop
        (0x133F30, 0x53, new byte[] { 0x13 }, new byte[] { 0x15 }),                              // enter: current bound
        (0x133FA4, 0x131, new byte[] { 0x13 }, new byte[] { 0x15 }),                             // input: hovered
        (0x133FA4, 0x13D, new byte[] { 0x14 }, new byte[] { 0x16 }),                             // input: current
        (0x133FA4, 0x214, new byte[] { 0x13 }, new byte[] { 0x15 }),                             // input: neighbour
        (0x13420C, 0x4C, new byte[] { 0x13 }, new byte[] { 0x15 }),                              // fill: index bound
        (0x13420C, 0x70, new byte[] { 0xE8, 0x23, 0, 0 }, new byte[] { 0xD8, 0x2F, 0, 0 }),     // fill: records base
        (0x13420C, 0xEE, new byte[] { 0x44, 0x24, 0, 0 }, new byte[] { 0x34, 0x30, 0, 0 }),     // fill: render slot
        (0x13420C, 0xF4, new byte[] { 0x44, 0x24, 0, 0 }, new byte[] { 0x34, 0x30, 0, 0 }),
        (0x13420C, 0x10B, new byte[] { 0x44, 0x24, 0, 0 }, new byte[] { 0x34, 0x30, 0, 0 }),
        (0x134594, 0x26, new byte[] { 0x13 }, new byte[] { 0x15 }),                              // highlight
        (0x134594, 0x4A, new byte[] { 0x13 }, new byte[] { 0x15 }),
        (0x134594, 0xB2, new byte[] { 0x13 }, new byte[] { 0x15 }),
        (0x134594, 0x5B, new byte[] { 0x6C, 0x24, 0, 0 }, new byte[] { 0x5C, 0x30, 0, 0 }),
        (0x134594, 0x65, new byte[] { 0x2C, 0x24, 0, 0 }, new byte[] { 0x1C, 0x30, 0, 0 }),
        (0x134594, 0xBF, new byte[] { 0x6C, 0x24, 0, 0 }, new byte[] { 0x5C, 0x30, 0, 0 }),
        (0x134594, 0xC9, new byte[] { 0x2C, 0x24, 0, 0 }, new byte[] { 0x1C, 0x30, 0, 0 }),
        (0x1346D4, 0x2, new byte[] { 0x13 }, new byte[] { 0x15 }),                               // unhighlight
        (0x1346D4, 0x42, new byte[] { 0x13 }, new byte[] { 0x15 }),
        (0x1346D4, 0x91, new byte[] { 0x13 }, new byte[] { 0x15 }),
        (0x1346D4, 0x53, new byte[] { 0x6C, 0x24, 0, 0 }, new byte[] { 0x5C, 0x30, 0, 0 }),
        (0x1346D4, 0x5D, new byte[] { 0x2C, 0x24, 0, 0 }, new byte[] { 0x1C, 0x30, 0, 0 }),
        (0x1346D4, 0x9E, new byte[] { 0x6C, 0x24, 0, 0 }, new byte[] { 0x5C, 0x30, 0, 0 }),
        (0x1346D4, 0xA8, new byte[] { 0x2C, 0x24, 0, 0 }, new byte[] { 0x1C, 0x30, 0, 0 }),
        (0x368424, 0x2C6, new byte[] { 0x13 }, new byte[] { 0x15 }),                             // list builder: 21 jobs
        (0x368424, 0x699, new byte[] { 0x13 }, new byte[] { 0x15 }),
        (0x368424, 0x69F, new byte[] { 0x13 }, new byte[] { 0x15 }),
        (0x368424, 0x6B1, new byte[] { 0x6C, 0x24, 0, 0 }, new byte[] { 0x5C, 0x30, 0, 0 }),
        (0x368424, 0x6BA, new byte[] { 0x2C, 0x24, 0, 0 }, new byte[] { 0x1C, 0x30, 0, 0 }),
        (0x368424, 0x6F4, new byte[] { 0x14 }, new byte[] { 0x16 }),
    };

    private static readonly (int at, byte[] orig)[] HookSites =
    {
        (InitPieceStore, new byte[] { 0x48, 0x89, 0xBE, 0x78, 0x2F, 0x00, 0x00 }),
        (NodeStem, new byte[] { 0x83, 0xC2, 0x4A, 0x83, 0xFA, 0x54 }),
        (Populate, new byte[] { 0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x74, 0x24, 0x10, 0x48, 0x89, 0x7C, 0x24, 0x18 }),
        (Confirm, new byte[] { 0x8B, 0x83, 0xC8, 0x2F, 0x00, 0x00 }),
        (ArtHidden, new byte[] { 0x8B, 0x03, 0x83, 0xE8, 0x4A, 0x83, 0xF8, 0x13, 0x0F, 0x97, 0xC0 }),
    };

    private static nint _b;
    private static bool _logOn;
    private static Action<string, bool>? _log;
    private static readonly nint DarkKnightName = Marshal.StringToHGlobalAnsi("DarkKnight");
    private static readonly nint OnionKnightName = Marshal.StringToHGlobalAnsi("OnionKnight");
    private static readonly nint SquireName = Marshal.StringToHGlobalAnsi("Squire");
    // Stock arrows for requirements our JobNeedLevelData removed (Samurai no longer needs Dragoon; Bard and Dancer are
    // Orator 3 + Geomancer 3). Nothing wires them any more, so they'd stay drawn: hidden once when the tree is built.
    private static readonly nint[] StaleArrows =
    {
        Marshal.StringToHGlobalAnsi("LineDragoonSamurai"), Marshal.StringToHGlobalAnsi("LineSummonerBard"),
        Marshal.StringToHGlobalAnsi("LineDragoonDancer"),
    };
    private const int BoxVisible = 0x90, BoxDirty = 0x95;     // node byte +144 (driven by a state's bool track), +0x95 relayout
    private const int OffBoard = -8000;
    private static bool _hideArrows, _newArrows;

    // Arrows our unlock chains need that the layout lacks (Regabond 2026-12-31): each is a copy of a stock arrow that uses
    // the wanted shape (the arrow shapes are separate pieces the arrows refer to, so a copy keeps the shape), renamed to the
    // name the tree looks up, then placed, sized and, where the shape has to face another way, turned (scale and rotation
    // about the centre, as the stock Geomancer arrows are). Places are in the arrow layer's units, measured from the stock
    // layout (tools/job_tree_arrows.py draws them). Archer -> Samurai is two pieces: "LineArcherLv02" (Archer to under
    // Knight's base; generaljob row 14 lists Archer twice, the second with code 5, which makes the tree light that name too)
    // and "LineArcherSamurai" (from under Knight's base round into Samurai's right side).
    private const float Quarter = 1.5707964f;
    private const int NodeSize = 0x3EF6B4, NodeScale = 0x3EF738, NodeRotation = 0x58;
    private static readonly (nint name, nint model, int x, int y, int w, int h, float rot, float sx, float sy)[] NewArrows =
    {
        (Name("LineBlackSummoner"), Name("LineDragoonMime"), 1529, 563, 416, 18, Quarter, 1f, -1f),          // right of Time, into Summoner's right
        (Name("LineWhiteOrator"), Name("LineDragoonMime"), 961, 563, 416, 18, Quarter, 1f, 1f),              // left of Mystic, into Orator's left
        (Name("LineKnightDragoon"), Name("LineOratorMime"), 507, 366, 104, 542, 0f, 1f, 1f),                 // down past Monk and Dancer
        (Name("LineMonkNinja"), Name("LineOratorMime"), 507, 568, 125, 90, 0f, 1f, 1f),                      // into Ninja's right, above Geomancer's
        (Name("LineArcherLv02"), Name("LineThiefNinja"), 267, 348, 333, 10, 0f, 1f, 1f),                     // Archer to under Knight's base
        (Name("LineArcherSamurai"), Name("LineKnightSamurai"), 912, 348, 28, 553, 0f, 1f, 1f),               // on into Samurai's right
        (Name("LineSummonerArithmetician"), Name("LineOratorMime"), 1520, 590, 100, 189, 0f, 1f, -1f),       // up, into Arithmetician's right
        (Name("LineGeomancerBard"), Name("LineArcherNinja"), 850, 618, 609, 32, 0f, 1f, 1f),                 // over the middle, into Bard's top
        (Name("LineOratorDancer"), Name("LineTimeArithmetician"), 714, 762, 526, 10, 0f, 1f, 1f),            // straight left into Dancer's right
    };
    private static nint Name(string s) => Marshal.StringToHGlobalAnsi(s);

    // Bridges where our arrows cross other lines (Regabond 2026-12-31), as the stock layout makes its two ("Cross" /
    // "Cross2", where the Samurai lines pass under Geomancer -> Mime): a copy of its Cross piece (a 6 x 14 dark box) put
    // in the arrow layer right after the lower line, so it's drawn over that line and under the one on top, and the lower
    // line breaks either side of the upper one. Turned a quarter where the lower line runs across. tools/job_tree_arrows.py
    // finds the crossings (the layer draws its list from the file's last piece to its first; the line drawn first is the
    // lower one) and prints this table: lower arrow, the Cross's place, turned; job = the Bard / Dancer record that shows it (it goes with
    // Geomancer -> Bard or Orator -> Dancer), 0 = always.
    private static readonly nint CrossName = Name("Cross");
    private static readonly (nint lower, int x, int y, bool turned, int job)[] NewCrosses =
    {
        (Name("LineChemistMime"), 1068, 760, false, 92),     // under Orator -> Dancer
        (Name("LineChemistMime"), 1068, 614, false, 91),     // under Geomancer -> Bard
        (Name("LineSquireMime"), 1046, 760, false, 92),      // under Orator -> Dancer
        (Name("LineSquireMime"), 1046, 614, false, 91),      // under Geomancer -> Bard
        (Name("LineKnightSamurai"), 976, 760, false, 92),    // under Orator -> Dancer
        (Name("LineKnightSamurai"), 976, 614, false, 91),    // under Geomancer -> Bard
        (Name("LineArcherSamurai"), 934, 560, false, 0),    // under Monk -> Samurai
        (Name("LineArcherSamurai"), 934, 760, false, 92),    // under Orator -> Dancer
        (Name("LineArcherSamurai"), 934, 680, false, 0),    // under Geomancer -> Mime
        (Name("LineArcherSamurai"), 934, 614, false, 91),    // under Geomancer -> Bard
        (Name("LineMonkSamurai"), 956, 760, false, 92),      // under Orator -> Dancer
        (Name("LineMonkSamurai"), 956, 614, false, 91),      // under Geomancer -> Bard
        (Name("LineMonkNinja"), 605, 648, true, 0),         // under Knight -> Dragoon
        (Name("LineKnightDragoon"), 605, 680, false, 0),    // under Geomancer -> Ninja
        (Name("LineOratorDancer"), 1024, 760, true, 92),     // under Geomancer -> Mime
        (Name("LineOratorDancer"), 842, 760, true, 92),      // under Geomancer -> Dancer
        (Name("LineMysticOrator"), 1248, 614, false, 91),    // under Geomancer -> Bard
        (Name("LineWhiteOrator"), 1160, 614, false, 91),     // under Geomancer -> Bard
    };
    // a bridge over / under Geomancer -> Bard or Orator -> Dancer shows and hides with that arrow

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nojobtree.txt"))) { log("Job Tree panels: off (Tests\\nojobtree.txt).", false); return; }
        foreach (var (fn, off, orig, _) in Patches)
            if (!Same(b + fn + off, orig)) { log($"Job Tree panels: left off - unexpected bytes at 0x{fn + off:X}.", true); return; }
        foreach (var (at, orig) in HookSites)
            if (!Same(b + at, orig)) { log($"Job Tree panels: left off - unexpected bytes at 0x{at:X}.", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x400);
        if (cave == 0) { log("Job Tree panels: left off - no memory near the game's code.", true); return; }
        _b = b; _log = log; _logOn = File.Exists(Path.Combine(modDir, "Logs", "enable.txt"));
        _hideArrows = !File.Exists(Path.Combine(modDir, "Tests", "nostalearrows.txt"));
        _newArrows = !File.Exists(Path.Combine(modDir, "Tests", "nonewarrows.txt"));

        var a = new LookPoolWide.Asm(cave);
        // 1. After the tree stores its JobTree piece: copy the two boxes (rsi = tree, rdi = piece; rsp is 16-aligned here).
        nint c1 = a.Here;
        a.Raw(0x48, 0x89, 0xBE, 0x78, 0x2F, 0x00, 0x00);          // mov [rsi+0x2F78], rdi (stock)
        a.Raw(0x48, 0x83, 0xEC, 0x20);                             // sub rsp, 0x20
        a.Raw(0x48, 0x89, 0xF1);                                   // mov rcx, rsi
        a.Raw(0x48, 0x89, 0xFA);                                   // mov rdx, rdi
        a.Raw(0x48, 0xB8); a.Imm64((nint)(delegate* unmanaged<nint, nint, void>)&AddBoxes); a.Raw(0xFF, 0xD0);
        a.Raw(0x48, 0x83, 0xC4, 0x20);                             // add rsp, 0x20
        a.Jmp(b + InitPieceStoreBack);

        // 2. Slot -> node name: 20 "DarkKnight", 21 "OnionKnight"; only rax is touched (callers reuse rcx).
        nint c2 = a.Here;
        a.Raw(0x83, 0xFA, DarkKnightSlot); a.JccL(0x85, "notDk");
        a.Raw(0x48, 0xB8); a.Imm64(DarkKnightName); a.Raw(0xC3);
        a.Label("notDk");
        a.Raw(0x83, 0xFA, OnionKnightSlot); a.JccL(0x85, "notOk");
        a.Raw(0x48, 0xB8); a.Imm64(OnionKnightName); a.Raw(0xC3);
        a.Label("notOk");
        a.Raw(0x83, 0xC2, 0x4A, 0x83, 0xFA, 0x54);                 // stock
        a.Jmp(b + NodeStemBack);

        // 3. Fill a panel by its job (rdx = job record, job at +0x48; r8d = list position). The game adds 1 itself for
        //    92 / 93, so they're handed job - 0x4B. A job with no panel past the 19 list places is skipped.
        nint c3 = a.Here;
        //    Bard and Dancer: the tree shows one of the two panels by the unit's sex, and the layout's 'Bard' / 'Dancer'
        //    states hide the other panel's stock arrows by name. Our arrows into them (Geomancer -> Bard, Orator ->
        //    Dancer) aren't in those states, so the same record (job 91 = a man's tree, 92 = a woman's) hides the other
        //    one and its bridges here: off the board and not drawn, or back. rax, r10, r11 are free at the routine's entry.
        a.Raw(0x8B, 0x42, 0x48);                                   // mov eax, [rdx+0x48]
        a.Raw(0x83, 0xF8, 0x5B); a.JccL(0x84, "sexGo");            // cmp eax, 91; je go
        a.Raw(0x83, 0xF8, 0x5C); a.JccL(0x85, "sexDone");          // cmp eax, 92; jne done
        a.Label("sexGo");
        a.Raw(0x49, 0xBB); a.Imm64(SexArrows);                     // mov r11, SexArrows (rows {node, x, job})
        a.Label("sexRow");
        a.Raw(0x4D, 0x8B, 0x13);                                   // mov r10, [r11]
        a.Raw(0x4D, 0x85, 0xD2); a.JccL(0x84, "sexDone");          // test r10, r10; jz done
        a.Raw(0x41, 0x8B, 0x43, 0x0C);                             // mov eax, [r11+12] (the job that shows it)
        a.Raw(0x3B, 0x42, 0x48); a.JccL(0x85, "sexOff");           // cmp eax, [rdx+0x48]; jne off
        a.Raw(0x41, 0x8B, 0x43, 0x08); a.JmpL("sexSet");           // eax = its x (show)
        a.Label("sexOff"); a.Raw(0x31, 0xC0);                      // xor eax, eax (hide)
        a.Label("sexSet"); SetArrow(a, "s");
        a.Raw(0x49, 0x83, 0xC3, 0x10); a.JmpL("sexRow");           // add r11, 16
        a.Label("sexDone");
        a.Raw(0x8B, 0x42, 0x48);                                   // mov eax, [rdx+0x48]
        a.Raw(0x44, 0x8D, 0x50, 0xB6);                             // lea r10d, [rax-0x4A]
        a.Raw(0x41, 0x83, 0xFA, 0x11); a.JccL(0x86, "gen");        // cmp r10d, 17; jbe gen (74..91)
        a.Raw(0x3D, 0x5C, 0, 0, 0); a.JccL(0x84, "late");          // cmp eax, 0x5C; je late
        a.Raw(0x3D, 0x5D, 0, 0, 0); a.JccL(0x84, "late");          // cmp eax, 0x5D; je late
        a.Raw(0x3D, 0xA0, 0, 0, 0); a.JccL(0x84, "dk");            // cmp eax, 0xA0; je dk
        a.Raw(0x3D, 0xA1, 0, 0, 0); a.JccL(0x84, "ok");            // cmp eax, 0xA1; je ok
        a.Raw(0x41, 0x83, 0xF8, 0x13); a.JccL(0x82, "go");         // cmp r8d, 19; jb go
        a.Raw(0xC3);                                               // ret: no panel for it
        a.Label("gen"); a.Raw(0x45, 0x89, 0xD0); a.JmpL("go");                  // mov r8d, r10d
        a.Label("late"); a.Raw(0x44, 0x8D, 0x40, 0xB5); a.JmpL("go");           // lea r8d, [rax-0x4B]
        a.Label("dk"); a.Raw(0x41, 0xB8, DarkKnightSlot, 0, 0, 0); a.JmpL("lv");
        a.Label("ok"); a.Raw(0x41, 0xB8, OnionKnightSlot, 0, 0, 0);
        // An unlocked hidden job not yet played is level 0, which the panel prints as "Lv. Lv. --" (text 0x9D in the
        // number's place); the game's own jobs are at least 1 once unlocked, so it's shown as 1 (state +0x84 0 = unlocked).
        a.Label("lv");
        a.Raw(0x83, 0xBA, 0x84, 0x00, 0x00, 0x00, 0x00); a.JccL(0x85, "go");   // cmp dword [rdx+0x84], 0; jne go
        a.Raw(0x83, 0x7A, 0x44, 0x01); a.JccL(0x8D, "go");                     // cmp dword [rdx+0x44], 1; jge go
        a.Raw(0xC7, 0x42, 0x44, 0x01, 0x00, 0x00, 0x00);                       // mov dword [rdx+0x44], 1
        a.Label("go");
        a.Raw(0x48, 0x89, 0x5C, 0x24, 0x08, 0x48, 0x89, 0x74, 0x24, 0x10, 0x48, 0x89, 0x7C, 0x24, 0x18);   // stock
        a.Jmp(b + PopulateBack);

        // 4. Confirm on a tree panel: Dark Knight / Onion Knight have no place on the job screen's first page, so the
        //    unit's current job (or Squire) is chosen instead.
        nint c4 = a.Here;
        a.Raw(0x8B, 0x83, 0xC8, 0x2F, 0x00, 0x00);                 // mov eax, [rbx+0x2FC8] (stock)
        a.Raw(0x83, 0xF8, DarkKnightSlot); a.JccL(0x8C, "cOk");    // cmp eax, 20; jl done
        a.Raw(0x8B, 0x83, 0xCC, 0x2F, 0x00, 0x00);                 // mov eax, [rbx+0x2FCC] (the unit's own job's panel)
        a.Raw(0x83, 0xF8, DarkKnightSlot); a.JccL(0x82, "cOk");    // cmp eax, 20; jb done (0..19)
        a.Raw(0x31, 0xC0);                                         // xor eax, eax
        a.Label("cOk");
        a.Jmp(b + ConfirmBack);

        // 5. Job Help art: "hidden" for a job outside 74..93, except 160 / 161 (they have art).
        nint c5 = a.Here;
        a.Raw(0x8B, 0x03);                                         // mov eax, [rbx]
        a.Raw(0x3D, 0xA0, 0, 0, 0); a.JccL(0x84, "art");           // cmp eax, 0xA0; je art
        a.Raw(0x3D, 0xA1, 0, 0, 0); a.JccL(0x84, "art");           // cmp eax, 0xA1; je art
        a.Raw(0x83, 0xE8, 0x4A, 0x83, 0xF8, 0x13, 0x0F, 0x97, 0xC0);   // stock: sub eax,0x4A; cmp eax,0x13; seta al
        a.Jmp(b + ArtHiddenBack);
        a.Label("art"); a.Raw(0x30, 0xC0);                         // xor al, al (shown)
        a.Jmp(b + ArtHiddenBack);
        a.Done();

        foreach (var (fn, off, _, patched) in Patches) LookPoolWide.Write(b + fn + off, patched);
        LookPoolWide.JumpTo(b + InitPieceStore, 7, c1);
        LookPoolWide.JumpTo(b + NodeStem, 6, c2);
        LookPoolWide.JumpTo(b + Populate, 15, c3);
        LookPoolWide.JumpTo(b + Confirm, 6, c4);
        LookPoolWide.JumpTo(b + ArtHidden, 11, c5);
        log("Job Tree panels: Dark Knight and Onion Knight get panels on the Job Tree.", false);
    }

    // Pieces shown by the unit's sex, filled when the tree is built: 16-byte rows {node, x, the job (91 / 92) whose record
    // shows it}, ended by a zero node. Geomancer -> Bard, Orator -> Dancer and their bridges.
    private const int SexRows = 24;
    private static readonly nint SexArrows = AllocZeroed(16 * (SexRows + 1));
    private static int _sexCount;
    private static void AddSexPiece(nint node, int x, int job)
    {
        if (_sexCount >= SexRows) return;
        nint row = SexArrows + 16 * _sexCount++;
        *(nint*)row = node; *(int*)(row + 8) = x; *(int*)(row + 12) = job;
    }
    private static nint AllocZeroed(int n) { nint p = Marshal.AllocHGlobal(n); for (int i = 0; i < n; i++) *(byte*)(p + i) = 0; return p; }

    /// <summary>r10 = arrow node (0 = skip), eax = its x to show it, 0 to hide it (moved off the board, not drawn).</summary>
    private static void SetArrow(LookPoolWide.Asm a, string tag)
    {
        a.Raw(0x4D, 0x85, 0xD2); a.JccL(0x84, tag + "Skip");                       // test r10, r10; jz skip
        a.Raw(0x85, 0xC0); a.JccL(0x84, tag + "Off");                              // test eax, eax; jz off
        a.Raw(0x41, 0x89, 0x42, 0x38);                                             // mov [r10+0x38], eax
        a.Raw(0x41, 0xC6, 0x82, 0x90, 0, 0, 0, 1); a.JmpL(tag + "Dirty");          // visible = 1
        a.Label(tag + "Off");
        a.Raw(0x41, 0xC7, 0x42, 0x38); a.Raw(BitConverter.GetBytes(OffBoard));    // mov dword [r10+0x38], OffBoard
        a.Raw(0x41, 0xC6, 0x82, 0x90, 0, 0, 0, 0);                                 // visible = 0
        a.Label(tag + "Dirty");
        a.Raw(0x41, 0xC6, 0x82, 0x95, 0, 0, 0, 1);                                 // dirty = 1
        a.Label(tag + "Skip");
    }

    private static bool Same(nint at, byte[] orig)
    {
        for (int i = 0; i < orig.Length; i++) if (*(byte*)(at + i) != orig[i]) return false;
        return true;
    }

    /// <summary>A game string (16 bytes) made from an ANSI name, used by <paramref name="use"/>, then let go.</summary>
    private static nint WithString(nint name, Func<nint, nint> use)
    {
        byte* s = stackalloc byte[16];
        for (int i = 0; i < 16; i++) s[i] = 0;
        ((delegate* unmanaged<nint, nint, nint>)(_b + StringMake))((nint)s, name);
        nint r = use((nint)s);
        uint number = *(uint*)(s + 8);
        if (number != 0) ((delegate* unmanaged<nint, uint, int>)(_b + StringRelease))(*(nint*)(_b + StringPool), number);
        return r;
    }

    [UnmanagedCallersOnly]
    private static void AddBoxes(nint tree, nint piece)
    {
        try
        {
            if (tree == 0 || piece == 0) return;
            nint layouts = *(nint*)(tree + TreeLayouts);
            if (layouts == 0) return;
            nint boxes = piece + PieceTree;
            var named = (delegate* unmanaged<nint, nint, nint>)(_b + BoxNamed);
            nint model = WithString(SquireName, s => named(boxes, s));
            if (model == 0 || *(int*)(model + BoxKind) != ReferenceKind || *(nint*)(model + BoxParent) == 0)
            {
                if (_logOn) _log?.Invoke("Job Tree panels: the tree has no Squire box to copy; no panels added.", true);
                return;
            }
            nint layer = *(nint*)(model + BoxParent);
            int made = 0;
            foreach (var (name, x, y) in new[] { (DarkKnightName, DarkKnightX, DarkKnightY), (OnionKnightName, OnionKnightX, OnionKnightY) })
            {
                if (WithString(name, s => named(boxes, s)) != 0) continue;      // already there (tree built again)
                nint box = ((delegate* unmanaged<nint, nint, byte, nint>)(_b + PieceCopy))(layouts, model, 0);
                if (box == 0) { if (_logOn) _log?.Invoke("Job Tree panels: a box copy wasn't made.", true); return; }
                WithString(name, s => { ((delegate* unmanaged<nint, nint, nint>)(_b + StringAssign))(box + BoxName, s); return 0; });
                ((delegate* unmanaged<nint, int, int, void>)(_b + PieceMove))(box, x, y);
                ((delegate* unmanaged<nint, nint, nint, void>)(_b + PieceAdd))(layer, box, model);
                made++;
            }
            int arrows = 0;
            if (_newArrows && WithString(NewArrows[0].name, s => named(boxes, s)) == 0)
            {   // a new tree: the rows of the last one point at its pieces, gone now
                for (int i = 0; i < 16 * (SexRows + 1); i++) *(byte*)(SexArrows + i) = 0;
                _sexCount = 0;
            }
            if (_newArrows)
                foreach (var (name, modelName, x, y, w, h, rot, sx, sy) in NewArrows)
                {
                    if (WithString(name, s => named(boxes, s)) != 0) continue;   // already there (tree built again)
                    nint from = WithString(modelName, s => named(boxes, s));
                    if (from == 0 || *(nint*)(from + BoxParent) == 0) continue;
                    int kind = *(int*)(from + BoxKind);
                    if (kind != ReferenceKind && kind != 9) continue;
                    nint arrow = ((delegate* unmanaged<nint, nint, byte, nint>)(_b + PieceCopy))(layouts, from, 0);
                    if (arrow == 0) continue;
                    WithString(name, s => { ((delegate* unmanaged<nint, nint, nint>)(_b + StringAssign))(arrow + BoxName, s); return 0; });
                    ((delegate* unmanaged<nint, int, int, void>)(_b + NodeSize))(arrow, w, h);
                    ((delegate* unmanaged<nint, int, int, void>)(_b + PieceMove))(arrow, x, y);
                    ((delegate* unmanaged<nint, float, float, void>)(_b + NodeScale))(arrow, sx, sy);
                    *(float*)(arrow + NodeRotation) = rot;
                    *(byte*)(arrow + BoxVisible) = 1;
                    *(byte*)(arrow + BoxDirty) = 1;
                    ((delegate* unmanaged<nint, nint, nint, void>)(_b + PieceAdd))(*(nint*)(from + BoxParent), arrow, from);
                    if (name == NewArrows[7].name) AddSexPiece(arrow, x, 91);
                    if (name == NewArrows[8].name) AddSexPiece(arrow, x, 92);
                    arrows++;
                }
            int bridges = 0;
            nint cross = _newArrows && arrows > 0 ? WithString(CrossName, s => named(boxes, s)) : 0;
            if (cross != 0 && *(int*)(cross + BoxKind) == ReferenceKind && *(nint*)(cross + BoxParent) != 0)
                foreach (var (lower, x, y, turned, job) in NewCrosses)
                {
                    nint under = WithString(lower, s => named(boxes, s));
                    if (under == 0 || *(nint*)(under + BoxParent) != *(nint*)(cross + BoxParent)) continue;
                    nint bridge = ((delegate* unmanaged<nint, nint, byte, nint>)(_b + PieceCopy))(layouts, cross, 0);
                    if (bridge == 0) continue;
                    ((delegate* unmanaged<nint, int, int, void>)(_b + PieceMove))(bridge, x, y);
                    *(float*)(bridge + NodeRotation) = turned ? Quarter : 0f;
                    *(byte*)(bridge + BoxVisible) = 1;
                    *(byte*)(bridge + BoxDirty) = 1;
                    ((delegate* unmanaged<nint, nint, nint, void>)(_b + PieceAdd))(*(nint*)(under + BoxParent), bridge, under);
                    if (job != 0) AddSexPiece(bridge, x, job);
                    bridges++;
                }
            int hidden = 0;
            if (_hideArrows)
                foreach (var name in StaleArrows)
                {
                    nint arrow = WithString(name, s => named(boxes, s));
                    if (arrow == 0 || (*(int*)(arrow + BoxKind) != ReferenceKind && *(int*)(arrow + BoxKind) != 9)) continue;
                    *(byte*)(arrow + BoxVisible) = 0;
                    ((delegate* unmanaged<nint, int, int, void>)(_b + PieceMove))(arrow, OffBoard, OffBoard);   // also moved away
                    *(byte*)(arrow + BoxDirty) = 1;
                    hidden++;
                }
            if (_logOn && made + arrows + bridges + hidden > 0)
                _log?.Invoke($"Job Tree panels: {made} panel(s) added, {arrows} arrow(s) added, {bridges} bridge(s), {hidden} stale arrow(s) hidden.", false);
        }
        catch { }
    }
}
