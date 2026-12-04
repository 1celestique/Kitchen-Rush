using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// الغرض من الملف: يد التحكم (بلايستيشن أو اكس بوكس).
// ✕ تشيل وتحط، ▢ تقطع، ◯ أو R1 اندفاع، △ كتاب الوصفات، Options إيقاف.
// بالقوائم: العصا تتنقل بين الأزرار، ✕ تختار، ◯ ترجع.
public static class Pad
{
    // الغرض: هل آخر شي استخدمته اللاعبة كان اليد؟ (عشان التلميحات تكتب أزرار اليد)
    public static bool Active;
    static bool TestPad;
    public static bool TestKeys { get { return TestPad; } }
    static int seen = -1;

    static Gamepad G { get { return Gamepad.current; } }

    // الغرض: نشوف كل فريم وش آخر جهاز انلمس.
    static void Track()
    {
        if (seen == Time.frameCount) return;
        seen = Time.frameCount;
        // F2 بالمحرر بس: نجرب وضع اليد بالكيبورد (الأسهم و Enter) بدون ما يرجع لوضع الكيبورد
        var kb = Keyboard.current;
        if (Application.isEditor && kb != null && kb.f2Key.wasPressedThisFrame) { TestPad = !TestPad; Active = TestPad; }
        if (TestPad) { Active = true; return; }
        var g = G;
        if (g != null)
        {
            bool used = g.leftStick.ReadValue().magnitude > 0.4f || g.dpad.ReadValue().sqrMagnitude > 0.1f;
            foreach (var c in g.allControls)
            {
                var b = c as UnityEngine.InputSystem.Controls.ButtonControl;
                if (b != null && b.wasPressedThisFrame) { used = true; break; }
            }
            if (used) Active = true;
        }
        var k = Keyboard.current;
        var m = Mouse.current;
        if ((k != null && k.anyKey.wasPressedThisFrame) || (m != null && (m.leftButton.wasPressedThisFrame || m.delta.ReadValue().sqrMagnitude > 25f))) Active = false;
    }

    // الغرض: اتجاه المشي من العصا اليسار أو الأسهم.
    public static Vector2 Move
    {
        get
        {
            Track();
            var g = G;
            if (g == null) return Vector2.zero;
            Vector2 v = g.leftStick.ReadValue();
            if (v.magnitude < 0.2f) v = Vector2.zero;
            v += g.dpad.ReadValue();
            return Vector2.ClampMagnitude(v, 1f);
        }
    }

    static bool Down(System.Func<Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> pick)
    {
        Track();
        var g = G;
        return g != null && pick(g).wasPressedThisFrame;
    }

    public static bool Grab { get { return Down(g => g.buttonSouth); } }       // ✕
    public static bool Confirm { get { return Down(g => g.buttonSouth); } }    // ✕
    public static bool Back { get { return Down(g => g.buttonEast); } }        // ◯
    public static bool Dash { get { return Down(g => g.buttonEast) || Down(g => g.rightShoulder); } } // ◯ أو R1
    public static bool Book { get { return Down(g => g.buttonNorth); } }       // △
    public static bool Retry { get { return Down(g => g.buttonWest); } }       // ▢
    public static bool Pause { get { return Down(g => g.startButton); } }      // Options

    // الغرض: ▢ مضغوط (للتقطيع والشغل).
    public static bool Work { get { Track(); var g = G; return g != null && g.buttonWest.isPressed; } }

    // الغرض: يغيّر أسماء أزرار الكيبورد في التلميحات لأزرار اليد.
    public static string Words(string s)
    {
        if (string.IsNullOrEmpty(s) || !Active) return s;
        return s.Replace("Hold [Space]", "Hold [SQUARE]").Replace("[Space]", "[SQUARE]").Replace("[E]", "[X]")
                .Replace("Press [Enter] to", "Press [X] to").Replace("[Enter]", "[X]").Replace("[Shift]", "[CIRCLE]")
                .Replace("Press [H] to close", "Press [TRIANGLE] to close").Replace("[H]", "[TRIANGLE]");
    }

    // ===== التنقل بالقوائم =====
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Object.FindAnyObjectByType<PadUI>() != null) return;
        var g = new GameObject("Pad UI");
        Object.DontDestroyOnLoad(g);
        g.AddComponent<PadUI>();
    }
}

// الغرض: لما تمسكين اليد وما فيه زر مختار، نختار أكبر زر بالشاشة (مثل PLAY) عشان تقدرين تتنقلين بالعصا.
public class PadUI : MonoBehaviour
{
    string lastPad = "";
    bool typing;
    Vector2 lastDir, navDir;
    GameObject navFrom, lastSel;
    int navFrame, selFrame;

    static Vector2 ScreenCenter(RectTransform r)
    {
        // زر كلام بس: نوخذ مكان الكلام (هو اللي تشوفينه)
        var im = r.GetComponent<Image>();
        if (im != null && im.color.a < 0.05f)
        {
            Text best = null; float pw = 0f;
            foreach (var tx in r.GetComponentsInChildren<Text>()) if (tx.enabled && tx.preferredWidth > pw) { pw = tx.preferredWidth; best = tx; }
            if (best != null && best.transform != r && pw > 8f) r = best.rectTransform;
        }
        var cvs = r.GetComponentInParent<Canvas>();
        Camera cam = cvs != null && cvs.renderMode != RenderMode.ScreenSpaceOverlay ? cvs.worldCamera : null;
        var wc = new Vector3[4];
        r.GetWorldCorners(wc);
        return (RectTransformUtility.WorldToScreenPoint(cam, wc[0]) + RectTransformUtility.WorldToScreenPoint(cam, wc[2])) * 0.5f;
    }

    // الغرض: أقرب زر بالاتجاه اللي ضغطتيه (حسب مكانه على الشاشة الحين).
    static Selectable Nearest(RectTransform from, Vector2 dir, bool modalOnly)
    {
        if (from == null) return null;
        Vector2 c0 = ScreenCenter(from);
        Selectable best = null; float bestS = float.MaxValue;
        foreach (var s in Selectable.allSelectablesArray)
        {
            if (s == null || s.transform == from || !s.IsInteractable() || !s.gameObject.activeInHierarchy) continue;
            if (modalOnly && !InModal(s.transform)) continue;
            var rt = s.transform as RectTransform;
            if (rt == null) continue;
            Vector2 d = ScreenCenter(rt) - c0;
            float along = Vector2.Dot(d, dir);
            if (along < 12f) continue;
            float side = Mathf.Abs(d.x * dir.y - d.y * dir.x);
            float sc = along + side * 2f;
            if (sc < bestS) { bestS = sc; best = s; }
        }
        return best;
    }

    void Update()
    {
        // نكتب بالكونسول اسم اليد أول ما تنوصل (عشان نتأكد إن Unity شافها)
        var gp = UnityEngine.InputSystem.Gamepad.current;
        string nm = gp != null ? gp.displayName : "";
        if (nm != lastPad) { lastPad = nm; Debug.Log(nm != "" ? "Controller connected: " + nm : "No controller"); }
        Vector2 mv = Pad.Move;
        if (!Pad.Active) { ShowMarker(null); return; }
        var es = EventSystem.current;
        if (es == null) { ShowMarker(null); return; }
        var cur = es.currentSelectedGameObject;
        // وقت اللعب (الطبخ) ما نختار أي زر، عشان ✕ تشيل الأغراض بس وما تضغط زر بالغلط
        if (!UiTime())
        {
            if (cur != null) es.SetSelectedGameObject(null);
            ShowMarker(null);
            return;
        }
        // لو فيه نافذة مفتوحة والاختيار باقي على زر وراها، ننقله لداخل النافذة
        bool modalOpen = false;
        foreach (var s in Selectable.allSelectablesArray)
            if (s != null && s.IsInteractable() && s.gameObject.activeInHierarchy && InModal(s.transform)) { modalOpen = true; break; }
        // خانة الكود: لما توصلين لها باليد كانت تبدأ الكتابة على طول وتعلق (ما تقدرين تطلعين منها بالعصا).
        // الحين: توقفين عليها عادي، و ✕ تبدأ الكتابة، والعصا تطلعك منها.
        var inf = cur != null ? cur.GetComponent<InputField>() : null;
        if (inf != null)
        {
            if (Pad.Confirm) { typing = true; inf.ActivateInputField(); }
            else if (mv.magnitude > 0.5f) typing = false;
            if (!typing && inf.isFocused) inf.DeactivateInputField();
        }
        else typing = false;
        // لو ضغطتي اتجاه وما تحرك الاختيار (مثلاً من JOIN لفوق بعد ما انعكست الشاشة): ننقله لأقرب زر بذاك الاتجاه
        Vector2 nv = mv;
        if (Pad.TestKeys) { var kb = UnityEngine.InputSystem.Keyboard.current; if (kb != null) nv += new Vector2((kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0), (kb.upArrowKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed ? 1 : 0)); }
        Vector2 dir = nv.magnitude > 0.6f ? (Mathf.Abs(nv.x) > Mathf.Abs(nv.y) ? new Vector2(Mathf.Sign(nv.x), 0f) : new Vector2(0f, Mathf.Sign(nv.y))) : Vector2.zero;
        if (cur != lastSel) { lastSel = cur; selFrame = Time.frameCount; }
        if (dir != Vector2.zero && lastDir == Vector2.zero && cur != null) { navFrom = cur; navDir = dir; navFrame = Time.frameCount; }
        lastDir = dir;
        if (navFrom != null && Time.frameCount >= navFrame + 3)
        {
            // بس لو Unity ما حرّك الاختيار بنفسه (عشان ما نتحرك خطوتين)
            if (cur == navFrom && selFrame < navFrame && (inf == null || !typing))
            {
                var nx = Nearest(cur.transform as RectTransform, navDir, modalOpen);
                if (nx != null) { es.SetSelectedGameObject(nx.gameObject); cur = nx.gameObject; }
            }
            navFrom = null;
        }
        if (cur != null && cur.activeInHierarchy && (!modalOpen || InModal(cur.transform)))
        {
            var sel = cur.GetComponent<Selectable>();
            if (sel != null && sel.IsInteractable()) { ShowMarker(cur.transform as RectTransform); return; }
        }
        Selectable best = null; float bestA = 0f;
        foreach (var s in Selectable.allSelectablesArray)
        {
            if (s == null || !s.IsInteractable() || !s.gameObject.activeInHierarchy) continue;
            var rt = s.transform as RectTransform;
            if (rt == null) continue;
            float a = rt.rect.width * rt.rect.height;
            // الأزرار اللي داخل نافذة مفتوحة أهم
            if (InModal(s.transform)) a *= 100f;
            // لو نفس الحجم (مثل RETRY و NEXT) ناخذ اللي يمين
            if (best != null && Mathf.Abs(a - bestA) < 1f && rt.position.x > best.transform.position.x) { best = s; continue; }
            if (a > bestA) { bestA = a; best = s; }
        }
        if (best != null) es.SetSelectedGameObject(best.gameObject);
        ShowMarker(best != null ? best.transform as RectTransform : null);
    }

    // ===== علامة واضحة على الزر المختار باليد: إطار أصفر ينبض + نجمة جنبه =====
    RectTransform markCanvas, frame, starM;
    Image frameImg, starImg;

    void ShowMarker(RectTransform target)
    {
        if (markCanvas == null)
        {
            var g = new GameObject("Pad Marker", typeof(Canvas));
            DontDestroyOnLoad(g);
            var cv = g.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 32500;
            markCanvas = (RectTransform)g.transform;
            frameImg = new GameObject("Frame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            frameImg.transform.SetParent(markCanvas, false);
            frameImg.sprite = Ring(); frameImg.type = Image.Type.Sliced; frameImg.raycastTarget = false;
            frame = frameImg.rectTransform;
            starImg = new GameObject("Star", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            starImg.transform.SetParent(markCanvas, false);
            starImg.sprite = KitchenHUD.MakeStar(64); starImg.raycastTarget = false;
            starM = starImg.rectTransform;
            foreach (var r in new[] { frame, starM }) { r.anchorMin = r.anchorMax = Vector2.zero; r.pivot = new Vector2(0.5f, 0.5f); }
        }
        bool on = target != null && target.gameObject.activeInHierarchy;
        frameImg.enabled = on; starImg.enabled = on;
        if (!on) return;
        // الأزرار اللي بدون خلفية (كلام بس): الإطار على قد الكلام
        var img = target.GetComponent<Image>();
        // الكلام الأطول بالزر (خانة الكود: الكلام اللي تكتبينه فاضي، فناخذ "CODE" اللي ورا)
        Text txt = null; float pw = 0f;
        foreach (var tx in target.GetComponentsInChildren<Text>())
            if (tx.enabled && tx.preferredWidth > pw) { pw = tx.preferredWidth; txt = tx; }
        bool textOnly = img != null && img.color.a < 0.05f && txt != null && pw > 8f;
        // مكان الزر على الشاشة. لو الزر كلام بس ناخذ مكان الكلام نفسه
        // (بعد ما تنعكس الشاشة بالأونلاين الكلام ينتقل يمين بس مربع الزر يبقى مكانه)
        RectTransform box = textOnly && txt.transform != target ? txt.rectTransform : target;
        var cvs = target.GetComponentInParent<Canvas>();
        Camera cam = cvs != null && cvs.renderMode != RenderMode.ScreenSpaceOverlay ? cvs.worldCamera : null;
        var wc = new Vector3[4];
        box.GetWorldCorners(wc);
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, wc[0]), b = RectTransformUtility.WorldToScreenPoint(cam, wc[2]);
        float x0 = a.x, x1 = b.x;
        if (textOnly)
        {
            float sc = (b.x - a.x) / Mathf.Max(1f, box.rect.width);
            float tw = Mathf.Max(Mathf.Min(pw * sc, b.x - a.x), Mathf.Min(120f, b.x - a.x));
            var al = txt.alignment;
            bool left = al == TextAnchor.MiddleLeft || al == TextAnchor.UpperLeft || al == TextAnchor.LowerLeft;
            bool right = al == TextAnchor.MiddleRight || al == TextAnchor.UpperRight || al == TextAnchor.LowerRight;
            if (left) x1 = a.x + tw; else if (right) x0 = b.x - tw; else { float m = (a.x + b.x) * 0.5f; x0 = m - tw * 0.5f; x1 = m + tw * 0.5f; }
        }
        float pad = 14f, t = Time.unscaledTime;
        float pulse = 1f + Mathf.Sin(t * 6f) * 0.04f;
        frame.anchoredPosition = new Vector2((x0 + x1) * 0.5f, (a.y + b.y) * 0.5f);
        frame.sizeDelta = new Vector2((x1 - x0) + pad * 2f, (b.y - a.y) + pad * 2f) * pulse;
        frameImg.color = new Color(1f, 0.82f, 0.48f, 0.75f + 0.25f * Mathf.Sin(t * 6f));
        float h = Mathf.Clamp((b.y - a.y) * 0.45f, 18f, 46f);
        starM.sizeDelta = new Vector2(h, h);
        starM.anchoredPosition = new Vector2(x0 - pad - h * 0.7f + Mathf.Sin(t * 6f) * 4f, (a.y + b.y) * 0.5f);
        starM.localRotation = Quaternion.Euler(0f, 0f, t * 60f);
        starImg.color = new Color(1f, 0.6f, 0.75f);
    }

    static Sprite ringSprite;

    // الغرض: صورة إطار دائري الزوايا (حدود بس).
    static Sprite Ring()
    {
        if (ringSprite != null) return ringSprite;
        int n = 64, r = 20; float w = 4f;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float h = n * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float px = Mathf.Abs(x + 0.5f - h) - (h - r), py = Mathf.Abs(y + 0.5f - h) - (h - r);
                float d = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                float al = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + w + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, al));
            }
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        return ringSprite;
    }

    static bool InModal(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name == "Modal" || t.name.StartsWith("Pause") || t.name == "Ads UI") return true;
        return false;
    }

    float menuCheck;
    bool inMenu;

    // الغرض: هل الحين وقت أزرار؟ (القائمة الرئيسية، الإيقاف، أو نهاية المرحلة)
    bool UiTime()
    {
        if (Time.unscaledTime > menuCheck) { menuCheck = Time.unscaledTime + 0.5f; inMenu = FindAnyObjectByType<MainMenu>() != null; }
        if (inMenu) return true;
        if (Ads.Busy) return true;
        if (KitchenHUD.CardOpen) return false;
        if (KitchenHUD.Paused) return true;
        var om = OrderManager.Instance;
        return om != null && om.ended;
    }
}
