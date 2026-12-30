using System;
using UnityEngine;
using Zenject;

namespace Game.Ads
{
    /// <summary>
    /// Installs the ads manager into the context this component belongs to.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Meant for the <c>ProjectContext</c>: the cooldown and the banner request have to outlive scene loads, and every
    /// death reloads the gameplay scene.
    /// </para>
    /// <para>
    /// The only binding a game script can ask for is <see cref="IAdsManagerService"/>; the provider, the storage, the
    /// clock and the settings are internal types of the module. The service is also bound as <c>IInitializable</c>,
    /// <c>ITickable</c> and <c>IDisposable</c>, so the context drives it.
    /// </para>
    /// <para>
    /// The provider is picked in the Inspector: <see cref="ProviderChoice.Base"/> is the <see cref="BaseAdsProvider"/>
    /// stub, <see cref="ProviderChoice.Network"/> a real ad network's prefab (AdMob's lives in an assembly of its own,
    /// which this module cannot name, so any prefab with an <see cref="IAdsProvider"/> on its root is taken). Either one
    /// is created from its prefab on a GameObject of its own under this one. An installer earlier in the
    /// <b>Mono Installers</b> list that has bound an <see cref="IAdsProvider"/> already still wins over the choice.
    /// Storage, clock and pause are bound with <c>IfNotBound</c> the same way.
    /// </para>
    /// <para>
    /// With <see cref="ProviderChoice.Network"/> and an <see cref="IAdsStubSource"/> bound by an earlier installer, the
    /// stub stands in for the network whenever the source says so; this game binds none. Without internet the
    /// <see cref="OfflineAdsProvider"/> takes over: see <see cref="SwitchableAdsProvider"/>.
    /// </para>
    /// </remarks>
    internal sealed class AdsManagerInstaller : MonoInstaller
    {
        /// <summary>Which ad network the manager uses.</summary>
        internal enum ProviderChoice
        {
            /// <summary>The stub: black screens with a timer, nothing loaded from anywhere.</summary>
            Base = 0,

            /// <summary>The real ad network in <c>_networkProviderPrefab</c>.</summary>
            Network = 1,
        }

        [SerializeField]
        [Tooltip("Levels, cooldown, pausing and logging. Without one the defaults are used.")]
        private AdsConfig _config;

        [SerializeField]
        [Tooltip("Which ad network the manager uses. Base: the stub from Base Provider Prefab, black screens with a " +
                 "timer. Network: the real network from Network Provider Prefab, and the Offline Provider Prefab " +
                 "while there is no internet.")]
        private ProviderChoice _provider = ProviderChoice.Base;

        [SerializeField]
        [Tooltip("The stub ad network (Prefabs/BaseAdsProvider), created on a GameObject of its own under this one " +
                 "when Provider is Base.")]
        private BaseAdsProvider _baseProviderPrefab;

        [SerializeField]
        [Tooltip("The real ad network (Prefabs/AdmobAdsProvider): a prefab with an ads provider on its root, created on " +
                 "a GameObject of its own under this one when Provider is Network.")]
        private GameObject _networkProviderPrefab;

        [SerializeField]
        [Tooltip("Stands in for the network while the device has no internet (Prefabs/OfflineAdsProvider): a " +
                 "banner with a countdown, then a 'check your connection' notice; no rewarded ads. Only when Provider " +
                 "is Network.")]
        private OfflineAdsProvider _offlineProviderPrefab;

        [SerializeField]
        [Tooltip("Development builds and the editor only: act as if there were no internet, to see the offline ads. " +
                 "Can be switched while the game runs.")]
        private bool _simulateOffline;

        /// <inheritdoc />
        public override void InstallBindings()
        {
            if (Container.HasBindingId(typeof(IAdsManagerService), null, InjectSources.Local))
            {
                Debug.LogWarning(
                    "[Ads] This context already installs the ads manager, so the installer on '" + name + "' was " +
                    "skipped. Keep exactly one AdsManagerInstaller per context.", this);
                return;
            }

            if (Container.HasBindingId(typeof(IAdsManagerService), null, InjectSources.AnyParent))
            {
                // A second manager would keep its own cooldown and banner, and two networks would fight over the screen.
                Debug.LogWarning(
                    "[Ads] A parent context already provides the ads manager, so the installer on '" + name + "' was " +
                    "skipped and everything here uses the parent's.", this);
                return;
            }

            if (_config == null)
            {
                Debug.LogWarning(
                    "[Ads] No config assigned on '" + name + "', so the defaults are used: banners from level " +
                    AdsSettings.DefaultBannerFromLevel + ", interstitials from level " +
                    AdsSettings.DefaultInterstitialFromLevel + " at most every " +
                    AdsSettings.DefaultInterstitialCooldownSeconds + " s, rewarded ads from level " +
                    AdsSettings.DefaultRewardedFromLevel + ".", this);
            }

            AdsSettings settings = _config != null
                ? _config.BuildSettings(Debug.isDebugBuild)
                : new AdsSettings(logRequests: Debug.isDebugBuild);

            Container.BindInstance(settings).WhenInjectedInto<AdsManagerService>();
            Container.Bind<IAdsStorage>().To<PlayerPrefsAdsStorage>().AsSingle().IfNotBound();
            Container.Bind<IAdsClock>().To<UnityAdsClock>().AsSingle().IfNotBound();
            Container.Bind<IAdsGamePause>().To<UnityAdsGamePause>().AsSingle().IfNotBound();
            BindProvider();

            Container.BindInterfacesTo<AdsManagerService>().AsSingle();
        }

        private void BindProvider()
        {
            if (Container.HasBinding<IAdsProvider>())
            {
                return;
            }

            GameObject prefab = ChooseProviderPrefab();
            if (prefab == null)
            {
                Container.Bind<IAdsProvider>().To<NullAdsProvider>().AsSingle();
                return;
            }

            if (_provider == ProviderChoice.Network)
            {
                // The offline stand-in always applies; the stub only when a source asks for it and there is a prefab.
                GameObject stubPrefab = _baseProviderPrefab != null ? _baseProviderPrefab.gameObject : null;
                if (stubPrefab == null && Container.HasBinding<IAdsStubSource>())
                {
                    Debug.LogWarning(
                        "[Ads] No Base Provider Prefab assigned on '" + name + "', so the stub cannot stand in for the " +
                        "network when the game asks for it.", this);
                }

                GameObject offlinePrefab = _offlineProviderPrefab != null ? _offlineProviderPrefab.gameObject : null;
                if (offlinePrefab == null)
                {
                    Debug.LogWarning(
                        "[Ads] No Offline Provider Prefab assigned on '" + name + "', so without internet the network " +
                        "is asked for ads all the same. Assign Prefabs/OfflineAdsProvider.", this);
                }

                Container.BindInterfacesTo<SwitchableAdsProvider>()
                    .FromMethod(context => new SwitchableAdsProvider(
                        stubPrefab != null && context.Container.HasBinding<IAdsStubSource>()
                            ? context.Container.Resolve<IAdsStubSource>()
                            : new NoStubSource(),
                        () => CreateProvider(stubPrefab),
                        () => CreateProvider(prefab),
                        offlinePrefab != null ? (Func<IAdsProvider>)(() => CreateProvider(offlinePrefab)) : null,
                        IsOffline))
                    .AsSingle();
                return;
            }

            Container.Bind<IAdsProvider>()
                .FromComponentInNewPrefab(prefab)
                .WithGameObjectName(prefab.name)
                .UnderTransform(transform)
                .AsSingle();
        }

        private bool IsOffline()
        {
            if (_simulateOffline && Debug.isDebugBuild)
            {
                return true;
            }

            return Application.internetReachability == NetworkReachability.NotReachable;
        }

        /// <summary>No stub is ever wanted: the stand-in used when the game binds no <see cref="IAdsStubSource"/>.</summary>
        private sealed class NoStubSource : IAdsStubSource
        {
            public bool UseStub
            {
                get { return false; }
            }

            public event Action Changed
            {
                add { }
                remove { }
            }
        }

        private IAdsProvider CreateProvider(GameObject prefab)
        {
            return (IAdsProvider)Container.InstantiatePrefabForComponent(
                typeof(IAdsProvider),
                prefab,
                new object[0],
                new GameObjectCreationParameters { Name = prefab.name, ParentTransform = transform });
        }

        private GameObject ChooseProviderPrefab()
        {
            if (_provider != ProviderChoice.Network)
            {
                if (_baseProviderPrefab == null)
                {
                    Debug.LogError(
                        "[Ads] No provider prefab assigned on '" + name + "' for Base, and no other provider bound, so " +
                        "no ad will ever be shown. Assign Prefabs/BaseAdsProvider to Base Provider Prefab.", this);
                    return null;
                }

                return _baseProviderPrefab.gameObject;
            }

            // No quiet fall back to the stub: a release build would show players black screens instead of ads.
            if (_networkProviderPrefab == null)
            {
                Debug.LogError(
                    "[Ads] No provider prefab assigned on '" + name + "' for Network, and no other provider bound, so " +
                    "no ad will ever be shown. Assign the network's prefab to Network Provider Prefab, or switch " +
                    "Provider to Base.", this);
                return null;
            }

            if (!IsProvider(_networkProviderPrefab))
            {
                Debug.LogError(
                    "[Ads] '" + _networkProviderPrefab.name + "', the Network Provider Prefab on '" + name + "', has " +
                    "no ads provider on its root, so no ad will ever be shown. Assign the network's prefab " +
                    "(Prefabs/AdmobAdsProvider), or switch Provider to Base.", this);
                return null;
            }

            return _networkProviderPrefab;
        }

        private void OnValidate()
        {
            // The field takes any GameObject: the network's type is in an assembly this module cannot reference.
            if (_networkProviderPrefab != null && !IsProvider(_networkProviderPrefab))
            {
                Debug.LogWarning(
                    "[Ads] '" + _networkProviderPrefab.name + "' has no ads provider on its root, so it cannot be the " +
                    "Network Provider Prefab on '" + name + "'.", this);
            }
        }

        private static bool IsProvider(GameObject prefab)
        {
            return prefab.GetComponent<IAdsProvider>() != null;
        }
    }
}
