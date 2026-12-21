using System.Diagnostics;
using Reloaded.Hooks.ReloadedII.Interfaces;
using Reloaded.Memory.SigScan.ReloadedII.Interfaces;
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
    private WeaponHooks? _weaponHooks;
    private FallenHooks? _fallenHooks; // kept alive: the hooks call into it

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

        if (config.BattleCode == OnOff.Off) return;
        if (!loader.GetController<IStartupScanner>().TryGetTarget(out var scanner) ||
            !loader.GetController<IReloadedHooks>().TryGetTarget(out var hooks))
        {
            logger.WriteLine(Tag + "the Reloaded hooks or sigscan library isn't loaded - guns, axes and flails keep the game's damage.", logger.ColorYellow);
            return;
        }
        nint exeBase = Process.GetCurrentProcess().MainModule!.BaseAddress;
        Action<string, bool> log = (m, warn) => logger.WriteLine(Tag + m, warn ? logger.ColorYellow : logger.TextColor);
        _weaponHooks = new WeaponHooks(scanner, hooks, exeBase, log);
        CrystalTimer.Install(scanner, exeBase, log);
        _fallenHooks = new FallenHooks(scanner, hooks, exeBase, log);
        TextProbe.Start(log);
    }

    public void Suspend() { }
    public void Resume() { }
    public void Unload() { }
    public bool CanUnload() => false;
    public bool CanSuspend() => false;
    public Action Disposing { get; } = () => { };
}
