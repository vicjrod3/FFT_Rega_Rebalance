using System;
using System.Collections.Generic;
using System.IO;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Route (a) of research/invisible.md (Regabond 2026-12-31 "Both, (b) first"): an invisible enemy is not drawn at all.
/// TEST ONLY, OFF by default: Tests\invishide.txt turns it on. Untested.
/// The game has no "hidden" status look: Invisible only sets the semi-transparent draw flag (SceneUnit_ApplyStatusVisuals,
/// mask 0x10 of the scene object's +0x160). SceneUnit_Draw draws nothing while the scene object's body word +0x1F8 is 0,
/// and the deployment screen itself saves and restores that word to take units off the picture (Deployment_Start /
/// its restore), so that's the native hide used here.
/// Hook: the entry of BattleUnit_SetStatusVisual (0x1FB064; status id + 1, on, unit index), so it runs only when a status
/// look changes, never per frame. When Invisible (19, argument 20) turns on for a unit that is not player-controlled and
/// not on the player's team, the word is saved and zeroed; when it turns off, the saved value is put back. Every change is
/// logged (with Logs\enable.txt) as a probe: if the unit comes back by itself (motion code rewriting the word), the log
/// shows it at the next change. (skeewirt/fft-tic-reference, CC BY 4.0.)
/// </summary>
internal static unsafe class InvisibleHide
{
    private const int Units = 0x1853CE0, Site = 0x1FB064, Back = 0x1FB06E, FindByUnit = 0x260ABC, Body = 0x1F8;
    private const int InvisibleArg = 20;
    private static nint _b;
    private static bool _logOn;
    private static readonly Dictionary<nint, ushort> Saved = new();

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (!File.Exists(Path.Combine(modDir, "Tests", "invishide.txt"))) return;   // test only, off unless asked
        byte[] stock = { 0x48, 0x83, 0xEC, 0x28, 0x4C, 0x63, 0xD1, 0x44, 0x8B, 0xDA };
        for (int i = 0; i < stock.Length; i++)
            if (*(byte*)(b + Site + i) != stock[i]) { log("hidden invisible enemies: left off - the game's code isn't the stock code.", true); return; }
        _b = b; _logOn = File.Exists(Path.Combine(modDir, "Logs", "enable.txt"));
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x100);
        if (cave == 0) { log("hidden invisible enemies: left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        // entry: rsp = 8 mod 16. Save the 4 argument registers, keep 16-byte alignment for the call.
        a.Raw(0x51, 0x52, 0x41, 0x50, 0x41, 0x51);         // push rcx; push rdx; push r8; push r9  (rsp = 8 mod 16 + 32 -> 8)
        a.Raw(0x48, 0x83, 0xEC, 0x28);                     // sub rsp, 0x28 (-> 0 mod 16)
        a.Raw(0x48, 0xB8); a.Imm64((nint)(delegate* unmanaged<int, int, int, void>)&Changed); a.Raw(0xFF, 0xD0);
        a.Raw(0x48, 0x83, 0xC4, 0x28);                     // add rsp, 0x28
        a.Raw(0x41, 0x59, 0x41, 0x58, 0x5A, 0x59);         // pop r9; pop r8; pop rdx; pop rcx
        a.Raw(stock);                                      // sub rsp,0x28; movsxd r10,ecx; mov r11d,edx
        a.Jmp(b + Back);
        a.Done();
        LookPoolWide.JumpTo(b + Site, stock.Length, cave);
        log("hidden invisible enemies: TEST on (Tests\\invishide.txt) - invisible enemies are not drawn.", false);
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static void Changed(int statusPlus1, int on, int unitIndex)
    {
        try
        {
            if (statusPlus1 != InvisibleArg || (on != 0 && on != 1)) return;
            int idx = unitIndex & 0xFFFF;
            if (idx > 20) return;
            byte* u = (byte*)(_b + Units + 512 * idx);
            nint so = ((delegate* unmanaged<int, nint>)(_b + FindByUnit))(idx);
            if (so == 0) return;
            ushort* body = (ushort*)(so + Body);
            if (on == 1)
            {
                if ((u[5] & 0x08) != 0 || (u[5] & 0x30) == 0) return;        // player-controlled or player team: stays see-through
                if (!Saved.ContainsKey(so) && *body != 0) { Saved[so] = *body; *body = 0; Log($"unit {idx}: hidden (body word was {Saved[so]})"); }
                else Log($"unit {idx}: Invisible again, body word {*body}");
            }
            else if (Saved.Remove(so, out ushort was))
            {
                Log($"unit {idx}: shown again (body word {*body} -> {(*body == 0 ? was : *body)})");
                if (*body == 0) *body = was;
            }
        }
        catch { }
    }

    /// <summary>A new battle builds new scene objects: forget the old ones.</summary>
    public static void Reset() => Saved.Clear();

    private static void Log(string s) { if (_logOn && BattleLog.On) BattleLog.Write("hidden invisible enemies: " + s); }
}
