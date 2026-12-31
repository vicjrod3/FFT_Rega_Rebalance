using System;
using System.IO;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Invisible enemies can't be singled out by the player (Regabond 2026-12-31, route (b) of research/invisible.md). Untested.
/// After BattleRange_MarkRing (0x27FE20) has marked the tiles an action may be aimed at (tile record byte 5 bit 0x40,
/// 0xD8DCB0 + 8 x tile), when the acting unit is player-controlled (+5 bit 3) and the action is single-target (an ability
/// whose action record's effect area, byte +1, is 0; items, throws and weapon strikes always), the mark is cleared on
/// every tile holding a unit of another team (+5 &amp; 0x30) with Invisible (+0x63 bit 0x10). Area actions keep their full
/// range, so centring a spell on or next to the unit still hits it. The AI is never filtered. Runs when an action's range
/// is built, not per frame. Tests\noinvisaim.txt turns it off. (skeewirt/fft-tic-reference, CC BY 4.0.)
/// </summary>
internal static unsafe class InvisibleAim
{
    private const int Units = 0x1853CE0, Site = 0x27FF3C, Back = 0x27FF46, Tiles = 0xD8DCB0, MapWidth = 0xC6AD6A;
    private const int CommandKinds = 0x67E010, ActionRecord = 0x2BB060;
    private static nint _b;
    private static bool _logOn;

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "noinvisaim.txt"))) { log("invisible enemies: targetable as before (Tests\\noinvisaim.txt).", false); return; }
        byte[] stock = { 0x48, 0x8B, 0x5C, 0x24, 0x58, 0x48, 0x8B, 0x74, 0x24, 0x60 };
        for (int i = 0; i < stock.Length; i++)
            if (*(byte*)(b + Site + i) != stock[i]) { log("invisible enemies: left off - the game's code isn't the stock code.", true); return; }
        _b = b; _logOn = File.Exists(Path.Combine(modDir, "Logs", "enable.txt"));
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x100);
        if (cave == 0) { log("invisible enemies: left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        a.Raw(0x50);                                       // push rax (the status)
        a.Raw(0x48, 0x83, 0xEC, 0x28);                     // sub rsp, 0x28 (16-aligned: rsp is aligned at the site)
        a.Raw(0x48, 0x8D, 0x4C, 0x24, 0x50);               // lea rcx, [rsp+0x50] (the action copy, stock rsp+0x20)
        a.Raw(0x89, 0xC2);                                 // mov edx, eax
        a.Raw(0x48, 0xB8); a.Imm64((nint)(delegate* unmanaged<nint, int, void>)&AfterRing); a.Raw(0xFF, 0xD0);
        a.Raw(0x48, 0x83, 0xC4, 0x28);                     // add rsp, 0x28
        a.Raw(0x58);                                       // pop rax
        a.Raw(stock);                                      // mov rbx, [rsp+0x58]; mov rsi, [rsp+0x60]
        a.Jmp(b + Back);
        a.Done();
        LookPoolWide.JumpTo(b + Site, stock.Length, cave);
        log("invisible enemies: you can't single them out while they're invisible; area actions still hit them.", false);
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static void AfterRing(nint action, int status)
    {
        try
        {
            if (status is not (0 or 1)) return;                  // no tile to choose
            byte* act = (byte*)action;
            if (act[0] > 20) return;
            byte* me = (byte*)(_b + Units + 512 * act[0]);
            if (me[1] == 0xFF || (me[5] & 0x08) == 0) return;   // only player-controlled actors
            int kind = *(byte*)(_b + CommandKinds + act[1]);
            if (kind is 0 or 4 or 6)
            {
                ushort id = *(ushort*)(act + 2);
                if (id >= 0x170) return;
                byte* rec = ((delegate* unmanaged<int, byte*>)(_b + ActionRecord))(id);
                if (rec == null || rec[1] != 0) return;           // area actions keep their range
            }
            int side = me[5] & 0x30, w = *(byte*)(_b + MapWidth), cleared = 0;
            for (int i = 0; i < 21; i++)
            {
                byte* u = (byte*)(_b + Units + 512 * i);
                if (u[1] == 0xFF || (u[0x63] & 0x10) == 0 || (u[5] & 0x30) == side) continue;
                int tile = u[0x50] * w + ((u[0x51] >> 7) << 8) + u[0x4F];
                byte* t = (byte*)(_b + Tiles + 8 * tile + 5);
                if ((*t & 0x40) != 0) { *t &= 0xBF; cleared++; }
            }
            if (_logOn && cleared > 0 && BattleLog.On) BattleLog.Write($"invisible enemies: {cleared} tile(s) left out of unit {act[0]}'s aim");
        }
        catch { }
    }
}
