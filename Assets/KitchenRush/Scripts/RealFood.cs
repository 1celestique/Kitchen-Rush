using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: أشكال أكل واقعية (فراولة، بيض، كيس طحين، طماطم، دونات، برتقال، كب كيك) بدل الكرات والمكعبات.
// تنصنع بالكود (أشكال مدورة ناعمة) فما تحتاج ملفات موديلات.

// الغرض: يصنع أشكال أكل واقعية ويحطها مكان الأشكال البسيطة.
public static class RealFood
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    static readonly Dictionary<Ingredient, GameObject> templates = new Dictionary<Ingredient, GameObject>();

    // ===== المكونات (للأغراض اللي تمسكها نينا) =====

    // الغرض: قالب مخفي للمكون لو له شكل واقعي (بيض، طحين، فراولة)، وإلا null.
    public static GameObject For(Ingredient ing)
    {
        if (ing != Ingredient.Egg && ing != Ingredient.Flour && ing != Ingredient.Strawberry) return null;
        GameObject t;
        if (templates.TryGetValue(ing, out t) && t != null) return t;
        var root = new GameObject("RealFood_" + ing);
        Object.DontDestroyOnLoad(root);
        root.SetActive(false);
        Build(ing, root.transform, 1f);
        templates[ing] = root;
        return root;
    }

    // الغرض: حجم المكون بعد ما يتوحد مقاسه (البيضة والفراولة أصغر من الكيس).
    public static float Scale(Ingredient ing)
    {
        if (ing == Ingredient.Egg) return 0.55f;
        if (ing == Ingredient.Strawberry) return 0.62f;
        if (ing == Ingredient.Flour) return 0.95f;
        return 1f;
    }

    // الغرض: يبني الشكل الواقعي تحت parent (حجمه تقريباً size).
    public static void Build(Ingredient ing, Transform parent, float size)
    {
        switch (ing)
        {
            case Ingredient.Egg: Egg(parent, size); break;
            case Ingredient.Flour: FlourBag(parent, size); break;
            case Ingredient.Strawberry: Strawberry(parent, size); break;
        }
    }

    // ===== أكل القائمة الرئيسية =====

    // الغرض: يبني أكلة بالاسم (للكواكب اللي تدور بالقائمة).
    public static bool BuildDish(string name, Transform parent, float size)
    {
        switch (name)
        {
            case "Tomato": Tomato(parent, size); return true;
            case "Donut": Donut(parent, size); return true;
            case "Strawberry": Strawberry(parent, size); return true;
            case "Orange": Orange(parent, size); return true;
            case "Cupcake": Cupcake(parent, size); return true;
        }
        return false;
    }

    // ===== الأشكال =====

    static void Egg(Transform p, float s)
    {
        // بيضة: أعرض تحت وأنحف فوق
        var prof = new List<Vector2>();
        for (int i = 0; i <= 16; i++)
        {
            float t = i / 16f;
            float a = t * Mathf.PI;
            float r = Mathf.Sin(a) * (0.36f - 0.06f * t);
            prof.Add(new Vector2(r, -Mathf.Cos(a) * 0.5f));
        }
        Part(p, Lathe("egg", prof, 24), Mat("RF_Egg", new Color(0.97f, 0.9f, 0.78f), 0.55f), new Vector3(0f, 0.5f * s, 0f), Vector3.one * s);
    }

    static void Strawberry(Transform p, float s)
    {
        // جسم الفراولة: رأس تحت مدبب وفوق عريض
        var prof = new List<Vector2>();
        for (int i = 0; i <= 18; i++)
        {
            float t = i / 18f;           // 0 تحت، 1 فوق
            float r = 0.44f * Mathf.Pow(Mathf.Sin(Mathf.PI * 0.5f * Mathf.Min(1f, t * 1.15f)), 0.75f);
            if (t > 0.86f) r *= 1f - (t - 0.86f) / 0.14f * 0.6f;
            prof.Add(new Vector2(r, t));
        }
        prof.Add(new Vector2(0f, 1f));
        var body = Part(p, Lathe("strawberry", prof, 22), Mat("RF_Strawberry", new Color(0.86f, 0.08f, 0.14f), 0.7f), Vector3.zero, Vector3.one * s);
        // البذور الصغيرة
        var seed = Mat("RF_Seed", new Color(1f, 0.86f, 0.45f), 0.4f);
        var rnd = new System.Random(7);
        for (int i = 0; i < 34; i++)
        {
            float t = 0.12f + (float)rnd.NextDouble() * 0.7f;
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float r = 0.44f * Mathf.Pow(Mathf.Sin(Mathf.PI * 0.5f * Mathf.Min(1f, t * 1.15f)), 0.75f);
            var sp = new Vector3(Mathf.Cos(a) * r, t, Mathf.Sin(a) * r) * s;
            var g = Prim(p, PrimitiveType.Sphere, seed, sp, new Vector3(0.035f, 0.05f, 0.035f) * s);
            g.transform.localRotation = Quaternion.LookRotation(new Vector3(sp.x, 0f, sp.z).normalized + Vector3.up * 0.2f);
        }
        // الورق الأخضر فوق
        var leaf = Mat("RF_Leaf", new Color(0.22f, 0.58f, 0.2f), 0.35f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f;
            var l = Prim(p, PrimitiveType.Sphere, leaf, new Vector3(0f, 0.98f * s, 0f), new Vector3(0.12f, 0.03f, 0.34f) * s);
            l.transform.localRotation = Quaternion.Euler(-12f, a, 0f);
            l.transform.localPosition += l.transform.forward * 0.13f * s;
        }
        Prim(p, PrimitiveType.Cylinder, leaf, new Vector3(0f, 1.08f * s, 0f), new Vector3(0.04f, 0.08f, 0.04f) * s);
        body.name = "Strawberry";
    }

    static void FlourBag(Transform p, float s)
    {
        // كيس طحين ورقي: جسم، طرف مطوي فوق، وشريط أزرق عليه
        var paper = Mat("RF_Paper", new Color(0.95f, 0.92f, 0.84f), 0.15f);
        var band = Mat("RF_Band", new Color(0.3f, 0.5f, 0.85f), 0.3f);
        var dust = Mat("RF_Dust", new Color(1f, 1f, 0.98f), 0.05f);
        Prim(p, PrimitiveType.Cube, paper, new Vector3(0f, 0.4f, 0f) * s, new Vector3(0.6f, 0.8f, 0.4f) * s);
        var top = Prim(p, PrimitiveType.Cube, paper, new Vector3(0f, 0.86f, -0.04f) * s, new Vector3(0.6f, 0.14f, 0.3f) * s);
        top.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
        Prim(p, PrimitiveType.Cube, band, new Vector3(0f, 0.42f, 0f) * s, new Vector3(0.61f, 0.22f, 0.41f) * s);
        Prim(p, PrimitiveType.Sphere, dust, new Vector3(0f, 0.42f, -0.205f) * s, new Vector3(0.26f, 0.14f, 0.02f) * s);
        // شوية طحين منثور تحت
        Prim(p, PrimitiveType.Sphere, dust, new Vector3(0.18f, 0.01f, -0.2f) * s, new Vector3(0.3f, 0.02f, 0.2f) * s);
    }

    static void Tomato(Transform p, float s)
    {
        var prof = new List<Vector2>();
        for (int i = 0; i <= 16; i++)
        {
            float a = i / 16f * Mathf.PI;
            prof.Add(new Vector2(Mathf.Sin(a) * 0.5f, -Mathf.Cos(a) * 0.4f));
        }
        Part(p, Lathe("tomato", prof, 26), Mat("RF_Tomato", new Color(0.9f, 0.16f, 0.1f), 0.75f), Vector3.zero, Vector3.one * s);
        var leaf = Mat("RF_Leaf", new Color(0.22f, 0.58f, 0.2f), 0.35f);
        for (int i = 0; i < 5; i++)
        {
            var l = Prim(p, PrimitiveType.Sphere, leaf, new Vector3(0f, 0.39f * s, 0f), new Vector3(0.08f, 0.02f, 0.26f) * s);
            l.transform.localRotation = Quaternion.Euler(-8f, i * 72f, 0f);
            l.transform.localPosition += l.transform.forward * 0.1f * s;
        }
        Prim(p, PrimitiveType.Cylinder, leaf, new Vector3(0f, 0.45f * s, 0f), new Vector3(0.04f, 0.06f, 0.04f) * s);
    }

    static void Orange(Transform p, float s)
    {
        var prof = new List<Vector2>();
        for (int i = 0; i <= 16; i++)
        {
            float a = i / 16f * Mathf.PI;
            prof.Add(new Vector2(Mathf.Sin(a) * 0.5f, -Mathf.Cos(a) * 0.47f));
        }
        Part(p, Lathe("orange", prof, 26), Mat("RF_Orange", new Color(1f, 0.55f, 0.1f), 0.45f), Vector3.zero, Vector3.one * s);
        Prim(p, PrimitiveType.Sphere, Mat("RF_Leaf", new Color(0.22f, 0.58f, 0.2f), 0.35f), new Vector3(0.06f, 0.47f, 0f) * s, new Vector3(0.18f, 0.03f, 0.1f) * s);
    }

    static void Donut(Transform p, float s)
    {
        Part(p, Torus("donut", 0.34f, 0.17f, 28, 14, 1f), Mat("RF_Dough", new Color(0.86f, 0.6f, 0.32f), 0.3f), Vector3.zero, Vector3.one * s);
        // كريمة وردية فوق
        Part(p, Torus("icing", 0.34f, 0.15f, 28, 14, 0.55f), Mat("RF_Icing", new Color(1f, 0.58f, 0.75f), 0.75f), new Vector3(0f, 0.045f, 0f) * s, Vector3.one * s);
        Color[] sc = { new Color(1f, 1f, 1f), new Color(0.4f, 0.75f, 1f), new Color(1f, 0.9f, 0.3f), new Color(0.5f, 0.9f, 0.5f) };
        var rnd = new System.Random(3);
        for (int i = 0; i < 26; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float r = 0.34f + ((float)rnd.NextDouble() - 0.5f) * 0.16f;
            var sp = Prim(p, PrimitiveType.Capsule, Mat("RF_Sprinkle" + (i % 4), sc[i % 4], 0.6f), new Vector3(Mathf.Cos(a) * r, 0.17f, Mathf.Sin(a) * r) * s, new Vector3(0.02f, 0.035f, 0.02f) * s);
            sp.transform.localRotation = Quaternion.Euler(90f, (float)rnd.NextDouble() * 360f, 0f);
        }
    }

    static void Cupcake(Transform p, float s)
    {
        // الكوب الورقي (مخطط) وفوقه كريمة ملفوفة وكرزة
        var prof = new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.32f, 0f), new Vector2(0.42f, 0.42f), new Vector2(0f, 0.42f) };
        Part(p, Lathe("cupcase", prof, 20), Mat("RF_Case", new Color(0.55f, 0.75f, 1f), 0.3f), new Vector3(0f, -0.4f, 0f) * s, Vector3.one * s);
        var cream = Mat("RF_Cream", new Color(1f, 0.93f, 0.97f), 0.6f);
        Part(p, Torus("swirl1", 0.3f, 0.14f, 22, 12, 1f), cream, new Vector3(0f, 0.08f, 0f) * s, Vector3.one * s);
        Part(p, Torus("swirl2", 0.2f, 0.12f, 22, 12, 1f), cream, new Vector3(0f, 0.22f, 0f) * s, Vector3.one * s);
        Prim(p, PrimitiveType.Sphere, cream, new Vector3(0f, 0.32f, 0f) * s, new Vector3(0.2f, 0.18f, 0.2f) * s);
        Prim(p, PrimitiveType.Sphere, Mat("RF_Cherry", new Color(0.85f, 0.05f, 0.12f), 0.85f), new Vector3(0f, 0.45f, 0f) * s, Vector3.one * 0.13f * s);
    }

    // ===== أدوات =====

    // الغرض: مجسم دوران (يلف خط حول المحور) عشان الأشكال تطلع ناعمة ومدورة.
    static Mesh Lathe(string key, List<Vector2> prof, int seg)
    {
        Mesh m;
        if (meshes.TryGetValue(key, out m) && m != null) return m;
        var v = new List<Vector3>();
        var tri = new List<int>();
        int n = prof.Count;
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            float c = Mathf.Cos(a), sn = Mathf.Sin(a);
            foreach (var q in prof) v.Add(new Vector3(q.x * c, q.y, q.x * sn));
        }
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < n - 1; j++)
            {
                int a0 = i * n + j, a1 = a0 + 1, b0 = (i + 1) * n + j, b1 = b0 + 1;
                tri.Add(a0); tri.Add(a1); tri.Add(b0);
                tri.Add(b0); tri.Add(a1); tri.Add(b1);
            }
        m = new Mesh { name = "RF_" + key };
        m.SetVertices(v);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        meshes[key] = m;
        return m;
    }

    // الغرض: حلقة (دونات). flat يقطع النص اللي تحت (للكريمة).
    static Mesh Torus(string key, float R, float r, int seg, int side, float flat)
    {
        Mesh m;
        if (meshes.TryGetValue(key, out m) && m != null) return m;
        var v = new List<Vector3>();
        var tri = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            for (int j = 0; j <= side; j++)
            {
                float b = j * Mathf.PI * 2f / side;
                float y = Mathf.Sin(b) * r;
                if (flat < 1f && y < 0f) y *= 1f - flat;
                float d = R + Mathf.Cos(b) * r;
                v.Add(new Vector3(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d));
            }
        }
        int w = side + 1;
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < side; j++)
            {
                int a0 = i * w + j, a1 = a0 + 1, b0 = (i + 1) * w + j, b1 = b0 + 1;
                tri.Add(a0); tri.Add(a1); tri.Add(b0);
                tri.Add(a1); tri.Add(b1); tri.Add(b0);
            }
        m = new Mesh { name = "RF_" + key };
        m.SetVertices(v);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        meshes[key] = m;
        return m;
    }

    static GameObject Part(Transform p, Mesh mesh, Material mat, Vector3 pos, Vector3 scale)
    {
        var g = new GameObject("Part");
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        return g;
    }

    static GameObject Prim(Transform p, PrimitiveType type, Material mat, Vector3 pos, Vector3 scale)
    {
        var g = GameObject.CreatePrimitive(type);
        var c = g.GetComponent<Collider>();
        if (c != null) Object.Destroy(c);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    static Material Mat(string key, Color c, float smooth)
    {
        Material m;
        if (mats.TryGetValue(key, out m) && m != null) return m;
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        m = new Material(sh) { name = key };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        mats[key] = m;
        return m;
    }

    // ===== الخزانات: نحط شكل واقعي فوق خزانة البيض والطحين والفراولة =====

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene sc, LoadSceneMode mode)
    {
        foreach (var crate in Object.FindObjectsByType<Crate>(FindObjectsInactive.Exclude))
        {
            var ing = crate.ingredient;
            if (ing != Ingredient.Egg && ing != Ingredient.Flour && ing != Ingredient.Strawberry) continue;
            if (crate.transform.Find("RealShow") != null) continue;
            // نخفي الكرة البسيطة اللي فوق الخزانة
            float top = 0.9f;
            foreach (Transform c in crate.transform)
            {
                var r = c.GetComponent<Renderer>();
                if (r == null || c.name != "Sphere") continue;
                top = c.localPosition.y - c.localScale.y * 0.5f;
                r.enabled = false;
            }
            var show = new GameObject("RealShow").transform;
            show.SetParent(crate.transform, false);
            show.localPosition = new Vector3(0f, top, 0f);
            if (ing == Ingredient.Flour) { Build(ing, show, 0.34f); continue; }
            // كومة صغيرة: 3 حبات
            Vector3[] spots = { new Vector3(-0.1f, 0f, 0.02f), new Vector3(0.1f, 0f, -0.03f), new Vector3(0f, 0.05f, 0.1f) };
            foreach (var sp in spots)
            {
                var one = new GameObject("One").transform;
                one.SetParent(show, false);
                one.localPosition = sp;
                one.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), ing == Ingredient.Egg ? 75f : 0f);
                Build(ing, one, ing == Ingredient.Egg ? 0.17f : 0.16f);
            }
        }
    }
}
