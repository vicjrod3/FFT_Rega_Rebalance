using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.X64;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Extra items on the victory screen (2026-12-31). The game builds a won battle's spoils in BattleSpoils_Collect
/// (0x2726CC; skeewirt's fft-tic-reference, CC BY 4.0): every unit on the field adds its spoils item word (+0x194,
/// from its ENTD byte 30) to the word list at spoils +0 (21 words) and the count byte at +0x2A, and spoils +0x2C gets
/// the units' gil. BattleSpoils_Award then lists the gil (when not 0) and each item on the victory page (16 entries,
/// the page draws four) and adds the items to the inventory itself (a stack at 99 pays a quarter of the price).
/// The hook runs the game's routine and then appends what the providers return, so the items show on the page and the
/// game gives them. It runs once per won battle, never per frame.
/// Providers: <see cref="Providers"/> get the unit table and a tryAdd(id) that answers false once the list is full, so
/// they know what was listed. Order: the Genji set, then gear stolen from the party (DenReturns).
/// Order of events (exe): the victory page task (0x2C53F0) runs this before AfterBattle_StoreUnits (0x2C60E4, called
/// from Battle_InitScene of the next scene), where DenReturns' battle-end hook sits; that hook gives directly whatever
/// wasn't listed (hook missing, list full, or no victory page).
/// </summary>
internal sealed unsafe class ExtraSpoils
{
    private const string CollectSig = "48 89 5C 24 10 48 89 74 24 18 57 48 83 EC 20 33 F6 4C 8D 15 ?? ?? ?? ?? 8B FE 44 8B CE 8B D6 48 8B D9 41 B0 63";
    private const int Words = 21, Entries = 16, CountAt = 0x2A, GilAt = 0x2C;

    [Function(CallingConventions.Microsoft)] public delegate int CollectFn(byte* spoils);
    private IHook<CollectFn>? _hook; private CollectFn? _fn;
    private static byte* _units;
    private static byte* _base;
    /// <summary>Highest item id the victory list may hold: 0x104 in the base game; 0x13B when WotL Restoration has moved
    /// the item bag (checked each won battle, see <see cref="BagCheck"/>).</summary>
    public static int MaxId = 0x104;

    // WotL items (2026-12-31, research/wotl_inventory.md). The game keeps one count byte per item id 0..260 at image
    // +0x11A7C00. WotL Restoration (Dana Crysalis) moves that bag to a larger page and rewrites the code operands that
    // address it ("Item expansion armed", "relocated bag" in its log), and lists its own items as rewards. The victory
    // page's handout adds 1 at [id + bag] (0x2CA084, operand at +0x0C) and first asks the owned count (0x278FEC, operand
    // at 0x279003). WotL ids are listed only when both operands no longer point at the vanilla 261-byte bag; otherwise
    // they would be written past it, and they keep the old return path.
    private const int AwardSite = 0x2CA07C, CountSite = 0x278FF1, VanillaBag = 0x11A7C00;
    private static readonly byte[] AwardBytes = { 0x4A, 0x63, 0x84, 0x3F, 0x60, 0xCF, 0x76, 0x03, 0x42, 0xFE, 0x84, 0x38 };
    private static readonly byte[] CountBytes = { 0x44, 0x0F, 0xB7, 0xD9, 0x48, 0x8D, 0x1D };
    private static readonly byte[] CountTail = { 0x45, 0x33, 0xC0, 0x41, 0x0F, 0xB6, 0x94, 0x1B };
    private static string _lastCheck = "";

    private static bool Matches(byte* at, byte[] want) { for (int i = 0; i < want.Length; i++) if (at[i] != want[i]) return false; return true; }

    /// <summary>Reads the two bag operands (no writes). Returns true when both were moved off the vanilla bag.</summary>
    private static bool BagCheck(out string what)
    {
        byte* a = _base + AwardSite, c = _base + CountSite;
        string aw = !Matches(a, AwardBytes) ? "award site changed" : $"award bag +0x{*(int*)(a + 12):X}";
        string ct = !Matches(c, CountBytes) || !Matches(c + 11, CountTail) ? "count site changed" : $"count bag +0x{*(int*)(c + 19):X}";
        bool moved = Matches(a, AwardBytes) && *(int*)(a + 12) != VanillaBag
                  && Matches(c, CountBytes) && Matches(c + 11, CountTail) && *(int*)(c + 19) != VanillaBag
                  && *(int*)(a + 12) == *(int*)(c + 19);
        what = $"{aw}, {ct} -> WotL ids {(moved ? "allowed (bag moved)" : "kept off the list")}";
        return moved;
    }
    private static Action<string, bool>? _log;

    /// <summary>True when the hook is in: providers' items reach the victory page.</summary>
    public static bool On;
    /// <summary>Called on a won battle with the battle unit table; return the item ids to add.</summary>
    public static readonly List<Action<nint, Func<int, bool>>> Providers = new();
    /// <summary>Change the battle's gil (spoils +0x2C) before the items are added: Missions' R7.</summary>
    public static readonly List<Func<int, int>> GilHooks = new();

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        _log = log;
        nint c = exe.Find(CollectSig);
        if (c == 0) { log("extra spoils: the spoils routine wasn't found - extra items go straight to the inventory.", true); return; }
        _units = (byte*)(c + 0x18 + exe.Int32At(c + 0x14));   // lea r10, [rip+units]
        _base = (byte*)baseAddress;
        var h = new ExtraSpoils();
        h._hook = hooks.CreateHook<CollectFn>(h._fn = h.OnCollect, (long)c).Activate();
        keep.Add(h);
        On = true;
        log($"extra spoils: victory-screen items can be added (hook at 0x{c - baseAddress:X}).", false);
    }

    private int OnCollect(byte* spoils)
    {
        int r = _hook!.OriginalFunction(spoils);
        try
        {
            MaxId = BagCheck(out string bag) ? 0x13B : 0x104;
            if (BattleLog.On && bag != _lastCheck) { BattleLog.Write($"extra spoils probe: {bag}"); _lastCheck = bag; }
            foreach (var g in GilHooks) *(int*)(spoils + GilAt) = g(*(int*)(spoils + GilAt));
            int count = spoils[CountAt];
            int cap = Math.Min(Words, Entries - (*(int*)(spoils + GilAt) != 0 ? 1 : 0));
            var added = new List<int>();
            bool TryAdd(int id)
            {
                if (count >= cap || id <= 0 || id > MaxId) return false;
                *(ushort*)(spoils + 2 * count) = (ushort)id; count++; added.Add(id);
                return true;
            }
            foreach (var p in Providers) p((nint)_units, TryAdd);
            spoils[CountAt] = (byte)count;
            if (added.Count > 0 && BattleLog.On)
                BattleLog.Write($"extra spoils: added {string.Join(", ", added.Select(x => $"0x{x:X}"))} to the victory list ({count} item(s))");
        }
        catch (Exception e) { _log?.Invoke($"extra spoils: {e.Message}", true); }
        return r;
    }
}
