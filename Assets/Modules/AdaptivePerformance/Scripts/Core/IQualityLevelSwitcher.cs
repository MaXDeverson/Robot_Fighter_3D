namespace Game.AdaptivePerformance
{
    /// <summary>
    /// How the calibration reads and changes the quality level.
    /// </summary>
    /// <remarks>
    /// The game binds <c>SettingsQualityLevelSwitcher</c>, which goes through <c>SettingsManager</c> so everything
    /// that follows the quality level — the depth keyword, camera antialiasing, shadow casters — hears about a
    /// downgrade. With nothing bound, as in the test scene, the service falls back to
    /// <see cref="UnityQualityLevelSwitcher"/>.
    /// </remarks>
    public interface IQualityLevelSwitcher
    {
        int CurrentLevel { get; }

        int LevelCount { get; }

        void SetLevel(int level);
    }
}
