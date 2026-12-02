using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if BLUEORBIT_LEVELPLAY && (UNITY_ANDROID || UNITY_IOS)
using Unity.Services.LevelPlay;
#endif

// الغرض من الملف: نظام الإعلانات كامل.
// - إعلان بملء الشاشة بعد كل كم مرحلة (Interstitial).
// - إعلان بمكافأة: لما يخلص الوقت "شوفي إعلان وخذي 30 ثانية" (Rewarded).
// الحين يطلع "إعلان تجريبي" من عندنا، ولما الشركة تحط مفاتيح LevelPlay يصير إعلان حقيقي.
// الخطوات للشركة في ملف Assets/KitchenRush/Ads_README.txt
public class Ads : MonoBehaviour
{
    enum Mode { Off, Test, LevelPlay }

    static Ads I;
    Mode mode = Mode.Off;
    bool showing;
    float savedScale = 1f;

    // الغرض: هل فيه إعلان أو عرض إعلان قدام اللاعبة الحين؟ (اللعبة توقف)
    public static bool Busy { get { return I != null && I.showing; } }

    static AdsConfig C { get { return AdsConfig.Get(); } }
    static bool Online { get { return LevelData.Online >= 0 || NetPlayer.TeamActive; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { Ensure(); }

    static void Ensure()
    {
        if (I != null) return;
        var g = new GameObject("Ads");
        DontDestroyOnLoad(g);
        I = g.AddComponent<Ads>();
        I.Setup();
    }

    void Setup()
    {
        var c = C;
        if (!c.adsEnabled) mode = Mode.Off;
        else if (Application.isEditor) mode = c.testAdsInEditor ? Mode.Test : Mode.Off;
        else if (Application.isMobilePlatform)
        {
            mode = c.testAdsOnMobileWithoutKeys ? Mode.Test : Mode.Off;
#if BLUEORBIT_LEVELPLAY && (UNITY_ANDROID || UNITY_IOS)
            if (c.HasKeys) { mode = Mode.LevelPlay; InitLevelPlay(); }
#endif
        }
        else mode = c.testAdsOnPC ? Mode.Test : Mode.Off;
        Debug.Log("Ads mode: " + mode);
    }

    // ===== أماكن الإعلانات في اللعبة =====

    // الغرض: تنحسب مرحلة خلصت (في القصة بس).
    public static void LevelDone()
    {
        if (Online) return;
        PlayerPrefs.SetInt("AdsLevelsDone", PlayerPrefs.GetInt("AdsLevelsDone", 0) + 1);
    }

    // الغرض: قبل ما نطلع من المرحلة: لو جا دور الإعلان يطلع، وبعده نكمل.
    // ترجع true إذا طلع إعلان (و then تنادى بعد ما يتقفل).
    public static bool MaybeInterstitial(Action then)
    {
        Ensure();
        var c = C;
        if (I.mode == Mode.Off || I.showing || Online || c.interstitialEveryLevels <= 0) return false;
        int lvl = LevelData.Current >= 0 ? LevelData.Levels[LevelData.Current].number : 0;
        if (lvl < c.noAdsBeforeLevel) return false;
        if (PlayerPrefs.GetInt("AdsLevelsDone", 0) < c.interstitialEveryLevels) return false;
        if (!I.InterstitialReady()) return false;
        PlayerPrefs.SetInt("AdsLevelsDone", 0);
        I.ShowInterstitial(then);
        return true;
    }

    // الغرض: هل نقدر نعرض "إعلان مقابل وقت زيادة"؟
    public static bool CanOfferContinue
    {
        get
        {
            Ensure();
            return I.mode != Mode.Off && !I.showing && !Online && C.offerContinueWhenTimeIsUp && I.RewardedReady();
        }
    }

    // الغرض: يطلع سؤال "خلص الوقت! تبين تشوفين إعلان وتاخذين 30 ثانية؟"
    // done(true) = شافت الإعلان كامل وتستاهل المكافأة.
    public static void OfferContinue(Action<bool> done)
    {
        Ensure();
        I.Pause();
        I.BuildOffer(done);
    }

    // ===== اللي يصير من ورا =====

    void Pause()
    {
        if (showing) return;
        showing = true;
        savedScale = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    void Resume()
    {
        showing = false;
        Time.timeScale = savedScale > 0f ? savedScale : 1f;
        AudioListener.pause = false;
        if (ui != null) Destroy(ui.gameObject);
    }

    bool InterstitialReady()
    {
        if (mode == Mode.Test) return true;
#if BLUEORBIT_LEVELPLAY && (UNITY_ANDROID || UNITY_IOS)
        if (mode == Mode.LevelPlay) return inter != null && inter.IsAdReady();
#endif
        return false;
    }

    bool RewardedReady()
    {
        if (mode == Mode.Test) return true;
#if BLUEORBIT_LEVELPLAY && (UNITY_ANDROID || UNITY_IOS)
        if (mode == Mode.LevelPlay) return rew != null && rew.IsAdReady();
#endif
        return false;
    }

    void ShowInterstitial(Action then)
    {
        Pause();
        Action finish = () => { Resume(); if (then != null) then(); };
        if (mode == Mode.Test) { StartCoroutine(TestAd(false, ok => finish())); return; }
#if BLUEORBIT_LEVELPLAY && (UNITY_ANDROID || UNITY_IOS)
        afterInter = finish;
        displayed = false;
        inter.ShowAd();
        StartCoroutine(Watchdog(() => { if (!displayed && afterInter != null) { var a = afterInter; afterInter = null; a(); } }));
#endif
    }

    void ShowRewarded(Action<bool> done)
    {
        Action<bool> finish = ok => { Resume(); done(ok); };
        if (mode == Mode.Test) { StartCoroutine(TestAd(true, finish)); return; }
#if BLUEORBIT_LEVELPLAY && (UNITY_ANDROID || UNITY_IOS)
        gotReward = false;
        afterRew = finish;
        displayed = false;
        rew.ShowAd();
        StartCoroutine(Watchdog(() => { if (!displayed && afterRew != null) { var a = afterRew; afterRew = null; a(false); } }));
#endif
    }

    // الغرض: لو الإعلان ما طلع خلال 6 ثواني نكمل اللعب عشان اللعبة ما تعلق.
    IEnumerator Watchdog(Action fail)
    {
        yield return new WaitForSecondsRealtime(6f);
        fail();
    }

#if BLUEORBIT_LEVELPLAY && (UNITY_ANDROID || UNITY_IOS)
    LevelPlayInterstitialAd inter;
    LevelPlayRewardedAd rew;
    Action afterInter;
    Action<bool> afterRew;
    bool gotReward, displayed;

    void InitLevelPlay()
    {
        LevelPlay.OnInitSuccess += cfg => CreateLevelPlayAds();
        LevelPlay.OnInitFailed += err => { Debug.Log("LevelPlay init failed: " + err); mode = C.testAdsOnMobileWithoutKeys ? Mode.Test : Mode.Off; };
        LevelPlay.Init(C.AppKey);
    }

    void CreateLevelPlayAds()
    {
        var c = C;
        if (!string.IsNullOrEmpty(c.InterstitialId))
        {
            inter = new LevelPlayInterstitialAd(c.InterstitialId);
            inter.OnAdDisplayed += info => displayed = true;
            inter.OnAdClosed += info =>
            {
                inter.LoadAd();
                if (afterInter != null) { var a = afterInter; afterInter = null; a(); }
            };
            inter.LoadAd();
        }
        if (!string.IsNullOrEmpty(c.RewardedId))
        {
            rew = new LevelPlayRewardedAd(c.RewardedId);
            rew.OnAdDisplayed += info => displayed = true;
            rew.OnAdRewarded += (info, reward) => gotReward = true;
            rew.OnAdClosed += info =>
            {
                rew.LoadAd();
                if (afterRew != null) { var a = afterRew; afterRew = null; a(gotReward); }
            };
            rew.LoadAd();
        }
    }
#endif

    // ===== الشاشات (سؤال المكافأة + الإعلان التجريبي) =====

    RectTransform ui;
    Font font;

    RectTransform MakeCanvas()
    {
        if (ui != null) Destroy(ui.gameObject);
        var g = new GameObject("Ads UI", typeof(RectTransform));
        g.transform.SetParent(transform, false);
        var cv = g.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 32000; // فوق كل شي (حتى اسم الشخصية)
        var sc = g.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        g.AddComponent<GraphicRaycaster>();
        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        ui = g.GetComponent<RectTransform>();
        var dim = Box(ui, new Color(0.04f, 0.04f, 0.1f, 0.82f));
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.sizeDelta = Vector2.zero;
        return ui;
    }

    RectTransform Box(RectTransform parent, Color c)
    {
        var g = new GameObject("Box", typeof(RectTransform), typeof(Image));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        g.GetComponent<Image>().color = c;
        return rt;
    }

    Text Label(RectTransform parent, string s, int size, Color c, Vector2 pos, Vector2 box)
    {
        var g = new GameObject("Text", typeof(RectTransform), typeof(Text));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchoredPosition = pos; rt.sizeDelta = box;
        var t = g.GetComponent<Text>();
        t.font = font; t.text = s; t.fontSize = size; t.color = c; t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    Button Btn(RectTransform parent, string s, Vector2 pos, Vector2 size, Color c, Action onClick)
    {
        var b = Box(parent, c);
        b.anchoredPosition = pos; b.sizeDelta = size;
        Label(b, s, 30, Color.white, Vector2.zero, size);
        var btn = b.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(() => { KitchenAudio.Play("click"); onClick(); });
        return btn;
    }

    static readonly Color Cream = new Color(1f, 0.97f, 0.92f);
    static readonly Color Ink = new Color(0.25f, 0.2f, 0.25f);
    static readonly Color Pink = new Color(1f, 0.45f, 0.6f);

    void BuildOffer(Action<bool> done)
    {
        var root = MakeCanvas();
        var card = Box(root, Cream);
        card.sizeDelta = new Vector2(900, 480);
        Label(card, "Time's up!", 64, Pink, new Vector2(0, 150), new Vector2(820, 90));
        Label(card, "Watch a short ad to get +" + C.continueExtraSeconds + " seconds\nand keep cooking?", 34, Ink, new Vector2(0, 30), new Vector2(820, 130));
        Btn(card, "WATCH AD", new Vector2(-190, -140), new Vector2(330, 100), Pink, () => ShowRewarded(done));
        Btn(card, "NO THANKS", new Vector2(190, -140), new Vector2(330, 100), new Color(0.45f, 0.42f, 0.5f), () => { Resume(); done(false); });
        UIFonts.Apply(root.gameObject);
    }

    // الغرض: إعلان تجريبي يوضح مكان الإعلان الحقيقي (للتجربة قبل ما تنحط مفاتيح الشركة).
    IEnumerator TestAd(bool rewarded, Action<bool> done)
    {
        var root = MakeCanvas();
        var card = Box(root, new Color(0.13f, 0.12f, 0.25f));
        card.sizeDelta = new Vector2(1100, 620);
        Label(card, "TEST AD", 30, new Color(1f, 0.8f, 0.4f), new Vector2(0, 250), new Vector2(1000, 50));
        Label(card, rewarded ? "Rewarded ad" : "Full-screen ad", 64, Color.white, new Vector2(0, 150), new Vector2(1000, 90));
        Label(card, "A real ad will play here once the company\nconnects its ads account (LevelPlay).", 32, new Color(0.85f, 0.85f, 0.95f), new Vector2(0, 20), new Vector2(1000, 120));
        var count = Label(card, "", 34, new Color(1f, 0.8f, 0.4f), new Vector2(0, -110), new Vector2(1000, 60));
        bool closed = false, skipped = false;
        Button close = null;
        if (rewarded) Btn(card, "SKIP (no reward)", new Vector2(0, -230), new Vector2(380, 80), new Color(0.4f, 0.38f, 0.48f), () => { skipped = true; closed = true; });
        UIFonts.Apply(root.gameObject);

        float wait = rewarded ? 5f : 3f;
        float t = 0f;
        while (!closed && t < wait)
        {
            count.text = rewarded ? "Reward in " + Mathf.CeilToInt(wait - t) + "..." : "You can close it in " + Mathf.CeilToInt(wait - t) + "...";
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (!rewarded && !closed)
        {
            count.text = "";
            close = Btn(card, "CLOSE  X", new Vector2(0, -230), new Vector2(300, 80), Pink, () => closed = true);
            UIFonts.Apply(close.gameObject);
            while (!closed) yield return null;
        }
        done(rewarded && !skipped);
    }
}
