using UnityEngine;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Changes the quality level on <see cref="QualitySettings"/> directly, and tells nobody.
    /// </summary>
    public sealed class UnityQualityLevelSwitcher : IQualityLevelSwitcher
    {
        public int CurrentLevel => QualitySettings.GetQualityLevel();

        public int LevelCount => QualitySettings.names.Length;

        public void SetLevel(int level) => QualitySettings.SetQualityLevel(level);
    }
}
