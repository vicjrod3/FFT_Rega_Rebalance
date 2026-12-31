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
    private static Action<string, bool>? _log;

    /// <summary>True when the hook is in: providers' items reach the victory page.</summary>
    public static bool On;
    /// <summary>Called on a won battle with the battle unit table; return the item ids to add.</summary>
    public static readonly List<Action<nint, Func<int, bool>>> Providers = new();

    public static void Install(ExeImage exe, IReloadedHooks hooks, nint baseAddress, Action<string, bool> log, List<object> keep)
    {
        _log = log;
        nint c = exe.Find(CollectSig);
        if (c == 0) { log("extra spoils: the spoils routine wasn't found - extra items go straight to the inventory.", true); return; }
        _units = (byte*)(c + 0x18 + exe.Int32At(c + 0x14));   // lea r10, [rip+units]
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
            int count = spoils[CountAt];
            int cap = Math.Min(Words, Entries - (*(int*)(spoils + GilAt) != 0 ? 1 : 0));
            var added = new List<int>();
            bool TryAdd(int id)
            {
                if (count >= cap || id <= 0 || id > 0x104) return false;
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
