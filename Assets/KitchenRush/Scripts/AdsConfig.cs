using UnityEngine;

// الغرض من الملف: إعدادات الإعلانات في مكان واحد.
// الشركة تفتح الملف Assets/KitchenRush/Resources/AdsConfig من Unity وتحط مفاتيحها في الخانات.
[CreateAssetMenu(fileName = "AdsConfig", menuName = "Blue Orbit/Ads Config")]
public class AdsConfig : ScriptableObject
{
    [Header("General")]
    [Tooltip("Turn all ads on/off.")]
    public bool adsEnabled = true;
    [Tooltip("Show the fake TEST AD screen inside the Unity Editor.")]
    public bool testAdsInEditor = true;
    [Tooltip("Show the fake TEST AD screen in the Windows/Mac build (normally off).")]
    public bool testAdsOnPC = false;
    [Tooltip("On phones: show the fake TEST AD screen while the real keys below are still empty.")]
    public bool testAdsOnMobileWithoutKeys = true;

    [Header("LevelPlay (Unity Ads) keys - filled in by the company")]
    public string androidAppKey = "";
    public string androidInterstitialAdUnitId = "";
    public string androidRewardedAdUnitId = "";
    public string iosAppKey = "";
    public string iosInterstitialAdUnitId = "";
    public string iosRewardedAdUnitId = "";

    [Header("Where ads show")]
    [Tooltip("Full-screen ad after every N finished story levels (0 = never).")]
    public int interstitialEveryLevels = 2;
    [Tooltip("No full-screen ads before this level number, so new players enjoy the start.")]
    public int noAdsBeforeLevel = 3;
    [Tooltip("When time runs out, offer: watch an ad to get extra seconds.")]
    public bool offerContinueWhenTimeIsUp = true;
    public int continueExtraSeconds = 30;
    [Tooltip("Ads in online mode (normally off so players are not interrupted together).")]
    public bool adsInOnlineMode = false;
    [Tooltip("أونلاين: إعلان بملء الشاشة بعد كل كم مرحلة (لما تطلعين من شاشة النتيجة). 0 = بدون")]
    public int onlineInterstitialEveryLevels = 1;

    static AdsConfig cached;

    // الغرض: تنقرا الإعدادات (ولو الملف ناقص نستخدم القيم الافتراضية).
    public static AdsConfig Get()
    {
        if (cached == null) cached = Resources.Load<AdsConfig>("AdsConfig");
        if (cached == null) cached = CreateInstance<AdsConfig>();
        return cached;
    }

    public string AppKey { get { return Application.platform == RuntimePlatform.IPhonePlayer ? iosAppKey : androidAppKey; } }
    public string InterstitialId { get { return Application.platform == RuntimePlatform.IPhonePlayer ? iosInterstitialAdUnitId : androidInterstitialAdUnitId; } }
    public string RewardedId { get { return Application.platform == RuntimePlatform.IPhonePlayer ? iosRewardedAdUnitId : androidRewardedAdUnitId; } }
    public bool HasKeys { get { return !string.IsNullOrEmpty(AppKey.Trim()); } }
}
