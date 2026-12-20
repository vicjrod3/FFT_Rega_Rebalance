namespace FFT.Regabonds.Rebalance;

/// <summary>
/// Puts the files for the chosen settings into the mod's own FFTIVC folder, where the FFTIVC mod loader reads them
/// like any other mod file. The alternatives are kept under Options\. The mod's FFTIVC folder ships with the defaults,
/// so the mod works as designed even without this code.
/// Runs when settings are saved on the Configure Mod page, and again at game start in case an update reset the files.
/// </summary>
public static class OptionFiles
{
    private static readonly string StatusFile = Path.Combine("FFTIVC", "tables", "enhanced", "StatusEffectData.xml");
    private static readonly string SpellFile = Path.Combine("FFTIVC", "data", "enhanced", "nxd", "overrideabilityactiondata.nxd");

    /// <summary>Returns the files it changed (empty when everything already matched the settings).</summary>
    public static List<string> Apply(string modDir, Config config)
    {
        var changed = new List<string>();

        string statusSrc = Path.Combine(modDir, "Options", "StatusDurations", "Regabond", StatusFile);
        if (config.StatusDurations == StatusDurations.Regabond)
            CopyIfDifferent(statusSrc, Path.Combine(modDir, StatusFile), changed);
        else
            DeleteIfPresent(Path.Combine(modDir, StatusFile), changed);

        string spellChoice = config.SpellPower == SpellPower.Times1_3 ? "x1.3" : "x1.0";
        CopyIfDifferent(Path.Combine(modDir, "Options", "SpellPower", spellChoice, SpellFile), Path.Combine(modDir, SpellFile), changed);

        return changed;
    }

    private static void CopyIfDifferent(string src, string dst, List<string> changed)
    {
        if (!File.Exists(src))
            throw new FileNotFoundException("Option file missing", src);
        if (File.Exists(dst) && File.ReadAllBytes(src).AsSpan().SequenceEqual(File.ReadAllBytes(dst)))
            return;
        Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
        File.Copy(src, dst, true);
        changed.Add(dst);
    }

    private static void DeleteIfPresent(string path, List<string> changed)
    {
        if (!File.Exists(path))
            return;
        File.Delete(path);
        changed.Add(path);
    }
}
