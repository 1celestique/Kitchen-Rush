using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// الغرض من الملف: القائمة الرئيسية تصير تفاعلية أكثر:
// الأزرار تنفخ وتنط، الكاميرا تتحرك مع الماوس، نينا 3D واقفة جنب الطاولة تطالع الماوس وتنط لا ضغطتي عليها،
// والأغراض اللي على الطاولة (الكوب والأقلام والزرع) تنط وتطلع صوت لما تضغطين عليها.

// الغرض: يُضاف للقائمة الرئيسية لحاله.
public class MenuFun : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        if (FindAnyObjectByType<MainMenu>() == null || FindAnyObjectByType<MenuFun>() != null) return;
        new GameObject("MenuFun").AddComponent<MenuFun>();
    }

    Camera cam;
    Quaternion camBase;
    Vector2 look;
    Transform nina;
    Nina3D ninaAnim;
    float hopT = -10f, spin;
    Vector3 ninaBase;
    readonly Dictionary<Transform, float> wobble = new Dictionary<Transform, float>();
    readonly Dictionary<Transform, Vector3> baseScale = new Dictionary<Transform, Vector3>();
    Text bubble;
    float bubbleUntil;
    float scanAt;
    static readonly string[] Hellos = { "Hi!", "Let's cook!", "Yummy!", "Ready?", "Hehe~", "Matcha time!" };

    IEnumerator Start()
    {
        cam = Camera.main;
        if (cam != null) camBase = cam.transform.rotation;
        yield return null;
        BuildOrbit();
        PlaceNina();
        MakeBubble();
    }


    // ===== شكل القائمة الجديد: "بلو أوربت" = مدار بالفضاء =====
    // كوكب صغير بالنص عليه نينا، وحوله كواكب أكل تدور (طماطم، دونات، توت...)، ونجوم تلمع
    static readonly Color SpaceTop = new Color(0.12f, 0.12f, 0.3f);
    Transform planet;
    float planetR, viewH;
    readonly List<Transform> orbiters = new List<Transform>();
    readonly List<Transform> spinners = new List<Transform>();
    int shownLook;
    float ninaH;
    readonly List<float> orbitSpeed = new List<float>();
    readonly List<Transform> twinkles = new List<Transform>();
    // نسخة التجربة: كوكب زجاجي ونينا جواه (صار هو الأساسي: MainMenu و MenuTest)
    bool glass;
    public static bool Glass;   // الواجهة الجديدة (الكوكب الزجاجي)
    Transform insideT, orbitRoot;
    float orbitD;

    static Material Glow(Color c, float g)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
        if (g > 0f && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * g); }
        return m;
    }

    static Transform Ball(Transform parent, Vector3 lp, Vector3 size, Material m, PrimitiveType type = PrimitiveType.Sphere)
    {
        var g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = lp;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }

    void BuildOrbit()
    {
        if (cam == null) return;
        // نخفي الطاولة القديمة وكل أغراضها
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            if (r.GetComponentInParent<Canvas>() == null && r.GetComponentInParent<CharPreview>() == null) r.enabled = false;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SpaceTop;
        RenderSettings.fog = false;

        float D = 3.2f;
        viewH = 2f * D * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        { string sn = SceneManager.GetActiveScene().name; glass = sn == "MenuTest" || sn == "MainMenu"; Glass = glass; }
        // نسخة الزجاج: الكاميرا تطالع قدام تقريباً (مو من فوق) عشان نشوف وجه نينا جوا الكوكب
        if (glass)
        {
            cam.transform.rotation = Quaternion.Euler(10f, cam.transform.eulerAngles.y, 0f);
            camBase = cam.transform.rotation;
        }
        var root = new GameObject("Orbit").transform;
        orbitRoot = root; orbitD = D;
        // الكوكب يمين الشاشة
        root.position = cam.ViewportToWorldPoint(new Vector3(0.71f, glass ? 0.44f : 0.36f, D));
        planetR = viewH * (glass ? 0.2f : 0.13f);
        if (glass) planet = BuildGlassPlanet(root);
        else
        {
            planet = Ball(root, Vector3.zero, Vector3.one * planetR * 2f, Glow(new Color(0.98f, 0.9f, 0.78f), 0.12f));
            planet.name = "HomePlanet";
            // بقع ماتشا على الكوكب
            var spot = Glow(new Color(0.62f, 0.8f, 0.45f), 0.1f);
            for (int i = 0; i < 6; i++)
            {
                var dir = Random.onUnitSphere; if (dir.y > 0.6f) dir.y = -dir.y;
                Ball(planet, dir * 0.47f, Vector3.one * Random.Range(0.18f, 0.3f), spot);
            }
        }
        // في نسخة الزجاج الكوكب أكبر، فالمدارات تقرب شوي
        float ok = glass ? 0.68f : 1f;
        // نسخة الزجاج: مدارين يتقاطعون (أزرق ووردي) مثل الشعار
        if (glass)
        {
            var mb = Glow(new Color(0.6f, 0.8f, 1f), 1.2f);
            var mp = Glow(new Color(1f, 0.6f, 0.8f), 1.2f);
            for (int k = 0; k < 2; k++)
            {
                var rk = new GameObject("Ring" + k).transform;
                rk.SetParent(root, false);
                rk.localRotation = k == 0 ? Quaternion.Euler(18f, 0f, -16f) : Quaternion.Euler(-12f, 30f, 20f);
                float rr = planetR * (k == 0 ? 1.22f : 1.32f);
                for (int i = 0; i < 44; i++)
                {
                    float a = i * Mathf.PI * 2f / 44f;
                    Ball(rk, new Vector3(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr), Vector3.one * planetR * 0.06f, k == 0 ? mb : mp);
                }
                orbiters.Add(rk);
                orbitSpeed.Add(k == 0 ? 9f : -7f);
            }
        }
        // حلقة الكوكب: كرات صغيرة لامعة بدائرة (ما تغطي الكوكب)
        if (!glass)
        {
        var ringRoot = new GameObject("Ring").transform;
        ringRoot.SetParent(root, false);
        ringRoot.localRotation = Quaternion.Euler(16f, 0f, -12f);
        var ringM = Glow(new Color(1f, 0.62f, 0.78f), 0.6f);
        var ringM2 = Glow(new Color(0.7f, 0.85f, 1f), 0.6f);
        for (int i = 0; i < 48; i++)
        {
            float a = i * Mathf.PI * 2f / 48f;
            float rr = planetR * (i % 2 == 0 ? 1.75f : 1.9f);
            Ball(ringRoot, new Vector3(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr), Vector3.one * planetR * 0.12f, i % 3 == 0 ? ringM2 : ringM);
        }
        orbiters.Add(ringRoot);
        orbitSpeed.Add(10f);
        }

        // كواكب الأكل اللي تدور
        Color[] foodCols = { new Color(0.95f, 0.3f, 0.28f), new Color(1f, 0.62f, 0.78f), new Color(0.38f, 0.45f, 0.9f), new Color(1f, 0.7f, 0.25f), new Color(0.55f, 0.82f, 0.45f) };
        string[] names = { "Tomato", "Donut", "Blueberry", "Orange", "Matcha" };
        for (int i = 0; i < foodCols.Length; i++)
        {
            var pivot = new GameObject("Orbit_" + names[i]).transform;
            pivot.SetParent(root, false);
            pivot.localRotation = Quaternion.Euler(Random.Range(-25f, 25f), i * 72f, Random.Range(-20f, 20f));
            float rad = planetR * Random.Range(2.1f, 3.3f) * ok;
            float sz = planetR * Random.Range(0.3f, 0.5f) * ok;
            // أكل واقعي (طماطم، دونات، فراولة، برتقال، كب كيك) بدل الكرات
            string real = names[i] == "Blueberry" ? "Strawberry" : names[i] == "Matcha" ? "Cupcake" : names[i];
            var holder = new GameObject(names[i]).transform;
            holder.SetParent(pivot, false);
            holder.localPosition = new Vector3(rad, 0f, 0f);
            holder.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
            if (RealFood.BuildDish(real, holder, sz * (real == "Donut" ? 1.5f : 1.15f)))
            {
                spinners.Add(holder);
                orbiters.Add(pivot);
                orbitSpeed.Add(Random.Range(12f, 26f) * (i % 2 == 0 ? 1f : -1f));
                continue;
            }
            Destroy(holder.gameObject);
            var m = Glow(foodCols[i], 0.25f);
            var f = Ball(pivot, new Vector3(rad, 0f, 0f), Vector3.one * sz, m);
            f.name = names[i];
            if (names[i] == "Tomato") Ball(f, new Vector3(0f, 0.5f, 0f), new Vector3(0.45f, 0.12f, 0.45f), Glow(new Color(0.3f, 0.65f, 0.3f), 0.2f));
            if (names[i] == "Donut") Ball(f, Vector3.zero, new Vector3(1.05f, 0.35f, 1.05f), Glow(new Color(0.85f, 0.6f, 0.35f), 0.1f), PrimitiveType.Cylinder);
            if (names[i] == "Matcha") Ball(f, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.08f, 0.9f), Glow(new Color(0.9f, 0.96f, 0.82f), 0.3f), PrimitiveType.Cylinder);
            orbiters.Add(pivot);
            orbitSpeed.Add(Random.Range(12f, 26f) * (i % 2 == 0 ? 1f : -1f));
        }

        // نجوم
        var starM = Glow(new Color(1f, 0.95f, 0.8f), 2.5f);
        var stars = new GameObject("Stars").transform;
        for (int i = 0; i < 140; i++)
        {
            var vp = new Vector3(Random.value, Random.value, D + Random.Range(2f, 7f));
            var st = Ball(stars, Vector3.zero, Vector3.one * viewH * Random.Range(0.004f, 0.012f), starM);
            st.position = cam.ViewportToWorldPoint(vp);
            if (i % 3 == 0) twinkles.Add(st);
        }
        // كواكب بعيدة ملونة
        Color[] far = { new Color(0.55f, 0.45f, 0.95f), new Color(0.4f, 0.8f, 0.9f), new Color(1f, 0.75f, 0.55f) };
        Vector3[] fpos = { glass ? new Vector3(0.44f, 0.1f, D + 5f) : new Vector3(0.08f, 0.15f, D + 5f), new Vector3(0.45f, 0.88f, D + 6f), new Vector3(0.96f, 0.85f, D + 4f) };
        for (int i = 0; i < far.Length; i++)
        {
            var fp = Ball(stars, Vector3.zero, Vector3.one * viewH * Random.Range(0.06f, 0.1f), Glow(far[i], 0.35f));
            fp.position = cam.ViewportToWorldPoint(fpos[i]);
        }
        // نور للمدار
        var lg = new GameObject("OrbitLight").AddComponent<Light>();
        lg.type = LightType.Directional;
        lg.intensity = 1.1f;
        lg.color = new Color(1f, 0.95f, 0.9f);
        lg.transform.rotation = Quaternion.LookRotation(root.position - (cam.transform.position + cam.transform.right * 2f + Vector3.up * 2f));
    }

    // ===== شكل "مرسوم باليد" للقائمة (MainMenu و MenuTest) =====
    // خط يد، الاسم مايل شوي، والأزرار كلام بس بدون مربعات، والمختار تحته خط متموج.
    static readonly Color Chalk = new Color(1f, 0.984f, 0.91f);
    static readonly Color ChalkYellow = new Color(1f, 0.82f, 0.48f);
    static readonly Color ChalkMint = new Color(0.79f, 0.95f, 0.85f);
    static readonly Color ChalkPink = new Color(1f, 0.66f, 0.78f);
    Font handFont, handSmall;
    readonly List<RectTransform> handTitle = new List<RectTransform>();

    static bool InModal(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name == "Modal") return true;
        return false;
    }

    // ===== النوافذ (طريقة اللعب، الإعدادات، الكريدت، المراحل) بنفس الشكل الجديد =====
    // كرت كحلي، خط اليد، العنوان أصفر، والكلام كريمي.
    void ModalStyle()
    {
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (canvas.name != "Menu UI") continue;
            var modal = canvas.transform.Find("Modal");
            if (modal == null || modal.GetComponent<Cartooned>() != null) continue;
            // نستنى فريم لين يخلص التلوين القديم
            bool ready = true;
            foreach (var im in modal.GetComponentsInChildren<Image>(true)) if (im.GetComponent<Styled>() == null) { ready = false; break; }
            if (!ready) continue;
            modal.gameObject.AddComponent<Cartooned>();
            foreach (var ri in modal.GetComponentsInChildren<RawImage>(true)) if (ri.name == "Band") ri.enabled = false;
            foreach (var im in modal.GetComponentsInChildren<Image>(true))
            {
                if (im.transform == modal) continue;
                var c = im.color;
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                float sat = Mathf.Max(c.r, c.g, c.b) - Mathf.Min(c.r, c.g, c.b);
                if (im.name == "Card") { im.color = new Color(0.1f, 0.11f, 0.26f, 0.97f); continue; }
                if (im.name == "Head") { im.color = new Color(0f, 0f, 0f, 0f); continue; }
                if (im.name == "Bar") { im.color = new Color(1f, 1f, 1f, 0.06f); continue; }
                // اللوحات الفاتحة والكحلية (الصفوف والمربعات) تصير شفافة خفيفة
                if (sat < 0.25f && im.GetComponent<Button>() == null) im.color = new Color(1f, 1f, 1f, lum > 0.5f ? 0.035f : 0.05f);
                else if (im.GetComponent<Button>() != null && sat < 0.25f) im.color = new Color(0.3f, 0.32f, 0.62f, 1f);
            }
            foreach (var t in modal.GetComponentsInChildren<Text>(true))
            {
                if (t.name == "StudioName") continue;
                foreach (var e in t.GetComponents<Shadow>()) e.enabled = false;
                bool head = t.transform.parent != null && t.transform.parent.name == "Head";
                bool small = t.fontSize < 22;
                t.font = small ? handSmall : handFont;
                t.fontSize = Mathf.RoundToInt(t.fontSize * (head ? 1.6f : 1.2f));
                if (head) { t.text = Soft(t.text); t.color = ChalkYellow; continue; }
                var c = t.color;
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                float sat = Mathf.Max(c.r, c.g, c.b) - Mathf.Min(c.r, c.g, c.b);
                // لون الخلفية اللي ورا الكلام: لو فاتحة وملونة (ذهبي مثلاً) نخلي الكلام غامق
                Image bg = t.transform.parent != null ? t.transform.parent.GetComponent<Image>() : null;
                bool onSolid = bg != null && bg.color.a > 0.8f && bg.name != "Card";
                if (onSolid) continue;
                if (sat > 0.3f) t.color = new Color(ChalkPink.r, ChalkPink.g, ChalkPink.b, c.a);
                else if (lum < 0.6f) t.color = new Color(Chalk.r, Chalk.g, Chalk.b, Mathf.Max(0.75f, c.a));
            }
        }
    }

    // ===== الأونلاين: كل شي ينعكس (الكلام يمين والكوكب يسار) =====
    void Mirror()
    {
        bool on = MainMenu.Mode == 2;
        if (orbitRoot != null && cam != null)
        {
            var want = cam.ViewportToWorldPoint(new Vector3(on ? 0.29f : 0.71f, 0.44f, orbitD));
            orbitRoot.position = Vector3.Lerp(orbitRoot.position, want, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
            if (nina != null && planet != null) ninaBase = planet.position + Vector3.up * planetR * -0.45f;
        }
        if (!on) return;
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (canvas.name != "Menu UI") continue;
            foreach (Transform ch in canvas.transform)
            {
                var r = ch as RectTransform;
                if (r == null || r.name == "Modal" || r.GetComponent<Mirrored>() != null) continue;
                if (r.anchorMin != r.anchorMax) continue;               // الأشياء اللي تغطي الشاشة كلها ما تنعكس
                // نستنى لين ينرسم بالشكل الجديد أول
                if (r.anchorMin.x < 0.5f && r.GetComponent<Scaled>() == null) continue;
                bool ready = true;
                foreach (var b in r.GetComponentsInChildren<Button>(true)) if (b.GetComponent<Cartooned>() == null && b.GetComponentsInChildren<Text>(true).Length > 0 && b.GetComponentsInChildren<Text>(true)[0].fontSize >= 16) { ready = false; break; }
                if (ready && r.GetComponent<Button>() != null && r.GetComponent<Cartooned>() == null && r.GetComponentsInChildren<Text>(true).Length > 0 && r.GetComponentsInChildren<Text>(true)[0].fontSize >= 16) ready = false;
                if (!ready) continue;
                r.gameObject.AddComponent<Mirrored>();
                Flip(r);
                var own = r.GetComponent<Text>();
                if (own != null) own.alignment = FlipAlign(own.alignment);
                foreach (var sub in r.GetComponentsInChildren<RectTransform>(true))
                {
                    if (sub == r) continue;
                    var t = sub.GetComponent<Text>();
                    if (t != null) { t.alignment = FlipAlign(t.alignment); var om = sub.offsetMin; var ox = sub.offsetMax; if (sub.anchorMin.x == 0f && sub.anchorMax.x == 1f) { sub.offsetMin = new Vector2(-ox.x, om.y); sub.offsetMax = new Vector2(-om.x, ox.y); } continue; }
                    if (sub.anchorMin == sub.anchorMax && sub.anchorMin.x != 0.5f) Flip(sub);
                    else if (sub.anchorMin == sub.anchorMax && (sub.name == "Underline" || sub.name == "Star")) { sub.anchoredPosition = new Vector2(-sub.anchoredPosition.x, sub.anchoredPosition.y); }
                }
            }
        }
    }

    static void Flip(RectTransform r)
    {
        float ax = 1f - r.anchorMin.x;
        r.anchorMin = new Vector2(ax, r.anchorMin.y); r.anchorMax = new Vector2(ax, r.anchorMax.y);
        r.pivot = new Vector2(1f - r.pivot.x, r.pivot.y);
        r.anchoredPosition = new Vector2(-r.anchoredPosition.x, r.anchoredPosition.y);
    }

    static TextAnchor FlipAlign(TextAnchor a)
    {
        switch (a)
        {
            case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
            case TextAnchor.UpperRight: return TextAnchor.UpperLeft;
            case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
            case TextAnchor.MiddleRight: return TextAnchor.MiddleLeft;
            case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
            case TextAnchor.LowerRight: return TextAnchor.LowerLeft;
        }
        return a;
    }

    // العنوان: MainMenu يحط مكانه كل فريم، فبعده نرجعه يمين لو منعكس
    void LateUpdate()
    {
        if (!glass || MainMenu.Mode != 2) return;
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (canvas.name != "Menu UI") continue;
            var t = canvas.transform.Find("Title") as RectTransform;
            if (t != null && t.GetComponent<Mirrored>() != null) t.anchoredPosition = new Vector2(-110f, t.anchoredPosition.y);
        }
    }

    static Sprite wavySprite, starSprite;
    float HandK = 1.48f;   // قد إيش نكبّر العمود اليسار (غرفة الأونلاين ما تكبر عشان ما تطلع برا الشاشة)

    // الغرض: "PLAY" تصير "Play" (أنعم مع خط اليد)، بدون ما نلمس رموز التنسيق <...>.
    static string Soft(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var sb = new System.Text.StringBuilder(s.Length);
        bool tag = false, start = true;
        foreach (char ch in s)
        {
            if (ch == '<') tag = true;
            if (tag) { sb.Append(ch); if (ch == '>') tag = false; continue; }
            if (char.IsLetter(ch)) { sb.Append(start ? char.ToUpper(ch) : char.ToLower(ch)); start = false; }
            else { sb.Append(ch); start = ch == ' ' || ch == '\n'; }
        }
        return sb.ToString();
    }
    static readonly Color ChalkLilac = new Color(0.79f, 0.82f, 1f);

    // الغرض: خط متموج (مثل خط القلم تحت الكلمة).
    static Sprite Wavy()
    {
        if (wavySprite != null) return wavySprite;
        int W = 256, H = 24;
        var a = new float[W * H];
        for (int x = 0; x < W; x++)
        {
            float y = H * 0.5f + Mathf.Sin(x * 0.055f) * 4.5f + Mathf.Sin(x * 0.17f + 1f) * 1.2f;
            float th = 2.6f * Mathf.Clamp01(Mathf.Min(x, W - 1 - x) / 10f + 0.35f);
            for (int yy = 0; yy < H; yy++)
            {
                float v = Mathf.Clamp01(th + 0.5f - Mathf.Abs(yy + 0.5f - y));
                if (v > a[yy * W + x]) a[yy * W + x] = v;
            }
        }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[W * H];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, (byte)(a[i] * 255f));
        tex.SetPixels32(px); tex.Apply();
        wavySprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0f, 0.5f), 100f);
        return wavySprite;
    }

    // الغرض: يطلع الخط المتموج تحت الكلمة لما الماوس يجي عليها (للأزرار اللي مو مختارة).
    public class HandHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Image line;
        bool over;
        public void OnPointerEnter(PointerEventData e) { over = true; }
        public void OnPointerExit(PointerEventData e) { over = false; }
        // يطلع الخط لما الماوس عليه، أو لما يد التحكم واقفة عليه
        void Update()
        {
            if (line == null) return;
            bool sel = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            line.enabled = over || sel;
        }
    }

    void HandDrawnUI()
    {
        if (handFont == null) handFont = Resources.Load<Font>("MenuTestFonts/GochiHand-Regular");
        if (handSmall == null) handSmall = Resources.Load<Font>("MenuTestFonts/PatrickHand-Regular");
        if (handFont == null) return;
        if (starSprite == null) starSprite = KitchenHUD.MakeStar(64);
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (canvas.name != "Menu UI") continue;
            // كل شي باليسار أكبر (العمود كله يكبر من زاويته فوق يسار، والمسافات بينهم تكبر معه)
            var O = new Vector2(110f, -70f);
            if (canvas.transform.Find("Title") != null && canvas.transform.Find("Title").GetComponent<Scaled>() == null)
                HandK = canvas.transform.Find("Player") != null ? 1f : 1.48f;
            foreach (Transform ch in canvas.transform)
            {
                var r = ch as RectTransform;
                if (r == null || r.GetComponent<Scaled>() != null) continue;
                if (r.anchorMin != new Vector2(0f, 1f) || r.anchorMax != new Vector2(0f, 1f)) continue;
                r.gameObject.AddComponent<Scaled>();
                if (r.name == "Title")
                {
                    r.sizeDelta *= HandK;
                    foreach (Transform tc in r)
                    {
                        var tr = tc as RectTransform;
                        if (tr == null || tc.GetComponent<Button>() == null) continue;
                        tr.anchoredPosition *= HandK; tr.sizeDelta *= HandK;
                    }
                    continue;
                }
                r.anchoredPosition = O + (r.anchoredPosition - O) * HandK;
                r.sizeDelta *= HandK;
            }
            // الأزرار: بدون مربعات، كلام بس، والمختار تحته خط متموج ونجمة
            foreach (var b in canvas.GetComponentsInChildren<Button>(true))
            {
                var img = b.GetComponent<Image>();
                if (img == null || img.GetComponent<Styled>() == null || b.GetComponent<Cartooned>() != null || InModal(b.transform)) continue;
                var texts = b.GetComponentsInChildren<Text>(true);
                if (texts.Length == 0) continue;
                var main = texts[0];
                foreach (var t in texts) if (t.fontSize > main.fontSize) main = t;
                // أزرار اختيار الشخصية (ملونة وصغيرة) نخليها مثل ما هي، لونها يدل على الشخصية
                if (main.fontSize < 16) continue;
                b.gameObject.AddComponent<Cartooned>();
                var c = img.color;
                float sat = Mathf.Max(c.r, c.g, c.b) - Mathf.Min(c.r, c.g, c.b);
                bool on = c.a > 0.8f && sat > 0.3f;
                img.color = new Color(0f, 0f, 0f, 0f);
                foreach (var e in img.GetComponents<Shadow>()) e.enabled = false;
                var rt = (RectTransform)b.transform;
                bool left = rt.anchorMin.x < 0.5f;
                // الكلام الصغير تحت الزر (مثل Start Nina's story) نشيله، التصميم كلام بس
                foreach (var t in texts) if (t != main) t.gameObject.SetActive(false);
                main.rectTransform.offsetMin = Vector2.zero; main.rectTransform.offsetMax = Vector2.zero;
                main.font = handFont;
                foreach (var e in main.GetComponents<Shadow>()) e.enabled = false;
                bool big = rt.sizeDelta.y >= 90f * (left ? HandK : 1f);
                main.fontSize = Mathf.RoundToInt(main.fontSize * (big ? 1.7f : 1.45f) * (left ? HandK : 1.12f));
                main.text = Soft(main.text);
                main.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                main.color = on ? Chalk : ChalkLilac;
                // الخط المتموج تحت الكلمة
                float tw = Mathf.Min(main.preferredWidth, rt.sizeDelta.x);
                var ln = new GameObject("Underline", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                ln.transform.SetParent(rt, false);
                ln.sprite = Wavy(); ln.type = Image.Type.Simple;
                ln.color = on ? ChalkYellow : ChalkLilac;
                ln.raycastTarget = false;
                ln.gameObject.AddComponent<Styled>();
                var lr = ln.rectTransform;
                lr.anchorMin = lr.anchorMax = new Vector2(left ? 0f : 0.5f, 0.5f);
                lr.pivot = new Vector2(left ? 0f : 0.5f, 0.5f);
                lr.sizeDelta = new Vector2(tw + 12f, Mathf.Max(12f, main.fontSize * 0.28f));
                lr.anchoredPosition = new Vector2(left ? -4f : 0f, -main.fontSize * 0.52f);
                if (!on) { ln.enabled = false; b.gameObject.AddComponent<HandHover>().line = ln; }
                else if (big)
                {
                    // نجمة وردية جنب الكلمة الرئيسية
                    var st = new GameObject("Star", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    st.transform.SetParent(rt, false);
                    st.sprite = starSprite; st.color = ChalkPink; st.raycastTarget = false;
                    st.gameObject.AddComponent<Styled>();
                    var sr = st.rectTransform;
                    sr.anchorMin = sr.anchorMax = new Vector2(left ? 0f : 0.5f, 0.5f);
                    sr.sizeDelta = new Vector2(main.fontSize * 0.5f, main.fontSize * 0.5f);
                    sr.anchoredPosition = new Vector2((left ? tw : tw * 0.5f) + main.fontSize * 0.4f, main.fontSize * 0.08f);
                }
            }
            // مربع الكود: بدون مربع، خط متموج تحت مثل سطر الكتابة. ومربعات الغرفة شفافة
            foreach (var img in canvas.GetComponentsInChildren<Image>(true))
            {
                var n = img.name;
                if ((n != "CodeBox" && n != "Code" && n != "LevelPick" && n != "Player") || img.GetComponent<Cartooned>() != null) continue;
                img.gameObject.AddComponent<Cartooned>();
                img.color = n == "Player" ? new Color(1f, 1f, 1f, 0.03f) : new Color(0f, 0f, 0f, 0f);
                if (n == "CodeBox")
                {
                    var ln = new GameObject("Underline", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    ln.transform.SetParent(img.transform, false);
                    ln.sprite = Wavy(); ln.color = ChalkLilac; ln.raycastTarget = false;
                    ln.gameObject.AddComponent<Styled>();
                    var lr = ln.rectTransform;
                    lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(1f, 0f);
                    lr.sizeDelta = new Vector2(-10f, 16f); lr.anchoredPosition = new Vector2(0f, 8f);
                }
            }
            // باقي الكلام
            foreach (var t in canvas.GetComponentsInChildren<Text>(true))
            {
                if (t == bubble || t.GetComponent<Cartooned>() != null || t.GetComponentInParent<Button>() != null || InModal(t.transform)) continue;
                t.gameObject.AddComponent<Cartooned>();
                foreach (var e in t.GetComponents<Shadow>()) e.enabled = false;
                bool isTitle = t.transform.parent != null && t.transform.parent.name == "Title";
                if (isTitle)
                {
                    handTitle.Add(t.rectTransform);
                    t.font = handFont;
                    if (t.fontSize >= 110) { t.text = "Kitchen"; t.fontSize = Mathf.RoundToInt(150 * HandK); t.color = ChalkYellow; t.rectTransform.offsetMin = new Vector2(90f * HandK, 0f); t.rectTransform.offsetMax = new Vector2(90f * HandK, -78f * HandK); }
                    else { t.text = "Blue Orbit"; t.fontSize = Mathf.RoundToInt(104 * HandK); t.color = Chalk; }
                    continue;
                }
                bool small = t.fontSize < 22;
                t.font = small ? handSmall : handFont;
                t.fontSize = Mathf.RoundToInt(t.fontSize * (small ? 1.2f : 1.25f) * HandK);
                var c = t.color;
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                if (lum < 0.5f) t.color = new Color(Chalk.r, Chalk.g, Chalk.b, c.a);
                if (small) t.color = new Color(ChalkMint.r, ChalkMint.g, ChalkMint.b, 0.9f);
            }
        }
        // الاسم مايل شوي ويتحرك بهدوء
        handTitle.RemoveAll(r => r == null);
        for (int i = 0; i < handTitle.Count; i++)
            handTitle[i].localRotation = Quaternion.Euler(0f, 0f, 3f + Mathf.Sin(Time.unscaledTime * 1.1f + i * 1.4f) * 1.2f);
    }

    // الغرض: كوكب زجاجي شفاف، جواه أرض صغيرة (عشب ووردي) وكاونتر مطبخ وتوليب وأضواء صغيرة.
    // كله أشكال بسيطة عشان يكون خفيف على الجوال.
    Transform BuildGlassPlanet(Transform root)
    {
        float R = planetR;
        var inside = new GameObject("PlanetInside").transform;
        inside.SetParent(root, false);
        insideT = inside;
        // الاتجاه اللي يطالع الكاميرا (عشان نحط الكاونتر ورا نينا)
        var toCam = cam.transform.position - root.position; toCam.y = 0f; toCam.Normalize();
        inside.rotation = Quaternion.LookRotation(-toCam);
        float fy = -0.45f * R;
        // التربة تحت (وردي كريمي) والعشب فوقها
        Ball(inside, new Vector3(0f, -0.7f * R, 0f), new Vector3(1.2f * R, 0.4f * R, 1.2f * R), Glow(new Color(0.98f, 0.8f, 0.85f), 0.15f));
        Ball(inside, new Vector3(0f, fy - 0.03f * R, 0f), new Vector3(1.7f * R, 0.03f * R, 1.7f * R), Glow(new Color(0.64f, 0.84f, 0.5f), 0.15f), PrimitiveType.Cylinder);
        // كاونتر مطبخ صغير ورا نينا
        var cream = Glow(new Color(1f, 0.95f, 0.86f), 0.12f);
        var pink = Glow(new Color(1f, 0.62f, 0.76f), 0.2f);
        var counter = Ball(inside, new Vector3(0.12f * R, fy + 0.14f * R, 0.6f * R), new Vector3(0.62f * R, 0.28f * R, 0.22f * R), cream, PrimitiveType.Cube);
        Ball(inside, new Vector3(0.12f * R, fy + 0.29f * R, 0.6f * R), new Vector3(0.66f * R, 0.03f * R, 0.25f * R), pink, PrimitiveType.Cube);
        // قدر وكوب ماتشا على الكاونتر
        Ball(inside, new Vector3(0.3f * R, fy + 0.36f * R, 0.6f * R), new Vector3(0.14f * R, 0.06f * R, 0.14f * R), Glow(new Color(0.45f, 0.55f, 0.9f), 0.2f), PrimitiveType.Cylinder);
        Ball(inside, new Vector3(-0.05f * R, fy + 0.34f * R, 0.6f * R), new Vector3(0.07f * R, 0.04f * R, 0.07f * R), Glow(new Color(0.62f, 0.82f, 0.45f), 0.3f), PrimitiveType.Cylinder);
        counter.name = "MiniCounter";
        // توليب (مثل الشعار)
        var stem = Glow(new Color(0.4f, 0.7f, 0.4f), 0.1f);
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -0.42f * R : -0.52f * R, z = i == 0 ? 0.05f * R : 0.2f * R, h = i == 0 ? 0.32f * R : 0.24f * R;
            Ball(inside, new Vector3(x, fy + h * 0.5f, z), new Vector3(0.025f * R, h * 0.5f, 0.025f * R), stem, PrimitiveType.Cylinder);
            Ball(inside, new Vector3(x, fy + h + 0.03f * R, z), new Vector3(0.09f * R, 0.12f * R, 0.09f * R), i == 0 ? pink : Glow(new Color(0.7f, 0.8f, 1f), 0.3f));
        }
        // أضواء صغيرة ذهبية تطفي وتشتغل جوا الكوكب
        var gold = Glow(new Color(1f, 0.85f, 0.5f), 2.5f);
        for (int i = 0; i < 12; i++)
        {
            float a = i * 2.4f, r = R * Random.Range(0.35f, 0.75f);
            var p = new Vector3(Mathf.Cos(a) * r, R * Random.Range(0.05f, 0.6f), Mathf.Sin(a) * r);
            if (p.magnitude > 0.85f * R) p = p.normalized * 0.85f * R;
            twinkles.Add(Ball(inside, p, Vector3.one * R * 0.04f, gold));
        }
        // الزجاج نفسه (شادر خاص خفيف: أطراف تلمع أزرق/وردي والنص شفاف)
        Material gm;
        var sh = Resources.Load<Shader>("GlassPlanet");
        if (sh != null && sh.isSupported) gm = new Material(sh);
        else
        {
            gm = Glow(new Color(0.7f, 0.85f, 1f, 0.18f), 0.15f);
            gm.SetFloat("_Surface", 1f); gm.SetFloat("_Blend", 0f);
            gm.SetFloat("_SrcBlend", 5f); gm.SetFloat("_DstBlend", 10f); gm.SetFloat("_ZWrite", 0f);
            gm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            gm.renderQueue = 3000;
            if (gm.HasProperty("_Smoothness")) gm.SetFloat("_Smoothness", 0.95f);
        }
        var g = Ball(root, Vector3.zero, Vector3.one * R * 2f, gm);
        g.name = "HomePlanet";
        return g;
    }

    void AnimateOrbit()
    {
        for (int i = 0; i < orbiters.Count; i++)
            if (orbiters[i] != null) orbiters[i].Rotate(Vector3.up, orbitSpeed[i] * Time.unscaledDeltaTime, Space.Self);
        // نسخة الزجاج: الدنيا اللي جوا الكورة تدور على مهل (نينا بالنص تبقى تطالعنا)
        if (insideT != null) insideT.Rotate(Vector3.up, 14f * Time.unscaledDeltaTime, Space.World);
        if (planet != null && !glass) planet.Rotate(Vector3.up, 8f * Time.unscaledDeltaTime, Space.World);
        float t = Time.unscaledTime;
        for (int i = 0; i < twinkles.Count; i++)
            if (twinkles[i] != null)
            {
                float k = 0.6f + 0.4f * Mathf.Sin(t * (2f + i % 5) + i);
                twinkles[i].localScale = Vector3.one * viewH * 0.01f * k;
            }
        if (cam != null) cam.backgroundColor = SpaceTop;
    }

    // ===== الترتيب القديم مع إخفاء الظل اللي كان يطلع منه الخط =====
    public const float ColumnRight = 850f;   // عرض عمود الأزرار القديم (من 110 لين 740) + الهامش

    void Relayout()
    {
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (canvas.name != "Menu UI") continue;
            foreach (Transform c in canvas.transform)
            {
                var rt = c as RectTransform;
                if (rt == null) continue;
                // الظل اللي يسار (ومنه كان يطلع الخط) ما نحتاجه بالخلفية الجديدة
                // (كل فريم، لأن شاشة البداية ترجّع تشغّل كل شي بعد ما تختفي)
                if (rt.anchorMin.x == 0f && rt.anchorMax.x == 0f && rt.anchorMin.y == 0f && rt.anchorMax.y == 1f)
                {
                    if (c.gameObject.activeSelf) c.gameObject.SetActive(false);
                    continue;
                }
            }
        }
    }

    // ===== ألوان الواجهة الجديدة: زجاج كحلي شفاف وكتابة كريمية =====
    void Restyle()
    {
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            // مقدمة الشعارات وعلامة اليد لهم ألوانهم، ما نلونهم
            if (canvas.GetComponent<Splash>() != null || canvas.name == "Pad Marker") continue;
            foreach (var t in canvas.GetComponentsInChildren<Text>(true))
            {
                if (t.GetComponent<Styled>() != null || (bubble != null && t == bubble)) continue;
                t.gameObject.AddComponent<Styled>();
                var c = t.color;
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                if (lum < 0.45f && c.a > 0.4f) t.color = new Color(1f, 0.95f, 0.88f, c.a);
            }
            foreach (var im in canvas.GetComponentsInChildren<Image>(true))
            {
                if (im.GetComponent<Styled>() != null || (bubble != null && im.transform == bubble.transform.parent)) continue;
                im.gameObject.AddComponent<Styled>();
                var c = im.color;
                float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                float sat = Mathf.Max(c.r, c.g, c.b) - Mathf.Min(c.r, c.g, c.b);
                if (c.a > 0.8f && lum > 0.82f && sat < 0.15f) im.color = new Color(0.2f, 0.22f, 0.42f, 0.88f);        // كريمي -> زجاج كحلي
                else if (c.a > 0.8f && lum < 0.2f) im.color = new Color(0.12f, 0.12f, 0.27f, 0.92f);               // غامق -> كحلي
                else if (c.a < 0.35f && lum > 0.85f) im.color = new Color(0.55f, 0.6f, 1f, Mathf.Max(0.18f, c.a)); // شفاف -> لمعة زرقا
            }
        }
    }

    // الغرض: نينا 3D تنحط واقفة على الطاولة يمين الشاشة.
    void PlaceNina()
    {
        if (cam == null) return;
        var prefab = Resources.Load<GameObject>("Nina3D");
        if (prefab == null) return;
        if (planet != null)
        {
            // نينا واقفة فوق الكوكب
            // نسخة الزجاج: نينا واقفة على الأرض اللي جوا الكوكب
            float hp = glass ? planetR * 1.25f : viewH * 0.27f;
            var hold = new GameObject("MenuNina").transform;
            hold.position = planet.position + Vector3.up * planetR * (glass ? -0.45f : 0.97f);
            var tc = cam.transform.position - hold.position; tc.y = 0f;
            hold.rotation = Quaternion.LookRotation(tc.normalized);
            ninaAnim = Nina3D.Attach(hold, null, hp);
            if (ninaAnim == null) { Destroy(hold.gameObject); return; }
            ninaH = hp;
            var cp = hold.gameObject.AddComponent<CapsuleCollider>();
            cp.height = hp; cp.radius = hp * 0.22f; cp.center = new Vector3(0f, hp * 0.5f, 0f);
            nina = hold;
            ninaBase = hold.position;
            return;
        }
        var ray = cam.ViewportPointToRay(new Vector3(0.79f, 0.2f, 0f));
        // سطح الطاولة (لو ما لقيناها نستخدم الأرض)
        float top = 0f;
        var tableGo = GameObject.Find("Table");
        if (tableGo != null && tableGo.GetComponent<Renderer>() != null) top = tableGo.GetComponent<Renderer>().bounds.max.y;
        var plane = new Plane(Vector3.up, new Vector3(0f, top, 0f));
        float d;
        Vector3 spot = plane.Raycast(ray, out d) ? ray.GetPoint(d) : cam.transform.position + cam.transform.forward * 3f;
        float dist = Vector3.Distance(cam.transform.position, spot);
        // طولها تقريباً ثلث الشاشة
        float h = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.32f;
        var holder = new GameObject("MenuNina").transform;
        holder.position = spot;
        var to = cam.transform.position - spot; to.y = 0f;
        holder.rotation = Quaternion.LookRotation(to.sqrMagnitude > 0.001f ? to.normalized : Vector3.back);
        ninaAnim = Nina3D.Attach(holder, null, h);
        if (ninaAnim == null) { Destroy(holder.gameObject); return; }
        // شي تضغطين عليه
        var cap = holder.gameObject.AddComponent<CapsuleCollider>();
        cap.height = h; cap.radius = h * 0.22f; cap.center = new Vector3(0f, h * 0.5f, 0f);
        nina = holder;
        ninaBase = holder.position;
    }

    bool poster;

#if UNITY_EDITOR
    // الغرض: صورة قريبة لنينا والكوكب بدون أزرار (للأيقونة والغلاف).
    IEnumerator Poster()
    {
        if (cam == null || planet == null) yield break;
        poster = true;
        string dir = "C:/Users/nin27/Downloads/Blue Orbit Art";
        System.IO.Directory.CreateDirectory(dir);
        var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
        foreach (var c in canvases) c.enabled = false;
        var rot = cam.transform.rotation;
        float fov = cam.fieldOfView;
        Vector3 focus = planet.position + Vector3.up * planetR * 0.75f;
        cam.transform.rotation = Quaternion.LookRotation(focus - cam.transform.position);
        cam.fieldOfView = fov * 0.62f;
        yield return new WaitForSecondsRealtime(1.5f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(dir + "/poster.png", 4);
        yield return null;
        yield return null;
        cam.transform.rotation = rot;
        cam.fieldOfView = fov;
        foreach (var c in canvases) if (c != null) c.enabled = true;
        poster = false;
        Debug.Log("Saved poster to " + dir);
    }

    // الغرض: صورة بورتريه لنينا من قريب بخلفية شفافة (للأيقونة).
    IEnumerator Portrait()
    {
        string dir = "C:/Users/nin27/Downloads/Blue Orbit Art";
        System.IO.Directory.CreateDirectory(dir);
        var stage = new GameObject("PortraitStage").transform;
        stage.position = new Vector3(0f, -800f, 0f);
        stage.rotation = Quaternion.Euler(0f, 160f, 0f);
        var model = Nina3D.Attach(stage, null, 1.6f);
        var lg = new GameObject("PortraitKey").AddComponent<Light>();
        lg.type = LightType.Directional; lg.intensity = 1.2f; lg.color = new Color(1f, 0.96f, 0.92f);
        lg.transform.rotation = Quaternion.Euler(25f, 35f, 0f);
        var cg = new GameObject("PortraitCam");
        var c = cg.AddComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0f, 0f, 0f, 0f);
        c.nearClipPlane = 0.05f; c.farClipPlane = 20f;
        var rt = new RenderTexture(2048, 2048, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        c.targetTexture = rt;
        string[] names = { "portrait_bust", "portrait_body" };
        float[] fov = { 17f, 34f };
        float[] aimY = { 1.28f, 0.82f };
        yield return new WaitForSecondsRealtime(1f);
        for (int k = 0; k < 2; k++)
        {
            cg.transform.position = stage.position + new Vector3(0f, aimY[k] + 0.08f, -3f);
            cg.transform.LookAt(stage.position + Vector3.up * aimY[k]);
            c.fieldOfView = fov[k];
            yield return new WaitForEndOfFrame();
            c.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(dir + "/" + names[k] + ".png", tex.EncodeToPNG());
            Destroy(tex);
        }
        c.targetTexture = null;
        rt.Release();
        Destroy(cg); Destroy(lg.gameObject); Destroy(stage.gameObject);
        Debug.Log("Saved portraits to " + dir);
    }

    IEnumerator Shot(bool noUI)
    {
        string dir = "C:/Users/nin27/Downloads/Blue Orbit Art";
        System.IO.Directory.CreateDirectory(dir);
        var canvas = FindAnyObjectByType<Canvas>();
        if (noUI && canvas != null) canvas.enabled = false;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(dir + (noUI ? "/menu_clean.png" : "/menu.png"), 4);
        yield return null;
        yield return null;
        if (canvas != null) canvas.enabled = true;
        Debug.Log("Saved menu picture to " + dir);
    }
#endif

    // الغرض: نبدل الشخصية اللي فوق الكوكب (نينا أو طباخة الأونلاين اللي اخترتها).
    void SwapLook(int lk)
    {
        shownLook = lk;
        // نفصل القديم قبل ما نمسحه: المسح يصير آخر الفريم، ولو بقى تحت الكوكب السكن الجديد يحسبه موجود وما يطلع
        var kids = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in nina) kids.Add(c);
        foreach (var c in kids) { c.SetParent(null, false); Destroy(c.gameObject); }
        string id = lk > 0 && lk < Skin3D.OnlineIds.Length ? Skin3D.OnlineIds[lk] : "";
        if (!string.IsNullOrEmpty(id) && Skin3D.Prefab(id) != null)
        {
            // داخل الكوكب الزجاجي نصغر الشخصيات شوي عشان راسها ما يطلع من الزجاج
            Skin3D.Attach(nina, null, id, glass ? planetR * 1.05f : ninaH);
            ninaAnim = null;
        }
        else ninaAnim = Nina3D.Attach(nina, null, ninaH);
        hopT = Time.unscaledTime;
        KitchenAudio.Play("pickup", 0.6f);
    }

    // الغرض: فقاعة كلام فوق نينا.
    void MakeBubble()
    {
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        var g = new GameObject("NinaBubble", typeof(RectTransform), typeof(Image));
        g.transform.SetParent(canvas.transform, false);
        var img = g.GetComponent<Image>();
        img.color = new Color(1f, 0.98f, 0.94f, 0.95f);
        img.raycastTarget = false;
        var rt = (RectTransform)g.transform;
        rt.sizeDelta = new Vector2(190, 56);
        var tg = new GameObject("Text", typeof(RectTransform), typeof(Text));
        tg.transform.SetParent(g.transform, false);
        bubble = tg.GetComponent<Text>();
        bubble.font = Font.CreateDynamicFontFromOSFont("Arial", 24);
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null) bubble.font = f;
        bubble.fontSize = 24;
        bubble.alignment = TextAnchor.MiddleCenter;
        bubble.color = new Color(0.2f, 0.18f, 0.3f);
        bubble.raycastTarget = false;
        var tr = (RectTransform)tg.transform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        g.SetActive(false);
    }

    void Say(string s)
    {
        if (bubble == null) return;
        bubble.text = s;
        bubble.transform.parent.gameObject.SetActive(true);
        bubbleUntil = Time.unscaledTime + 1.8f;
    }

    void Update()
    {
        var mouse = Mouse.current;
        Vector2 mp = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 n = new Vector2(mp.x / Mathf.Max(1, Screen.width) - 0.5f, mp.y / Mathf.Max(1, Screen.height) - 0.5f);
        look = Vector2.Lerp(look, n, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));

        if (poster) look = new Vector2(-0.18f, 0f);
        // الكاميرا تميل شوي مع الماوس
        if (cam != null && !poster) cam.transform.rotation = camBase * Quaternion.Euler(-look.y * 3f, look.x * 4f, 0f);

        AddBounceToButtons();
        Relayout();
#if UNITY_EDITOR
        // للمحرر بس: F12 صورة للقائمة كاملة، F11 صورة بدون الأزرار (للأيقونة والغلاف)
        var kbd = Keyboard.current;
        if (kbd != null && (kbd.f12Key.wasPressedThisFrame || kbd.f11Key.wasPressedThisFrame)) StartCoroutine(Shot(kbd.f11Key.wasPressedThisFrame));
        if (kbd != null && kbd.f10Key.wasPressedThisFrame && !poster) StartCoroutine(Poster());
        if (kbd != null && kbd.f6Key.wasPressedThisFrame) StartCoroutine(Portrait());
#endif
        // الأكل يلف حول نفسه شوي
        foreach (var sp in spinners) if (sp != null) sp.Rotate(0f, 35f * Time.unscaledDeltaTime, 0f, Space.Self);
        // بالأونلاين: الشخصية اللي اخترتها هي اللي تطلع فوق الكوكب
        int wantLook = MainMenu.Mode == 2 ? NetPlayer.MyLook : 0;
        if (nina != null && ninaH > 0f && wantLook != shownLook) SwapLook(wantLook);
        Restyle();
        if (glass) HandDrawnUI();
        if (glass) { ModalStyle(); Mirror(); }
        AnimateOrbit();
        Clicks(mouse);
        AnimateNina();
        AnimateProps();

        if (bubble != null && nina != null && cam != null)
        {
            var go = bubble.transform.parent.gameObject;
            if (go.activeSelf)
            {
                if (Time.unscaledTime > bubbleUntil) go.SetActive(false);
                var sp = cam.WorldToScreenPoint(nina.position + Vector3.up * (ninaAnim != null ? Nina3D.LastHeight * 1.05f : 1f));
                var canvas = go.GetComponentInParent<Canvas>();
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, sp, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var lp);
                ((RectTransform)go.transform).anchoredPosition = lp;
                ((RectTransform)go.transform).anchorMin = ((RectTransform)go.transform).anchorMax = new Vector2(0.5f, 0.5f);
            }
        }
    }

    // الغرض: نينا تطالع الماوس، ولا ضغطتي عليها (او غيرتي الشخصية) تنط نطة مطاطية بدل اللفة:
    // تنضغط شوي، تنط وتتمدد، وتنزل وتنضغط مرة ثانية.
    void AnimateNina()
    {
        if (nina == null || cam == null) return;
        var to = cam.transform.position - ninaBase; to.y = 0f;
        float yaw = Quaternion.LookRotation(to.normalized).eulerAngles.y + look.x * 50f;
        float t = Time.unscaledTime - hopT;
        // داخل الكوكب الزجاجي النطة اقصر عشان ما تطلع برا الكورة
        float jump = Nina3D.LastHeight * (glass ? 0.07f : 0.25f);
        float hop = 0f, sq = 0f;
        if (t >= 0f && t < 0.1f) sq = Mathf.Sin(t / 0.1f * Mathf.PI) * 0.14f;                       // تنضغط قبل النطة
        else if (t >= 0.1f && t < 0.6f)
        {
            float k = Mathf.Sin((t - 0.1f) / 0.5f * Mathf.PI);
            hop = k * jump;                                                                          // فوق
            sq = -k * 0.08f;                                                                         // تتمدد بالهوا
        }
        else if (t >= 0.6f && t < 0.75f) sq = Mathf.Sin((t - 0.6f) / 0.15f * Mathf.PI) * 0.1f;       // تنزل وتنضغط
        nina.position = ninaBase + Vector3.up * hop;
        nina.localScale = new Vector3(1f + sq * 0.6f, 1f - sq, 1f + sq * 0.6f);
        nina.rotation = Quaternion.Slerp(nina.rotation, Quaternion.Euler(0f, yaw, 0f), 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
    }

    // الغرض: الضغط على نينا أو على أغراض الطاولة.
    void Clicks(Mouse mouse)
    {
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || cam == null) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        // نينا أول
        if (nina != null)
        {
            var cap = nina.GetComponent<CapsuleCollider>();
            RaycastHit nh;
            if (cap != null && cap.Raycast(ray, out nh, 300f))
            {
                hopT = Time.unscaledTime;
                KitchenAudio.Play("pickup", 0.8f);
                Say(Hellos[Random.Range(0, Hellos.Length)]);
                return;
            }
        }
        // أقرب غرض صغير على الطاولة تحت الماوس
        Renderer best = null; float bestD = float.MaxValue;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (nina != null && r.transform.IsChildOf(nina)) continue;
            var b = r.bounds;
            if (b.size.magnitude > 1.2f) continue; // الطاولة والأرض والجدران كبيرة
            float dd;
            if (b.IntersectRay(ray, out dd) && dd < bestD) { bestD = dd; best = r; }
        }
        if (best == null) return;
        // ننط المجموعة كلها (مثل الكوب مع صحنه)، مو قطعة وحدة
        var t = best.transform;
        while (t.parent != null && t.parent.parent != null && t.parent.GetComponentsInChildren<Renderer>().Length <= 12) t = t.parent;
        if (!baseScale.ContainsKey(t)) baseScale[t] = t.localScale;
        wobble[t] = Time.unscaledTime;
        KitchenAudio.Play(Random.value < 0.5f ? "drop" : "ding", 0.6f);
    }

    // الغرض: الأغراض اللي انضغطت تنعصر وترجع (مثل الجيلي).
    void AnimateProps()
    {
        var done = new List<Transform>();
        foreach (var kv in wobble)
        {
            var t = kv.Key;
            if (t == null) { done.Add(t); continue; }
            float a = Time.unscaledTime - kv.Value;
            var b = baseScale[t];
            if (a > 0.7f) { t.localScale = b; done.Add(t); continue; }
            float k = Mathf.Sin(a * 22f) * Mathf.Exp(-a * 5f) * 0.18f;
            t.localScale = new Vector3(b.x * (1f + k), b.y * (1f - k), b.z * (1f + k));
        }
        foreach (var t in done) wobble.Remove(t);
    }

    // الغرض: كل زر بالقائمة ينفخ لا مر عليه الماوس وينعصر لا انضغط.
    void AddBounceToButtons()
    {
        if (Time.unscaledTime < scanAt) return;
        scanAt = Time.unscaledTime + 0.4f;
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
            if (b.GetComponent<UIBounce>() == null) b.gameObject.AddComponent<UIBounce>();
    }
}

// الغرض: حركة الزر (ينفخ، ينط، يطلع صوت خفيف) بدون ما يأثر على شغله.
public class UIBounce : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    float target = 1f, cur = 1f, vel;
    Vector3 baseScale;
    bool init;

    void OnEnable()
    {
        if (!init) { baseScale = transform.localScale; init = true; }
    }

    public void OnPointerEnter(PointerEventData e) { target = 1.07f; KitchenAudio.Play("click", 0.25f); }
    public void OnPointerExit(PointerEventData e) { target = 1f; }
    public void OnPointerDown(PointerEventData e) { target = 0.92f; }
    public void OnPointerUp(PointerEventData e) { target = 1.07f; vel += 3f; }

    void Update()
    {
        // نابض صغير عشان الحركة تطلع مطاطية
        float dt = Time.unscaledDeltaTime;
        vel += (target - cur) * 180f * dt;
        vel *= Mathf.Exp(-14f * dt);
        cur += vel * dt;
        transform.localScale = baseScale * cur;
    }

    void OnDisable()
    {
        if (init) transform.localScale = baseScale;
        cur = target = 1f; vel = 0f;
    }
}

// الغرض: علامة إن العنصر تلوّن بالستايل الجديد (عشان ما نلونه مرتين).
public class Styled : MonoBehaviour { }
public class Cartooned : MonoBehaviour { }
public class Scaled : MonoBehaviour { }
public class Mirrored : MonoBehaviour { }

// الغرض: علامة إن العنصر انتقل للترتيب الجديد.
public class Moved : MonoBehaviour { }
