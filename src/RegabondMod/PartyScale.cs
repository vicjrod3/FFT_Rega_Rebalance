using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>N6 E5 + E7 (research/encounters_n6.md; Regabond said yes 2026-12-31), untested. On by default;
/// Tests\nolevelscale.txt turns both off.
/// <list type="bullet">
/// <item>E7: the game's "party level" H, used for "party level" and "party + N" enemies, is the highest level among the
/// saved units (Battle_PlaceEntryUnits, 0x271350; skeewirt/fft-tic-reference, CC BY 4.0: Unit_ApplySpawnRecord). It
/// becomes the average of the five highest levels (as the Guild uses), so one grinding unit no longer pulls every
/// battle up.</item>
/// <item>E5: in story battles (ENTD 383..499 and WotL's 512+), a generic enemy with a fixed level gets at least H - 2
/// (Unit_ApplySpawnRecord's fixed-level path, 0x27640B). Named units (bosses, E6) keep their levels. Exempt: scene
/// actors (level 1-2) and the deliberately weak units listed in <see cref="Exempt"/> (research/battle_audit.md,
/// "E5 exemptions").</item>
/// </list>
/// Both are one call per battle load or per unit at load; nothing per frame. The stock bytes are checked first.</summary>
internal static unsafe class PartyScale
{
    public const int FloorBelow = 2;
    private const int HRva = 0xD405AB, KeyRva = 0x1856930, SaveRva = 0x11A7D11, SaveSize = 0x258, Saves = 54, SaveLevel = 0x1C;
    private static nint _b;

    /// <summary>(battle, slot) units that stay at their own level: fodder, staggered waves, scripted weak units.</summary>
    private static readonly HashSet<(int, int)> Exempt = new()
    {
        (387, 13),                              // Orbonne opening: the chocobo
        (411, 10),                              // Goug Lowtown: the level-1 thief (scripted)
        (419, 4),                               // Sal Ghidos: the weak thief
        (441, 3), (441, 4), (441, 5), (441, 6), // Airship Graveyard 2: Ultima Demons staggered 30-39
        (470, 8), (470, 10),                    // staggered Summoners
        (471, 3), (471, 4), (471, 5), (471, 6), // staggered Ultima Demons
    };

    /// <summary>The same units by (battle, fixed level), used when the entry isn't read from the loaded ENTD block.</summary>
    private static readonly HashSet<(int, int)> ExemptLevels = new()
    {
        (387, 7), (419, 33), (441, 30), (441, 33), (441, 36), (441, 39), (470, 30), (470, 45),
        (471, 15), (471, 25), (471, 35), (471, 45),
    };

    private static bool _levelScale, _redraw;
    private const int SituationRva = 0x3CD9DE0, NxdRegistry = 0x3CD9CD0, NxdFind = 0x3D325C, NxdRowById = 0x3D3AE8, NxdGetRow = 0x3D2FD8, ChapterTableId = 206;

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        _levelScale = !File.Exists(Path.Combine(modDir, "Tests", "nolevelscale.txt"));
        _redraw = !File.Exists(Path.Combine(modDir, "Tests", "nosquadredraw.txt")) && !File.Exists(Path.Combine(modDir, "Tests", "vanillasquads.txt"));
        if (!_levelScale) log("level scale (E5/E7) off (Tests\\nolevelscale.txt).", false);
        if (!_redraw) log("random squad redraw at battle load off (Tests switch).", false);
        if (!_levelScale && !_redraw && !HardMode.On) return;
        if (!Same(b + 0x271350, "88 05 55 F2 AC 00 E8 7D 1F FC FF") || !Same(b + 0x27640B, "44 3A D6 76 7D 8A 05 95 A1 AC 00"))
        { log("level scale (E5/E7): left off - the game's code isn't the stock code.", true); return; }
        _b = b;
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x1000);
        if (cave == 0) { log("level scale (E5/E7): left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);

        // E7: after the stock store of H, store our five-unit average when it gives one
        nint e7 = a.Here;
        a.Raw(0x88, 0x05); a.Raw(BitConverter.GetBytes(checked((int)((long)(b + HRva) - (long)(a.Here + 4))))); // mov [H], al
        a.Raw(0x51, 0x52, 0x41, 0x50, 0x41, 0x51, 0x41, 0x52, 0x41, 0x53);   // push rcx, rdx, r8..r11
        a.Raw(0x48, 0x83, 0xEC, 0x20);                                         // sub rsp, 0x20
        a.Raw(0x48, 0x89, 0xF1);                                               // mov rcx, rsi (this battle's 16 entries)
        a.Raw(0x48, 0xB8); a.Imm64((nint)(delegate* unmanaged<nint, byte>)&BattleLoad); a.Raw(0xFF, 0xD0);
        a.Raw(0x48, 0x83, 0xC4, 0x20);                                         // add rsp, 0x20
        a.Raw(0x41, 0x5B, 0x41, 0x5A, 0x41, 0x59, 0x41, 0x58, 0x5A, 0x59);   // pop r11..r8, rdx, rcx
        a.Raw(0x84, 0xC0);                                                     // test al, al
        a.JccL(0x84, "keep");
        a.Raw(0x88, 0x05); a.Raw(BitConverter.GetBytes(checked((int)((long)(b + HRva) - (long)(a.Here + 4)))));
        a.Label("keep");
        a.Jmp(b + 0x271356);
        a.Done();

        // E5: the fixed-level path (level byte 1..99) passes through Floor(entry, level)
        nint e5 = a.Here;
        a.Raw(0x44, 0x3A, 0xD6);                                               // cmp r10b, sil (99)
        a.Jcc(0x87, b + 0x276410);                                             // ja: party + N (stock)
        a.Raw(0x50, 0x51, 0x52, 0x41, 0x50, 0x41, 0x51, 0x41, 0x52, 0x41, 0x53); // push rax, rcx, rdx, r8..r11
        a.Raw(0x48, 0x83, 0xEC, 0x28);                                         // sub rsp, 0x28
        a.Raw(0x48, 0x89, 0xD9);                                               // mov rcx, rbx (entry)
        a.Raw(0x41, 0x0F, 0xB6, 0xD2);                                         // movzx edx, r10b
        a.Raw(0x48, 0xB8); a.Imm64((nint)(delegate* unmanaged<nint, int, byte>)&Floor); a.Raw(0xFF, 0xD0);
        a.Raw(0x48, 0x83, 0xC4, 0x28);                                         // add rsp, 0x28
        a.Raw(0x41, 0x5B, 0x41, 0x5A);                                         // pop r11, r10
        a.Raw(0x41, 0x88, 0xC2);                                               // mov r10b, al
        a.Raw(0x41, 0x59, 0x41, 0x58, 0x5A, 0x59, 0x58);                       // pop r9, r8, rdx, rcx, rax
        a.Jmp(b + 0x27648D);
        a.Done();

        LookPoolWide.JumpTo(b + 0x271350, 6, e7);
        if (_levelScale) LookPoolWide.JumpTo(b + 0x27640B, 5, e5);
        if (_levelScale) log($"level scale: party level = average of the 5 highest (E7); story generics at least party level - {FloorBelow} (E5).", false);
        if (_redraw) log($"random squads: redrawn at battle load by the current chapter{(RandomSquads.Wotl ? " (Dark Knight in Ch4: WotL Restoration loaded)" : "")}.", false);
    }

    /// <summary>Battle_PlaceEntryUnits, once per battle load, before any unit is built from the entries: redraws a random
    /// battle's squad (if on) and returns the party level for E7 (0 = keep the game's).</summary>
    [UnmanagedCallersOnly]
    private static byte BattleLoad(nint entries)
    {
        OilCheck.Entries = entries;
        try { ValmafraJob.Ensure(); } catch { }
        try { PrestigeJobs.Ensure(); } catch { }
        InvisibleHide.Reset();
        try
        {
            if (_redraw && entries != 0)
            {
                int key = *(int*)(_b + KeyRva);
                if (RandomSquads.IsRandomPlace(key))
                {
                    int now = CurrentChapter(), chapter = now > 0 ? now : RandomSquads.PlaceChapter(key);
                    int n = RandomSquads.Remap((byte*)entries, chapter, RandomSquads.Wotl, Random.Shared, runtime: true);
                    if (BattleLog.On) BattleLog.Write($"random squads: battle {key}, chapter {chapter}{(now > 0 ? "" : " (place)")}: {n} units redrawn");
                }
            }
        }
        catch { }
        try { if (entries != 0) MonsterTwins.Apply((byte*)entries, *(int*)(_b + KeyRva)); } catch { } // MR3: rows 169-173 -> main rows
        try { if (entries != 0) StoryLoadouts.Apply((byte*)entries, *(int*)(_b + KeyRva)); } catch { } // Ch1-4 loadouts
        try { if (entries != 0) HardMode.Apply((byte*)entries, *(int*)(_b + KeyRva)); } catch { } // after the redraw
        try { if (entries != 0) StoryChoices.Apply((byte*)entries, *(int*)(_b + KeyRva)); } catch { } // P5 enemy lists
        try { Missions.Apply((byte*)entries, *(int*)(_b + KeyRva)); } catch { } // after Hard's edits
        if (!_levelScale) return 0;
        byte h = PartyLevelOf();
        if (h != 0 && HardMode.HardNow) h = (byte)Math.Min(99, h + HardMode.LevelShift); // Hard: every relative enemy +2
        return h;
    }

    private static uint[]? _chapterProgress;

    /// <summary>The story chapter now (1..4), from the main story progress (situation counter 0, as the save summary
    /// stores it) against the Chapter table's game_progress (as the save list picks the chapter line); 0 if unknown.
    /// skeewirt/fft-tic-reference (CC BY 4.0): SaveWork_PackFromLive, SaveSlotChapterLine.</summary>
    private static int CurrentChapter()
    {
        nint st = *(nint*)(_b + SituationRva);
        if (st == 0) return 0;
        uint progress = *(uint*)(st + ((*(byte*)(st + 16) & 1) != 0 ? 104 : 24));
        if (_chapterProgress == null)
        {
            nint reg = *(nint*)(_b + NxdRegistry);
            if (reg == 0) return 0;
            nint t = ((delegate* unmanaged<nint, int, nint>)(_b + NxdFind))(reg, ChapterTableId);
            if (t == 0) return 0;
            var list = new uint[6];
            for (int id = 1; id <= 6; id++)
            {
                nint e = ((delegate* unmanaged<nint, uint, nint>)(_b + NxdRowById))(t, (uint)id);
                if (e == 0 || *(long*)e < 0) return 0;
                nint row = ((delegate* unmanaged<nint, nint>)(_b + NxdGetRow))(e);
                if (row == 0) return 0;
                list[id - 1] = *(uint*)(row + 8);
            }
            for (int i = 1; i < 4; i++) if (list[i] < list[i - 1]) { _chapterProgress = Array.Empty<uint>(); return 0; } // not ordered: use the place's chapter
            _chapterProgress = list;
            if (BattleLog.On) BattleLog.Write($"random squads: chapter progress marks {string.Join(" ", list)}");
        }
        if (_chapterProgress.Length == 0) return 0;
        int ch = 0;
        for (int i = 0; i < _chapterProgress.Length; i++) if (_chapterProgress[i] <= progress) ch = i + 1;
        return Math.Clamp(ch, 1, 4);
    }

    internal static int PartyLevel() => _b == 0 ? 0 : PartyLevelOf();

    private static byte PartyLevelOf()
    {
        try
        {
            var levels = new List<int>();
            for (int i = 0; i < Saves; i++)
            {
                byte* r = (byte*)(_b + SaveRva + i * SaveSize);
                if (r[0] == 0xFF) continue;
                int lv = r[SaveLevel];
                if (lv >= 1 && lv <= 99) levels.Add(lv);
            }
            if (levels.Count == 0) return 0;
            levels.Sort(); levels.Reverse();
            int n = Math.Min(5, levels.Count);
            int avg = (int)Math.Round(levels.Take(n).Average(), MidpointRounding.AwayFromZero);
            if (BattleLog.On) BattleLog.Write($"level scale: party level {avg} (5 highest: {string.Join(" ", levels.Take(n))}; game's rule: {levels[0]})");
            return (byte)Math.Clamp(avg, 1, 99);
        }
        catch { return 0; }
    }

    [UnmanagedCallersOnly]
    private static byte Floor(nint entryPtr, int level)
    {
        try
        {
            byte* e = (byte*)entryPtr;
            int key = *(int*)(_b + KeyRva);
            if (!(key >= 383 && key <= 499) && key < 512) return (byte)level;
            if ((e[24] & 0x30) != 0x10) return (byte)level;      // enemies only
            if (level <= 2) return (byte)level;                  // scene actors
            int vanillaLevel = level;
            if (HardMode.HardNow) level = Math.Min(99, level + HardMode.LevelShift); // Hard: fixed levels +2 too (bosses keep their gap)
            if (e[2] < 0xFE) return (byte)level;                 // named unit (boss, story character): no floor
            int slot = -1;
            nint baseEntries = *(nint*)(_b + KeyRva + 8);
            int n = key >= 512 ? key - 512 : key & 127;           // Battle_GetEntryBlock's index
            long off = (long)entryPtr - (long)baseEntries - (long)n * 640;
            if (baseEntries != 0 && off >= 0 && off < 640 && off % 40 == 0) slot = (int)(off / 40);
            if (slot >= 0 ? Exempt.Contains((key, slot)) : ExemptLevels.Contains((key, vanillaLevel))) return (byte)level;
            int h = *(byte*)(_b + HRva);
            int floor = Math.Min(99, h - FloorBelow);
            if (floor <= level) return (byte)level;
            if (BattleLog.On) BattleLog.Write($"level scale: battle {key} slot {slot} level {level} -> {floor}");
            return (byte)floor;
        }
        catch { return (byte)level; }
    }

    private static bool Same(nint at, string hex)
    {
        var want = hex.Split(' ').Select(x => Convert.ToByte(x, 16)).ToArray();
        for (int i = 0; i < want.Length; i++) if (*(byte*)(at + i) != want[i]) return false;
        return true;
    }
}
