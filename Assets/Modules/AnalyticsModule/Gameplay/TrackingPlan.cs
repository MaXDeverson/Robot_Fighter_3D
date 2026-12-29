using System.Globalization;

namespace Game.Analytics.Gameplay
{
    /// <summary>
    /// The vocabulary this game reports in: event names, parameter keys and hierarchy segments, each spelled once.
    /// </summary>
    /// <remarks>
    /// Dashboards are built on these strings. Renaming a constant renames it in the data, and reports made before the
    /// rename stop matching the data after it — change them on purpose, not in passing.
    /// </remarks>
    public static class TrackingPlan
    {
        /// <summary>Event names.</summary>
        public static class Names
        {
            /// <summary>The game was launched.</summary>
            public const string GameLaunched = "game_launched";

            /// <summary>The same launch as a finished progression, for funnels.</summary>
            public const string GameLaunchComplete = "game_launch_complete";

            /// <summary>A level was loaded and is being played.</summary>
            public const string LevelStart = "level_start";

            /// <summary>A level was completed.</summary>
            public const string LevelComplete = "level_complete";

            /// <summary>The adaptive performance test picked a quality level.</summary>
            public const string QualityCalibrated = "adaptive_performance_quality";
        }

        /// <summary>Parameter keys.</summary>
        public static class Keys
        {
            /// <summary>Index of the level, as the game counts them: 0 for the first.</summary>
            public const string Level = "level";

            /// <summary>The quality level the adaptive performance test started on.</summary>
            public const string StartLevel = "start_level";

            /// <summary>How many quality levels the test went down.</summary>
            public const string Downgrades = "downgrades";

            /// <summary>Which launch of the game it is, 1 for the first counted.</summary>
            public const string Launch = "launch";

            /// <summary>Whether the launch is the first counted.</summary>
            public const string FirstLaunch = "first_launch";
        }

        /// <summary>The hierarchy segment of the game launch.</summary>
        public const string GameLaunchedSegment = "Game_Launched";

        /// <summary>The hierarchy segment of the launch as a finished progression.</summary>
        public const string GameLaunchCompleteSegment = "Game_Launch";

        /// <summary>The first hierarchy segment of a picked quality level; the name of the level follows it.</summary>
        public const string QualityCalibratedSegment = "AdaptivePerformanceQualityLv";

        /// <summary>The hierarchy segment of a started level: <c>Level_Start_3</c> for level index 3.</summary>
        public static string LevelStartSegment(int levelIndex)
        {
            return "Level_Start_" + levelIndex.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The hierarchy segment of a completed level: <c>Level_Complete3</c> for level index 3.</summary>
        public static string LevelCompleteSegment(int levelIndex)
        {
            return "Level_Complete" + levelIndex.ToString(CultureInfo.InvariantCulture);
        }
    }
}
