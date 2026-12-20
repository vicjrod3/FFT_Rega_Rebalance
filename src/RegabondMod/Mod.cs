using fftivc.utility.modloader.Interfaces;
using Reloaded.Mod.Interfaces;
using Reloaded.Mod.Interfaces.Internal;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Reads the Configure Mod settings and registers the chosen Options\ folders with the FFTIVC mod loader.
/// The loader merges registered folders together with every mod's own FFTIVC folder once all mods have loaded,
/// so they behave exactly like files placed in the mod's FFTIVC folder.
/// </summary>
public class Mod : IMod
{
    private const string Tag = "[Regabond] ";

    public void StartEx(IModLoaderV1 loaderApi, IModConfigV1 modConfig)
    {
        var loader = (IModLoader)loaderApi;
        var logger = (ILogger)loader.GetLogger();
        string modId = modConfig.ModId;
        string modDir = loader.GetDirectoryForModId(modId);
        var config = Config.FromFile(Path.Combine(loader.GetModConfigDirectory(modId), "Config.json"), "Regabond's Rebalance");

        if (!loader.GetController<IFFTOModPackManager>().TryGetTarget(out var packManager))
        {
            logger.WriteLine(Tag + "ERROR - the FFTIVC mod loader's API is not available; optional settings are NOT applied " +
                             "(status durations and spell power fall back to the game's own values).");
            return;
        }

        var chosen = new List<string>();
        if (config.StatusDurations == StatusDurations.Regabond)
            chosen.Add(Path.Combine("Options", "StatusDurations", "Regabond"));
        chosen.Add(Path.Combine("Options", "SpellPower", config.SpellPower == SpellPower.Times1_3 ? "x1.3" : "x1.0"));

        foreach (string rel in chosen)
        {
            string dir = Path.Combine(modDir, rel);
            if (!Directory.Exists(dir))
            {
                logger.WriteLine(Tag + $"WARN - option folder missing: {rel}");
                continue;
            }
            packManager.RegisterModDirectory(modId, dir);
            logger.WriteLine(Tag + $"registered {rel}");
        }

        logger.WriteLine(Tag + $"{modConfig.ModVersion} OK - status durations {config.StatusDurations}, spell power " +
                         (config.SpellPower == SpellPower.Times1_3 ? "x1.3" : "x1.0") + ".");
    }

    public void Suspend() { }
    public void Resume() { }
    public void Unload() { }
    public bool CanUnload() => false;
    public bool CanSuspend() => false;
    public Action Disposing { get; } = () => { };
}
