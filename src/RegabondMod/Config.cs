using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Reloaded.Mod.Interfaces;

namespace FFT.Regabonds.Rebalance;

public enum StatusDurations { Regabond, Vanilla }

public enum SpellPower { Times1_3, Times1_0 }

public enum HpScale { Times1_0, Times1_3, Times1_5, Times2_0 }

public enum OnOff { On, Off }

public enum JpCostOwner { Regabond, OtherMods }

public enum TextChoice { Regabond, Vanilla }

/// <summary>
/// Settings shown on Reloaded-II's Configure Mod page. Saving writes the matching files into the mod's FFTIVC folder
/// (see OptionFiles); the game reads them at its next start. The defaults reproduce the mod as designed.
/// Every option applies to enemies as well as your party unless its description says otherwise.
/// </summary>
public class Config : Configurable<Config>
{
    [Category("Battle pacing")]
    [DisplayName("Status durations")]
    [Description("How long timed statuses last (status clock ticks; lower = shorter). Regabond -> Vanilla: " +
                 "Poison 63 (vanilla 36), Regen 32 (36), Haste 28 (32), Slow 36 (24), Sleep 48 (60), Immobilize 32 (24), " +
                 "Disable 32 (24), Reflect 24 (32), Doom 4 (3) counts. Applies to everyone. Table: StatusEffectData.")]
    [DefaultValue(StatusDurations.Regabond)]
    public StatusDurations StatusDurations { get; set; } = StatusDurations.Regabond;

    [Category("Battle pacing")]
    [DisplayName("HP scale")]
    [Description("Multiplies every unit's starting HP, so HP at every level scales by the same amount. Base HP 30 " +
                 "(humans) / 35 (monsters): x1.0 = 30/35, x1.3 = 39/46, x1.5 = 45/53, x2.0 = 60/70. Example Lv20 Knight: " +
                 "85 / 110 / 127 / 170 HP. Enemies are created fresh each battle and scale at once; party members keep the " +
                 "HP they were created with, so change this before a new game (or accept tougher enemies). Table: SpawnData.")]
    [DefaultValue(HpScale.Times1_0)]
    public HpScale HpScale { get; set; } = HpScale.Times1_0;

    [Category("Magic")]
    [DisplayName("Spell power")]
    [Description("Power of damage spells. Times1_3 -> Times1_0 (vanilla): Fire/Thunder/Blizzard 18 (14), -ra 23 (18), " +
                 "-aga 31 (24), -aja 42 (32); Holy 65 (50), Flare 60 (46), Meteor 52 (40); Shiva/Ramuh/Ifrit 26 (20), Titan 29 (22), " +
                 "Leviathan/Salamander 44 (34), Odin 47 (36), Bahamut 55 (42), Cyclops 57 (44), Zodiark 117 (90). " +
                 "Regabond's MP costs, ranges and charge times are kept either way. Table: overrideabilityactiondata.")]
    [DefaultValue(SpellPower.Times1_3)]
    public SpellPower SpellPower { get; set; } = SpellPower.Times1_3;

    [Category("Jobs and items")]
    [DisplayName("Squire Reequip")]
    [Description("On: Squires (and Ramza, Delita and Argath as Squires) have Reequip built in. Off: no built-in ability " +
                 "(vanilla). Table: JobData.")]
    [DefaultValue(OnOff.On)]
    public OnOff SquireReequip { get; set; } = OnOff.On;

    [Category("Jobs and items")]
    [DisplayName("Mythril magic bonus")]
    [Description("On: Mythril Sword, Mythril Gun, Mythril Bow and Mythril Vest give +1 MA (an early Mage Knight option). " +
                 "Off: no bonus (vanilla). Table: ItemData.")]
    [DefaultValue(OnOff.On)]
    public OnOff MythrilMagic { get; set; } = OnOff.On;

    [Category("Compatibility")]
    [DisplayName("Evasive Stance / Aim +20 JP cost")]
    [Description("Regabond: Evasive Stance 20 JP (vanilla 50), Aim +20 480 JP (vanilla 1200). OtherMods: Regabond leaves " +
                 "both costs alone, so the game or a mod that replaces them (Pincer Attack, Overwatch) decides - this also " +
                 "removes the loader's conflict warnings. Table: AbilityData.")]
    [DefaultValue(JpCostOwner.Regabond)]
    public JpCostOwner ReplacedAbilityJp { get; set; } = JpCostOwner.Regabond;

    [Category("Compatibility")]
    [DisplayName("Ability, item and command text")]
    [Description("Regabond: names and descriptions match this mod's changes (English). Vanilla: Regabond's text files " +
                 "are left out, so the game's (or WotL Restoration's) text shows; descriptions may then not match the numbers. " +
                 "Files: ability.en, item.en, jobcommand.en.")]
    [DefaultValue(TextChoice.Regabond)]
    public TextChoice Text { get; set; } = TextChoice.Regabond;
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
