using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// الغرض من الملف: تُبنى القائمة الرئيسية وشاشة البداية ونوافذها.

// الغرض: تُمثَّل القائمة الرئيسية.
public class MainMenu : MonoBehaviour
{
    public string introScene = "Intro";
    public string[] levelScenes = { "level1", "level2" };
    public string[] levelNames = { "Nina's Kitchen", "Backyard Party" };
    public string[] comingSoon = { "Grand Opening" };
    public Transform preview;

    Font font;
    Sprite round, circle, star, fadeSprite;
    RectTransform root, title, playBtn, quitBtn;
    Text skinText;
    Image[] skinDots;
    ChefSkin skin;
    float baseYaw;

    static readonly Color Ink = new Color(0.2f, 0.14f, 0.12f);
    static readonly Color Cream = new Color(1f, 0.97f, 0.92f);
    static readonly Color Pink = new Color(1f, 0.45f, 0.62f);
    static readonly Color PinkDark = new Color(0.86f, 0.3f, 0.47f);
    static readonly Color Blue = new Color(0.42f, 0.62f, 0.86f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
    static readonly Color Grey = new Color(0.62f, 0.58f, 0.54f);
    static readonly Color HorrorPurple = new Color(0.24f, 0.2f, 0.42f);
    static readonly Color OnlineTeal = new Color(0.25f, 0.68f, 0.74f);
    static readonly Color Night = new Color(0.09f, 0.1f, 0.15f);
    static readonly Color NightCard = new Color(0.15f, 0.17f, 0.24f);

    // الغرض: تُبنى القائمة وتُشغَّل الموسيقى.
    void Start()
    {
        Time.timeScale = 1f;
        // رجعنا من مرحلة أونلاين وإحنا بالغرفة: نفتح غرفة الانتظار على طول
        if (OnlineSession.InRoom) { mode = 2; lobby = true; }
        skin = FindAnyObjectByType<ChefSkin>();
        if (preview == null && skin != null) preview = skin.transform;
        if (preview != null) baseYaw = preview.eulerAngles.y;
        if (skin != null) { skin.showName = false; skin.useSavedSkin = true; }
        KitchenAudio.Music("menu");
        Build();
        RefreshSkin();
        if (mode != 0) SetTheme(mode);
        int newCh = PlayerPrefs.GetInt("NewChapter", 0);
        if (newCh > 0)
        {
            PlayerPrefs.DeleteKey("NewChapter");
            PlayerPrefs.Save();
            string[] names = { "", "", "The Food Truck", "The Restaurant" };
            if (started) Toast("New chapter unlocked: " + names[Mathf.Clamp(newCh, 0, 3)] + "!", true);
        }
        // شاشة "اضغط أي زر" القديمة انشالت: القائمة الجديدة تطلع على طول
        started = true;
    }

    static bool started;
    RectTransform startScreen;
    Text pressText;
    RectTransform startLogo;
    float startClosing = -1f;

    readonly System.Collections.Generic.List<GameObject> menuParts = new System.Collections.Generic.List<GameObject>();

    // الغرض: تُبنى شاشة البداية.
    void BuildStart()
    {
        foreach (Transform c in root) { menuParts.Add(c.gameObject); c.gameObject.SetActive(false); }

        startScreen = new GameObject("StartScreen", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        startScreen.SetParent(root, false);
        startScreen.anchorMin = Vector2.zero; startScreen.anchorMax = Vector2.one; startScreen.sizeDelta = Vector2.zero;

        var dim = Img(startScreen, null, new Color(0.08f, 0.05f, 0.04f, 0.25f));
        dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
        dim.raycastTarget = true;
        var grad = Img(startScreen, MakeVerticalFade(), new Color(0.1f, 0.06f, 0.05f, 0.9f));
        grad.type = Image.Type.Simple;
        grad.preserveAspect = false;
        grad.rectTransform.anchorMin = new Vector2(0f, 0f); grad.rectTransform.anchorMax = new Vector2(1f, 0.55f);
        grad.rectTransform.sizeDelta = Vector2.zero;

        startLogo = new GameObject("Logo", typeof(RectTransform)).GetComponent<RectTransform>();
        startLogo.SetParent(startScreen, false);
        startLogo.anchorMin = startLogo.anchorMax = new Vector2(0.37f, 0.6f);
        startLogo.sizeDelta = new Vector2(1000, 460);
        var pill = Panel(startLogo, "Tag", new Vector2(0.5f, 1f), new Vector2(-150, 0), new Vector2(360, 48), Pink);
        pill.pivot = new Vector2(0.5f, 1f);
        var pt = Label(pill, "NINA'S COOKING STORY", 20, Color.white, TextAnchor.MiddleCenter);
        var k1 = Label(startLogo, "BLUE ORBIT", 124, Cream, TextAnchor.UpperCenter);
        k1.rectTransform.offsetMax = new Vector2(-150, -40);
        Shadowed(k1, 10);
        var k2 = Label(startLogo, "KITCHEN", 180, Pink, TextAnchor.UpperCenter);
        k2.fontStyle = FontStyle.Bold;
        k2.rectTransform.offsetMin = new Vector2(150, 0);
        k2.rectTransform.offsetMax = new Vector2(0, -150);
        var ol = k2.gameObject.AddComponent<Outline>();
        ol.effectColor = Cream; ol.effectDistance = new Vector2(5, -5);
        var ol2 = k2.gameObject.AddComponent<Shadow>();
        ol2.effectColor = new Color(0.45f, 0.12f, 0.25f, 0.6f); ol2.effectDistance = new Vector2(8, -12);

        var press = Panel(startScreen, "Press", new Vector2(0.37f, 0f), new Vector2(0, 170), new Vector2(520, 72), new Color(1f, 1f, 1f, 0.12f));
        var pol = press.gameObject.AddComponent<Outline>();
        pol.effectColor = new Color(1f, 1f, 1f, 0.55f); pol.effectDistance = new Vector2(2, -2);
        pressText = Label(press, "Press any key to start", 28, Color.white, TextAnchor.MiddleCenter);

        var by = Label(startScreen, "A game by  <b>Nouf Alsharqi</b>   ·   © 2026", 20, new Color(1f, 1f, 1f, 0.75f), TextAnchor.LowerCenter);
        by.fontStyle = FontStyle.Normal;
        by.supportRichText = true;
        by.rectTransform.offsetMin = new Vector2(0, 36);
        UIFonts.Apply(startScreen.gameObject);
    }

    // الغرض: تُرسَم صورة تدرّج عمودي.
    static Sprite MakeVerticalFade()
    {
        var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 128; y++)
        {
            float a = 1f - Mathf.SmoothStep(0f, 1f, y / 127f);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 128), new Vector2(0.5f, 0.5f));
    }

    // الغرض: يُنتظَر الضغط لفتح القائمة.
    void UpdateStart()
    {
        float t = Time.time;
        if (startLogo != null)
        {
            startLogo.localScale = Vector3.one * (1f + Mathf.Sin(t * 1.6f) * 0.012f);
            startLogo.anchoredPosition = new Vector2(0, Mathf.Sin(t * 1.2f) * 6f);
        }
        if (pressText != null) pressText.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin(t * 4f));

        if (startClosing < 0f)
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            if ((k != null && k.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame))
            {
                startClosing = 0f;
                KitchenAudio.Play("serve");
            }
            return;
        }
        startClosing += Time.deltaTime / 0.45f;
        var g = startScreen.GetComponent<CanvasGroup>();
        g.alpha = 1f - startClosing;
        startScreen.localScale = Vector3.one * (1f + startClosing * 0.08f);
        if (startClosing >= 1f)
        {
            started = true;
            foreach (var g0 in menuParts) if (g0 != null) g0.SetActive(true);
            HideOutfitIf3D();
            Destroy(startScreen.gameObject);
            startScreen = null;
        }
    }

    Vector3 camBase;
    bool camBaseSet;

    // الغرض: تُحرَّك الكاميرا حركة خفيفة.
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (!camBaseSet) { camBase = cam.transform.position; camBaseSet = true; }
        float t = Time.time;
        cam.transform.position = camBase + new Vector3(Mathf.Sin(t * 0.25f) * 0.05f, Mathf.Sin(t * 0.33f) * 0.025f, Mathf.Sin(t * 0.2f) * 0.03f);
    }

    // الغرض: تُقرَأ أزرار القائمة.
    void Update()
    {
        var kd = Keyboard.current;
        // غرفة الأونلاين تتحدث لما يدخل أو يطلع أحد
        if (mode == 2 && lobby && root != null && (OnlineSession.PlayerCount != shownPlayers || LooksKey() != shownLooks)) Rebuild();
        // بوت التجربة (F9) للمحرر بس، ما يشتغل في نسخة اللاعبين
        if (Application.isEditor && kd != null && kd.f9Key.wasPressedThisFrame) DemoDirector.Begin();
        if (Application.isEditor && kd != null && kd.f8Key.wasPressedThisFrame && startScreen == null)
        {
            LevelData.UnlockAll = !LevelData.UnlockAll;
            Rebuild();
            Toast(LevelData.UnlockAll ? "Test: all levels unlocked" : "Test: normal unlocks", true);
        }
        if (Application.isEditor && kd != null && kd.f11Key.wasPressedThisFrame && startScreen == null)
        {
            LevelData.SolveAll();
            Rebuild();
            Toast("Test: all levels solved (3 stars)", true);
        }
        if (startScreen != null) { UpdateStart(); return; }
        UpdateTheme();
        QuitFallback();
        var k = Keyboard.current;
        if (k != null)
        {
            if (modal == null && mode == 0 && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) PlayStory();
            if (modal == null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) ChangeSkin(1);
            if (modal == null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) ChangeSkin(-1);
            if (k.escapeKey.wasPressedThisFrame && modal != null) CloseModal();
        }
        if (preview != null)
            preview.rotation = Quaternion.Euler(0f, baseYaw + Mathf.Sin(Time.time * 0.6f) * 22f, 0f);
        if (title != null) title.anchoredPosition = new Vector2(title.anchorMin.x > 0.5f ? 110 - MenuFun.ColumnRight : 110, titleY + Mathf.Sin(Time.time * 1.6f) * 5f);
    }

    // الغرض: تُشغَّل القصة.
    void PlayStory()
    {
        KitchenAudio.Play("serve");
        LevelData.Current = 0;
        if (Application.CanStreamedLevelBeLoaded(introScene)) SceneManager.LoadScene(introScene);
        else LevelData.Play(0);
    }

    // الغرض: تُشغَّل المرحلة المختارة.
    void PlayLevel(int level)
    {
        if (!Unlocked(level)) { KitchenAudio.Play("wrong"); return; }
        KitchenAudio.Play("serve");
        LevelData.Play(level);
    }

    // الغرض: يُحدَّد هل المرحلة مفتوحة.
    bool Unlocked(int level)
    {
        return LevelData.Unlocked(level);
    }

    [System.NonSerialized] ChefSkin.Skin[] defaults;
    ChefSkin.Skin[] Skins { get { if (skin != null && skin.skins != null && skin.skins.Length > 0) return skin.skins; if (defaults == null || defaults.Length == 0) defaults = ChefSkin.DefaultSkins(); return defaults; } }
    int SkinCount { get { return Skins.Length; } }

    // الغرض: يُغيَّر السكن للتالي أو السابق.
    void ChangeSkin(int d)
    {
        if (SkinCount == 0) return;
        SetSkin((ChefSkin.Selected + d + SkinCount) % SkinCount);
    }

    // الغرض: يُختار السكن.
    void SetSkin(int i)
    {
        ChefSkin.Selected = i;
        KitchenAudio.Play("click");
        RefreshSkin();
    }

    // الغرض: تُحدَّث أزرار الألوان.
    Text skinTitle;

    // الغرض: نينا صارت شخصية 3D بألوانها، فنخفي اختيار الملابس.
    void HideOutfitIf3D()
    {
        if (!Nina3D.Available) return;
        if (skinTitle != null) skinTitle.gameObject.SetActive(false);
        if (skinText != null) skinText.gameObject.SetActive(false);
        if (skinDots != null) foreach (var d in skinDots) if (d != null) d.transform.parent.gameObject.SetActive(false);
    }

    void RefreshSkin()
    {
        int i = Mathf.Clamp(ChefSkin.Selected, 0, SkinCount - 1);
        if (skin != null && skin.skins.Length > 0)
        {
            skin.Apply(i);
        }
        var all = Skins;
        if (skinText != null && all != null && i >= 0 && i < all.Length) skinText.text = all[i].name;
        if (skinDots != null)
            for (int d = 0; d < skinDots.Length; d++)
            {
                var ring = skinDots[d].transform.parent.GetComponent<Image>();
                ring.color = d == i ? Ink : new Color(1f, 1f, 1f, 0f);
                skinDots[d].transform.parent.localScale = Vector3.one * (d == i ? 1.15f : 1f);
            }
    }

    // الغرض: زر QUIT يشتغل حتى لو شي مخفي فوقه ماسك الضغطة.
    void QuitFallback()
    {
        var m = Mouse.current;
        if (m == null || modal != null || quitBtn == null || !m.leftButton.wasReleasedThisFrame) return;
        var canvas = quitBtn.GetComponentInParent<Canvas>();
        var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        var pos = m.position.ReadValue();
        if (!RectTransformUtility.RectangleContainsScreenPoint(quitBtn, pos, cam)) return;
        if (EventSystem.current != null)
        {
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pos }, hits);
            Debug.Log("QUIT area clicked, top UI hit: " + (hits.Count > 0 ? hits[0].gameObject.name + " / " + hits[0].gameObject.transform.parent?.name : "none"));
        }
        Quit();
    }

    // الغرض: تُغلَق اللعبة.
    void Quit()
    {
        Debug.Log("Quit pressed");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        OnlineSession.QuitGame();
#endif
    }

    // الغرض: تُبنى القائمة كاملة.
    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        round = KitchenHUD.MakeRounded(64, 24);
        circle = KitchenHUD.MakeRounded(64, 32);
        star = KitchenHUD.MakeStar(128);
        fadeSprite = MakeFade();

        var g = new GameObject("Menu UI");
        var canvas = g.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = g.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        g.AddComponent<GraphicRaycaster>();
        root = g.GetComponent<RectTransform>();
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        var shade = Img(root, fadeSprite, mode == 1 ? new Color(0.02f, 0.02f, 0.07f, 0.85f) : (mode == 2 ? new Color(0.03f, 0.22f, 0.27f, 0.6f) : new Color(0.2f, 0.14f, 0.12f, 0.62f)));
        shade.type = Image.Type.Simple;
        shade.rectTransform.anchorMin = new Vector2(0f, 0f); shade.rectTransform.anchorMax = new Vector2(0f, 1f);
        shade.rectTransform.pivot = new Vector2(0f, 0.5f);
        shade.rectTransform.sizeDelta = new Vector2(1150, 0);

        title = new GameObject("Title", typeof(RectTransform)).GetComponent<RectTransform>();
        title.SetParent(root, false);
        title.anchorMin = title.anchorMax = new Vector2(0f, 1f);
        title.pivot = new Vector2(0f, 1f);
        title.sizeDelta = new Vector2(800, 300);
        var t1 = Label(title, "BLUE ORBIT", 96, Cream, TextAnchor.UpperLeft);
        Shadowed(t1, 6);
        var t2 = Label(title, "KITCHEN", 128, Accent, TextAnchor.UpperLeft);
        t2.fontStyle = FontStyle.Bold;
        t2.rectTransform.offsetMin = new Vector2(90, 0);
        t2.rectTransform.offsetMax = new Vector2(90, -92);
        var t2o = t2.gameObject.AddComponent<Outline>();
        t2o.effectColor = Cream; t2o.effectDistance = new Vector2(4, -4);
        Shadowed(t2, 7);
        // وضع الرعب انلغى: بس القصة والأونلاين
        if (mode == 1) mode = 0;
        string[] tabs = { "STORY", "ONLINE" };
        int[] tabModes = { 0, 2 };
        for (int i = 0; i < tabs.Length; i++)
        {
            int ti = tabModes[i];
            bool on = ti == mode;
            var tb = Button(title, tabs[i], new Vector2(6 + i * 168, -262), new Vector2(156, 50), on ? Accent : new Color(1f, 1f, 1f, 0.16f), new Color(0f, 0f, 0f, on ? 0.25f : 0.1f), 22, () => SwitchMode(ti));
            if (!on) tb.GetChild(0).GetComponent<Text>().color = new Color(1f, 1f, 1f, 0.75f);
        }

        if (mode == 0) BuildStory();
        else BuildOnline();

        var skTitle = Label(root, "OUTFIT", 26, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperLeft);
        Anchor(skTitle.rectTransform, new Vector2(116, -800), new Vector2(300, 34));
        int count = SkinCount;
        skinDots = new Image[count];
        for (int i = 0; i < count; i++)
        {
            int si = i;
            var ring = Panel(root, "SkinRing", new Vector2(0f, 1f), new Vector2(110 + i * 64, -842), new Vector2(54, 54), Color.clear);
            ring.pivot = new Vector2(0f, 1f);
            ring.GetComponent<Image>().sprite = circle;
            var b = ring.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.onClick.AddListener(() => SetSkin(si));
            ring.gameObject.AddComponent<Hover>();
            var dot = Panel(ring, "Dot", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44), Color.white);
            dot.GetComponent<Image>().sprite = circle;
            dot.GetComponent<Image>().raycastTarget = false;
            skinDots[i] = dot.GetComponent<Image>();
            if (i < Skins.Length) skinDots[i].color = Skins[i].apron;
        }
        skinText = Label(root, "Nina", 28, Cream, TextAnchor.UpperLeft);
        Anchor(skinText.rectTransform, new Vector2(116, -910), new Vector2(400, 40));
        skinTitle = skTitle;
        HideOutfitIf3D();

        string[] names = { "HOW TO PLAY", "SETTINGS", "CREDITS", "QUIT" };
        UnityEngine.Events.UnityAction[] acts = { ShowHowTo, ShowSettings, ShowCredits, Quit };
        float[] widths = { 200, 160, 150, 120 };
        float rx = -40;
        for (int i = names.Length - 1; i >= 0; i--)
        {
            bool q = i == names.Length - 1;
            var b = Button(root, names[i], Vector2.zero, new Vector2(widths[i], 54), q ? new Color(1f, 1f, 1f, 0.12f) : new Color(1f, 0.97f, 0.92f, 0.95f), new Color(0f, 0f, 0f, 0.15f), 20, acts[i]);
            b.anchorMin = b.anchorMax = new Vector2(1f, 1f);
            b.pivot = new Vector2(1f, 1f);
            b.anchoredPosition = new Vector2(rx, -36);
            if (!q) b.GetChild(0).GetComponent<Text>().color = Ink;
            else quitBtn = b;
            rx -= widths[i] + 12;
        }

        if (GlassLayout) GlassRelayout();
        UIFonts.Apply(root.gameObject);
    }

    // ===== نسخة التجربة (مشهد MenuTest بس): ترتيب جديد لليسار =====
    // العنوان بالنص فوق، تحته أزرار القصة/الأونلاين كشريط واحد، وكل شي داخل كرت زجاجي كحلي بإطار ذهبي.
    static bool GlassLayout { get { return SceneManager.GetActiveScene().name == "MenuTest"; } }

    static readonly Color GlassGold = new Color(1f, 0.83f, 0.52f);
    static Sprite frameSprite;
    float titleY = -70f;

    // الغرض: صورة إطار (حدود بس، النص فاضي) بزوايا دائرية.
    static Sprite MakeFrame(int size, int radius, float width)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float h = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + 0.5f - h) - (h - radius), py = Mathf.Abs(y + 0.5f - h) - (h - radius);
                float d = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude + Mathf.Min(Mathf.Max(px, py), 0f) - radius;
                float a = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + width + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    void GlassRelayout()
    {
        const float colX = 110f, colW = 420f, dy = -50f;
        // نحسب طول العمود، وبعدين ننزله بحيث الكرت يصير بنص الشاشة تقريباً
        float bottom0 = -600f;
        var col = new System.Collections.Generic.List<RectTransform>();
        foreach (Transform c in root)
        {
            var rt = c as RectTransform;
            if (rt == null || rt == title) continue;
            if (rt.anchorMin == new Vector2(0f, 1f) && rt.anchorMax == new Vector2(0f, 1f))
            {
                col.Add(rt);
                if (c.gameObject.activeSelf) bottom0 = Mathf.Min(bottom0, rt.anchoredPosition.y - rt.sizeDelta.y * rt.pivot.y);
            }
        }
        float cardH = -dy - bottom0 + 20f;
        float shift = Mathf.Max(0f, (1080f - cardH) * 0.5f - 44f);
        foreach (var rt in col) rt.anchoredPosition += new Vector2(0f, dy - shift);
        titleY = -70f - shift;
        // الكرت الزجاجي ورا العمود (طوله على قد اللي فيه)
        float top = -44f - shift;
        var card = Panel(root, "GlassCard", new Vector2(0f, 1f), new Vector2(colX - 34f, top), new Vector2(colW + 68f, cardH), new Color(0.09f, 0.1f, 0.24f, 0.55f));
        card.pivot = new Vector2(0f, 1f);
        card.GetComponent<Image>().raycastTarget = false;
        card.SetSiblingIndex(1);
        // إطار ذهبي رفيع حوالين الكرت
        if (frameSprite == null) frameSprite = MakeFrame(64, 24, 2.5f);
        var fr = new GameObject("GoldFrame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fr.transform.SetParent(card, false);
        fr.rectTransform.anchorMin = Vector2.zero; fr.rectTransform.anchorMax = Vector2.one; fr.rectTransform.sizeDelta = Vector2.zero;
        fr.sprite = frameSprite; fr.type = Image.Type.Sliced;
        fr.color = new Color(GlassGold.r, GlassGold.g, GlassGold.b, 0.7f);
        fr.raycastTarget = false;
        // خط ذهبي رفيع يفصل العنوان عن الأزرار
        var line = Panel(card, "GoldLine", new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(colW - 40f, 3f), new Color(GlassGold.r, GlassGold.g, GlassGold.b, 0.5f));
        line.GetComponent<Image>().sprite = null; line.GetComponent<Image>().raycastTarget = false;
        // نجمة صغيرة بنص الخط
        var st = Img(card, star, GlassGold);
        st.rectTransform.anchorMin = st.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        st.rectTransform.sizeDelta = new Vector2(26f, 26f);
        st.rectTransform.anchoredPosition = new Vector2(0f, -340f);

        // العنوان: بالنص وأصغر شوي
        title.sizeDelta = new Vector2(colW, 300f);
        Text t1 = null, t2 = null;
        var tabs = new System.Collections.Generic.List<RectTransform>();
        foreach (Transform c in title)
        {
            var tx = c.GetComponent<Text>();
            if (tx != null) { if (t1 == null) t1 = tx; else if (t2 == null) t2 = tx; }
            else if (c.GetComponent<UnityEngine.UI.Button>() != null) tabs.Add((RectTransform)c);
        }
        if (t1 != null)
        {
            t1.fontSize = 70; t1.alignment = TextAnchor.UpperCenter;
            t1.rectTransform.offsetMin = new Vector2(0f, 0f); t1.rectTransform.offsetMax = new Vector2(0f, -6f);
        }
        if (t2 != null)
        {
            t2.fontSize = 88; t2.alignment = TextAnchor.UpperCenter;
            t2.rectTransform.offsetMin = new Vector2(0f, 0f); t2.rectTransform.offsetMax = new Vector2(0f, -78f);
        }
        // شريط القصة/الأونلاين: قطعة وحدة مقسومة نصين
        var bar = Panel(title, "TabBar", new Vector2(0f, 1f), new Vector2(0f, -226f), new Vector2(colW, 62f), new Color(1f, 1f, 1f, 0.1f));
        bar.pivot = new Vector2(0f, 1f);
        bar.GetComponent<Image>().raycastTarget = false;
        bar.SetAsFirstSibling();
        for (int i = 0; i < tabs.Count; i++)
        {
            tabs[i].anchoredPosition = new Vector2(5f + i * (colW * 0.5f), -231f);
            tabs[i].sizeDelta = new Vector2(colW * 0.5f - 10f, 52f);
        }
    }

    RectTransform modal;

    // الغرض: تُغلَق النافذة المفتوحة.
    void CloseModal()
    {
        if (modal != null) Destroy(modal.gameObject);
        modal = null;
        KitchenAudio.Play("click");
    }

    // الغرض: تُفتَح نافذة جديدة.
    RectTransform OpenModal(string head, float h, float w = 900f)
    {
        if (modal != null) Destroy(modal.gameObject);
        KitchenAudio.Play("click");
        modal = Panel(root, "Modal", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.04f, 0.6f));
        modal.anchorMin = Vector2.zero; modal.anchorMax = Vector2.one; modal.sizeDelta = Vector2.zero;
        modal.GetComponent<Image>().sprite = null;
        modal.GetComponent<Image>().raycastTarget = true;
        var card = Panel(modal, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h), Cream);
        var sh = card.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.4f); sh.effectDistance = new Vector2(8, -12);
        var band = new GameObject("Band", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        band.rectTransform.SetParent(card, false);
        band.rectTransform.anchorMin = new Vector2(0f, 1f); band.rectTransform.anchorMax = new Vector2(1f, 1f);
        band.rectTransform.pivot = new Vector2(0.5f, 1f);
        band.rectTransform.sizeDelta = new Vector2(-24, 110);
        band.rectTransform.anchoredPosition = new Vector2(0, -12);
        band.texture = PatternArt.Get();
        band.uvRect = new Rect(0f, 0f, (w - 24f) / 300f, 110f / 300f);
        band.raycastTarget = false;
        var tag = Panel(card, "Head", new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(380, 60), Cream);
        var ht = Label(tag, head, 34, Ink, TextAnchor.MiddleCenter);
        var x = Button(card, "X", new Vector2(0, 0), new Vector2(54, 54), Pink, PinkDark, 26, CloseModal);
        x.anchorMin = x.anchorMax = new Vector2(1f, 1f);
        x.pivot = new Vector2(1f, 1f);
        x.anchoredPosition = new Vector2(-20, -20);
        var close = Label(card, "Esc  Close", 18, Grey, TextAnchor.LowerCenter);
        close.fontStyle = FontStyle.Normal;
        close.rectTransform.offsetMin = new Vector2(0, 14);
        return card;
    }

    // الغرض: يُضاف نص طويل للنافذة.
    Text Body(RectTransform card, string text, float top, int size = 24)
    {
        var t = Label(card, text, size, new Color(0.3f, 0.25f, 0.21f), TextAnchor.UpperLeft);
        t.fontStyle = FontStyle.Normal;
        t.supportRichText = true;
        t.lineSpacing = 1.25f;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.rectTransform.offsetMin = new Vector2(60, 40);
        t.rectTransform.offsetMax = new Vector2(-60, -top);
        return t;
    }

    static readonly string[] ChapterNames = { "Chapter 1 · Home Kitchen", "Chapter 2 · The Food Truck", "Chapter 3 · The Restaurant" };
    static readonly string[] ChapterPlaces = { "Cooking for the family", "Grandma's old truck on the road", "Nina's own restaurant" };

    // الغرض: تُعرَض صفحة المراحل مقسّمة على الفصول.
    void ShowLevels()
    {
        var c = OpenModal("LEVELS", 900, 1560);
        float y = -160;
        for (int ch = 0; ch < 3; ch++)
        {
            int count = LevelData.ChapterLast[ch] - LevelData.ChapterFirst[ch] + 1;
            int perLine = Mathf.Min(count, 10), lines = (count + 9) / 10;
            float rowH = 180f + 130f * (lines - 1);
            if (!ChapterOpen(ch))
            {
                var lockRow = Panel(c, "ChapterLocked", new Vector2(0f, 1f), new Vector2(40, y), new Vector2(1480, 180), new Color(0.24f, 0.19f, 0.17f, 0.92f));
                lockRow.pivot = new Vector2(0f, 1f);
                var ln = Label(lockRow, "Chapter " + (ch + 1) + " · ???", 28, Cream, TextAnchor.UpperLeft);
                ln.rectTransform.offsetMin = new Vector2(28, 0); ln.rectTransform.offsetMax = new Vector2(0, -28);
                var lh = Label(lockRow, "Finish Chapter " + ch + " to find out what happens next...", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft);
                lh.fontStyle = FontStyle.Normal;
                lh.rectTransform.offsetMin = new Vector2(28, 0); lh.rectTransform.offsetMax = new Vector2(0, -74);
                Panel(lockRow, "Shackle", new Vector2(0.5f, 0.5f), new Vector2(234, 28), new Vector2(74, 84), Gold);
                Panel(lockRow, "ShackleHole", new Vector2(0.5f, 0.5f), new Vector2(234, 22), new Vector2(46, 64), new Color(0.24f, 0.19f, 0.17f, 1f));
                var body = Panel(lockRow, "LockBody", new Vector2(0.5f, 0.5f), new Vector2(234, -22), new Vector2(110, 84), Gold);
                var q = Label(body, "?", 46, new Color(0.24f, 0.19f, 0.17f), TextAnchor.MiddleCenter);
                for (int d = 0; d < 6; d++)
                {
                    var dd = Panel(lockRow, "Mystery", new Vector2(0.5f, 0.5f), new Vector2(-170 + d * 34 - 40, -50), new Vector2(18, 18), new Color(1f, 1f, 1f, 0.12f + d * 0.03f));
                    dd.GetComponent<Image>().sprite = circle;
                    dd.GetComponent<Image>().type = Image.Type.Simple;
                }
                y -= 180f + 12f;
                continue;
            }
            var row = Panel(c, "Chapter", new Vector2(0f, 1f), new Vector2(40, y), new Vector2(1480, rowH), new Color(1f, 1f, 1f, 0.55f));
            row.pivot = new Vector2(0f, 1f);
            int got = 0, have = 0;
            for (int n = LevelData.ChapterFirst[ch]; n <= LevelData.ChapterLast[ch]; n++) { int li = IndexOf(n); if (li >= 0) { have++; got += LevelData.Stars(li); } }
            var nm = Label(row, ChapterNames[ch], 24, Ink, TextAnchor.UpperLeft);
            nm.rectTransform.offsetMin = new Vector2(28, 0); nm.rectTransform.offsetMax = new Vector2(0, -26);
            var pl = Label(row, ChapterPlaces[ch], 19, Grey, TextAnchor.UpperLeft);
            pl.fontStyle = FontStyle.Normal;
            pl.rectTransform.offsetMin = new Vector2(28, 0); pl.rectTransform.offsetMax = new Vector2(0, -66);
            if (have > 0)
            {
                var si = Img(row, star, Gold);
                si.rectTransform.anchorMin = si.rectTransform.anchorMax = new Vector2(0f, 1f);
                si.rectTransform.pivot = new Vector2(0f, 1f);
                si.rectTransform.sizeDelta = new Vector2(30, 30);
                si.rectTransform.anchoredPosition = new Vector2(28, -112);
                var st = Label(row, got + " / " + (have * 3), 22, Ink, TextAnchor.UpperLeft);
                st.rectTransform.offsetMin = new Vector2(66, 0); st.rectTransform.offsetMax = new Vector2(0, -114);
            }
            else
            {
                var soon = Panel(row, "Soon", new Vector2(0f, 1f), new Vector2(28, -108), new Vector2(180, 38), Gold);
                soon.pivot = new Vector2(0f, 1f);
                Label(soon, "COMING SOON", 18, Ink, TextAnchor.MiddleCenter);
            }
            y -= rowH + 12f;
            float gap = Mathf.Min(150f, 1050f / perLine), size = Mathf.Min(88f, gap - 12f), ss = Mathf.Min(26f, (size - 4f) / 3f);
            for (int k = 0; k < count; k++)
            {
                int n = LevelData.ChapterFirst[ch] + k;
                float lx = 410 + (k % 10) * gap, ly = -130f * (k / 10);
                int li = IndexOf(n);
                bool exists = li >= 0, open = exists && Unlocked(li), final = k == count - 1;
                Color fill = !exists ? new Color(0f, 0f, 0f, 0.08f) : (!open ? Grey : (final ? PinkDark : Pink));
                var dot = Panel(row, "Level", new Vector2(0f, 1f), new Vector2(lx, ly - 30), new Vector2(size, size), fill);
                dot.pivot = new Vector2(0f, 1f);
                dot.GetComponent<Image>().sprite = circle;
                dot.GetComponent<Image>().type = Image.Type.Simple;
                if (final)
                {
                    var o = dot.gameObject.AddComponent<Outline>();
                    o.effectColor = exists ? Gold : new Color(0f, 0f, 0f, 0.15f);
                    o.effectDistance = new Vector2(4, -4);
                }
                if (exists)
                {
                    var btn = dot.gameObject.AddComponent<UnityEngine.UI.Button>();
                    int pick = li;
                    btn.onClick.AddListener(() => PlayLevel(pick));
                    dot.gameObject.AddComponent<Hover>();
                }
                Label(dot, n.ToString(), size < 80 ? 28 : 34, exists ? Color.white : new Color(0f, 0f, 0f, 0.25f), TextAnchor.MiddleCenter);
                if (exists && !open)
                {
                    var lk = Label(dot, "LOCKED", 13, new Color(1f, 1f, 1f, 0.9f), TextAnchor.LowerCenter);
                    lk.rectTransform.offsetMin = new Vector2(0, 12);
                }
                if (!exists)
                {
                    int si2 = n - LevelData.ChapterFirst[2];
                    if (ch == 2 && si2 >= 0 && si2 < LevelData.SoonNames.Length)
                    {
                        var sn = Label(row, LevelData.SoonNames[si2], 12, new Color(0f, 0f, 0f, 0.35f), TextAnchor.UpperCenter);
                        sn.fontStyle = FontStyle.Normal;
                        sn.horizontalOverflow = HorizontalWrapMode.Wrap;
                        sn.rectTransform.anchorMin = sn.rectTransform.anchorMax = new Vector2(0f, 1f);
                        sn.rectTransform.pivot = new Vector2(0.5f, 1f);
                        sn.rectTransform.sizeDelta = new Vector2(gap - 4, 34);
                        sn.rectTransform.anchoredPosition = new Vector2(lx + size * 0.5f, ly - 124);
                    }
                    continue;
                }
                int stars = LevelData.Stars(li);
                for (int s2 = 0; s2 < 3; s2++)
                {
                    var im = Img(row, star, s2 < stars ? Gold : new Color(0.82f, 0.77f, 0.7f));
                    im.rectTransform.anchorMin = im.rectTransform.anchorMax = new Vector2(0f, 1f);
                    im.rectTransform.pivot = new Vector2(0f, 1f);
                    im.rectTransform.sizeDelta = new Vector2(ss, ss);
                    im.rectTransform.anchoredPosition = new Vector2(lx + (size - ss * 3f - 2f) * 0.5f + s2 * (ss + 1f), ly - 126);
                }
            }
        }
        UIFonts.Apply(modal.gameObject);
    }

    // الغرض: يُحدَّد هل الفصل مفتوح (نجمة في آخر مرحلة من الفصل اللي قبله).
    static bool ChapterOpen(int ch)
    {
        if (ch == 0 || LevelData.UnlockAll) return true;
        int li = IndexOf(LevelData.ChapterLast[ch - 1]);
        return li >= 0 && LevelData.Stars(li) > 0;
    }

    // الغرض: يُرجَع ترتيب المرحلة في القائمة من رقمها، أو -1 إذا ما انبنت.
    static int IndexOf(int number)
    {
        for (int i = 0; i < LevelData.Levels.Length; i++) if (LevelData.Levels[i].number == number) return i;
        return -1;
    }

    // ===== جو كل طور: يتغير المشهد نفسه وراء القائمة =====
    int theme;
    Light[] themeLights;
    float[] baseIntensity;
    Color[] baseColor;
    UnityEngine.Rendering.AmbientMode baseAmbientMode;
    Color baseAmbient;
    float baseAmbientIntensity;
    bool baseFog;
    Color baseFogColor;
    float baseFogDensity;
    FogMode baseFogMode;
    float flickerT = 3f, flickerEnd;

    // الغرض: يُغيَّر جو المشهد والموسيقى حسب الطور (0 عادي، 1 رعب، 2 أونلاين).
    void SetTheme(int t)
    {
        if (t == theme) return;
        if (theme == 0)
        {
            themeLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            baseIntensity = new float[themeLights.Length];
            baseColor = new Color[themeLights.Length];
            for (int i = 0; i < themeLights.Length; i++) { baseIntensity[i] = themeLights[i].intensity; baseColor[i] = themeLights[i].color; }
            baseAmbientMode = RenderSettings.ambientMode;
            baseAmbient = RenderSettings.ambientLight;
            baseAmbientIntensity = RenderSettings.ambientIntensity;
            baseFog = RenderSettings.fog; baseFogColor = RenderSettings.fogColor; baseFogDensity = RenderSettings.fogDensity; baseFogMode = RenderSettings.fogMode;
        }
        theme = t;
        for (int i = 0; themeLights != null && i < themeLights.Length; i++)
        {
            if (themeLights[i] == null) continue;
            themeLights[i].intensity = baseIntensity[i];
            themeLights[i].color = baseColor[i];
        }
        RenderSettings.ambientMode = baseAmbientMode;
        RenderSettings.ambientLight = baseAmbient;
        RenderSettings.ambientIntensity = baseAmbientIntensity;
        RenderSettings.fog = baseFog; RenderSettings.fogColor = baseFogColor; RenderSettings.fogDensity = baseFogDensity; RenderSettings.fogMode = baseFogMode;
        if (t == 2) KitchenAudio.Music("music");
        else KitchenAudio.Music("menu");
    }

    // الغرض: تُخفَّت الأنوار وتصير زرقاء باردة بقوة معيّنة.
    void ApplyNight(float k)
    {
        for (int i = 0; themeLights != null && i < themeLights.Length; i++)
        {
            var l = themeLights[i];
            if (l == null) continue;
            bool sun = l.type == LightType.Directional;
            l.intensity = baseIntensity[i] * (sun ? 0.12f : 0.35f) * k;
            l.color = sun ? new Color(0.45f, 0.52f, 0.9f) : new Color(1f, 0.78f, 0.5f);
        }
    }

    // الغرض: النور يرمش أحياناً في طور الرعب، كأن شي قريب.
    void UpdateTheme()
    {
        if (theme != 1) return;
        float now = Time.unscaledTime;
        if (flickerEnd > now)
        {
            ApplyNight(Mathf.PerlinNoise(now * 25f, 0.3f) < 0.5f ? 0.15f : 1f);
            if (flickerEnd - now < 0.02f) ApplyNight(1f);
            return;
        }
        flickerT -= Time.unscaledDeltaTime;
        if (flickerT <= 0f)
        {
            flickerEnd = now + Random.Range(0.25f, 0.6f);
            flickerT = Random.Range(4f, 9f);
            KitchenAudio.Play("flicker", 0.6f);
        }
        else ApplyNight(1f);
    }

    // الغرض: يُرجَع المشهد لجوه الأصلي لو انقفلت الصفحة.
    void OnDisable() { SetTheme(0); }

    // ===== الأطوار في نفس الصفحة الرئيسية =====
    static int mode;
    // الغرض: الطور الحالي (0 قصة، 2 أونلاين) عشان الكوكب يعرف وش يعرض.
    public static int Mode { get { return mode; } }
    bool lobby;
    string lobbyCode;

    Color Accent { get { return mode == 1 ? new Color(0.86f, 0.22f, 0.3f) : (mode == 2 ? OnlineTeal : Pink); } }
    Color AccentDark { get { return mode == 1 ? new Color(0.45f, 0.08f, 0.14f) : (mode == 2 ? new Color(0.1f, 0.35f, 0.4f) : PinkDark); } }

    // الغرض: يُبدَّل الطور، وتُعاد الصفحة بألوانه وجوه وموسيقاه.
    void SwitchMode(int m)
    {
        if (m == mode) return;
        mode = m;
        lobby = false;
        KitchenAudio.Play("click");
        Rebuild();
        SetTheme(m);
    }

    // الغرض: تُعاد بناء الصفحة الرئيسية.
    void Rebuild()
    {
        // لو المشهد تغير (مثلاً دخلنا مرحلة الأونلاين قبل ما يخلص الاتصال) ما نبني شي
        if (this == null || root == null) return;
        if (modal != null) { Destroy(modal.gameObject); modal = null; }
        Destroy(root.gameObject);
        Build();
        RefreshSkin();
    }

    // الغرض: يُبنى قسم القصة: لعب ومراحل.
    void BuildStory()
    {
        playBtn = ModeButton("PLAY", "Start Nina's story", -404, 100, Pink, PinkDark, 50, PlayStory);
        var lvBtn = Button(root, "LEVELS", new Vector2(110, -522), new Vector2(420, 70), Cream, new Color(0f, 0f, 0f, 0.15f), 30, ShowLevels);
        var lvt = lvBtn.GetChild(0).GetComponent<Text>();
        lvt.color = Ink;
        lvt.text = "LEVELS   <size=20>" + LevelData.TotalStars() + " / " + (LevelData.Levels.Length * 3) + " stars</size>";
        lvt.supportRichText = true;
        var info = Label(root, "30 levels  ·  3 chapters", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft);
        info.fontStyle = FontStyle.Normal;
        Anchor(info.rectTransform, new Vector2(116, -610), new Vector2(420, 30));
    }

    // الغرض: يُبنى قسم الأونلاين: إنشاء غرفة أو دخول بكود، وغرفة الانتظار.
    void BuildOnline()
    {
        if (lobby) { BuildLobby(); return; }
        ModeButton("CREATE ROOM", OnlineSession.Busy ? "Connecting..." : "Get a code for your friends", -404, 96, OnlineTeal, AccentDark, 40, () =>
        {
            if (OnlineSession.Busy) return;
            KitchenAudio.Play("click");
            Toast("Creating room...", true);
            OnlineSession.Create(err => Toast(err), () => { lobby = true; KitchenAudio.Play("serve", 0.6f); Rebuild(); });
        });
        var or = Label(root, "OR JOIN WITH A CODE", 20, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperLeft);
        Anchor(or.rectTransform, new Vector2(116, -518), new Vector2(420, 30));
        var box = Panel(root, "CodeBox", new Vector2(0f, 1f), new Vector2(110, -552), new Vector2(250, 76), Color.white);
        box.pivot = new Vector2(0f, 1f);
        var input = box.gameObject.AddComponent<InputField>();
        var txt = Label(box, "", 38, Ink, TextAnchor.MiddleCenter);
        txt.supportRichText = false;
        var ph = Label(box, "CODE", 34, new Color(0.75f, 0.72f, 0.68f), TextAnchor.MiddleCenter);
        ph.fontStyle = FontStyle.Normal;
        input.targetGraphic = box.GetComponent<Image>();
        input.textComponent = txt;
        input.placeholder = ph;
        input.characterLimit = 8;
        input.contentType = InputField.ContentType.Alphanumeric;
        input.onValueChanged.AddListener(v => { if (v != v.ToUpper()) input.text = v.ToUpper(); });
        Button(root, "JOIN", new Vector2(372, -552), new Vector2(158, 76), Cream, new Color(0f, 0f, 0f, 0.15f), 30, () =>
        {
            if (input.text.Length < 6) Toast("Type the room code");
            else if (!OnlineSession.Busy)
            {
                Toast("Joining...", true);
                OnlineSession.Join(input.text, err => Toast(err), () => { lobby = true; KitchenAudio.Play("serve", 0.6f); Rebuild(); });
            }
        }).GetChild(0).GetComponent<Text>().color = Ink;
        var info = Label(root, "2 - 4 players  ·  different devices", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.UpperLeft);
        info.fontStyle = FontStyle.Normal;
        Anchor(info.rectTransform, new Vector2(116, -650), new Vector2(420, 30));
    }

    // الغرض: تُبنى غرفة الانتظار مكان الأزرار (شكلها فقط لين ينبني الأونلاين).
    void BuildLobby()
    {
        int count = OnlineSession.PlayerCount;
        shownPlayers = count;
        shownLooks = LooksKey();
        bool host = OnlineSession.IsHost;
        var cp = Panel(root, "Code", new Vector2(0f, 1f), new Vector2(110, -400), new Vector2(420, 64), Ink);
        cp.pivot = new Vector2(0f, 1f);
        var ct = Label(cp, "ROOM  <color=#FFD54F>" + OnlineSession.Code + "</color>", 30, Cream, TextAnchor.MiddleCenter);
        ct.supportRichText = true;
        for (int i = 0; i < 4; i++)
        {
            bool filled = i < count;
            bool me = host ? i == 0 : i == count - 1;
            var slot = Panel(root, "Player", new Vector2(0f, 1f), new Vector2(110 + i * 107, -478), new Vector2(98, 128), filled ? Cream : new Color(1f, 1f, 1f, 0.14f));
            slot.pivot = new Vector2(0f, 1f);
            int lk = filled ? NetPlayer.LookOfSlot(i) : 0;
            if (filled && me) lk = NetPlayer.MyLook;
            var av = Panel(slot, "Avatar", new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(64, 64), filled ? Color.Lerp(Skin3D.OnlineColors[lk], Color.white, 0.55f) : new Color(1f, 1f, 1f, 0.12f));
            av.pivot = new Vector2(0.5f, 1f);
            av.GetComponent<Image>().sprite = circle; av.GetComponent<Image>().type = Image.Type.Simple;
            if (filled)
            {
                // صورة 3D حية لشخصية اللاعبة
                var ri = new GameObject("Char3D", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                ri.transform.SetParent(slot, false);
                var rr = ri.rectTransform;
                rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 1f);
                rr.pivot = new Vector2(0.5f, 1f);
                rr.anchoredPosition = new Vector2(0, 4);
                rr.sizeDelta = new Vector2(96, 96);
                ri.texture = CharPreview.Get(i, lk);
                ri.raycastTarget = false;
                var tagP = Label(slot, "P" + (i + 1), 13, Ink, TextAnchor.UpperLeft);
                tagP.rectTransform.offsetMin = new Vector2(6, 0); tagP.rectTransform.offsetMax = new Vector2(0, -4);
            }
            else Label(av, "?", 24, Color.white, TextAnchor.MiddleCenter);
            var nm = Label(slot, filled ? (me ? "You" : "Player " + (i + 1)) : "Waiting", 17, filled ? Ink : new Color(1f, 1f, 1f, 0.6f), TextAnchor.LowerCenter);
            nm.rectTransform.offsetMin = new Vector2(0, 26);
            if (!filled) nm.fontStyle = FontStyle.Italic;
            var tg = Label(slot, filled && i == 0 ? "HOST" : "", 13, Accent, TextAnchor.LowerCenter);
            tg.rectTransform.offsetMin = new Vector2(0, 8);
        }
        RectTransform rb;
        if (host)
            rb = ModeButton("START", count > 1 ? "Everyone in? Let's cook!" : "Send the code to a friend", -624, 86, Pink, PinkDark, 40, () => { var why = OnlineSession.StartGame(); if (why == null) KitchenAudio.Play("serve", 0.6f); else Toast(why); });
        else
            rb = ModeButton("READY", "Waiting for the host to start...", -624, 86, new Color(0.55f, 0.55f, 0.6f), new Color(0f, 0f, 0f, 0.2f), 40, () => Toast("The host starts the game"));
        rb.sizeDelta = new Vector2(270, 86);
        BuildLevelPicker(host);
        BuildLookPicker();
        Button(root, "BACK", new Vector2(392, -624), new Vector2(138, 86), new Color(1f, 1f, 1f, 0.2f), new Color(0f, 0f, 0f, 0.15f), 26, () => { OnlineSession.Leave(); lobby = false; KitchenAudio.Play("click"); Rebuild(); });
    }

    int shownPlayers = -1;
    string shownLooks = "";

    // الغرض: مختصر شخصيات كل اللاعبات (لو تغيرت وحدة نحدّث الصور).
    string LooksKey()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < OnlineSession.PlayerCount; i++) sb.Append(NetPlayer.LookOfSlot(i));
        sb.Append('|').Append(NetPlayer.MyLook);
        return sb.ToString();
    }

    // الغرض: اختيار مرحلة الأونلاين (صاحبة الغرفة تختار بالأسهم، والباقي يشوفون بس).
    void BuildLevelPicker(bool host)
    {
        int n = LevelData.OnlineLevels.Length;
        int pick = Mathf.Clamp(LevelData.OnlinePick, 0, n - 1);
        var lv = LevelData.OnlineLevels[pick];
        bool open = LevelData.OnlineUnlocked(pick);
        int st = LevelData.OnlineStars(pick);
        var bg = Panel(root, "LevelPick", new Vector2(0f, 1f), new Vector2(110, -726), new Vector2(420, 74), Ink);
        bg.pivot = new Vector2(0f, 1f);
        string stars = "<color=#FFD54F>STARS " + st + " / 3</color>";
        string line = host
            ? (open ? "ONLINE " + (pick + 1) + " · " + lv.name.ToUpper() + "\n" + stars : "ONLINE " + (pick + 1) + " · LOCKED\nGet a star in level " + pick + " first")
            : "The host picks the level";
        var t = Label(bg, line, 20, Cream, TextAnchor.MiddleCenter);
        t.supportRichText = true;
        if (!host) return;
        Button(root, "<", new Vector2(110, -726), new Vector2(60, 74), new Color(1f, 1f, 1f, 0.22f), new Color(0f, 0f, 0f, 0.15f), 30, () =>
        { LevelData.OnlinePick = (pick + n - 1) % n; KitchenAudio.Play("click"); Rebuild(); });
        Button(root, ">", new Vector2(470, -726), new Vector2(60, 74), new Color(1f, 1f, 1f, 0.22f), new Color(0f, 0f, 0f, 0.15f), 30, () =>
        { LevelData.OnlinePick = (pick + 1) % n; KitchenAudio.Play("click"); Rebuild(); });
    }

    // الغرض: كل لاعبة تختار شخصيتها بالأونلاين: نينا أو وحدة من الطباخات الملونات.
    void BuildLookPicker()
    {
        int n = Skin3D.OnlineIds.Length;
        int mine = NetPlayer.MyLook;
        // الشخصية اللي اخترتها تطلع كبيرة فوق الكوكب (MenuFun)، وهنا بس الأزرار
        for (int i = 0; i < n; i++)
        {
            int k = i;
            bool have = i == 0 || Skin3D.Prefab(Skin3D.OnlineIds[i]) != null;
            if (!have) continue;
            Color c = Skin3D.OnlineColors[i];
            bool sel = i == mine;
            // شخصية مأخوذة (وحدة ثانية بالغرفة لابستها) ما تنختار
            bool taken = !sel && OnlineSession.InRoom && NetPlayer.LookTakenByOther(i);
            var bt = Button(root, taken ? "TAKEN" : Skin3D.OnlineNames[i], new Vector2(110 + i * 85, sel ? -806 : -812), new Vector2(80, sel ? 70 : 58),
                taken ? new Color(0.4f, 0.4f, 0.5f, 0.6f) : (sel ? c : Color.Lerp(c, Color.white, 0.35f)), new Color(0f, 0f, 0f, 0.18f), 13, () =>
                {
                    if (OnlineSession.InRoom && NetPlayer.LookTakenByOther(k)) { Toast("Another player already has this chef"); return; }
                    NetPlayer.MyLook = k; KitchenAudio.Play("click"); Rebuild();
                });
            if (taken) { var bb = bt.GetComponent<UnityEngine.UI.Button>(); if (bb != null) bb.interactable = false; }
        }
    }

    // الغرض: يُصنَع زر طور كبير مع سطر وصف تحته.
    RectTransform ModeButton(string name, string sub, float y, float h, Color c, Color shadow, int size, UnityEngine.Events.UnityAction act)
    {
        var b = Button(root, name, new Vector2(110, y), new Vector2(420, h), c, shadow, size, act);
        var st = Label(b, sub, 17, new Color(1f, 1f, 1f, 0.85f), TextAnchor.LowerCenter);
        st.fontStyle = FontStyle.Normal;
        st.rectTransform.offsetMin = new Vector2(0, 8);
        b.GetChild(0).GetComponent<RectTransform>().offsetMin = new Vector2(0, 16);
        return b;
    }

    // الغرض: تُعرَض رسالة صغيرة تختفي بعد ثانيتين.
    void Toast(string msg, bool good = false)
    {
        KitchenAudio.Play(good ? "serve" : "wrong", 0.6f);
        var t = Panel(root, "Toast", new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(620, 70), Ink);
        t.pivot = new Vector2(0.5f, 0f);
        Label(t, msg, 24, Cream, TextAnchor.MiddleCenter);
        UIFonts.Apply(t.gameObject);
        Destroy(t.gameObject, 2f);
    }




    static readonly Color[] PlayerColors = { new Color(1f, 0.45f, 0.62f), new Color(0.42f, 0.62f, 0.86f), new Color(0.46f, 0.69f, 0.25f), new Color(0.6f, 0.48f, 0.92f) };

    // الغرض: يُرجَع لون ملابس اللاعب المختار.
    Color MyColor()
    {
        int i = ChefSkin.Selected;
        return i >= 0 && i < Skins.Length ? Skins[i].apron : PlayerColors[0];
    }


    // الغرض: تُعرَض نافذة طريقة اللعب.
    void ShowHowTo()
    {
        var c = OpenModal("HOW TO PLAY", 700);
        Body(c, "<b>1.</b>  Check the order tickets at the top left.\n" +
                "<b>2.</b>  Grab ingredients from the crates with <b>[E]</b>.\n" +
                "<b>3.</b>  Chop them on the cutting board: hold <b>[Space]</b>.\n" +
                "<b>4.</b>  Put raw meat on the grill. Take it off when it's brown, before it burns!\n" +
                "<b>5.</b>  Take a plate and put everything on it with <b>[E]</b>.\n" +
                "<b>6.</b>  Serve it before the ticket runs out. Faster = more points!\n\n" +
                "<color=#E0607E><b>Move</b></color> WASD    <color=#E0607E><b>Dash</b></color> Shift    <color=#E0607E><b>Recipes</b></color> H    <color=#E0607E><b>Trash</b></color> drop it in the bin", 150);
        UIFonts.Apply(modal.gameObject);
    }

    // الغرض: تُعرَض نافذة الوصفات.
    void ShowRecipes()
    {
        Recipe[] all = { OrderManager.Salad, OrderManager.CheeseSalad, OrderManager.Sandwich, OrderManager.Burger, OrderManager.Cheeseburger };
        var c = OpenModal("RECIPES", 860);
        var sb = new System.Text.StringBuilder();
        foreach (var r in all)
        {
            sb.Append("<color=#E0607E><b>" + r.name + "</b></color>   <size=18>(" + r.points + " pts)</size>\n");
            sb.Append("<size=20>" + string.Join("    ", KitchenHUD.Steps(r)) + "</size>\n\n");
        }
        Body(c, sb.ToString(), 150, 24);
        UIFonts.Apply(modal.gameObject);
    }

    // الغرض: تُعرَض نافذة الإعدادات.
    void ShowSettings()
    {
        var c = OpenModal("SETTINGS", 560);
        VolumeRow(c, "Music", -180, () => KitchenAudio.MusicVolume, v => KitchenAudio.SetVolumes(v, KitchenAudio.SfxVolume));
        VolumeRow(c, "Sounds", -270, () => KitchenAudio.SfxVolume, v => KitchenAudio.SetVolumes(KitchenAudio.MusicVolume, v));
        RectTransform fs = null;
        bool fsOn = Screen.fullScreen;
        fs = Button(c, fsOn ? "Fullscreen: ON" : "Fullscreen: OFF", new Vector2(60, -350), new Vector2(330, 64), Blue, new Color(0.3f, 0.45f, 0.65f), 24, () =>
        {
            fsOn = !fsOn;
            Screen.fullScreen = fsOn;
            fs.GetChild(0).GetComponent<Text>().text = fsOn ? "Fullscreen: ON" : "Fullscreen: OFF";
        });
        Button(c, "Reset progress", new Vector2(510, -350), new Vector2(330, 64), new Color(0.55f, 0.5f, 0.47f), new Color(0.35f, 0.32f, 0.3f), 24, () =>
        {
            foreach (var sc0 in levelScenes) PlayerPrefs.DeleteKey("Stars_" + sc0);
            for (int li = 0; li < LevelData.Levels.Length; li++) PlayerPrefs.DeleteKey(LevelData.Key(li));
            PlayerPrefs.Save();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
        UIFonts.Apply(modal.gameObject);
    }

    // الغرض: يُصنَع سطر التحكم بالصوت.
    void VolumeRow(RectTransform c, string name, float y, System.Func<float> get, System.Action<float> set)
    {
        var l = Label(c, name, 28, Ink, TextAnchor.MiddleLeft);
        Anchor(l.rectTransform, new Vector2(60, y), new Vector2(200, 64));
        var barBg = Panel(c, "Bar", new Vector2(0f, 1f), new Vector2(330, y - 20), new Vector2(360, 24), new Color(0.85f, 0.8f, 0.72f));
        barBg.pivot = new Vector2(0f, 1f);
        var fill = Panel(barBg, "Fill", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(360 * get(), 24), Pink);
        fill.pivot = new Vector2(0f, 0.5f);
        System.Action<float> change = d =>
        {
            float v = Mathf.Clamp01(Mathf.Round((get() + d) * 10f) / 10f);
            set(v);
            fill.sizeDelta = new Vector2(360 * v, 24);
            KitchenAudio.Play("click");
        };
        Button(c, "-", new Vector2(250, y), new Vector2(64, 64), Ink, new Color(0, 0, 0, 0.3f), 34, () => change(-0.1f));
        Button(c, "+", new Vector2(710, y), new Vector2(64, 64), Ink, new Color(0, 0, 0, 0.3f), 34, () => change(0.1f));
    }

    // الغرض: تُعرَض نافذة الكريدت.
    void ShowCredits()
    {
        var c = OpenModal("CREDITS", 760);
        var title = Label(c, "Blue Orbit Kitchen", 40, Ink, TextAnchor.MiddleCenter);
        Anchor(title.rectTransform, new Vector2(0, -140), new Vector2(900, 50));
        var sub = Label(c, "Nina's Cooking Story", 22, Pink, TextAnchor.MiddleCenter);
        sub.fontStyle = FontStyle.Italic;
        Anchor(sub.rectTransform, new Vector2(0, -190), new Vector2(900, 34));

        var by = Panel(c, "By", new Vector2(0.5f, 1f), new Vector2(0, -262), new Vector2(520, 70), new Color(0.97f, 0.89f, 0.86f));
        var byT = Label(by, "Game design & development\n<b>Nouf Alsharqi</b>", 22, Ink, TextAnchor.MiddleCenter);
        byT.fontStyle = FontStyle.Normal;
        byT.supportRichText = true;

        string[,] rows =
        {
            { "Characters & animations", "Mixamo" },
            { "Food & kitchen models", "Made in code (KitchenArt)" },
            { "Font", "Nina Rounded (made in code)" },
            { "Music & sounds", "Made in code" },
            { "Engine", "Unity 6" },
        };
        float y = -335;
        for (int i = 0; i < rows.GetLength(0); i++)
        {
            if (i % 2 == 0)
            {
                var stripe = Panel(c, "Row", new Vector2(0.5f, 1f), new Vector2(0, y - 2), new Vector2(780, 44), new Color(0.95f, 0.9f, 0.82f));
                stripe.pivot = new Vector2(0.5f, 1f);
            }
            var k = Label(c, rows[i, 0], 21, new Color(0.45f, 0.38f, 0.33f), TextAnchor.MiddleRight);
            k.fontStyle = FontStyle.Normal;
            Anchor(k.rectTransform, new Vector2(70, y), new Vector2(350, 40));
            var v = Label(c, rows[i, 1], 21, Ink, TextAnchor.MiddleLeft);
            Anchor(v.rectTransform, new Vector2(450, y), new Vector2(400, 40));
            y -= 48;
        }
        var thanks = Label(c, "Thanks for playing!", 22, Pink, TextAnchor.MiddleCenter);
        Anchor(thanks.rectTransform, new Vector2(0, y - 14), new Vector2(900, 36));
        UIFonts.Apply(modal.gameObject);
    }

    // الغرض: يُصنَع زر.
    RectTransform Button(RectTransform parent, string text, Vector2 pos, Vector2 size, Color c, Color shadow, int fontSize, UnityEngine.Events.UnityAction act)
    {
        var b = Panel(parent, "Button", new Vector2(0f, 1f), pos, size, c);
        b.pivot = new Vector2(0f, 1f);
        var sh = b.gameObject.AddComponent<Shadow>();
        sh.effectColor = shadow;
        sh.effectDistance = new Vector2(0, -7);
        var btn = b.gameObject.AddComponent<UnityEngine.UI.Button>();
        var cb = btn.colors;
        cb.highlightedColor = new Color(1f, 1f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        btn.colors = cb;
        btn.onClick.AddListener(act);
        b.gameObject.AddComponent<Hover>();
        var t = Label(b, text, fontSize, Color.white, TextAnchor.MiddleCenter);
        Shadowed(t, 2);
        return b;
    }

    // الغرض: يُحدَّد موضع العنصر وحجمه.
    void Anchor(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    // الغرض: يُضاف ظل للنص.
    static void Shadowed(Text t, float d)
    {
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.35f);
        s.effectDistance = new Vector2(d * 0.5f, -d);
    }

    // الغرض: تُصنَع لوحة ملوّنة.
    RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = g.GetComponent<Image>();
        img.sprite = round;
        img.type = Image.Type.Sliced;
        img.color = c;
        return rt;
    }

    // الغرض: تُصنَع صورة.
    Image Img(RectTransform parent, Sprite s, Color c)
    {
        var g = new GameObject("Image", typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        var img = g.GetComponent<Image>();
        img.sprite = s;
        img.color = c;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // الغرض: يُصنَع نص.
    Text Label(RectTransform parent, string text, int size, Color c, TextAnchor align)
    {
        var g = new GameObject("Text", typeof(RectTransform), typeof(Text));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
        var t = g.GetComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = c;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // الغرض: تُرسَم صورة تدرّج جانبي.
    static Sprite MakeFade()
    {
        int w = 256;
        var tex = new Texture2D(w, 4, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < w; x++)
        {
            float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(w * 0.45f, w, x));
            for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, 4), new Vector2(0.5f, 0.5f));
    }

    // الغرض: يُكبَّر الزر عند مرور الماوس عليه.
    public class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        static Transform over;
        float want = 1f;

        // الغرض: يُحدَّد هل الماوس فوق الزر.
        public static bool IsOver(Transform t) { return over == t; }

        // الغرض: يُكبَّر الزر عند دخول الماوس.
        public void OnPointerEnter(PointerEventData e) { want = 1.06f; over = transform; KitchenAudio.Play("click", 0.4f); }

        // الغرض: يُرجَع الزر لحجمه عند خروج الماوس.
        public void OnPointerExit(PointerEventData e) { want = 1f; if (over == transform) over = null; }
        void Update()
        {
            if (want == 1f && over != transform && transform.localScale.x > 1.1f) return;
            float s = Mathf.Lerp(transform.localScale.x, want, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
            if (over == transform || Mathf.Abs(s - want) > 0.001f) transform.localScale = Vector3.one * s;
        }
    }
}
