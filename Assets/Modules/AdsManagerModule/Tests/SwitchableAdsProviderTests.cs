using NUnit.Framework;

namespace Game.Ads.Tests
{
    /// <summary>The stub standing in for the network while the game runs.</summary>
    [TestFixture]
    internal sealed class SwitchableAdsProviderTests
    {
        private FakeStubSource _source;
        private FakeAdsProvider _stub;
        private FakeAdsProvider _network;
        private int _stubsCreated;
        private int _networksCreated;

        [SetUp]
        public void CreateDoubles()
        {
            _source = new FakeStubSource();
            _stub = new FakeAdsProvider { Network = "stub" };
            _network = new FakeAdsProvider { Network = "admob" };
            _stubsCreated = 0;
            _networksCreated = 0;
            _offlineNow = true;
        }

        [Test]
        public void OnlyTheProviderInUseIsCreated()
        {
            _source.Set(true);
            SwitchableAdsProvider provider = Create();

            Assert.That(provider.Network, Is.EqualTo("stub"));
            Assert.That(_stubsCreated, Is.EqualTo(1));
            Assert.That(_networksCreated, Is.EqualTo(0));
        }

        [Test]
        public void NothingStartsBeforeTheManagerAsks()
        {
            SwitchableAdsProvider provider = Create();
            _source.Set(true);

            Assert.That(_stub.InitializeCalls, Is.EqualTo(0));
            Assert.That(_network.InitializeCalls, Is.EqualTo(0));

            provider.Initialize();

            Assert.That(_stub.InitializeCalls, Is.EqualTo(1));
            Assert.That(_network.InitializeCalls, Is.EqualTo(0), "the ad SDK stays off");
        }

        [Test]
        public void ASwitchStartsTheNewProviderOnceAndKeepsTheOldOne()
        {
            SwitchableAdsProvider provider = Create();
            provider.Initialize();

            _source.Set(true);
            _source.Set(false);
            _source.Set(true);

            Assert.That(_network.InitializeCalls, Is.EqualTo(1));
            Assert.That(_stub.InitializeCalls, Is.EqualTo(1));
            Assert.That(_stubsCreated, Is.EqualTo(1));
            Assert.That(_networksCreated, Is.EqualTo(1));
        }

        [Test]
        public void TheBannerMovesAcross()
        {
            SwitchableAdsProvider provider = Create();
            provider.Initialize();
            provider.ShowBanner();

            _source.Set(true);

            Assert.That(_network.BannerOnScreen, Is.False);
            Assert.That(_stub.BannerOnScreen, Is.True);

            provider.HideBanner();
            _source.Set(false);

            Assert.That(_stub.BannerOnScreen, Is.False);
            Assert.That(_network.BannerOnScreen, Is.False, "a hidden banner stays hidden");
        }

        [Test]
        public void TheNextAdComesFromTheNewProviderAndTheOneOnScreenStillAnswers()
        {
            SwitchableAdsProvider provider = Create();
            provider.Initialize();

            AdStatus? answer = null;
            provider.ShowRewarded(status => answer = status);
            _source.Set(true);
            _network.Close(AdStatus.Completed);

            Assert.That(answer, Is.EqualTo(AdStatus.Completed));

            provider.ShowInterstitial(status => { });

            Assert.That(_stub.InterstitialShows, Is.EqualTo(1));
            Assert.That(_network.InterstitialShows, Is.EqualTo(0));
        }

        [Test]
        public void TheManagerReportsTheProviderInUse()
        {
            SwitchableAdsProvider provider = Create();
            _stub.AnswerAtOnce = AdStatus.Completed;
            AdsManagerService ads = new AdsManagerService(
                provider,
                new AdsSettings(logRequests: false),
                new MemoryAdsStorage(),
                new FakeAdsClock(),
                new FakeGamePause(),
                null);
            ads.Initialize();

            _source.Set(true);
            AdResult? result = null;
            ads.ShowRewarded(answer => result = answer);

            Assert.That(result.HasValue, Is.True);
            Assert.That(result.Value.Network, Is.EqualTo("stub"));
        }

        [Test]
        public void DisposeLetsGoOfTheSource()
        {
            SwitchableAdsProvider provider = Create();
            Assert.That(_source.Subscribers, Is.EqualTo(1));

            provider.Dispose();

            Assert.That(_source.Subscribers, Is.EqualTo(0));
        }

        [Test]
        public void WithoutInternetTheOfflineProviderTakesOverFromBoth()
        {
            _source.Set(true);
            SwitchableAdsProvider provider = CreateWithOffline();
            provider.Initialize();

            Assert.That(provider.Network, Is.EqualTo("offline"));
            Assert.That(_stubsCreated, Is.EqualTo(0), "offline wins over the stub");
            Assert.That(_networksCreated, Is.EqualTo(0));
            Assert.That(_offline.InitializeCalls, Is.EqualTo(1));
        }

        [Test]
        public void TheConnectionComingBackMovesTheBannerToTheNetworkAndLosingItMovesItBack()
        {
            _offlineNow = false;
            SwitchableAdsProvider provider = CreateWithOffline();
            provider.Initialize();
            provider.ShowBanner();
            Assert.That(_offlinesCreated, Is.EqualTo(0), "not created while online");

            _offlineNow = true;
            provider.CheckConnection();

            Assert.That(provider.Network, Is.EqualTo("offline"));
            Assert.That(_network.BannerOnScreen, Is.False);
            Assert.That(_offline.BannerOnScreen, Is.True);

            _offlineNow = false;
            provider.CheckConnection();

            Assert.That(provider.Network, Is.EqualTo("admob"));
            Assert.That(_offline.BannerOnScreen, Is.False);
            Assert.That(_network.BannerOnScreen, Is.True);
            Assert.That(_offlinesCreated, Is.EqualTo(1));
            Assert.That(_offline.InitializeCalls, Is.EqualTo(1));
        }

        [Test]
        public void BackOnlineTheSourceDecidesAgain()
        {
            _source.Set(true);
            SwitchableAdsProvider provider = CreateWithOffline();
            provider.Initialize();

            _offlineNow = false;
            provider.CheckConnection();

            Assert.That(provider.Network, Is.EqualTo("stub"));
        }

        [Test]
        public void OfflineAdsNeedNoConsentButTheNetworkStillWaitsForIt()
        {
            SwitchableAdsProvider provider = CreateWithOffline();
            _offline.WorksWithoutConsent = true;
            FakeConsentSource consent = new FakeConsentSource();
            AdsManagerService ads = new AdsManagerService(
                provider,
                new AdsSettings(logRequests: false),
                new MemoryAdsStorage(),
                new FakeAdsClock(),
                new FakeGamePause(),
                null,
                consent);
            ads.Initialize();
            ads.ShowBanner();

            Assert.That(_offline.BannerOnScreen, Is.True, "UMP never answers offline on a fresh install");
            Assert.That(_offline.InitializeCalls, Is.EqualTo(0));

            _offlineNow = false;
            provider.CheckConnection();

            Assert.That(_network.InitializeCalls, Is.EqualTo(0), "no consent yet");
            Assert.That(_network.BannerOnScreen, Is.False);
        }

        private FakeAdsProvider _offline;
        private int _offlinesCreated;
        private bool _offlineNow;

        private SwitchableAdsProvider CreateWithOffline()
        {
            _offline = new FakeAdsProvider { Network = "offline" };
            _offlinesCreated = 0;
            return new SwitchableAdsProvider(
                _source,
                () =>
                {
                    _stubsCreated++;
                    return _stub;
                },
                () =>
                {
                    _networksCreated++;
                    return _network;
                },
                () =>
                {
                    _offlinesCreated++;
                    return _offline;
                },
                () => _offlineNow);
        }

        private SwitchableAdsProvider Create()
        {
            return new SwitchableAdsProvider(
                _source,
                () =>
                {
                    _stubsCreated++;
                    return _stub;
                },
                () =>
                {
                    _networksCreated++;
                    return _network;
                });
        }
    }
}
