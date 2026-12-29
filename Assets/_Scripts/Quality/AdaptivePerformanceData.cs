using UnityEngine;

/// <summary>
/// Whether the adaptive performance test has ever run to the end on this device, and the game version it was last
/// started on. The test goes before the menu until it has completed once, and once more on the first launch of every
/// new version.
/// </summary>
public static class AdaptivePerformanceData
{
    private const string CompletedKey = "AdaptivePerformance.TestCompleted";
    private const string VersionKey = "AdaptivePerformance.GameVersion";

    /// <summary>
    /// True if the test has to run on this launch. The version is saved right here, not when the test completes: a test
    /// closed halfway after an update is not forced on the player again. The first launch still waits for
    /// <see cref="MarkCompleted"/>.
    /// </summary>
    public static bool TryStartOnLaunch()
    {
        bool isCompleted = PlayerPrefs.GetInt(CompletedKey, 0) != 0;
        if (isCompleted && PlayerPrefs.GetString(VersionKey) == Application.version)
            return false;

        PlayerPrefs.SetString(VersionKey, Application.version);
        PlayerPrefs.Save();
        return true;
    }

    public static void MarkCompleted()
    {
        PlayerPrefs.SetInt(CompletedKey, 1);
        PlayerPrefs.SetString(VersionKey, Application.version);
        PlayerPrefs.Save();
    }
}
