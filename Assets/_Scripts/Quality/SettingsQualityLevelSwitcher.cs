using Game.AdaptivePerformance;
using UnityEngine;

/// <summary>
/// Hands the adaptive performance calibration the quality level through <see cref="SettingsManager"/>, so a downgrade
/// is saved for the next launches and reaches the settings window exactly as a change made in it does.
/// </summary>
public class SettingsQualityLevelSwitcher : IQualityLevelSwitcher
{
    private readonly SettingsManager _settingsManager;

    public SettingsQualityLevelSwitcher(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
    }

    public int CurrentLevel => _settingsManager.QualityLevel;

    public int LevelCount => QualitySettings.names.Length;

    public void SetLevel(int level) => _settingsManager.SetQualityLevel(level);
}
