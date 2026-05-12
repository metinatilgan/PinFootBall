using System;
using System.Threading.Tasks;
using PinFootball.Runtime.Privacy;
using UnityEngine;

namespace PinFootball.Runtime.Monetization
{
    public class AdManager : MonoBehaviour
    {
        private const string AdsDisabledPlayerPrefsKey = "AdsDisabled";

        public static AdManager Instance { get; private set; }

        public bool AdsDisabled => _adsDisabled;
        public string ProviderName => _provider?.GetType().Name ?? "None";
        public TrackingStatus TrackingStatus { get; private set; } = TrackingStatus.NotDetermined;
        public int InterstitialRequestCount { get; private set; }
        public AdPlacement LastInterstitialPlacement { get; private set; } = AdPlacement.None;

        private IAdProvider _provider;
        private LevelPlayAdProvider _lifecycleAware;
        private bool _adsDisabled;

        private async void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            _adsDisabled = PlayerPrefs.GetInt(AdsDisabledPlayerPrefsKey, 0) == 1;
            _provider = CreateProvider();
            _lifecycleAware = _provider as LevelPlayAdProvider;

            await ResolveTrackingConsentAsync();
            _provider.Initialize();
        }

        private async Task ResolveTrackingConsentAsync()
        {
            try
            {
                TrackingStatus = AppTrackingTransparency.CurrentStatus;
                if (TrackingStatus == TrackingStatus.NotDetermined)
                    TrackingStatus = await AppTrackingTransparency.RequestAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"AdManager: ATT request threw, continuing with NotDetermined: {ex.GetBaseException().Message}");
                TrackingStatus = TrackingStatus.NotDetermined;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            _lifecycleAware?.OnApplicationPause(pauseStatus);
        }

        public void DisableAds()
        {
            _adsDisabled = true;
            PlayerPrefs.SetInt(AdsDisabledPlayerPrefsKey, 1);
            PlayerPrefs.Save();
        }

        public void RestoreAds()
        {
            _adsDisabled = false;
            PlayerPrefs.DeleteKey(AdsDisabledPlayerPrefsKey);
            PlayerPrefs.Save();
        }

        public void ShowMatchEndInterstitial(Action onClosed = null)
        {
            ShowInterstitial(AdPlacement.MatchEndInterstitial, onClosed);
        }

        public void ShowInterstitial(Action onClosed)
        {
            ShowInterstitial(AdPlacement.MainMenu, onClosed);
        }

        public void ShowInterstitial(AdPlacement placement, Action onClosed)
        {
            if (_adsDisabled || _provider == null || !_provider.IsInterstitialReady(placement))
            {
                onClosed?.Invoke();
                return;
            }

            LastInterstitialPlacement = placement;
            InterstitialRequestCount++;
            _provider.ShowInterstitial(placement, onClosed);
        }

        public void ShowRewarded(Action<bool> onCompleted)
        {
            ShowRewarded(AdPlacement.StoreBonusRewarded, onCompleted);
        }

        public void ShowRewarded(AdPlacement placement, Action<bool> onCompleted)
        {
            if (_provider == null || !_provider.IsRewardedReady(placement))
            {
                onCompleted?.Invoke(false);
                return;
            }

            _provider.ShowRewarded(placement, onCompleted);
        }

        private IAdProvider CreateProvider()
        {
#if UNITY_EDITOR
            return new MockAdProvider();
#else
#if UNITY_IOS
            string appKey = AdsConfig.IosAppKey;
#elif UNITY_ANDROID
            string appKey = AdsConfig.AndroidAppKey;
#else
            string appKey = string.Empty;
#endif

            if (string.IsNullOrEmpty(appKey))
            {
                Debug.LogWarning("AdManager: AdsConfig.AppKey is empty for this platform; falling back to MockAdProvider.");
                return new MockAdProvider();
            }

            return new LevelPlayAdProvider(
                appKey,
                AdsConfig.DefaultInterstitialPlacement,
                AdsConfig.DefaultRewardedPlacement,
                AdsConfig.DefaultUserId);
#endif
        }
    }

    public class MockAdProvider : IAdProvider
    {
        public void Initialize() => Debug.Log("Mock Ad Provider Initialized");
        public bool IsInterstitialReady(AdPlacement placement) => true;
        public void ShowInterstitial(AdPlacement placement, Action onClosed)
        {
            Debug.Log($"Showing Mock Interstitial Ad: {placement}");
            onClosed?.Invoke();
        }
        public bool IsRewardedReady(AdPlacement placement) => true;
        public void ShowRewarded(AdPlacement placement, Action<bool> onCompleted)
        {
            Debug.Log($"Showing Mock Rewarded Ad: {placement}");
            onCompleted?.Invoke(true);
        }
    }
}
