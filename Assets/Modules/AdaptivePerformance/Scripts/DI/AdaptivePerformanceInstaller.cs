using UnityEngine;
using Zenject;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Creates the calibration service in the context it is installed into.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Meant for the <c>ProjectContext</c>: the service is created on a new GameObject under it, survives every scene
    /// change and runs once per launch, starting from the <c>Start</c> after it is created.
    /// </para>
    /// <para>
    /// It picks up an <see cref="IQualityLevelSwitcher"/> if the container has one — <c>BootInstaller</c> binds the
    /// one that goes through <c>SettingsManager</c> — and otherwise changes <c>QualitySettings</c> directly.
    /// </para>
    /// </remarks>
    public sealed class AdaptivePerformanceInstaller : MonoInstaller
    {
        [SerializeField]
        [Tooltip("Thresholds and timing of the calibration. Without one it runs on the defaults.")]
        private AdaptivePerformanceConfig _config;

        public override void InstallBindings()
        {
            if (_config == null)
            {
                Debug.LogWarning($"[AdaptivePerformance] No config assigned on \"{name}\", the calibration will run " +
                                 "on default thresholds.", this);
            }
            else
            {
                Container.BindInstance(_config).WhenInjectedInto<AdaptivePerformanceService>();
            }

            Container.BindInterfacesAndSelfTo<AdaptivePerformanceService>()
                .FromNewComponentOnNewGameObject()
                .WithGameObjectName("AdaptivePerformance")
                .AsSingle()
                .NonLazy();
        }
    }
}
