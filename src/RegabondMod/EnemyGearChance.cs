using System.Runtime.InteropServices;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>PS5b (Regabond 2027-01-01: "1 in 4, champions always"; research/enemy_gear_audit.md section 7).
/// <list type="bullet">
/// <item>The game picks a generic enemy's gear for a 0xFE slot with UnitWork_PickStartingItem (0x140277F10), called
/// only from UnitWork_ApplyStartingEquipment (0x140277564, args: unit work record, 40-byte battle entry).</item>
/// <item>When that pick is one of the listed Protect/Shell/Reraise pieces (Protect Ring, Aegis Shield, Platinum Armor,
/// Platinum Shield, Angel Ring) and the unit is a generic enemy, it is kept 1 time in 4. Otherwise the game picks again
/// with the listed items flagged Rare for that one call (the game's own skip flag, item record +3 bit 0x02, restored
/// right after), so the unit gets the next item the game would have given. If nothing else fits, the first pick stays.</item>
/// <item>Named units (entry byte 2 not 0xFE/0xFF), player-side units and the Tactician champion (entry level byte
/// party + 3, HardMode.Champion) keep their picks. Fixed gear in the battle entry is never picked, so it is untouched.</item>
/// <item>Runs only while a battle builds its units (about 5 calls per unit): no per-frame work. Tests\nops5b.txt: off.</item>
/// </list></summary>
internal static unsafe class EnemyGearChance
{
    private const string ApplySig = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 41 56 41 57 48 83 EC 20 48 8B D9 48 8B EA 0F B6";
    private const string PickSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 56 41 57 48 81 EC A0 00 00 00 44 0F B6 D2 45 8A F1 45";
    private const int ItemTableRva = 0x80EA90, ItemSize = 12, RareBit = 0x02, KeepOneIn = 4;
    private static readonly byte[] Listed = { 220, 136, 180, 138, 223 };   // Protect Ring, Aegis, Platinum Armor/Shield, Angel Ring

    [Function(CallingConventions.Microsoft)] public delegate void ApplyFn(nint work, nint entry);
    [Function(CallingConventions.Microsoft)] public delegate byte PickFn(nint work, byte kind, byte weaponFlags, byte category);
    private static IHook<ApplyFn>? _apply; private static ApplyFn? _applyFn;
    private static IHook<PickFn>? _pick; private static PickFn? _pickFn;
    private static nint _base; private static byte* _entry;
    private static readonly Random Rng = new();

    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(nint address, nuint size, uint protect, out uint old);

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, string modDir, Action<string, bool> log, List<object> keep)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nops5b.txt"))) { log("enemy gear chance: off (Tests\\nops5b.txt).", false); return; }
        _base = b;
        nint a = exe.Find(ApplySig), p = exe.Find(PickSig);
        if (a == 0 || p == 0) { log("enemy gear chance: code not found - game's picks kept.", true); return; }
        foreach (byte id in Listed)   // the item table is patched in place by the loader; make the flag bytes writable once
            if (!VirtualProtect(b + ItemTableRva + id * ItemSize + 3, 1, 0x40, out _)) { log("enemy gear chance: item table protected - off.", true); return; }
        _apply = hooks.CreateHook<ApplyFn>(_applyFn = OnApply, (long)a).Activate(); keep.Add(_apply);
        _pick = hooks.CreateHook<PickFn>(_pickFn = OnPick, (long)p).Activate(); keep.Add(_pick);
        log($"enemy gear chance: generics keep Protect/Shell/Reraise gear 1 in {KeepOneIn}.", false);
    }

    private static void OnApply(nint work, nint entry)
    {
        _entry = (byte*)entry;
        try { _apply!.OriginalFunction(work, entry); }
        finally { _entry = null; }
    }

    private static byte OnPick(nint work, byte kind, byte weaponFlags, byte category)
    {
        byte id = _pick!.OriginalFunction(work, kind, weaponFlags, category);
        try
        {
            byte* e = _entry;
            if (e == null || Array.IndexOf(Listed, id) < 0) return id;
            if (e[2] is not (0xFE or 0xFF) || (e[24] & 0x30) != 0x10) return id;           // named or not an enemy
            if (e[3] == 100 + HardMode.ChampionAbove - HardMode.LevelShift) return id;     // the champion keeps it
            if (Rng.Next(KeepOneIn) == 0) return id;
            byte* t = (byte*)(_base + ItemTableRva);
            var was = new byte[Listed.Length];
            for (int i = 0; i < Listed.Length; i++) { was[i] = t[Listed[i] * ItemSize + 3]; t[Listed[i] * ItemSize + 3] |= RareBit; }
            byte again;
            try { again = _pick.OriginalFunction(work, kind, weaponFlags, category); }
            finally { for (int i = 0; i < Listed.Length; i++) t[Listed[i] * ItemSize + 3] = was[i]; }
            if (BattleLog.On) BattleLog.Write($"enemy gear chance: item {id} -> {(again == 0xFE ? id : again)}");
            return again == 0xFE ? id : again;
        }
        catch { return id; }
    }
}
