using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: مراحل الأونلاين: المطبخ طاير بالفضاء (نجوم، كواكب، سديم ملون، نيازك، أقمار صناعية).
// ما يغير اللعب: بس الخلفية والجو حول المطبخ.

// الغرض: يُضاف جو الفضاء حول مطبخ الأونلاين.
public class SkyKitchen : MonoBehaviour
{
    // أشياء نخفي شكلها لو المرحلة مو مبنية للفضاء (تبقى تصد اللاعبة عادي، بس ما تنشاف)
    static readonly string[] HideNames =
    {
        "Wall_", "Wainscot", "Backsplash", "Dining_Window", "Window_", "Deco_", "Base", "Sign_", "Hood", "Shelf_", "Storage_Rack", "Ceiling", "Outside", "Street", "Ground",
    };

    // الغرض: كل ما ينفتح مشهد، لو إحنا بمرحلة أونلاين نضيف الفضاء.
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

    struct Drift { public Transform t; public Vector3 start, spin; public float speed, bob, phase; }
    readonly List<Drift> drifts = new List<Drift>();
    readonly List<Transform> twinkle = new List<Transform>();
    readonly List<Vector3> twinkleBase = new List<Vector3>();
    readonly List<Transform> spinners = new List<Transform>();
    Light sun;
    int style;
    float meteorAt;
    Color spaceColor;
    Bounds area;

    IEnumerator Start()
    {
        // نستنى إطار عشان جو المطعم القديم يخلص، وبعدين نغطيه
        yield return null;
        style = Mathf.Clamp(LevelData.Online, 0, 6);
        bool built = SceneManager.GetActiveScene().name.StartsWith("sky");
        if (!built) HideRoom();
        // لو المرحلة قديمة (غيوم) نخفي الغيوم
        var cp = GameObject.Find("Cloud_Puffs");
        if (cp != null) foreach (var r in cp.GetComponentsInChildren<Renderer>()) r.enabled = false;
        FindArea();
        SpaceLook();
        Stars();
        Nebula();
        // الكواكب والصخور والأقمار كانت تدخل من زوايا الشاشة وتلخبط وقت اللعب: شلناها،
        // ونخلي الجو للنجوم والسديم بس (والنيازك بمرحلة Meteor Shower بس)
        meteorAt = Time.time + Random.Range(3f, 6f);
        FitCamera();
    }

    // الغرض: الكاميرا تبين المطبخ كامل (كل اللاعبات والمحطات) بدل ما تلحقني وتقص أطرافه.
    // تتعدل على حسب شكل الشاشة (جوال عريض أو كمبيوتر).
    int fitW, fitH;
    void FitCamera()
    {
        var cam = Camera.main;
        if (cam == null) return;
        fitW = Screen.width; fitH = Screen.height;
        var kc = cam.GetComponent<KitchenCamera>();
        if (kc != null) kc.enabled = false;
        // المطبخ + الأغراض فوق الطاولات + الممشى قدام عشان الزباين
        Vector3 lo = area.min, hi = area.max;
        lo.y = 0f; hi.y = 1.6f;
        lo.z -= 1.3f;
        var pts = new Vector3[8];
        for (int i = 0; i < 8; i++) pts[i] = new Vector3((i & 1) == 0 ? lo.x : hi.x, (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z);
        Vector3 center = new Vector3((lo.x + hi.x) * 0.5f, 0.4f, (lo.z + hi.z) * 0.5f);
        var rot = Quaternion.Euler(56f, 0f, 0f);
        cam.fieldOfView = 40f;
        cam.transform.rotation = rot;
        Vector3 back = rot * Vector3.back;
        float near = 4f, far = 60f;
        for (int it = 0; it < 30; it++)
        {
            float d = (near + far) * 0.5f;
            cam.transform.position = center + back * d;
            bool ok = true;
            foreach (var p in pts)
            {
                var v = cam.WorldToViewportPoint(p);
                // فوق مساحة للطلبات والنقاط، وتحت مساحة للأزرار
                if (v.z <= 0f || v.x < 0.03f || v.x > 0.97f || v.y < 0.08f || v.y > 0.8f) { ok = false; break; }
            }
            if (ok) far = d; else near = d;
        }
        cam.transform.position = center + back * far;
    }

    // الغرض: مادة لامعة شوي.
    static Material MakeMat(Color c, float glow, float smooth = 0.3f)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (glow > 0f && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
        }
        return m;
    }

    // الغرض: مادة شفافة ناعمة (للسديم وحلقة الكوكب).
    static Material SoftMat(Color c)
    {
        var sh = Shader.Find("Sprites/Default");
        if (sh == null) return MakeMat(new Color(c.r, c.g, c.b), 0.5f);
        var m = new Material(sh);
        m.color = c;
        m.mainTexture = SoftDot();
        return m;
    }

    static Texture2D softDot;
    static Texture2D SoftDot()
    {
        if (softDot != null) return softDot;
        int n = 64;
        softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f - 0.5f, n / 2f - 0.5f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                softDot.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        softDot.Apply();
        return softDot;
    }

    // الغرض: تُخفى الجدران والشبابيك والزينة (شكلها بس).
    void HideRoom()
    {
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            Transform p = r.transform;
            bool hide = false;
            for (int up = 0; up < 3 && p != null && !hide; up++, p = p.parent)
                foreach (var h in HideNames) if (p.name.StartsWith(h)) { hide = true; break; }
            if (!hide && r.bounds.min.y > 1.45f && r.GetComponentInParent<Station>() == null && r.GetComponentInParent<KitchenItem>() == null
                && r.GetComponentInParent<Camera>() == null && r.GetComponentInParent<NetPlayer>() == null) hide = true;
            if (hide) r.enabled = false;
        }
    }

    // الغرض: يُحسَب مكان المطبخ (الأرضيات).
    void FindArea()
    {
        bool any = false;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (!r.name.StartsWith("Floor") || r.name.Contains("Walkway")) continue;
            if (!any) { area = r.bounds; any = true; } else area.Encapsulate(r.bounds);
        }
        if (!any) area = new Bounds(new Vector3(0f, -0.1f, 0f), new Vector3(12f, 0.2f, 6f));
    }

    // الغرض: لون الفضاء والنور حسب المرحلة.
    void SpaceLook()
    {
        Color[] bg =
        {
            new Color(0.04f, 0.04f, 0.12f), new Color(0.07f, 0.03f, 0.13f), new Color(0.03f, 0.07f, 0.13f), new Color(0.03f, 0.04f, 0.1f),
            new Color(0.1f, 0.04f, 0.1f), new Color(0.07f, 0.02f, 0.05f), new Color(0.02f, 0.02f, 0.08f),
        };
        spaceColor = bg[style];
        foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
        {
            if (c.targetTexture != null) continue;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = spaceColor;
        }
        // نور واضح عشان المطبخ ينشاف زين
        Color amb = new Color(0.72f, 0.75f, 0.92f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = amb;
        RenderSettings.ambientEquatorColor = amb * 0.85f;
        RenderSettings.ambientGroundColor = amb * 0.6f;
        RenderSettings.fog = false;
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun != null) { sun.color = new Color(1f, 0.97f, 0.94f); sun.intensity = 1.15f; }
    }

    // الغرض: نجوم صغيرة حوالين المطبخ وتحته وبعيد (بعضها يلمع).
    void Stars()
    {
        var m = MakeMat(new Color(1f, 0.96f, 0.85f), 2.2f);
        var m2 = MakeMat(new Color(0.7f, 0.85f, 1f), 2.2f);
        for (int i = 0; i < 260; i++)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(g.GetComponent<Collider>());
            g.name = "Star";
            g.transform.SetParent(transform, false);
            Vector3 sp;
            int guard = 0;
            do sp = new Vector3(Random.Range(-30f, 30f), Random.Range(-16f, 4f), Random.Range(-10f, 36f));
            while (Mathf.Abs(sp.x) < area.size.x * 0.5f + 1.5f && Mathf.Abs(sp.z) < area.size.z * 0.5f + 3f && sp.y > -6f && ++guard < 20);
            g.transform.position = area.center + sp;
            g.transform.localScale = Vector3.one * Random.Range(0.06f, 0.2f);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = i % 4 == 0 ? m2 : m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (i % 3 == 0) { twinkle.Add(g.transform); twinkleBase.Add(g.transform.localScale); }
        }
    }

    // الغرض: سحب ملونة شفافة بعيدة (سديم).
    void Nebula()
    {
        Color[][] cols =
        {
            new[] { new Color(0.3f, 0.4f, 1f, 0.22f), new Color(0.7f, 0.3f, 0.9f, 0.18f) },
            new[] { new Color(0.75f, 0.35f, 1f, 0.24f), new Color(1f, 0.4f, 0.7f, 0.16f) },
            new[] { new Color(1f, 0.45f, 0.6f, 0.2f), new Color(0.4f, 0.9f, 1f, 0.2f), new Color(1f, 0.9f, 0.4f, 0.14f) },
            new[] { new Color(0.3f, 0.9f, 0.75f, 0.2f), new Color(0.3f, 0.5f, 1f, 0.18f) },
            new[] { new Color(1f, 0.55f, 0.3f, 0.22f), new Color(1f, 0.35f, 0.6f, 0.18f) },
            new[] { new Color(1f, 0.25f, 0.25f, 0.2f), new Color(0.5f, 0.2f, 0.6f, 0.2f) },
            new[] { new Color(1f, 0.85f, 0.4f, 0.2f), new Color(0.5f, 0.4f, 1f, 0.2f) },
        };
        var cs = cols[style];
        var cam = Camera.main;
        for (int i = 0; i < 7; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Nebula";
            q.transform.SetParent(transform, false);
            var p = area.center + new Vector3(Random.Range(-22f, 22f), Random.Range(-14f, -5f), Random.Range(4f, 26f));
            q.transform.position = p;
            if (cam != null) q.transform.rotation = Quaternion.LookRotation(p - cam.transform.position);
            float s = Random.Range(12f, 22f);
            q.transform.localScale = new Vector3(s * Random.Range(1f, 1.6f), s, 1f);
            q.transform.Rotate(0f, 0f, Random.Range(0f, 360f), Space.Self);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = SoftMat(cs[i % cs.Length]);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // الغرض: كواكب كبيرة بعيدة (بعضها له حلقة).
    void Planets()
    {
        Color[] pc = { new Color(0.55f, 0.45f, 0.95f), new Color(1f, 0.65f, 0.45f), new Color(0.4f, 0.8f, 0.85f), new Color(0.95f, 0.5f, 0.6f) };
        Vector3[] spots =
        {
            new Vector3(-area.size.x * 0.5f - 7f, -4f, 14f), new Vector3(area.size.x * 0.5f + 8f, -7f, 20f),
            new Vector3(-4f, -14f, 6f), new Vector3(area.size.x * 0.5f + 5f, 0.5f, area.size.z * 0.5f + 10f),
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(g.GetComponent<Collider>());
            g.name = "Planet";
            g.transform.SetParent(transform, false);
            g.transform.position = area.center + spots[i];
            float s = i == 2 ? 7f : Random.Range(2.6f, 4.6f);
            g.transform.localScale = Vector3.one * s;
            var col = pc[(i + style) % pc.Length];
            g.GetComponent<Renderer>().sharedMaterial = MakeMat(col, 0.35f, 0.15f);
            // حزام لون أغمق كأن عليه خطوط
            var band = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(band.GetComponent<Collider>());
            band.transform.SetParent(g.transform, false);
            band.transform.localScale = new Vector3(1.01f, 0.25f, 1.01f);
            band.GetComponent<Renderer>().sharedMaterial = MakeMat(col * 0.75f, 0.25f, 0.15f);
            if (i == 1 || (i == 0 && style % 2 == 0))
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(ring.GetComponent<Collider>());
                ring.transform.SetParent(g.transform, false);
                ring.transform.localScale = new Vector3(2f, 0.005f, 2f);
                ring.transform.localRotation = Quaternion.Euler(18f, 0f, -14f);
                ring.GetComponent<Renderer>().sharedMaterial = SoftMat(new Color(1f, 0.9f, 0.75f, 0.55f));
            }
            spinners.Add(g.transform);
        }
    }

    // الغرض: صخور فضائية تطفو وتلف.
    void Asteroids(int count)
    {
        var m = MakeMat(new Color(0.42f, 0.4f, 0.46f), 0f, 0.1f);
        var m2 = MakeMat(new Color(0.55f, 0.5f, 0.52f), 0f, 0.1f);
        for (int i = 0; i < count; i++)
        {
            var root = new GameObject("Asteroid").transform;
            root.SetParent(transform, false);
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(area.size.x * 0.5f + 3f, area.size.x * 0.5f + 16f);
            root.position = area.center + new Vector3(Mathf.Cos(ang) * dist, Random.Range(-6f, -1.5f), Mathf.Sin(ang) * dist * 0.7f + 5f);
            int n = Random.Range(2, 4);
            float size = Random.Range(0.5f, 1.6f);
            for (int k = 0; k < n; k++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root, false);
                g.transform.localPosition = Random.insideUnitSphere * size * 0.35f;
                g.transform.localScale = new Vector3(Random.Range(0.7f, 1.1f), Random.Range(0.55f, 0.9f), Random.Range(0.7f, 1.1f)) * size;
                g.GetComponent<Renderer>().sharedMaterial = k % 2 == 0 ? m : m2;
            }
            drifts.Add(new Drift
            {
                t = root, start = root.position, speed = style == 3 ? Random.Range(0.5f, 1.2f) : Random.Range(0.1f, 0.3f),
                bob = Random.Range(0.1f, 0.4f), phase = Random.Range(0f, 6f), spin = Random.insideUnitSphere * 25f,
            });
        }
    }

    // الغرض: أقمار صناعية صغيرة تمر.
    void Satellites()
    {
        var body = MakeMat(new Color(0.85f, 0.87f, 0.92f), 0.1f, 0.8f);
        var panel = MakeMat(new Color(0.25f, 0.45f, 0.95f), 0.6f, 0.9f);
        for (int i = 0; i < 4; i++)
        {
            var root = new GameObject("Satellite").transform;
            root.SetParent(transform, false);
            root.position = area.center + new Vector3(Random.Range(-20f, 20f), Random.Range(-3f, 2f), Random.Range(6f, 20f));
            var b = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(root, false);
            b.transform.localScale = new Vector3(0.4f, 0.35f, 0.4f);
            b.GetComponent<Renderer>().sharedMaterial = body;
            for (int s = -1; s <= 1; s += 2)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(root, false);
                p.transform.localPosition = new Vector3(0.75f * s, 0f, 0f);
                p.transform.localScale = new Vector3(1f, 0.04f, 0.45f);
                p.GetComponent<Renderer>().sharedMaterial = panel;
            }
            drifts.Add(new Drift { t = root, start = root.position, speed = Random.Range(0.6f, 1.2f), bob = 0.2f, phase = Random.Range(0f, 6f), spin = new Vector3(0f, 20f, 8f) });
        }
    }

    void Update()
    {
        // لو تغير حجم الشاشة (شاشة كاملة، تدوير الجوال) نعيد ضبط الكاميرا
        if (fitW != 0 && (Screen.width != fitW || Screen.height != fitH)) FitCamera();
        float t = Time.time;
        for (int i = 0; i < drifts.Count; i++)
        {
            var d = drifts[i];
            if (d.t == null) continue;
            float span = 80f;
            float x = d.start.x + d.speed * t;
            x = area.center.x - span * 0.5f + Mathf.Repeat(x - (area.center.x - span * 0.5f), span);
            d.t.position = new Vector3(x, d.start.y + Mathf.Sin(t * 0.6f + d.phase) * d.bob, d.start.z);
            d.t.Rotate(d.spin * Time.deltaTime, Space.Self);
        }
        for (int i = 0; i < twinkle.Count; i++)
            if (twinkle[i] != null) twinkle[i].localScale = twinkleBase[i] * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 2f + i)));
        foreach (var s in spinners) if (s != null) s.Rotate(0f, 4f * Time.deltaTime, 0f, Space.Self);
        // نيازك تمر (أكثر بمرحلة العاصفة)
        if (style == 5 && t > meteorAt)
        {
            StartCoroutine(Meteor());
            meteorAt = t + (style == 5 ? Random.Range(1.2f, 3f) : Random.Range(5f, 10f));
        }
    }

    // الغرض: نيزك يعدي بسرعة ويختفي.
    IEnumerator Meteor()
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(g.GetComponent<Collider>());
        g.name = "Meteor";
        g.transform.SetParent(transform, false);
        var col = style == 5 ? new Color(1f, 0.5f, 0.3f) : new Color(0.8f, 0.9f, 1f);
        g.GetComponent<Renderer>().sharedMaterial = MakeMat(col, 3f);
        Vector3 from = area.center + new Vector3(Random.Range(-25f, 5f), Random.Range(2f, 6f), Random.Range(10f, 28f));
        Vector3 dir = new Vector3(Random.Range(0.8f, 1.2f), -Random.Range(0.35f, 0.6f), -Random.Range(0.1f, 0.3f)).normalized;
        g.transform.localScale = new Vector3(0.12f, 1.4f, 0.12f);
        g.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
        for (float k = 0f; k < 1.4f; k += Time.deltaTime)
        {
            g.transform.position = from + dir * k * 22f;
            yield return null;
        }
        Destroy(g);
    }
}
