using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;

namespace FFT.Regabonds.Rebalance;

/// <summary>2.10.5: hooks on leaf functions whose callers keep values in volatile registers across the call.
/// The game's compiler knows the leaf leaves, say, r11 alone, so a caller may hold a pointer there; managed hook code
/// clobbers it (the 2.10.4 crash on enemy turns: Shirahadori's roll caller wrote through a trashed r11 to address 2).
/// The hook jumps to a small stub that saves the given registers, calls the managed hook, and restores them.</summary>
internal static unsafe class RegSave
{
    [DllImport("kernel32.dll")] private static extern nint VirtualAlloc(nint addr, nuint size, uint type, uint protect);

    /// <param name="regs">register numbers to keep: 1 = rcx, 2 = rdx, 8..15 = r8..r15 (rax is the return value).</param>
    public static IHook<T> CreateHook<T>(IReloadedHooks hooks, T fn, long address, params int[] regs) where T : Delegate
    {
        nint target = Marshal.GetFunctionPointerForDelegate(fn);
        var code = new List<byte>();
        foreach (int r in regs) { if (r >= 8) code.Add(0x41); code.Add((byte)(0x50 + (r & 7))); } // push rN
        byte pad = (byte)(regs.Length % 2 == 1 ? 0x20 : 0x28);                                 // shadow space, rsp 16-aligned at the call
        code.AddRange(new byte[] { 0x48, 0x83, 0xEC, pad });                                   // sub rsp, pad
        code.AddRange(new byte[] { 0x48, 0xB8 }); code.AddRange(BitConverter.GetBytes((long)target)); // mov rax, target
        code.AddRange(new byte[] { 0xFF, 0xD0 });                                              // call rax
        code.AddRange(new byte[] { 0x48, 0x83, 0xC4, pad });                                   // add rsp, pad
        for (int i = regs.Length - 1; i >= 0; i--) { if (regs[i] >= 8) code.Add(0x41); code.Add((byte)(0x58 + (regs[i] & 7))); } // pop rN
        code.Add(0xC3);                                                                        // ret
        nint stub = VirtualAlloc(0, (nuint)code.Count, 0x3000, 0x40);                          // commit|reserve, RWX
        if (stub == 0) throw new InvalidOperationException("stub memory");
        Marshal.Copy(code.ToArray(), 0, stub, code.Count);
        return hooks.CreateHook<T>((void*)stub, address);
    }
}
