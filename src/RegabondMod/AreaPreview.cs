namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Area-damage preview, step 1: a read-only probe (2.20.0, Tests\areapreview.txt plus Logs\enable.txt; research/
/// area_preview.md). The goal is a forecast for every unit in an area attack (area spells, the axe cleave) using the
/// game's own forecast box and numbers. Two things are unknown and this probe logs both:
/// <list type="bullet">
/// <item>Whether the game already fills a forecast for every unit in the area. Each unit has its own result record at
/// unit +0x1BE (0x283C00 and 0x281CE8 write there through the 0x186AF70 pointer). The probe is fed by the targeting
/// area routine 0x27FFE8 (AxeCleave's hook, which runs it for every action, not only axes): when the targeted
/// action or tile changes, it logs the units on the marked tiles with their record bytes, and logs the previous
/// area's records again, since the forecast is written after the area.</item>
/// <item>Where the forecast box is. The first two area targets with two or more units ask for one UI dump that
/// includes the battle HUD's number pieces (the dumps used so far skipped the HUD).</item>
/// </list>
/// Off (no file): one bool test in the area hook. On: a key compare per area call; work only when the key changes,
/// at most 80 lines a session.
/// </summary>
internal static unsafe class AreaPreview
{
    public static bool On;
    private const int UnitSize = 0x200, Units = 21, RecFrom = 0x1B8, RecLen = 0x38, MaxLogs = 80, MaxDumps = 2;
    private static readonly byte[] _key = new byte[20];
    private static readonly List<int> _prev = new();
    private static int _logs, _dumps;
    private static byte* _units;

    /// <summary>After the game's targeting area routine: rec is its 20-byte action record, result what it returned.</summary>
    public static void Seen(byte* rec, int result, byte* units, byte* tiles, byte* width)
    {
        if (_logs >= MaxLogs) return;
        bool same = true;
        for (int k = 0; k < 20; k++) if (_key[k] != rec[k]) { same = false; break; }
        if (same) return;
        try
        {
            for (int k = 0; k < 20; k++) _key[k] = rec[k];
            _units = units;
            if (_prev.Count > 0)
            {
                var sb = new System.Text.StringBuilder("area preview: previous area's records now:");
                foreach (int i in _prev) sb.Append($"\n  unit {i}: {Rec(units + i * UnitSize)}");
                BattleLog.Write(sb.ToString()); _logs++;
            }
            _prev.Clear();
            for (int k = 0; k < Units; k++)
            {
                byte* o = units + k * UnitSize;
                if (o[1] == 0xFF) continue;
                int tile = o[0x4F] + o[0x50] * *width + ((o[0x51] >> 7) << 8);
                if ((tiles[tile * 8 + 5] & 0x80) != 0) _prev.Add(k);
            }
            var s = new System.Text.StringBuilder($"area preview: unit {rec[0]} kind {rec[1]} ability {*(ushort*)(rec + 2)} " +
                $"target kind {rec[0xA]} at {*(short*)(rec + 0xC)},{*(short*)(rec + 0x10)} level {*(short*)(rec + 0xE)}; " +
                $"area result {result}; {_prev.Count} unit(s) on marked tiles");
            foreach (int i in _prev) s.Append($"\n  {BattleLog.Unit(units + i * UnitSize)} HP {*(ushort*)(units + i * UnitSize + 0x30)}: {Rec(units + i * UnitSize)}");
            BattleLog.Write(s.ToString()); _logs++;
            if (_prev.Count >= 2 && _dumps < MaxDumps) { _dumps++; UiTextProbe.RequestDump($"area target {_dumps} (battle HUD included)", hud: true); }
        }
        catch (Exception e) { _logs = MaxLogs; BattleLog.Write($"area preview: off ({e.Message})"); }
    }

    private static string Rec(byte* u)
    {
        var sb = new System.Text.StringBuilder($"+{RecFrom:X}:");
        for (int k = 0; k < RecLen; k++) { if (k % 8 == 0) sb.Append(' '); sb.Append(u[RecFrom + k].ToString("X2")); }
        return sb.ToString();
    }
}
