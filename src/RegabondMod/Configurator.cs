using Reloaded.Mod.Interfaces;

namespace FFT.Regabonds.Rebalance;

/// <summary>Gives Reloaded-II's "Configure Mod" page the settings to show.</summary>
public class Configurator : IConfiguratorV3
{
    private Config[] _configurations = Array.Empty<Config>();

    public void SetContext(in ConfiguratorContext context) { }

    public void SetConfigDirectory(string configDirectory)
        => _configurations = new[] { Config.FromFile(Path.Combine(configDirectory, "Config.json"), "Regabond's Rebalance") };

    public void SetModDirectory(string modDirectory) { }
    public void Migrate(string oldDirectory, string newDirectory) { }
    public IConfigurable[] GetConfigurations() => _configurations;
    public bool TryRunCustomConfiguration() => false;
}
