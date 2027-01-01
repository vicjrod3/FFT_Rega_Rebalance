namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Fix (Regabond 2027-01-01): the crash at battle load ("WotLCharacters.Gauntlet.States" in the Windows log).
/// <para>Since 2.39.1 the Chemist's Items command also holds Throw Bombs (ability 393). When a battle loads, the game
/// builds every AI-run unit's action list (0x3166C0 -> 0x320504). An Items-command action is looked up as an item:
/// item = ability - 128, through 0x2B8E04. For Throw Bombs that is item 265, which doesn't exist, so the lookup returns
/// null and the next read (0x3207CA, [rax+2]) crashes. It only happens when an AI unit with Items (a Chemist, or Delita
/// at Orbonne and Gariland) has learned Throw Bombs, which is why it came and went. WotL Restoration was only named in
/// the log because the load runs inside its battle-start hook. The crash dumps of 2027-01-01 show it.</para>
/// <para>The fix feeds the lookup the right item at the source: item 265 becomes Flameburst (125), the first bomb, so
/// the AI reads a bomb's throw data for Throw Bombs. No other id is touched, and 265 never had a valid answer.
/// A jump at the routine's start, no managed code, no per-frame work. Tests\skip.txt: BombLookup.</para>
/// </summary>
internal static unsafe class BombLookup
{
    private const int Site = 0x2B8E04;      // item data for an Items-command ability (cx = ability - 128)
    private const ushort BadItem = 393 - 128, Bomb = 125;

    public static void Install(nint b, Action<string, bool> log)
    {
        byte[] stock = { 0x48, 0x83, 0xEC, 0x28, 0x44, 0x0F, 0xB7, 0xC9 }; // sub rsp, 0x28; movzx r9d, cx
        for (int i = 0; i < stock.Length; i++)
            if (*(byte*)(b + Site + i) != stock[i]) { log("Throw Bombs lookup fix: left off - the game's code isn't the stock code (another mod?).", true); return; }
        int imageSize = *(int*)(b + *(int*)(b + 0x3C) + 0x50);
        nint cave = LookPoolWide.AllocNear(b, imageSize, 0x40);
        if (cave == 0) { log("Throw Bombs lookup fix: left off - no memory near the game's code.", true); return; }
        var a = new LookPoolWide.Asm(cave);
        a.Raw(0x66, 0x81, 0xF9); a.Raw(BitConverter.GetBytes(BadItem));        // cmp cx, 265
        a.JccL(0x85, "go");                                                    // jne go
        a.Raw(0x66, 0xB9); a.Raw(BitConverter.GetBytes(Bomb));                 // mov cx, 125
        a.Label("go");
        a.Raw(stock);
        a.Jmp(b + Site + stock.Length);
        a.Done();
        LookPoolWide.JumpTo(b + Site, stock.Length, cave);
        log("Throw Bombs lookup fix: the AI reads a bomb's data for Throw Bombs in the Items command (the battle-load crash).", false);
    }
}
