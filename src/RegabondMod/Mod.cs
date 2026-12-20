using Reloaded.Mod.Interfaces;
using Reloaded.Mod.Interfaces.Internal;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// At game start, checks that the mod's FFTIVC files match the Configure Mod settings (an update can reset them to the
/// defaults) and fixes them if not. Normally the Configure Mod page already did this when the settings were saved.
/// </summary>
public class Mod : IMod
{
    private const string Tag = "[Regabond] ";

    public void StartEx(IModLoaderV1 loaderApi, IModConfigV1 modConfig)
    {
        var loader = (IModLoader)loaderApi;
        var logger = (ILogger)loader.GetLogger();
        string modDir = loader.GetDirectoryForModId(modConfig.ModId);
        var config = Config.FromFile(Path.Combine(loader.GetModConfigDirectory(modConfig.ModId), "Config.json"), "Regabond's Rebalance");
        string summary = $"status durations {config.StatusDurations}, HP scale {config.HpScale}, spell power {config.SpellPower}, " +
                         $"Squire Reequip {config.SquireReequip}, Mythril magic {config.MythrilMagic}, " +
                         $"Evasive Stance/Aim +20 JP {config.ReplacedAbilityJp}, text {config.Text}, combat pacing {config.CombatPacing}, " +
                         $"monsters {config.MonsterToughness}, difficulty {config.Difficulty}, spell economy {config.SpellEconomy}, " +
                         $"JP costs {config.JpCosts}, generic innates {config.GenericInnates}, WotL items in shops {config.WotlShops}";

        if (config.WotlShops != WotlShops.Never)
            logger.WriteLine(Tag + $"WotL items in shops is set to {config.WotlShops} (experimental, needs WotL Restoration). " +
                             "If they don't appear in shops, the game can't list items above id 260 - set it back to Never.", logger.ColorYellow);

        try
        {
            var changed = OptionFiles.Apply(modDir, config);
            if (changed.Count == 0)
                logger.WriteLine(Tag + $"{modConfig.ModVersion} OK - {summary}.");
            else
                logger.WriteLine(Tag + $"{modConfig.ModVersion} - files updated to match the settings ({summary}): " +
                                 string.Join(", ", changed.Select(p => Path.GetRelativePath(modDir, p))) +
                                 ". If the game was already reading them, restart the game once.", logger.ColorYellow);
        }
        catch (Exception ex)
        {
            logger.WriteLine(Tag + $"ERROR - could not apply the settings ({summary}): {ex.Message}", logger.ColorRed);
        }
    }

    public void Suspend() { }
    public void Resume() { }
    public void Unload() { }
    public bool CanUnload() => false;
    public bool CanSuspend() => false;
    public Action Disposing { get; } = () => { };
}
