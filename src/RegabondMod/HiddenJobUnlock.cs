using System;
using System.IO;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Dark Knight (160) and Onion Knight (161) unlock by job levels only (Regabond 2026-12-31: Dark Knight Knight 5 + Black
/// Mage 5, Onion Knight Squire 4 + Chemist 4; rows 19 and 20 of JobNeedLevelData.xml). Untested.
/// Unit_BuildJobUnlockMask (0x348684) checks 19 rows (count byte 0x13 at 0x3486FA); 21 makes it check the two hidden jobs'
/// rows too (bits 0x8 and 0x4). Its tail (0x348774) clears Dark Knight's bit below story stage 20 or unless every
/// Knight and Black Mage ability is learned; that tail is jumped over, so only the rows count.
/// A count another mod already raised to 21 is left as it is. Bytes are checked first; Tests\nodkgate.txt turns it off.
/// Runs once at load, nothing per frame.
/// </summary>
internal static unsafe class HiddenJobUnlock
{
    private const int CountAt = 0x3486FA, GateAt = 0x348774, GateEnd = 0x348809;
    private static readonly byte[] CountCode = { 0x41, 0xBF };                 // mov r15d, imm32
    private static readonly byte[] GateCode = { 0x41, 0x83, 0xFC, 0x14, 0x0F, 0x8C, 0x88, 0x00, 0x00, 0x00 };   // cmp r12d,20; jl

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nodkgate.txt"))) { log("Hidden job unlock: off (Tests\\nodkgate.txt).", false); return; }
        bool countOk = *(byte*)(b + CountAt - 2) == CountCode[0] && *(byte*)(b + CountAt - 1) == CountCode[1]
                       && *(byte*)(b + CountAt + 1) == 0 && *(byte*)(b + CountAt + 2) == 0 && *(byte*)(b + CountAt + 3) == 0;
        byte count = *(byte*)(b + CountAt);
        bool gateOk = true;
        for (int i = 0; i < GateCode.Length; i++) if (*(byte*)(b + GateAt + i) != GateCode[i]) gateOk = false;
        if (!countOk || (count != 0x13 && count != 0x15) || !gateOk)
        {
            log($"Hidden job unlock: left off - unexpected bytes (row count 0x{count:X2}, gate {(gateOk ? "ok" : "changed")}).", true);
            return;
        }
        if (count == 0x13) LookPoolWide.Write(b + CountAt, new byte[] { 0x15 });
        int rel = GateEnd - (GateAt + 5);
        var jmp = new byte[10];
        jmp[0] = 0xE9; BitConverter.GetBytes(rel).CopyTo(jmp, 1);
        for (int i = 5; i < 10; i++) jmp[i] = 0x90;
        LookPoolWide.Write(b + GateAt, jmp);
        log($"Hidden job unlock: Dark Knight and Onion Knight unlock by job levels only (row count {(count == 0x13 ? "raised to 21" : "already 21")}).", false);
    }
}
