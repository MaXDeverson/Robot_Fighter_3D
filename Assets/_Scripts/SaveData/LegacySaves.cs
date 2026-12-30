using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Reads what the versions before the save files kept in PlayerPrefs, for the players who update. Whoever owns a type of
/// data asks here when there is no save of it yet, and saves what it gets.
/// </summary>
/// <remarks>
/// The old records are only read, never written or deleted: they stay as a copy to fall back on should the first save not
/// come through. Only a reset of the game deletes them. Every method returns null when there is nothing old to read.
/// </remarks>
public sealed class LegacySaves
{
    private const string UnlockedLevelsKey = "UnlockedLevels";
    private const string CashKey = "TotalScore";
    private const string SelectedCharacterKey = "SelectedCharacter";
    private const string AdsRemovedKey = "ADSUNLOCK";
    private const string OwnedCharacterKey = "Unlocked";
    private const string CharacterPriceKey = "jetPrice_0";
    private const string QualityLevelKey = "QualityLevel";
    private const string MusicVolumeKey = "Music";
    private const string SfxVolumeKey = "Volume";
    private const string TestCompletedKey = "AdaptivePerformance.TestCompleted";
    private const string TestVersionKey = "AdaptivePerformance.GameVersion";

    // The keys of the modules' own PlayerPrefs storages; ModuleSaves keeps them under the same names.
    private static readonly string[] ModuleNumberKeys =
    {
        "Ads.AdBlock.Permanent", "Analytics.consent", "Analytics.launches", "RateUs.Rated",
    };

    private static readonly string[] ModuleTextKeys = { "Ads.AdBlock.EndsAtUtcTicks" };

    private readonly IPrefs _prefs;

    public LegacySaves() : this(new UnityPrefs())
    {
    }

    internal LegacySaves(IPrefs prefs)
    {
        _prefs = prefs;
    }

    public PlayerProgressData ReadProgress()
    {
        var owned = new List<int>();
        bool isAnyPriceKnown = false;
        bool areAllPricesZero = true;
        for (int i = 1; i <= PlayerProgress.LastCharacter; i++)
        {
            bool isPriceKnown = _prefs.HasKey(CharacterPriceKey + i);
            bool isPriceZero = isPriceKnown && _prefs.GetInt(CharacterPriceKey + i) == 0;

            // The fifth never had a price; the purchase of all the fighters zeroed the other four.
            if (i < PlayerProgress.LastCharacter)
            {
                isAnyPriceKnown |= isPriceKnown;
                areAllPricesZero &= isPriceZero;
            }

            // Bought for cash or, since the new store, for money: the number itself. Bought in the first store: price 0.
            if (_prefs.GetInt(OwnedCharacterKey + i) == i || isPriceZero)
                owned.Add(i);
        }

        if (areAllPricesZero && !owned.Contains(PlayerProgress.LastCharacter))
            owned.Add(PlayerProgress.LastCharacter);

        bool isAnythingSaved = isAnyPriceKnown || owned.Count > 0 || _prefs.HasKey(UnlockedLevelsKey) ||
                               _prefs.HasKey(CashKey) || _prefs.HasKey(AdsRemovedKey);
        if (!isAnythingSaved)
            return null;

        return new PlayerProgressData
        {
            FurthestOpenLevel = _prefs.GetInt(UnlockedLevelsKey),
            Cash = _prefs.GetInt(CashKey),
            SelectedCharacter = _prefs.GetInt(SelectedCharacterKey),
            OwnedCharacters = owned,
            IsAdsRemoved = _prefs.GetInt(AdsRemovedKey) != 0,
        };
    }

    public SettingsData ReadSettings()
    {
        bool hasQualityLevel = _prefs.HasKey(QualityLevelKey);
        bool hasMusic = _prefs.HasKey(MusicVolumeKey);
        bool hasSfx = _prefs.HasKey(SfxVolumeKey);
        if (!hasQualityLevel && !hasMusic && !hasSfx)
            return null;

        var data = new SettingsData { HasQualityLevel = hasQualityLevel, QualityLevel = _prefs.GetInt(QualityLevelKey) };
        if (hasMusic)
            data.MusicVolume = Mathf.Clamp01(_prefs.GetFloat(MusicVolumeKey));
        if (hasSfx)
            data.SfxVolume = Mathf.Clamp01(_prefs.GetFloat(SfxVolumeKey));
        return data;
    }

    public AdaptivePerformanceData ReadAdaptivePerformance()
    {
        if (!_prefs.HasKey(TestCompletedKey) && !_prefs.HasKey(TestVersionKey))
            return null;

        return new AdaptivePerformanceData
        {
            IsTestCompleted = _prefs.GetInt(TestCompletedKey) != 0,
            GameVersion = _prefs.GetString(TestVersionKey),
        };
    }

    public ModulesData ReadModules()
    {
        var data = new ModulesData();
        foreach (string key in ModuleNumberKeys)
        {
            if (_prefs.HasKey(key))
                Add(data, key, _prefs.GetInt(key).ToString(CultureInfo.InvariantCulture));
        }

        foreach (string key in ModuleTextKeys)
        {
            if (_prefs.HasKey(key))
                Add(data, key, _prefs.GetString(key));
        }

        return data.Entries.Count > 0 ? data : null;
    }

    private static void Add(ModulesData data, string key, string value)
    {
        data.Entries.Add(new ModulesData.Entry { Key = key, Value = value });
    }

    /// <summary>PlayerPrefs, replaced in the tests: those must not touch the saves of the editor.</summary>
    internal interface IPrefs
    {
        bool HasKey(string key);
        int GetInt(string key);
        float GetFloat(string key);
        string GetString(string key);
    }

    private sealed class UnityPrefs : IPrefs
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public int GetInt(string key) => PlayerPrefs.GetInt(key);
        public float GetFloat(string key) => PlayerPrefs.GetFloat(key);
        public string GetString(string key) => PlayerPrefs.GetString(key);
    }
}
