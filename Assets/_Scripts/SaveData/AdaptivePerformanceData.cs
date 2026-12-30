using Game.SaveSystem;

/// <summary>
/// Whether the adaptive performance test has ever run to the end on this device, and the game version it was last
/// started on. Read and changed through <c>AdaptivePerformanceTestState</c>.
/// </summary>
public class AdaptivePerformanceData : ISavableData
{
    public bool IsTestCompleted;

    /// <summary><c>Application.version</c> of the launch that last opened the test scene.</summary>
    public string GameVersion;
}
