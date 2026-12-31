using System;
using System.IO;
using System.Linq;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Oil follows fire (Regabond 2026-12-31): once per battle, right after Battle_PlaceEntryUnits has built the 16 units
/// (the caller's return at 0x304315), every enemy that uses Items (primary or secondary skillset 6) gets Oil Flask when
/// the enemy team has any fire source, and loses it when it has none, Chemists included.
/// Fire sources: a learned Fire/Fira/Firaga/Firaja (Black Magicks), Ifrit (Summon) or Magma Surge (Geomancy) in a
/// skillset the unit uses; a fire weapon in the entry's hands (Ashura, Chirijiraden, Flame Rod, Flail of Flame,
/// Blaze Gun, Flameburst Bomb); a fire monster (Bombs, Red Dragon, the Hydras and Tiamat).
/// Units are g_PreviewUnitTable (0x1853CE0) + 512 x i; learned bits at +162 + 3 x job index (skillset s = job index
/// s - 5), slot bit 7 - slot % 8 of byte slot / 8; Skillset_GetAbility 0x275860 (skeewirt/fft-tic-reference, CC BY 4.0).
/// No per-frame work. Tests\nooilcheck.txt turns it off (Oil Flask's learn chance 0 then decides: Chemists only).
/// </summary>
internal static unsafe class OilCheck
{
    private const int Units = 0x1853CE0, GetAbilityRva = 0x275860, Site = 0x304315;
    private const ushort Oil = 376;
    private static readonly ushort[] FireAbilities = { 16, 17, 18, 19, 63, 137 };
    private static readonly byte[] FireWeapons = { 38, 47, 53, 68, 75, 125 };
    private static readonly byte[] FireMonsters = { 100, 101, 102, 172, 138, 139, 140, 141 };
    private static nint _b;
    private static Action<string, bool>? _log;
    private static bool _logOn;
    internal static nint Entries;

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nooilcheck.txt"))) { log("Oil check off (Tests\\nooilcheck.txt): Oil Flask only on Chemists.", false); return; }
        byte[] stock = { 0x33, 0xC0, 0x48, 0x8B, 0x8C, 0x24, 0xE0, 0x00, 0x00, 0x00 };
        for (int i = 0; i < stock.Length; i++)
            if (*(byte*)(b + Site + i) != stock[i]) { log("Oil check: left off - the game's code isn't the stock code.", true); return; }
        _b = b; _log = log; _logOn = File.Exists(Path.Combine(modDir, "Logs", "enable.txt"));
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x100);
        if (cave == 0) { log("Oil check: left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        a.Raw(0x48, 0x83, 0xEC, 0x20);                                         // sub rsp, 0x20 (rsp is 16-aligned here)
        a.Raw(0x48, 0xB8); a.Imm64((nint)(delegate* unmanaged<void>)&AfterPlace); a.Raw(0xFF, 0xD0);
        a.Raw(0x48, 0x83, 0xC4, 0x20);                                         // add rsp, 0x20
        a.Raw(stock);                                                          // xor eax, eax; mov rcx, [rsp+0xE0]
        a.Jmp(b + Site + stock.Length);
        a.Done();
        LookPoolWide.JumpTo(b + Site, stock.Length, cave);
        log("Oil check: enemies using Items get Oil Flask only when their team has a fire source.", false);
    }

    private static bool Learned(byte* u, int skillset, ushort ability)
    {
        if (skillset < 5 || skillset > 24) return false;
        if (u[0x12] != skillset && u[0x13] != skillset) return false;
        var get = (delegate* unmanaged<int, int, ushort>)(_b + GetAbilityRva);
        byte* g = u + 162 + 3 * (skillset - 5);
        for (int s = 0; s < 24; s++)
            if (get(skillset, s) == ability) return (g[s / 8] & (0x80 >> (s % 8))) != 0;
        return false;
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static void AfterPlace()
    {
        try
        {
            byte* e = (byte*)Entries;
            if (e == null) return;
            bool fire = false;
            string why = "";
            for (int i = 0; i < 16 && !fire; i++)
            {
                byte* u = (byte*)(_b + Units + 512 * i), en = e + 40 * i;
                if (u[1] == 0xFF || (en[24] & 0x30) != 0x10) continue;
                if (FireMonsters.Contains(u[3])) { fire = true; why = $"monster job {u[3]}"; break; }
                if (FireWeapons.Contains(en[21]) || FireWeapons.Contains(en[22])) { fire = true; why = "fire weapon"; break; }
                foreach (var ab in FireAbilities)
                    if (Learned(u, ab == 63 ? 13 : ab == 137 ? 17 : 11, ab)) { fire = true; why = $"ability {ab}"; break; }
            }
            var get = (delegate* unmanaged<int, int, ushort>)(_b + GetAbilityRva);
            int slot = -1;
            for (int s = 0; s < 24; s++) if (get(6, s) == Oil) { slot = s; break; }
            if (slot < 0) return;
            int changed = 0;
            for (int i = 0; i < 16; i++)
            {
                byte* u = (byte*)(_b + Units + 512 * i), en = e + 40 * i;
                if (u[1] == 0xFF || (en[24] & 0x30) != 0x10 || (u[0x12] != 6 && u[0x13] != 6)) continue;
                byte* g = u + 162 + 3 + slot / 8; byte bit = (byte)(0x80 >> (slot % 8));
                bool has = (*g & bit) != 0;
                if (has != fire) { if (fire) *g |= bit; else *g &= (byte)~bit; changed++; }
            }
            if (_logOn) _log?.Invoke($"Oil check: battle {*(int*)(_b + 0x1856930)}: fire {(fire ? "yes (" + why + ")" : "no")}, {changed} Items user(s) changed.", false);
        }
        catch { }
    }
}
