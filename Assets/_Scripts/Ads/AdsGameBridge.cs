using System;
using Game.Ads;
using Game.Events;
using Game.Gameplay.Events;
using Zenject;

/// <summary>
/// Connects the ads manager to what the game already has: the "remove ads" purchase and the <c>Ads.*</c>
/// analytics events.
/// </summary>
/// <remarks>
/// Bound in <c>BootInstaller</c> on the <c>ProjectContext</c>, so it lives as long as the ads manager.
/// </remarks>
public sealed class AdsGameBridge : IInitializable, IDisposable
{
    private readonly IAdsManagerService _ads;
    private readonly IEventPublisher _events;
    private readonly PlayerProgress _progress;

    public AdsGameBridge(IAdsManagerService ads, IEventPublisher events, PlayerProgress progress)
    {
        _ads = ads;
        _events = events;
        _progress = progress;
    }

    public void Initialize()
    {
        // A player who bought "remove ads" before the ads manager existed gets the permanent ad block here.
        if (_progress.IsAdsRemoved && !_ads.IsAdBlockPermanent)
        {
            _ads.AddPermanentAdBlock();
        }

        _ads.FullscreenAdFinished += OnFullscreenAdFinished;
    }

    public void Dispose()
    {
        _ads.FullscreenAdFinished -= OnFullscreenAdFinished;
    }

    private void OnFullscreenAdFinished(AdResult result)
    {
        // The loading ad (an app open ad) goes as an interstitial: neither is asked for by the player.
        bool interstitial = result.Type != AdType.Rewarded;

        switch (result.Status)
        {
            case AdStatus.Completed:
            case AdStatus.Cancelled:
                if (interstitial) _events.Publish(new InterstitialClosed());
                else _events.Publish(new RewardedClosed());
                break;
            case AdStatus.NotReady:
                if (interstitial) _events.Publish(new InterstitialLoadFailed());
                else _events.Publish(new RewardedLoadFailed());
                break;
            case AdStatus.Failed:
                if (interstitial) _events.Publish(new InterstitialContentFailed());
                else _events.Publish(new RewardedContentFailed());
                break;
        }
    }
}
