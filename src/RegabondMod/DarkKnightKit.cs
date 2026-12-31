using System;
using System.IO;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Dark Knight gets six Spellblade spells (Regabond 2026-12-31, "DK gets 6"): Blind, Silence, Sleep, Break, Dispel and
/// Zombie, in the free action positions 5-10 of its skillset 224. Untested.
/// Skillset 224 is in the exe's special block (0x67F340, the 25-byte layout of the main table), past the table
/// loader's id limit, so it's written here at load. WotL Restoration's kit (Sanguine Sword, Infernal Strike, Crushing
/// Blow, Abyssal Blade, Unholy Sacrifice in 0-4) is checked first and positions 5-10 must be empty. Dark Knight has its own
/// progress slot (20), so no other job shares these positions. JP costs are the existing ones. Tests\nodkspells.txt
/// turns it off. Once at load; nothing per frame.
/// </summary>
internal static unsafe class DarkKnightKit
{
    private const int Set224 = 0x67F340;
    private static readonly int[] Kit = { 45, 184, 219, 220, 357 };                 // positions 0-4 (WotL / stock)
    private static readonly int[] Added = { 234, 240, 246, 247, 244, 239 };        // Blind, Silence, Sleep, Break, Dispel, Zombie

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nodkspells.txt"))) { log("Dark Knight spells: off (Tests\\nodkspells.txt).", false); return; }
        byte* set = (byte*)(b + Set224);
        int flags = (set[0] << 16) | (set[1] << 8) | set[2];
        for (int i = 0; i < Kit.Length; i++)
        {
            int id = set[3 + i] | ((flags & (1 << (23 - i))) != 0 ? 256 : 0);
            if (id != Kit[i]) { log($"Dark Knight spells: left off - position {i} holds {id}, not {Kit[i]}.", true); return; }
        }
        for (int i = 0; i < Added.Length; i++)
            if (set[3 + 5 + i] != 0 || (flags & (1 << (23 - 5 - i))) != 0) { log($"Dark Knight spells: left off - position {5 + i} isn't empty.", true); return; }
        LookPoolWide.Write(b + Set224 + 3 + 5, Array.ConvertAll(Added, a => (byte)a));
        log("Dark Knight spells: Blind, Silence, Sleep, Break, Dispel and Zombie added to Dark Knight.", false);
    }
}
