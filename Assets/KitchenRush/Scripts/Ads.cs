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

    // بالمحرر بس: F12 = إعلان تجريبي بملء الشاشة، Shift+F12 = إعلان بمكافأة (للتجربة)
    void Update()
    {
        if (!Application.isEditor || showing || mode != Mode.Test) return;
        var k = UnityEngine.InputSystem.Keyboard.current;
        if (k == null || !k.f12Key.wasPressedThisFrame) return;
        if (k.shiftKey.isPressed) { Pause(); ShowRewarded(ok => Debug.Log("Test rewarded ad closed, reward = " + ok)); }
        else ShowInterstitial(() => Debug.Log("Test full-screen ad closed"));
    }

    // ===== أماكن الإعلانات في اللعبة =====

    // الغرض: تنحسب مرحلة خلصت (في القصة بس).
    public static void LevelDone()
    {
        if (Online) { PlayerPrefs.SetInt("AdsOnlineDone", PlayerPrefs.GetInt("AdsOnlineDone", 0) + 1); return; }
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

    // الغرض: أونلاين: إعلان بملء الشاشة بعد ما تخلص المرحلة (كل لاعبة عندها لحالها لما تطلع من النتيجة).
    // ما يوقف أحد لأن المرحلة خلصت. إعلان المكافأة ما يطلع بالأونلاين (يوقف اللعبة على الكل).
    public static bool MaybeOnlineInterstitial(Action then)
    {
        Ensure();
        var c = C;
        if (I.mode == Mode.Off || I.showing || c.onlineInterstitialEveryLevels <= 0) return false;
        if (PlayerPrefs.GetInt("AdsOnlineDone", 0) < c.onlineInterstitialEveryLevels) return false;
        if (!I.InterstitialReady()) return false;
        PlayerPrefs.SetInt("AdsOnlineDone", 0);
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
    // فيه: تايمر متى يخلص، شريط تقدم، وزر X فوق.
    // - الإعلان العادي: X يتفعل بعد 3 ثواني، والإعلان يخلص لحاله لما يخلص الوقت.
    // - إعلان المكافأة: X موجود من البداية، بس لو ضغطتيه قبل لا يخلص يسألك
    //   "تبين تتخطين؟ بتخسرين الجائزة" (كملي المشاهدة / تخطي). ولو كملتي للآخر تاخذين الجائزة.
    IEnumerator TestAd(bool rewarded, Action<bool> done)
    {
        var root = MakeCanvas();
        // الإعلان يغطي الشاشة كلها (مو شفاف مثل نافذة السؤال)
        root.GetChild(0).GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.07f, 1f);
        float total = rewarded ? AdLength : 6f;
        float skipAfter = rewarded ? 0f : 3f;

        // محتوى الإعلان (إعلان عن لعبتنا نفسها)
        var card = Box(root, new Color(0.13f, 0.12f, 0.25f));
        card.sizeDelta = new Vector2(1100, 620);
        Label(card, "TEST AD", 28, new Color(1f, 0.8f, 0.4f), new Vector2(0, 255), new Vector2(1000, 50));
        Label(card, rewarded ? "Rewarded ad" : "Full-screen ad", 64, Color.white, new Vector2(0, 160), new Vector2(1000, 90));
        Label(card, "A real ad will play here once the company\nconnects its ads account (LevelPlay).", 32, new Color(0.85f, 0.85f, 0.95f), new Vector2(0, 30), new Vector2(1000, 120));
        var status = Label(card, rewarded ? "Watch to the end to get +" + C.continueExtraSeconds + " seconds" : "", 32, new Color(1f, 0.8f, 0.4f), new Vector2(0, -110), new Vector2(1000, 60));

        // شريط التقدم تحت الإعلان
        var barBg = Box(card, new Color(1f, 1f, 1f, 0.15f));
        barBg.anchoredPosition = new Vector2(0, -215); barBg.sizeDelta = new Vector2(900, 14);
        var bar = Box(barBg, Pink);
        bar.anchorMin = new Vector2(0f, 0f); bar.anchorMax = new Vector2(0f, 1f); bar.pivot = new Vector2(0f, 0.5f);
        bar.anchoredPosition = Vector2.zero; bar.sizeDelta = Vector2.zero;

        // التايمر (فوق يسار): متى يخلص الإعلان
        var pill = Box(root, new Color(0f, 0f, 0f, 0.55f));
        pill.anchorMin = pill.anchorMax = new Vector2(0f, 1f); pill.pivot = new Vector2(0f, 1f);
        pill.anchoredPosition = new Vector2(40, -40); pill.sizeDelta = new Vector2(330, 70);
        var timer = Label(pill, "", 30, Color.white, Vector2.zero, new Vector2(330, 70));

        // زر X (فوق يمين)
        bool xPressed = false;
        var xb = Btn(root, "X", Vector2.zero, new Vector2(84, 84), new Color(0f, 0f, 0f, 0.6f), () => xPressed = true);
        var xr = (RectTransform)xb.transform;
        xr.anchorMin = xr.anchorMax = new Vector2(1f, 1f); xr.pivot = new Vector2(1f, 1f);
        xr.anchoredPosition = new Vector2(-40, -40);
        var xText = xb.GetComponentInChildren<Text>();
        xText.fontSize = 40;
        UIFonts.Apply(root.gameObject);
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(xb.gameObject);

        float t = 0f;
        bool finished = false, skipped = false;
        while (!finished)
        {
            float left = Mathf.Max(0f, total - t);
            bool canX = t >= skipAfter;
            xb.interactable = canX;
            xText.text = canX ? "X" : Mathf.CeilToInt(skipAfter - t).ToString();
            timer.text = "Ad ends in " + Mathf.CeilToInt(left) + "s";
            bar.sizeDelta = new Vector2(900f * Mathf.Clamp01(t / total), 0f);

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (canX && (Pad.Back || (kb != null && kb.escapeKey.wasPressedThisFrame))) xPressed = true;
            if (xPressed)
            {
                xPressed = false;
                if (!rewarded) { skipped = true; break; }
                else
                {
                    // نسأل قبل التخطي (والتايمر يوقف)
                    int ans = 0;
                    yield return StartCoroutine(AskSkip(root, a => ans = a));
                    if (ans == 2) { skipped = true; break; }
                    UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(xb.gameObject);
                    yield return null;
                    continue;
                }
            }
            if (left <= 0f) finished = true;
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        Debug.Log("Ad " + (skipped ? "skipped" : "finished") + " after " + t.ToString("0.0") + "s");
        if (rewarded && !skipped)
        {
            // خلصت المشاهدة: الجائزة
            status.text = "Reward earned!  +" + C.continueExtraSeconds + " seconds";
            status.color = new Color(0.55f, 0.95f, 0.65f);
            timer.text = "Ad finished";
            yield return new WaitForSecondsRealtime(1.2f);
        }
        done(rewarded && !skipped);
    }

    // طول إعلان المكافأة التجريبي (ثواني)
    const float AdLength = 10f;

    // الغرض: نافذة "تبين تتخطين؟" فوق الإعلان. ans: 1 = كملي المشاهدة، 2 = تخطي (بدون جائزة)
    IEnumerator AskSkip(RectTransform root, Action<int> ans)
    {
        var shade = Box(root, new Color(0f, 0f, 0f, 0.55f));
        shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one; shade.sizeDelta = Vector2.zero;
        var box = Box(shade, Cream);
        box.name = "Modal";
        box.sizeDelta = new Vector2(820, 400);
        Label(box, "Skip the ad?", 56, Pink, new Vector2(0, 120), new Vector2(760, 80));
        Label(box, "If you skip now you won't get the reward\n(+" + C.continueExtraSeconds + " seconds).", 32, Ink, new Vector2(0, 20), new Vector2(760, 110));
        int a = 0;
        var keep = Btn(box, "KEEP WATCHING", new Vector2(-185, -115), new Vector2(330, 92), Pink, () => a = 1);
        Btn(box, "SKIP", new Vector2(185, -115), new Vector2(330, 92), new Color(0.45f, 0.42f, 0.5f), () => a = 2);
        UIFonts.Apply(shade.gameObject);
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(keep.gameObject);
        yield return null;
        while (a == 0)
        {
            if (Pad.Back) a = 1;
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) a = 1;
            yield return null;
        }
        Destroy(shade.gameObject);
        ans(a);
    }
}
