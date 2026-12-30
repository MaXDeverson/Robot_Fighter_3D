using Game.SaveSystem;

/// <summary>The choices of the settings window. Read and changed through <c>SettingsManager</c>.</summary>
/// <remarks>The field names are the save format: renaming one loses its value in every player's save.</remarks>
public class SettingsData : ISavableData
{
    // Unity keeps a quality level for the running session only. False until the settings window or the adaptive
    // performance test has picked one.
    public bool HasQualityLevel;
    public int QualityLevel;

    // 0 to 1.
    public float MusicVolume = 1f;
    public float SfxVolume = 1f;
}
