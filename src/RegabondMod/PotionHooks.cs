using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Hybrid potions (2.11.0, Regabond 2026-12-23; research/hybrid_potions.md): Potion, Hi-Potion, X-Potion, Ether and
/// Hi-Ether restore a fixed amount plus a share of the target's max HP / MP. The game's item formulas 0x48 (HP, X x 10)
/// and 0x49 (MP, X x 10) are wrapped: the original runs (so the undead check, flags and preview stay the game's), then
/// the amount it wrote is replaced. Every way of using these items goes through them: Items, Throw Items, Auto-Potion,
/// enemy item use. Elixir (formula 0x4A, full restore) is untouched.
///
/// Auto-Potion (Regabond): instead of the lowest potion in stock, it picks the smallest potion whose heal covers the
/// unit's missing HP, or the largest in stock if none does. The game's 3-entry pick loop (0x283036, table 0x7154B8)
/// is replaced by a call to <see cref="Pick"/>; no volatile register is live there, and the loop's own "units that
/// always use a Potion" branch before it is kept.
/// </summary>
internal static unsafe class PotionHooks
{
    private const string HpSig = "48 83 EC 28 0F B6 0D ?? ?? ?? ?? B8 F0 00 00 00 66 03 C8 E8 ?? ?? ?? ?? 0F B6 48 01 0F B7 C1 66 C1 E0 02 66 03 C8 48 8B 05 ?? ?? ?? ?? 66 03 C9 66 89 48 06 48 83 C4 28 E9";
    private const string MpSig = "48 83 EC 28 0F B6 0D ?? ?? ?? ?? B8 F0 00 00 00 66 03 C8 E8 ?? ?? ?? ?? 0F B6 48 01 0F B7 C1 66 C1 E0 02 66 03 C8 48 8B 05 ?? ?? ?? ?? 66 03 C9 66 89 48 0C C6 40 27 10";
    // the Auto-Potion pick loop: mov eax,r15d; lea rcx,[table]; lea r8,[base]; movzx edx,[rcx]; cmp [rdx+r8+inv],r15b; ...
    private const string PickSig = "41 8B C7 48 8D 0D ?? ?? ?? ?? 4C 8D 05 ?? ?? ?? ?? 0F B7 11 46 38 BC 02 ?? ?? ?? ?? 75 11 41 03 C4 48 83 C1 02 83 F8 03 72 E7 E9";

    // item id -> (fixed, percent of max)
    private static readonly (int Fixed, int Pct)[] Hp = { (20, 10), (40, 20), (80, 30) };      // 0xF0..0xF2
    private static readonly (int Fixed, int Pct)[] Mp = { (10, 10), (25, 20) };                // 0xF3..0xF4

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    private static IHook<VoidFn>? _hpHook, _mpHook; private static VoidFn? _hpFn, _mpFn;
    private static byte* _itemIndex;   // 0x7B077E: item id - 0xF0
    private static byte** _result;     // 0x186AF70; the defender is the pointer before it (0x186AF68)
    private static byte* _inventory;   // 0x11A7C00: count per item id
    private static int _picks;

    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint address, nuint size, uint protect, out uint old);
    [DllImport("kernel32.dll")] private static extern bool FlushInstructionCache(nint process, nint address, nuint size);

    public static int Heal(int item, int max)
    {
        int i = item - 0xF0;
        if (i >= 0 && i < Hp.Length) return Hp[i].Fixed + max * Hp[i].Pct / 100;
        i -= Hp.Length;
        if (i >= 0 && i < Mp.Length) return Mp[i].Fixed + max * Mp[i].Pct / 100;
        return -1;
    }

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        nint hp = exe.Find(HpSig), mp = exe.Find(MpSig);
        if (hp == 0 || mp == 0) { log("potion formulas not found - potions keep their vanilla amounts.", true); return; }
        _itemIndex = (byte*)(hp + 11 + exe.Int32At(hp + 7));
        _result = (byte**)(hp + 0x2D + exe.Int32At(hp + 0x29));
        _hpHook = hooks.CreateHook<VoidFn>(_hpFn = OnHp, (long)hp).Activate();
        _mpHook = hooks.CreateHook<VoidFn>(_mpFn = OnMp, (long)mp).Activate();
        log($"hybrid potions: Potion 20+10%, Hi-Potion 40+20%, X-Potion 80+30% of max HP; Ether 10+10%, Hi-Ether 25+20% of max MP (hooks at 0x{hp - baseAddress:X}, 0x{mp - baseAddress:X}).", false);
        InstallPick(exe, baseAddress, log);
    }

    private static void InstallPick(ExeImage exe, nint baseAddress, Action<string, bool> log)
    {
        nint at = exe.Find(PickSig);
        if (at == 0) { log("Auto-Potion pick not found - it keeps using the lowest potion.", true); return; }
        // table entries must be the three potions, in vanilla order, and the loop must end with a jump right after
        ushort* table = (ushort*)(at + 10 + exe.Int32At(at + 6));
        nint b = at + 17 + exe.Int32At(at + 13);
        _inventory = (byte*)(b + exe.Int32At(at + 24));
        nint end = at + 0x2F;               // movzx eax, dx (the item id goes on from here)
        nint skip = at + 0x2F + exe.Int32At(at + 0x2B); // the loop's "nothing in stock" target
        if (table[0] != 0xF0 || table[1] != 0xF1 || table[2] != 0xF2 || exe.ByteAt(end) != 0x0F)
        { log("Auto-Potion pick doesn't match - it keeps using the lowest potion.", true); return; }

        delegate* unmanaged<byte*, int> fn = &Pick;
        var code = new List<byte> { 0x48, 0x89, 0xD9 };                          // mov rcx, rbx (the unit)
        code.AddRange(new byte[] { 0x48, 0xB8 }); code.AddRange(BitConverter.GetBytes((long)fn)); // mov rax, Pick
        code.AddRange(new byte[] { 0xFF, 0xD0 });                                // call rax
        code.AddRange(new byte[] { 0x85, 0xC0 });                                // test eax, eax
        code.AddRange(new byte[] { 0x0F, 0x84 });                                // je skip
        code.AddRange(BitConverter.GetBytes((int)(skip - (at + code.Count + 4))));
        code.AddRange(new byte[] { 0x89, 0xC2 });                                // mov edx, eax
        while (code.Count < 0x2F) code.Add(0x90);
        if (!VirtualProtect(at, 0x2F, 0x40, out uint old)) { log("Auto-Potion pick: memory protected - it keeps using the lowest potion.", true); return; }
        Marshal.Copy(code.ToArray(), 0, at, 0x2F);
        VirtualProtect(at, 0x2F, old, out _);
        FlushInstructionCache(-1, at, 0x2F);
        log($"Auto-Potion: uses the smallest potion that covers the missing HP, else the largest in stock (patch at 0x{at - baseAddress:X}).", false);
    }

    [UnmanagedCallersOnly]
    private static int Pick(byte* unit)
    {
        try
        {
            if (unit == null) return 0;
            int max = *(ushort*)(unit + 0x32), missing = max - *(ushort*)(unit + 0x30);
            int best = 0, bestHeal = int.MaxValue, top = 0, topHeal = -1;
            for (int id = 0xF0; id <= 0xF2; id++)
            {
                if (_inventory[id] == 0) continue;
                int h = Heal(id, max);
                if (h >= missing && h < bestHeal) { best = id; bestHeal = h; }
                if (h > topHeal) { top = id; topHeal = h; }
            }
            int pick = best != 0 ? best : top;
            if (BattleLog.On && _picks++ < 400)
                BattleLog.Write($"auto-potion: {BattleLog.Unit(unit)} missing {missing} HP; stock {_inventory[0xF0]}/{_inventory[0xF1]}/{_inventory[0xF2]} -> {(pick == 0 ? "none" : $"0x{pick:X} heals {Heal(pick, max)}")}");
            return pick;
        }
        catch { return 0; }
    }

    /// <summary>2.29.6: the item a non-menu action stands for (the Geomancy bonus's Potion/Ether/cure follow-ups run as
    /// kind 0x11 abilities, which never set the used-item byte, so the item formulas read a stale item and did nothing).</summary>
    public static bool SetItem(int itemId)
    {
        if (_itemIndex == null || itemId < 0xF0 || itemId > 0xFF) return false;
        *_itemIndex = (byte)(itemId - 0xF0);
        return true;
    }

    private static void OnHp()
    {
        _hpHook!.OriginalFunction();
        try
        {
            byte* r = *_result, d = *(_result - 1);
            if (r == null || d == null) return;
            int item = *_itemIndex + 0xF0, amount = Heal(item, *(ushort*)(d + 0x32));
            if (amount < 0 || item > 0xF2) return;
            amount = Math.Min(amount, 9999);
            if (*(short*)(r + 8) > 0) *(short*)(r + 8) = (short)amount;      // heal
            else if (*(short*)(r + 6) > 0) *(short*)(r + 6) = (short)amount; // undead: damage
        }
        catch { }
    }

    private static void OnMp()
    {
        _mpHook!.OriginalFunction();
        try
        {
            byte* r = *_result, d = *(_result - 1);
            if (r == null || d == null) return;
            int item = *_itemIndex + 0xF0;
            if (item < 0xF3 || item > 0xF4) return;
            *(short*)(r + 0xC) = (short)Math.Min(Heal(item, *(ushort*)(d + 0x36)), 999);
        }
        catch { }
    }
}
