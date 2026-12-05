using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: الأثاث والنباتات والمفتاح كانت مربعات وكرات جاهزة، فطلعت شكلها صناعي.
// هنا نرسم أشكال خاصة باللعبة بالكود (كلها من صنعنا، بدون ملفات من برا):
// - كنبة وكرسي بزوايا مدورة ومخدات منفوخة، وطاولة بحواف ناعمة وأرجل مخروطية
// - نباتات بأوراق حقيقية الشكل (منحنية ولها عرق بالنص) وأصيص له حافة
// - مفتاح بحلقة وأسنان
// نبدّل بس القطع البسيطة (Cube/Cylinder/Sphere) وتبقى الأشياء الثانية (الأضواء، الجدة الجالسة...).
public class PropUpgrade : MonoBehaviour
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
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t == null || t.GetComponent<PropDone>() != null) continue;
            switch (t.name)
            {
                case "Sofa": Sofa(t); break;
                case "Armchair": Armchair(t); break;
                case "CoffeeTable": CoffeeTable(t); break;
                case "BigPlant": BigPlant(t); break;
                case "Plant": SmallPlant(t); break;
                case "Truck_Keys": Keys(t); break;
                case "CloudPedestal": SkyCounter(t); break;
            }
        }
    }

    // ===== أدوات =====

    // الغرض: نجمع مواد القطع القديمة (بالاسم) ونمسح القطع البسيطة.
    static Dictionary<string, Material> Strip(Transform root, out float scale)
    {
        var mats = new Dictionary<string, Material>();
        var kill = new List<GameObject>();
        scale = 1f;
        foreach (Transform c in root)
        {
            if (c.name != "Cube" && c.name != "Cylinder" && c.name != "Sphere" && c.name != "Capsule") continue;
            var r = c.GetComponent<Renderer>();
            if (r == null) continue;
            var m = r.sharedMaterial;
            if (m != null && !mats.ContainsKey(m.name)) mats[m.name] = m;
            kill.Add(c.gameObject);
        }
        foreach (var g in kill) { g.SetActive(false); Destroy(g); }
        root.gameObject.AddComponent<PropDone>();
        return mats;
    }

    static Material Pick(Dictionary<string, Material> mats, string contains, Color fallback)
    {
        foreach (var kv in mats) if (kv.Key.Contains(contains)) return kv.Value;
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(sh != null ? sh : Shader.Find("Standard"));
        m.color = fallback;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", fallback);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
        return m;
    }

    static GameObject Piece(Transform parent, string name, Mesh mesh, Material m, Vector3 lp, Vector3 euler)
    {
        var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        g.transform.SetParent(parent, false);
        g.transform.localPosition = lp;
        g.transform.localRotation = Quaternion.Euler(euler);
        g.GetComponent<MeshFilter>().sharedMesh = mesh;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    // الغرض: صندوق بزوايا مدورة، ولو puff > 0 الوجه ينتفخ مثل المخدة.
    static Mesh RoundedBox(Vector3 size, float r, float puff = 0f, int seg = 10, float pinch = 0f)
    {
        Vector3 h = size * 0.5f;
        r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.98f);
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        Vector3[] N = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        foreach (var n in N)
        {
            Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
            Vector3 v = Vector3.Cross(n, u);
            int b = verts.Count;
            for (int j = 0; j <= seg; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * 2f - 1f, c = j / (float)seg * 2f - 1f;
                    Vector3 p = Vector3.Scale(n + u * a + v * c, h);
                    Vector3 inner = new Vector3(Mathf.Clamp(p.x, -h.x + r, h.x - r), Mathf.Clamp(p.y, -h.y + r, h.y - r), Mathf.Clamp(p.z, -h.z + r, h.z - r));
                    Vector3 d = p - inner;
                    Vector3 nn = d.sqrMagnitude > 1e-8f ? d.normalized : n;
                    Vector3 pos = inner + nn * r;
                    float bulge = (1f - a * a) * (1f - c * c);
                    pos += n * puff * bulge;
                    // مخدة: الزوايا تنقرص شوي لتحت
                    if (pinch > 0f) pos -= n * pinch * (a * a * c * c);
                    verts.Add(pos); norms.Add(nn); uvs.Add(new Vector2((a + 1f) * 0.5f, (c + 1f) * 0.5f));
                }
            for (int j = 0; j < seg; j++)
                for (int i = 0; i < seg; i++)
                {
                    int k = b + j * (seg + 1) + i;
                    tris.Add(k); tris.Add(k + seg + 1); tris.Add(k + 1);
                    tris.Add(k + 1); tris.Add(k + seg + 1); tris.Add(k + seg + 2);
                }
        }
        var m = new Mesh { name = "RoundedBox" };
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.SetNormals(norms);
        m.RecalculateBounds();
        // نتأكد إن الوجوه لبرا (لو طلعت مقلوبة نقلب المثلثات بس، الاتجاهات محسوبة صح)
        FixWinding(m, false);
        if (puff > 0f || pinch > 0f) m.RecalculateNormals();
        return m;
    }

    // الغرض: شكل دوراني (أصيص، رجل طاولة) من خط جانبي (نص القطر، الارتفاع).
    static Mesh Lathe(Vector2[] prof, int seg = 24)
    {
        var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
        int rows = prof.Length;
        for (int s = 0; s <= seg; s++)
        {
            float a = s / (float)seg * Mathf.PI * 2f;
            for (int i = 0; i < rows; i++)
            {
                verts.Add(new Vector3(Mathf.Cos(a) * prof[i].x, prof[i].y, Mathf.Sin(a) * prof[i].x));
                uvs.Add(new Vector2(s / (float)seg, i / (float)(rows - 1)));
            }
        }
        for (int s = 0; s < seg; s++)
            for (int i = 0; i < rows - 1; i++)
            {
                int k = s * rows + i, k2 = k + rows;
                tris.Add(k); tris.Add(k + 1); tris.Add(k2);
                tris.Add(k2); tris.Add(k + 1); tris.Add(k2 + 1);
            }
        var m = new Mesh { name = "Lathe" };
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // الغرض: ورقة نبات: عريضة بالنص، مدببة بالطرف، مطوية شوي من العرق، ومنحنية لتحت. وجهين.
    static Mesh Leaf(float length, float width, float droop, float fold = 0.25f, int L = 14, int W = 6)
    {
        var verts = new List<Vector3>(); var tris = new List<int>();
        for (int side = 0; side < 2; side++)
        {
            int b = verts.Count;
            for (int i = 0; i <= L; i++)
            {
                float t = i / (float)L;
                float w = width * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.05f))), 0.75f) * (1f - 0.25f * t);
                for (int j = 0; j <= W; j++)
                {
                    float s = j / (float)W * 2f - 1f;
                    float x = s * w * 0.5f;
                    float y = Mathf.Abs(s) * w * fold - droop * t * t + Mathf.Sin(t * Mathf.PI) * length * 0.08f;
                    verts.Add(new Vector3(x, y + (side == 1 ? -0.002f : 0f), t * length));
                }
            }
            for (int i = 0; i < L; i++)
                for (int j = 0; j < W; j++)
                {
                    int k = b + i * (W + 1) + j;
                    if (side == 0) { tris.Add(k); tris.Add(k + W + 1); tris.Add(k + 1); tris.Add(k + 1); tris.Add(k + W + 1); tris.Add(k + W + 2); }
                    else { tris.Add(k); tris.Add(k + 1); tris.Add(k + W + 1); tris.Add(k + 1); tris.Add(k + W + 2); tris.Add(k + W + 1); }
                }
        }
        var m = new Mesh { name = "Leaf" };
        m.SetVertices(verts); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // الغرض: حلقة (للمفتاح).
    static Mesh Torus(float R, float r, int seg = 28, int side = 10)
    {
        var verts = new List<Vector3>(); var tris = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            Vector3 c = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0f);
            Vector3 o = c.normalized;
            for (int j = 0; j <= side; j++)
            {
                float b = j / (float)side * Mathf.PI * 2f;
                verts.Add(c + o * Mathf.Cos(b) * r + Vector3.forward * Mathf.Sin(b) * r);
            }
        }
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < side; j++)
            {
                int k = i * (side + 1) + j, k2 = k + side + 1;
                tris.Add(k); tris.Add(k2); tris.Add(k + 1);
                tris.Add(k + 1); tris.Add(k2); tris.Add(k2 + 1);
            }
        var m = new Mesh { name = "Torus" };
        m.SetVertices(verts); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        FixWinding(m);
        return m;
    }

    // الغرض: لو أغلب المثلثات تطالع لداخل الشكل نقلبها.
    static void FixWinding(Mesh m, bool flipNormals = true)
    {
        var v = m.vertices; var t = m.triangles;
        Vector3 c = m.bounds.center;
        int outCount = 0, n = 0;
        for (int i = 0; i < t.Length; i += 3 * 7)
        {
            Vector3 a = v[t[i]], b = v[t[i + 1]], d = v[t[i + 2]];
            Vector3 fn = Vector3.Cross(b - a, d - a);
            if (Vector3.Dot(fn, (a + b + d) / 3f - c) > 0f) outCount++;
            n++;
        }
        if (outCount * 2 >= n) return;
        for (int i = 0; i < t.Length; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
        m.triangles = t;
        if (!flipNormals) return;
        var nr = m.normals; for (int i = 0; i < nr.Length; i++) nr[i] = -nr[i];
        m.normals = nr;
    }

    static Mesh TaperLeg(float h, float rTop, float rBottom)
    {
        return Lathe(new[] { new Vector2(0f, 0f), new Vector2(rBottom, 0f), new Vector2(rBottom * 1.02f, h * 0.05f), new Vector2(rTop, h * 0.95f), new Vector2(rTop * 1.1f, h), new Vector2(0f, h) }, 14);
    }

    // ===== الأثاث =====

    static void Sofa(Transform t)
    {
        float s;
        var mats = Strip(t, out s);
        var body = Pick(mats, "BlueDark", new Color(0.45f, 0.6f, 0.76f));
        var seat = Pick(mats, "Sofa_Blue", new Color(0.6f, 0.73f, 0.85f));
        var wood = Pick(mats, "Wood_Dark", new Color(0.4f, 0.28f, 0.18f));
        var pink = Pick(mats, "Pillow_Pink", new Color(1f, 0.62f, 0.7f));
        var floral = Pick(mats, "Pillow_Floral", new Color(1f, 0.9f, 0.85f));
        Piece(t, "Sofa_Base", RoundedBox(new Vector3(2.16f, 0.28f, 0.84f), 0.07f), body, new Vector3(0f, 0.22f, 0f), Vector3.zero);
        Piece(t, "Sofa_Back", RoundedBox(new Vector3(2.16f, 0.58f, 0.18f), 0.08f), body, new Vector3(0f, 0.66f, 0.34f), new Vector3(-6f, 0f, 0f));
        foreach (int sx in new[] { -1, 1 })
        {
            Piece(t, "Sofa_Arm", RoundedBox(new Vector3(0.2f, 0.42f, 0.84f), 0.09f), body, new Vector3(sx * 1.0f, 0.47f, 0f), Vector3.zero);
            // مخدات الجلسة والظهر منفوخة شوي
            Piece(t, "Seat_Cushion", RoundedBox(new Vector3(0.9f, 0.13f, 0.7f), 0.06f, 0.025f, 12), seat, new Vector3(sx * 0.46f, 0.43f, -0.04f), Vector3.zero);
            Piece(t, "Back_Cushion", RoundedBox(new Vector3(0.9f, 0.46f, 0.16f), 0.07f, 0.03f, 12), seat, new Vector3(sx * 0.46f, 0.74f, 0.22f), new Vector3(-10f, 0f, 0f));
            foreach (int sz in new[] { -1, 1 })
                Piece(t, "Sofa_Leg", TaperLeg(0.09f, 0.03f, 0.018f), wood, new Vector3(sx * 0.98f, 0f, sz * 0.33f), Vector3.zero);
        }
        Piece(t, "Pillow", RoundedBox(new Vector3(0.36f, 0.34f, 0.12f), 0.05f, 0.04f, 12, 0.03f), pink, new Vector3(0.78f, 0.64f, 0.12f), new Vector3(-14f, -15f, 8f));
        Piece(t, "Pillow", RoundedBox(new Vector3(0.36f, 0.34f, 0.12f), 0.05f, 0.04f, 12, 0.03f), floral, new Vector3(-0.8f, 0.64f, 0.12f), new Vector3(-14f, 12f, -6f));
    }

    static void Armchair(Transform t)
    {
        float s;
        var mats = Strip(t, out s);
        var m = Pick(mats, "Armchair", new Color(0.93f, 0.72f, 0.33f));
        Piece(t, "Chair_Base", RoundedBox(new Vector3(0.84f, 0.3f, 0.78f), 0.07f), m, new Vector3(0f, 0.2f, 0f), Vector3.zero);
        Piece(t, "Chair_Seat", RoundedBox(new Vector3(0.6f, 0.12f, 0.64f), 0.05f, 0.022f, 12), m, new Vector3(0f, 0.41f, -0.03f), Vector3.zero);
        Piece(t, "Chair_Back", RoundedBox(new Vector3(0.84f, 0.66f, 0.16f), 0.08f, 0.02f, 12), m, new Vector3(0f, 0.72f, 0.33f), new Vector3(-8f, 0f, 0f));
        foreach (int sx in new[] { -1, 1 })
            Piece(t, "Chair_Arm", RoundedBox(new Vector3(0.13f, 0.32f, 0.78f), 0.06f), m, new Vector3(sx * 0.37f, 0.5f, 0f), Vector3.zero);
    }

    static void CoffeeTable(Transform t)
    {
        float s;
        var mats = Strip(t, out s);
        var wood = Pick(mats, "Table_Wood", new Color(0.86f, 0.72f, 0.5f));
        Piece(t, "Table_Top", RoundedBox(new Vector3(1.2f, 0.05f, 0.62f), 0.022f), wood, new Vector3(0f, 0.405f, 0f), Vector3.zero);
        Piece(t, "Table_Shelf", RoundedBox(new Vector3(1.04f, 0.025f, 0.48f), 0.01f), wood, new Vector3(0f, 0.12f, 0f), Vector3.zero);
        foreach (int a in new[] { -1, 1 })
            foreach (int b in new[] { -1, 1 })
                Piece(t, "Table_Leg", TaperLeg(0.38f, 0.024f, 0.015f), wood, new Vector3(a * 0.52f, 0f, b * 0.24f), Vector3.zero);
    }

    // ===== النباتات =====

    static Mesh Pot(float r, float h)
    {
        return Lathe(new[]
        {
            new Vector2(0f, 0f), new Vector2(r * 0.72f, 0f), new Vector2(r * 0.76f, h * 0.04f), new Vector2(r * 0.95f, h * 0.82f),
            new Vector2(r * 1.06f, h * 0.84f), new Vector2(r * 1.08f, h * 0.98f), new Vector2(r * 0.98f, h), new Vector2(r * 0.93f, h * 0.9f), new Vector2(0f, h * 0.9f)
        }, 28);
    }

    static void BigPlant(Transform t)
    {
        float s;
        var mats = Strip(t, out s);
        var pot = Pick(mats, "Pot", new Color(0.86f, 0.5f, 0.36f));
        var leaf = Pick(mats, "Leaf_Light", new Color(0.46f, 0.72f, 0.36f));
        var leafD = Pick(mats, "Leaf", new Color(0.3f, 0.58f, 0.3f));
        if (leafD == leaf) leafD = Pick(new Dictionary<string, Material>(), "", new Color(0.3f, 0.58f, 0.3f));
        var stem = Pick(mats, "Stem", new Color(0.36f, 0.5f, 0.25f));
        var soil = Pick(new Dictionary<string, Material>(), "", new Color(0.28f, 0.2f, 0.15f));
        Piece(t, "Pot", Pot(0.27f, 0.5f), pot, Vector3.zero, Vector3.zero);
        Piece(t, "Soil", Lathe(new[] { new Vector2(0f, 0.44f), new Vector2(0.25f, 0.44f), new Vector2(0f, 0.445f) }, 20), soil, Vector3.zero, Vector3.zero);
        var rnd = new System.Random(t.GetSiblingIndex() + 7);
        int n = 9;
        for (int i = 0; i < n; i++)
        {
            float a = i * (360f / n) + (float)rnd.NextDouble() * 25f;
            float h = 0.62f + (float)rnd.NextDouble() * 0.4f;
            float tilt = 25f + (float)rnd.NextDouble() * 30f;
            // ساق رفيع من التربة للورقة
            var dir = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(-(90f - tilt), 0f, 0f) * Vector3.forward;
            float stemLen = (h - 0.44f) / Mathf.Max(0.3f, dir.y);
            var st = Piece(t, "Stem", Lathe(new[] { new Vector2(0.008f, 0f), new Vector2(0.006f, stemLen), new Vector2(0f, stemLen) }, 8), stem, new Vector3(0f, 0.44f, 0f), Vector3.zero);
            st.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            Vector3 tip = new Vector3(0f, 0.44f, 0f) + dir * stemLen;
            float len = 0.4f + (float)rnd.NextDouble() * 0.18f;
            Piece(t, "Leaf", Leaf(len, len * 0.55f, len * 0.35f, 0.2f), i % 2 == 0 ? leaf : leafD, tip, new Vector3(-(tilt * 0.6f), a, (float)rnd.NextDouble() * 20f - 10f));
        }
    }

    static void SmallPlant(Transform t)
    {
        // نعرف حجمها من الأصيص القديم
        float size = 0.3f;
        foreach (Transform c in t) if (c.name == "Cylinder") { size = c.localScale.x / 0.5f; break; }
        float s;
        var mats = Strip(t, out s);
        var pot = Pick(mats, "Pot", new Color(0.95f, 0.8f, 0.75f));
        var leaf = Pick(mats, "Leaf_Light", new Color(0.46f, 0.72f, 0.36f));
        var leafD = Pick(mats, "Leaf", new Color(0.3f, 0.58f, 0.3f));
        Piece(t, "Pot", Pot(0.26f * size, 0.4f * size), pot, Vector3.zero, Vector3.zero);
        // وردة أوراق (مثل الصبار الصغير)
        var rnd = new System.Random(t.GetSiblingIndex() + 3);
        for (int ring = 0; ring < 2; ring++)
        {
            int n = ring == 0 ? 7 : 5;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n + ring * 30f + (float)rnd.NextDouble() * 10f;
                float len = (ring == 0 ? 0.42f : 0.34f) * size;
                float up = ring == 0 ? 35f : 60f;
                Piece(t, "Leaf", Leaf(len, len * 0.5f, len * 0.15f, 0.35f, 10, 4), ring == 0 ? leafD : leaf,
                    new Vector3(0f, 0.36f * size, 0f), new Vector3(-up, a, 0f));
            }
        }
    }

    // ===== المفتاح =====

    static void Keys(Transform t)
    {
        float s;
        var mats = Strip(t, out s);
        var gold = Pick(mats, "Key_Gold", new Color(0.92f, 0.74f, 0.3f));
        var charm = Pick(mats, "Key_Charm", new Color(1f, 0.6f, 0.75f));
        // حلقة الميدالية، وراس المفتاح المدور، والساق، والأسنان
        Piece(t, "Key_Ring", Torus(0.022f, 0.0035f), gold, new Vector3(0f, 0.045f, 0f), new Vector3(0f, 90f, 0f));
        Piece(t, "Key_Head", Torus(0.016f, 0.006f), gold, new Vector3(0f, 0.0f, 0f), new Vector3(0f, 90f, 0f));
        Piece(t, "Key_Shaft", RoundedBox(new Vector3(0.006f, 0.07f, 0.012f), 0.002f, 0f, 4), gold, new Vector3(0f, -0.05f, 0f), Vector3.zero);
        for (int i = 0; i < 3; i++)
            Piece(t, "Key_Tooth", RoundedBox(new Vector3(0.006f, 0.008f, 0.01f + i * 0.004f), 0.0015f, 0f, 3), gold, new Vector3(0f, -0.068f + i * 0.014f, 0.01f), Vector3.zero);
        // ميدالية قلب وردي
        Piece(t, "Key_Charm", RoundedBox(new Vector3(0.008f, 0.026f, 0.026f), 0.007f, 0.004f, 8), charm, new Vector3(0f, 0.085f, 0f), new Vector3(45f, 0f, 0f));
    }

    // ===== طاولات الأونلاين (الفضاء) =====
    // كانت مكعبات داكنة سادة. الحين: كبت بزوايا مدورة بلون فاتح، باب قدام فيه شباك دائري
    // (طابع سفينة فضاء) ومقبض، وخط نيون تحت السطح بلون المحطة.

    static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

    static Mesh RB(Vector3 size, float r, float puff = 0f)
    {
        string k = size.ToString("F3") + r + "_" + puff;
        Mesh m;
        if (!meshCache.TryGetValue(k, out m) || m == null) meshCache[k] = m = RoundedBox(size, r, puff, 6);
        return m;
    }

    static Material Lit(Color c, float smooth, float glow = 0f)
    {
        string k = ColorUtility.ToHtmlStringRGB(c) + smooth + "_" + glow;
        Material m;
        if (matCache.TryGetValue(k, out m) && m != null) return m;
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        m = new Material(sh != null ? sh : Shader.Find("Standard"));
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (glow > 0f && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
        }
        matCache[k] = m;
        return m;
    }

    static Mesh ringMesh;

    static void SkyCounter(Transform t)
    {
        // الزبالة لها قاعدة مدورة صغيرة: نخليها
        if (t.childCount <= 2) return;
        float s;
        var mats = Strip(t, out s);
        var top = Pick(mats, "Space_Top_", new Color(0.95f, 0.96f, 1f));
        var trimOld = Pick(mats, "Space_Trim_", new Color(0.6f, 0.8f, 1f));
        Color tint = trimOld.HasProperty("_BaseColor") ? trimOld.GetColor("_BaseColor") : trimOld.color;
        // الطاولة العادية لونها أبيض مزرق، المحطات لها لون واضح
        bool station = Mathf.Abs(tint.r - 0.9f) + Mathf.Abs(tint.g - 0.93f) + Mathf.Abs(tint.b - 1f) > 0.08f;
        const float H = 0.9f;
        var body = Lit(new Color(0.7f, 0.72f, 0.95f), 0.45f);
        var panel = Lit(station ? Color.Lerp(tint, Color.white, 0.45f) : new Color(0.84f, 0.86f, 1f), 0.5f);
        var kick = Lit(new Color(0.24f, 0.25f, 0.44f), 0.4f);
        var trim = Lit(tint, 0.6f, station ? 1.4f : 0.7f);
        var gold = Lit(new Color(1f, 0.84f, 0.5f), 0.8f);
        var silver = Lit(new Color(0.9f, 0.92f, 0.97f), 0.85f);
        var glass = Lit(Color.Lerp(tint, new Color(0.55f, 0.8f, 1f), station ? 0.3f : 0.8f), 0.9f, 0.9f);
        Piece(t, "Sky_Kick", RB(new Vector3(0.84f, 0.1f, 0.84f), 0.035f), kick, new Vector3(0f, 0.05f, 0f), Vector3.zero);
        Piece(t, "Sky_BaseGlow", RB(new Vector3(0.88f, 0.018f, 0.88f), 0.008f), trim, new Vector3(0f, 0.11f, 0f), Vector3.zero);
        Piece(t, "Sky_Body", RB(new Vector3(0.93f, 0.71f, 0.93f), 0.08f), body, new Vector3(0f, 0.475f, 0f), Vector3.zero);
        Piece(t, "Sky_TopGlow", RB(new Vector3(0.95f, 0.025f, 0.95f), 0.012f), trim, new Vector3(0f, H - 0.075f, 0f), Vector3.zero);
        Piece(t, "Sky_Top", RB(new Vector3(1f, 0.07f, 1f), 0.03f), top, new Vector3(0f, H - 0.035f, 0f), Vector3.zero);
        // الباب القدام (اللي يطالع الكاميرا)
        Piece(t, "Sky_Door", RB(new Vector3(0.74f, 0.54f, 0.04f), 0.06f, 0.008f), panel, new Vector3(0f, 0.47f, -0.462f), Vector3.zero);
        if (ringMesh == null) ringMesh = Torus(0.085f, 0.016f, 24, 8);
        Piece(t, "Sky_Porthole", ringMesh, silver, new Vector3(0f, 0.56f, -0.49f), Vector3.zero);
        Piece(t, "Sky_Glass", RB(new Vector3(0.16f, 0.16f, 0.02f), 0.078f), glass, new Vector3(0f, 0.56f, -0.484f), Vector3.zero);
        Piece(t, "Sky_Handle", RB(new Vector3(0.2f, 0.035f, 0.035f), 0.017f), gold, new Vector3(0f, 0.33f, -0.49f), Vector3.zero);
    }
}

public class PropDone : MonoBehaviour { }
