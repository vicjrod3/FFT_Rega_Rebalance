using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// N1 item plan (Regabond 2026-12-30; research/new_items.md). Five Item-command slots get new jobs, two cures are merged:
/// <list type="bullet">
/// <item>X-Potion 242 -> Lion's Heart (Brave +6), Elixir 245 -> Saint's Candle (Faith +6), Maiden's Kiss 249 -> Hare's Foot
/// (Brave -6), Eye Drops 247 -> Ash of Doubt (Faith -6). Their chemist rows use Steel's formula 58 (always lands); the
/// formula is wrapped so these four write the Brave or Faith change themselves (the game applies it, shows it and clamps
/// it 0..100, as for Steel).</item>
/// <item>Rules: for the whole battle and never kept (taken back before the 1/4 carry-over); one use of each item per unit
/// per battle (a second one has no effect); opposites cancel exactly (the second gives back what the first moved); they
/// stack with abilities; usable on anyone. With the Brave/Faith stacks test on, the item moves the drift target too.</item>
/// <item>Echo Herbs 248 -> Oil Flask: formula 56 with a new inflict row (127: add Oil; also in ItemOptionsData.xml), and a radius-1 area (the user's
/// own tile left out). Items are single-target in the game, so the range code (resolve and preview) is wrapped for this
/// one item: the area is marked with the game's own area marker.</item>
/// <item>Antidote also cures Blind (inflict row 1), Gold Needle also cures Silence (row 5).</item>
/// <item>Move-Find tiles: X-Potion -> Hi-Potion, Elixir -> Phoenix Down, Maiden's Kiss -> Remedy, Eye Drops -> Antidote,
/// Echo Herbs -> Gold Needle (one pass over the exe table at load; the game copies a map's row when it loads it).</item>
/// </list>
/// Data writes once at load; the hooks run once per action / battle. No per-frame work. UNTESTED (hold, 2026-12-30).
/// Tests\nooilarea.txt keeps the Oil Flask single-target.
/// </summary>
internal static unsafe class BattleItems
{
    public const ushort LionsHeart = 242, SaintsCandle = 245, AshOfDoubt = 247, OilFlask = 248, HaresFoot = 249;
    public const int Amount = 6;
    private const int OilRow = 127; // 29-31 are the Performer rows; the disabled Antidote mod uses 122-126
    private const int UBrave = 0x2B, UFaith = 0x2D, UResult = 0x1BE;
    private const int FormulaAbilityRva = 0x7B0778, FormulaItemRva = 0x7B077A, DefenderRva = 0x186AF68;
    private const ushort Steel = 151, StandFastAbility = 226, DonorAbility = 1;

    private const string ChemSig = "48 8D 0D ?? ?? ?? ?? 41 0F B7 C2 48 8D 04 40 48 03 C1 EB 0B 48 8D 0D ?? ?? ?? ?? EB EA";
    private const string InflictSig = "45 0F B6 48 07 48 8D 15 ?? ?? ?? ?? 4B 8D 04 49 48 8D 0C 42";
    private const string MoveFindSig = "0F B7 D9 33 D2 48 8D 0D ?? ?? ?? ?? 41 B8 B8 0B 00 00";
    private const string SteelSig = "8A 0D ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 80 C9 80 88 48 18 C6 40 27 01 C3";
    private const string RangeInfoSig = "48 89 5C 24 08 48 89 74 24 10 48 89 7C 24 18 41 56 48 83 EC 20 0F B6 41 01 48 8B F9 48 8D 0D ?? ?? ?? ??";
    private const string ApplyShapeSig = "48 83 EC 48 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 44 24 38 BA 14 00 00 00 4C 8B C1 44 8B CA 48 8D 4C 24 20 E8 ?? ?? ?? ?? 0F B6 44 24 20 3C 15 0F 83 ?? ?? ?? ?? 8B D0 4C 8D 05 ?? ?? ?? ?? 48 C1 E2 09 42 80 BC 02 E1 3C 85 01 FF 0F 84";
    private const string MarkAreaSig = "48 89 5C 24 10 48 89 6C 24 18 56 57 41 54 41 55 41 56 48 83 EC 40 48 8B 05 ?? ?? ?? ?? 48 33 C4";
    private const string GetRecSig = "40 53 48 83 EC 20 48 63 D9 81 FB 6F 01 00 00 77 26 80 3D ?? ?? ?? ?? 00";
    // the same game functions BraveStacks hooks (Battle_ApplyActionResult, Battle_Init, the after-battle carry-over)
    private const string ApplySig = "48 89 5C 24 08 48 89 6C 24 18 48 89 74 24 20 57 41 54 41 55 41 56 41 57 48 83 EC 30 33 DB 4C 63 F1";
    private const string AfterSig = "48 89 5C 24 18 55 56 57 41 54 41 55 41 56 41 57 48 83 EC 20 4C 8B 25 ?? ?? ?? ??";
    private const string InitSig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 56 48 83 EC 20 33 FF BD 58 01 00 00";

    [Function(CallingConventions.Microsoft)] public delegate void VoidFn();
    [Function(CallingConventions.Microsoft)] public delegate int SlotFn(int slot);
    [Function(CallingConventions.Microsoft)] public delegate nint LongFn();
    [Function(CallingConventions.Microsoft)] public delegate int IntFn();
    [Function(CallingConventions.Microsoft)] public delegate int RangeInfoFn(nint action, nint outFlags);
    [Function(CallingConventions.Microsoft)] public delegate int ShapeFn(nint action);
    [Function(CallingConventions.Microsoft)] public delegate nint RecFn(uint id);

    private static IHook<VoidFn>? _steel; private static VoidFn? _steelFn;
    private static IHook<SlotFn>? _apply; private static SlotFn? _applyFn;
    private static IHook<LongFn>? _init; private static LongFn? _initFn;
    private static IHook<IntFn>? _after; private static IntFn? _afterFn;
    private static IHook<RangeInfoFn>? _range; private static RangeInfoFn? _rangeFn;
    private static IHook<ShapeFn>? _shape; private static ShapeFn? _shapeFn;
    private static ShapeFn? _markArea; private static RecFn? _rec;

    private static ushort* _formulaAbility; private static ushort* _formulaItem; private static byte** _defender; private static byte* _kinds;
    private static readonly int[] Used = new int[21], NetB = new int[21], NetF = new int[21];
    private static int _diag;
    private static bool Trial => ReactionHooks.AutoPtr != null && *ReactionHooks.AutoPtr != 0;

    /// <summary>1 Lion's Heart, 2 Saint's Candle, 3 Hare's Foot, 4 Ash of Doubt; 0 for any other item.</summary>
    private static int Kind(int item) => item switch { LionsHeart => 1, SaintsCandle => 2, HaresFoot => 3, AshOfDoubt => 4, _ => 0 };
    private static bool IsFaith(int kind) => kind == 2 || kind == 4;
    private static int Opposite(int kind) => kind switch { 1 => 3, 3 => 1, 2 => 4, 4 => 2, _ => 0 };

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, string modDir, Action<string, bool> log, List<object> keep)
    {
        WriteTables(exe, baseAddress, log);

        nint steel = exe.Find(SteelSig), apply = exe.Find(ApplySig), init = exe.Find(InitSig), after = exe.Find(AfterSig);
        if (steel == 0 || apply == 0 || init == 0 || after == 0)
            log($"Brave/Faith items: game code not found ({steel != 0}{apply != 0}{init != 0}{after != 0}) - they act as Steel (Brave + the action's Y).", true);
        else
        {
            _formulaAbility = (ushort*)(baseAddress + FormulaAbilityRva);
            _formulaItem = (ushort*)(baseAddress + FormulaItemRva);
            _defender = (byte**)(baseAddress + DefenderRva);
            _steel = hooks.CreateHook<VoidFn>(_steelFn = OnSteel, (long)steel).Activate();
            _apply = hooks.CreateHook<SlotFn>(_applyFn = OnApply, (long)apply).Activate();
            _init = hooks.CreateHook<LongFn>(_initFn = OnInit, (long)init).Activate();
            _after = hooks.CreateHook<IntFn>(_afterFn = OnAfter, (long)after).Activate();
            keep.Add(_steel); keep.Add(_apply); keep.Add(_init); keep.Add(_after);
            log($"Brave/Faith items: Lion's Heart / Hare's Foot Brave +/-{Amount}, Saint's Candle / Ash of Doubt Faith +/-{Amount}; battle only, once each per unit, opposites cancel (formula 58 at 0x{steel - baseAddress:X}).", false);
        }

        if (File.Exists(Path.Combine(modDir, "Tests", "nooilarea.txt"))) { log("Oil Flask: single target (Tests\\nooilarea.txt).", false); return; }
        nint range = exe.Find(RangeInfoSig), shape = exe.Find(ApplyShapeSig), mark = exe.Find(MarkAreaSig), rec = exe.Find(GetRecSig);
        if (range == 0 || shape == 0 || mark == 0 || rec == 0)
        { log($"Oil Flask area: game code not found ({range != 0}{shape != 0}{mark != 0}{rec != 0}) - single target.", true); return; }
        _kinds = (byte*)(range + 0x23 + exe.Int32At(range + 0x1F)); // g_CommandKind (lea rcx, [table] in BattleAction_GetRangeInfo)
        _markArea = hooks.CreateWrapper<ShapeFn>((long)mark, out _);
        _rec = hooks.CreateWrapper<RecFn>((long)rec, out _);
        _range = hooks.CreateHook<RangeInfoFn>(_rangeFn = OnRangeInfo, (long)range).Activate();
        _shape = hooks.CreateHook<ShapeFn>(_shapeFn = OnShape, (long)shape).Activate();
        keep.Add(_range); keep.Add(_shape);
        log($"Oil Flask: Oil on a radius-1 area, the user's tile left out (range hooks 0x{range - baseAddress:X}, 0x{shape - baseAddress:X}).", false);
    }

    // ---- data written once at load ----------------------------------------------------------------------------------

    private static void WriteTables(ExeImage exe, nint baseAddress, Action<string, bool> log)
    {
        nint chem = exe.Find(ChemSig), infl = exe.Find(InflictSig), mf = exe.Find(MoveFindSig);
        if (chem == 0 || infl == 0) { log($"item rows not found ({chem != 0}{infl != 0}) - the five new items keep their old effects.", true); }
        else
        {
            byte* c = (byte*)(chem + 0x1B + exe.Int32At(chem + 0x17));    // chemist rows (ids 0xF0..0xFF, 3 bytes)
            byte* r = (byte*)(infl + 12 + exe.Int32At(infl + 8));               // inflict rows (6 bytes)
            // the rows must still be the game's: X-Potion 48 0F 00, Echo Herbs 38 00 03, Antidote row 10 00 00 00 80 00
            if (c[(LionsHeart - 0xF0) * 3] != 0x48 || c[(OilFlask - 0xF0) * 3 + 2] != 3 || r[6] != 0x10)
                log("item rows don't match the game's - the five new items keep their old effects.", true);
            else
            {
                foreach (int id in new[] { LionsHeart, SaintsCandle, AshOfDoubt, HaresFoot })
                { byte* e = c + (id - 0xF0) * 3; e[0] = 58; e[1] = Amount; e[2] = 0; }
                byte* o = c + (OilFlask - 0xF0) * 3; o[0] = 56; o[1] = 0; o[2] = OilRow;
                byte* oil = r + 6 * OilRow; oil[0] = 0x80; oil[3] = 0x80;         // add Oil (status 16: byte 2, 0x80)
                r[6 * 1 + 2] |= 0x20;                                              // Antidote: + Blind (status 10)
                r[6 * 5 + 2] |= 0x08;                                              // Gold Needle: + Silence (status 12)
                log("items: Lion's Heart, Saint's Candle, Hare's Foot, Ash of Doubt (formula 58), Oil Flask (adds Oil); Antidote + Blind, Gold Needle + Silence.", false);
            }
        }
        if (mf == 0) { log("Move-Find table not found - finds keep the old item ids.", true); return; }
        byte* t = (byte*)(mf + 12 + exe.Int32At(mf + 8));
        int n = 0;
        for (int i = 0; i < 128 * 4; i++)
            for (int k = 2; k <= 4; k += 2)
            {
                short* id = (short*)(t + i * 6 + k);
                short to = *id switch { 242 => 241, 245 => 253, 249 => 252, 247 => 246, 248 => 250, _ => *id };
                if (to != *id) { *id = to; n++; }
            }
        log($"Move-Find: {n} finds of the five changed items remapped (X-Potion -> Hi-Potion, Elixir -> Phoenix Down, Maiden's Kiss -> Remedy, Eye Drops -> Antidote, Echo Herbs -> Gold Needle).", false);
    }

    // ---- Brave / Faith items ------------------------------------------------------------------------------------------

    /// <summary>The item of the action being worked out, when it is one of the four (Steel and Stand Fast pass through).</summary>
    private static int CurrentKind()
    {
        int ab = *_formulaAbility;
        if (ab == Steel || ab == StandFastAbility) return 0;
        if (ab >= 368 && ab <= 381) return Kind(ab - 0x80);
        return Kind(*_formulaItem);
    }

    private static int SlotOf(byte* u)
    {
        if (u == null || ReactionHooks.Units == null) return -1;
        long d = u - ReactionHooks.Units;
        return d >= 0 && d < 21 * 0x200 && d % 0x200 == 0 ? (int)(d / 0x200) : -1;
    }

    private static void OnSteel()
    {
        int kind;
        try { kind = CurrentKind(); } catch { kind = 0; }
        if (_diag < 20 && BattleLog.On) { _diag++; BattleLog.Write($"items diag: formula 58 ability {*_formulaAbility} item {*_formulaItem} -> kind {kind}"); }
        if (kind == 0) { _steel!.OriginalFunction(); return; }
        try
        {
            byte* d = *_defender; int s = SlotOf(d);
            byte* r = d + UResult;
            if (s < 0) { _steel!.OriginalFunction(); return; }
            if ((Used[s] & (1 << kind)) != 0) { r[0] = 0; r[2] = 7; *(short*)(r + 0x2C) = 0; return; } // already used on this unit: no effect
            bool faith = IsFaith(kind);
            int delta = (Used[s] & (1 << Opposite(kind))) != 0 ? -(faith ? NetF[s] : NetB[s]) : (kind <= 2 ? Amount : -Amount);
            byte b = delta > 0 ? (byte)(0x80 | Math.Min(delta, 127)) : (byte)Math.Min(-delta, 127);
            r[faith ? 0x19 : 0x18] = b;
            r[0x27] |= 1;
        }
        catch { }
    }

    private static int OnApply(int slot)
    {
        if (Trial || slot < 0 || slot > 20 || ReactionHooks.Units == null) return _apply!.OriginalFunction(slot);
        int kind = 0, b0 = 0, f0 = 0; byte* u = null;
        try
        {
            u = ReactionHooks.Units + slot * 0x200; byte* r = u + UResult;
            if (u[1] != 0xFF && r[0] != 0 && (r[0x27] & 1) != 0) kind = CurrentKind();
            b0 = u[UBrave]; f0 = u[UFaith];
        }
        catch { kind = 0; }
        int res = _apply!.OriginalFunction(slot);
        if (kind == 0) return res;
        try
        {
            if ((Used[slot] & (1 << kind)) != 0) return res;
            Used[slot] |= 1 << kind;
            bool faith = IsFaith(kind);
            int moved = faith ? u[UFaith] - f0 : u[UBrave] - b0;
            if (faith) NetF[slot] += moved; else NetB[slot] += moved;
            if (BraveStacks.On) BraveStacks.ItemShift(slot, faith, moved);
            if (BattleLog.On) BattleLog.Write($"items: unit {slot} {(kind switch { 1 => "Lion's Heart", 2 => "Saint's Candle", 3 => "Hare's Foot", _ => "Ash of Doubt" })}: {(faith ? "Faith" : "Brave")} {(faith ? f0 : b0)} -> {(faith ? u[UFaith] : u[UBrave])} (items net {(faith ? NetF[slot] : NetB[slot])})");
        }
        catch { }
        return res;
    }

    private static nint OnInit()
    {
        Array.Clear(Used); Array.Clear(NetB); Array.Clear(NetF); _diag = 0;
        return _init!.OriginalFunction();
    }

    /// <summary>Before the game carries 1/4 of each in-battle change over: the items' own change is taken back. The
    /// Brave/Faith stacks test resets everything itself, so this steps aside then.</summary>
    private static int OnAfter()
    {
        if (!BraveStacks.On && ReactionHooks.Units != null)
        {
            try
            {
                for (int k = 0; k < 21; k++)
                {
                    if (NetB[k] == 0 && NetF[k] == 0) continue;
                    byte* u = ReactionHooks.Units + k * 0x200;
                    if (u[1] == 0xFF) continue;
                    int b = u[UBrave], f = u[UFaith];
                    u[UBrave] = (byte)Math.Clamp(b - NetB[k], 0, 100); u[UFaith] = (byte)Math.Clamp(f - NetF[k], 0, 100);
                    if (BattleLog.On) BattleLog.Write($"items: battle over, unit {k} Brave {b} -> {u[UBrave]}, Faith {f} -> {u[UFaith]} (item changes not kept)");
                }
            }
            catch { }
        }
        Array.Clear(Used); Array.Clear(NetB); Array.Clear(NetF);
        return _after!.OriginalFunction();
    }

    // ---- Oil Flask area ------------------------------------------------------------------------------------------------

    private static bool IsOil(nint action)
    {
        byte* a = (byte*)action;
        return a != null && *(short*)(a + 2) == OilFlask + 0x80 && _kinds[a[1]] == 1;
    }

    /// <summary>Marks a radius-1 diamond around the target with the game's area marker: a stock ability's action record
    /// is lent for the call (its area bytes set, then put back). Returns what BattleRange_ApplyShape would.</summary>
    private static int OilArea(nint action)
    {
        byte* a = (byte*)action;
        if (a[0] >= 21 || ReactionHooks.Units[a[0] * 0x200 + 1] == 0xFF || (a[0xA] == 6 && a[0xB] >= 21)) return -1;
        byte* buf = stackalloc byte[0x20];
        for (int i = 0; i < 0x14; i++) buf[i] = a[i];
        *(short*)(buf + 2) = (short)DonorAbility;
        byte* rec = (byte*)_rec!(DonorAbility);
        if (rec == null) return -1;
        byte r1 = rec[1], r2 = rec[2], r3 = rec[3], r4 = rec[4], r6 = rec[6];
        int n;
        try { rec[1] = 1; rec[2] = 2; rec[3] = 0; rec[4] = 0x01; rec[6] = 0; n = _markArea!((nint)buf); }
        finally { rec[1] = r1; rec[2] = r2; rec[3] = r3; rec[4] = r4; rec[6] = r6; }
        return n == 0 ? 1 : n == -1 ? -1 : 0;
    }

    private static int OnRangeInfo(nint action, nint outFlags)
    {
        try { if (IsOil(action)) { *(byte*)outFlags = 0; return OilArea(action); } } catch { }
        return _range!.OriginalFunction(action, outFlags);
    }

    private static int OnShape(nint action)
    {
        try { if (IsOil(action)) return OilArea(action); } catch { }
        return _shape!.OriginalFunction(action);
    }
}
