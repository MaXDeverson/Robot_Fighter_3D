using System;
using UnityEngine;

/// <summary>
/// The quality level of the graphics: puts the saved one back on every launch, changes it and saves it. The settings
/// window and the adaptive performance calibration both go through it (<see cref="SettingsQualityLevelSwitcher"/>).
/// </summary>
/// <remarks>
/// Saved in <see cref="PlayerPrefs"/> like the rest of this game's progress, so <c>Main_Menu.ResetGame</c> forgets it
/// too. Until a level has been picked the game is on High: the calibration of the first launch starts from it and can only go
/// down, Ultra is for the player to pick.
/// </remarks>
public sealed class SettingsManager : IBootStrapService
{
    private const string QualityLevelKey = "QualityLevel";

    // High, in the order of Project Settings > Quality. The default level of the platforms there is the same one, so that a
    // build is on it from its first frame; the editor does not use that default.
    private const int DefaultLevel = 1;

    public event Action<int> OnQualityLevelChanged;

    public int QualityLevel => QualitySettings.GetQualityLevel();

    // Unity forgets a quality level picked at runtime when the game closes.
    public void BootInitialize()
    {
        int level = PlayerPrefs.GetInt(QualityLevelKey, DefaultLevel);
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

        PlayerPrefs.SetInt(QualityLevelKey, level);
        PlayerPrefs.Save();

        OnQualityLevelChanged?.Invoke(level);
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
