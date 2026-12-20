using Reloaded.Mod.Interfaces;

namespace FFT.Regabonds.Rebalance;

/// <summary>Gives Reloaded-II's "Configure Mod" page the settings to show, and applies them to the mod's files on save.</summary>
public class Configurator : IConfiguratorV3
{
    private Config[] _configurations = Array.Empty<Config>();
    private string _modDirectory = "";

    public void SetContext(in ConfiguratorContext context) { }

    public void SetConfigDirectory(string configDirectory)
    {
        var config = Config.FromFile(Path.Combine(configDirectory, "Config.json"), "Regabond's Rebalance");
        config.ConfigurationUpdated += _ =>
        {
            if (_modDirectory.Length == 0) return;
            try { OptionFiles.Apply(_modDirectory, config); }
            catch { /* the game start applies them again and logs any problem */ }
        };
        _configurations = new[] { config };
    }

    public void SetModDirectory(string modDirectory) => _modDirectory = modDirectory;
    public void Migrate(string oldDirectory, string newDirectory) { }
    public IConfigurable[] GetConfigurations() => _configurations;
    public bool TryRunCustomConfiguration() => false;
}
