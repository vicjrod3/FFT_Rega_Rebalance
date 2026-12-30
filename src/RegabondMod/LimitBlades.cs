using System.Runtime.InteropServices;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.40.x Cloud's Limit with any blade (Regabond 2026-12-30): sword, knight sword, katana or ninja blade.
/// The game keeps two weapon bits per battle unit (+0x1B6), set when its equipment is read (0x277A4C, once per
/// equipment change, not per frame): bit 4 when it holds the Materia Blade (item 0x20) or Materia Blade+ (0x100), bit 8
/// when it holds a sword, knight sword or fell sword (item type 3, 4 or 0x23). An ability's action byte 6 asks for them
/// (only the Limit rows ask for bit 4; Holy Sword / Dark Sword ask for bit 8). This rewrites that part of the routine so
/// bit 4 means "holds a blade": types 2 (ninja blade), 3, 4, 5 (katana) and 0x23; bit 8 is unchanged. The Limit rows
/// need bit 4 (byte 6 = 5, tools/limit_text.py). Cloud's job also equips katanas and ninja blades (JobData.xml).</summary>
internal static unsafe class LimitBlades
{
    private const string Sig = "44 0F B7 1E 66 41 83 FB 20 74 0B B8 00 01 00 00 66 44 3B D8 75 07 80 8B B6 01 00 00 04 " +
                               "41 0F B7 CB E8 ?? ?? ?? ?? 48 8B F8 0F B6 50 05 83 EA 03 74 0A 83 EA 01 74 05 83 FA 1F 75 07 " +
                               "80 8B B6 01 00 00 08";
    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint a, nint size, uint prot, out uint old);

    public static void Install(ExeImage exe, nint b, Action<string, bool> log)
    {
        nint f = exe.Find(Sig);
        if (f == 0) { log("Limit: weapon-bit code not found - Limit still needs the Materia Blade.", true); return; }
        nint call = f + 0x21, target = call + 5 + *(int*)(call + 1), p = f + 4;
        int rel = (int)(target - (p + 9));
        byte[] code =
        {
            0x41, 0x0F, 0xB7, 0xCB,                         // movzx ecx, r11w
            0xE8, 0, 0, 0, 0,                               // call Item_GetRecord
            0x48, 0x8B, 0xF8,                               // mov rdi, rax
            0x0F, 0xB6, 0x50, 0x05,                         // movzx edx, byte [rax+5]  (type)
            0x83, 0xFA, 0x03, 0x74, 29,                     // sword        -> both
            0x83, 0xFA, 0x04, 0x74, 24,                     // knight sword -> both
            0x83, 0xFA, 0x23, 0x74, 19,                     // fell sword   -> both
            0x83, 0xFA, 0x02, 0x74, 5,                      // ninja blade  -> blade
            0x83, 0xFA, 0x05, 0x75, 16,                     // not a katana -> end
            0x80, 0x8B, 0xB6, 0x01, 0x00, 0x00, 0x04, 0xEB, 7, // blade: or [rbx+1B6], 4; jmp end
            0x80, 0x8B, 0xB6, 0x01, 0x00, 0x00, 0x0C,       // both: or [rbx+1B6], 0x0C
            0x90, 0x90, 0x90, 0x90, 0x90, 0x90              // end (falls into cmp r11w, r12w)
        };
        if (code.Length != 63) { log("Limit: patch size mismatch - not applied.", true); return; }
        BitConverter.GetBytes(rel).CopyTo(code, 5);
        if (!VirtualProtect(p, code.Length, 0x40, out uint old)) { log("Limit: couldn't write the patch.", true); return; }
        Marshal.Copy(code, 0, p, code.Length);
        VirtualProtect(p, code.Length, old, out _);
        log($"Limit: any sword, knight sword, katana or ninja blade counts (patch at 0x{p - b:X}).", false);
    }
}
