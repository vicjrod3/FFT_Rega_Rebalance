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
    private readonly List<object> _keep = new();
    private FallenHooks? _fallenHooks;
    private GuildHooks? _guildHooks; // kept alive: the hooks call into it
    private JpPool? _jpPool; // kept alive: the hooks call into it

    public void StartEx(IModLoaderV1 loaderApi, IModConfigV1 modConfig)
    {
        var loader = (IModLoader)loaderApi;
        var logger = (ILogger)loader.GetLogger();
        string modDir = loader.GetDirectoryForModId(modConfig.ModId);
        var config = Config.FromFile(Path.Combine(loader.GetModConfigDirectory(modConfig.ModId), "Config.json"), "Regabond's Rebalance");
        string summary = $"status durations {config.StatusDurations}, spell power {config.SpellPower}, " +
                         $"Squire Reequip {config.SquireReequip}, Mythril magic {config.MythrilMagic}, " +
                         $"Evasive Stance/Aim +20 JP {config.ReplacedAbilityJp}, text {config.Text}, combat pacing {config.CombatPacing}, " +
                         $"monsters {config.MonsterToughness}, difficulty {config.Difficulty}, spell economy {config.SpellEconomy}, " +
                         $"JP costs {config.JpCosts}, generic innates {config.GenericInnates}, WotL items in shops {config.WotlShops}";

        if (config.WotlShops != WotlShops.Never)
            logger.WriteLine(Tag + $"WotL items in shops is set to {config.WotlShops} (experimental, needs WotL Restoration). " +
                             "If they don't appear in shops, the game can't list items above id 260 - set it back to Never.", logger.ColorYellow);

        try
        {
            try { RandomSquads.Wotl = loader.GetActiveMods().Any(m => m.Generic.ModId.Equals("WotLCharacters", StringComparison.OrdinalIgnoreCase)); } catch { }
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
        if (!loader.GetController<IReloadedHooks>().TryGetTarget(out var hooks))
        {
            logger.WriteLine(Tag + "the Reloaded hooks library isn't loaded - guns, axes and flails keep the game's damage.", logger.ColorYellow);
            return;
        }
        nint exeBase = Process.GetCurrentProcess().MainModule!.BaseAddress;
        Action<string, bool> log = (m, warn) =>
        {
            logger.WriteLine(Tag + m, warn ? logger.ColorYellow : logger.TextColor);
            BattleLog.Write(m); // fallen units, crystals and warnings also go to the test log
        };
        try { BattleLog.Init(modDir, exeBase, log); } catch (Exception e) { log($"battle log off ({e.Message}).", true); }
        // Tests\skip.txt (one class name per line, # comments): those pieces don't install. For finding which piece
        // causes a crash without a rebuild per guess.
        var skipPath = Path.Combine(modDir, "Tests", "skip.txt");
        var skip = File.Exists(skipPath)
            ? new HashSet<string>(File.ReadAllLines(skipPath).Select(l => l.Split('#')[0].Trim()).Where(l => l.Length > 0), StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>();
        if (skip.Count > 0) log($"Tests\\skip.txt: not installing {string.Join(", ", skip)}.", true);
        bool Skipped(string name) => skip.Contains(name);
        ExeImage exe;
        try { exe = new ExeImage(exeBase); }
        catch (Exception e) { log($"could not read the game's exe ({e.Message}) - battle code changes are off.", true); return; }
        if (!Skipped("ShoutAi")) try { ShoutAi.Install(exeBase, modDir, log); } catch (Exception e) { log($"Shout AI failed: {e.Message}", true); } // MR9
        if (!Skipped("HardMode")) try { HardMode.Install(exeBase, modDir, log); } catch (Exception e) { log($"Hard mode failed: {e.Message}", true); } // Tactician: units, not stats
        if (!Skipped("StoryLoadouts")) try { StoryLoadouts.Install(modDir, log); } catch (Exception e) { log($"Story loadouts failed: {e.Message}", true); } // Ch1-4 battle_audit loadouts
if (!Skipped("AutoProceed")) try { AutoProceed.Install(exeBase, log); } catch (Exception e) { log($"Auto-proceed start failed: {e.Message}", true); } // P13
if (!Skipped("BombLookup")) try { BombLookup.Install(exeBase, log); } catch (Exception e) { log($"Throw Bombs lookup fix failed: {e.Message}", true); } // 2027-01-01 battle-load crash
if (!Skipped("OilCheck")) try { OilCheck.Install(exeBase, modDir, log); } catch (Exception e) { log($"Oil check failed: {e.Message}", true); }
if (!Skipped("AiTuning")) try { AiTuning.Install(exeBase, modDir, log); } catch (Exception e) { log($"enemy AI tuning failed: {e.Message}", true); }
if (!Skipped("ArithAim")) try { ArithAim.Install(exeBase, modDir, log); } catch (Exception e) { log($"Arithmetician aim failed: {e.Message}", true); }
if (!Skipped("ValmafraJob")) try { ValmafraJob.Install(exeBase, log); } catch (Exception e) { log($"Valmafra job failed: {e.Message}", true); }
if (!Skipped("InvisibleAim")) try { InvisibleAim.Install(exeBase, modDir, log); } catch (Exception e) { log($"invisible aim failed: {e.Message}", true); }
if (!Skipped("InvisibleHide")) try { InvisibleHide.Install(exeBase, modDir, log); } catch (Exception e) { log($"hidden invisible enemies failed: {e.Message}", true); }
if (!Skipped("JobTreePanels")) try { JobTreePanels.Install(exeBase, modDir, log); } catch (Exception e) { log($"Job Tree panels failed: {e.Message}", true); }
if (!Skipped("HiddenJobUnlock")) try { HiddenJobUnlock.Install(exeBase, modDir, log); } catch (Exception e) { log($"Hidden job unlock failed: {e.Message}", true); }
JobScreenPages.PrestigeOption = config.PrestigeJobs == OnOff.On;   // Regabond 2027-01-01: prestige jobs on by default
if (!Skipped("JobScreenPages")) try { JobScreenPages.Install(exeBase, hooks, modDir, log); } catch (Exception e) { log($"Job screen page two failed: {e.Message}", true); }
if (config.PrestigeJobs == OnOff.On && !Skipped("PrestigeJobs")) try { PrestigeJobs.Install(exeBase, modDir, log); } catch (Exception e) { log($"Prestige jobs failed: {e.Message}", true); }
if (config.PrestigeJobs == OnOff.On && !Skipped("PrestigeLooks")) try { PrestigeLooks.Install(exeBase, modDir, log); } catch (Exception e) { log($"Prestige looks failed: {e.Message}", true); }
if (!Skipped("DarkKnightKit")) try { DarkKnightKit.Install(exeBase, modDir, log); } catch (Exception e) { log($"Dark Knight spells failed: {e.Message}", true); }
        if (!Skipped("PartyScale")) try { PartyScale.Install(exeBase, modDir, log); } catch (Exception e) { log($"level scale failed: {e.Message}", true); } // N6 E5/E7
        if (!Skipped("LookPoolWide")) try { LookPoolWide.Install(exeBase, modDir, log); } catch (Exception e) { log($"HD looks (test) failed: {e.Message}", true); } // N6 E14, Tests\\hdlooks.txt
        // core step 4 (2.36.0): Dual Wield x0.8 and the gear effects are defaults; Tests\nodwpenalty.txt / nogeareffects.txt turn them off
        WeaponHooks.DwPenaltyOn = !File.Exists(Path.Combine(modDir, "Tests", "nodwpenalty.txt"));
        // Regabond 2027-01-01 "Turn both on": Brave/Faith stacks on by default (Configure Mod option; Tests\nobravestacks.txt off)
        BraveStacks.On = config.BraveFaithStacks == OnOff.On && !File.Exists(Path.Combine(modDir, "Tests", "nobravestacks.txt"));
        GuildHooks.RecruitStats = File.Exists(Path.Combine(modDir, "Tests", "recruitstats.txt")); // core 3.0 step 1 check
        WeaponHooks.HeaveOn = !File.Exists(Path.Combine(modDir, "Tests", "noheaveknockback.txt")); // MR12
        MonsterTwins.On = !File.Exists(Path.Combine(modDir, "Tests", "nomonstertwins.txt")); // MR3
        GearEffects.On = !File.Exists(Path.Combine(modDir, "Tests", "nogeareffects.txt")); // knives +1 Speed, flails -1 Speed and knockback, armor -1 Move
        WeaponHooks.ProcStackOn = File.Exists(Path.Combine(modDir, "Tests", "procstack.txt")); // 2.18.0 test: spell + status on one weapon
        DamageCore.On = !File.Exists(Path.Combine(modDir, "Tests", "oldcore.txt")); // core 3.0 step 2: on unless this test file exists
        if (!Skipped("DamageCore")) try { DamageCore.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { DamageCore.On = false; log($"damage core failed: {e.Message}", true); }
        if (!Skipped("WeaponHooks")) try { _weaponHooks = new WeaponHooks(exe, hooks, exeBase, log); } catch (Exception e) { log($"weapon hooks failed: {e.Message}", true); }
        EvasionHooks.KnightParry = config.GenericInnates == OnOff.On;
        if (!Skipped("EvasionHooks")) try { EvasionHooks.Install(exe, hooks, exeBase, Path.Combine(modDir, "ItemEvasion.txt"), log, _keep); } catch (Exception e) { log($"item evasion failed: {e.Message}", true); }
        if (!Skipped("JobMEvDisplay")) try { JobMEvDisplay.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"job magick evasion display failed: {e.Message}", true); }
        if (!Skipped("PotionHooks")) try { PotionHooks.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"hybrid potions failed: {e.Message}", true); }
        AreaPreview.On = File.Exists(Path.Combine(modDir, "Tests", "areapreview.txt")); // 2.20.0 probe; 2.24.0 area damage in the forecast box (logs need Logs\enable.txt)
        if (!Skipped("AreaPreview")) try { AreaPreview.Install(exe, hooks, log); } catch (Exception e) { log($"area preview failed: {e.Message}", true); }
        if (!Skipped("DarkFaith")) try { DarkFaith.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"Dark Knight low Faith failed: {e.Message}", true); } // Regabond 2027-01-02
        if (!Skipped("ArmorHp")) try { ArmorHp.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"armor HP % failed: {e.Message}", true); } // option B (Regabond 2027-01-02)
        if (!Skipped("GearEffects")) try { GearEffects.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"gear effects test failed: {e.Message}", true); }
        if (!Skipped("ThrowAim")) try { ThrowAim.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Throw/Aimed Shot stats failed: {e.Message}", true); }
        if (!Skipped("PrayerHooks")) try { PrayerHooks.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Prayer failed: {e.Message}", true); }
        if (!Skipped("MonkArts")) try { MonkArts.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Cyclone/Pummel failed: {e.Message}", true); }
        if (!Skipped("GeomancyCore")) try { GeomancyCore.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Geomancy core failed: {e.Message}", true); }
        if (!Skipped("LimitBlades")) try { LimitBlades.Install(exe, exeBase, log); } catch (Exception e) { log($"Limit blades failed: {e.Message}", true); }
        if (!Skipped("TrapHooks")) try { TrapHooks.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Traps failed: {e.Message}", true); }
        if (!Skipped("HeavenNether")) try { HeavenNether.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Heaven/Nether failed: {e.Message}", true); }
        if (!Skipped("StandFast")) try { StandFast.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Stand Fast failed: {e.Message}", true); }
        if (!Skipped("OptimizeGear")) try { OptimizeGear.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"Optimize failed: {e.Message}", true); } // OE2/OE4 (Regabond 2027-01-01)
        if (!Skipped("EnemyGearChance")) try { EnemyGearChance.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"enemy gear chance failed: {e.Message}", true); } // PS5b (Regabond 2027-01-01)
        if (!Skipped("SquireGuard")) try { SquireGuard.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Defend / Guardian failed: {e.Message}", true); }
        if (!Skipped("DreadMarch")) try { DreadMarch.Install(exe, exeBase, log); } catch (Exception e) { log($"Dread March failed: {e.Message}", true); }
        if (!Skipped("SignatureGear")) try { SignatureGear.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"signature weapons failed: {e.Message}", true); }
        if (!Skipped("AxeCleave")) try { AxeCleave.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"axe cleave failed: {e.Message}", true); }
        if (!Skipped("MoveHooks")) try { MoveHooks.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"after-move hooks failed: {e.Message}", true); }
        if (!Skipped("ShopRepair")) try { ShopRepair.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"Repair failed: {e.Message}", true); }
        if (!Skipped("DenReturns")) try { DenReturns.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"Den returns failed: {e.Message}", true); }
        if (!Skipped("ExtraSpoils")) try { ExtraSpoils.Install(exe, hooks, exeBase, log, _keep); ExtraSpoils.Providers.Add(DenReturns.GenjiSpoils); ExtraSpoils.Providers.Add(DenReturns.StolenSpoils); DenReturns.KeyBase = exeBase; ExtraSpoils.Providers.Add(DenReturns.RibbonSpoils); StoryChoices.Install(exeBase, modDir, log); DynamicLoot.Base = exeBase; ExtraSpoils.Providers.Add(DynamicLoot.Provide); } catch (Exception e) { log($"extra spoils failed: {e.Message}", true); }
        if (!Skipped("GilEconomy")) try { GilEconomy.Install(hooks, exeBase, log, _keep, skip); } catch (Exception e) { log($"gil economy failed: {e.Message}", true); } // P15
        if (!Skipped("GilLog")) try { GilLog.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"gil log failed: {e.Message}", true); }
        if (!Skipped("ReactionHooks")) try { ReactionHooks.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"reaction hooks failed: {e.Message}", true); }
        PerformerHooks.HurtAllies = File.Exists(Path.Combine(modDir, "Tests", "hurtallies.txt"));
        PerformerHooks.EncoreApply = File.Exists(Path.Combine(modDir, "Tests", "encoreapply.txt"));
        if (!Skipped("DialogProbe")) try { DialogProbe.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"dialog probe failed: {e.Message}", true); }
        if (!Skipped("ZodiacMarks")) try { ZodiacMarks.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"zodiac marks failed: {e.Message}", true); }
        if (!Skipped("PerformerHooks")) try { PerformerHooks.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Performer hooks failed: {e.Message}", true); }
        if (!Skipped("BraveStacks")) try { BraveStacks.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Brave/Faith stacks failed: {e.Message}", true); }
        if (!Skipped("GameFiles")) try { GameFiles.Install(exe, exeBase, modDir, log); } catch (Exception e) { log($"game files failed: {e.Message}", true); } // snowy ground + face parts from the player's game files (Regabond 2027-01-01)
        if (!Skipped("Missions")) try { Missions.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"Missions failed: {e.Message}", true); } // R1-R3, R6, random battles
        if (!Skipped("BattleItems")) try { BattleItems.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"N1 items failed: {e.Message}", true); }
        GeomancerInnate.On = config.GenericInnates == OnOff.On;
        if (!Skipped("GeomancerInnate")) try { GeomancerInnate.Install(exe, hooks, exeBase, log, _keep); } catch (Exception e) { log($"Geomancer innate failed: {e.Message}", true); }
        if (config.Weather == OnOff.Off) log("weather: off (Configure Mod) - the game's own weather.", false);
        else if (!Skipped("Weather")) try { Weather.Install(exe, hooks, exeBase, modDir, log, _keep); } catch (Exception e) { log($"weather failed: {e.Message}", true); } // on by default (Regabond 2027-01-01); Configure Mod > Weather
        if (!Skipped("HpCapTest")) try { HpCapTest.Install(exe, hooks, exeBase, modDir, log, config.HpCap == OnOff.On); } catch (Exception e) { log($"HP cap test failed: {e.Message}", true); }
        if (!Skipped("CrystalTimer")) try { CrystalTimer.Install(exe, exeBase, log); } catch (Exception e) { log($"crystal timer failed: {e.Message}", true); }
        if (!Skipped("GenderLocks")) try { GenderLocks.Install(exe, exeBase, log); } catch (Exception e) { log($"gender locks failed: {e.Message}", true); }
        if (!Skipped("PerformerJob")) try { GenderLocks.InstallPerformer(exe, hooks, exeBase, log); } catch (Exception e) { log($"Performer job failed: {e.Message}", true); }
        FallenHooks.Dir = modDir;
        if (!Skipped("FallenHooks")) try { _fallenHooks = new FallenHooks(exe, hooks, exeBase, log); } catch (Exception e) { log($"fallen units failed: {e.Message}", true); }
        GuildHooks.AffordCheck = true; // 2.25.8: always on (was Tests\guildafford.txt since 2.21.0): with it off, any hire over vanilla's 1,500 check went through and gil dropped to 0
        if (!Skipped("GuildHooks")) try { _guildHooks = new GuildHooks(exe, hooks, exeBase, log); } catch (Exception e) { log($"Guild recruits failed: {e.Message}", true); }
        bool sharedJp = false;
        try { sharedJp = loader.GetActiveMods().Any(m => m.Generic.ModId.Equals("fftivc.mechanics.sharedjp", StringComparison.OrdinalIgnoreCase)); } catch { }
        // 2.8.8: the safer probe (2.8.6's crashed opening the menu): reads 2.5 s after a request, on a frame tick.
        if (!Skipped("UiTextProbe")) try { UiTextProbe.Install(exe, hooks, log); } catch (Exception e) { log($"UI text probe failed: {e.Message}", true); }
        ReactionHooks.TestCounter = File.Exists(Path.Combine(modDir, "Tests", "secondreaction.txt")); // 2.11.0 fall-through test
        ReactionHooks.TestNature = File.Exists(Path.Combine(modDir, "Tests", "naturewrath.txt")); // 2.12.0: Nature's Wrath also answers weapon hits (probe)
        UiTextProbe.GateOff = File.Exists(Path.Combine(modDir, "Tests", "uigate-off.txt")); // 2.10.7 A/B timing switch
        GilLog.DenProbe = BattleLog.On && File.Exists(Path.Combine(modDir, "Tests", "denprobe.txt")); // 2.21.0 probe
        UniqueReturn.TestMode = File.Exists(Path.Combine(modDir, "Tests", "uniquetest.txt")); // 2.21.0
        UiTextProbe.HudOn = File.Exists(Path.Combine(modDir, "Tests", "hudwatch.txt")); // 2.11.4: the HUD layout log cost up to 16 ms a look
        if (!Skipped("MenuProbe")) try { MenuProbe.Init(exeBase, modDir); } catch (Exception e) { log($"menu probe failed: {e.Message}", true); }
        JpPool.Skip = skip; // per-hook names JpPool.Add/.Buy/.List1/.List2/.Row (crash hunt 2027-01-01)
        if (!Skipped("JpPool")) try { _jpPool = new JpPool(exe, hooks, exeBase, modDir, sharedJp, log); } catch (Exception e) { log($"JP pool failed: {e.Message}", true); }
        // Text probe step 2 finished (2026-12-21 test): menu text is rebuilt every few seconds, so live numbers will come
        // from hooking the text lookup instead of rewriting memory. TextProbe.Start(log) stays available for later probes.
        // TextLookupProbe (2026-12-21 test) is off: hooking the text row lookup blanked UI text (title menu, battle
        // panels), likely because callers of that routine rely on registers a managed hook does not keep. Its log did
        // show the UI's template tags (<num=lnum0>, <if(...)>, <string=lstr0>) and that table 19 is the UI text.
    }

    public void Suspend() { }
    public void Resume() { }
    public void Unload() { }
    public bool CanUnload() => false;
    public bool CanSuspend() => false;
    public Action Disposing { get; } = () => { };
}
