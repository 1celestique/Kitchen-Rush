using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// الغرض من الملف: أزرار لمس للجوال (عصا مشي + أزرار) تشتغل جنب الكيبورد.
// على الكمبيوتر ما تطلع، وفي المحرر تقدرين تطلعينها بـ F4 عشان تجربينها بالماوس.
public class TouchControls : MonoBehaviour
{
    public static TouchControls I;
    public static bool ForceShow;

    // هل أزرار اللمس شغالة؟ (جوال، أو مفعّلة للتجربة)
    public static bool Enabled { get { return Application.isMobilePlatform || ForceShow; } }

    // اتجاه المشي من العصا (x يمين/يسار، y قدام/ورا)
    public static Vector2 Move;
    // زر التقطيع/التحضير مضغوط؟
    public static bool Work;

    static int grabF = -9, dashF = -9;

    // الغرض: هل انضغط زر GRAB هالفريم أو اللي قبله؟ (يُستهلك مرة وحدة)
    public static bool TakeGrab() { return Take(ref grabF); }
    // الغرض: هل انضغط زر DASH؟
    public static bool TakeDash() { return Take(ref dashF); }

    static bool Take(ref int f)
    {
        if (Time.frameCount - f <= 1) { f = -9; return true; }
        return false;
    }

    // الغرض: لمسة جديدة على الشاشة هالفريم (لتكملة الكلام والبطاقات).
    public static bool Tapped
    {
        get
        {
            var t = Touchscreen.current;
            if (t != null && t.primaryTouch.press.wasPressedThisFrame) return true;
            var m = Mouse.current;
            return ForceShow && m != null && m.leftButton.wasPressedThisFrame;
        }
    }

    // الغرض: يغيّر كلام الكيبورد في التلميحات لأسماء أزرار اللمس.
    public static string Words(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (!Enabled) return Pad.Words(s);
        return s.Replace("Hold [Space]", "Hold [CHOP]").Replace("[Space]", "[CHOP]").Replace("[E]", "[GRAB]")
                .Replace("Press [Enter] to", "Tap to").Replace("Press [H] to close", "Tap RECIPES to close")
                .Replace("Press [H] any time", "Tap RECIPES any time").Replace("    [H] Recipes", "");
    }

    // الغرض: تنبنى الأزرار أول ما تبدأ المرحلة (إذا اللمس شغال).
    public static void Ensure()
    {
        if (I != null || !Enabled) return;
        var g = new GameObject("Touch Controls");
        I = g.AddComponent<TouchControls>();
        I.Build();
    }

    RectTransform root, stickBase, stickKnob;
    Font font;
    Sprite circle, ring;
    bool handFont;
    static readonly Color Navy = new Color(0.1f, 0.11f, 0.26f, 0.55f);

    void OnDestroy() { if (I == this) { I = null; Move = Vector2.zero; Work = false; } }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var sc = gameObject.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        root = GetComponent<RectTransform>();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        // خط اليد (نفس القائمة) لو موجود
        var hf = Resources.Load<Font>("MenuTestFonts/GochiHand-Regular");
        if (hf != null) { font = hf; handFont = true; }
        circle = MakeCircle(128);
        ring = MakeRing(128, 7f);

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // منطقة العصا: النص اليسار تحت. العصا تطلع مكان ما تلمسين
        var area = Box(root, "Stick Area", new Color(0, 0, 0, 0));
        area.anchorMin = new Vector2(0f, 0f); area.anchorMax = new Vector2(0.42f, 0.62f);
        area.offsetMin = area.offsetMax = Vector2.zero;
        var stick = area.gameObject.AddComponent<Stick>();

        stickBase = Box(area, "Base", Navy);
        stickBase.GetComponent<Image>().sprite = circle;
        stickBase.GetComponent<Image>().raycastTarget = false;
        stickBase.anchorMin = stickBase.anchorMax = new Vector2(0f, 0f);
        stickBase.sizeDelta = new Vector2(250, 250);
        RingOn(stickBase, new Color(0.79f, 0.82f, 1f, 0.8f));
        stickKnob = Box(stickBase, "Knob", new Color(1f, 0.984f, 0.91f, 0.85f));
        stickKnob.GetComponent<Image>().sprite = circle;
        stickKnob.GetComponent<Image>().raycastTarget = false;
        stickKnob.anchorMin = stickKnob.anchorMax = new Vector2(0.5f, 0.5f);
        stickKnob.sizeDelta = new Vector2(110, 110);
        stick.Init(stickBase, stickKnob, new Vector2(230, 230));

        // الأزرار يمين تحت
        Btn("GRAB", new Vector2(-215, 215), 200, new Color(1f, 0.66f, 0.78f), 0);
        Btn("CHOP", new Vector2(-215, 445), 150, new Color(0.6f, 0.92f, 0.82f), 1);
        Btn("DASH", new Vector2(-445, 160), 130, new Color(0.79f, 0.82f, 1f), 2);

        // أزرار صغيرة فوق يمين تحت النجوم
        Pill("PAUSE", new Vector2(-28, -180), () => { var m = OrderManager.Instance; if (m == null || m.ended || KitchenHUD.CardOpen) return; if (KitchenHUD.BookOpen) KitchenHUD.ToggleBook(m); else KitchenHUD.TogglePause(m); });
        Pill("RECIPES", new Vector2(-200, -180), () => { var m = OrderManager.Instance; if (m == null || m.ended || KitchenHUD.CardOpen || KitchenHUD.Paused) return; KitchenHUD.ToggleBook(m); });
        UIFonts.Apply(gameObject);
    }

    // الغرض: الأزرار تختفي وقت الإيقاف والبطاقات ونهاية المرحلة.
    void Update()
    {
        var m = OrderManager.Instance;
        bool show = m != null && !m.ended && !KitchenHUD.CardOpen && !KitchenHUD.Paused;
        bool play = show && !KitchenHUD.BookOpen;
        for (int i = 0; i < root.childCount; i++)
        {
            var c = root.GetChild(i);
            bool small = c.name == "PAUSE" || c.name == "RECIPES";
            bool want = small ? show : play;
            if (c.gameObject.activeSelf != want) c.gameObject.SetActive(want);
        }
        if (!play) { Move = Vector2.zero; Work = false; }
    }

    RectTransform Box(RectTransform parent, string name, Color c)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        g.GetComponent<Image>().color = c;
        return rt;
    }

    Text Label(RectTransform parent, string s, int size)
    {
        var g = new GameObject("Text", typeof(RectTransform), typeof(Text));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
        var t = g.GetComponent<Text>();
        t.font = font; t.text = s; t.fontSize = size; t.fontStyle = handFont ? FontStyle.Normal : FontStyle.Bold;
        t.color = Color.white; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return t;
    }

    void Btn(string name, Vector2 pos, float size, Color c, int kind)
    {
        // دائرة كحلية شفافة، حولها حلقة بلون الزر، والكلام بخط اليد بنفس اللون
        var b = Box(root, name, Navy);
        b.GetComponent<Image>().sprite = circle;
        b.anchorMin = b.anchorMax = new Vector2(1f, 0f);
        b.anchoredPosition = pos;
        b.sizeDelta = new Vector2(size, size);
        RingOn(b, c);
        var t = Label(b, handFont ? name.Substring(0, 1) + name.Substring(1).ToLower() : name, Mathf.RoundToInt(size * (handFont ? 0.27f : 0.2f)));
        t.color = c;
        var h = b.gameObject.AddComponent<Hold>();
        h.kind = kind;
    }

    void Pill(string name, Vector2 pos, System.Action act)
    {
        var b = Box(root, name, new Color(0.1f, 0.11f, 0.26f, 0.85f));
        b.GetComponent<Image>().sprite = KitchenHUD.MakeRounded(64, 28);
        b.GetComponent<Image>().type = Image.Type.Sliced;
        b.anchorMin = b.anchorMax = b.pivot = new Vector2(1f, 1f);
        b.anchoredPosition = pos;
        b.sizeDelta = new Vector2(name.Length * 17 + 40, 56);
        var t = Label(b, handFont ? name.Substring(0, 1) + name.Substring(1).ToLower() : name, handFont ? 28 : 22);
        t.color = new Color(1f, 0.984f, 0.91f);
        var btn = b.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(() => { act(); KitchenAudio.Play("click"); });
    }

    // الغرض: حلقة حول الدائرة.
    void RingOn(RectTransform b, Color c)
    {
        var r = Box(b, "Ring", c);
        var im = r.GetComponent<Image>();
        im.sprite = ring; im.raycastTarget = false;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Sprite MakeRing(int n, float w)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d) * Mathf.Clamp01(d - (r - w) + 0.5f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    static Sprite MakeCircle(int n)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    // الغرض: زر تضغطينه (GRAB/DASH) أو تمسكينه (CHOP).
    class Hold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public int kind;
        public void OnPointerDown(PointerEventData e)
        {
            transform.localScale = Vector3.one * 0.9f;
            if (kind == 0) grabF = Time.frameCount;
            else if (kind == 1) Work = true;
            else dashF = Time.frameCount;
        }
        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { Release(); }
        void Release()
        {
            transform.localScale = Vector3.one;
            if (kind == 1) Work = false;
        }
    }

    // الغرض: عصا المشي: تطلع مكان اللمسة وتتبع الإصبع.
    class Stick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        RectTransform bas, knob, area;
        Vector2 home;
        const float Radius = 105f;

        public void Init(RectTransform b, RectTransform k, Vector2 homePos)
        {
            bas = b; knob = k; home = homePos;
            area = GetComponent<RectTransform>();
            bas.anchoredPosition = home;
        }

        Vector2 Local(PointerEventData e)
        {
            Vector2 p;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out p);
            return p - area.rect.min;
        }

        public void OnPointerDown(PointerEventData e) { bas.anchoredPosition = Local(e); OnDrag(e); }

        public void OnDrag(PointerEventData e)
        {
            Vector2 d = Local(e) - bas.anchoredPosition;
            d = Vector2.ClampMagnitude(d, Radius);
            knob.anchoredPosition = d;
            Move = d / Radius;
            if (Move.magnitude < 0.15f) Move = Vector2.zero;
        }

        public void OnPointerUp(PointerEventData e)
        {
            knob.anchoredPosition = Vector2.zero;
            bas.anchoredPosition = home;
            Move = Vector2.zero;
        }
    }
}
