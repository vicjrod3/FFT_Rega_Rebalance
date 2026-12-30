using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x Dread March (K1, Regabond 2026-12-29; id 511 relayed 2026-12-30): the Dark Knight's movement ability.
/// After the unit moves, every foe within 2 tiles loses 3 Brave (a Shaken event: with the Brave stacks test on it
/// follows that system's limits, else battle Brave -3, floor 10). It replaces Swift Feet (488) in the Dark Knight
/// skillset (the special skillset row 0, 224, inside the exe: patched once at load), both sexes.
/// <list type="bullet">
/// <item>Id 511 was empty. The three tab filters (0x2867BC, 0x28A370, 0x392620: the screens that list a skillset's
/// abilities by tab) keep movements only from 486 to 509 (mov 0x1FD, lower edge = it - 0x17); Install widens each to
/// 486..511 (0x1FF, - 0x19). AbilityData.xml sets AbilityType Movement, and Install also sets the type nibble (9, as
/// 486..509 have) if it is still 0.</item>
/// <item>MoveHooks makes the after-move step run for it (stop-tile flag 2, as Encore Step) and calls AfterMove.</item>
/// <item>Innate (Regabond 2026-12-30): every Dark Knight (job 160, both sexes) has it; one that also equips it as its
/// movement ability stacks it (foes lose 6). The innate is given here by the job, not by the job table's innate list:
/// the game keeps movement abilities as bits for 486..509 only, so 511 there would spill into the next byte.</item>
/// <item>A Dark Knight unit that had learned the old slot (Swift Feet) now has Dread March learned: learned abilities
/// are kept per skillset slot.</item>
/// </list></summary>
internal static unsafe class DreadMarch
{
    public const ushort Id = 511, SwiftFeet = 488;
    public const byte DarkKnightJob = 160;
    public const int Range = 2, BraveLoss = 3;
    private const int SpecialSkillsetRva = 0x67F340, AuxRva = 0x787F80, SlotFirst = 16, SlotCount = 6;
    private const int UJob = 3, UBrave = 0x2B, UStatus = 0x61, UX = 0x4F, UY = 0x50, UTeam = 0x1EE, UMoveAbility = 0x18;

    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint a, nint size, uint prot, out uint old);

    // The movement tab's upper edge and the lea that makes its lower edge from it, in the three tab filters.
    private static readonly string[] TabSigs =
    {
        "B8 FD 01 00 00 3B DD 75 ?? 8D 48 E9",
        "B8 FD 01 00 00 83 FB 01 75 ?? 8D 48 E9",
        "B9 FD 01 00 00 83 FF 03 75 ?? 8D 51 E9",
    };

    public static void Install(ExeImage exe, nint b, Action<string, bool> log)
    {
        int widened = 0;
        foreach (string sig in TabSigs)
        {
            nint a = exe.Find(sig);
            if (a == 0) continue;
            int lea = sig.Split(' ').Length - 1; // the lea's displacement byte is the sig's last
            if (!VirtualProtect(a, lea + 1, 0x40, out uint old)) continue;
            *(byte*)(a + 1) = 0xFF; *(byte*)(a + lea) = 0xE7; // 509 -> 511; lower edge stays 486 (511 - 25)
            VirtualProtect(a, lea + 1, old, out _);
            widened++;
        }
        if (widened < TabSigs.Length) log($"Dread March: {widened} of {TabSigs.Length} movement tab filters widened - it may not be listed everywhere.", true);
        byte* row = (byte*)(b + SpecialSkillsetRva); // special row 0 = Dark Knight (224): 3 flag bytes, 22 low bytes
        int done = -1;
        for (int s = SlotFirst; s < SlotFirst + SlotCount; s++)
        {
            int id = ((row[s / 8] >> (7 - s % 8)) & 1) << 8 | row[3 + s];
            if (id == Id) { done = s; break; }
            if (id != SwiftFeet) continue;
            if (!VirtualProtect((nint)row, 25, 0x04, out uint old)) break;
            row[3 + s] = (byte)(Id & 0xFF); row[s / 8] |= (byte)(0x80 >> (s % 8));
            VirtualProtect((nint)row, 25, old, out _);
            done = s; break;
        }
        byte* type = (byte*)(b + AuxRva + 8 * Id + 3);
        if ((*type & 0x0F) == 0 && VirtualProtect((nint)type, 1, 0x04, out uint o2)) { *type |= 0x09; VirtualProtect((nint)type, 1, o2, out _); }
        log(done >= 0 ? $"Dread March: Dark Knight movement slot {done - SlotFirst + 1} is id {Id} (type byte 0x{*type:X2})."
                      : "Dread March: Swift Feet not found in the Dark Knight skillset - Dread March not listed.", done < 0);
    }

    private static byte* Unit(int i) => ReactionHooks.Units + i * 0x200;
    private static bool Present(byte* u) => u[1] != 0xFF && (u[UStatus] & 0x60) == 0;
    private static bool Foes(byte* a, byte* b) => (a[UTeam] & 0x30) != (b[UTeam] & 0x30);
    private static int Dist(byte* a, byte* b) => Math.Abs(a[UX] - b[UX]) + Math.Abs(a[UY] - b[UY]);

    /// <summary>How many times Dread March works for this unit: 1 innate for a Dark Knight, 1 more when equipped.</summary>
    public static int Count(byte* u) => u == null ? 0 : (u[UJob] == DarkKnightJob ? 1 : 0) + (*(ushort*)(u + UMoveAbility) == Id ? 1 : 0);

    /// <summary>From the after-move step (MoveHooks), once per move.</summary>
    public static void AfterMove(byte* u)
    {
        if (u == null || ReactionHooks.Units == null || ReactionHooks.AutoPtr == null || *ReactionHooks.AutoPtr != 0) return;
        int n = Count(u);
        if (n == 0) return;
        try
        {
            for (int k = 0; k < 21; k++)
            {
                byte* o = Unit(k);
                if (o == u || !Present(o) || !Foes(o, u) || Dist(o, u) > Range) continue;
                BraveStacks.Event(k, -BraveLoss * n, n > 1 ? "Dread March x2 (Shaken)" : "Dread March (Shaken)");
            }
        }
        catch { }
    }
}
