using Sirenix.OdinInspector;
using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// When and how the game asks the player for a rating: after so long played in a launch, or at a moment the game
    /// reports once the player has reached a level, and whether the game's own window comes before the store's review
    /// window.
    /// </summary>
    [CreateAssetMenu(fileName = "RateUsConfig", menuName = "Game/Rate Us/Rate Us Config")]
    public sealed class RateUsConfig : ScriptableObject
    {
        /// <summary>Seconds of play before the window comes up, by default.</summary>
        public const float DefaultShowAfterSeconds = 180f;

        /// <summary>The level <see cref="RateUsShowMode.AtMomentFromLevel"/> asks from, by default.</summary>
        public const int DefaultShowFromLevel = 3;

        [SerializeField]
        [Tooltip("When the game asks by itself.\n" +
                 "After Play Time: once Show After Seconds of play have passed in a launch.\n" +
                 "At Moment From Level: when the game reports a moment to ask at (IRateUsService.TryShowAtMoment), " +
                 "once the player has reached Show From Level. No timer.\n" +
                 "Either way at most once a launch, and never again once the store's review window has opened.")]
        private RateUsShowMode _showMode = RateUsShowMode.AfterPlayTime;

        // Each mode shows only its own field: the other's is kept, just hidden.
        [SerializeField]
        [ShowIf(nameof(_showMode), RateUsShowMode.AfterPlayTime)]
        [Min(0f)]
        [Tooltip("Seconds of play in a launch before the game asks for a rating. Game time: it stands still while an " +
                 "ad holds the game and while the app is in the background. Offline it waits for a connection.")]
        private float _showAfterSeconds = DefaultShowAfterSeconds;

        [SerializeField]
        [ShowIf(nameof(_showMode), RateUsShowMode.AtMomentFromLevel)]
        [Min(1)]
        [Tooltip("The player's level from which a reported moment asks; below it the moment passes and nothing comes " +
                 "up. 1: from the start.")]
        private int _showFromLevel = DefaultShowFromLevel;

        [SerializeField]
        [Tooltip("On: the game's own window (RateUsUI) comes up first, and Rate in it opens the store's review " +
                 "window. Off: the store's review window opens at once, without the game's window.")]
        private bool _showRateUsUIOffer = true;

        /// <summary>When the game asks by itself.</summary>
        public RateUsShowMode ShowMode => _showMode;

        /// <summary>Seconds of play in a launch before the window comes up, in <see cref="RateUsShowMode.AfterPlayTime"/>.</summary>
        public float ShowAfterSeconds => Mathf.Max(0f, _showAfterSeconds);

        /// <summary>
        /// The player's level from which a reported moment asks, in <see cref="RateUsShowMode.AtMomentFromLevel"/>.
        /// </summary>
        public int ShowFromLevel => Mathf.Max(1, _showFromLevel);

        /// <summary>
        /// Whether the game's own window comes up first; otherwise the store's review window opens straight away.
        /// </summary>
        public bool ShowRateUsUIOffer => _showRateUsUIOffer;

        /// <summary>Test hook: fills the asset without going through the serializer.</summary>
        internal void Configure(
            float showAfterSeconds,
            bool showRateUsUIOffer = true,
            RateUsShowMode showMode = RateUsShowMode.AfterPlayTime,
            int showFromLevel = DefaultShowFromLevel)
        {
            _showAfterSeconds = showAfterSeconds;
            _showRateUsUIOffer = showRateUsUIOffer;
            _showMode = showMode;
            _showFromLevel = showFromLevel;
        }
    }
}
