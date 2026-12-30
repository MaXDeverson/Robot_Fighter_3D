using System;
using Game.SaveSystem;
using UnityEngine;

/// <summary>
/// The settings of the player, kept in <see cref="SettingsData"/>: the quality level of the graphics, put back on every launch,
/// and the volumes. The settings window and the adaptive performance calibration
/// (<see cref="SettingsQualityLevelSwitcher"/>) both go through it.
/// </summary>
/// <remarks>
/// Until a level has been picked the game is on High: the calibration of the first launch starts from it and can only go
/// down, Ultra is for the player to pick.
/// </remarks>
public sealed class SettingsManager : IBootStrapService
{
    // High, in the order of Project Settings > Quality. The default level of the platforms there is the same one, so that a
    // build is on it from its first frame; the editor does not use that default.
    private const int DefaultLevel = 1;

    private readonly SaveManager _saves;
    private readonly LegacySaves _legacy;

    private SettingsData _data = new SettingsData();

    public SettingsManager(SaveManager saves, LegacySaves legacy)
    {
        _saves = saves;
        _legacy = legacy;
    }

    public event Action<int> OnQualityLevelChanged;

    public int QualityLevel => QualitySettings.GetQualityLevel();

    /// <summary>0 to 1.</summary>
    public float MusicVolume => _data.MusicVolume;

    /// <summary>0 to 1.</summary>
    public float SfxVolume => _data.SfxVolume;

    // Unity forgets a quality level picked at runtime when the game closes.
    public void BootInitialize()
    {
        SettingsData saved = _saves.Load<SettingsData>();
        if (saved == null)
        {
            saved = _legacy.ReadSettings();
            if (saved != null)
                _saves.TrySave(saved);
        }

        _data = saved ?? new SettingsData();

        int level = _data.HasQualityLevel ? _data.QualityLevel : DefaultLevel;
        if (level < 0 || level >= QualitySettings.names.Length)
            level = DefaultLevel;
        if (level == QualityLevel)
            return;

        RememberEditorQualityLevel();
        QualitySettings.SetQualityLevel(level);
        OnQualityLevelChanged?.Invoke(level);
    }

    /// <summary>Applies the level, saves it for the next launches and tells whoever shows it.</summary>
    public void SetQualityLevel(int level)
    {
        RememberEditorQualityLevel();
        QualitySettings.SetQualityLevel(level);

        _data.HasQualityLevel = true;
        _data.QualityLevel = level;
        _saves.TrySave(_data);

        OnQualityLevelChanged?.Invoke(level);
    }

    /// <summary>Saves the volumes if they have changed.</summary>
    public void SetVolumes(float music, float sfx)
    {
        if (Mathf.Approximately(music, _data.MusicVolume) && Mathf.Approximately(sfx, _data.SfxVolume))
            return;

        _data.MusicVolume = music;
        _data.SfxVolume = sfx;
        _saves.TrySave(_data);
    }

    // In the editor the quality level belongs to the project settings: a level put back from the saves or picked in
    // play mode would still be there after it. The level play mode started on is restored once it is over, after
    // the adaptive performance service has restored its own.
    private static void RememberEditorQualityLevel()
    {
#if UNITY_EDITOR
        if (_editorQualityLevelBeforePlay >= 0)
            return;

        _editorQualityLevelBeforePlay = QualitySettings.GetQualityLevel();
        UnityEditor.EditorApplication.playModeStateChanged += RestoreEditorQualityLevel;
#endif
    }

#if UNITY_EDITOR
    private static int _editorQualityLevelBeforePlay = -1;

    private static void RestoreEditorQualityLevel(UnityEditor.PlayModeStateChange state)
    {
        if (state != UnityEditor.PlayModeStateChange.EnteredEditMode)
            return;

        UnityEditor.EditorApplication.playModeStateChanged -= RestoreEditorQualityLevel;

        if (QualitySettings.GetQualityLevel() != _editorQualityLevelBeforePlay)
            QualitySettings.SetQualityLevel(_editorQualityLevelBeforePlay);

        _editorQualityLevelBeforePlay = -1;
    }
#endif
}
