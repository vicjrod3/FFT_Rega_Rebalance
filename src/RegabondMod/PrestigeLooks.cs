using System;
using System.IO;
using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// B4: a unit in a prestige job gets its own sprite pair (stage 2, FFHacktics sets from art/, HD only) when its files are
/// installed, else its parent job's figure (stage 1). Both seen working in game 2026-12-31.
///
/// A generic's sprite number isn't stored: the game works it out from the job byte as job × 2 − 0x34 (+1 for women;
/// skeewirt/fft-tic-reference, GenericUnitSpriteNumberFromJob, CC BY 4.0). Prestige jobs 142, 143 and 146–148 would give
/// numbers past the sprite table (it ends at 0xD3), so the game would fall back to a default figure. Right after each place
/// reads the job byte for that sum, the job is swapped for its parent (Holy Knight → Knight, Divine Knight → Monk,
/// Machinist → Archer, Sacred Blade → Thief, Seer → Arithmetician):
///   - the five look builders (0x2B573F, 0x2DB44D, 0x3009BD, 0x300F95, 0x32ABEA), the women's and the men's sum each;
///   - Unit_GetSpriteSetId (0x2C0833);
///   - Unit_ResolvePreviewShape (0x278EDC, a leaf: the stub changes only r8 and the flags, like the code it replaces).
/// Each stub runs the instructions it moved, so nothing else changes; only these job ids are touched. Bytes are checked
/// first (nothing is written if any site differs). Tests\noprestigelooks.txt turns it off. Once at load, nothing per frame.
/// </summary>
internal static unsafe class PrestigeLooks
{
    private static readonly (int job, int parent)[] Map =
    {
        (142, 0x4C), (143, 0x4E), (146, 0x4D), (147, 0x53), (148, 0x5A),
    };

    // B4 stage 2 (2026-12-31): own sprites from the FFHacktics sets (research/sprite_spec.md). Each prestige job gets a
    // spare sprite pair; its "look" value is the job byte that makes the game's own sum (job × 2 − 0x34, +1 for women)
    // land on that pair. Rows 87–92 are placeholders (HD entries 980–991 are copies of the Squire sheet), 93 is the
    // "dummy" row, 94 / 95 and 156 / 157 have no sheet. Pairs 94 / 95 and 156 / 157 use HD entries past the game's 2450,
    // seen loading in game 2026-12-31 (Sacred Blade's Rogue sheet, tex_2452). Tests\noownsprites2450.txt leaves those
    // two jobs on their parent's figure.
    private static readonly (int look, int sprite, int hdM, int hdW, bool robedM, bool robedW, bool past2450)[] Own =
    {
        (70, 88, -1, -1, false, false, false),        // Holy Knight: Paladin (Lijj, Twinees)
        (71, 90, -1, -1, false, false, false),        // Divine Knight: Guardian (Kagebunji, Mav, Twinees)
        (72, 92, -1, 980, false, true, false),        // Machinist: Gambler (MiKeMiTchi, Mando, R999, Mav)
        (73, 94, 2450, 2452, true, true, true),       // Sacred Blade: Rogue (R999, Lijj)
        (104, 156, 2454, 2456, true, true, true),     // Seer: Enchanter (R999, Celdia, RavenOfRazgriz)
    };
    private const int HdTable = 0x7151F0, ClassicA = 0x784690, ClassicB = 0x784BE0, Attr = 0x673300;
    private static readonly int[] PortraitTables = { 0x680070, 0x6807C0, 0x681A90, 0x6829F0, 0x683A70 };
    private const int PalSite = 0x26E7C6;                                    // CharaPalette_LoadClassic, after the file read
    private static readonly byte[] PalOrig = { 0x4C, 0x8B, 0xC7, 0x48, 0x8B, 0xD6, 0x4C, 0x2B, 0xC6 };
    private const int TeamSite = 0x26EE23, TeamYes = 0x26EECD;               // SceneUnit_BuildFromQueueEntry: generic look test
    private static readonly byte[] TeamOrig = { 0x8D, 0x45, 0xA0, 0x66, 0x83, 0xF8, 0x25, 0x0F, 0x86, 0x9D, 0x00, 0x00, 0x00 };
    private const int BattlePalSite = 0x26FE80, BattleBuf = 0xCE3250, BattleCount = 0xCE3244;  // battle loader, after its read
    private static readonly byte[] BattlePalOrig = { 0x01, 0x1D, 0xBE, 0x33, 0xA7, 0x00 };   // add [rip+..] (= 0xCE3244), ebx
    // sub_14026E838 stores the battle look's sprite byte as its face number (TIC BattleFaceIsThePoolSpriteByte); our
    // sprite numbers have no face texture (blank battle portrait, 2026-12-31), so the parent's sprite number is stored
    // until B6 adds faces.
    private static readonly int[] FaceStores = { 0x26E88B, 0x26E9BB };
    private static readonly byte[] FaceStoreOrig = { 0x89, 0x8C, 0x82, 0xE0, 0x59, 0x7A, 0x03 };   // mov [rdx+rax*4+0x37A59E0], ecx
    // B6 faces: a menu face goes sprite -> portrait code (0x683A70 menus, 0x6807C0 party list) -> face number through
    // g_SpriteIdToShape (0x7146D0) -> wldface_<number>_<08..12>. These codes map to -1 in the stock table; each new look
    // gets one, mapped to its own sprite number, whose face files tools/install_sprites.py writes. Battle and the other
    // portrait tables keep the parent's code (codes from 0x53 up are story characters to the battle readers).
    private const int SpriteIdToShape = 0x7146D0;
    private static readonly int[] FreeCodes = { 0x61, 0x62, 0x63, 0x64, 0x65, 0x66, 0x67, 0x70, 0x84, 0x8C };
    private static readonly int[] MenuPortraitTables = { 0x683A70, 0x6807C0 };
    private static readonly int[] Look = new int[5];

    // site, bytes moved (whole instructions, the job-byte read first), register the read fills (0 eax, 1 ecx, 2 edx)
    private static readonly (int at, byte[] orig, int reg)[] Sites =
    {
        (0x2B573F, new byte[] { 0x41, 0x0F, 0xB6, 0x4B, 0x02 }, 1),                                  // movzx ecx, [r11+2]
        (0x2B575E, new byte[] { 0x41, 0x0F, 0xB6, 0x43, 0x02 }, 0),                                  // movzx eax, [r11+2]
        (0x2DB44D, new byte[] { 0x41, 0x0F, 0xB6, 0x49, 0x02 }, 1),                                  // movzx ecx, [r9+2]
        (0x2DB46B, new byte[] { 0x41, 0x0F, 0xB6, 0x41, 0x02 }, 0),
        (0x3009BD, new byte[] { 0x41, 0x0F, 0xB6, 0x49, 0x02 }, 1),
        (0x3009DB, new byte[] { 0x41, 0x0F, 0xB6, 0x41, 0x02 }, 0),
        (0x300F95, new byte[] { 0x41, 0x0F, 0xB6, 0x49, 0x02 }, 1),
        (0x300FBD, new byte[] { 0x41, 0x0F, 0xB6, 0x41, 0x02 }, 0),
        (0x32ABEA, new byte[] { 0x0F, 0xB6, 0x4B, 0x02, 0xB8, 0x35, 0x00, 0x00, 0x00 }, 1),          // movzx ecx, [rbx+2]; mov eax, 0x35
        (0x32AC04, new byte[] { 0x0F, 0xB6, 0x43, 0x02, 0x8A, 0xD0 }, 0),                            // movzx eax, [rbx+2]; mov dl, al
        (0x2C0833, new byte[] { 0x0F, 0xB6, 0x50, 0x02, 0xC1, 0xE9, 0x07 }, 2),                      // movzx edx, [rax+2]; shr ecx, 7
    };
    private const int CellShape = 0x3689B3, CellGeneric = 0x3689C8;
    private static readonly byte[] CellOrig = { 0x44, 0x8A, 0x46, 0x03, 0x48, 0x8D, 0x54, 0x24, 0x41 };
    private const int Preview = 0x278EDC;
    private static readonly byte[] PreviewOrig = { 0x45, 0x0F, 0xB6, 0xC8, 0x4C, 0x8B, 0xD1 };     // movzx r9d, r8b; mov r10, rcx

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "noprestigelooks.txt"))) { log("Prestige looks: off (Tests\\noprestigelooks.txt).", false); return; }
        foreach (var (at, orig, _) in Sites)
            if (!Same(b + at, orig)) { log($"Prestige looks: left off - unexpected bytes at 0x{at:X}.", true); return; }
        if (!Same(b + Preview, PreviewOrig)) { log($"Prestige looks: left off - unexpected bytes at 0x{Preview:X}.", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x1000);
        if (cave == 0) { log("Prestige looks: left off - no memory near the game's code.", true); return; }

        var a = new LookPoolWide.Asm(cave);
        for (int m = 0; m < Map.Length; m++) Look[m] = Map[m].parent;
        string own = OwnSprites(b, modDir, a, log);
        var stubs = new nint[Sites.Length];
        for (int s = 0; s < Sites.Length; s++)
        {
            var (at, orig, reg) = Sites[s];
            int readLen = orig[0] == 0x41 ? 5 : 4;
            stubs[s] = a.Here;
            a.Raw(orig[..readLen]);                                      // the job-byte read
            for (int m = 0; m < Map.Length; m++)
            {
                string next = $"s{s}m{m}";
                if (reg == 0) a.Raw(0x3D); else a.Raw(0x81, (byte)(0xF8 + reg));   // cmp r32, imm32
                a.Raw(BitConverter.GetBytes(Map[m].job));
                a.JccL(0x85, next);                                       // jne
                a.Raw((byte)(0xB8 + reg)); a.Raw(BitConverter.GetBytes(Look[m]));   // mov r32, look (parent or own pair)
                a.Label(next);
            }
            if (orig.Length > readLen) a.Raw(orig[readLen..]);           // the rest of the moved instructions
            a.Jmp(b + at + orig.Length);
        }
        nint pv = a.Here;
        for (int m = 0; m < Map.Length; m++)
        {
            string next = $"pvm{m}";
            a.Raw(0x41, 0x80, 0xF8, (byte)Map[m].job);                   // cmp r8b, job
            a.JccL(0x85, next);
            a.Raw(0x41, 0xB0, (byte)Look[m]);                            // mov r8b, look
            a.Label(next);
        }
        a.Raw(PreviewOrig);
        a.Jmp(b + Preview + PreviewOrig.Length);

        // Job-change cells (JobTree_FillJobRecords, 0x3689B3): for a job outside the generic range the cell asks
        // Unit_ResolvePreviewShape with the unit's own job byte (+3), not the cell's, so a prestige cell showed the
        // unit's current look (the Dark Knight figure for a Dark Knight, 2026-12-31). A prestige cell (job in cl) goes
        // down the game's own generic-cell path (0x3689C8) with its parent job instead.
        bool cellOk = Same(b + CellShape, CellOrig);
        nint cs = a.Here;
        if (cellOk)
        {
            for (int m = 0; m < Map.Length; m++)
            {
                string next = $"cm{m}";
                a.Raw(0x80, 0xF9, (byte)Map[m].job); a.JccL(0x85, next);                        // cmp cl, job; jne
                a.Raw(0xB9); a.Raw(BitConverter.GetBytes(Look[m]));                              // mov ecx, look
                a.Raw(0xBA); a.Raw(BitConverter.GetBytes(Look[m]));                              // mov edx, look
                a.Jmp(b + CellGeneric);
                a.Label(next);
            }
            a.Raw(CellOrig);                                                                     // mov r8b, [rsi+3]; lea rdx, [rsp+0x41]
            a.Jmp(b + CellShape + CellOrig.Length);
        }
        a.Done();
        if (cellOk) LookPoolWide.JumpTo(b + CellShape, CellOrig.Length, cs);
        else log($"Prestige looks: job-change cells left as they are - unexpected bytes at 0x{CellShape:X}.", true);

        for (int s = 0; s < Sites.Length; s++) LookPoolWide.JumpTo(b + Sites[s].at, Sites[s].orig.Length, stubs[s]);
        LookPoolWide.JumpTo(b + Preview, PreviewOrig.Length, pv);
        if (_pending.pal != 0)
        {
            LookPoolWide.JumpTo(b + PalSite, PalOrig.Length, _pending.pal);
            LookPoolWide.JumpTo(b + TeamSite, TeamOrig.Length, _pending.team);
            LookPoolWide.JumpTo(b + BattlePalSite, BattlePalOrig.Length, _pending.battle);
            for (int k = 0; k < _faceStubs.Length; k++) LookPoolWide.JumpTo(b + FaceStores[k], FaceStoreOrig.Length, _faceStubs[k]);
            _faceCopies = _faceCopiesPending;
        }
        log(own.Length == 0 ? "Prestige looks: prestige jobs use their parent job's figure."
                            : $"Prestige looks: own sprites for {own}; the others use their parent job's figure.", false);
    }

    /// <summary>
    /// Decides per job whether its own sprite pair is used (files present, switches), writes that pair's table rows and
    /// puts the palette and team-colour stubs into the cave. Returns the names of the jobs that got their own sprites.
    /// </summary>
    private static string OwnSprites(nint b, string modDir, LookPoolWide.Asm a, Action<string, bool> log)
    {
        string[] names = { "Holy Knight", "Divine Knight", "Machinist", "Sacred Blade", "Seer" };
        if (File.Exists(Path.Combine(modDir, "Tests", "noownsprites.txt"))) { log("Own sprites: off (Tests\\noownsprites.txt).", false); return ""; }
        if (!Same(b + PalSite, PalOrig) || !Same(b + TeamSite, TeamOrig) || !Same(b + BattlePalSite, BattlePalOrig)
            || !Same(b + FaceStores[0], FaceStoreOrig) || !Same(b + FaceStores[1], FaceStoreOrig)) { log("Own sprites: left off - unexpected bytes at the palette load or the team-colour test.", true); return ""; }
        bool past = !File.Exists(Path.Combine(modDir, "Tests", "noownsprites2450.txt"));
        string dir = Path.Combine(modDir, "Sprites");
        var used = new System.Collections.Generic.List<(int sprite, nint pal)>();
        var faceOf = new System.Collections.Generic.List<(int sprite, int face)>();
        bool faces = !File.Exists(Path.Combine(modDir, "Tests", "noprestigefaces.txt"));
        int nextCode = 0, faceCount = 0;
        string list = "";
        for (int m = 0; m < Own.Length; m++)
        {
            var o = Own[m];
            if (o.past2450 && !past) continue;
            string pm = Path.Combine(dir, $"pal_{o.sprite:D3}.bin"), pw = Path.Combine(dir, $"pal_{o.sprite + 1:D3}.bin");
            if (!File.Exists(pm) || !File.Exists(pw)) continue;
            byte[] palM = File.ReadAllBytes(pm), palW = File.ReadAllBytes(pw);
            if (palM.Length < 0x200 || palW.Length < 0x200) { log($"Own sprites: {names[m]} left out - short palette file.", true); continue; }
            int parentSprite = Map[m].parent * 2 - 0x34;
            for (int g = 0; g < 2; g++)
            {
                int sp = o.sprite + g, hd = g == 0 ? o.hdM : o.hdW;
                if (hd >= 0) LookPoolWide.Write(b + HdTable + 4 * sp, BitConverter.GetBytes(hd));
                if (*(int*)(b + ClassicA + 8 * sp + 4) == 0)                          // empty rows (156 / 157): the Squire's
                    foreach (int t in new[] { ClassicA, ClassicB })                  // file, only so the read happens
                        LookPoolWide.Write(b + t + 8 * sp, new byte[] { 0x8C, 0, 0, 0, 0x00, 0xB0, 0, 0 });
                bool robed = g == 0 ? o.robedM : o.robedW;
                LookPoolWide.Write(b + Attr + 4 * sp, robed ? new byte[] { 1, 1, 0, 0x24 } : new byte[] { 0, 0, 0, 0x24 });
                foreach (int t in PortraitTables)                                    // the parent's portrait code
                    LookPoolWide.Write(b + t + 2 * sp, BitConverter.GetBytes(*(ushort*)(b + t + 2 * (parentSprite + g))));
                nint pal = Marshal.AllocHGlobal(0x200);
                Marshal.Copy(g == 0 ? palM : palW, 0, pal, 0x200);
                used.Add((sp, pal));
                string faceFile = Path.Combine(modDir, "FFTIVC", "data", "enhanced", "ui", "ffto", "common", "face", "texture",
                                               $"wldface_{sp:D3}_08_uitx.tex");
                // the face part list is made from the game's own file (GameFiles) at the first encounter: until the
                // launch after that, the look keeps its parent's face
                string partsFile = Path.Combine(modDir, "FFTIVC", "data", "enhanced", "ui", "ffto", "common", "face", "textureparts",
                                                $"wldface_{sp:D3}_08_uitx.utexpt");
                int code = faces && File.Exists(faceFile) && File.Exists(partsFile) && nextCode < FreeCodes.Length
                         && *(int*)(b + SpriteIdToShape + 4 * FreeCodes[nextCode]) == -1 ? FreeCodes[nextCode++] : -1;
                if (code >= 0)
                {
                    LookPoolWide.Write(b + SpriteIdToShape + 4 * code, BitConverter.GetBytes(sp));
                    foreach (int t in MenuPortraitTables) LookPoolWide.Write(b + t + 2 * sp, BitConverter.GetBytes((ushort)code));
                    faceCount++;
                }
                else faceOf.Add((sp, parentSprite + g));                             // battle: the parent's face
            }
            Look[m] = o.look;
            list += (list.Length > 0 ? ", " : "") + names[m];
        }
        if (used.Count == 0) return "";
        if (faceCount > 0) list += $" (own faces for {faceCount} of {used.Count} looks)";

        // Palette: after CharaPalette_LoadClassic reads the classic file, our sprites' first 0x200 bytes (the 16 palettes)
        // are replaced with the set's own. r15 = sprite number, rdi = the file buffer. Once per sprite load.
        nint ps = a.Here;
        for (int i = 0; i < used.Count; i++)
        {
            string next = $"pal{i}";
            a.Raw(0x41, 0x81, 0xFF); a.Raw(BitConverter.GetBytes(used[i].sprite)); a.JccL(0x85, next);   // cmp r15d, sprite
            a.Raw(0x56, 0x57, 0x51);                                                                  // push rsi, rdi, rcx
            a.Raw(0x48, 0xBE); a.Imm64(used[i].pal);                                                  // mov rsi, palette
            a.Raw(0xB9, 0x00, 0x02, 0x00, 0x00, 0xF3, 0xA4);                                          // mov ecx, 0x200; rep movsb
            a.Raw(0x59, 0x5F, 0x5E);                                                                  // pop rcx, rdi, rsi
            a.JmpL("paldone");
            a.Label(next);
        }
        a.Label("paldone");
        a.Raw(PalOrig);
        a.Jmp(b + PalSite + PalOrig.Length);

        // Battle: the battle loader reads the classic file again into its own buffer (pointer at 0xCE3250); esi = sprite
        // number. First seen 2026-12-31: without this, a unit in battle was drawn with row 95's own file colours (solid red).
        nint bs = a.Here;
        for (int i = 0; i < used.Count; i++)
        {
            string next = $"bpal{i}";
            a.Raw(0x81, 0xFE); a.Raw(BitConverter.GetBytes(used[i].sprite)); a.JccL(0x85, next);        // cmp esi, sprite
            a.Raw(0x56, 0x57, 0x51);                                                                  // push rsi, rdi, rcx
            a.Raw(0x48, 0xB8); a.Imm64(b + BattleBuf); a.Raw(0x48, 0x8B, 0x38);                       // mov rax, &buf; mov rdi, [rax]
            a.Raw(0x48, 0x85, 0xFF, 0x74, 0x11);                                                      // test rdi, rdi; jz past the copy (P19 2027-01-02: the buffer is gone after a battle -> crash at Dorter)
            a.Raw(0x48, 0xBE); a.Imm64(used[i].pal);                                                  // mov rsi, palette
            a.Raw(0xB9, 0x00, 0x02, 0x00, 0x00, 0xF3, 0xA4);                                          // mov ecx, 0x200; rep movsb
            a.Raw(0x59, 0x5F, 0x5E);                                                                  // pop rcx, rdi, rsi
            a.JmpL("bpaldone");
            a.Label(next);
        }
        a.Label("bpaldone");
        a.Raw(0x48, 0xB8); a.Imm64(b + BattleCount); a.Raw(0x01, 0x18);                               // mov rax, &count; add [rax], ebx
        a.Jmp(b + BattlePalSite + BattlePalOrig.Length);

        // Team colours: the battle gives the unit's palette row (ally / enemy) to looks 96–133 and 159–162 only; our
        // sprites join that branch. bp = sprite number.
        nint ts = a.Here;
        a.Raw(TeamOrig[..7]);                                                                         // lea eax, [rbp-0x60]; cmp ax, 0x25
        a.Jcc(0x86, b + TeamYes);                                                                     // jbe yes
        foreach (var (sp, _) in used) { a.Raw(0x66, 0x81, 0xFD); a.Raw(BitConverter.GetBytes((ushort)sp)); a.Jcc(0x84, b + TeamYes); }
        a.Jmp(b + TeamSite + TeamOrig.Length);
        var fs = new nint[FaceStores.Length];
        var cp = new nint[FaceStores.Length];
        for (int k = 0; k < FaceStores.Length; k++)
        {
            fs[k] = a.Here;
            a.Raw(0x51);                                                                              // push rcx
            for (int i = 0; i < faceOf.Count; i++)
            {
                string next = $"face{k}_{i}";
                a.Raw(0x81, 0xF9); a.Raw(BitConverter.GetBytes(faceOf[i].sprite)); a.JccL(0x85, next);  // cmp ecx, sprite
                a.Raw(0xB9); a.Raw(BitConverter.GetBytes(faceOf[i].face));                            // mov ecx, parent's sprite
                a.Label(next);
            }
            cp[k] = a.Here;                                                                           // E14 re-aims this copy
            a.Raw(FaceStoreOrig);                                                                     // the store (rdx = image base)
            a.Raw(0x59);                                                                              // pop rcx
            a.Jmp(b + FaceStores[k] + FaceStoreOrig.Length);
        }
        _faceStubs = fs; _faceCopiesPending = cp;
        _pending = (ps, ts, bs);
        return list;
    }
    private static (nint pal, nint team, nint battle) _pending;
    private static nint[] _faceStubs = Array.Empty<nint>();
    private static nint[] _faceCopiesPending = Array.Empty<nint>();
    private static nint[] _faceCopies = Array.Empty<nint>();

    /// <summary>E14 (LookPoolWide) moves the battle face table: where our copy of the face store at <paramref name="rva"/>
    /// is, when our jump replaced it (0 otherwise).</summary>
    internal static nint FaceStoreCopy(int rva)
    {
        for (int k = 0; k < FaceStores.Length && k < _faceCopies.Length; k++) if (FaceStores[k] == rva) return _faceCopies[k];
        return 0;
    }

    private static bool Same(nint at, byte[] orig)
    {
        for (int i = 0; i < orig.Length; i++) if (*(byte*)(at + i) != orig[i]) return false;
        return true;
    }
}
