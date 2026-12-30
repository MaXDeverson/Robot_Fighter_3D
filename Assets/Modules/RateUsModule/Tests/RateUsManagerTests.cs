using NUnit.Framework;
using UnityEngine;

namespace Game.RateUs.Tests
{
    public sealed class RateUsManagerTests
    {
        private RateUsConfig _config;
        private FakeMarketReview _review;
        private FakeRateUsStorage _storage;
        private FakeRateUsNetwork _network;
        private FakeRateUsView _view;
        private FakeRateUsLevelSource _level;
        private GameObject _gameObject;
        private RateUsManager _manager;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<RateUsConfig>();
            _config.Configure(180f);
            _review = new FakeMarketReview();
            _storage = new FakeRateUsStorage();
            _network = new FakeRateUsNetwork();
            _view = new FakeRateUsView();
            _level = new FakeRateUsLevelSource();
            _manager = CreateManager();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void Config_DefaultsToThreeMinutes()
        {
            var config = ScriptableObject.CreateInstance<RateUsConfig>();

            Assert.AreEqual(180f, config.ShowAfterSeconds);

            Object.DestroyImmediate(config);
        }

        [Test]
        public void Config_ShowsTheGamesWindowFirstByDefault()
        {
            var config = ScriptableObject.CreateInstance<RateUsConfig>();

            Assert.IsTrue(config.ShowRateUsUIOffer);

            Object.DestroyImmediate(config);
        }

        [Test]
        public void Config_AsksAfterPlayTimeFromLevelThreeByDefault()
        {
            var config = ScriptableObject.CreateInstance<RateUsConfig>();

            Assert.AreEqual(RateUsShowMode.AfterPlayTime, config.ShowMode);
            Assert.AreEqual(3, config.ShowFromLevel);

            Object.DestroyImmediate(config);
        }

        [Test]
        public void Tick_BeforeTheTime_ShowsNothing()
        {
            _manager.Tick(100f);
            _manager.Tick(79.9f);

            Assert.AreEqual(0, _review.PrepareCalls);
            Assert.AreEqual(0, _view.OpenCalls);
            Assert.IsFalse(_manager.IsOpen);
        }

        [Test]
        public void Tick_OnceTheTimeIsPlayed_PreparesTheStoreAndOpensTheWindow()
        {
            _manager.Tick(100f);
            _manager.Tick(80f);

            Assert.AreEqual(1, _review.PrepareCalls);
            Assert.AreEqual(1, _view.OpenCalls);
            Assert.IsTrue(_manager.IsOpen);
        }

        [Test]
        public void Tick_Offline_ShowsNothingAndDoesNotAskTheStore()
        {
            _network.IsOnline = false;

            _manager.Tick(200f);
            _manager.Tick(200f);

            Assert.AreEqual(0, _review.PrepareCalls);
            Assert.AreEqual(0, _view.OpenCalls);
        }

        [Test]
        public void Tick_Offline_ShowsOnceTheConnectionIsBack()
        {
            _network.IsOnline = false;
            _manager.Tick(200f);

            _network.IsOnline = true;
            _manager.Tick(1f);

            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void Tick_Offline_AsksAboutTheConnectionOnceASecond()
        {
            _network.IsOnline = false;
            _manager.Tick(200f);

            _network.IsOnline = true;
            _manager.Tick(0.5f);

            Assert.AreEqual(0, _view.OpenCalls);

            _manager.Tick(0.5f);

            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void Tick_WhileTheStoreGetsReady_WaitsForIt()
        {
            _review.PrepareResult = null;

            _manager.Tick(200f);
            _manager.Tick(1f);

            Assert.AreEqual(1, _review.PrepareCalls);
            Assert.AreEqual(0, _view.OpenCalls);

            _review.AnswerPrepare(true);

            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void Tick_WhereTheStoreCannotShowItsWindow_ShowsNothingAndDoesNotAskAgainThisLaunch()
        {
            _review.PrepareResult = false;

            _manager.Tick(200f);
            _manager.Tick(200f);

            Assert.AreEqual(1, _review.PrepareCalls);
            Assert.AreEqual(0, _view.OpenCalls);
        }

        [Test]
        public void Rate_Online_ClosesLaunchesAndRemembers()
        {
            _manager.Tick(200f);

            _view.PressRate();

            Assert.IsTrue(_storage.HasRated);
            Assert.IsTrue(_manager.HasRated);
            Assert.AreEqual(1, _view.CloseCalls);
            Assert.AreEqual(1, _review.LaunchCalls);
            Assert.IsFalse(_manager.IsOpen);
        }

        [Test]
        public void Rate_Online_RaisesRatePressedOnceAfterClosingAndLaunching()
        {
            var pressed = new System.Collections.Generic.List<bool>();
            _manager.RatePressed += isOnline =>
            {
                Assert.AreEqual(1, _view.CloseCalls);
                Assert.AreEqual(1, _review.LaunchCalls);
                pressed.Add(isOnline);
            };
            _manager.Tick(200f);

            _view.PressRate();

            CollectionAssert.AreEqual(new[] { true }, pressed);
        }

        [Test]
        public void Rate_Offline_RaisesRatePressedAsOffline()
        {
            var pressed = new System.Collections.Generic.List<bool>();
            _manager.RatePressed += pressed.Add;
            _manager.Tick(200f);
            _network.IsOnline = false;

            _view.PressRate();

            CollectionAssert.AreEqual(new[] { false }, pressed);
        }

        [Test]
        public void NotNow_DoesNotRaiseRatePressed()
        {
            int pressed = 0;
            _manager.RatePressed += _ => pressed++;
            _manager.Tick(200f);

            _view.PressNotNow();

            Assert.AreEqual(0, pressed);
        }

        [Test]
        public void Rate_Offline_ClosesWithoutLaunchingOrRemembering()
        {
            _manager.Tick(200f);
            _network.IsOnline = false;

            _view.PressRate();

            Assert.IsFalse(_storage.HasRated);
            Assert.AreEqual(1, _view.CloseCalls);
            Assert.AreEqual(0, _review.LaunchCalls);
        }

        [Test]
        public void Rate_RemembersOnlyOnceTheStoresWindowHasOpened()
        {
            _review.LaunchResult = null;
            _manager.Tick(200f);

            _view.PressRate();

            Assert.IsFalse(_storage.HasRated);
            Assert.IsTrue(_manager.IsOpen);

            _review.AnswerLaunch(true);

            Assert.IsTrue(_storage.HasRated);
            Assert.IsFalse(_manager.IsOpen);
        }

        [Test]
        public void Rate_WhenTheStoresWindowFailsToOpen_DoesNotRemember()
        {
            int rated = 0;
            _manager.Rated += _ => rated++;
            _review.LaunchResult = false;
            _manager.Tick(200f);

            _view.PressRate();

            Assert.IsFalse(_storage.HasRated);
            Assert.AreEqual(0, rated);
        }

        [Test]
        public void Rate_Online_RaisesRatedOnceAsAfterRatePress()
        {
            var rated = new System.Collections.Generic.List<bool>();
            _manager.Rated += rated.Add;
            _manager.Tick(200f);

            _view.PressRate();

            CollectionAssert.AreEqual(new[] { true }, rated);
        }

        [Test]
        public void Rate_Offline_DoesNotRaiseRated()
        {
            int rated = 0;
            _manager.Rated += _ => rated++;
            _manager.Tick(200f);
            _network.IsOnline = false;

            _view.PressRate();

            Assert.AreEqual(0, rated);
        }

        [Test]
        public void WindowShown_RaisedOnceWhenTheGamesWindowOpens()
        {
            int shown = 0;
            _manager.WindowShown += () =>
            {
                Assert.AreEqual(1, _view.OpenCalls);
                shown++;
            };

            _manager.Tick(200f);

            Assert.AreEqual(1, shown);
        }

        [Test]
        public void WindowShown_NotRaisedAgainByTheStoresWindowBehindRate()
        {
            int shown = 0;
            _manager.WindowShown += () => shown++;
            _manager.Tick(200f);

            _view.PressRate();

            Assert.AreEqual(1, shown);
            Assert.AreEqual(1, _review.LaunchCalls);
        }

        [Test]
        public void WindowShown_WhereTheStoreCannotShowItsWindow_NotRaised()
        {
            int shown = 0;
            _manager.WindowShown += () => shown++;
            _review.PrepareResult = false;

            _manager.Tick(200f);

            Assert.AreEqual(0, shown);
        }

        [Test]
        public void WithoutTheOffer_WindowShown_RaisedOnceTheStoresWindowOpenedBeforeRated()
        {
            var raised = new System.Collections.Generic.List<string>();
            _manager.WindowShown += () => raised.Add("shown");
            _manager.Rated += _ => raised.Add("rated");
            _config.Configure(180f, showRateUsUIOffer: false);
            _review.LaunchResult = null;

            _manager.Tick(200f);

            Assert.AreEqual(0, raised.Count);

            _review.AnswerLaunch(true);

            CollectionAssert.AreEqual(new[] { "shown", "rated" }, raised);
        }

        [Test]
        public void WithoutTheOffer_WhenTheStoresWindowFailsToOpen_WindowShownNotRaised()
        {
            int shown = 0;
            _manager.WindowShown += () => shown++;
            _config.Configure(180f, showRateUsUIOffer: false);
            _review.LaunchResult = false;

            _manager.Tick(200f);

            Assert.AreEqual(0, shown);
        }

        [Test]
        public void WithoutTheOffer_OfflineOnceReady_WindowShownNotRaised()
        {
            int shown = 0;
            _manager.WindowShown += () => shown++;
            _config.Configure(180f, showRateUsUIOffer: false);
            _review.PrepareResult = null;
            _manager.Tick(200f);

            _network.IsOnline = false;
            _review.AnswerPrepare(true);

            Assert.AreEqual(0, shown);
        }

        [Test]
        public void WithoutTheOffer_OpensTheStoresWindowAtOnceAndRemembers()
        {
            _config.Configure(180f, showRateUsUIOffer: false);

            _manager.Tick(200f);

            Assert.AreEqual(0, _view.OpenCalls);
            Assert.AreEqual(1, _review.PrepareCalls);
            Assert.AreEqual(1, _review.LaunchCalls);
            Assert.IsTrue(_storage.HasRated);
        }

        [Test]
        public void WithoutTheOffer_RaisesRatedOnceAsNotAfterRatePress()
        {
            var rated = new System.Collections.Generic.List<bool>();
            _manager.Rated += rated.Add;
            _config.Configure(180f, showRateUsUIOffer: false);

            _manager.Tick(200f);

            CollectionAssert.AreEqual(new[] { false }, rated);
        }

        [Test]
        public void WithoutTheOffer_DoesNotRaiseRatePressed()
        {
            int pressed = 0;
            _manager.RatePressed += _ => pressed++;
            _config.Configure(180f, showRateUsUIOffer: false);

            _manager.Tick(200f);

            Assert.AreEqual(0, pressed);
        }

        [Test]
        public void WithoutTheOffer_WhenTheStoresWindowFailsToOpen_DoesNotRememberOrAskAgainThisLaunch()
        {
            _config.Configure(180f, showRateUsUIOffer: false);
            _review.LaunchResult = false;

            _manager.Tick(200f);
            _manager.Tick(200f);

            Assert.IsFalse(_storage.HasRated);
            Assert.AreEqual(1, _review.LaunchCalls);
        }

        [Test]
        public void WithoutTheOffer_WhereTheStoreCannotShowItsWindow_OpensNothing()
        {
            _config.Configure(180f, showRateUsUIOffer: false);
            _review.PrepareResult = false;

            _manager.Tick(200f);

            Assert.AreEqual(0, _review.LaunchCalls);
            Assert.AreEqual(0, _view.OpenCalls);
        }

        [Test]
        public void WithoutTheOffer_OfflineOnceReady_DoesNotLaunchAndAsksAgainOnceOnline()
        {
            _config.Configure(180f, showRateUsUIOffer: false);
            _review.PrepareResult = null;
            _manager.Tick(200f);

            _network.IsOnline = false;
            _review.AnswerPrepare(true);

            Assert.AreEqual(0, _review.LaunchCalls);

            _network.IsOnline = true;
            _review.PrepareResult = true;
            _manager.Tick(1f);

            Assert.AreEqual(1, _review.LaunchCalls);
            Assert.IsTrue(_storage.HasRated);
        }

        [Test]
        public void WithoutTheOffer_ShowWhileTheStoresWindowIsUp_DoesNothing()
        {
            _config.Configure(180f, showRateUsUIOffer: false);
            _review.LaunchResult = null;

            _manager.Show();

            Assert.IsTrue(_manager.IsOpen);

            _manager.Show();

            Assert.AreEqual(1, _review.PrepareCalls);
            Assert.AreEqual(1, _review.LaunchCalls);
        }

        [Test]
        public void WithoutTheOffer_Rated_NeverAsksByItselfAgain()
        {
            _config.Configure(180f, showRateUsUIOffer: false);
            _manager.Tick(200f);

            RateUsManager nextLaunch = CreateManager();
            nextLaunch.Tick(10000f);

            Assert.AreEqual(1, _review.PrepareCalls);
            Assert.AreEqual(1, _review.LaunchCalls);
        }

        [Test]
        public void Rate_Offline_DoesNotComeBackInTheSameLaunch()
        {
            _manager.Tick(200f);
            _network.IsOnline = false;
            _view.PressRate();

            _network.IsOnline = true;
            _manager.Tick(1000f);

            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void Rate_Offline_ComesBackInTheNextLaunch()
        {
            _manager.Tick(200f);
            _network.IsOnline = false;
            _view.PressRate();

            _network.IsOnline = true;
            RateUsManager nextLaunch = CreateManager();
            nextLaunch.Tick(200f);

            Assert.AreEqual(2, _view.OpenCalls);
        }

        [Test]
        public void NotNow_ClosesWithoutRememberingOrLaunching()
        {
            _manager.Tick(200f);

            _view.PressNotNow();

            Assert.IsFalse(_storage.HasRated);
            Assert.AreEqual(1, _view.CloseCalls);
            Assert.AreEqual(0, _review.LaunchCalls);
        }

        [Test]
        public void NotNow_DoesNotComeBackInTheSameLaunch()
        {
            _manager.Tick(200f);
            _view.PressNotNow();

            _manager.Tick(1000f);

            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void NotNow_ComesBackInTheNextLaunch()
        {
            _manager.Tick(200f);
            _view.PressNotNow();

            RateUsManager nextLaunch = CreateManager();
            nextLaunch.Tick(200f);

            Assert.AreEqual(2, _view.OpenCalls);
        }

        [Test]
        public void Rated_NeverComesByItselfAgain()
        {
            _manager.Tick(200f);
            _view.PressRate();

            RateUsManager nextLaunch = CreateManager();
            nextLaunch.Tick(10000f);

            Assert.AreEqual(1, _view.OpenCalls);
            Assert.AreEqual(1, _review.PrepareCalls);
        }

        [Test]
        public void Show_OpensAtOnceWhateverTheTimePlayed()
        {
            _manager.Show();

            Assert.AreEqual(1, _view.OpenCalls);
            Assert.IsTrue(_manager.IsOpen);
        }

        [Test]
        public void Show_Offline_DoesNothingAndLeavesTheTimer()
        {
            _network.IsOnline = false;
            _manager.Show();

            Assert.AreEqual(0, _review.PrepareCalls);
            Assert.AreEqual(0, _view.OpenCalls);

            _network.IsOnline = true;
            _manager.Tick(200f);

            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void Show_WhileOpen_DoesNothing()
        {
            _manager.Show();
            _manager.Show();

            Assert.AreEqual(1, _review.PrepareCalls);
            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void Show_StopsTheTimerForThisLaunch()
        {
            _manager.Show();
            _view.PressNotNow();

            _manager.Tick(200f);

            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void Tick_WithoutAConfig_NeverShows()
        {
            _manager.Setup(null, _review, _storage, _network, _view);

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("No config assigned"));
            _manager.Tick(10000f);
            _manager.Tick(10000f);

            Assert.AreEqual(0, _view.OpenCalls);
        }

        [Test]
        public void TryShowAtMoment_AfterPlayTime_DoesNothing()
        {
            _level.Level = 10;

            Assert.IsFalse(_manager.TryShowAtMoment());
            Assert.AreEqual(0, _review.PrepareCalls);
        }

        [Test]
        public void AtMoment_Tick_NeverShows()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 10;

            _manager.Tick(10000f);
            _manager.Tick(10000f);

            Assert.AreEqual(0, _review.PrepareCalls);
            Assert.AreEqual(0, _view.OpenCalls);
        }

        [Test]
        public void AtMoment_BelowTheLevel_DoesNothing()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 2;

            Assert.IsFalse(_manager.TryShowAtMoment());
            Assert.AreEqual(0, _review.PrepareCalls);
            Assert.AreEqual(0, _view.OpenCalls);
        }

        [Test]
        public void AtMoment_AtTheLevel_OpensTheWindow()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 3;

            Assert.IsTrue(_manager.TryShowAtMoment());
            Assert.AreEqual(1, _review.PrepareCalls);
            Assert.AreEqual(1, _view.OpenCalls);
            Assert.IsTrue(_manager.IsOpen);
        }

        [Test]
        public void AtMoment_AboveTheLevel_OpensTheWindow()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 7;

            Assert.IsTrue(_manager.TryShowAtMoment());
            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void AtMoment_OnceTheLevelIsReached_TheNextMomentAsks()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 2;
            _manager.TryShowAtMoment();

            _level.Level = 3;

            Assert.IsTrue(_manager.TryShowAtMoment());
            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void AtMoment_AsksOnceALaunch()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 3;
            _manager.TryShowAtMoment();
            _view.PressNotNow();

            Assert.IsFalse(_manager.TryShowAtMoment());
            Assert.AreEqual(1, _view.OpenCalls);

            RateUsManager nextLaunch = CreateManager();

            Assert.IsTrue(nextLaunch.TryShowAtMoment());
            Assert.AreEqual(2, _view.OpenCalls);
        }

        [Test]
        public void AtMoment_Offline_DoesNothingAndAMomentOnlineAsks()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 3;
            _network.IsOnline = false;

            Assert.IsFalse(_manager.TryShowAtMoment());
            Assert.AreEqual(0, _review.PrepareCalls);

            _network.IsOnline = true;

            Assert.IsTrue(_manager.TryShowAtMoment());
            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void AtMoment_OnceRated_NeverAsksAgain()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 3;
            _manager.TryShowAtMoment();
            _view.PressRate();

            RateUsManager nextLaunch = CreateManager();

            Assert.IsFalse(nextLaunch.TryShowAtMoment());
            Assert.AreEqual(1, _view.OpenCalls);
            Assert.AreEqual(1, _review.PrepareCalls);
        }

        [Test]
        public void AtMoment_AfterShow_DoesNotAskAgainThisLaunch()
        {
            UseAtMoment(fromLevel: 3);
            _level.Level = 3;
            _manager.Show();
            _view.PressNotNow();

            Assert.IsFalse(_manager.TryShowAtMoment());
            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void AtMoment_WithTheOfferOff_OpensTheStoresWindow()
        {
            UseAtMoment(fromLevel: 3, showRateUsUIOffer: false);
            _level.Level = 3;
            bool isRatedRaised = false;
            _manager.Rated += isAfterRatePress => isRatedRaised = true;

            Assert.IsTrue(_manager.TryShowAtMoment());
            Assert.AreEqual(0, _view.OpenCalls);
            Assert.AreEqual(1, _review.LaunchCalls);
            Assert.IsTrue(isRatedRaised);
        }

        [Test]
        public void AtMoment_WithoutALevelSource_NeverAsksAndSaysSo()
        {
            UseAtMoment(fromLevel: 3);
            _manager.Setup(_config, _review, _storage, _network, _view, levelSource: null);

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("No level source"));

            Assert.IsFalse(_manager.TryShowAtMoment());
            Assert.IsFalse(_manager.TryShowAtMoment());
            Assert.AreEqual(0, _review.PrepareCalls);
        }

        [Test]
        public void AtMoment_FromLevelOne_AsksWithoutALevelSource()
        {
            UseAtMoment(fromLevel: 1);
            _manager.Setup(_config, _review, _storage, _network, _view, levelSource: null);

            Assert.IsTrue(_manager.TryShowAtMoment());
            Assert.AreEqual(1, _view.OpenCalls);
        }

        [Test]
        public void SetLevelSource_IsWhatTheMomentReads()
        {
            UseAtMoment(fromLevel: 3);
            _manager.Setup(_config, _review, _storage, _network, _view, levelSource: null);
            _manager.SetLevelSource(new FakeRateUsLevelSource { Level = 3 });

            Assert.IsTrue(_manager.TryShowAtMoment());
        }

        private void UseAtMoment(int fromLevel, bool showRateUsUIOffer = true)
        {
            _config.Configure(180f, showRateUsUIOffer, RateUsShowMode.AtMomentFromLevel, fromLevel);
        }

        private RateUsManager CreateManager()
        {
            if (_gameObject == null)
                _gameObject = new GameObject("RateUsManagerTests");

            // Edit mode runs no Awake or Update: the tests tick the manager themselves.
            var manager = _gameObject.AddComponent<RateUsManager>();
            manager.Setup(_config, _review, _storage, _network, _view, _level);
            return manager;
        }
    }
}
