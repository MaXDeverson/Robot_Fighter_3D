using System;
using Game.Events;
using Game.Gameplay.Events;

namespace Game.Analytics.Gameplay
{
    /// <summary>
    /// The game's own lifecycle: its launch, as a design event on <c>Game_Launched</c> and a progression complete on
    /// <c>Game_Launch</c>, both with which launch it is, and the quality level the adaptive performance test picked, on
    /// <c>AdaptivePerformanceQualityLv:&lt;name&gt;</c> with the index of the level as its value.
    /// </summary>
    /// <remarks>
    /// The launches are counted in <see cref="IAnalyticsStorage"/>, so the count survives restarts of the app;
    /// <c>first_launch</c> marks the launch that started the count. The progression is there for funnels: GameAnalytics
    /// lets only progression events into a progression funnel. It is a complete, not a start: a start that nothing
    /// completes reads as an abandoned progression.
    /// </remarks>
    public sealed class GameAnalyticsTracker : AnalyticsTracker
    {
        private const string LaunchesKey = "launches";

        private readonly IAnalyticsStorage _storage;

        /// <summary>Creates the tracker.</summary>
        public GameAnalyticsTracker(IEventSubscriber events, IAnalytics analytics, IAnalyticsStorage storage)
            : base(events, analytics)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        /// <inheritdoc />
        protected override void Subscribe()
        {
            Listen<GameLaunched>(OnGameLaunched);
            Listen<QualityCalibrated>(OnQualityCalibrated);
        }

        private void OnGameLaunched(GameLaunched gameEvent)
        {
            int launch = _storage.GetInt(LaunchesKey) + 1;
            _storage.SetInt(LaunchesKey, launch);

            Track(DescribeLaunch(
                AnalyticsEvent.Design(TrackingPlan.Names.GameLaunched, TrackingPlan.GameLaunchedSegment),
                launch));
            Track(DescribeLaunch(
                AnalyticsEvent.Progression(
                    TrackingPlan.Names.GameLaunchComplete,
                    ProgressionStatus.Complete,
                    TrackingPlan.GameLaunchCompleteSegment),
                launch));
        }

        private static AnalyticsEventBuilder DescribeLaunch(AnalyticsEventBuilder builder, int launch)
        {
            return builder
                .With(TrackingPlan.Keys.Launch, launch)
                .With(TrackingPlan.Keys.FirstLaunch, launch == 1);
        }

        private void OnQualityCalibrated(QualityCalibrated gameEvent)
        {
            Track(AnalyticsEvent
                .Design(
                    TrackingPlan.Names.QualityCalibrated,
                    TrackingPlan.QualityCalibratedSegment,
                    AnalyticsEventValidator.SanitizeSegment(gameEvent.QualityName))
                .WithValue(gameEvent.QualityLevel)
                .With(TrackingPlan.Keys.StartLevel, gameEvent.StartQualityLevel)
                .With(TrackingPlan.Keys.Downgrades, gameEvent.Downgrades));
        }
    }
}
