using System;
using Game.Analytics;
using Game.RateUs;
using Zenject;

/// <summary>
/// Reports the rate us flow to analytics as design events: every ask on <c>RateUs:WindowShow</c> (off
/// <see cref="IRateUsService.WindowShown"/>: the game's window came up, or with it off the store's review window
/// opened), every press of Rate in the game's window on <c>RateUs:Rate</c> (off <see cref="IRateUsService.RatePressed"/>),
/// and every time the store's review window opened after Rate on <c>RateUs:Rated</c> (off
/// <see cref="IRateUsService.Rated"/>).
/// </summary>
/// <remarks>
/// <para>
/// The rate us module knows nothing of analytics; this is the game's side of it. Google Play says neither whether its
/// review sheet showed nor whether the player rated, so the press and the opened sheet are the most the game can know.
/// <c>RateUs:Rated</c> is sent only when the player pressed Rate: with the game's window turned off in the config there
/// is no press, and the store's window opening by itself sends <c>RateUs:WindowShow</c> alone.
/// </para>
/// <para>
/// <c>online</c> says whether the store's window was asked for: the window comes up only online, but the connection may
/// be gone by the time Rate is pressed, and then the store's window is not opened and the next launch asks again — so
/// the same player may press it again then. GameAnalytics keeps events made offline and sends them once it is online.
/// </para>
/// </remarks>
public sealed class RateUsAnalyticsReporter : IInitializable, IDisposable
{
    private const string RateUsRate = "rate_us_rate";
    private const string RateUsRated = "rate_us_rated";
    private const string RateUsWindowShow = "rate_us_window_show";
    private const string OnlineParameter = "online";

    private readonly IRateUsService _rateUs;
    private readonly IAnalytics _analytics;

    public RateUsAnalyticsReporter(IRateUsService rateUs, IAnalytics analytics)
    {
        _rateUs = rateUs;
        _analytics = analytics;
    }

    public void Initialize()
    {
        _rateUs.WindowShown += OnWindowShown;
        _rateUs.RatePressed += OnRatePressed;
        _rateUs.Rated += OnRated;
    }

    public void Dispose()
    {
        _rateUs.WindowShown -= OnWindowShown;
        _rateUs.RatePressed -= OnRatePressed;
        _rateUs.Rated -= OnRated;
    }

    private void OnWindowShown()
    {
        _analytics.Track(AnalyticsEvent.Design(RateUsWindowShow, "RateUs", "WindowShow"));
    }

    private void OnRatePressed(bool isOnline)
    {
        _analytics.Track(AnalyticsEvent
            .Design(RateUsRate, "RateUs", "Rate")
            .With(OnlineParameter, isOnline));
    }

    private void OnRated(bool isAfterRatePress)
    {
        if (!isAfterRatePress)
            return;

        _analytics.Track(AnalyticsEvent.Design(RateUsRated, "RateUs", "Rated"));
    }
}
