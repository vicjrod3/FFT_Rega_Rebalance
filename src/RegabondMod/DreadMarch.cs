using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x Dread March (K1, Regabond 2026-12-29; id 511 relayed 2026-12-30): the Dark Knight's movement ability.
/// After the unit moves, every foe within 2 tiles loses 3 Brave (a Shaken event: with the Brave stacks test on it
/// follows that system's limits, else battle Brave -3, floor 10). It replaces Swift Feet (488) in the Dark Knight
/// skillset (the special skillset row 0, 224, inside the exe: patched once at load), both sexes.
/// <list type="bullet">
/// <item>Id 511 was empty; its ability record's type byte is 0, so the movement lists skip it. AbilityData.xml sets
/// AbilityType Movement, and Install also sets the type nibble (9, as 486..509 have) if it is still 0.</item>
/// <item>MoveHooks makes the after-move step run for it (stop-tile flag 2, as Encore Step) and calls AfterMove.</item>
/// <item>A Dark Knight unit that had learned the old slot (Swift Feet) now has Dread March learned: learned abilities
/// are kept per skillset slot.</item>
/// </list></summary>
internal static unsafe class DreadMarch
{
    public const ushort Id = 511, SwiftFeet = 488;
    public const int Range = 2, BraveLoss = 3;
    private const int SpecialSkillsetRva = 0x67F340, AuxRva = 0x787F80, SlotFirst = 16, SlotCount = 6;
    private const int UBrave = 0x2B, UStatus = 0x61, UX = 0x4F, UY = 0x50, UTeam = 0x1EE, UMoveAbility = 0x18;

    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint a, nint size, uint prot, out uint old);

    public static void Install(nint b, Action<string, bool> log)
    {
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

    /// <summary>From the after-move step (MoveHooks), once per move.</summary>
    public static void AfterMove(byte* u)
    {
        if (u == null || ReactionHooks.Units == null || ReactionHooks.AutoPtr == null || *ReactionHooks.AutoPtr != 0) return;
        if (*(ushort*)(u + UMoveAbility) != Id) return;
        try
        {
            for (int k = 0; k < 21; k++)
            {
                byte* o = Unit(k);
                if (o == u || !Present(o) || !Foes(o, u) || Dist(o, u) > Range) continue;
                BraveStacks.Event(k, -BraveLoss, "Dread March (Shaken)");
            }
        }
        catch { }
    }
}
