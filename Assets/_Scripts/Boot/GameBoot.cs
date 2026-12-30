using Cysharp.Threading.Tasks;
using Game.Ads;
using Game.Cheating;
using Game.Events;
using Game.Gameplay.Events;
using Game.Privacy;
using UnityEngine;
using Zenject;

public class GameBoot : MonoBehaviour
{
    [Inject] private SceneLoader _sceneLoader;
    [Inject] private IGlobalGameEvents _events;
    [Inject] private ICheatingService _cheating;
    [Inject] private IPrivacyService _privacy;
    [Inject] private BootStrapRunner _bootStrap;
    [Inject] private IAdsManagerService _ads;
    [Inject] private AdaptivePerformanceTestState _testState;

    /// <summary>
    /// Every service that reads a save starts here, in order (<see cref="IBootStrapService"/>). In Awake, before the services
    /// of the project context start (its kernel runs at -9998, in Start), so they find their data loaded, as in a scene
    /// played without Boot.
    /// </summary>
    /// <remarks>
    /// A step the saves have to wait for (a platform SDK that starts asynchronously) moves this call into
    /// <see cref="RunBoot"/>, after that step.
    /// </remarks>
    private void Awake()
    {
        _bootStrap.Run();
    }

    private void Start()
    {
        Initialize();
    }
    public void Initialize()
    {
        // The service itself is installed by the ProjectContext; this is where boot confirms it is up.
        _events.Publish(new GameBooted());

        InitProjectAdjustments();
        InitCheating();
        RunBoot().Forget();
    }

    private void InitProjectAdjustments()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
    }

    // The service is created with the ProjectContext and reads the admin switch and the device's access there; boot
    // makes sure it is up before the menu, where the switch lives.
    private void InitCheating()
    {
        Debug.Log($"[Boot] Admin mode: {(_cheating.IsAdminEnabled ? "on" : "off")} " +
                  $"({(_cheating.IsAdminAvailable ? _cheating.Access.ToString() : "not available")}).");
    }
    async UniTask RunBoot()
    {
        //await config.InternalLoad();
        //await save.InternalLoad();

        // Before anything is collected: the consent platform shows its form where the law requires one (the EEA, the
        // UK, Switzerland) and nothing anywhere else. Ads and analytics wait for its answer.
        await GatherConsent();

        _events.Publish(new GameLaunched());

        // After the consent: the ad network starts only once the player's privacy choices allow it.
        await ShowLoadingAd();

        // The test picks the quality level the game is played on and loads the menu itself when it is done.
        _sceneLoader.LoadScene(_testState.TryStartOnLaunch()
            ? SceneLoader.SceneType.AdaptivePerformanceTestScene
            : SceneLoader.SceneType.MenuScene);
    }

    /// <summary>
    /// Answered when the consent platform is done, has failed or has timed out — boot never hangs on it. The timeout
    /// waits while the player reads the form.
    /// </summary>
    private UniTask GatherConsent()
    {
        var completion = new UniTaskCompletionSource();
        _privacy.GatherConsent(() => completion.TrySetResult());
        return completion.Task;
    }

    /// <summary>
    /// The loading ad (an app open ad), from the mission in AdsConfig (Loading Ad From Level) on. Answered at once below that
    /// mission, with an ad block or without an ad unit; otherwise when the ad closes, or after Loading Ad Max Wait seconds
    /// when the network has none loaded by then: the game goes on either way.
    /// </summary>
    private UniTask ShowLoadingAd()
    {
        var completion = new UniTaskCompletionSource();
        _ads.ShowLoadingAd(_ => completion.TrySetResult());
        return completion.Task;
    }

}