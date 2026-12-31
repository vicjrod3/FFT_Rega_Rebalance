using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>N6 E14 (research/encounters_n6.md; Regabond picked it 2026-12-31): every look the pool can hold (15) draws
/// in HD with its own sheet and portrait, so random battles can field more distinct enemy looks. A research build:
/// off unless Tests\hdlooks.txt exists, and untested in game.
/// <para>Stock: only look pool records 0..9 own an HD sheet group; records 10..14 carry sheet word 17 and are cut from
/// record 9's sheet (scrambled sprites), and show the face of sprite 10+ (skeewirt/fft-tic-reference, CC BY 4.0:
/// HdLayerUnitSheetsAreTenFixedGroups, WordSeventeensArithmeticReachesNewSheetGroups, LooksPastTenShowThePoolNumbersFace,
/// EntryUnitsShareADistinctLookBudget). This follows the reference's tested recipe, for 5 new groups:</para>
/// <list type="bullet">
/// <item>The 20 HD sheet groups (0x5298 bytes each) move to our memory with room for 25: 43 operands, 3 end pointers,
/// 3 counts. Groups already built by the game's static initializer are copied; groups 20..24 are built by calling the
/// game's own constructor. Record 10 + k draws through group 20 + k (draw ids 10371 + 16k, HD slots 379 + 16k).</item>
/// <item>The texture pass's slot cap 378 -> 458; its stack mark loop skips the new slots (it would write past its
/// 380-entry table).</item>
/// <item>Word 17's four range tests also accept the new groups' values (112..191).</item>
/// <item>The word-17 draw case picks group 20 + k and its draw ids for records 10..14; the scene-unit build stores each
/// record's sheet entry in our table; the sheet binder reads it from there.</item>
/// <item>The pool face table moves to 15 entries, and its ten readers' "below 10" tests become "below 15".</item>
/// <item>Random battles (scene variable 57 between 1 and 8): the enemy look budget gets +5 (4 -> 9), capped at 9;
/// the unit budget (11) is unchanged. Story battles keep 9 looks.</item>
/// </list>
/// Every site is checked against the stock bytes first: any mismatch (another mod's patch, a game update) leaves
/// everything stock, with a log line. Nothing runs per frame on our side: all of it is code and data the game runs.
/// The battle capture (save and resume) copies the first 10 face values to and from our table; records 10..14 aren't in
/// the capture, so they may show a wrong portrait after a resume.</summary>
internal static unsafe class LookPoolWide
{
    public static bool On { get; private set; }

    private const int OldGroups = 0x2EA63E0, GroupSize = 0x5298, StockCount = 20, NewCount = 25;
    private const int OldFace = 0x37A59E0, FaceCount = 15;
    private const int EntryFee0 = 0x2E7FEE0;      // record 9's sheet entry (g_HdSheetEntryBySlot slot 29)
    private const int ClaimClut = 0x41E448, Construct = 0x3D0D4C;

    // (site, instruction length, rip-relative, old target): operands into the group array. Kind E = its end pointer.
    private static readonly (int at, int len, bool rip, int target, char kind)[] GroupSites =
    {
        (0xf09e, 7, true, 0x2EA63E0, 'G'), (0xd2a35, 7, true, 0x2EA63E0, 'G'), (0xd2a4f, 7, true, 0x2EA63E0, 'G'), (0x1e756a, 7, true, 0x2EA63E0, 'G'),
        (0x1e7579, 7, true, 0x2F0D7C0, 'E'), (0x415f72, 7, true, 0x2EA63E0, 'G'), (0x415fec, 7, true, 0x2F0D7C0, 'E'), (0x41627c, 7, true, 0x2EA63E0, 'G'),
        (0x416318, 7, true, 0x2EA63E0, 'G'), (0x4163ec, 7, true, 0x2EA63E4, 'G'), (0x4164f5, 7, true, 0x2EA63E4, 'G'), (0x416519, 7, true, 0x2EA63E0, 'G'),
        (0x4165e1, 7, true, 0x2EA63E0, 'G'), (0x416647, 7, true, 0x2EA63E0, 'G'), (0x41683e, 7, true, 0x2EA63E0, 'G'), (0x4190f7, 7, true, 0x2EF3AC8, 'G'),
        (0x419109, 7, true, 0x2EF8D60, 'G'), (0x419110, 7, true, 0x2EFDFF8, 'G'), (0x419f0d, 7, true, 0x2EF3AC8, 'G'), (0x419f1f, 7, true, 0x2EF8D60, 'G'),
        (0x419f26, 7, true, 0x2EFDFF8, 'G'), (0x41afca, 7, true, 0x2EA63E0, 'G'), (0x41b022, 7, true, 0x2EAB678, 'G'), (0x41b058, 7, true, 0x2F03290, 'G'),
        (0x41b091, 7, true, 0x2F08528, 'G'), (0x41b0bf, 7, true, 0x2EB0910, 'G'), (0x41b0f8, 7, true, 0x2EB5BA8, 'G'), (0x41b160, 7, true, 0x2EA63E0, 'G'),
        (0x41b222, 7, true, 0x2EEE830, 'G'), (0x41b444, 7, true, 0x2EF3AC8, 'G'), (0x41b456, 7, true, 0x2EF8D60, 'G'), (0x41b45d, 7, true, 0x2EFDFF8, 'G'),
        (0x41cb8c, 7, true, 0x2EEE830, 'G'), (0x41d743, 8, false, 0x2EA6C0C, 'G'), (0x41d77b, 8, false, 0x2EABE24, 'G'), (0x41d7b6, 8, false, 0x2F031BC, 'G'),
        (0x41d7f1, 8, false, 0x2F083D4, 'G'), (0x41d829, 8, false, 0x2EB103C, 'G'), (0x41d861, 8, false, 0x2EB6254, 'G'), (0x41d8c1, 8, false, 0x2EBB844, 'G'),
        (0x41d925, 8, false, 0x2EE9F9C, 'G'), (0x41d95f, 8, false, 0x2EEE95C, 'G'), (0x41db00, 8, false, 0x2EEE95C, 'G'), (0x41e459, 7, true, 0x2EA63E0, 'G'),
        (0x41e3d8, 7, true, 0x2EA63F4, 'G'), (0x60fdc7, 7, true, 0x2F0D7C0, 'E'),
    };
    // the counts 20: ConstructAll, ClearUsedMarks, DestroyAll (the immediate's own address)
    private static readonly int[] CountImms = { 0xF0A6, 0x41E3E1, 0x60FDC3 };
    private static readonly (int at, int len, bool rip)[] FaceSites =
    {
        (0x1f3902, 7, false), (0x210c83, 7, true), (0x214168, 8, false), (0x215093, 7, false), (0x21567c, 7, false), (0x21fd29, 7, false),
        (0x22197d, 8, false), (0x22992c, 8, false), (0x26e88b, 7, false), (0x26e9bb, 7, false), (0x2e0536, 8, false), (0x339789, 7, false), (0x398dfa, 7, false),
    };
    // BattleCapture_CopyFaceValues (0x304BEC): the ten face values to / from the battle capture (save and resume);
    // (site, length, offset into the table, opcode byte to put at +1 or 0). movaps needs 16-byte alignment, which our
    // table doesn't have, so the two movaps become movups (same length). Without this a battle resumed from its
    // autosave restored the faces into the old table and showed blank portraits (2026-12-31).
    private static readonly (int at, int len, int off, byte op)[] CaptureSites =
    {
        (0x304c1e, 7, 0x00, 0x11), (0x304c29, 7, 0x10, 0x11), (0x304c35, 8, 0x20, 0),   // restore: capture -> table
        (0x304cbb, 7, 0x00, 0x10), (0x304cc5, 7, 0x10, 0x10), (0x304cd0, 8, 0x20, 0),   // save: table -> capture
    };
    // "cmp pool, 10" in the ten face readers: (site, length); the immediate is the last byte
    private static readonly (int at, int len)[] FaceTests =
    {
        (0x1f38fc, 4), (0x214162, 4), (0x21508d, 4), (0x215676, 4), (0x21fd1b, 3), (0x22196d, 4), (0x229926, 4), (0x2e0530, 4), (0x33977c, 4), (0x398ded, 4),
    };

    // stock bytes of every rewritten code range
    private static readonly (int at, string hex)[] Stock =
    {
        (0x4161E5, "41 81 F8 7A 01 00 00"),                                   // texture pass slot cap 378
        (0x415EC7, "81 39 00 08 00 00 7C 0E 48 63 01 C7 84 85 40 E0 FF FF 01 00 00 00"), // mark loop
        (0x25DF68, "8D 82 ED D7 FF FF 3B C1 77 1B"),                          // HdQuad_CopyFromDrawQuad word-17 test
        (0x41B17A, "44 8D B9 ED D7 FF FF 45 3B F8 77 66"),                    // HdLayer_ResolveQuadTexture
        (0x4163B5, "41 8D 80 F5 FE FF FF 41 3B C3 0F 87 83 00 00 00"),        // HdLayer_BuildTextures
        (0x41D8D6, "41 8D 82 F5 FE FF FF 41 3B C1 77 55"),                    // HdLayer_BindSheetTexture
        (0x41D92D, "43 8B 84 8B E0 FE E7 02 EB 3D"),                          // its sheet entry read
        (0x26184B, "83 3D 8E E6 C1 02 FF 44 8D 6F FC"),                       // word-17 draw case
        (0x26185C, "0F B7 53 16 41 8B CD E8 E0 CB 1B 00 4C 8B 4C 24 28 05 13 28 00 00 44 8A 95 A0 01 00 00 89 43 30 E9 D2 00 00 00"),
        (0x26F000, "41 83 FF 09 75 22 B8 A9 00 00 00 66 3B E8 77 3E 48 0F BF C5 8B 8C 87 F0 51 71 00"), // scene-unit build entry store
        (0x271385, "89 4C 24 58 8D 41 07"),                                   // look / unit budget store
    };

    [DllImport("kernel32.dll")] private static extern nint VirtualAlloc(nint addr, nuint size, uint type, uint protect);
    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint a, nint size, uint prot, out uint old);
    [UnmanagedFunctionPointer(CallingConvention.Winapi)] private delegate nint ConstructFn(nint group);

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (!File.Exists(Path.Combine(modDir, "Tests", "hdlooks.txt"))) return;
        string? bad = Check(b);
        if (bad != null) { log($"HD looks (test): left off - {bad} isn't the stock code (another mod or a game update).", true); return; }

        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50); // SizeOfImage
        const int groupsBytes = NewCount * GroupSize;
        const int dataBytes = groupsBytes + 0x1000;            // groups, then face table and sheet entries
        const int totalBytes = dataBytes + 0x1000;             // then the code
        nint mem = AllocNear(b, imageSize, totalBytes);
        if (mem == 0) { log("HD looks (test): left off - no memory near the game's code.", true); return; }
        nint groups = mem, face = mem + groupsBytes, entries = face + 0x80, cave = mem + dataBytes;
        if ((long)(mem + totalBytes - b) > int.MaxValue) { log("HD looks (test): left off - memory too far from the game.", true); return; }

        // groups: copy the built ones, build the new ones (or let the static initializer build all 25 if it hasn't run)
        bool built = *(uint*)(b + OldGroups + 0xA90 + 8) == 0x3F800000; // group 0's first texture object holds 1.0 once built
        if (built)
        {
            Buffer.MemoryCopy((void*)(b + OldGroups), (void*)groups, groupsBytes, StockCount * GroupSize);
            var ctor = Marshal.GetDelegateForFunctionPointer<ConstructFn>(b + Construct);
            for (int g = StockCount; g < NewCount; g++) ctor(groups + g * GroupSize);
        }
        for (int i = 0; i < 10; i++) ((int*)face)[i] = *(int*)(b + OldFace + 4 * i);
        for (int i = 10; i < FaceCount; i++) ((int*)face)[i] = 0;
        for (int i = 0; i < 5; i++) ((int*)entries)[i] = -1;

        // operands
        foreach (var s in GroupSites)
        {
            nint newTarget = s.kind == 'E' ? groups + NewCount * GroupSize : groups + (s.target - OldGroups);
            SetDisp(b, s.at, s.len, s.rip, newTarget);
        }
        foreach (int at in CountImms) Write(b + at, new[] { (byte)NewCount });
        foreach (var s in FaceSites)
        {
            nint copy = s.rip ? 0 : PrestigeLooks.FaceStoreCopy(s.at);
            if (copy != 0 && *(byte*)(b + s.at) == 0xE9) Write(copy + s.len - 4, BitConverter.GetBytes(checked((int)((long)face - (long)b))));
            else SetDisp(b, s.at, s.len, s.rip, face);
        }
        foreach (var t in FaceTests) Write(b + t.at + t.len - 1, new[] { (byte)FaceCount });
        foreach (var c in CaptureSites)
        {
            if (c.op != 0) Write(b + c.at + 1, new[] { c.op });
            SetDisp(b, c.at, c.len, true, face + c.off);
        }

        // texture pass: slot cap 378 -> 458; the mark loop marks only slots 0..378
        Write(b + 0x4161E5 + 3, BitConverter.GetBytes(378 + 16 * (NewCount - StockCount)));
        Write(b + 0x415EC7, new byte[] { 0x8B, 0x01, 0x2D, 0x00, 0x08, 0x00, 0x00, 0x3D, 0x7B, 0x01, 0x00, 0x00, 0x73, 0x08,
                                          0xC7, 0x44, 0x85, 0x40, 0x01, 0x00, 0x00, 0x00 });

        var a = new Asm(cave);
        // word-17 range tests: accept 0..15 (stock) and 112..191 (groups 20..24)
        RangeCave(a, b, 0x25DF68, 10, new byte[] { 0x8D, 0x82, 0xED, 0xD7, 0xFF, 0xFF, 0x3B, 0xC1 }, false, b + 0x25DF72, b + 0x25DF8D);
        RangeCave(a, b, 0x41B17A, 12, new byte[] { 0x44, 0x8D, 0xB9, 0xED, 0xD7, 0xFF, 0xFF, 0x45, 0x3B, 0xF8 }, true, b + 0x41B186, b + 0x41B1EC);
        RangeCave(a, b, 0x4163B5, 16, new byte[] { 0x41, 0x8D, 0x80, 0xF5, 0xFE, 0xFF, 0xFF, 0x41, 0x3B, 0xC3 }, false, b + 0x4163C5, b + 0x416448);
        RangeCave(a, b, 0x41D8D6, 12, new byte[] { 0x41, 0x8D, 0x82, 0xF5, 0xFE, 0xFF, 0xFF, 0x41, 0x3B, 0xC1 }, false, b + 0x41D8E2, b + 0x41D937);

        // sheet binder: groups 20+ (r9 = group - 13 >= 7) take their entry from our table
        {
            nint at = a.Here;
            a.Raw(0x49, 0x83, 0xF9, 0x07);                  // cmp r9, 7
            a.JccL(0x83, "ours");                            // jae
            a.Raw(0x43, 0x8B, 0x84, 0x8B, 0xE0, 0xFE, 0xE7, 0x02); // mov eax, [r11 + r9*4 + FEE0] (stock)
            a.Jmp(b + 0x41D974);
            a.Label("ours");
            a.RipLea(0x48, 0x8D, 0x05, entries);             // lea rax, [entries]
            a.Raw(0x42, 0x8B, 0x44, 0x88, 0xE4);             // mov eax, [rax + r9*4 - 28]
            a.Jmp(b + 0x41D974);
            a.Done();
            JumpTo(b + 0x41D92D, 10, at);
        }
        // word-17 draw case: records 10..14 claim a palette entry in group 20 + k and draw with ids 10371 + 16k
        {
            nint at = a.Here;
            a.Raw(0x0F, 0xB6, 0x46, 0x09);                  // movzx eax, byte [rsi+9] (pool)
            a.Raw(0x83, 0xF8, 0x0A);                         // cmp eax, 10
            a.JccL(0x83, "ours");
            a.RipCmpM1(b + EntryFee0);                       // cmp dword [FEE0], -1 (stock)
            a.Raw(0x44, 0x8D, 0x6F, 0xFC);                   // lea r13d, [rdi-4] (stock)
            a.Jcc(0x84, b + 0x261953);
            a.Jmp(b + 0x26185C);
            a.Label("ours");
            a.Raw(0x83, 0xE8, 0x0A);                         // sub eax, 10
            a.Raw(0x83, 0xF8, 0x05);                         // cmp eax, 5
            a.JccL(0x83, "fail");
            a.RipLea(0x48, 0x8D, 0x0D, entries);             // lea rcx, [entries]
            a.Raw(0x83, 0x3C, 0x81, 0xFF);                   // cmp dword [rcx + rax*4], -1
            a.JccL(0x84, "fail");
            a.Raw(0x44, 0x8B, 0xE8);                         // mov r13d, eax (k)
            a.Raw(0x0F, 0xB7, 0x53, 0x16);                   // movzx edx, word [rbx+0x16]
            a.Raw(0x8D, 0x48, 0x14);                         // lea ecx, [rax+20]
            a.Raw(0x48, 0xB8); a.Imm64(b + ClaimClut);       // mov rax, HdSheetGroup_ClaimClutEntry
            a.Raw(0xFF, 0xD0);                               // call rax
            a.Raw(0x4C, 0x8B, 0x4C, 0x24, 0x28);             // mov r9, [rsp+0x28] (stock)
            a.Raw(0x41, 0xC1, 0xE5, 0x04);                   // shl r13d, 4
            a.Raw(0x41, 0x03, 0xC5);                         // add eax, r13d
            a.Raw(0x05, 0x83, 0x28, 0x00, 0x00);             // add eax, 10371
            a.Raw(0x41, 0xBD, 0x0D, 0x00, 0x00, 0x00);       // mov r13d, 13 (as stock)
            a.Raw(0x44, 0x8A, 0x95, 0xA0, 0x01, 0x00, 0x00); // mov r10b, [rbp+0x1a0] (stock)
            a.Raw(0x89, 0x43, 0x30);                         // mov [rbx+0x30], eax
            a.Jmp(b + 0x261953);
            a.Label("fail");
            a.Raw(0x41, 0xBD, 0x0D, 0x00, 0x00, 0x00);       // mov r13d, 13
            a.Jmp(b + 0x261953);
            a.Done();
            JumpTo(b + 0x26184B, 11, at);
        }
        // scene-unit build: store the HD sheet entry of records 10..14 in our table (stock does record 9 only)
        {
            nint at = a.Here;
            a.Raw(0x41, 0x83, 0xFF, 0x09);                   // cmp r15d, 9
            a.Jcc(0x84, b + 0x26F006);                       // je: stock record 9
            a.Raw(0x41, 0x83, 0xFF, 0x0A);                   // cmp r15d, 10
            a.Jcc(0x82, b + 0x26F028);                       // jb: stock records 0..8
            a.Raw(0x41, 0x83, 0xFF, 0x0E);                   // cmp r15d, 14
            a.Jcc(0x87, b + 0x26F028);                       // ja: stock
            a.Raw(0x66, 0x81, 0xFD, 0xA9, 0x00);             // cmp bp, 0xa9
            a.Jcc(0x87, b + 0x26F04E);
            a.Raw(0x48, 0x0F, 0xBF, 0xC5);                   // movsx rax, bp
            a.Raw(0x8B, 0x8C, 0x87, 0xF0, 0x51, 0x71, 0x00); // mov ecx, [rdi + rax*4 + hd_entry_by_shape]
            a.Raw(0x83, 0xF9, 0xFF);                         // cmp ecx, -1
            a.Jcc(0x84, b + 0x26F04E);
            a.Raw(0x52);                                     // push rdx
            a.RipLea(0x48, 0x8D, 0x15, entries);             // lea rdx, [entries]
            a.Raw(0x44, 0x89, 0xF8);                         // mov eax, r15d
            a.Raw(0x89, 0x4C, 0x82, 0xD8);                   // mov [rdx + rax*4 - 40], ecx
            a.Raw(0x5A);                                     // pop rdx
            a.Jmp(b + 0x26F04E);
            a.Done();
            JumpTo(b + 0x26F000, 6, at);
        }
        // look budget: random battles (budget 1..8) +5, capped at 9; the unit budget (computed first) is unchanged
        {
            nint at = a.Here;
            a.Raw(0x8D, 0x41, 0x07);                         // lea eax, [rcx+7] (stock unit budget)
            a.Raw(0x83, 0xF9, 0x09);                         // cmp ecx, 9
            a.JccL(0x83, "keep");
            a.Raw(0x85, 0xC9);                               // test ecx, ecx
            a.JccL(0x84, "keep");
            a.Raw(0x83, 0xC1, 0x05);                         // add ecx, 5
            a.Raw(0x83, 0xF9, 0x09);                         // cmp ecx, 9
            a.JccL(0x86, "keep");
            a.Raw(0xB9, 0x09, 0x00, 0x00, 0x00);             // mov ecx, 9
            a.Label("keep");
            a.Raw(0x89, 0x4C, 0x24, 0x58);                   // mov [rsp+0x58], ecx (stock)
            a.Jmp(b + 0x27138C);
            a.Done();
            JumpTo(b + 0x271385, 7, at);
        }
        On = true;
        log($"HD looks (test): ON - look pool records 10..14 draw from their own HD sheets; random battles allow 9 enemy looks " +
            $"(groups {(built ? "copied" : "built by the game")}, memory at +0x{(long)(mem - b):X}).", false);
    }

    private static void RangeCave(Asm a, nint b, int site, int len, byte[] leaCmp, bool r15, nint inside, nint outside)
    {
        nint at = a.Here;
        a.Raw(leaCmp);                                       // stock lea + cmp against 15
        a.Jcc(0x86, inside);                                 // jbe: stock range
        if (r15) { a.Raw(0x41, 0x83, 0xFF, 0x70); a.Jcc(0x82, outside); a.Raw(0x41, 0x81, 0xFF, 0xBF, 0x00, 0x00, 0x00); }
        else { a.Raw(0x83, 0xF8, 0x70); a.Jcc(0x82, outside); a.Raw(0x3D, 0xBF, 0x00, 0x00, 0x00); }
        a.Jcc(0x87, outside);
        a.Jmp(inside);
        a.Done();
        JumpTo(b + site, len, at);
    }

    private static string? Check(nint b)
    {
        foreach (var s in Stock)
        {
            byte[] want = s.hex.Split(' ').Select(x => Convert.ToByte(x, 16)).ToArray();
            for (int i = 0; i < want.Length; i++) if (*(byte*)(b + s.at + i) != want[i]) return $"0x{s.at:X}";
        }
        foreach (var s in GroupSites) if (Target(b, s.at, s.len, s.rip) != s.target) return $"0x{s.at:X}";
        foreach (var s in FaceSites)
        {   // Prestige looks may have moved a face store into its stub (a jump here); its copy is checked instead
            nint copy = s.rip ? 0 : PrestigeLooks.FaceStoreCopy(s.at);
            if (copy != 0 && *(byte*)(b + s.at) == 0xE9) { if (*(int*)(copy + s.len - 4) != OldFace) return $"0x{s.at:X}"; }
            else if (Target(b, s.at, s.len, s.rip) != OldFace) return $"0x{s.at:X}";
        }
        foreach (int at in CountImms) if (*(byte*)(b + at) != StockCount) return $"0x{at:X}";
        foreach (var t in FaceTests) if (*(byte*)(b + t.at + t.len - 1) != 10) return $"0x{t.at:X}";
        foreach (var c in CaptureSites)
            if (Target(b, c.at, c.len, true) != OldFace + c.off || *(byte*)(b + c.at + 1) != (c.len == 7 ? (c.op == 0x11 ? 0x29 : 0x28) : 0x0F))
                return $"0x{c.at:X}";
        return null;
    }

    private static long Target(nint b, int at, int len, bool rip)
    {
        int d = *(int*)(b + at + len - 4);
        return rip ? at + len + (long)d : d;
    }

    private static void SetDisp(nint b, int at, int len, bool rip, nint target)
    {
        long d = rip ? (long)target - (long)(b + at + len) : (long)target - (long)b;
        if (d < int.MinValue || d > int.MaxValue) throw new InvalidOperationException($"displacement out of range at 0x{at:X}");
        Write(b + at + len - 4, BitConverter.GetBytes((int)d));
    }

    internal static void JumpTo(nint site, int len, nint target)
    {
        var p = new byte[len];
        p[0] = 0xE9;
        BitConverter.GetBytes(checked((int)((long)target - (long)(site + 5)))).CopyTo(p, 1);
        for (int i = 5; i < len; i++) p[i] = 0x90;
        Write(site, p);
    }

    internal static void Write(nint at, byte[] bytes)
    {
        if (!VirtualProtect(at, bytes.Length, 0x40, out uint old)) throw new InvalidOperationException($"protected at 0x{at:X}");
        Marshal.Copy(bytes, 0, at, bytes.Length);
        VirtualProtect(at, bytes.Length, old, out _);
    }

    internal static nint AllocNear(nint b, int imageSize, int size)
    {
        long start = ((long)b + imageSize + 0xFFFF) & ~0xFFFFL;
        for (long p = start; p < (long)b + 0x7FF00000L - size; p += 0x10000)
        {
            nint m = VirtualAlloc((nint)p, (nuint)size, 0x3000, 0x40); // reserve + commit, execute-read-write
            if (m != 0) return m;
        }
        return 0;
    }

    /// <summary>A small x64 emitter for the stubs: raw bytes, rel32 jumps to absolute targets or labels, and rip-relative
    /// operands. Each stub ends with Done(), which resolves its labels.</summary>
    internal sealed class Asm
    {
        private readonly nint _base;
        private int _pos;
        private readonly Dictionary<string, int> _labels = new();
        private readonly List<(int at, string label)> _fix = new();
        public Asm(nint b) { _base = b; }
        public nint Here => _base + _pos;
        public void Raw(params byte[] x) { Marshal.Copy(x, 0, _base + _pos, x.Length); _pos += x.Length; }
        private void Rel32To(nint target) => Raw(BitConverter.GetBytes(checked((int)((long)target - (long)(_base + _pos + 4)))));
        public void Jmp(nint target) { Raw(0xE9); Rel32To(target); }
        public void Jcc(byte cc, nint target) { Raw(0x0F, cc); Rel32To(target); }
        public void JccL(byte cc, string l) { Raw(0x0F, cc); _fix.Add((_pos, l)); Raw(0, 0, 0, 0); }
        public void JmpL(string l) { Raw(0xE9); _fix.Add((_pos, l)); Raw(0, 0, 0, 0); }
        public void Label(string l) => _labels[l] = _pos;
        public void Imm64(nint v) => Raw(BitConverter.GetBytes((long)v));
        public void RipLea(byte rex, byte op, byte modrm, nint target) { Raw(rex, op, modrm); Rel32To(target); }
        public void RipCmpM1(nint target)
        {   // 83 3D disp32 FF: the disp counts from the end of the instruction, after the imm8
            Raw(0x83, 0x3D);
            Raw(BitConverter.GetBytes(checked((int)((long)target - (long)(_base + _pos + 5)))));
            Raw(0xFF);
        }
        public void Done()
        {
            foreach (var (at, l) in _fix)
                Marshal.Copy(BitConverter.GetBytes(_labels[l] - (at + 4)), 0, _base + at, 4);
            _fix.Clear(); _labels.Clear();
            while ((_pos & 15) != 0) Raw(0xCC);
        }
    }
}
