using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// الغرض من الملف: مقدمة اللعبة (أول ما تنفتح بس):
// 1) Published by  + شعار SHNFRN GAMES
// 2) Developed by  + شعار NOVERGE
// 3) شعار Auréline Studio متحرك: المدارين ينرسمون، التوليب يطلع، النجمة تلمع، وبعدين الاسم
// كل شعار يبقى ثانيتين. أي زر (أو لمسة) يتخطى الشعار الحالي.
public class Splash : MonoBehaviour
{
    public static bool Active;
    static bool shown;

    static readonly Color Bg = new Color(0.06f, 0.065f, 0.15f);
    static readonly Color Label = new Color(0.79f, 0.82f, 1f, 0.85f);
    const float Hold = 2f, Fade = 0.5f;

    // لو المحرر ما يعيد تحميل الكود بين كل تشغيل، نصفر هنا عشان المقدمة تطلع كل مرة تشغلين اللعبة
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { shown = false; Active = false; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        if (shown || FindAnyObjectByType<MainMenu>() == null) return;
        shown = true;
        Active = true;
        new GameObject("Splash").AddComponent<Splash>();
    }

    RectTransform root;
    CanvasGroup group;
    Font hand, serif;
    bool skip;

    void Awake()
    {
        var cv = gameObject.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 31000;
        var sc = gameObject.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        root = (RectTransform)transform;
        group = gameObject.AddComponent<CanvasGroup>();
        hand = Resources.Load<Font>("MenuTestFonts/PatrickHand-Regular");
        serif = Resources.Load<Font>("MenuTestFonts/Cormorant-Bold");
        // خلفية تغطي كل شي (وتمنع الضغط على القائمة اللي تحت)
        var bg = Img(root, "Bg", null, Bg);
        Stretch(bg.rectTransform);
        started = Time.unscaledTime;
        StartCoroutine(Run());
    }

    float started;

    void Update()
    {
        // أول لحظة ما نسمع للضغط (عشان ضغطة تشغيل اللعبة ما تتخطى أول شعار)
        if (Time.unscaledTime - started < 0.5f) return;
        var k = Keyboard.current; var m = Mouse.current; var t = Touchscreen.current; var g = Gamepad.current;
        if ((k != null && k.anyKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame)
            || (t != null && t.primaryTouch.press.wasPressedThisFrame) || (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame)))
            skip = true;
    }

    // الغرض: وقت الفريم بس محدود (أول ما تنفتح اللعبة فيه فريمات بطيئة كانت تاكل وقت أول شعار)
    static float Dt { get { return Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); } }

    IEnumerator Run()
    {
        for (int i = 0; i < 5; i++) yield return null;
        yield return Logo("Published by", "Splash/Shnfrn", new Vector2(640, 640));
        yield return Logo("Developed by", "Splash/Noverge", new Vector2(1100, 140));
        yield return Aureline();
        // تختفي المقدمة وتبان القائمة
        for (float t = 0f; t < 1f; t += Dt / 0.6f) { group.alpha = 1f - t; yield return null; }
        Active = false;
        Destroy(gameObject);
    }

    // الغرض: شعار ثابت مع كلمة فوقه: يظهر بهدوء، يبقى ثانيتين، ويختفي.
    IEnumerator Logo(string label, string res, Vector2 size)
    {
        skip = false;
        var tex = Resources.Load<Texture2D>(res);
        if (tex == null) yield break;
        var holder = new GameObject(label, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        holder.SetParent(root, false);
        Stretch(holder);
        var cg = holder.GetComponent<CanvasGroup>();
        var lab = Txt(holder, label, 40, Label, hand);
        lab.rectTransform.anchoredPosition = new Vector2(0f, size.y * 0.5f + 70f);
        var ri = new GameObject("Logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        ri.transform.SetParent(holder, false);
        ri.texture = tex; ri.raycastTarget = false;
        ri.rectTransform.sizeDelta = size;
        ri.rectTransform.anchoredPosition = new Vector2(0f, -20f);
        for (float t = 0f; t < 1f; t += Dt / Fade)
        {
            cg.alpha = t;
            holder.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, t);
            if (skip) break;
            yield return null;
        }
        cg.alpha = 1f; holder.localScale = Vector3.one;
        for (float t = 0f; t < Hold && !skip; t += Dt) yield return null;
        skip = false;
        for (float t = 0f; t < 1f; t += Dt / Fade) { cg.alpha = 1f - t; yield return null; }
        Destroy(holder.gameObject);
    }

    // الغرض: شعاري متحرك.
    IEnumerator Aureline()
    {
        skip = false;
        var holder = new GameObject("Aureline", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        holder.SetParent(root, false);
        Stretch(holder);
        var cg = holder.GetComponent<CanvasGroup>();
        float S = 560f;
        Vector2 at = new Vector2(0f, 60f);
        var orbA = Part(holder, "Splash/orbitA", S, at);
        var orbB = Part(holder, "Splash/orbitB", S, at);
        var tulip = Part(holder, "Splash/tulip", S, at);
        var star = Part(holder, "Splash/star", S, at);
        var dot = Part(holder, "Splash/dot", S, at);
        if (orbA == null || orbB == null || tulip == null || star == null || dot == null) { Debug.LogWarning("Splash: logo parts missing"); Destroy(holder.gameObject); yield break; }
        Debug.Log("Splash: Aureline logo");
        foreach (var o in new[] { orbA, orbB }) { o.type = Image.Type.Filled; o.fillMethod = Image.FillMethod.Radial360; o.fillAmount = 0f; }
        tulip.rectTransform.localScale = Vector3.zero;
        star.rectTransform.localScale = Vector3.zero;
        dot.rectTransform.localScale = Vector3.zero;
        var nameT = Txt(holder, "Auréline Studio", 86, new Color(0.89f, 0.72f, 0.36f, 0f), serif);
        nameT.rectTransform.anchoredPosition = new Vector2(0f, -300f);
        var tag = Txt(holder, "Nouf Alsharqi", 34, new Color(0.79f, 0.82f, 1f, 0f), hand);
        tag.rectTransform.anchoredPosition = new Vector2(0f, -370f);

        float T = 0f;
        bool popped = false, chimed = false;
        while (T < 3.4f && !skip)
        {
            T += Dt;
            // المدارين ينرسمون (كل واحد من جهة) ويلفون شوي
            float o1 = Ease(Mathf.Clamp01(T / 0.9f)), o2 = Ease(Mathf.Clamp01((T - 0.15f) / 0.9f));
            orbA.fillAmount = o1; orbB.fillAmount = o2;
            orbA.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-40f, 0f, o1));
            orbB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(40f, 0f, o2));
            // التوليب ينط لبرا (يكبر أكثر من حجمه وبعدين يرجع)
            float tp = Mathf.Clamp01((T - 0.8f) / 0.5f);
            tulip.rectTransform.localScale = Vector3.one * Pop(tp);
            if (tp > 0f && !popped) { popped = true; KitchenAudio.Play("pickup", 0.6f); }
            // النجمة والنقطة
            float sp = Mathf.Clamp01((T - 1.15f) / 0.4f);
            star.rectTransform.localScale = Vector3.one * Pop(sp);
            star.rectTransform.localRotation = Quaternion.Euler(0f, 0f, sp < 1f ? (1f - sp) * 120f : Mathf.Sin(T * 3f) * 6f);
            dot.rectTransform.localScale = Vector3.one * Pop(Mathf.Clamp01((T - 1.3f) / 0.4f));
            // الاسم يطلع من تحت بهدوء
            float nt = Ease(Mathf.Clamp01((T - 1.5f) / 0.7f));
            nameT.color = new Color(nameT.color.r, nameT.color.g, nameT.color.b, nt);
            nameT.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-330f, -300f, nt));
            tag.color = new Color(tag.color.r, tag.color.g, tag.color.b, Ease(Mathf.Clamp01((T - 1.9f) / 0.6f)) * 0.85f);
            if (nt > 0.3f && !chimed) { chimed = true; KitchenAudio.Play("ding", 0.45f); }
            // الشعار كله يتنفس شوي
            float br = 1f + Mathf.Sin(T * 2f) * 0.01f;
            foreach (var im in new[] { orbA, orbB }) im.rectTransform.localScale = Vector3.one * br;
            yield return null;
        }
        // لو تخطت: نوصل كل شي لآخره
        orbA.fillAmount = orbB.fillAmount = 1f;
        tulip.rectTransform.localScale = star.rectTransform.localScale = dot.rectTransform.localScale = Vector3.one;
        nameT.color = new Color(nameT.color.r, nameT.color.g, nameT.color.b, 1f);
        if (skip) { skip = false; for (float t = 0f; t < 0.4f && !skip; t += Dt) yield return null; }
        for (float t = 0f; t < 1f; t += Dt / Fade) { cg.alpha = 1f - t; yield return null; }
        Destroy(holder.gameObject);
    }

    static float Ease(float t) { return 1f - Mathf.Pow(1f - t, 3f); }
    static float Pop(float t)
    {
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;
        // يكبر لين 1.18 وبعدين يرجع 1
        return t < 0.6f ? Mathf.Lerp(0f, 1.18f, Ease(t / 0.6f)) : Mathf.Lerp(1.18f, 1f, (t - 0.6f) / 0.4f);
    }

    Image Part(RectTransform parent, string res, float size, Vector2 at)
    {
        var tex = Resources.Load<Texture2D>(res);
        if (tex == null) return null;
        var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        var im = Img(parent, res, sp, Color.white);
        im.rectTransform.sizeDelta = new Vector2(size, size);
        im.rectTransform.anchoredPosition = at;
        return im;
    }

    static Image Img(RectTransform parent, string name, Sprite s, Color c)
    {
        var im = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        im.transform.SetParent(parent, false);
        im.sprite = s; im.color = c;
        return im;
    }

    static Text Txt(RectTransform parent, string s, int size, Color c, Font f)
    {
        var t = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent, false);
        t.font = f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = s; t.fontSize = size; t.color = c;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(1400f, 120f);
        return t;
    }

    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
}
