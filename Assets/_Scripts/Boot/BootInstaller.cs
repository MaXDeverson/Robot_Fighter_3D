using Game.AdaptivePerformance;
using Game.Ads;
using Game.Analytics;
using Game.RateUs;
using Game.SaveSystem;
using UnityEngine;
using Zenject;

public class BootInstaller : MonoInstaller
{
    [Tooltip("The physics rate per quality level comes from here; the test scene has its own reference for the rest.")]
    [SerializeField] private AdaptivePerformanceConfig _adaptivePerformance;
    [SerializeField] private RateUsManager _rateUsManager;

    private SceneLoader _sceneLoader;
    private SaveManager _saveManager;

    private bool _isLogMode = false;

    public override void InstallBindings()
    {
        Log("Install bindings start");

        _sceneLoader = new SceneLoader();
        _saveManager = GameSaves.Create();
        var legacySaves = new LegacySaves();
        var progress = new PlayerProgress(_saveManager, legacySaves);
        // PlayerData is reached without injection, by objects spawned in the middle of a fight too.
        PlayerData.UseProgress(progress);

        Container.Bind<SceneLoader>().FromInstance(_sceneLoader).AsSingle().NonLazy();
        Container.Bind<SaveManager>().FromInstance(_saveManager).AsSingle();
        // What the versions before kept in PlayerPrefs: read once, where there is no save file yet.
        Container.Bind<LegacySaves>().FromInstance(legacySaves).AsSingle();
        // The services that read their saves at boot (IBootStrapService), started by GameBoot in this order. A scene played
        // in the editor without Boot gets them as soon as the project context is built.
        Container.BindInterfacesAndSelfTo<BootStrapRunner>().AsSingle().NonLazy();
        Container.BindBootStrapOrder<SettingsManager>(10);
        Container.BindBootStrapOrder<PlayerProgress>(20);

        Container.BindInterfacesAndSelfTo<SettingsManager>().AsSingle().NonLazy();
        Container.BindInterfacesAndSelfTo<PlayerProgress>().FromInstance(progress).AsSingle().NonLazy();
        Container.Bind<AdaptivePerformanceTestState>().AsSingle();
        // The modules keep their own flags in the save files too, instead of their default PlayerPrefs. Rebind: right
        // whichever installer of the project context runs first.
        Container.BindInstance(new ModuleSaves(_saveManager, legacySaves)).AsSingle();
        Container.Rebind<IAdsStorage>().To<SavedAdsStorage>().AsSingle();
        Container.Rebind<IAnalyticsStorage>().To<SavedAnalyticsStorage>().AsSingle();
        Container.Bind<IRateUsStorage>().To<SavedRateUsStorage>().AsSingle();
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
        // Asks for a Google Play rating (RateUsModule) after a won mission, from the one set in the RateUsConfig on. Here, so
        // its window outlives scene loads. The module has no DI, so the level and the storage are handed to it as it is created.
        Container.Bind<IRateUsLevelSource>().To<MissionRateUsLevelSource>().AsSingle();
        Container.Bind<IRateUsService>()
            .To<RateUsManager>()
            .FromComponentInNewPrefab(_rateUsManager)
            .WithGameObjectName("RateUsManager")
            .UnderTransform(transform)
            .AsSingle()
            .OnInstantiated<RateUsManager>((context, manager) =>
            {
                manager.SetLevelSource(context.Container.Resolve<IRateUsLevelSource>());
                manager.SetStorage(context.Container.Resolve<IRateUsStorage>());
            })
            .NonLazy();
        Container.BindInterfacesTo<RateUsAnalyticsReporter>().AsSingle();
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
