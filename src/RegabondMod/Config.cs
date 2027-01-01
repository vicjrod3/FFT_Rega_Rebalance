using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Reloaded.Mod.Interfaces;

namespace FFT.Regabonds.Rebalance;

public enum StatusDurations { Regabond, Vanilla }

public enum SpellPower { Times1_3, Times1_0 }

public enum OnOff { On, Off }

public enum JpCostOwner { Regabond, OtherMods }

public enum TextChoice { Regabond, Vanilla, RegabondPlusScaling }

public enum RegabondOrVanilla { Regabond, Vanilla }

public enum WotlShops { Never, LateGame, Always }

public enum EnemyLevel { Vanilla, Plus2, Plus4, Plus6 }

public enum BossBonus { Plus0, Plus3, Plus6 }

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

    // 2.10: the HP scale option was removed (Regabond): HP now follows the pacing tables, and nothing may reach 999
    // before Lv99. An old Config.json that still has "HpScale" loads fine - unknown keys are ignored.

    [Category("Battle pacing")]
    [DisplayName("Combat pacing (job HP, evasion, weapon power)")]
    [Description("Regabond: longer fights. Human jobs' HP multipliers and growth reworked (e.g. Knight 110 (vanilla 120), " +
                 "Monk 125 (135), Samurai 100 (75), Summoner 100 (70), Bard/Dancer 80 (55/60)); every job's evasion +15 to +20 " +
                 "(Squire 25 (5), Knight 30 (10), Thief 45 (25), Ninja 50 (30), mages 20 (5)); weapon power lowered on 103 of 109 " +
                 "changed weapons, typically to about 70% (Broadsword 3 (vanilla 4), Mythril Sword 4 (7)), and weapon evasion " +
                 "raised (Broadsword 15 (5), Oak Staff 20 (15)). Vanilla: the game's values for all of these. " +
                 "Monsters are under Monster toughness. Tables: JobData, ItemWeaponData.")]
    [DefaultValue(RegabondOrVanilla.Regabond)]
    public RegabondOrVanilla CombatPacing { get; set; } = RegabondOrVanilla.Regabond;

    [Category("Battle pacing")]
    [DisplayName("Monster toughness")]
    [Description("Regabond: monsters get more HP (HP multiplier typically +5 to +25, e.g. Behemoth 155 (vanilla 140), " +
                 "Automaton 190 (115)), MP multiplier 100 or more (vanilla as low as 1), reworked PA/MA growth, PA multipliers tuned so a monster's attack needs about 6 hits to KO an " +
                 "on-level geared unit (e.g. Bomb 99 (100), Behemoth 79 (134)), an element each family " +
                 "resists, a family reaction instead of Counter, extra skills, and starting MP base 20 (8). Vanilla: the game's " +
                 "monsters. Tables: JobData (monster rows), MonsterJobCommandData, SpawnData row 3.")]
    [DefaultValue(RegabondOrVanilla.Regabond)]
    public RegabondOrVanilla MonsterToughness { get; set; } = RegabondOrVanilla.Regabond;

    [Category("Battle pacing")]
    [DisplayName("Difficulty levels")]
    [Description("The four damage modifiers of the game's difficulty levels (Normal is 100/100/100/100 either way). " +
                 "Regabond: Easy 110/70/110/70 (vanilla 110/50/110/50); Tactician 100/100/100/100 like Normal (vanilla " +
                 "70/120/35/120). Vanilla: the game's table. File: difficultylevel. Tactician (Hard) also, with either choice: " +
                 "no Tactician-only Speed bonuses for Ch3-4 story enemies (vanilla up to +40), enemy levels 2 higher " +
                 "(bosses too), and random battles get +1 champion (party level +5) and one upgraded loadout.")]
    [DefaultValue(RegabondOrVanilla.Regabond)]
    public RegabondOrVanilla Difficulty { get; set; } = RegabondOrVanilla.Regabond;

    [Category("Magic")]
    [DisplayName("Spell power")]
    [Description("Power of damage spells. Times1_3 -> Times1_0 (vanilla): Fire/Thunder/Blizzard 18 (14), -ra 23 (18), " +
                 "-aga 31 (24), -aja 42 (32); Holy 65 (50), Flare 60 (46), Meteor 52 (40); Shiva/Ramuh/Ifrit 26 (20), Titan 29 (22), " +
                 "Leviathan/Salamander 44 (34), Odin 47 (36), Bahamut 55 (42), Cyclops 57 (44), Zodiark 117 (90). " +
                 "Regabond's MP costs, ranges and charge times are kept either way. Table: overrideabilityactiondata.")]
    [DefaultValue(SpellPower.Times1_3)]
    public SpellPower SpellPower { get; set; } = SpellPower.Times1_3;

    [Category("Magic")]
    [DisplayName("Spell economy (MP, range, area, charge time)")]
    [Description("Regabond: 115 abilities reworked - mostly shorter range (Cura/Curaga/Arise range 3 (vanilla 4), " +
                 "Shiva range 2 (4)), Cure single-target (area 0 (1)) but faster (charge 3 (4)), higher MP for big spells (Curaga 24 (vanilla 16), Arise 50 (20)), summons cost much more MP " +
                 "(Shiva/Ramuh/Ifrit 60 (24), Bahamut 80 (60)) and some charge times changed. Vanilla: the game's MP costs, " +
                 "ranges, areas and charge times. Independent of Spell power. Table: overrideabilityactiondata.")]
    [DefaultValue(RegabondOrVanilla.Regabond)]
    public RegabondOrVanilla SpellEconomy { get; set; } = RegabondOrVanilla.Regabond;

    [Category("Jobs and items")]
    [DisplayName("Ability JP costs")]
    [Description("Regabond: 356 of 361 abilities are cheaper, typically 40% of vanilla (Cure 20 (vanilla 50), Curaga 180 (450), " +
                 "Aim +20 480 (1200)); 5 cost more (e.g. JP Boost 1000 (250)). Vanilla: the game's JP costs (this also covers " +
                 "the Evasive Stance / Aim +20 setting). Table: AbilityData.")]
    [DefaultValue(RegabondOrVanilla.Regabond)]
    public RegabondOrVanilla JpCosts { get; set; } = RegabondOrVanilla.Regabond;

    [Category("Jobs and items")]
    [DisplayName("Generic job innate abilities")]
    [Description("On: the generic jobs have built-in abilities - Squire Reequip, Chemist Throw Items + Poach, Knight Parry, " +
                 "Archer Concentration, Monk Brawler, White Mage Magick Defense Boost, Black Mage Magick Boost, Time Mage " +
                 "Swiftspell, Summoner Halve MP, Thief Attack Boost + Safeguard, Orator Beast Tongue + Tame, Mystic Beastmaster, " +
                 "Geomancer Ignore Terrain, Dragoon Ignore Elevation, Samurai Doublehand, Ninja Dual Wield, Arithmetician JP " +
                 "Boost, Bard Magick Defense Boost, Dancer Defense Boost. Off: none (vanilla). Table: JobData rows 74-93.")]
    [DefaultValue(OnOff.On)]
    public OnOff GenericInnates { get; set; } = OnOff.On;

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

    [Category("Jobs and items")]
    [DisplayName("WotL legendary items in shops (experimental)")]
    [Description("Never (default): WotL Restoration's 40 items stay out of shops. LateGame: sold from Chapter 4. Always: sold " +
                 "from the first shop that sells that kind of item. Proposed prices: 1.5x the dearest shop item of the same kind " +
                 "(Onion gear 2x), rounded to 500, max 65,000 - e.g. Moonblade 30,000, Durandal 30,000, Grand Armor 60,000, " +
                 "Onion Sword 40,000, Sage's Robe 45,000. Needs WotL Restoration. Untested: if the items don't show up in " +
                 "shops, the game can't list them - set this back to Never. File: WotLItemData (read by WotL Restoration).")]
    [DefaultValue(WotlShops.Never)]
    public WotlShops WotlShops { get; set; } = WotlShops.Never;

    [Category("Encounters")]
    [DisplayName("Story enemy level (experimental)")]
    [Description("Vanilla (default): story and side battle enemies keep the game's levels. Plus2/4/6: every enemy unit is " +
                 "2/4/6 levels higher - fixed levels (most story battles, e.g. Lenalian Plateau 5-8, Fort Besselat 35-39) and " +
                 "party-relative ones alike (max 99). Fixed-level enemies get +N on their fixed level, so they still don't track " +
                 "the party. Guests and your own units are never touched. Includes WotL's added battles. When on, this " +
                 "replaces the encounter files whole and overrides other mods' encounter changes (e.g. Ivalice ReMixed, " +
                 "Antidote); WotL Restoration doesn't change them. Untested in game. Files: battle_entd1-4, entrydata_add_ent.")]
    [DefaultValue(EnemyLevel.Vanilla)]
    public EnemyLevel StoryEnemyLevel { get; set; } = EnemyLevel.Vanilla;

    [Category("Encounters")]
    [DisplayName("Random battle enemy level (experimental)")]
    [Description("Vanilla (default): random battle enemies (and Deep Dungeon floors) are at the party's level. " +
                 "Plus2/4/6: party level + 2/4/6. When on, overrides other mods' encounter changes (see Story enemy level). " +
                 "Untested in game. Files: battle_entd1-2.")]
    [DefaultValue(EnemyLevel.Vanilla)]
    public EnemyLevel RandomEnemyLevel { get; set; } = EnemyLevel.Vanilla;

    [Category("Encounters")]
    [DisplayName("Boss level bonus (experimental)")]
    [Description("Plus0 (default): no change. Plus3/Plus6: named enemies (story bosses and named enemy units) get +3/+6 " +
                 "levels on top of the settings above (max 99). Untested in game.")]
    [DefaultValue(BossBonus.Plus0)]
    public BossBonus BossBonus { get; set; } = BossBonus.Plus0;

    [Category("Encounters")]
    [DisplayName("Weather")]
    [Description("On (default): each random battle rolls its weather from the battleground's row in Weather.txt. Rain: " +
                 "looks only. Storm: Lightning +25%, Fire -25%, marsh and swamp tiles cost more to cross. Snow: Ice +25%, " +
                 "Fire -25%. Fog: physical attacks from 3+ tiles away (bows, guns, throws) miss 20% more often; melee and spells are unaffected; grey light. Firestorm " +
                 "(Mount Bervenia, and rarely Zeklaus Desert and Beddha Sandwaste): Fire +25%, Ice -25%, embers and " +
                 "orange light. Seasons flip every in-game month: odd months (January, March...) are winter, where a battleground's " +
                 "rain chance becomes snow; even months are summer, where its snow chance becomes rain. On a Snow roll every green battleground gets snow-covered ground. The weather follows the area only; the same " +
                 "weather (other than clear) never comes 3 times in a row on one battleground. The weather shows in the battle's objective " +
                 "line. Applies to enemies too, and the enemy AI counts it when it picks an action. Story battles: storm at Riovanes Castle Roof and Fort Besselat, fog at Golgollada Gallows and Lake Poescas, rain at Finnath Creek; in winter months other outdoor story battles turn to snow 1 time in 4. Off: the game's own weather. " +
                 "Needs Battle code changes on.")]
    [DefaultValue(OnOff.On)]
    public OnOff Weather { get; set; } = OnOff.On;

    [Category("Compatibility")]
    [DisplayName("Battle code changes")]
    [Description("On (default): Regabond also changes a few battle rules in the game's code: guns deal WP x (3 + level/5); " +
                 "axes hit for 75-100% of PA x WP and flails 50-100% (vanilla 1..PA); Geomancy's status chance is set per " +
                 "ability (30% for the milder statuses, vanilla 19%). Weapon power is tuned for this. Off: the game's own " +
                 "rules, with the 2.4.5 weapon power - only for troubleshooting crashes or conflicts with code mods.")]
    [DefaultValue(OnOff.On)]
    public OnOff BattleCode { get; set; } = OnOff.On;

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
                 "Job descriptions also list each generic job's innate abilities and correct element resistances. " +
                 "RegabondPlusScaling (test): as Regabond, plus a line on each weapon and ability naming the stats it scales with, " +
                 "e.g. 'Scaling: PA and Speed  On hit: 19% Blind' or 'Scaling: MA and Faith', 'Hit: Speed'. Files: ability.en, item.en, jobcommand.en, job.en.")]
    [DefaultValue(TextChoice.Regabond)]
    public TextChoice Text { get; set; } = TextChoice.Regabond;

    [Category("Battle pacing")]
    [DisplayName("Brave/Faith stacks")]
    [Description("On (default, Regabond 2027-01-01): Brave and Faith shift during a battle, and nothing is kept after it. " +
                 "Valor +3 Brave: hitting a foe from the front or side, surviving a critical, landing a KO. Shaken -3 Brave: hit from behind, " +
                 "an ally KO'd nearby, ending a turn with no foe within 5 tiles. Devotion +3 Faith: casting a spell, healed or buffed by a spell, " +
                 "ending a turn next to an ally. Doubt -3 Faith: a spell missing, nullified or absorbed, losing buffs, ending a turn alone near a foe. " +
                 "Each at most once per turn. At the end of each of its turns a unit drifts " +
                 "2 back toward its own values. Each KO it lands locks +3 Brave for the battle (up to 4). At most 12 away; Brave never below 10. " +
                 "Gear: helmets +3 Brave, hats and robes +3 Faith while worn; Bracers +1 Brave, Japa Mala +1 Faith, Cursed Ring -1 Faith each turn, up to 6. " +
                 "Applies to enemies too. Off: the game's own Brave and Faith (vanilla: they change only by abilities and are partly kept).")]
    [DefaultValue(OnOff.On)]
    public OnOff BraveFaithStacks { get; set; } = OnOff.On;

    [Category("Jobs and items")]
    [DisplayName("Prestige jobs")]
    [Description("On (default, Regabond 2027-01-01): generic units can take 5 prestige jobs, listed on page two of the job screen once " +
                 "both job levels are met: Holy Knight (Knight 6 + White Mage 6), Divine Knight (Monk 6 + Knight 6), Machinist " +
                 "(Archer 6 + Chemist 6), Sacred Blade (Black Mage 5 + Thief 4), Seer (Arithmetician 4 + Mystic 4). Each shares its " +
                 "base job's level and JP (Knight, Monk, Archer, Thief, Arithmetician) and learns abilities of its own; the first four wear " +
                 "Agrias', Meliadoul's, Mustadio's and Valmafra's gear. Own figure where its sprite is installed, else the base job's. " +
                 "Off: the game's jobs only.")]
    [DefaultValue(OnOff.On)]
    public OnOff PrestigeJobs { get; set; } = OnOff.On;

    [Category("Battle pacing")]
    [DisplayName("HP cap 9999")]
    [Description("On (default, Regabond 2027-01-01): max HP and MP go up to 9999 (vanilla 999), and one hit can deal up to 9999 " +
                 "damage (vanilla 999). Off: the game's 999 caps.")]
    [DefaultValue(OnOff.On)]
    public OnOff HpCap { get; set; } = OnOff.On;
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
