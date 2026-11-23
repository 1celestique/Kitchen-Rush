using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: مراحل الأونلاين: نفس المطبخ بس طاير فوق الغيوم (سما، غيوم تتحرك، قوس قزح، مناطيد، عاصفة، نجوم).
// ما يغير اللعب: يخفي الجدران والزينة بس، ويضيف الغيوم والسما حول المطبخ.

// الغرض: يُحوَّل المطبخ لمطبخ فوق الغيوم في مراحل الأونلاين.
public class SkyKitchen : MonoBehaviour
{
    // أشياء نخفي شكلها (تبقى تصد اللاعبة عادي، بس ما تنشاف)
    static readonly string[] HideNames =
    {
        "Wall_", "Wainscot", "Backsplash", "Dining_Window", "Window_", "Deco_", "Base", "Sign_", "Hood", "Shelf_", "Storage_Rack", "Ceiling", "Outside", "Street", "Ground",
    };

    // الغرض: كل ما ينفتح مشهد، لو إحنا بمرحلة أونلاين نضيف السما.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        if (LevelData.Online < 0 || FindAnyObjectByType<OrderManager>() == null) return;
        if (FindAnyObjectByType<SkyKitchen>() != null) return;
        new GameObject("SkyKitchen").AddComponent<SkyKitchen>();
    }

    struct Puff { public Transform t; public Vector3 start; public float speed, bob, phase; }
    readonly List<Puff> puffs = new List<Puff>();
    Material cloudMat, cloudShade;
    Light sun;
    int style;
    float windSpeed = 0.35f, thunderAt;
    Color skyColor;
    Bounds area;

    IEnumerator Start()
    {
        // نستنى إطار عشان جو المطعم القديم يخلص، وبعدين نغطيه
        yield return null;
        style = Mathf.Clamp(LevelData.Online, 0, 6);
        cloudMat = MakeMat(Color.white, 0.32f);
        cloudShade = MakeMat(new Color(0.86f, 0.9f, 0.98f), 0.18f);
        // مشاهد sky مبنية غيوم من الأساس، والباقي مطبخ عادي نخفي جدرانه ونحط تحته غيمة
        bool skyScene = SceneManager.GetActiveScene().name.StartsWith("sky");
        if (!skyScene) HideRoom();
        FindArea();
        Sky();
        if (!skyScene) IslandUnderKitchen(area.center, area.size, true);
        CloudSea();
        if (style == 2) Rainbow();
        if (style == 4) Balloons();
        if (style == 6) Stars();
        // كرات الغيوم اللي تحت المطبخ تتنفس وتتحرك شوي (شكل بس، الأرض نفسها ثابتة)
        var cp = GameObject.Find("Cloud_Puffs");
        if (cp != null)
            foreach (Transform p in cp.transform)
                wobble.Add(new Wob { t = p, y = p.position.y, s = p.localScale, ph = Random.Range(0f, 6.28f), amp = p.position.y < -0.3f ? 0.12f : 0.04f });
    }

    // الغرض: مادة بيضا ناعمة للغيوم.
    static Material MakeMat(Color c, float glow)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
        }
        return m;
    }

    // الغرض: تُخفى الجدران والشبابيك والزينة (شكلها بس).
    void HideRoom()
    {
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            string n = r.name;
            Transform p = r.transform;
            bool hide = false;
            // نشيك الاسم واسم الأب (مثلاً زينة داخل مجموعة Deco_)
            for (int up = 0; up < 3 && p != null && !hide; up++, p = p.parent)
                foreach (var h in HideNames) if (p.name.StartsWith(h)) { hide = true; break; }
            // أي شي معلق فوق (رفوف، لمبات، لوحات) يطير بدون الجدار، فنخفيه. الأدوات والأكل ما نلمسها
            if (!hide && r.bounds.min.y > 1.45f && r.GetComponentInParent<Station>() == null && r.GetComponentInParent<KitchenItem>() == null
                && r.GetComponentInParent<Camera>() == null && r.GetComponentInParent<NetPlayer>() == null) hide = true;
            if (hide) r.enabled = false;
        }
    }

    // الغرض: يُحسَب مكان المطبخ والصالة (الأرضيات).
    void FindArea()
    {
        bool any = false;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (!r.name.StartsWith("Floor") || (!r.enabled && !r.name.Contains("Cloud") && !r.name.Contains("Rainbow"))) continue;
            if (!any) { area = r.bounds; any = true; } else area.Encapsulate(r.bounds);
        }
        if (!any) area = new Bounds(new Vector3(2.6f, -0.1f, -1f), new Vector3(20f, 0.2f, 8f));
    }

    // الغرض: لون السما والنور حسب المرحلة.
    void Sky()
    {
        Color amb = new Color(0.82f, 0.86f, 0.94f), sunCol = new Color(1f, 0.97f, 0.9f);
        float sunI = 1.15f;
        switch (style)
        {
            default: skyColor = new Color(0.55f, 0.78f, 0.98f); break;                     // نهار
            case 2: skyColor = new Color(0.62f, 0.84f, 0.98f); break;                       // قوس قزح
            case 3: skyColor = new Color(0.5f, 0.72f, 0.93f); windSpeed = 1.4f; break;     // غيوم تتحرك
            case 4: skyColor = new Color(1f, 0.76f, 0.68f); amb = new Color(1f, 0.86f, 0.8f); sunCol = new Color(1f, 0.78f, 0.58f); sunI = 1f; break; // غروب
            case 5: skyColor = new Color(0.32f, 0.36f, 0.45f); amb = new Color(0.55f, 0.58f, 0.66f); sunCol = new Color(0.8f, 0.84f, 0.92f); sunI = 0.75f; windSpeed = 1f; break; // عاصفة
            case 6: skyColor = new Color(0.14f, 0.13f, 0.34f); amb = new Color(0.62f, 0.62f, 0.82f); sunCol = new Color(0.75f, 0.78f, 1f); sunI = 0.7f; windSpeed = 0.2f; break; // نجوم
        }
        foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
        {
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = skyColor;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = amb;
        RenderSettings.ambientEquatorColor = Color.Lerp(amb, skyColor, 0.4f);
        RenderSettings.ambientGroundColor = amb * 0.8f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = skyColor;
        RenderSettings.fogStartDistance = 22f;
        RenderSettings.fogEndDistance = 60f;
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun != null) { sun.color = sunCol; sun.intensity = sunI; }
        if (style == 5) { cloudMat.SetColor("_BaseColor", new Color(0.72f, 0.75f, 0.82f)); cloudShade.SetColor("_BaseColor", new Color(0.55f, 0.58f, 0.66f)); }
        if (style == 6) { cloudMat.SetColor("_BaseColor", new Color(0.7f, 0.72f, 0.9f)); cloudShade.SetColor("_BaseColor", new Color(0.5f, 0.52f, 0.75f)); }
        thunderAt = Time.time + Random.Range(6f, 12f);
    }

    // الغرض: كرة غيمة وحدة.
    Transform Ball(Transform parent, Vector3 pos, Vector3 size, bool shade)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(g.GetComponent<Collider>());
        g.name = "CloudPuff";
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = size;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = shade ? cloudShade : cloudMat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    // الغرض: غيمة كاملة (كم كرة مع بعض).
    Transform Cloud(Vector3 pos, float size)
    {
        var root = new GameObject("Cloud").transform;
        root.SetParent(transform, false);
        root.position = pos;
        int n = Random.Range(4, 7);
        for (int i = 0; i < n; i++)
        {
            float s = size * Random.Range(0.55f, 1f);
            var off = new Vector3(Random.Range(-1f, 1f) * size * 0.9f, Random.Range(0f, 0.35f) * size, Random.Range(-0.5f, 0.5f) * size);
            Ball(root, pos + off, new Vector3(s * 1.3f, s * 0.8f, s), false);
            Ball(root, pos + off + new Vector3(0f, -s * 0.25f, 0f), new Vector3(s * 1.2f, s * 0.5f, s * 0.95f), true);
        }
        return root;
    }

    // الغرض: غيمة كبيرة تحت المطبخ عشان يبان كأنه طاير عليها.
    void IslandUnderKitchen(Vector3 c, Vector3 size, bool main)
    {
        var root = new GameObject(main ? "Island" : "Island_Small").transform;
        root.SetParent(transform, false);
        float y = c.y - (main ? 0.55f : 0f);
        if (!main)
        {
            // جزيرة صغيرة فيها شجرة (شكل بس)
            var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(top.GetComponent<Collider>());
            top.transform.SetParent(root, false);
            top.transform.position = new Vector3(c.x, y + 0.2f, c.z);
            top.transform.localScale = new Vector3(size.x, 0.2f, size.z);
            top.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.55f, 0.82f, 0.45f), 0.1f);
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(trunk.GetComponent<Collider>());
            trunk.transform.SetParent(root, false);
            trunk.transform.position = new Vector3(c.x, y + 1.1f, c.z);
            trunk.transform.localScale = new Vector3(0.35f, 0.8f, 0.35f);
            trunk.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.5f, 0.33f, 0.2f), 0f);
            var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(leaves.GetComponent<Collider>());
            leaves.transform.SetParent(root, false);
            leaves.transform.position = new Vector3(c.x, y + 2.3f, c.z);
            leaves.transform.localScale = Vector3.one * 1.8f;
            leaves.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.38f, 0.7f, 0.35f), 0.1f);
        }
        // الغيمة اللي تحت: كرات على حواف الأرضية ومن تحت
        float hx = size.x * 0.5f, hz = size.z * 0.5f;
        int nx = Mathf.Max(3, Mathf.RoundToInt(size.x / 1.6f)), nz = Mathf.Max(2, Mathf.RoundToInt(size.z / 1.6f));
        for (int i = 0; i <= nx; i++)
            for (int k = 0; k <= nz; k++)
            {
                bool edge = i == 0 || k == 0 || i == nx || k == nz;
                var p = new Vector3(c.x - hx + size.x * i / nx, y - (edge ? 0.25f : 0.9f), c.z - hz + size.z * k / nz);
                p += new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.2f, 0.2f), Random.Range(-0.3f, 0.3f));
                float s = edge ? Random.Range(1.6f, 2.4f) : Random.Range(2.2f, 3f);
                Ball(root, p, new Vector3(s * 1.2f, s * 0.75f, s), !edge);
            }
        // ذيل الغيمة من تحت
        for (int i = 0; i < 6; i++)
        {
            var p = new Vector3(c.x + Random.Range(-hx * 0.6f, hx * 0.6f), y - 1.8f - i * 0.25f, c.z + Random.Range(-hz * 0.5f, hz * 0.5f));
            float s = Mathf.Lerp(3.2f, 1.4f, i / 5f);
            Ball(root, p, new Vector3(s * 1.3f, s * 0.7f, s), true);
        }
        if (!main) puffs.Add(new Puff { t = root, start = root.position, speed = 0f, bob = 0.25f, phase = 1.3f });
    }

    // الغرض: بحر غيوم تحت وحوالين المطبخ، تتحرك على مهل.
    void CloudSea()
    {
        int count = style == 3 ? 34 : 26;
        for (int i = 0; i < count; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(10f, 34f);
            var p = area.center + new Vector3(Mathf.Cos(ang) * dist, Random.Range(-7f, -2.5f), Mathf.Sin(ang) * dist * 0.8f + 6f);
            // غيوم ورا المطبخ أعلى شوي عشان تنشاف بالخلفية
            if (p.z > area.max.z + 4f) p.y += Random.Range(2f, 6f);
            var t = Cloud(p, Random.Range(1.6f, 3.4f));
            puffs.Add(new Puff { t = t, start = t.position, speed = windSpeed * Random.Range(0.6f, 1.3f), bob = Random.Range(0.1f, 0.3f), phase = Random.Range(0f, 6f) });
        }
    }

    // الغرض: قوس قزح ورا المطبخ.
    void Rainbow()
    {
        Color[] cols =
        {
            new Color(1f, 0.42f, 0.42f), new Color(1f, 0.66f, 0.36f), new Color(1f, 0.9f, 0.4f),
            new Color(0.5f, 0.85f, 0.48f), new Color(0.42f, 0.68f, 1f), new Color(0.66f, 0.5f, 0.95f),
        };
        var root = new GameObject("Rainbow").transform;
        root.SetParent(transform, false);
        var center = new Vector3(area.center.x, area.min.y - 5f, area.max.z + 7f);
        for (int b = 0; b < cols.Length; b++)
        {
            var m = MakeMat(cols[b], 0.55f);
            float radius = 13f - b * 0.75f;
            for (int i = 0; i <= 40; i++)
            {
                float a = Mathf.PI * i / 40f;
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root, false);
                g.transform.position = center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                g.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
                g.transform.localScale = new Vector3(0.8f, 1.15f, 0.3f);
                var r = g.GetComponent<Renderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        // غيمتين عند رجلين القوس
        Cloud(center + new Vector3(-12f, 0.5f, 0f), 2.6f);
        Cloud(center + new Vector3(12f, 0.5f, 0f), 2.6f);
    }

    // الغرض: مناطيد ملونة طايرة بالسما.
    void Balloons()
    {
        Color[] cols = { new Color(1f, 0.45f, 0.5f), new Color(1f, 0.8f, 0.35f), new Color(0.45f, 0.75f, 1f), new Color(0.6f, 0.88f, 0.55f) };
        for (int i = 0; i < 5; i++)
        {
            var root = new GameObject("Balloon").transform;
            root.SetParent(transform, false);
            // على الجنبين وورا شوي عشان تنشاف من الكاميرا
            float side = i % 2 == 0 ? -1f : 1f;
            root.position = area.center + new Vector3(side * (area.size.x * 0.5f + Random.Range(1.5f, 4.5f)), Random.Range(0.5f, 3f), Random.Range(-1f, area.size.z * 0.5f + 6f));
            root.localScale = Vector3.one * Random.Range(1.2f, 1.6f);
            var top = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(top.GetComponent<Collider>());
            top.transform.SetParent(root, false);
            top.transform.localPosition = Vector3.zero;
            top.transform.localScale = new Vector3(2.2f, 2.6f, 2.2f);
            top.GetComponent<Renderer>().sharedMaterial = MakeMat(cols[i % cols.Length], 0.3f);
            var basket = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(basket.GetComponent<Collider>());
            basket.transform.SetParent(root, false);
            basket.transform.localPosition = new Vector3(0f, -2f, 0f);
            basket.transform.localScale = new Vector3(0.6f, 0.45f, 0.6f);
            basket.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(0.55f, 0.36f, 0.2f), 0f);
            puffs.Add(new Puff { t = root, start = root.position, speed = 0.4f, bob = 0.6f, phase = i * 1.7f });
        }
    }

    // الغرض: نجوم صغيرة تلمع بالخلفية.
    void Stars()
    {
        var m = MakeMat(new Color(1f, 0.95f, 0.75f), 1.6f);
        for (int i = 0; i < 160; i++)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(transform, false);
            Vector3 sp;
            // نجوم حوالين المطبخ ووراه وتحته (الكاميرا تطالع لتحت)، بس مو فوق المطبخ نفسه
            do sp = new Vector3(Random.Range(-24f, 24f), Random.Range(-9f, 5f), Random.Range(-8f, 30f));
            while (Mathf.Abs(sp.x) < area.size.x * 0.5f + 1.5f && Mathf.Abs(sp.z) < area.size.z * 0.5f + 2.5f && sp.y > -4f);
            g.transform.position = area.center + sp;
            g.transform.localScale = Vector3.one * Random.Range(0.12f, 0.3f);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // قمر
        var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(moon.GetComponent<Collider>());
        moon.transform.SetParent(transform, false);
        moon.transform.position = area.center + new Vector3(-area.size.x * 0.5f - 4f, 1.5f, area.size.z * 0.5f + 8f);
        moon.transform.localScale = Vector3.one * 2.6f;
        moon.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(1f, 0.97f, 0.85f), 1.2f);
    }

    // الغرض: الغيوم تمشي مع الهوا وترجع من الجهة الثانية، والعاصفة فيها برق.
    struct Wob { public Transform t; public float y, ph, amp; public Vector3 s; }
    readonly List<Wob> wobble = new List<Wob>();

    void Update()
    {
        float t = Time.time;
        float wspeed = style == 3 || style == 5 ? 1.6f : 0.9f;
        for (int i = 0; i < wobble.Count; i++)
        {
            var w = wobble[i];
            if (w.t == null) continue;
            float k = Mathf.Sin(t * wspeed + w.ph);
            var p = w.t.position; p.y = w.y + k * w.amp; w.t.position = p;
            w.t.localScale = w.s * (1f + k * 0.04f);
        }
        for (int i = 0; i < puffs.Count; i++)
        {
            var p = puffs[i];
            if (p.t == null) continue;
            float x = p.start.x + p.speed * t;
            // لو طلعت بعيد ترجع من اليسار
            float span = 70f;
            x = area.center.x - span * 0.5f + Mathf.Repeat(x - (area.center.x - span * 0.5f), span);
            if (p.speed == 0f) x = p.start.x;
            p.t.position = new Vector3(x, p.start.y + Mathf.Sin(t * 0.6f + p.phase) * p.bob, p.start.z);
        }
        if (style == 5 && sun != null && t > thunderAt)
        {
            StartCoroutine(Thunder());
            thunderAt = t + Random.Range(7f, 14f);
        }
    }

    // الغرض: ومضة برق.
    IEnumerator Thunder()
    {
        float baseI = sun.intensity;
        var cams = FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
        for (int k = 0; k < 2; k++)
        {
            sun.intensity = 2.4f;
            foreach (var c in cams) if (c != null) c.backgroundColor = new Color(0.85f, 0.88f, 0.95f);
            yield return new WaitForSeconds(0.07f);
            sun.intensity = baseI;
            foreach (var c in cams) if (c != null) c.backgroundColor = skyColor;
            yield return new WaitForSeconds(0.12f);
        }
    }
}
