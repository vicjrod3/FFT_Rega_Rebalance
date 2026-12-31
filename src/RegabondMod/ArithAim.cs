using System;
using System.IO;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// AI3 (Regabond 2026-12-31): enemy Arithmeticians "cheat" their Math Skill aim. At the start of each AI turn
/// (Battle_AITurnPrepare 0x31F534, once per AI turn, before the AI lists its actions) an AI-controlled unit that uses
/// Arithmeticks gets only the one target pair (CT/Level/EXP/Height x Prime/5/4/3) that hits the most units of the other
/// side minus its own side, and only when that is positive; with none, no Math Skill this turn.
/// The test copies the game's own marker (sub_140280850): units 0..20 of the table at 0x1853CE0 (512 bytes each), skipped
/// when +1 is 0xFF, +0x61 has 0x44, +0x62 bit 0 or +0x1B4 bit 0x40; CT +0x41 (capped 100, the caster 100), Level +0x29,
/// EXP +0x28, Height = tile record (0xD8DCB0 + 8 x tile) byte 5 >> 1 (skipped when bit 0 is set); Prime = the table at
/// 0x67E1D0. Abilities 414..421 sit in skillset 21 (learned bits at +162 + 3 x 16). Team: +0x1CE & 0x30 against the acting
/// side byte 0x18724E1; acting unit 0x18724CE. Player-controlled units (+5 bit 3) are never touched, so a charmed or
/// confused player Arithmetician keeps its learned list. Tests\noarithaim.txt turns it off (and keeps Arithmeticians out
/// of random squads).
/// </summary>
internal static unsafe class ArithAim
{
    private const int Units = 0x1853CE0, Site = 0x31F534, ActorRva = 0x18724CE, ActorTeamRva = 0x18724E1;
    private const int TilesRva = 0xD8DCB0, MapWidthRva = 0xC6AD6A, PrimesRva = 0x67E1D0, GetAbilityRva = 0x275860;
    private const int Arithmeticks = 21;
    private static nint _b;
    private static bool _logOn;
    public static bool On { get; private set; }

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "noarithaim.txt"))) { log("Arithmetician aim (AI3) off (Tests\\noarithaim.txt).", false); return; }
        byte[] stock = { 0x48, 0x83, 0xEC, 0x28, 0x80, 0x3D, 0x24, 0x3B, 0x55, 0x01, 0x00 };
        for (int i = 0; i < stock.Length; i++)
            if (*(byte*)(b + Site + i) != stock[i]) { log("Arithmetician aim (AI3): left off - the game's code isn't the stock code.", true); return; }
        _b = b; _logOn = File.Exists(Path.Combine(modDir, "Logs", "enable.txt"));
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x100);
        if (cave == 0) { log("Arithmetician aim (AI3): left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        a.Raw(0x48, 0x83, 0xEC, 0x28);                                          // sub rsp, 0x28 (stock; rsp now 16-aligned)
        a.Raw(0x48, 0xB8); a.Imm64((nint)(delegate* unmanaged<void>)&TurnStart); a.Raw(0xFF, 0xD0);
        a.Raw(0x80, 0x3D);                                                      // cmp byte [rip+X], 0 (stock, re-aimed)
        a.Raw(BitConverter.GetBytes(checked((int)((long)(b + 0x1873063) - (long)(a.Here + 5)))));
        a.Raw(0x00);
        a.Jmp(b + Site + stock.Length);
        a.Done();
        LookPoolWide.JumpTo(b + Site, stock.Length, cave);
        On = true;
        log("Arithmetician aim (AI3): enemy Math Skill uses only the target pair that hits your side most.", false);
    }

    private static int Value(byte* u, int stat, bool caster)
    {
        switch (stat)
        {
            case 0: { int ct = u[0x41]; return ct > 100 || caster ? 100 : ct; }
            case 1: return u[0x29];
            case 2: return u[0x28];
            default:
            {
                int w = *(byte*)(_b + MapWidthRva);
                int tile = u[0x50] * w + ((u[0x51] >> 7) << 8) + u[0x4F];
                byte r = *(byte*)(_b + TilesRva + 8 * tile + 5);
                return (r & 1) != 0 ? -1 : r >> 1;
            }
        }
    }

    private static bool Divides(int v, int div)
    {
        if (v <= 0) return false;
        switch (div)
        {
            case 0: for (int i = 0; i < 54; i++) if (*(byte*)(_b + PrimesRva + i) == v) return true; return false;
            case 1: return v % 5 == 0;
            case 2: return (v & 3) == 0;
            default: return v % 3 == 0;
        }
    }

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static void TurnStart()
    {
        try
        {
            int actor = *(byte*)(_b + ActorRva);
            if (actor > 20) return;
            byte* me = (byte*)(_b + Units + 512 * actor);
            if (me[1] == 0xFF || (me[5] & 0x08) != 0) return;              // empty or player-controlled
            if (me[0x12] != Arithmeticks && me[0x13] != Arithmeticks) return;
            int side = *(byte*)(_b + ActorTeamRva) & 0x30;
            var get = (delegate* unmanaged<int, int, ushort>)(_b + GetAbilityRva);
            int best = 0, bestStat = -1, bestDiv = -1, bestHit = 0;
            for (int stat = 0; stat < 4; stat++)
                for (int div = 0; div < 4; div++)
                {
                    int net = 0, hit = 0;
                    for (int i = 0; i < 21; i++)
                    {
                        byte* u = (byte*)(_b + Units + 512 * i);
                        if (u[1] == 0xFF || (u[0x61] & 0x44) != 0 || (u[0x62] & 1) != 0 || (u[0x1B4] & 0x40) != 0) continue;
                        if (!Divides(Value(u, stat, i == actor), div)) continue;
                        if ((u[0x1CE] & 0x30) == side) net--; else { net++; hit++; }
                    }
                    if (net > best) { best = net; bestStat = stat; bestDiv = div; bestHit = hit; }
                }
            byte* g = me + 162 + 3 * (Arithmeticks - 5);
            for (int s = 0; s < 24; s++)
            {
                int ab = get(Arithmeticks, s);
                if (ab < 414 || ab > 421) continue;
                bool want = bestStat >= 0 && (ab == 414 + bestStat || ab == 418 + bestDiv);
                byte bit = (byte)(0x80 >> (s % 8));
                if (want) g[s / 8] |= bit; else g[s / 8] &= (byte)~bit;
            }
            if (_logOn && BattleLog.On)
                BattleLog.Write(bestStat < 0 ? $"AI3: unit {actor}: no Math Skill pair helps this turn"
                    : $"AI3: unit {actor}: {new[] { "CT", "Level", "EXP", "Height" }[bestStat]} x {new[] { "Prime", "5", "4", "3" }[bestDiv]} ({bestHit} of yours hit, net {best})");
        }
        catch { }
    }
}
