using System;

namespace PinFootball.Runtime.Monetization
{
    public interface IAdProvider
    {
        void Initialize();
        bool IsInterstitialReady(AdPlacement placement);
        void ShowInterstitial(AdPlacement placement, Action onClosed);
        bool IsRewardedReady(AdPlacement placement);
        void ShowRewarded(AdPlacement placement, Action<bool> onCompleted);
    }

    public enum AdPlacement
    {
        None,
        MainMenu,
        MatchEndInterstitial,
        StoreBonusRewarded
    }
}
