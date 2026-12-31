using System;
using System.IO;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Enemy AI (Regabond 2026-12-31 approved AI1 and AI2; research/enemy_ai.md). Untested.
/// AI1 (data at the source): tbl_AiStatusValue (0x7B22F0, 40 int16, the worth of each status in the AI's outcome score)
/// Defending (6) 0 -> +15 and Oil (16) -7 -> -20, so Defend and Oil Flask are worth a turn.
/// AI2 (one hook in the score tail at 0x38A984, per unit, inside AI trials only): adds a stat term to the unit's worth
/// before the side sign, so the AI values Brave/Faith/stat changes (Steel, Stand Fast, Inner Calm, Prayer, Battle Chant,
/// Doubt Faith, stacks): (Brave - 50) + (Faith - 50) / 2 when MA > PA + 4 x (PA + MA + Speed). r10 there is the preview
/// unit + 0x1A (MP +0x1A, max MP +0x1C, statuses +0x47 line up with the unit's +0x34, +0x36, +0x61), so Brave +0x2B,
/// Faith +0x2D, PA +0x3E, MA +0x3F, Speed +0x40 are r10 + 0x11, 0x13, 0x24, 0x25, 0x26 (skeewirt/fft-tic-reference,
/// CC BY 4.0). Steel's +10 Brave is worth about 10, below a normal hit (about 26), so buffs don't crowd out attacks.
/// Tests\noaistatus.txt turns AI1 off, Tests\noaistats.txt AI2. R2 (Missions, Regabond 2026-12-31): a mission VIP's worth is
/// halved in the same cave, so enemies prefer fighters (Tests\novipai.txt).
/// </summary>
internal static unsafe class AiTuning
{
    private const int StatusValues = 0x7B22F0, Tail = 0x38A984;

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        string tests = Path.Combine(modDir, "Tests");
        if (!File.Exists(Path.Combine(tests, "noaistatus.txt")))
        {
            short* t = (short*)(b + StatusValues);
            if (t[6] == 0 && t[16] == -7 && t[28] == 19 && t[2] == -192)
            {
                LookPoolWide.Write((nint)(t + 6), BitConverter.GetBytes((short)15));
                LookPoolWide.Write((nint)(t + 16), BitConverter.GetBytes((short)-20));
                log("enemy AI (AI1): Defending worth +15, Oil -20.", false);
            }
            else log("enemy AI (AI1): left off - the status worth table isn't the stock table.", true);
        }
        else log("enemy AI (AI1) off (Tests\\noaistatus.txt).", false);

        if (File.Exists(Path.Combine(tests, "noaistats.txt"))) { log("enemy AI (AI2) off (Tests\\noaistats.txt).", false); return; }
        byte[] stock = { 0x0F, 0xB6, 0x0D, 0x2C, 0x7B, 0x4E, 0x01 };
        for (int i = 0; i < stock.Length; i++)
            if (*(byte*)(b + Tail + i) != stock[i]) { log("enemy AI (AI2): left off - the game's code isn't the stock code.", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x100);
        if (cave == 0) { log("enemy AI (AI2): left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        a.Raw(0x41, 0x0F, 0xB6, 0x42, 0x11);       // movzx eax, byte [r10+0x11]   Brave
        a.Raw(0x83, 0xE8, 0x32);                   // sub eax, 50
        a.Raw(0x41, 0x0F, 0xB6, 0x4A, 0x24);       // movzx ecx, byte [r10+0x24]   PA
        a.Raw(0x41, 0x0F, 0xB6, 0x52, 0x25);       // movzx edx, byte [r10+0x25]   MA
        a.Raw(0x39, 0xCA);                         // cmp edx, ecx
        a.Raw(0x76, 0x0C);                         // jbe +12 (no Faith term)
        a.Raw(0x41, 0x0F, 0xB6, 0x4A, 0x13);       // movzx ecx, byte [r10+0x13]   Faith
        a.Raw(0x83, 0xE9, 0x32);                   // sub ecx, 50
        a.Raw(0xD1, 0xF9);                         // sar ecx, 1
        a.Raw(0x01, 0xC8);                         // add eax, ecx
        a.Raw(0x41, 0x0F, 0xB6, 0x4A, 0x24);       // movzx ecx, byte [r10+0x24]   PA
        a.Raw(0x01, 0xD1);                         // add ecx, edx                 + MA
        a.Raw(0x41, 0x0F, 0xB6, 0x52, 0x26);       // movzx edx, byte [r10+0x26]   Speed
        a.Raw(0x01, 0xD1);                         // add ecx, edx
        a.Raw(0xC1, 0xE1, 0x02);                   // shl ecx, 2
        a.Raw(0x01, 0xC8);                         // add eax, ecx
        a.Raw(0x41, 0x01, 0xC3);                   // add r11d, eax
        if (!File.Exists(Path.Combine(tests, "novipai.txt")))
        {   // R2 (Missions): a mission VIP (an AI-run ally with the key bits: unit +5 & 0x3B == 3) is worth half to the AI
            a.Raw(0x41, 0x0F, 0xB6, 0x42, 0xEB);   // movzx eax, byte [r10-0x15]   unit +5 (presence, team, control, key)
            a.Raw(0x83, 0xE0, 0x3B);               // and eax, 0x3B
            a.Raw(0x83, 0xF8, 0x03);               // cmp eax, 3
            a.Raw(0x75, 0x03);                     // jne +3
            a.Raw(0x41, 0xD1, 0xFB);               // sar r11d, 1
        }
        a.Raw(0x0F, 0xB6, 0x0D);                   // movzx ecx, byte [rip+X] (the stock read, re-aimed)
        a.Raw(BitConverter.GetBytes(checked((int)((long)(b + Tail + 7 + 0x14E7B2C) - (long)(a.Here + 4)))));
        a.Jmp(b + Tail + stock.Length);
        a.Done();
        LookPoolWide.JumpTo(b + Tail, stock.Length, cave);
        log("enemy AI (AI2): Brave, Faith (casters) and PA/MA/Speed count in the AI's outcome score" + (File.Exists(Path.Combine(tests, "novipai.txt")) ? "." : "; a mission VIP counts half."), false);
    }
}
