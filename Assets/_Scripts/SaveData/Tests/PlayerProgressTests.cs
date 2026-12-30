using System.Text.RegularExpressions;
using Game.SaveSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PlayerProgressTests
{
    private MemoryStorage _storage;
    private FakePrefs _prefs;
    private PlayerProgress _progress;

    [SetUp]
    public void SetUp()
    {
        _storage = new MemoryStorage();
        _prefs = new FakePrefs();
    }

    [TearDown]
    public void TearDown()
    {
        _progress?.Dispose();
        _progress = null;
    }

    [Test]
    public void NewPlayerStartsFromNothing()
    {
        Launch();

        Assert.AreEqual(0, _progress.FurthestOpenLevel);
        Assert.AreEqual(0, _progress.Cash);
        Assert.IsTrue(_progress.OwnsCharacter(0));
        Assert.IsFalse(_progress.OwnsCharacter(1));
        Assert.IsFalse(_progress.IsAdsRemoved);
        Assert.AreEqual(0, _storage.SaveCount);
    }

    [Test]
    public void OldProgressMovesIntoTheSaveOnce()
    {
        _prefs["UnlockedLevels"] = 5;
        _prefs["TotalScore"] = 900;
        _prefs["Unlocked1"] = 1;

        Launch();
        Assert.AreEqual(1, _storage.SaveCount);
        _progress.CompleteLevel(5);

        // The old records are still there, but the save counts now.
        Launch();
        Assert.AreEqual(6, _progress.FurthestOpenLevel);
        Assert.AreEqual(900, _progress.Cash);
        Assert.IsTrue(_progress.OwnsCharacter(1));
    }

    [Test]
    public void OldProgressSurvivesAFailedFirstSave()
    {
        _prefs["UnlockedLevels"] = 5;
        _storage.IsDiskFull = true;
        LogAssert.Expect(LogType.Error, new Regex("could not be saved"));
        Launch();
        Assert.AreEqual(5, _progress.FurthestOpenLevel);

        _storage.IsDiskFull = false;
        Launch();
        Assert.AreEqual(5, _progress.FurthestOpenLevel);
        Assert.AreEqual(1, _storage.SaveCount);
    }

    [Test]
    public void OutOfRangeValuesAreClamped()
    {
        _prefs["UnlockedLevels"] = 25;
        _prefs["SelectedCharacter"] = 9;

        Launch();

        Assert.AreEqual(PlayerProgress.LastLevel, _progress.FurthestOpenLevel);
        Assert.AreEqual(PlayerProgress.LastCharacter, _progress.SelectedCharacter);
    }

    [Test]
    public void OnlyTheFurthestLevelOpensTheNext()
    {
        Launch();
        _progress.CompleteLevel(0);
        _progress.CompleteLevel(0);
        _progress.CompleteLevel(3);

        Launch();
        Assert.AreEqual(1, _progress.FurthestOpenLevel);
    }

    [Test]
    public void LastLevelOpensNothingMore()
    {
        Launch();
        _progress.OpenAllLevels();
        _progress.CompleteLevel(PlayerProgress.LastLevel);

        Assert.AreEqual(PlayerProgress.LastLevel, _progress.FurthestOpenLevel);
    }

    [Test]
    public void FighterIsBoughtOnlyWithEnoughCash()
    {
        Launch();
        _progress.AddCash(6999);
        Assert.IsFalse(_progress.TryBuyCharacter(1, 7000));
        Assert.AreEqual(6999, _progress.Cash);

        _progress.AddCash(1);
        Assert.IsTrue(_progress.TryBuyCharacter(1, 7000));

        Launch();
        Assert.IsTrue(_progress.OwnsCharacter(1));
        Assert.AreEqual(0, _progress.Cash);
    }

    [Test]
    public void OwnedFighterIsNotPaidTwice()
    {
        Launch();
        _progress.AddCash(20000);
        _progress.TryBuyCharacter(1, 7000);
        _progress.TryBuyCharacter(1, 7000);

        Assert.AreEqual(13000, _progress.Cash);
    }

    [Test]
    public void CashIsNotWrittenOnEveryCoinButIsWrittenOnLeaving()
    {
        Launch();
        for (int i = 0; i < 20; i++)
            _progress.AddCash(10);
        Assert.AreEqual(0, _storage.SaveCount);

        Launch();
        Assert.AreEqual(1, _storage.SaveCount);
        Assert.AreEqual(200, _progress.Cash);
    }

    [Test]
    public void PurchasesAreKept()
    {
        Launch();
        _progress.RemoveAds();
        _progress.GiveAllCharacters();
        _progress.OpenAllLevels();

        Launch();
        Assert.IsTrue(_progress.IsAdsRemoved);
        Assert.IsTrue(_progress.OwnsAllCharacters);
        Assert.IsTrue(_progress.AreAllLevelsOpen);
    }

    [Test]
    public void NothingIsWrittenBeforeTheLoad()
    {
        var progress = new PlayerProgress(GameSaves.Create(_storage), new LegacySaves(_prefs));
        LogAssert.Expect(LogType.Error, new Regex("before the boot"));
        progress.RemoveAds();

        Assert.AreEqual(0, _storage.SaveCount);
    }

    [Test]
    public void ModuleValuesMoveFromTheOldRecordsAndAreKept()
    {
        _prefs["Ads.AdBlock.Permanent"] = 1;
        _prefs["Ads.AdBlock.EndsAtUtcTicks"] = "638000000000000000";
        _prefs["Analytics.launches"] = 12;
        _prefs["RateUs.Rated"] = 1;
        SaveManager saves = GameSaves.Create(_storage);

        var modules = new ModuleSaves(saves, new LegacySaves(_prefs));
        modules.SetInt("Analytics.launches", 13);
        modules.Delete("RateUs.Rated");
        modules.Save();
        modules.Save();
        Assert.AreEqual(2, _storage.SaveCount);

        modules = new ModuleSaves(saves, new LegacySaves(_prefs));
        Assert.AreEqual(1, modules.GetInt("Ads.AdBlock.Permanent", 0));
        Assert.AreEqual("638000000000000000", modules.GetString("Ads.AdBlock.EndsAtUtcTicks", null));
        Assert.AreEqual(13, modules.GetInt("Analytics.launches", 0));
        Assert.AreEqual(0, modules.GetInt("RateUs.Rated", 0));
        Assert.AreEqual(7, modules.GetInt("Nothing", 7));
    }

    [Test]
    public void SecretIsLongEnoughAndReadsItsOwnSaves()
    {
        var cipher = new SaveCipher(SaveEncryptionSecret.Bytes());
        byte[] plain = { 1, 2, 3 };

        Assert.AreEqual(32, SaveEncryptionSecret.Bytes().Length);
        CollectionAssert.AreEqual(plain, cipher.Decrypt("key", cipher.Encrypt("key", plain)));
    }

    // Closes the running game, if any, and starts it again on the same saves.
    private void Launch()
    {
        _progress?.Dispose();
        _progress = new PlayerProgress(GameSaves.Create(_storage), new LegacySaves(_prefs));
        _progress.BootInitialize();
    }
}
