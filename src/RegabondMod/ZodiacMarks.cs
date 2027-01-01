using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// N7 / Z1 (Regabond, 2026-12-30; research/zodiac_indicator.md): during a unit's turn, every other unit's tile shows a
/// coloured tile (2027-01-01: the whole tile, was a small square) for its zodiac compatibility with the active unit:
/// <list type="bullet">
/// <item>green = best (150%);</item>
/// <item>bright blue = good (125%);</item>
/// <item>red = bad (75%);</item>
/// <item>faint white = neutral.</item>
/// </list>
/// Allies and enemies alike.
///
/// The colours are the game's own tile marks, kinds 12 / 11 / 14 / 3 (TileMarks_ToOverlayIds, fft-tic-reference), set in the
/// tile panel's mark word. Green and bright blue would hide a target range's yellow, so they come off a tile when the yellow goes on.
///
/// When it runs (no per-frame work):
/// <list type="bullet">
/// <item>at each turn start (from PerformerHooks' turn hook);</item>
/// <item>right after the game clears kinds 2/6/7/8 itself (TileOverlay_ClearKind with kind 8, which it calls only when
/// the battle state changes to or from 0).</item>
/// </list>
/// Only the bits this class set are ever cleared, so another mod's or the game's own marks stay.
///
/// The compatibility rule is the game's (Formula_Zodiac / Zodiac_PairClass):
/// <list type="bullet">
/// <item>the sign is the top nibble of the u16 at +8, and 12 means none;</item>
/// <item>the class comes from |a - b| through 0,0,0,1,2,0,3,0,2,1,0,0;</item>
/// <item>class 3 (opposite signs) is 150, or 75 when either unit is a monster (+6 bit 0x20).</item>
/// </list>
///
/// Treasure Master (prawl) lights treasure tiles through the map mesh's own face bytes, not these mark bits, so the two
/// don't touch each other's data. A unit on a treasure tile shows both looks.
///
/// Off with Tests\nozodiacmarks.txt.
/// </summary>
internal static unsafe class ZodiacMarks
{
    // TileOverlay_ClearKind (0x0D9E80): SetMarkBit(overlay, kind, 0, tile) for tiles 0..0x1FF
    private const string ClearKindSig = "48 89 5C 24 08 57 48 83 EC 20 8B DA 48 8B F9 45 33 C9 45 33 C0 8B D3 48 8B CF E8 ?? ?? ?? ?? 41 FF C1 41 81 F9 00 02 00 00 72 E7";
    private const int TurnSlotRva = 0x7B0708, MapWidthRva = 0xC6AD6A; // g_BattleMapSize (width byte)
    // Regabond 2027-01-01 ("hard to see", picked "Full coloured tiles"; "Green, Blue, White, Red is probably the better
    // order of colors"): whole-tile colours of the game's own marks: kind 12 green = best, 11 bright blue = good, 14 faint
    // white = neutral, 3 red = bad (was the small squares 6 / 8 / 7). 12 and 11 would hide a target range's yellow (4) on
    // that tile, so they are taken off while kind 4 is set there. The R14 tile has the yellow-green outline (9; was the full orange tile 10, "the hold tile could be a small square or a tile outline").
    private const int KindBest = 12, KindGood = 11, KindNeutral = 14, KindBad = 3, KindTarget = 4;
    private const int KindLastCleared = 8;
    private const uint GameCleared = (1u << 2) | (1u << 3) | (1u << 4) | (1u << 6) | (1u << 7) | (1u << 8) | (1u << 9) | (1u << 10);
    private const int PanelEntries = 0x18, EntrySize = 12, Tiles = 0x200, Changed = 0x182C;
    private static readonly byte[] PairClass = { 0, 0, 0, 1, 2, 0, 3, 0, 2, 1, 0, 0 };

    [Function(CallingConventions.Microsoft)] public delegate void ClearKindFn(nint overlay, int kind);
    [Function(CallingConventions.Microsoft)] public delegate void SetMarkFn(nint overlay, int kind, int on, int tile);
    private static IHook<SetMarkFn>? _set; private static SetMarkFn? _setFn;
    private static IHook<ClearKindFn>? _clear; private static ClearKindFn? _clearFn;
    private static nint _overlay;
    private static int* _turnSlot; private static byte* _width;
    private static readonly List<(int tile, uint bit)> Ours = new();
    public static bool On { get; private set; }
    /// <summary>R14 (Missions): a ground tile (x + y * width) drawn with the game's yellow-green tile outline (kind 9) at every
    /// refresh, or -1.</summary>
    public static int HoldTile = -1;
    private const int KindHold = 9;

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint b, string modDir, Action<string, bool> log, List<object> keep)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "nozodiacmarks.txt"))) { log("zodiac marks: off (Tests\\nozodiacmarks.txt).", false); return; }
        nint f = exe.Find(ClearKindSig);
        if (f == 0) { log("zodiac marks: tile mark routine not found - no compatibility squares.", true); return; }
        _turnSlot = (int*)(b + TurnSlotRva);
        _width = (byte*)(b + MapWidthRva);
        _clear = hooks.CreateHook<ClearKindFn>(_clearFn = OnClearKind, (long)f).Activate();
        keep.Add(_clear); keep.Add(_clearFn);
        // TileOverlay_SetMarkBit (the call at +26 of the clear routine): a target range's yellow going on a tile we
        // coloured bright blue takes our colour off that tile (it comes back at the next re-mark)
        nint setMark = f + 31 + exe.Int32At(f + 27);
        _set = hooks.CreateHook<SetMarkFn>(_setFn = OnSetMark, (long)setMark).Activate();
        keep.Add(_set); keep.Add(_setFn);
        On = true;
        log($"zodiac marks: compatibility tiles with the active unit (green 150%, bright blue 125%, faint white neutral, red 75%; hook at 0x{f - b:X}).", false);
    }

    private static void OnClearKind(nint overlay, int kind)
    {
        _clear!.OriginalFunction(overlay, kind);
        try
        {
            _overlay = overlay;
            if (kind == KindHold && HoldTile >= 0) { Ours.RemoveAll(o => o.tile == HoldTile && o.bit == 1u << KindHold); Refresh(null, holdOnly: true); return; }
            if (kind != KindLastCleared) return; // 2, 6, 7, 8 in that order: re-mark once 8 is cleared
            // the game just cleared kinds 2-4 and 6-10 (ours among them); 11, 12 and 14 stay ours to take back
            Ours.RemoveAll(o => (o.bit & GameCleared) != 0);
            int t = *_turnSlot;
            Refresh(t >= 0 && t < 21 ? ReactionHooks.Units + t * 0x200 : null);
        }
        catch { }
    }

    private static void OnSetMark(nint overlay, int kind, int on, int tile)
    {
        _set!.OriginalFunction(overlay, kind, on, tile);
        if (kind != KindTarget || on == 0 || Ours.Count == 0) return;
        try
        {
            for (int i = Ours.Count - 1; i >= 0; i--)
            {
                if (Ours[i].tile != tile || (Ours[i].bit != 1u << KindBest && Ours[i].bit != 1u << KindGood)) continue;
                byte* ov = (byte*)overlay;
                *(uint*)(ov + PanelEntries + EntrySize * tile) &= ~Ours[i].bit;
                Ours.RemoveAt(i);
                ov[Changed] |= 1;
            }
        }
        catch { }
    }

    /// <summary>Called at the start of each unit's turn (not during the AI's practice runs).</summary>
    public static void TurnStart(byte* unit)
    {
        if (!On || _overlay == 0) return;
        try { Refresh(unit); } catch { }
    }

    private static void Refresh(byte* active, bool holdOnly = false)
    {
        byte* ov = (byte*)_overlay;
        if (ov == null) return;
        bool changed = false;
        if (holdOnly) goto hold;
        foreach (var (tile, bit) in Ours) // take back only what we set
        {
            uint* w = (uint*)(ov + PanelEntries + EntrySize * tile);
            if ((*w & bit) != 0) { *w &= ~bit; changed = true; }
        }
        Ours.Clear();
        byte* units = ReactionHooks.Units;
        if (active != null && units != null && Present(active))
        {
            int width = *_width;
            for (int i = 0; i < 21; i++)
            {
                byte* u = units + i * 0x200;
                if (u == active || !Present(u)) continue;
                int kind = Kind(active, u);
                if (kind < 0) continue;
                int tile = u[0x4F] + u[0x50] * width + ((u[0x51] & 0x80) != 0 ? 0x100 : 0);
                if (tile < 0 || tile >= Tiles) continue;
                uint bit = 1u << kind;
                uint* w = (uint*)(ov + PanelEntries + EntrySize * tile);
                if ((*w & bit) != 0) continue; // already set by the game: not ours to clear later
                *w |= bit; changed = true;
                Ours.Add((tile, bit));
            }
        }
    hold:
        if (HoldTile >= 0 && HoldTile < Tiles)
        {
            uint* w = (uint*)(ov + PanelEntries + EntrySize * HoldTile);
            uint bit = 1u << KindHold;
            if ((*w & bit) == 0) { *w |= bit; changed = true; Ours.Add((HoldTile, bit)); }
        }
        if (changed) ov[Changed] |= 1; // the panel redraws once
    }

    private static bool Present(byte* u) => u[1] != 0xFF && (u[0x61] & 0x60) == 0;

    /// <summary>The mark kind for the pair, or -1 for neutral / no sign.</summary>
    public static int Kind(byte* a, byte* t)
    {
        int sa = a[9] >> 4, st = t[9] >> 4;
        if (sa >= 12 || st >= 12) return -1;
        int c = PairClass[Math.Abs(sa - st)];
        if (c == 3) c = ((a[6] | t[6]) & 0x20) != 0 ? 1 : 5;
        return c switch { 5 => KindBest, 2 => KindGood, 1 => KindBad, _ => KindNeutral };
    }
}
