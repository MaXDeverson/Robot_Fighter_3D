using NUnit.Framework;

public class LegacySavesTests
{
    [Test]
    public void NothingOldGivesNothing()
    {
        var legacy = new LegacySaves(new FakePrefs());

        Assert.IsNull(legacy.ReadProgress());
        Assert.IsNull(legacy.ReadSettings());
        Assert.IsNull(legacy.ReadAdaptivePerformance());
        Assert.IsNull(legacy.ReadModules());
    }

    [Test]
    public void ProgressIsRead()
    {
        FakePrefs prefs = FakePrefs.FirstLaunch();
        prefs["UnlockedLevels"] = 7;
        prefs["TotalScore"] = 4321;
        prefs["SelectedCharacter"] = 3;
        prefs["Unlocked3"] = 3;
        prefs["ADSUNLOCK"] = 1;

        PlayerProgressData data = new LegacySaves(prefs).ReadProgress();

        Assert.AreEqual(7, data.FurthestOpenLevel);
        Assert.AreEqual(4321, data.Cash);
        Assert.AreEqual(3, data.SelectedCharacter);
        CollectionAssert.AreEqual(new[] { 3 }, data.OwnedCharacters);
        Assert.IsTrue(data.IsAdsRemoved);
    }

    [Test]
    public void FirstLaunchOwnsNothing()
    {
        PlayerProgressData data = new LegacySaves(FakePrefs.FirstLaunch()).ReadProgress();

        Assert.AreEqual(0, data.FurthestOpenLevel);
        Assert.IsEmpty(data.OwnedCharacters);
        Assert.IsFalse(data.IsAdsRemoved);
    }

    [Test]
    public void FightersOfTheFirstStoreAreOwned()
    {
        // That store zeroed the prices instead of marking the fighters.
        FakePrefs prefs = FakePrefs.FirstLaunch();
        foreach (string key in new[] { "jetPrice_01", "jetPrice_02", "jetPrice_03", "jetPrice_04" })
            prefs[key] = 0;

        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, new LegacySaves(prefs).ReadProgress().OwnedCharacters);
    }

    [Test]
    public void PurchaseGivenBeforeTheMenuIsRead()
    {
        // The store answers at launch, the first menu writes its keys later.
        PlayerProgressData data = new LegacySaves(new FakePrefs { ["ADSUNLOCK"] = 1 }).ReadProgress();

        Assert.IsTrue(data.IsAdsRemoved);
        Assert.IsEmpty(data.OwnedCharacters);
    }

    [Test]
    public void SettingsAreRead()
    {
        SettingsData data = new LegacySaves(new FakePrefs { ["Volume"] = 0f, ["Music"] = 0.4f, ["QualityLevel"] = 2 }).ReadSettings();

        Assert.AreEqual(0f, data.SfxVolume);
        Assert.AreEqual(0.4f, data.MusicVolume);
        Assert.IsTrue(data.HasQualityLevel);
        Assert.AreEqual(2, data.QualityLevel);
    }

    [Test]
    public void MissingSettingsKeepTheirDefaults()
    {
        SettingsData data = new LegacySaves(new FakePrefs { ["QualityLevel"] = 0 }).ReadSettings();

        Assert.AreEqual(1f, data.SfxVolume);
        Assert.AreEqual(1f, data.MusicVolume);
        Assert.IsTrue(data.HasQualityLevel);
    }

    [Test]
    public void PerformanceTestIsRead()
    {
        AdaptivePerformanceData data = new LegacySaves(new FakePrefs
        {
            ["AdaptivePerformance.TestCompleted"] = 1,
            ["AdaptivePerformance.GameVersion"] = "0.9.0",
        }).ReadAdaptivePerformance();

        Assert.IsTrue(data.IsTestCompleted);
        Assert.AreEqual("0.9.0", data.GameVersion);
    }
}
