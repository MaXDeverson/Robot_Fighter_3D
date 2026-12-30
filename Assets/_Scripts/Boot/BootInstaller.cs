using Game.AdaptivePerformance;
using Game.Ads;
using UnityEngine;
using Zenject;

public class BootInstaller : MonoInstaller
{
    [Tooltip("The physics rate per quality level comes from here; the test scene has its own reference for the rest.")]
    [SerializeField] private AdaptivePerformanceConfig _adaptivePerformance;

    private SceneLoader _sceneLoader;

    private bool _isLogMode = false;

    public override void InstallBindings()
    {
        Log("Install bindings start");

        _sceneLoader = new SceneLoader();

        Container.Bind<SceneLoader>().FromInstance(_sceneLoader).AsSingle().NonLazy();
        // The services that read their saves at boot (IBootStrapService), started by GameBoot in this order. A scene played
        // in the editor without Boot gets them as soon as the project context is built.
        Container.BindInterfacesAndSelfTo<BootStrapRunner>().AsSingle().NonLazy();
        Container.BindBootStrapOrder<SettingsManager>(10);

        Container.BindInterfacesAndSelfTo<SettingsManager>().AsSingle().NonLazy();
        // The adaptive performance calibration changes quality through the settings, so its downgrades are saved and shown
        // in the settings window like a change made there.
        Container.Bind<IQualityLevelSwitcher>().To<SettingsQualityLevelSwitcher>().AsSingle();
        // The physics steps per second of every quality level, kept up in every scene.
        Container.BindInterfacesTo<PhysicsRateApplier>().AsSingle().WithArguments(_adaptivePerformance);
        Container.BindInterfacesTo<AdsGameBridge>().AsSingle();
        // The store connects at launch and gives back what the player owns, whatever scene comes next.
        Container.BindInterfacesAndSelfTo<Purchaser>().AsSingle().NonLazy();
        // The ad network starts only once the player's privacy choices allow ads (PrivacyModule).
        Container.Bind<IAdsConsentSource>().To<PrivacyAdsConsentSource>().AsSingle();
        // The levels in the AdsConfig are the missions of the game.
        Container.Bind<IAdsLevelSource>().To<GameAdsLevelSource>().AsSingle();
        // Analytics collect nothing before the consent platform has answered, and nothing where the player refused.
        // Before the analytics sinks attach (-100): the answer saved by the analytics module from the last launch must
        // not start GameAnalytics when the consent platform no longer agrees with it.
        Container.BindInterfacesTo<PrivacyAnalyticsConsent>().AsSingle();
        Container.BindInitializableExecutionOrder<PrivacyAnalyticsConsent>(-200);

        Log("Install bindings completed");
    }

    private void Log(string message)
    {
        if(_isLogMode) Debug.Log("[BootInstaller] " + message);
    }
}
