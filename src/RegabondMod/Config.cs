using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Reloaded.Mod.Interfaces;

namespace FFT.Regabonds.Rebalance;

public enum StatusDurations { Regabond, Vanilla }

public enum SpellPower { Times1_3, Times1_0 }

/// <summary>
/// Settings shown on Reloaded-II's Configure Mod page. Each option picks a folder under Options\ that the mod
/// registers with the FFTIVC mod loader at startup. Changes take effect the next time the game starts.
/// The defaults reproduce the mod as designed.
/// </summary>
public class Config : Configurable<Config>
{
    [Category("Battle pacing")]
    [DisplayName("Status durations")]
    [Description("Regabond: longer or shorter timed statuses tuned for longer fights (Poison 63, Regen 32, Haste 28, " +
                 "Slow 36, Sleep 48, Immobilize 32, Disable 32, Reflect 24, Doom 4 turns). Vanilla: the game's own durations. " +
                 "Takes effect at the next game start.")]
    [DefaultValue(StatusDurations.Regabond)]
    public StatusDurations StatusDurations { get; set; } = StatusDurations.Regabond;

    [Category("Magic")]
    [DisplayName("Spell power")]
    [Description("Times1_3: damage spells' power ×1.3 (magic hits harder but is limited by MP). Times1_0: Regabond v2.3 " +
                 "spell power. MP costs and charge times are the same either way. Takes effect at the next game start.")]
    [DefaultValue(SpellPower.Times1_3)]
    public SpellPower SpellPower { get; set; } = SpellPower.Times1_3;
}

/// <summary>Json-backed settings (adapted from the FFT Multiplayer mod, MIT-0).</summary>
public class Configurable<TParentType> : IConfigurable, INotifyPropertyChanged, IUpdatableConfigurable
    where TParentType : Configurable<TParentType>, new()
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    [Browsable(false), JsonIgnore] public string ConfigName { get; private set; } = "";
    [Browsable(false), JsonIgnore] public Action Save { get; private set; } = () => { };
    [Browsable(false), JsonIgnore] public string FilePath { get; private set; } = "";

    public event Action<IUpdatableConfigurable>? ConfigurationUpdated;
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        Save?.Invoke();
    }

    /// <summary>Loads the file, creating it with the defaults if it is missing or unreadable.</summary>
    public static TParentType FromFile(string filePath, string configName)
    {
        var config = Read(filePath) ?? new TParentType();
        config.FilePath = filePath;
        config.ConfigName = configName;
        config.Save = () => config.Write();
        if (!File.Exists(filePath)) config.Write();
        return config;
    }

    private static TParentType? Read(string path)
    {
        try { return JsonSerializer.Deserialize<TParentType>(File.ReadAllText(path), JsonOptions); }
        catch { return null; }
    }

    private void Write()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize((TParentType)this, JsonOptions));
            ConfigurationUpdated?.Invoke(this);
        }
        catch { }
    }
}
