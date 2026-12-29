using NUnit.Framework;

namespace Game.Ads.Tests
{
    /// <summary>
    /// The loading ad as the game starts: its level, the ad block, the wait for the network and the cooldown it starts.
    /// </summary>
    [TestFixture]
    internal sealed class LoadingAdTests : AdsServiceFixture
    {
        [Test]
        public void ALoadingAdReadyAtOnceIsShownAndReportedWhenItCloses()
        {
            AdsManagerService ads = Create();
            ads.ShowLoadingAd(Record);

            Assert.That(Provider.LoadingAdShows, Is.EqualTo(1));
            Assert.That(ads.IsShowingFullscreenAd, Is.True);

            Provider.Close(AdStatus.Cancelled);

            Assert.That(Last.Type, Is.EqualTo(AdType.LoadingAd));
            Assert.That(Last.Status, Is.EqualTo(AdStatus.Completed), "closed early, it has still been seen");
            Assert.That(Last.Placement, Is.EqualTo("loading_ad"));
        }

        [Test]
        public void BelowItsLevelTheLoadingAdIsHeldBackAtOnce()
        {
            Levels.Level = 5;
            AdsManagerService ads = Create(new AdsSettings(logRequests: false, loadingAdFromLevel: 6));
            Provider.LoadingAdReady = false;
            ads.ShowLoadingAd(Record);

            Assert.That(Results.Count, Is.EqualTo(1), "no wait for the network below the level");
            Assert.That(Last.Status, Is.EqualTo(AdStatus.LevelLocked));
            Assert.That(Provider.LoadingAdShows, Is.EqualTo(0));
        }

        [Test]
        public void AtItsLevelTheLoadingAdIsShown()
        {
            Levels.Level = 6;
            AdsManagerService ads = Create(new AdsSettings(logRequests: false, loadingAdFromLevel: 6));
            ads.ShowLoadingAd(Record);

            Assert.That(Provider.LoadingAdShows, Is.EqualTo(1));
        }

        [Test]
        public void AnAdBlockHoldsTheLoadingAdBack()
        {
            AdsManagerService ads = Create();
            ads.AddPermanentAdBlock();
            ads.ShowLoadingAd(Record);

            Assert.That(Last.Status, Is.EqualTo(AdStatus.AdBlock));
            Assert.That(Provider.LoadingAdShows, Is.EqualTo(0));
        }

        [Test]
        public void TheLoadingAdWaitsForTheNetworkAndIsShownOnceItIsReady()
        {
            AdsManagerService ads = Create(new AdsSettings(logRequests: false, loadingAdMaxWaitSeconds: 5));
            Provider.LoadingAdReady = false;
            ads.ShowLoadingAd(Record);

            Assert.That(Results, Is.Empty, "waiting for the network");
            TickAfter(ads, 2);
            Assert.That(Results, Is.Empty);

            Provider.LoadingAdReady = true;
            TickAfter(ads, 0.5);

            Assert.That(Provider.LoadingAdShows, Is.EqualTo(1));
            Provider.Close(AdStatus.Completed);
            Assert.That(Last.Status, Is.EqualTo(AdStatus.Completed));
        }

        [Test]
        public void TheLoadingAdGivesUpWhenTheNetworkHasNoneInTime()
        {
            AdsManagerService ads = Create(new AdsSettings(logRequests: false, loadingAdMaxWaitSeconds: 5));
            Provider.LoadingAdReady = false;
            ads.ShowLoadingAd(Record);

            TickAfter(ads, 4.9);
            Assert.That(Results, Is.Empty);

            TickAfter(ads, 0.2);
            Assert.That(Results.Count, Is.EqualTo(1));
            Assert.That(Last.Status, Is.EqualTo(AdStatus.NotReady));
            Assert.That(Provider.LoadingAdShows, Is.EqualTo(0));
        }

        [Test]
        public void WithoutAWaitTheLoadingAdIsNotReadyAtOnce()
        {
            AdsManagerService ads = Create(new AdsSettings(logRequests: false, loadingAdMaxWaitSeconds: 0));
            Provider.LoadingAdReady = false;
            ads.ShowLoadingAd(Record);

            Assert.That(Last.Status, Is.EqualTo(AdStatus.NotReady));
        }

        [Test]
        public void ANetworkWithoutLoadingAdsIsNotWaitedFor()
        {
            AdsManagerService ads = Create(new AdsSettings(logRequests: false, loadingAdMaxWaitSeconds: 5));
            Provider.HasLoadingAds = false;
            Provider.LoadingAdReady = false;
            ads.ShowLoadingAd(Record);

            Assert.That(Results.Count, Is.EqualTo(1));
            Assert.That(Last.Status, Is.EqualTo(AdStatus.NotReady));
            Assert.That(Provider.LoadingAdShows, Is.EqualTo(0));
        }

        [Test]
        public void AWaitingLoadingAdIsDroppedWhenTheManagerIsDisposed()
        {
            AdsManagerService ads = Create();
            Provider.LoadingAdReady = false;
            ads.ShowLoadingAd(Record);
            ads.Dispose();

            Provider.LoadingAdReady = true;
            TickAfter(ads, 10);

            Assert.That(Results, Is.Empty);
            Assert.That(Provider.LoadingAdShows, Is.EqualTo(0));
        }

        [Test]
        public void TheLoadingAdStartsTheInterstitialCooldown()
        {
            AdsManagerService ads = Create();
            ads.ShowLoadingAd(Record);
            Provider.Close(AdStatus.Completed);

            ads.ShowInterstitial(Record);

            Assert.That(Last.Status, Is.EqualTo(AdStatus.Cooldown));
        }
    }
}
