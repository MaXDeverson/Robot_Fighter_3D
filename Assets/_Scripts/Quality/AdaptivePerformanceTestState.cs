using Game.SaveSystem;
using UnityEngine;

/// <summary>
/// Whether the adaptive performance test has to run. It goes before the menu until it has completed once, and once more on
/// the first launch of every new version. Kept in <see cref="AdaptivePerformanceData"/>.
/// </summary>
public sealed class AdaptivePerformanceTestState
{
    private readonly SaveManager _saves;
    private readonly LegacySaves _legacy;

    public AdaptivePerformanceTestState(SaveManager saves, LegacySaves legacy)
    {
        _saves = saves;
        _legacy = legacy;
    }

    /// <summary>
    /// True if the test has to run on this launch. The version is saved right here, not when the test completes: a test
    /// closed halfway after an update is not forced on the player again. The first launch still waits for
    /// <see cref="MarkCompleted"/>.
    /// </summary>
    public bool TryStartOnLaunch()
    {
        AdaptivePerformanceData data = Load();
        bool isNeeded = !data.IsTestCompleted || data.GameVersion != Application.version;

        data.GameVersion = Application.version;
        _saves.TrySave(data);
        return isNeeded;
    }

    public void MarkCompleted()
    {
        AdaptivePerformanceData data = Load();
        data.IsTestCompleted = true;
        data.GameVersion = Application.version;
        _saves.TrySave(data);
    }

    private AdaptivePerformanceData Load()
    {
        return _saves.Load<AdaptivePerformanceData>() ?? _legacy.ReadAdaptivePerformance() ?? new AdaptivePerformanceData();
    }
}
