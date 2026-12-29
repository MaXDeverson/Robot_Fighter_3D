using System;
using UnityEngine;
using Zenject;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Keeps the physics steps per second (<see cref="Time.fixedDeltaTime"/>) at the rate the
    /// <see cref="AdaptivePerformanceConfig"/> sets for the current quality level.
    /// </summary>
    /// <remarks>
    /// Follows <see cref="QualitySettings.activeQualityLevelChanged"/>, so it does not matter who changes the level: the
    /// calibration, the settings window or the saved level put back at boot. Bind it in the <c>ProjectContext</c>: the
    /// rate has to hold in every scene.
    /// </remarks>
    public sealed class PhysicsRateApplier : IInitializable, IDisposable
    {
        private readonly AdaptivePerformanceConfig _config;

        private float _projectFixedDeltaTime;
        private bool _isInitialized;

        public PhysicsRateApplier(AdaptivePerformanceConfig config)
        {
            _config = config;
        }

        public void Initialize()
        {
            _projectFixedDeltaTime = Time.fixedDeltaTime;
            _isInitialized = true;
            QualitySettings.activeQualityLevelChanged += OnQualityLevelChanged;
            Apply(QualitySettings.GetQualityLevel());
        }

        // The fixed timestep is a project setting in the editor: the one play mode started on is put back.
        public void Dispose()
        {
            if (!_isInitialized)
                return;

            _isInitialized = false;
            QualitySettings.activeQualityLevelChanged -= OnQualityLevelChanged;
            Time.fixedDeltaTime = _projectFixedDeltaTime;
        }

        private void OnQualityLevelChanged(int previousLevel, int currentLevel) => Apply(currentLevel);

        private void Apply(int level)
        {
            Time.fixedDeltaTime = _config.TryGetPhysicsStepsPerSecond(level, out int stepsPerSecond)
                ? 1f / stepsPerSecond
                : _projectFixedDeltaTime;
        }
    }
}
