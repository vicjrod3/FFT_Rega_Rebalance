using System.Runtime.InteropServices;
namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Fix (Regabond 2027-01-01): the crash at battle load ("WotLCharacters.Gauntlet.States" in the Windows log).
/// <para>Since 2.39.1 the Chemist's Items command also holds Throw Bombs (ability 393). When a battle loads, the game
/// builds every AI-run unit's action list (0x3166C0 -> 0x320504). An Items-command action is looked up as an item:
/// item = ability - 128, through 0x2B8E04. For Throw Bombs that is item 265, which doesn't exist, so the lookup returns
/// null and the next read (0x3207CA, [rax+2]) crashes. It only happens when an AI unit with Items (a Chemist, or Delita
/// at Orbonne and Gariland) has learned Throw Bombs, which is why it came and went. WotL Restoration was only named in
/// the log because the load runs inside its battle-start hook. The crash dumps of 2027-01-01 show it.</para>
/// <para>The fix works at the crashing call itself (0x3207B0), because WotL Restoration already hooks the lookup routine
/// (it serves its own items 261+ there; 265 isn't one it serves to this caller). If the lookup comes back empty, the
/// AI reads an empty item record (effect row 0: no effect) instead of crashing, so it doesn't score Throw Bombs as a potion;
/// bombs have no record in this table (only the Chemist items 240-255 do). Any other missing item gets the same safe
/// answer; found items are untouched. 2027-01-01 v2 (v1 patched the routine's
/// start and stayed off next to WotL's hook). A jump and a few instructions, no managed code, no per-frame work.
/// Tests\skip.txt: BombLookup.</para>
/// </summary>
internal static unsafe class BombLookup
{
    private const int Site = 0x3207B0, Lookup = 0x2B8E04; // the AI pass's Items branch: cx = ability - 0x80, call

    public static void Install(nint b, Action<string, bool> log)
    {
        // mov eax, 0x80; movzx ecx, r11w; sub cx, ax; call Lookup (rel32 checked below)
        byte[] stock = { 0xB8, 0x80, 0x00, 0x00, 0x00, 0x41, 0x0F, 0xB7, 0xCB, 0x66, 0x2B, 0xC8, 0xE8 };
        for (int i = 0; i < stock.Length; i++)
            if (*(byte*)(b + Site + i) != stock[i]) { log("Throw Bombs lookup fix: left off - the game's code isn't the stock code (another mod?).", true); return; }
        if (b + Site + 17 + *(int*)(b + Site + 13) != b + Lookup) { log("Throw Bombs lookup fix: left off - the call isn't the stock call.", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x40);
        if (cave == 0) { log("Throw Bombs lookup fix: left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        nint empty = cave + 0x30;                                              // an 8-byte record of zeros
        Marshal.Copy(new byte[8], 0, empty, 8);
        a.Raw(stock[..12]);                                                    // the stock setup: cx = ability - 0x80
        Call(a, b + Lookup);
        a.Raw(0x48, 0x85, 0xC0);                                               // test rax, rax
        a.JccL(0x85, "back");                                                  // found: as stock
        a.RipLea(0x48, 0x8D, 0x05, empty);                                     // lea rax, [empty]
        a.Label("back");
        a.Jmp(b + Site + 17);
        a.Done();
        LookPoolWide.JumpTo(b + Site, 17, cave);
        log("Throw Bombs lookup fix: on (an Items action with no item record reads an empty one instead of crashing the battle load).", false);
    }

    private static void Call(LookPoolWide.Asm a, nint target)
    {
        a.Raw(0xE8); a.Raw(BitConverter.GetBytes(checked((int)((long)target - (long)(a.Here + 4)))));
    }
}
