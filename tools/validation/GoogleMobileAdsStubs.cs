// Stubs Google Mobile Ads / UMP — VALIDATION DE COMPILATION UNIQUEMENT
// (hors Assets/, jamais importés par Unity). Surface API minimale utilisée
// par AdMobRewardedAdProvider.cs (SDK réel : Packages/com.google.ads.mobile).
// Sans ces stubs, validate.sh échouait sur les using GoogleMobileAds.*.
using System;

namespace GoogleMobileAds.Api
{
    public enum MaxAdContentRating { G, PG, T, MA }
    public enum TagForChildDirectedTreatment { Unspecified, True, False }
    public enum TagForUnderAgeOfConsent { Unspecified, True, False }

    public class RequestConfiguration
    {
        public MaxAdContentRating MaxAdContentRating { get; set; }
        public TagForChildDirectedTreatment TagForChildDirectedTreatment { get; set; }
        public TagForUnderAgeOfConsent TagForUnderAgeOfConsent { get; set; }
    }

    public class InitializationStatus { }

    public static class MobileAds
    {
        public static void SetRequestConfiguration(RequestConfiguration config) { }
        public static void Initialize(Action<InitializationStatus> onComplete) { }
    }

    public class AdRequest { }

    public class LoadAdError
    {
        public string GetMessage() { return string.Empty; }
    }

    public class AdError
    {
        public string GetMessage() { return string.Empty; }
    }

    public class Reward
    {
        public string Type { get; set; }
        public double Amount { get; set; }
    }

    public class RewardedAd
    {
        public event Action<AdError> OnAdFullScreenContentFailed;
        public event Action OnAdFullScreenContentClosed;

        public bool CanShowAd() { return false; }
        public void Destroy() { }
        public void Show(Action<Reward> onUserEarnedReward) { }

        public static void Load(string adUnitId, AdRequest request,
            Action<RewardedAd, LoadAdError> onAdLoaded) { }
    }
}

namespace GoogleMobileAds.Ump.Api
{
    public enum PrivacyOptionsRequirementStatus { Unknown, Required, NotRequired }

    public class ConsentRequestParameters
    {
        public bool TagForUnderAgeOfConsent { get; set; }
    }

    public class FormError
    {
        public string Message { get; set; }
    }

    public static class ConsentInformation
    {
        public static PrivacyOptionsRequirementStatus PrivacyOptionsRequirementStatus
        {
            get { return PrivacyOptionsRequirementStatus.NotRequired; }
        }

        public static void Update(ConsentRequestParameters parameters,
            Action<FormError> onComplete) { }

        public static bool CanRequestAds() { return false; }
    }

    public static class ConsentForm
    {
        public static void LoadAndShowConsentFormIfRequired(
            Action<FormError> onComplete) { }

        public static void ShowPrivacyOptionsForm(Action<FormError> onComplete) { }
    }
}
