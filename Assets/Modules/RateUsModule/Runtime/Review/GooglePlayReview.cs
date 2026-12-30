// The Google Play review package builds only for Android and the editor.
#if UNITY_ANDROID || UNITY_EDITOR
using System;
using Google.Play.Common;
using Google.Play.Review;
using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// Google Play's in-app review: the rating sheet over the game, without leaving it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The sheet shows only in a build installed from Google Play (a test track or internal app sharing counts), and
    /// Google decides how often: past its quota the flow completes without showing anything, and the package does not
    /// say which it was. In the editor the package answers at once and shows nothing.
    /// </para>
    /// <para>
    /// A <see cref="PlayReviewInfo"/> opens the sheet once and goes stale after a while, so it is asked for right before
    /// the game's own window comes up and dropped after every launch.
    /// </para>
    /// </remarks>
    public sealed class GooglePlayReview : IMarketReview
    {
        private readonly ReviewManager _reviewManager = new ReviewManager();
        private PlayReviewInfo _reviewInfo;

        /// <inheritdoc />
        public void Prepare(Action<bool> onPrepared)
        {
            if (_reviewInfo != null)
            {
                onPrepared?.Invoke(true);
                return;
            }

            PlayAsyncOperation<PlayReviewInfo, ReviewErrorCode> operation = _reviewManager.RequestReviewFlow();
            operation.Completed += request =>
            {
                if (request.Error != ReviewErrorCode.NoError)
                {
                    Debug.LogWarning("[RateUs] Google Play cannot show its review window: " + request.Error + ".");
                    onPrepared?.Invoke(false);
                    return;
                }

                _reviewInfo = request.GetResult();
                onPrepared?.Invoke(true);
            };
        }

        /// <inheritdoc />
        public void Launch(Action<bool> onCompleted)
        {
            if (_reviewInfo != null)
            {
                LaunchPrepared(onCompleted);
                return;
            }

            Prepare(isReady =>
            {
                if (isReady)
                    LaunchPrepared(onCompleted);
                else
                    onCompleted?.Invoke(false);
            });
        }

        private void LaunchPrepared(Action<bool> onCompleted)
        {
            PlayReviewInfo reviewInfo = _reviewInfo;
            _reviewInfo = null;

            if (Application.isEditor)
                Debug.Log("[RateUs] The Google Play review window opens only on a device, in a build from Google Play.");

            PlayAsyncOperation<VoidResult, ReviewErrorCode> operation = _reviewManager.LaunchReviewFlow(reviewInfo);
            operation.Completed += launch =>
            {
                bool isLaunched = launch.Error == ReviewErrorCode.NoError;
                if (!isLaunched)
                    Debug.LogWarning("[RateUs] The Google Play review window failed to open: " + launch.Error + ".");

                onCompleted?.Invoke(isLaunched);
            };
        }
    }
}
#endif
