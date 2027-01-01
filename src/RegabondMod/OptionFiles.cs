using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Puts the files for the chosen settings into the mod's own FFTIVC folder, where the FFTIVC mod loader reads them
/// like any other mod file. Alternatives and unmodified originals are kept under Options\. The mod's FFTIVC folder
/// ships with the defaults, so the mod works as designed even without this code.
///
/// Whole-file options copy or delete a file. Table options start from Options\Base\ (the shipped table) and change
/// single fields of single rows, so several options can share one table; with every option of a table at its
/// default the base file is copied byte for byte.
///
/// Runs when settings are saved on the Configure Mod page, and again at game start in case an update reset the files.
/// </summary>
public static class OptionFiles
{
    private static readonly string Tables = Path.Combine("FFTIVC", "tables", "enhanced");
    private static readonly string Nxd = Path.Combine("FFTIVC", "data", "enhanced", "nxd");
    private static readonly string StatusFile = Path.Combine(Tables, "StatusEffectData.xml");
    private static readonly string SpellFile = Path.Combine(Nxd, "overrideabilityactiondata.nxd");
    private static readonly string[] TextFiles = { "ability.en.nxd", "item.en.nxd", "jobcommand.en.nxd", "c_mes_id_sample.en.nxd", "guide.en.nxd", "guidepage.en.nxd" }; // guide*: the Tutorial lessons (tools/guide_text.py) // c_mes: row 16002, the performing notice (2.40.x)

    /// <summary>Starting HP of SpawnData rows 0-3 (male, female, Ramza, monster) in the shipped mod.</summary>

    private static readonly int[] ReequipJobs = { 1, 2, 3, 4, 7, 74 };
    private const int Reequip = 480;
    private static readonly int[] MythrilMagicItems = { 22, 72, 88, 190 };
    private static readonly int[] ReplacedAbilities = { 413, 479 };
    private const int FirstGenericJob = 74, LastGenericJob = 93;
    private const int MonsterSpawnRow = 3;

    /// <summary>JobData rows of monsters (94-159 and the variants at 169-173). 160-168 are unnamed human-type jobs.</summary>
    private static bool IsMonsterJob(int id) => id is >= 94 and <= 159 or >= 169 and <= 173;

    /// <summary>Copies Options\{option}\Regabond\{file} into place, or removes it to fall back to vanilla.</summary>
    private static void SwapFile(string modDir, string file, string option, bool regabond, List<string> changed)
    {
        if (regabond)
            CopyIfDifferent(Path.Combine(modDir, "Options", option, "Regabond", file), Path.Combine(modDir, file), changed);
        else
            DeleteIfPresent(Path.Combine(modDir, file), changed);
    }

    private const int TestStockItem = 33; // Defender
    private const int OilBombStandIn = 126, OilOptionsRow = 101; // Snowmelt Bomb; ItemOptionsData row with Oil
    private const string AllShops = "Yardrow, Gariland, Zeltennia, Limberry, Lionel, Eagrose, Riovanes, Lesalia, SalGhidos, Bervenia, Warjilis, Goug, Zaland, Dorter, Gollund";

    /// <summary>Returns the files it changed (empty when everything already matched the settings).</summary>
    /// <summary>Romandan Pistol, Mythril Gun, Stoneshooter: WP for the game's WP x WP.</summary>
    private static readonly int[] MagicGuns = { 74, 75, 76 };
    private const int MagicGunWpWithoutHook = 10; // formula 4: WP x spell power x Faith x Faith (about 50 at Faith 50/50)
    private static readonly (int Id, int Wp)[] GunWpWithoutHook = { (71, 5), (72, 5), (73, 12) };
    /// <summary>Battle Axe, Giant's Axe, Slasher, Iron Flail, Flail of Flame, Morning Star: WP for the game's 1..PA roll.</summary>
    private static readonly (int Id, int Wp)[] AxeFlailWpWithoutHook = { (48, 8), (49, 9), (50, 12), (67, 8), (68, 10), (69, 14), (70, 8) };

    public static List<string> Apply(string modDir, Config config)
    {
        var changed = new List<string>();

        string statusSrc = Path.Combine(modDir, "Options", "StatusDurations", "Regabond", StatusFile);
        if (config.StatusDurations == StatusDurations.Regabond)
            CopyIfDifferent(statusSrc, Path.Combine(modDir, StatusFile), changed);
        else
            DeleteIfPresent(Path.Combine(modDir, StatusFile), changed);

        string spellChoice = (config.SpellPower == SpellPower.Times1_3 ? "x1.3" : "x1.0") + "_" + config.SpellEconomy;
        CopyIfDifferent(Path.Combine(modDir, "Options", "Spells", spellChoice, SpellFile), Path.Combine(modDir, SpellFile), changed);

        string wotlShopFile = Path.Combine(Tables, "WotLItemData.xml");
        if (config.WotlShops == WotlShops.Never)
            DeleteIfPresent(Path.Combine(modDir, wotlShopFile), changed);
        else
            CopyIfDifferent(Path.Combine(modDir, "Options", "WotLShops", config.WotlShops.ToString(), wotlShopFile), Path.Combine(modDir, wotlShopFile), changed);

        // 2.11.1 test battle (tools/gen_test_battle.py): Mandalia Plains random battles get fixed test enemies while
        // Tests\testbattle.txt exists; otherwise the game's own overrideentrydata.nxd is used.
        string entryFile = Path.Combine(Nxd, "overrideentrydata.nxd");
        if (File.Exists(Path.Combine(modDir, "Tests", "testbattle.txt")))
            CopyIfDifferent(Path.Combine(modDir, "Options", "TestBattle", entryFile), Path.Combine(modDir, entryFile), changed);
        else
            DeleteIfPresent(Path.Combine(modDir, entryFile), changed);

        SwapFile(modDir, Path.Combine(Nxd, "difficultylevel.nxd"), "Difficulty", config.Difficulty == RegabondOrVanilla.Regabond, changed);
        SwapFile(modDir, Path.Combine(Tables, "MonsterJobCommandData.xml"), "Monsters", config.MonsterToughness == RegabondOrVanilla.Regabond, changed);

        foreach (string name in TextFiles)
        {
            string dst = Path.Combine(modDir, Nxd, name);
            if (config.Text == TextChoice.Vanilla)
                DeleteIfPresent(dst, changed);
            // Regabond (2026-12-21): every description names its scaling and hit stats, so Regabond text includes the
            // scaling lines too (RegabondPlusScaling is now the same; fold it in the final options pass).
            else if (name == "item.en.nxd")
                CopyIfDifferent(Path.Combine(modDir, "Options", "FormulaText", "Items", config.CombatPacing.ToString(), Nxd, name), dst, changed);
            else if (name == "ability.en.nxd")
                CopyIfDifferent(Path.Combine(modDir, "Options", "FormulaText", "Abilities",
                    File.Exists(Path.Combine(modDir, "Tests", "freejp.txt")) ? "TestFreeJp" : spellChoice, Nxd, name), dst, changed); // test switch: tools/test_free_jp.py
            else
                CopyIfDifferent(Path.Combine(modDir, "Options", "Text", "Regabond", Nxd, name), dst, changed);
        }

        // Job descriptions (innate line, element sentences) follow Generic innates and Monster toughness.
        string jobText = Path.Combine(modDir, Nxd, "job.en.nxd");
        if (config.Text != TextChoice.Vanilla)
        {
            string variant = (config.GenericInnates == OnOff.On ? "On" : "Off") + "_" + config.MonsterToughness;
            CopyIfDifferent(Path.Combine(modDir, "Options", "JobText", variant, Nxd, "job.en.nxd"), jobText, changed);
        }
        else
            DeleteIfPresent(jobText, changed);

        bool vanillaMonsters = config.MonsterToughness == RegabondOrVanilla.Vanilla;
        bool vanillaPacing = config.CombatPacing == RegabondOrVanilla.Vanilla;

        PatchTable(modDir, "SpawnData.xml", "Spawn", changed, !vanillaMonsters ? null : t =>
        {
            t.Remove(MonsterSpawnRow, "MP");
            t.Remove(MonsterSpawnRow, "HP"); // vanilla monster jobs grow fast: the 120 base only fits our growth
        });

        bool editJobs = config.SquireReequip == OnOff.Off || config.GenericInnates == OnOff.Off || vanillaPacing || vanillaMonsters;
        PatchTable(modDir, "JobData.xml", "Job", changed, !editJobs ? null : t =>
        {
            if (config.SquireReequip == OnOff.Off)
                foreach (int id in ReequipJobs)
                    for (int slot = 1; slot <= 4; slot++)
                        if (t.Get(id, $"InnateAbilityId{slot}") == Reequip.ToString(CultureInfo.InvariantCulture))
                            t.Remove(id, $"InnateAbilityId{slot}");
            if (config.GenericInnates == OnOff.Off)
                for (int id = FirstGenericJob; id <= LastGenericJob; id++)
                    for (int slot = 1; slot <= 4; slot++)
                        t.Remove(id, $"InnateAbilityId{slot}");
            foreach (int id in t.Ids())
            {
                if (IsMonsterJob(id))
                {
                    if (vanillaMonsters)
                        t.RemoveAllFields(id);
                }
                else if (vanillaPacing)
                {
                    t.Remove(id, "HPMultiplier");
                    t.Remove(id, "HPGrowth");
                    t.Remove(id, "CharacterEvasion");
                }
            }
        });

        bool gunOff = config.BattleCode == OnOff.Off, axeFlailOff = gunOff;
        // 2.41.x test switch Tests\oilbomb.txt (research/new_items.md): the Snowmelt Bomb stands in for the Oil Bomb - no
        // element, on-hit options row 101 (Oil). Tells whether a thrown bomb applies its weapon's on-hit status.
        bool oilBomb = File.Exists(Path.Combine(modDir, "Tests", "oilbomb.txt"));
        PatchTable(modDir, "ItemWeaponData.xml", "ItemWeapon", changed, !vanillaPacing && !gunOff && !axeFlailOff && !oilBomb ? null : t =>
        {
            if (oilBomb) { t.Set(OilBombStandIn, "Elements", "None"); t.Set(OilBombStandIn, "OptionsAbilityId", OilOptionsRow); }
            // The WP of guns, axes and flails is tuned for the weapon hooks (WeaponHooks); with a hook off, the 2.4.5 WP.
            if (gunOff) foreach (var (id, wp) in GunWpWithoutHook) t.Set(id, "Power", wp);
            if (gunOff || vanillaPacing) // magic guns need the hook for weapon formula 2: back to their own formula 4
                foreach (int id in MagicGuns)
                {
                    t.Remove(id, "Formula");
                    t.Remove(id, "OptionsAbilityId");
                    if (!vanillaPacing) t.Set(id, "Power", MagicGunWpWithoutHook);
                }
            if (axeFlailOff) foreach (var (id, wp) in AxeFlailWpWithoutHook) t.Set(id, "Power", wp);
            if (vanillaPacing)
                foreach (int id in t.Ids())
                {
                    t.Remove(id, "Power");
                    t.Remove(id, "Evasion");
                }
        });

        // 2.41.x test switch Tests\teststock.txt: every Outfitter sells Defender (a knight sword) from chapter 1 for 100 gil.
        bool testStock = File.Exists(Path.Combine(modDir, "Tests", "teststock.txt"));
        PatchTable(modDir, "ItemData.xml", "Item", changed, config.MythrilMagic == OnOff.On && !testStock ? null : t =>
        {
            if (config.MythrilMagic != OnOff.On)
                foreach (int id in MythrilMagicItems)
                    t.Remove(id, "EquipBonusId");
            if (testStock) { t.Set(TestStockItem, "Price", 100); t.Set(TestStockItem, "ShopAvailability", "Chapter1_Start"); }
        });
        PatchTable(modDir, "ItemShopsData.xml", "ItemShops", changed, !testStock ? null : t => t.Set(TestStockItem, "Shops", AllShops));

        bool vanillaJp = config.JpCosts == RegabondOrVanilla.Vanilla;
        PatchTable(modDir, "AbilityData.xml", "Ability", changed, config.ReplacedAbilityJp == JpCostOwner.Regabond && !vanillaJp ? null : t =>
        {
            foreach (int id in vanillaJp ? t.Ids() : ReplacedAbilities.ToList())
                t.Remove(id, "JPCost");
        });

        foreach (var (file, bytes) in EnemyLevels.Build(modDir, config))
        {
            if (bytes == null)
                DeleteIfPresent(Path.Combine(modDir, file), changed);
            else
                WriteIfDifferent(Path.Combine(modDir, file), bytes, changed);
        }

        return changed;
    }

    /// <summary>Writes FFTIVC\tables\enhanced\{file}: the base table as is when <paramref name="edit"/> is null, else edited.</summary>
    private static void PatchTable(string modDir, string file, string rowTag, List<string> changed, Action<Table>? edit)
    {
        string src = Path.Combine(modDir, "Options", "Base", Tables, file);
        string dst = Path.Combine(modDir, Tables, file);
        if (edit == null)
        {
            CopyIfDifferent(src, dst, changed);
            return;
        }
        if (!File.Exists(src))
            throw new FileNotFoundException("Option file missing", src);

        byte[] original = File.ReadAllBytes(src);
        string text = new UTF8Encoding(false).GetString(original).TrimStart('\uFEFF');
        var doc = XDocument.Parse(text, LoadOptions.PreserveWhitespace);
        edit(new Table(doc, rowTag));
        // Keep the base file's BOM, declaration and line endings so only the edited lines differ.
        // (ToString writes Windows line breaks; the whitespace after the declaration is kept as a document node.)
        string output = (doc.Declaration?.ToString() ?? "") + doc.ToString(SaveOptions.DisableFormatting).Replace("\r\n", "\n");
        if (text.Contains("\r\n"))
            output = output.Replace("\n", "\r\n");
        bool bom = original.Length >= 3 && original[0] == 0xEF && original[1] == 0xBB && original[2] == 0xBF;
        WriteIfDifferent(dst, new UTF8Encoding(bom).GetPreamble().Concat(new UTF8Encoding(false).GetBytes(output)).ToArray(), changed);
    }

    /// <summary>Field access on the rows of one modloader table XML (Entries/&lt;rowTag&gt; with an Id child).</summary>
    private sealed class Table(XDocument doc, string rowTag)
    {
        private XElement? Row(int id) => doc.Root?.Element("Entries")?.Elements(rowTag)
            .FirstOrDefault(r => (string?)r.Element("Id") == id.ToString(CultureInfo.InvariantCulture));

        public string? Get(int id, string field) => (string?)Row(id)?.Element(field);

        public List<int> Ids() => doc.Root?.Element("Entries")?.Elements(rowTag)
            .Select(r => int.Parse((string)r.Element("Id")!, CultureInfo.InvariantCulture)).ToList() ?? new();

        /// <summary>Leaves only the Id, so the row inherits every value.</summary>
        public void RemoveAllFields(int id)
        {
            var row = Row(id);
            if (row == null) return;
            foreach (var el in row.Elements().Where(e => e.Name != "Id").ToList())
                Remove(id, el.Name.LocalName);
        }

        public void Set(int id, string field, int value) => Set(id, field, value.ToString(CultureInfo.InvariantCulture));

        public void Set(int id, string field, string text)
        {
            var row = Row(id);
            if (row == null)
            {
                var entries = doc.Root!.Element("Entries")!;
                entries.Add(new XText("  "), new XElement(rowTag,
                    new XText("\n      "), new XElement("Id", id),
                    new XText("\n      "), new XElement(field, text),
                    new XText("\n    ")), new XText("\n  "));
                return;
            }
            var el = row.Element(field);
            if (el != null) { el.Value = text; return; }
            var idEl = row.Element("Id")!;
            // Keep the Id line's trailing comment on the Id line.
            XNode after = idEl.NextNode is XText t && !t.Value.Contains('\n') && t.NextNode is XComment c ? c : idEl;
            after.AddAfterSelf(new XText("\n      "), new XElement(field, text));
        }

        public void Remove(int id, string field)
        {
            var el = Row(id)?.Element(field);
            if (el == null) return;
            // Drop the element with its line: the indentation before it and a comment on the same line.
            if (el.NextNode is XText t && !t.Value.Contains('\n') && t.NextNode is XComment c) { c.Remove(); t.Remove(); }
            if (el.PreviousNode is XText ws && string.IsNullOrWhiteSpace(ws.Value)) ws.Remove();
            el.Remove();
        }
    }

    private static void CopyIfDifferent(string src, string dst, List<string> changed)
    {
        if (!File.Exists(src))
            throw new FileNotFoundException("Option file missing", src);
        WriteIfDifferent(dst, Retry(() => File.ReadAllBytes(src)), changed);
    }

    private static void WriteIfDifferent(string dst, byte[] bytes, List<string> changed)
    {
        if (File.Exists(dst) && bytes.AsSpan().SequenceEqual(Retry(() => File.ReadAllBytes(dst))))
            return;
        Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
        Retry(() => { File.WriteAllBytes(dst, bytes); return 0; });
        changed.Add(dst);
    }

    /// <summary>2.39.1: the mod loader can hold a table open for a moment at startup ("being used by another
    /// process", seen with JobData.xml); try again for up to ~2 s before giving up. Costs nothing when the file is free.</summary>
    private static T Retry<T>(Func<T> io)
    {
        for (int i = 0; ; i++)
        {
            try { return io(); }
            catch (IOException e) when (i < 20 && e is not FileNotFoundException && e is not DirectoryNotFoundException) { Thread.Sleep(100); }
        }
    }

    private static void DeleteIfPresent(string path, List<string> changed)
    {
        if (!File.Exists(path))
            return;
        File.Delete(path);
        changed.Add(path);
    }
}
