using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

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
    // 2.24.0 display (Regabond, 2026-12-26: "just having the base damage with no hit chance ... would be great"): when
    // the aimed area holds 2+ units, the game's own forecast box (AttackInfo .../TextDamage, which shows the cursor
    // unit's damage) lists every unit's forecast HP damage, e.g. "37, 61, 50". The numbers are the game's own
    // whole-area forecast (below); the text is written by UiTextProbe on its gated UI frames, only over the number the
    // game wrote. Logging is separate (Logs\enable.txt).
    public static string? Wanted; public static int[]? WantedValues; public static long WantedAt;
    private const int UnitSize = 0x200, Units = 21, RecFrom = 0x1B8, RecLen = 0x38, MaxLogs = 80, MaxDumps = 2;
    private static readonly byte[] _key = new byte[20];
    private static readonly List<int> _prev = new();
    private static int _logs, _dumps;
    private static byte* _units;

    // 2.22.0 step 2 (research/test_run_2_21.md): the records aren't filled while aiming, so on each aim change the
    // probe runs the AI's whole-area forecast for the aimed action once: the action routine 0x281CE8 (unit index, out
    // list) with the "auto" flag 0x186AF80 = 1 (no random rolls), as the AI scorer 0x38ABA4 does. The unit's action
    // record (+0x1A0) gets the aimed record for the call; it, the flag and every unit's result bytes are put back
    // afterwards. The listed units' records are logged. Re-entry (the routine runs the area code again) is skipped.
    private const string ActionSig = "48 89 5C 24 18 55 56 57 41 54 41 55 41 56 41 57 48 8B EC 48 83 EC 50 48 8B 05 ?? ?? ?? ?? 48 33 C4 48 89 45 F0 66 0F 6F 05 ?? ?? ?? ?? 45 33 ED";
    private const string AutoFlagSig = "C7 05 ?? ?? ?? ?? 01 00 00 00 4C 8D 05 ?? ?? ?? ?? 89 35 ?? ?? ?? ?? 49 8B D7";
    [Function(CallingConventions.Microsoft)] public delegate long ActionFn(int unit, byte* list);
    private static ActionFn? _action; private static int* _autoFlag; private static bool _inside;
    public static void Install(ExeImage exe, IReloadedHooks hooks, Action<string, bool> log)
    {
        if (!On) return;
        nint a = exe.Find(ActionSig), f = exe.Find(AutoFlagSig);
        if (a == 0 || f == 0) { log("area preview: AI forecast routine not found (probe logs records only).", true); return; }
        _action = hooks.CreateWrapper<ActionFn>((long)a, out _);
        _autoFlag = (int*)(f + 10 + *(int*)(f + 2));
        log("area preview probe: runs the AI's whole-area forecast on each aim change (TEST).", false);
    }

    private static void Forecast(byte* rec, byte* units)
    {
        int unit = rec[0];
        if (_action == null || _inside || unit >= Units) return;
        byte* u = units + unit * UnitSize;
        bool own = rec == u + 0x1A0;
        byte* saveRec = stackalloc byte[20];
        byte* saveRes = stackalloc byte[Units * RecLen];
        byte* list = stackalloc byte[0x100];
        for (int k = 0; k < 0x100; k++) list[k] = 0xFF;
        for (int k = 0; k < 20; k++) saveRec[k] = u[0x1A0 + k];
        for (int i = 0; i < Units; i++) for (int k = 0; k < RecLen; k++) saveRes[i * RecLen + k] = units[i * UnitSize + RecFrom + k];
        int flag = *_autoFlag;
        long r;
        _inside = true;
        try
        {
            if (!own) for (int k = 0; k < 20; k++) u[0x1A0 + k] = rec[k];
            *_autoFlag = 1;
            r = _action(unit, list);
            var sb = new System.Text.StringBuilder($"area preview: AI forecast (record {(own ? "is the unit's own" : "copied in")}) returned {r}; list:");
            var dmg = new List<int>();
            for (int k = 2; k < 0x40 && list[k] != 0xFF; k++)
            {
                int t = list[k];
                if (t >= Units) break;
                byte* o = units + t * UnitSize;
                dmg.Add(*(ushort*)(o + 0x1C4));
                // 2.23.3: decoded from the 2.23.1 run: HP damage is the u16 at unit +0x1C4 (result +0x0C), the hit
                // chance the byte at +0x1EA (result +0x2C, what the AI adds to its score).
                sb.Append($"\n  {BattleLog.Unit(o)} HP {*(ushort*)(o + 0x30)}: damage {*(ushort*)(o + 0x1C4)}, hit {o[0x1EA]}%; {Rec(o)}");
            }
            if (BattleLog.On && _logs < MaxLogs) { BattleLog.Write(sb.ToString()); _logs++; }
            if (dmg.Count >= 2 && dmg.Any(d => d > 0))
            {
                var shown = dmg.Take(6).Select(d => d.ToString()).ToList();
                if (dmg.Count > 6) shown.Add($"+{dmg.Count - 6}");
                Wanted = (dmg.Count > 2 ? "\U000F00C0" : "") + string.Join(", ", shown);
                WantedValues = dmg.ToArray(); WantedAt = Environment.TickCount64;
                UiTextProbe.Poke();
            }
            else Wanted = null;
        }
        finally
        {
            *_autoFlag = flag;
            for (int k = 0; k < 20; k++) u[0x1A0 + k] = saveRec[k];
            for (int i = 0; i < Units; i++) for (int k = 0; k < RecLen; k++) units[i * UnitSize + RecFrom + k] = saveRes[i * RecLen + k];
            _inside = false;
        }
    }

    /// <summary>After the game's targeting area routine: rec is its 20-byte action record, result what it returned.</summary>
    public static void Seen(byte* rec, int result, byte* units, byte* tiles, byte* width)
    {
        if (_inside) return;
        // 2.24.0: not while the AI scores its options (it sets the auto flag around its own whole-area forecasts, many
        // per turn); only the aim the game shows (player aiming, and the moment an action runs).
        if (_autoFlag != null && *_autoFlag != 0) return;
        bool log = BattleLog.On && _logs < MaxLogs;
        bool same = true;
        for (int k = 0; k < 20; k++) if (_key[k] != rec[k]) { same = false; break; }
        if (same) return;
        try
        {
            for (int k = 0; k < 20; k++) _key[k] = rec[k];
            _units = units;
            Wanted = null;
            if (_prev.Count > 0 && log)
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
            if (log) { BattleLog.Write(s.ToString()); _logs++; }
            if (_prev.Count >= 2 && result != -1) Forecast(rec, units);
            // 2.23.3: one target is enough (the 2.23.1 run never had 2 in an area): the dump shows which HUD pieces
            // carry the cursor box's damage and hit %, which the display will feed.
            if (log && _prev.Count >= 2 && _dumps < MaxDumps) { _dumps++; UiTextProbe.RequestDump($"area target {_dumps} (battle HUD included)", hud: true); }
        }
        catch (Exception e) { _logs = MaxLogs; On = false; Wanted = null; BattleLog.Write($"area preview: off ({e.Message})"); }
    }

    private static string Rec(byte* u)
    {
        var sb = new System.Text.StringBuilder($"+{RecFrom:X}:");
        for (int k = 0; k < RecLen; k++) { if (k % 8 == 0) sb.Append(' '); sb.Append(u[RecFrom + k].ToString("X2")); }
        return sb.ToString();
    }
}
