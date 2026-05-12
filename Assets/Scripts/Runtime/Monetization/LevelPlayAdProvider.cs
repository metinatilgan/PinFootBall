using System;
using UnityEngine;

namespace PinFootball.Runtime.Monetization
{
    // Wraps the LevelPlay (formerly ironSource) Unity SDK behind our IAdProvider abstraction. The
    // SDK ships through `com.unity.services.levelplay` and exposes the `IronSource.Agent` static
    // surface plus a set of event hubs (`IronSourceEvents`, `IronSourceInterstitialEvents`,
    // `IronSourceRewardedVideoEvents`). The names below intentionally match the SDK so future
    // upgrades stay easy to diff.
    public sealed class LevelPlayAdProvider : IAdProvider
    {
        private readonly string _appKey;
        private readonly string _interstitialPlacement;
        private readonly string _rewardedPlacement;
        private readonly string _userId;

        private bool _initialized;
        private Action _pendingInterstitialClosed;
        private Action<bool> _pendingRewardedCompleted;
        private bool _rewardEarned;

        public LevelPlayAdProvider(string appKey, string interstitialPlacement, string rewardedPlacement, string userId)
        {
            _appKey = appKey;
            _interstitialPlacement = interstitialPlacement;
            _rewardedPlacement = rewardedPlacement;
            _userId = string.IsNullOrEmpty(userId) ? "anonymous" : userId;
        }

        public void Initialize()
        {
            if (string.IsNullOrEmpty(_appKey))
            {
                Debug.LogWarning("LevelPlayAdProvider: AppKey is empty; skipping initialization.");
                return;
            }

            try
            {
                IronSource.Agent.setUserId(_userId);

                IronSourceEvents.onSdkInitializationCompletedEvent += OnSdkInitialized;

                IronSourceInterstitialEvents.onAdReadyEvent += OnInterstitialReady;
                IronSourceInterstitialEvents.onAdLoadFailedEvent += OnInterstitialLoadFailed;
                IronSourceInterstitialEvents.onAdShowFailedEvent += OnInterstitialShowFailed;
                IronSourceInterstitialEvents.onAdShowSucceededEvent += OnInterstitialShowSucceeded;
                IronSourceInterstitialEvents.onAdClosedEvent += OnInterstitialClosed;

                IronSourceRewardedVideoEvents.onAdAvailableEvent += OnRewardedAvailable;
                IronSourceRewardedVideoEvents.onAdUnavailableEvent += OnRewardedUnavailable;
                IronSourceRewardedVideoEvents.onAdShowFailedEvent += OnRewardedShowFailed;
                IronSourceRewardedVideoEvents.onAdRewardedEvent += OnRewardedEarned;
                IronSourceRewardedVideoEvents.onAdClosedEvent += OnRewardedClosed;

                IronSource.Agent.init(_appKey, IronSourceAdUnits.INTERSTITIAL, IronSourceAdUnits.REWARDED_VIDEO);
            }
            catch (Exception ex)
            {
                Debug.LogError($"LevelPlayAdProvider: init failed: {ex.GetBaseException().Message}");
            }
        }

        public void OnApplicationPause(bool pauseStatus)
        {
            if (!_initialized) return;
            try { IronSource.Agent.onApplicationPause(pauseStatus); }
            catch (Exception ex) { Debug.LogWarning($"LevelPlayAdProvider: onApplicationPause threw: {ex.GetBaseException().Message}"); }
        }

        public bool IsInterstitialReady(AdPlacement placement)
        {
            if (!_initialized) return false;
            try { return IronSource.Agent.isInterstitialReady(); }
            catch { return false; }
        }

        public bool IsRewardedReady(AdPlacement placement)
        {
            if (!_initialized) return false;
            try { return IronSource.Agent.isRewardedVideoAvailable(); }
            catch { return false; }
        }

        public void ShowInterstitial(AdPlacement placement, Action onClosed)
        {
            if (!IsInterstitialReady(placement))
            {
                onClosed?.Invoke();
                return;
            }

            _pendingInterstitialClosed = onClosed;
            try { IronSource.Agent.showInterstitial(ResolveInterstitialPlacement(placement)); }
            catch (Exception ex)
            {
                Debug.LogError($"LevelPlayAdProvider: showInterstitial threw: {ex.GetBaseException().Message}");
                FinishInterstitial();
                TryLoadInterstitial();
            }
        }

        public void ShowRewarded(AdPlacement placement, Action<bool> onCompleted)
        {
            if (!IsRewardedReady(placement))
            {
                onCompleted?.Invoke(false);
                return;
            }

            _pendingRewardedCompleted = onCompleted;
            _rewardEarned = false;
            try { IronSource.Agent.showRewardedVideo(ResolveRewardedPlacement(placement)); }
            catch (Exception ex)
            {
                Debug.LogError($"LevelPlayAdProvider: showRewardedVideo threw: {ex.GetBaseException().Message}");
                FinishRewarded(false);
            }
        }

        private void OnSdkInitialized()
        {
            _initialized = true;
            TryLoadInterstitial();
            // Rewarded videos auto-load and the SDK keeps a hot cache; we only have to listen
            // for `onAdAvailableEvent` to know when one is ready.
        }

        private void TryLoadInterstitial()
        {
            try { IronSource.Agent.loadInterstitial(); }
            catch (Exception ex) { Debug.LogWarning($"LevelPlayAdProvider: loadInterstitial threw: {ex.GetBaseException().Message}"); }
        }

        private string ResolveInterstitialPlacement(AdPlacement placement)
        {
            return placement == AdPlacement.MatchEndInterstitial
                ? AdsConfig.MatchEndInterstitialPlacement
                : _interstitialPlacement;
        }

        private string ResolveRewardedPlacement(AdPlacement placement)
        {
            return placement == AdPlacement.StoreBonusRewarded
                ? AdsConfig.StoreBonusRewardedPlacement
                : _rewardedPlacement;
        }

        private void OnInterstitialReady(IronSourceAdInfo info) { }
        private void OnInterstitialLoadFailed(IronSourceError error)
        {
            Debug.LogWarning($"LevelPlayAdProvider: interstitial load failed: {error?.getDescription()}");
        }
        private void OnInterstitialShowSucceeded(IronSourceAdInfo info) { }
        private void OnInterstitialShowFailed(IronSourceError error, IronSourceAdInfo info)
        {
            Debug.LogWarning($"LevelPlayAdProvider: interstitial show failed: {error?.getDescription()}");
            FinishInterstitial();
            TryLoadInterstitial();
        }
        private void OnInterstitialClosed(IronSourceAdInfo info)
        {
            FinishInterstitial();
            TryLoadInterstitial();
        }

        private void OnRewardedAvailable(IronSourceAdInfo info) { }
        private void OnRewardedUnavailable() { }
        private void OnRewardedShowFailed(IronSourceError error, IronSourceAdInfo info)
        {
            Debug.LogWarning($"LevelPlayAdProvider: rewarded show failed: {error?.getDescription()}");
            FinishRewarded(false);
        }
        private void OnRewardedEarned(IronSourcePlacement placement, IronSourceAdInfo info)
        {
            _rewardEarned = true;
        }
        private void OnRewardedClosed(IronSourceAdInfo info)
        {
            FinishRewarded(_rewardEarned);
            _rewardEarned = false;
        }

        private void FinishInterstitial()
        {
            Action callback = _pendingInterstitialClosed;
            _pendingInterstitialClosed = null;
            callback?.Invoke();
        }

        private void FinishRewarded(bool earned)
        {
            Action<bool> callback = _pendingRewardedCompleted;
            _pendingRewardedCompleted = null;
            callback?.Invoke(earned);
        }
    }
}
