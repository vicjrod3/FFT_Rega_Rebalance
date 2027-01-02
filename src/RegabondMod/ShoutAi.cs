namespace FFT.Regabonds.Rebalance;

/// <summary>
/// MR9 (Regabond 2027-01-02, research/monster_review.md): the Dragon never used Shout because the ability's AI hint word
/// has bit 30 where the usable self-buffs (Focus, Beef Up: 0x80008009) have bit 31, the bit that lets the AI pick an
/// ability (ability aux table 0x787F80, 8 bytes per ability, hint word at +4; fft-tic-reference AbilityAuxRow /
/// AiActionHintBitsAreAiOnly, CC BY 4.0). Shout's word 0x40008009 becomes 0x80008009 once at load; the stock value is
/// checked first. Tests\noshoutai.txt turns it off.
/// </summary>
internal static unsafe class ShoutAi
{
    private const int AuxRva = 0x787F80, Shout = 153;
    private static readonly byte[] Stock = { 0x09, 0x80, 0x00, 0x40 }, Want = { 0x09, 0x80, 0x00, 0x80 };

    public static void Install(nint b, string modDir, Action<string, bool> log)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "noshoutai.txt"))) { log("Shout AI: off (Tests\\noshoutai.txt).", false); return; }
        byte* w = (byte*)(b + AuxRva + Shout * 8 + 4);
        bool stock = true, done = true;
        for (int i = 0; i < 4; i++) { stock &= w[i] == Stock[i]; done &= w[i] == Want[i]; }
        if (done) { log("Shout AI: already usable by the AI.", false); return; }
        if (!stock) { log("Shout AI: unexpected bytes - left as is.", true); return; }
        LookPoolWide.Write((nint)w, Want);
        log("Shout AI: the AI may use Shout (the Dragon's self-buff).", false);
    }
}
