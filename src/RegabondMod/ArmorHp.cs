using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Armor HP as a percent (option B, Regabond 2027-01-02): each helm, hat, hair adornment, armor, clothing or robe adds
/// its HP byte as a percent of the unit's HP before gear (summed over the pieces, applied once to the pre-gear value),
/// instead of a flat amount. Heavy armor + helm at the plain values give x2.86 (gear 65% of max HP), clothing + hat x2.5
/// (60%), robe + hat x2.22 (55%); job HP multipliers and growth were cut to keep today's totals (research/gear_rules.md).
/// How: Unit_ApplyEquipment (0x2779EC) starts max HP (+0x32) from the job's HP and adds each armor piece's HP byte
/// (record byte 0, items whose ItemData byte 3 has 0x30 and id below the routine's limit: 0x105 stock, raised by WotL Restoration). After it returns, the
/// hook takes those flat adds off again (the pre-gear HP), then adds pre-gear x sum% / 100, capped like the game (999,
/// or 9,999 with the HP cap lifted). Pieces at or above the limit (WotL items, which the routine skips) count too.
/// A unit at full HP stays full. Runs when a unit is built or its equipment changes, never per frame.
/// Heavy armor and helms (Regabond 2027-01-02, the vanilla Equip Armor feel): their percent applies to a knight frame,
/// the unit's raw HP on the Knight's multiplier, counted 75% of the way up from its own HP when that is lower (a Black
/// Mage in plain heavy armor + helm sits near 80% of a Knight, as in vanilla). Clothing, hats and robes use the unit's
/// own HP. Tests\noknightframe.txt puts heavy armor back on the unit's own HP.
/// MP the same way (Regabond 2027-01-02): record byte 1 is a percent of pre-gear MP (+0x36; robes 100, clothing 10,
/// MP-themed pieces more). A unit at full MP stays full. Tests\noarmormp.txt turns only the MP part off.
/// Tests\noarmorhp.txt turns it off (the bytes then add flat, as the game does).
/// </summary>
internal sealed unsafe class ArmorHp
{
    private const int UHpMult = 0x8B, UMaxHp = 0x32, UHp = 0x30, UMaxMp = 0x36, UMp = 0x34, UGear = 0x1A, UFlags = 6;
    private const string ApplySig = "48 8B C4 48 89 58 08 48 89 68 10 48 89 70 18 48 89 78 20 41 54 41 55 41 56 48 83 EC 20 " +
                                    "66 83 61 3C 00 4C 8D 71 3B FF C2 41 C6 06 00 48 8B D9 E8";
    private const string ItemDataSig = "0F B7 C1 BA 00 01 00 00 66 3B CA 48 8D 0D ?? ?? ?? ?? 48 8D 04 40 73 0A";
    // offsets inside Unit_ApplyEquipment (stock 1.0 exe): the id limit (mov eax,0x105), the armor-record call, the HP add
    private const int LimitAt = 0xAD, RecCallAt = 0x19A, HpAddAt = 0x1A8;
    private static readonly byte[] LimitBytes = { 0xB8, 0x05, 0x01, 0x00, 0x00 };
    private static readonly byte[] HpAddBytes = { 0x0F, 0xB6, 0x10, 0x0F, 0xB7, 0x43, 0x32, 0x03, 0xD0 };

    [Function(CallingConventions.Microsoft)] public delegate nint ApplyFn(byte* unit, int mode, nint extra, nint d);
    [Function(CallingConventions.Microsoft)] public delegate nint ItemDataFn(ushort itemId);
    [Function(CallingConventions.Microsoft)] public delegate nint ArmorRecFn(ushort itemId);

    private IHook<ApplyFn>? _hook; private ApplyFn? _fn; private ItemDataFn? _itemData; private ArmorRecFn? _rec;
    private Action<string, bool>? _log; private int _logged; private bool _logOn;
    private readonly Dictionary<ushort, byte> _pct = new(), _mpct = new(); private bool _synced, _mpOn, _frameOn;
    private const byte TypeHelmet = 20, TypeArmor = 23; // ItemData +5 (20 helm, 21 hat, 22 hair, 23 armor, 24 clothing, 25 robe)
    /// <summary>The Knight's HP multiplier (JobData job 76) and how far toward that frame heavy armor counts (Regabond 2027-01-02, "match vanilla, about 80%").</summary>
    public const int KnightMult = 88, FrameShare = 75;

    /// <summary>The percents from the mod's own tables (ItemArmorData Id + 144 = item id; WotLItemArmorData Id = item id),
    /// so the math and the item panels don't depend on another loader having applied the table.</summary>
    private void LoadTable(string modDir)
    {
        string t = Path.Combine(modDir, "FFTIVC", "tables", "enhanced");
        foreach (var (file, add) in new[] { ("ItemArmorData.xml", 144), ("WotLItemArmorData.xml", 0) })
        {
            string f = Path.Combine(t, file);
            if (!File.Exists(f)) continue;
            var doc = System.Xml.Linq.XDocument.Load(f);
            foreach (var e in doc.Descendants("ItemArmor"))
                if (int.TryParse((string?)e.Element("Id"), out int id))
                {
                    if (int.TryParse((string?)e.Element("HPBonus"), out int hp)) _pct[(ushort)(id + add)] = (byte)Math.Clamp(hp, 0, 255);
                    if (int.TryParse((string?)e.Element("MPBonus"), out int mp)) _mpct[(ushort)(id + add)] = (byte)Math.Clamp(mp, 0, 255);
                }
        }
    }

    /// <summary>Writes the percents into the game's armor records (HP byte), once: the equip loop and the item panels
    /// read those. Records already holding the value are left alone.</summary>
    private void Sync()
    {
        _synced = true; int n = 0, miss = 0;
        foreach (var (id, v) in _pct)
        {
            nint ar = _rec!(id);
            if (ar == 0) { miss++; continue; }
            if (*(byte*)ar != v) { LookPoolWide.Write(ar, new[] { v }); n++; }
        }
        foreach (var (id, v) in _mpct)
        {
            nint ar = _rec!(id);
            if (ar != 0 && *(byte*)(ar + 1) != v) { LookPoolWide.Write(ar + 1, new[] { v }); n++; }
        }
        _log!($"armor HP %: {_pct.Count} armor records checked, {n} set to their percent" + (miss > 0 ? $", {miss} without a record" : "") + ".", false);
    }

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, string modDir, Action<string, bool> log, List<object> keep)
    {
        if (File.Exists(Path.Combine(modDir, "Tests", "noarmorhp.txt"))) { log("armor HP %: off (Tests\\noarmorhp.txt) - armor HP adds flat.", false); return; }
        nint a = exe.Find(ApplySig), i = exe.Find(ItemDataSig);
        if (a == 0 || i == 0) { log("armor HP %: equipment routine not found - off (armor HP adds flat).", true); return; }
        // the limit is 0x105 in the stock exe; WotL Restoration raises it (0x13C seen 2027-01-02) so WotL pieces add too,
        // so any mov eax,imm from 0x105 up to 0x200 is accepted and read again at each call (the patch can land after us)
        int lim0 = *(byte*)(a + LimitAt) == LimitBytes[0] ? *(int*)(a + LimitAt + 1) : 0;
        if (lim0 < 0x105 || lim0 > 0x200) { log("armor HP %: unexpected bytes at the id limit - off.", true); return; }
        for (int k = 0; k < HpAddBytes.Length; k++) if (*(byte*)(a + HpAddAt + k) != HpAddBytes[k]) { log("armor HP %: unexpected bytes at the HP add - off.", true); return; }
        if (*(byte*)(a + RecCallAt) != 0xE8) { log("armor HP %: armor record call not found - off.", true); return; }
        nint rec = a + RecCallAt + 5 + *(int*)(a + RecCallAt + 1);
        var h = new ArmorHp
        {
            _itemData = hooks.CreateWrapper<ItemDataFn>((long)i, out _),
            _rec = hooks.CreateWrapper<ArmorRecFn>((long)rec, out _),
            _log = log,
            _logOn = File.Exists(Path.Combine(modDir, "Logs", "enable.txt")),
        };
        h._limitAt = (byte*)(a + LimitAt);
        h._frameOn = !File.Exists(Path.Combine(modDir, "Tests", "noknightframe.txt"));
        h._mpOn = !File.Exists(Path.Combine(modDir, "Tests", "noarmormp.txt"));
        try { h.LoadTable(modDir); } catch (Exception e) { log($"armor HP %: table not read ({e.Message}) - using the game's records.", true); }
        h._hook = hooks.CreateHook<ApplyFn>(h._fn = h.OnApply, (long)a).Activate();
        keep.Add(h);
        log($"armor HP %: on - armor HP is a percent of the unit's HP before gear (hook at 0x{a - baseAddress:X}, record 0x{rec - baseAddress:X}).", false);
    }

    private byte* _limitAt;
    /// <summary>The routine's current id limit (0x105 stock, higher with WotL Restoration).</summary>
    private int Limit { get { int v = *_limitAt == 0xB8 ? *(int*)(_limitAt + 1) : 0x105; return v is >= 0x105 and <= 0x200 ? v : 0x105; } }

    private nint OnApply(byte* u, int mode, nint extra, nint d)
    {
        if (!_synced) try { Sync(); } catch (Exception e) { _synced = true; _log!($"armor HP %: record sync failed: {e.Message}", true); }
        nint r = _hook!.OriginalFunction(u, mode, extra, d);
        if (u == null || (u[UFlags] & 0x20) != 0) return r; // the game skips the equipment loop for these units too
        int flat = 0, pct = 0, heavy = 0, mflat = 0, mpct = 0, lim = Limit;
        for (int s = 0; s < 7; s++)
        {
            ushort id = *(ushort*)(u + UGear + 2 * s);
            if (id == 0 || id == 0xFF || id >= 0x200) continue;
            nint item = _itemData!(id);
            if (item == 0 || (*(byte*)(item + 3) & 0x30) == 0) continue;
            nint ar = _rec!(id);
            if (ar == 0) continue;
            int hp = *(byte*)ar;
            if (id < lim) flat += hp; // what the game added
            int p = _pct.TryGetValue(id, out byte v) ? v : hp;
            byte type = *(byte*)(item + 5);
            if (_frameOn && (type == TypeHelmet || type == TypeArmor)) heavy += p; else pct += p;
            int mp = *(byte*)(ar + 1);
            if (id < lim) mflat += mp;
            mpct += _mpct.TryGetValue(id, out byte mv) ? mv : mp;
        }
        int cap = HpCapTest.Lifted ? HpCapTest.Cap : 999;
        if (_mpOn && mpct + mflat > 0)
        {
            int mmax = *(ushort*)(u + UMaxMp), mcur = *(ushort*)(u + UMp);
            int mpre = Math.Max(0, mmax - mflat);
            int nm = Math.Min(cap, mpre + mpre * mpct / 100);
            *(ushort*)(u + UMaxMp) = (ushort)nm;
            *(ushort*)(u + UMp) = (ushort)(mcur >= mmax ? nm : Math.Min(mcur, nm));
        }
        if (pct + heavy == 0) return r;
        int max = *(ushort*)(u + UMaxHp), cur = *(ushort*)(u + UHp);
        int pre = Math.Max(1, max - flat);
        // heavy armor and helms: their percent of the knight frame (the unit's raw HP on the Knight's multiplier), 75% of
        // the way up from the unit's own HP when that is lower; a Black Mage in heavy armor sits near 80% of a Knight
        int mult = u[UHpMult], frame = pre;
        if (heavy > 0 && mult > 0 && mult < KnightMult) frame = pre + (pre * KnightMult / mult - pre) * FrameShare / 100;
        int nmax = Math.Min(cap, pre + pre * pct / 100 + frame * heavy / 100);
        *(ushort*)(u + UMaxHp) = (ushort)nmax;
        *(ushort*)(u + UHp) = (ushort)(cur >= max ? nmax : Math.Min(cur, nmax));
        if (_logOn && _logged < 12) { _logged++; _log!($"armor HP %: job {u[3]} pre-gear {pre}, armor +{pct}% -> max HP {nmax} (flat would be {max}).", false); }
        return r;
    }
}
