#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// الغرض من الملف: تُصنَع موديلات الأكل وأدوات المطبخ بالكود وتُحفَظ في المشروع.

// الغرض: تُدار صناعة الموديلات.
public static class KitchenArt
{
    public const string Folder = "Assets/KitchenRush/Art";
    const string Version = "1.2";
    static string MeshDir { get { return Folder + "/Meshes"; } }
    static string ModelDir { get { return Folder + "/Models"; } }
    static string MatDir { get { return Folder + "/Materials"; } }

    // الغرض: يُنشأ لون.
    static Color C(float r, float g, float b) { return new Color(r, g, b); }
    static readonly Dictionary<string, Color> Pal = new Dictionary<string, Color>
    {
        { "tomato", C(0.88f, 0.24f, 0.2f) }, { "tomatoIn", C(0.96f, 0.46f, 0.4f) }, { "seed", C(0.98f, 0.86f, 0.56f) },
        { "leaf", C(0.38f, 0.68f, 0.3f) }, { "leafLight", C(0.62f, 0.84f, 0.4f) }, { "leafDark", C(0.24f, 0.5f, 0.22f) }, { "stem", C(0.3f, 0.55f, 0.22f) },
        { "rawMeat", C(0.9f, 0.5f, 0.52f) }, { "rawMeatFat", C(0.98f, 0.78f, 0.78f) }, { "cookedMeat", C(0.47f, 0.27f, 0.16f) }, { "grill", C(0.22f, 0.12f, 0.08f) },
        { "bun", C(0.92f, 0.64f, 0.32f) }, { "bunTop", C(0.86f, 0.52f, 0.22f) }, { "bunIn", C(0.99f, 0.89f, 0.7f) }, { "sesame", C(1f, 0.96f, 0.86f) },
        { "potato", C(0.8f, 0.62f, 0.4f) }, { "potatoSpot", C(0.56f, 0.41f, 0.25f) },
        { "cheese", C(1f, 0.8f, 0.26f) }, { "cheeseHole", C(0.9f, 0.65f, 0.15f) }, { "cheeseSlice", C(1f, 0.72f, 0.2f) },
        { "cream", C(0.97f, 0.94f, 0.88f) }, { "white", C(0.98f, 0.98f, 0.97f) }, { "mugOrange", C(0.92f, 0.52f, 0.26f) },
        { "coffee", C(0.33f, 0.2f, 0.12f) }, { "crema", C(0.74f, 0.52f, 0.32f) },
        { "sage", C(0.62f, 0.75f, 0.57f) }, { "matcha", C(0.5f, 0.72f, 0.3f) }, { "foam", C(0.95f, 0.98f, 0.88f) },
        { "sky", C(0.55f, 0.77f, 0.93f) }, { "milkCap", C(0.3f, 0.56f, 0.86f) },
        { "cerealBox", C(0.96f, 0.56f, 0.22f) }, { "cerealPanel", C(1f, 0.86f, 0.38f) }, { "flake", C(0.96f, 0.73f, 0.32f) },
        { "milk", C(0.99f, 0.99f, 0.97f) }, { "berry", C(0.86f, 0.26f, 0.36f) },
        { "fryBox", C(0.88f, 0.26f, 0.23f) }, { "fry", C(1f, 0.83f, 0.37f) },
        { "steel", C(0.8f, 0.82f, 0.85f) }, { "darkSteel", C(0.36f, 0.38f, 0.41f) },
        { "wood", C(0.87f, 0.68f, 0.44f) }, { "woodDark", C(0.46f, 0.29f, 0.17f) },
        { "mint", C(0.56f, 0.8f, 0.72f) }, { "cucumber", C(0.45f, 0.7f, 0.35f) }, { "cucumberIn", C(0.86f, 0.95f, 0.72f) },
        { "kraft", C(0.78f, 0.6f, 0.42f) }, { "kraftDark", C(0.58f, 0.42f, 0.27f) }, { "matchaTin", C(0.32f, 0.52f, 0.28f) }, { "gold", C(0.92f, 0.76f, 0.36f) },
        { "basket", C(0.8f, 0.6f, 0.36f) }, { "basketDark", C(0.6f, 0.42f, 0.24f) }, { "jam", C(0.74f, 0.14f, 0.26f) }, { "honey", C(0.96f, 0.66f, 0.16f) },
        { "glass", C(0.82f, 0.92f, 0.95f) }, { "oil", C(0.93f, 0.8f, 0.3f) }, { "orange", C(0.98f, 0.58f, 0.18f) }, { "apple", C(0.84f, 0.18f, 0.2f) },
        { "banana", C(0.98f, 0.86f, 0.34f) }, { "pan", C(0.2f, 0.2f, 0.23f) }, { "copper", C(0.82f, 0.5f, 0.3f) }, { "lidRed", C(0.88f, 0.32f, 0.3f) },
        { "spiceA", C(0.85f, 0.35f, 0.15f) }, { "spiceB", C(0.55f, 0.65f, 0.25f) }, { "spiceC", C(0.9f, 0.75f, 0.3f) }, { "bookA", C(0.42f, 0.6f, 0.82f) },
        { "bookB", C(0.95f, 0.55f, 0.6f) }, { "bookC", C(0.62f, 0.78f, 0.5f) }, { "flour", C(0.96f, 0.94f, 0.88f) }, { "onion", C(0.8f, 0.55f, 0.6f) },
    };

    // الغرض: تُحدَّد لمعة كل لون.
    static float Smooth(string k)
    {
        switch (k)
        {
            case "cream": case "white": case "sky": case "sage": case "mint": case "mugOrange": return 0.65f;
            case "steel": case "darkSteel": return 0.8f;
            case "tomato": case "tomatoIn": case "milk": case "coffee": case "foam": case "matcha": return 0.55f;
            default: return 0.3f;
        }
    }

    // الغرض: تُعاد صناعة الموديلات من القائمة.
    static void RegenerateMenu() { Generate(); Debug.Log("Kitchen Rush: art regenerated in " + Folder); }

    // الغرض: تُصدَّر حزمة unitypackage.
    static void ExportMenu()
    {
        EnsureGenerated();
        string dir = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "Downloads", "Kitchen Rush Files");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "KitchenRush.unitypackage");
        var items = new List<string> { Folder, "Assets/KitchenRush/Scripts" };
        if (AssetDatabase.IsValidFolder("Assets/KitchenRush/Resources/Fonts")) items.Add("Assets/KitchenRush/Resources/Fonts");
        AssetDatabase.ExportPackage(items.ToArray(), path, ExportPackageOptions.Recurse);
        Debug.Log("Kitchen Rush: exported " + path);
    }

    // الغرض: يُتأكَّد من وجود الموديلات وتُصنَع عند الحاجة.
    public static void EnsureGenerated()
    {
        string vf = Folder + "/version.txt";
        bool ok = File.Exists(vf) && File.ReadAllText(vf).Trim() == Version;
        if (ok)
            foreach (var n in Names)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/" + n + ".prefab") == null) { ok = false; break; }
        if (!ok) Generate();
    }

    static readonly string[] Names =
    {
        "tomato", "tomato-slice", "lettuce-whole", "lettuce", "burgerpatty-raw", "burgerpatty-cooked", "burger-bread",
        "potato", "cheese", "cheese-singles", "mug", "cup-coffee", "cup", "cup-tea", "carton", "cereal", "bowl-cereal",
        "salad", "sandwich", "burger", "cheeseburger", "fries", "plate", "cutting-board", "knife", "whisk", "trash-can",
        "bowl-dry", "show-coffee", "show-matcha", "show-cereal", "show-bread", "show-cheese", "show-lettuce", "show-tomato", "show-milk",
        "fruit-bowl", "jar-set", "bottles", "utensil-crock", "pan", "spice-rack", "book-stack", "flour-sack", "onion-basket", "mixing-bowls",
    };

    // الغرض: تُصنَع كل الموديلات وتُحفَظ.
    public static void Generate()
    {
        Dir(Folder); Dir(MeshDir); Dir(ModelDir); Dir(MatDir);
        Save("tomato", Tomato());
        Save("tomato-slice", TomatoSlice());
        Save("lettuce-whole", LettuceWhole());
        Save("lettuce", LettuceChopped());
        Save("burgerpatty-raw", Patty(false));
        Save("burgerpatty-cooked", Patty(true));
        Save("burger-bread", Bun());
        Save("potato", Potato());
        Save("cheese", CheeseWedge());
        Save("cheese-singles", CheeseSlices());
        Save("mug", Mug(false));
        Save("cup-coffee", Mug(true));
        Save("cup", MatchaBowl());
        Save("cup-tea", MatchaLatte());
        Save("carton", MilkCarton());
        Save("cereal", CerealBox());
        Save("bowl-cereal", CerealBowl());
        Save("salad", Salad());
        Save("sandwich", Sandwich());
        Save("burger", Burger(false));
        Save("cheeseburger", Burger(true));
        Save("fries", Fries());
        Save("plate", Plate());
        Save("cutting-board", CuttingBoard());
        Save("knife", Knife());
        Save("whisk", Whisk());
        Save("trash-can", TrashCan());
        Save("bowl-dry", BowlDry());
        Save("show-coffee", ShowCoffee());
        Save("show-matcha", ShowMatcha());
        Save("show-cereal", ShowCereal());
        Save("show-bread", ShowBread());
        Save("show-cheese", ShowCheese());
        Save("show-lettuce", ShowLettuce());
        Save("show-tomato", ShowTomato());
        Save("show-milk", ShowMilk());
        Save("fruit-bowl", FruitBowl());
        Save("jar-set", JarSet());
        Save("bottles", Bottles());
        Save("utensil-crock", UtensilCrock());
        Save("pan", Pan());
        Save("spice-rack", SpiceRack());
        Save("book-stack", BookStack());
        Save("flour-sack", FlourSack());
        Save("onion-basket", OnionBasket());
        Save("mixing-bowls", MixingBowls());
        File.WriteAllText(Folder + "/version.txt", Version);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // الغرض: تُجمَع أجزاء الموديل حسب اللون.
    class MB
    {
        public readonly Dictionary<string, List<Vector3>> tris = new Dictionary<string, List<Vector3>>();
        public readonly List<string> order = new List<string>();
        public Matrix4x4 M = Matrix4x4.identity;
        public float jitter;

        // الغرض: يُحدَّد موضع الجزء التالي.
        public void T(Vector3 p) { M = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one); }

        // الغرض: يُحدَّد موضع الجزء التالي ودورانه.
        public void T(Vector3 p, Vector3 euler) { M = Matrix4x4.TRS(p, Quaternion.Euler(euler), Vector3.one); }

        // الغرض: يُحدَّد موضع الجزء التالي ودورانه وحجمه.
        public void T(Vector3 p, Vector3 euler, Vector3 s) { M = Matrix4x4.TRS(p, Quaternion.Euler(euler), s); }

        // الغرض: يُحسَب رقم عشوائي ثابت من الموضع.
        static float H(Vector3 p, int k)
        {
            int x = Mathf.RoundToInt(p.x * 2000f), y = Mathf.RoundToInt(p.y * 2000f), z = Mathf.RoundToInt(p.z * 2000f);
            unchecked
            {
                int n = x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ k * 2654435;
                n = (n << 13) ^ n;
                return 1f - ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824f;
            }
        }

        // الغرض: تُحرَّك النقطة قليلاً لشكل طبيعي غير منتظم.
        Vector3 J(Vector3 p)
        {
            if (jitter <= 0f) return p;
            return p + new Vector3(H(p, 1), H(p, 2), H(p, 3)) * jitter;
        }

        // الغرض: تُجلَب قائمة المثلثات للّون.
        List<Vector3> L(string c)
        {
            List<Vector3> l;
            if (!tris.TryGetValue(c, out l)) { l = new List<Vector3>(); tris[c] = l; order.Add(c); }
            return l;
        }

        // الغرض: يُضاف مثلث باتجاه صحيح.
        public void Tri(string c, Vector3 a, Vector3 b, Vector3 d, Vector3 wantN)
        {
            Vector3 A = M.MultiplyPoint3x4(J(a)), B = M.MultiplyPoint3x4(J(b)), D = M.MultiplyPoint3x4(J(d));
            Vector3 wn = M.MultiplyVector(wantN);
            Vector3 n = Vector3.Cross(B - A, D - A);
            if (n.sqrMagnitude < 1e-14f) return;
            var l = L(c);
            if (Vector3.Dot(n, wn) < 0f) { l.Add(A); l.Add(D); l.Add(B); }
            else { l.Add(A); l.Add(B); l.Add(D); }
        }

        // الغرض: يُضاف مربع من مثلثين.
        public void Quad(string c, Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 n)
        {
            Tri(c, a, b, d, n);
            Tri(c, a, d, e, n);
        }

        // الغرض: يُصنَع شكل دوراني من مقطع جانبي.
        public void Lathe(string c, Vector2[] prof, int seg, float sx = 1f, float sz = 1f, float a0 = 0f)
        {
            for (int i = 0; i < prof.Length - 1; i++)
            {
                Vector2 p = prof[i], q = prof[i + 1];
                float dr = q.x - p.x, dy = q.y - p.y;
                for (int s = 0; s < seg; s++)
                {
                    float t0 = (a0 + 360f * s / seg) * Mathf.Deg2Rad, t1 = (a0 + 360f * (s + 1) / seg) * Mathf.Deg2Rad;
                    float tm = (t0 + t1) * 0.5f;
                    Vector3 p0 = new Vector3(p.x * Mathf.Cos(t0) * sx, p.y, p.x * Mathf.Sin(t0) * sz);
                    Vector3 p1 = new Vector3(p.x * Mathf.Cos(t1) * sx, p.y, p.x * Mathf.Sin(t1) * sz);
                    Vector3 q0 = new Vector3(q.x * Mathf.Cos(t0) * sx, q.y, q.x * Mathf.Sin(t0) * sz);
                    Vector3 q1 = new Vector3(q.x * Mathf.Cos(t1) * sx, q.y, q.x * Mathf.Sin(t1) * sz);
                    Vector3 n = new Vector3(dy * Mathf.Cos(tm), -dr, dy * Mathf.Sin(tm));
                    Quad(c, p0, p1, q1, q0, n);
                }
            }
        }

        // الغرض: تُصنَع أسطوانة.
        public void Cyl(string c, float r, float h, int seg = 12)
        {
            Lathe(c, new[] { new Vector2(0f, 0f), new Vector2(r, 0f), new Vector2(r, h), new Vector2(0f, h) }, seg);
        }

        // الغرض: تُصنَع كرة.
        public void Sphere(string c, float r, int segU = 10, int segV = 6)
        {
            var prof = new Vector2[segV + 1];
            for (int i = 0; i <= segV; i++)
            {
                float a = Mathf.Lerp(-90f, 90f, i / (float)segV) * Mathf.Deg2Rad;
                prof[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            prof[0].x = 0f; prof[segV].x = 0f;
            Lathe(c, prof, segU);
        }

        // الغرض: يُصنَع صندوق.
        public void Box(string c, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3[] v =
            {
                new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z),
                new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z),
            };
            Quad(c, v[0], v[1], v[2], v[3], Vector3.back);
            Quad(c, v[5], v[4], v[7], v[6], Vector3.forward);
            Quad(c, v[4], v[0], v[3], v[7], Vector3.left);
            Quad(c, v[1], v[5], v[6], v[2], Vector3.right);
            Quad(c, v[3], v[2], v[6], v[7], Vector3.up);
            Quad(c, v[4], v[5], v[1], v[0], Vector3.down);
        }

        // الغرض: يُصنَع شكل مسطح بسماكة.
        public void Prism(string c, Vector2[] poly, float y0, float y1)
        {
            Vector3 ctr = Vector3.zero;
            foreach (var p in poly) ctr += new Vector3(p.x, 0f, p.y);
            ctr /= poly.Length;
            for (int i = 1; i < poly.Length - 1; i++)
            {
                Tri(c, new Vector3(poly[0].x, y1, poly[0].y), new Vector3(poly[i].x, y1, poly[i].y), new Vector3(poly[i + 1].x, y1, poly[i + 1].y), Vector3.up);
                Tri(c, new Vector3(poly[0].x, y0, poly[0].y), new Vector3(poly[i].x, y0, poly[i].y), new Vector3(poly[i + 1].x, y0, poly[i + 1].y), Vector3.down);
            }
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                Vector3 mid = new Vector3((a.x + b.x) * 0.5f, 0f, (a.y + b.y) * 0.5f);
                Quad(c, new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(b.x, y1, b.y), new Vector3(a.x, y1, a.y), mid - ctr);
            }
        }

        // الغرض: تُصنَع عصا رفيعة بين نقطتين.
        public void Rod(string c, Vector3 a, Vector3 b, float r)
        {
            var keep = M;
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-10f) return;
            M = keep * Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(d), Vector3.one);
            Box(c, new Vector3(r * 2f, r * 2f, d.magnitude + r));
            M = keep;
        }

        // الغرض: يُصنَع سلك يمر بعدة نقاط.
        public void Path(string c, List<Vector3> pts, float r)
        {
            for (int i = 0; i < pts.Count - 1; i++) Rod(c, pts[i], pts[i + 1], r);
        }

        // الغرض: يُدمَج موديل ثاني داخل هذا الموديل بمكان ودوران وحجم.
        public void Add(MB o, Vector3 pos, float yaw = 0f, float scale = 1f)
        {
            var m = Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
            foreach (var c in o.order)
            {
                var src = o.tris[c];
                var dst = L(c);
                foreach (var v in src) dst.Add(m.MultiplyPoint3x4(v));
            }
        }

        // الغرض: تُحوَّل الأجزاء إلى Mesh.
        public Mesh ToMesh(string name, out Material[] mats)
        {
            Vector3 min = new Vector3(1e9f, 1e9f, 1e9f), max = -min;
            foreach (var l in tris.Values) foreach (var v in l) { min = Vector3.Min(min, v); max = Vector3.Max(max, v); }
            Vector3 off = new Vector3(-(min.x + max.x) * 0.5f, -min.y, -(min.z + max.z) * 0.5f);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var subs = new List<int[]>();
            var ml = new List<Material>();
            foreach (var key in order)
            {
                var l = tris[key];
                var idx = new List<int>();
                for (int i = 0; i + 2 < l.Count; i += 3)
                {
                    Vector3 a = l[i] + off, b = l[i + 1] + off, d = l[i + 2] + off;
                    Vector3 n = Vector3.Cross(b - a, d - a);
                    float len = n.magnitude;
                    if (len < 1e-12f) continue;
                    n /= len;
                    idx.Add(verts.Count); verts.Add(a); norms.Add(n);
                    idx.Add(verts.Count); verts.Add(b); norms.Add(n);
                    idx.Add(verts.Count); verts.Add(d); norms.Add(n);
                }
                if (idx.Count == 0) continue;
                subs.Add(idx.ToArray());
                ml.Add(Mat(key));
            }
            var mesh = new Mesh();
            mesh.name = name;
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateBounds();
            mats = ml.ToArray();
            return mesh;
        }
    }

    // الغرض: يُنشأ المجلد إذا لم يكن موجوداً.
    static void Dir(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Dir(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // الغرض: تُنشأ المادة للّون.
    static Material Mat(string key)
    {
        string p = MatDir + "/Art_" + key + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, p);
        }
        Color c;
        if (!Pal.TryGetValue(key, out c)) c = Color.magenta;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Smooth(key));
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", Smooth(key));
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        m.doubleSidedGI = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // الغرض: يُحفَظ الموديل كـ Mesh و Prefab.
    static void Save(string name, MB mb)
    {
        Material[] mats;
        var mesh = mb.ToMesh(name, out mats);
        string mp = MeshDir + "/" + name + ".asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
        if (old != null)
        {
            old.Clear();
            EditorUtility.CopySerialized(mesh, old);
            Object.DestroyImmediate(mesh);
            mesh = old;
            EditorUtility.SetDirty(mesh);
        }
        else AssetDatabase.CreateAsset(mesh, mp);

        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        PrefabUtility.SaveAsPrefabAsset(go, ModelDir + "/" + name + ".prefab");
        Object.DestroyImmediate(go);
    }

    // الغرض: يُنشأ متجه ثنائي.
    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    // الغرض: يُنشأ متجه ثلاثي.
    static Vector3 P(float x, float y, float z) { return new Vector3(x, y, z); }

    // الغرض: تُصنَع الطماطم.
    static MB Tomato()
    {
        var mb = new MB();
        mb.jitter = 0.003f;
        mb.T(Vector3.zero, Vector3.zero, P(1f, 0.82f, 1f));
        mb.Sphere("tomato", 0.1f, 12, 8);
        mb.jitter = 0f;
        for (int k = 0; k < 5; k++)
        {
            float a = k * 72f * Mathf.Deg2Rad;
            mb.T(P(Mathf.Cos(a) * 0.022f, 0.083f, Mathf.Sin(a) * 0.022f), P(0f, -k * 72f, 12f));
            mb.Box("stem", P(0.045f, 0.007f, 0.016f));
        }
        mb.T(P(0f, 0.08f, 0f));
        mb.Cyl("stem", 0.008f, 0.03f, 6);
        return mb;
    }

    // الغرض: تُصنَع شرائح الطماطم.
    static MB TomatoSlice()
    {
        var mb = new MB();
        for (int i = 0; i < 2; i++)
        {
            var baseM = Matrix4x4.TRS(P(i * 0.055f, i * 0.012f, i * 0.02f), Quaternion.Euler(i * 6f, i * 35f, 0f), Vector3.one);
            mb.M = baseM;
            mb.Cyl("tomato", 0.09f, 0.022f, 14);
            mb.M = baseM * Matrix4x4.Translate(P(0f, 0.0015f, 0f));
            mb.Cyl("tomatoIn", 0.074f, 0.022f, 14);
            for (int s = 0; s < 6; s++)
            {
                float a = (s * 60f + 30f) * Mathf.Deg2Rad;
                mb.M = baseM * Matrix4x4.TRS(P(Mathf.Cos(a) * 0.042f, 0.0245f, Mathf.Sin(a) * 0.042f), Quaternion.Euler(0f, -s * 60f - 30f, 0f), Vector3.one);
                mb.Box("seed", P(0.014f, 0.003f, 0.008f));
            }
        }
        return mb;
    }

    // الغرض: يُصنَع الخس الكامل.
    static MB LettuceWhole()
    {
        var mb = new MB();
        mb.jitter = 0.006f;
        mb.T(P(0f, 0.08f, 0f), Vector3.zero, P(1f, 0.85f, 1f));
        mb.Sphere("leafLight", 0.085f, 10, 7);
        for (int k = 0; k < 6; k++)
        {
            float a = k * 60f;
            float r = a * Mathf.Deg2Rad;
            mb.T(P(Mathf.Cos(r) * 0.06f, 0.07f, Mathf.Sin(r) * 0.06f), P(0f, -a + 90f, -25f), P(0.9f, 1.15f, 0.45f));
            mb.Sphere(k % 2 == 0 ? "leaf" : "leafDark", 0.075f, 8, 6);
        }
        return mb;
    }

    // الغرض: يُصنَع الخس المقطّع.
    static MB LettuceChopped()
    {
        var mb = new MB();
        var rnd = new System.Random(3);
        for (int k = 0; k < 8; k++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)rnd.NextDouble() * 0.06f;
            mb.jitter = 0.12f;
            mb.T(P(Mathf.Cos(a) * d, 0.012f + (float)rnd.NextDouble() * 0.025f, Mathf.Sin(a) * d),
                 P((float)rnd.NextDouble() * 30f - 15f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 30f - 15f),
                 P(0.055f, 0.012f, 0.042f));
            mb.Sphere(k % 3 == 0 ? "leafLight" : (k % 3 == 1 ? "leaf" : "leafDark"), 1f, 7, 4);
        }
        mb.jitter = 0f;
        return mb;
    }

    static readonly Vector2[] PattyProf = { V(0f, 0f), V(0.09f, 0f), V(0.1f, 0.01f), V(0.1f, 0.022f), V(0.09f, 0.032f), V(0f, 0.032f) };

    // الغرض: تُصنَع قطعة اللحم النيئة أو المشوية.
    static MB Patty(bool cooked)
    {
        var mb = new MB();
        mb.jitter = 0.003f;
        mb.T(Vector3.zero);
        mb.Lathe(cooked ? "cookedMeat" : "rawMeat", PattyProf, 14);
        mb.jitter = 0f;
        if (cooked)
        {
            for (int i = -1; i <= 1; i++)
            {
                mb.T(P(0f, 0.033f, i * 0.045f), P(0f, 20f, 0f));
                mb.Box("grill", P(0.17f - Mathf.Abs(i) * 0.05f, 0.004f, 0.012f));
            }
        }
        else
        {
            var rnd = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)rnd.NextDouble() * 0.075f;
                mb.T(P(Mathf.Cos(a) * d, 0.033f, Mathf.Sin(a) * d), P(0f, (float)rnd.NextDouble() * 180f, 0f));
                mb.Box("rawMeatFat", P(0.016f, 0.003f, 0.01f));
            }
        }
        return mb;
    }

    // الغرض: يُحسَب ارتفاع القبة عند نقطة.
    static float DomeH(float r, float R, float H) { float t = Mathf.Clamp01(r / R); return H * Mathf.Sqrt(1f - t * t); }

    // الغرض: يُصنَع نصف الخبز السفلي.
    static void BunBottom(MB mb, float y)
    {
        mb.T(P(0f, y, 0f));
        mb.Lathe("bun", new[] { V(0f, 0f), V(0.098f, 0f), V(0.105f, 0.014f), V(0.1f, 0.028f), V(0f, 0.028f) }, 16);
        mb.T(P(0f, y + 0.0285f, 0f));
        mb.Cyl("bunIn", 0.095f, 0.0008f, 16);
    }

    // الغرض: يُصنَع نصف الخبز العلوي مع السمسم.
    static void BunTop(MB mb, float y)
    {
        mb.T(P(0f, y, 0f));
        mb.Lathe("bunIn", new[] { V(0f, 0f), V(0.1f, 0f) }, 16);
        mb.Lathe("bunTop", new[] { V(0.1f, 0f), V(0.105f, 0.018f), V(0.094f, 0.048f), V(0.06f, 0.07f), V(0f, 0.077f) }, 16);
        var rnd = new System.Random(11);
        for (int i = 0; i < 12; i++)
        {
            float a = (float)rnd.NextDouble() * 360f, d = 0.015f + (float)rnd.NextDouble() * 0.065f;
            float hy = DomeH(d, 0.106f, 0.077f);
            float tilt = Mathf.Rad2Deg * Mathf.Atan2(d, 0.12f);
            mb.T(P(Mathf.Cos(a * Mathf.Deg2Rad) * d, y + hy + 0.001f, Mathf.Sin(a * Mathf.Deg2Rad) * d), P(0f, -a, tilt));
            mb.Box("sesame", P(0.012f, 0.003f, 0.006f));
        }
    }

    // الغرض: يُصنَع خبز البرقر.
    static MB Bun()
    {
        var mb = new MB();
        BunBottom(mb, 0f);
        BunTop(mb, 0.045f);
        return mb;
    }

    // الغرض: تُصنَع البطاطس.
    static MB Potato()
    {
        var mb = new MB();
        mb.jitter = 0.01f;
        mb.T(Vector3.zero, P(0f, 20f, 0f), P(1.25f, 0.72f, 0.82f));
        mb.Sphere("potato", 0.09f, 10, 7);
        mb.jitter = 0f;
        var rnd = new System.Random(5);
        for (int i = 0; i < 6; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
            float yy = ((float)rnd.NextDouble() - 0.3f) * 0.05f;
            mb.T(P(Mathf.Cos(a) * 0.1f, yy, Mathf.Sin(a) * 0.062f), P(0f, -a * Mathf.Rad2Deg, 90f));
            mb.Box("potatoSpot", P(0.004f, 0.012f, 0.01f));
        }
        return mb;
    }

    // الغرض: تُصنَع قطعة الجبن.
    static MB CheeseWedge()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        var tri = new[] { V(0f, 0.11f), V(0.1f, -0.07f), V(-0.1f, -0.07f) };
        mb.Prism("cheese", tri, 0f, 0.085f);
        float[,] holes = { { -0.05f, 0.03f, 0.018f }, { 0.035f, 0.055f, 0.013f }, { 0.055f, 0.02f, 0.01f }, { -0.015f, 0.06f, 0.009f } };
        for (int i = 0; i < holes.GetLength(0); i++)
        {
            mb.T(P(holes[i, 0], holes[i, 1], -0.0705f), P(-90f, 0f, 0f));
            mb.Cyl("cheeseHole", holes[i, 2], 0.0015f, 10);
        }
        mb.T(P(-0.02f, 0.0855f, -0.02f));
        mb.Cyl("cheeseHole", 0.014f, 0.0008f, 10);
        mb.T(P(0.025f, 0.0855f, -0.04f));
        mb.Cyl("cheeseHole", 0.009f, 0.0008f, 10);
        return mb;
    }

    // الغرض: تُصنَع شرائح الجبن.
    static MB CheeseSlices()
    {
        var mb = new MB();
        mb.T(P(0f, 0.003f, 0f));
        mb.Box("cheeseSlice", P(0.16f, 0.006f, 0.16f));
        mb.T(P(0.012f, 0.0095f, 0.01f), P(0f, 18f, 0f));
        mb.Box("cheese", P(0.16f, 0.006f, 0.16f));
        return mb;
    }

    // الغرض: يُصنَع جسم الكوب ومقبضه.
    static void MugBody(MB mb, float y, bool full)
    {
        mb.T(P(0f, y, 0f));
        mb.Lathe("cream", new[] { V(0f, 0f), V(0.05f, 0f), V(0.056f, 0.01f), V(0.056f, 0.1f), V(0.05f, 0.1f), V(0.05f, 0.012f), V(0f, 0.012f) }, 14);
        mb.Lathe("mugOrange", new[] { V(0.0566f, 0.035f), V(0.0566f, 0.058f) }, 14);
        var pts = new List<Vector3>();
        for (int i = 0; i <= 10; i++)
        {
            float a = Mathf.Lerp(-80f, 80f, i / 10f) * Mathf.Deg2Rad;
            pts.Add(P(0.056f + Mathf.Cos(a) * 0.026f, y + 0.055f + Mathf.Sin(a) * 0.03f, 0f));
        }
        mb.T(Vector3.zero);
        mb.Path("cream", pts, 0.008f);
        if (full)
        {
            mb.T(P(0f, y + 0.085f, 0f));
            mb.Cyl("coffee", 0.051f, 0.002f, 14);
            mb.T(P(0.01f, y + 0.0872f, -0.008f));
            mb.Cyl("crema", 0.022f, 0.0005f, 10);
        }
    }

    // الغرض: يُصنَع كوب القهوة.
    static MB Mug(bool full)
    {
        var mb = new MB();
        float y = 0f;
        if (full)
        {
            mb.T(Vector3.zero);
            mb.Lathe("cream", new[] { V(0f, 0f), V(0.08f, 0f), V(0.088f, 0.012f), V(0.082f, 0.014f), V(0.03f, 0.006f), V(0f, 0.006f) }, 16);
            y = 0.006f;
        }
        MugBody(mb, y, full);
        return mb;
    }

    // الغرض: يُصنَع وعاء الماتشا.
    static MB MatchaBowl()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        mb.Lathe("sage", new[] { V(0f, 0f), V(0.035f, 0f), V(0.04f, 0.008f), V(0.066f, 0.03f), V(0.071f, 0.07f) }, 14);
        mb.Lathe("cream", new[] { V(0.071f, 0.07f), V(0.064f, 0.07f), V(0.059f, 0.03f), V(0.035f, 0.013f), V(0f, 0.013f) }, 14);
        mb.jitter = 0.002f;
        mb.Lathe("matcha", new[] { V(0f, 0.013f), V(0.04f, 0.013f), V(0.022f, 0.032f), V(0f, 0.04f) }, 10);
        mb.jitter = 0f;
        return mb;
    }

    // الغرض: يُصنَع كوب الماتشا لاتيه.
    static MB MatchaLatte()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        mb.Lathe("cream", new[] { V(0f, 0f), V(0.042f, 0f), V(0.052f, 0.105f), V(0.046f, 0.105f), V(0.037f, 0.008f), V(0f, 0.008f) }, 14);
        mb.T(P(0f, 0.093f, 0f));
        mb.Cyl("matcha", 0.0475f, 0.002f, 14);
        mb.T(P(-0.009f, 0.0952f, 0.004f)); mb.Cyl("foam", 0.012f, 0.0008f, 10);
        mb.T(P(0.009f, 0.0952f, 0.004f)); mb.Cyl("foam", 0.012f, 0.0008f, 10);
        mb.T(P(0f, 0.0952f, 0f));
        mb.Prism("foam", new[] { V(-0.02f, 0.0f), V(0.02f, 0.0f), V(0f, -0.026f) }, 0f, 0.0008f);
        return mb;
    }

    // الغرض: تُصنَع علبة الحليب.
    static MB MilkCarton()
    {
        var mb = new MB();
        mb.T(P(0f, 0.07f, 0f)); mb.Box("white", P(0.08f, 0.14f, 0.08f));
        mb.T(P(0f, 0.07f, 0f)); mb.Box("sky", P(0.0806f, 0.045f, 0.0806f));
        mb.T(Vector3.zero);
        float y0 = 0.14f, y1 = 0.175f, w = 0.04f;
        mb.Quad("white", P(-w, y0, -w), P(-w, y0, w), P(0f, y1, w), P(0f, y1, -w), P(-1f, 1f, 0f));
        mb.Quad("white", P(w, y0, -w), P(0f, y1, -w), P(0f, y1, w), P(w, y0, w), P(1f, 1f, 0f));
        mb.Tri("white", P(-w, y0, -w), P(w, y0, -w), P(0f, y1, -w), Vector3.back);
        mb.Tri("white", P(-w, y0, w), P(w, y0, w), P(0f, y1, w), Vector3.forward);
        mb.T(P(0f, 0.181f, 0f)); mb.Box("white", P(0.006f, 0.014f, 0.08f));
        mb.T(P(0.02f, 0.158f, 0f), P(0f, 0f, -41f)); mb.Cyl("milkCap", 0.013f, 0.014f, 10);
        mb.T(P(0f, 0.105f, 0.0404f), P(90f, 0f, 0f)); mb.Cyl("milkCap", 0.012f, 0.001f, 10);
        return mb;
    }

    // الغرض: تُصنَع علبة الكورن فليكس.
    static MB CerealBox()
    {
        var mb = new MB();
        mb.T(P(0f, 0.08f, 0f)); mb.Box("cerealBox", P(0.11f, 0.16f, 0.045f));
        mb.T(P(0f, 0.065f, 0f)); mb.Box("cerealPanel", P(0.09f, 0.075f, 0.0458f));
        mb.T(P(0f, 0.135f, 0f)); mb.Box("berry", P(0.09f, 0.022f, 0.0458f));
        mb.T(P(0f, 0.052f, 0.0232f), P(90f, 0f, 0f)); mb.Cyl("sky", 0.028f, 0.0008f, 12);
        var rnd = new System.Random(9);
        for (int i = 0; i < 6; i++)
        {
            mb.T(P(-0.02f + i * 0.008f, 0.07f + (float)rnd.NextDouble() * 0.008f, 0.0236f), P(0f, 0f, (float)rnd.NextDouble() * 60f));
            mb.Box("flake", P(0.01f, 0.007f, 0.001f));
        }
        return mb;
    }

    // الغرض: يُصنَع صحن عميق.
    static void Bowl(MB mb, string outC, string inC, float R, float H, int seg = 16)
    {
        mb.T(Vector3.zero);
        mb.Lathe(outC, new[] { V(0f, 0f), V(R * 0.48f, 0f), V(R * 0.54f, H * 0.1f), V(R * 0.94f, H * 0.75f), V(R, H) }, seg);
        mb.Lathe(inC, new[] { V(R, H), V(R * 0.92f, H), V(R * 0.87f, H * 0.75f), V(R * 0.48f, H * 0.2f), V(0f, H * 0.2f) }, seg);
    }

    // الغرض: يُصنَع صحن الكورن فليكس.
    static MB CerealBowl()
    {
        var mb = new MB();
        Bowl(mb, "sky", "white", 0.085f, 0.06f);
        mb.T(P(0f, 0.047f, 0f)); mb.Cyl("milk", 0.076f, 0.001f, 16);
        var rnd = new System.Random(21);
        for (int i = 0; i < 20; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rnd.NextDouble()) * 0.06f;
            mb.T(P(Mathf.Cos(a) * d, 0.05f + (float)rnd.NextDouble() * 0.007f, Mathf.Sin(a) * d),
                 P((float)rnd.NextDouble() * 40f - 20f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 40f - 20f));
            mb.Box("flake", P(0.022f, 0.004f, 0.017f));
        }
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.1f + 0.4f;
            mb.T(P(Mathf.Cos(a) * 0.035f, 0.056f, Mathf.Sin(a) * 0.035f));
            mb.Sphere("berry", 0.008f, 6, 4);
        }
        return mb;
    }

    // الغرض: تُصنَع السلطة.
    static MB Salad()
    {
        var mb = new MB();
        Bowl(mb, "mint", "white", 0.105f, 0.06f, 18);
        var rnd = new System.Random(4);
        for (int k = 0; k < 16; k++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rnd.NextDouble()) * 0.075f;
            mb.jitter = 0.15f;
            mb.T(P(Mathf.Cos(a) * d, 0.04f + (float)rnd.NextDouble() * 0.03f, Mathf.Sin(a) * d),
                 P((float)rnd.NextDouble() * 50f - 25f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 50f - 25f),
                 P(0.04f, 0.01f, 0.03f));
            mb.Sphere(k % 3 == 0 ? "leafLight" : (k % 3 == 1 ? "leaf" : "leafDark"), 1f, 6, 4);
        }
        mb.jitter = 0f;
        for (int k = 0; k < 4; k++)
        {
            float a = k * 1.6f + 0.3f;
            mb.T(P(Mathf.Cos(a) * 0.045f, 0.072f, Mathf.Sin(a) * 0.045f), P(0f, k * 50f, 15f));
            mb.Box("tomato", P(0.024f, 0.018f, 0.02f));
        }
        for (int k = 0; k < 4; k++)
        {
            float a = k * 1.6f + 1.1f;
            mb.T(P(Mathf.Cos(a) * 0.05f, 0.07f, Mathf.Sin(a) * 0.05f), P(20f, k * 40f, 10f));
            mb.Cyl("cucumber", 0.017f, 0.006f, 10);
            mb.T(P(Mathf.Cos(a) * 0.05f, 0.07f, Mathf.Sin(a) * 0.05f), P(20f, k * 40f, 10f));
            mb.M = mb.M * Matrix4x4.Translate(P(0f, 0.0005f, 0f));
            mb.Cyl("cucumberIn", 0.0135f, 0.006f, 10);
        }
        return mb;
    }

    // الغرض: يُصنَع الساندويتش.
    static MB Sandwich()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        var tri = new[] { V(-0.08f, -0.08f), V(0.08f, -0.08f), V(-0.08f, 0.08f) };
        var big = new[] { V(-0.088f, -0.088f), V(0.094f, -0.088f), V(-0.088f, 0.094f) };
        SandwichSlice(mb, tri, 0f);
        mb.T(Vector3.zero);
        mb.jitter = 0.004f;
        mb.Prism("leaf", big, 0.018f, 0.024f);
        mb.jitter = 0f;
        for (int i = 0; i < 2; i++)
        {
            mb.T(P(-0.035f + i * 0.04f, 0.024f, -0.035f + (1 - i) * 0.025f));
            mb.Cyl("tomato", 0.032f, 0.008f, 12);
        }
        mb.T(Vector3.zero);
        mb.Prism("cheeseSlice", new[] { V(-0.084f, -0.084f), V(0.09f, -0.084f), V(-0.084f, 0.09f) }, 0.032f, 0.037f);
        SandwichSlice(mb, tri, 0.037f);
        return mb;
    }

    // الغرض: تُصنَع شريحة الخبز.
    static void SandwichSlice(MB mb, Vector2[] tri, float y)
    {
        mb.T(Vector3.zero);
        mb.Prism("bunIn", tri, y, y + 0.018f);
        mb.T(P(0f, y + 0.009f, -0.08f)); mb.Box("bun", P(0.168f, 0.0185f, 0.008f));
        mb.T(P(-0.08f, y + 0.009f, 0f)); mb.Box("bun", P(0.008f, 0.0185f, 0.168f));
        mb.T(P(0f, y + 0.009f, 0f), P(0f, 45f, 0f)); mb.Box("bun", P(0.232f, 0.0185f, 0.008f));
    }

    // الغرض: يُصنَع البرقر.
    static MB Burger(bool cheese)
    {
        var mb = new MB();
        BunBottom(mb, 0f);
        float y = 0.029f;
        mb.jitter = 0.002f;
        mb.T(P(0f, y, 0f));
        mb.Lathe("cookedMeat", new[] { V(0f, 0f), V(0.1f, 0f), V(0.108f, 0.012f), V(0.104f, 0.026f), V(0f, 0.026f) }, 16);
        mb.jitter = 0f;
        y += 0.026f;
        if (cheese)
        {
            mb.T(P(0f, y + 0.0025f, 0f), P(0f, 45f, 0f));
            mb.Box("cheeseSlice", P(0.15f, 0.005f, 0.15f));
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                mb.T(P(Mathf.Cos(a) * 0.1f, y - 0.008f, Mathf.Sin(a) * 0.1f), P(0f, -k * 90f - 45f, -55f));
                mb.Box("cheeseSlice", P(0.03f, 0.005f, 0.04f));
            }
            y += 0.005f;
        }
        mb.jitter = 0.006f;
        mb.T(P(0f, y, 0f));
        mb.Lathe("leaf", new[] { V(0f, 0f), V(0.118f, -0.004f), V(0.12f, 0.006f), V(0f, 0.008f) }, 18);
        mb.jitter = 0f;
        y += 0.008f;
        for (int i = 0; i < 2; i++)
        {
            mb.T(P(-0.035f + i * 0.07f, y, i * 0.01f));
            mb.Cyl("tomato", 0.045f, 0.01f, 12);
        }
        y += 0.01f;
        BunTop(mb, y);
        return mb;
    }

    // الغرض: تُصنَع البطاطس المقلية.
    static MB Fries()
    {
        var mb = new MB();
        var rnd = new System.Random(8);
        for (int i = 0; i < 18; i++)
        {
            float x = ((float)rnd.NextDouble() - 0.5f) * 0.085f, z = ((float)rnd.NextDouble() - 0.5f) * 0.04f;
            mb.T(P(x, 0.075f + (float)rnd.NextDouble() * 0.03f, z), P(((float)rnd.NextDouble() - 0.5f) * 20f, (float)rnd.NextDouble() * 90f, ((float)rnd.NextDouble() - 0.5f) * 24f));
            mb.Box("fry", P(0.012f, 0.1f, 0.012f));
        }
        mb.T(Vector3.zero);
        float bx = 0.045f, bz = 0.028f, tx = 0.062f, tz = 0.036f, h = 0.1f;
        Vector3 a0 = P(-bx, 0f, -bz), a1 = P(bx, 0f, -bz), a2 = P(bx, 0f, bz), a3 = P(-bx, 0f, bz);
        Vector3 b0 = P(-tx, h, -tz), b1 = P(tx, h, -tz), b2 = P(tx, h, tz), b3 = P(-tx, h, tz);
        mb.Quad("fryBox", a0, a1, b1, b0, Vector3.back);
        mb.Quad("fryBox", a1, a2, b2, b1, Vector3.right);
        mb.Quad("fryBox", a2, a3, b3, b2, Vector3.forward);
        mb.Quad("fryBox", a3, a0, b0, b3, Vector3.left);
        mb.Quad("fryBox", a0, a3, a2, a1, Vector3.down);
        mb.T(P(0f, 0.055f, -0.0335f), P(-90f + 8f, 0f, 0f)); mb.Cyl("fry", 0.018f, 0.001f, 10);
        return mb;
    }

    // الغرض: يُصنَع صحن فيه كورن فليكس بدون حليب.
    static MB BowlDry()
    {
        var mb = new MB();
        Bowl(mb, "sky", "white", 0.085f, 0.06f);
        var rnd = new System.Random(31);
        for (int i = 0; i < 34; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rnd.NextDouble()) * 0.062f;
            float h = 0.03f + (0.065f - d * 0.35f) * (float)rnd.NextDouble();
            mb.T(P(Mathf.Cos(a) * d, h, Mathf.Sin(a) * d), P((float)rnd.NextDouble() * 70f - 35f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 70f - 35f));
            mb.Box("flake", P(0.024f, 0.005f, 0.018f));
        }
        return mb;
    }

    // الغرض: يُصنَع كيس قهوة مع حبوب وكوب (لعرض مكان القهوة).
    static MB ShowCoffee()
    {
        var mb = new MB();
        mb.T(P(-0.09f, 0.13f, -0.02f)); mb.Box("kraft", P(0.15f, 0.26f, 0.1f));
        mb.T(P(-0.09f, 0.27f, -0.02f)); mb.Box("kraftDark", P(0.15f, 0.025f, 0.04f));
        mb.T(P(-0.09f, 0.12f, 0.031f)); mb.Box("cream", P(0.11f, 0.1f, 0.003f));
        mb.T(P(-0.09f, 0.12f, 0.033f), P(90f, 0f, 0f)); mb.Cyl("coffee", 0.028f, 0.002f, 12);
        var rnd = new System.Random(5);
        for (int i = 0; i < 12; i++)
        {
            mb.T(P(-0.02f + (float)rnd.NextDouble() * 0.1f, 0.008f, 0.07f + (float)rnd.NextDouble() * 0.06f), P(0f, (float)rnd.NextDouble() * 180f, 0f), P(1f, 0.7f, 1.4f));
            mb.Sphere("coffee", 0.012f, 6, 4);
        }
        mb.Add(Mug(true), P(0.1f, 0f, 0f), -30f);
        return mb;
    }

    // الغرض: تُصنَع علبة ماتشا مع صحن ومخفقة.
    static MB ShowMatcha()
    {
        var mb = new MB();
        mb.T(P(-0.1f, 0f, -0.02f)); mb.Cyl("matchaTin", 0.06f, 0.17f, 16);
        mb.T(P(-0.1f, 0.06f, -0.02f)); mb.Cyl("cream", 0.0605f, 0.05f, 16);
        mb.T(P(-0.1f, 0.17f, -0.02f)); mb.Cyl("gold", 0.063f, 0.025f, 16);
        mb.Add(MatchaBowl(), P(0.07f, 0f, 0.04f), 0f, 1.2f);
        mb.Add(Whisk(), P(0.12f, 0f, -0.08f), 20f, 0.9f);
        return mb;
    }

    // الغرض: تُصنَع علبة كورن فليكس كبيرة مع صحن.
    static MB ShowCereal()
    {
        var mb = new MB();
        mb.Add(CerealBox(), P(-0.07f, 0f, -0.03f), 12f, 1.5f);
        mb.Add(BowlDry(), P(0.11f, 0f, 0.05f), 0f, 1.1f);
        return mb;
    }

    // الغرض: تُصنَع سلة خبز.
    static MB ShowBread()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        mb.Lathe("basket", new[] { V(0f, 0f), V(0.13f, 0f), V(0.17f, 0.07f), V(0.18f, 0.08f) }, 18, 1.25f, 1f);
        mb.Lathe("basketDark", new[] { V(0.18f, 0.08f), V(0.165f, 0.08f), V(0.155f, 0.07f), V(0.12f, 0.012f), V(0f, 0.012f) }, 18, 1.25f, 1f);
        for (int i = 0; i < 6; i++)
        {
            mb.T(P(0f, 0.03f + (i % 2) * 0.004f, 0f), P(0f, i * 30f, 0f));
            mb.Box("basketDark", P(0.44f, 0.006f, 0.008f));
        }
        mb.Add(Bun(), P(-0.08f, 0.012f, 0.02f), 0f, 0.9f);
        mb.Add(Bun(), P(0.09f, 0.012f, -0.02f), 40f, 0.9f);
        mb.Add(Bun(), P(0.0f, 0.05f, 0.0f), 80f, 0.85f);
        return mb;
    }

    // الغرض: يُصنَع قالب جبن مع قطعة.
    static MB ShowCheese()
    {
        var mb = new MB();
        mb.T(P(0f, 0.012f, 0f)); mb.Cyl("wood", 0.2f, 0.024f, 18);
        mb.T(P(0.06f, 0.09f, -0.02f)); mb.Box("cheese", P(0.18f, 0.13f, 0.14f));
        float[,] holes = { { 0.0f, 0.1f, 0.025f }, { 0.1f, 0.06f, 0.018f }, { 0.04f, 0.12f, 0.012f } };
        for (int i = 0; i < holes.GetLength(0); i++)
        {
            mb.T(P(holes[i, 0], holes[i, 1], 0.051f), P(90f, 0f, 0f)); mb.Cyl("cheeseHole", holes[i, 2], 0.002f, 10);
        }
        mb.Add(CheeseWedge(), P(-0.1f, 0.024f, 0.05f), 30f, 0.8f);
        return mb;
    }

    // الغرض: يُصنَع صندوق خشب فيه خس.
    static MB ShowLettuce()
    {
        var mb = new MB();
        mb.T(P(0f, 0.01f, 0f)); mb.Box("woodDark", P(0.42f, 0.02f, 0.3f));
        for (int k = 0; k < 2; k++)
        {
            float y = 0.04f + k * 0.055f;
            mb.T(P(0f, y, 0.145f)); mb.Box("wood", P(0.42f, 0.04f, 0.015f));
            mb.T(P(0f, y, -0.145f)); mb.Box("wood", P(0.42f, 0.04f, 0.015f));
            mb.T(P(0.205f, y, 0f)); mb.Box("wood", P(0.015f, 0.04f, 0.3f));
            mb.T(P(-0.205f, y, 0f)); mb.Box("wood", P(0.015f, 0.04f, 0.3f));
        }
        mb.Add(LettuceWhole(), P(-0.1f, 0.02f, 0.02f), 0f, 1f);
        mb.Add(LettuceWhole(), P(0.1f, 0.02f, -0.02f), 60f, 1f);
        mb.Add(LettuceWhole(), P(0.0f, 0.07f, 0.04f), 120f, 0.9f);
        return mb;
    }

    // الغرض: يُصنَع صحن فيه طماطم.
    static MB ShowTomato()
    {
        var mb = new MB();
        Bowl(mb, "white", "cream", 0.24f, 0.07f, 20);
        mb.Add(Tomato(), P(-0.09f, 0.02f, 0.02f), 0f, 0.95f);
        mb.Add(Tomato(), P(0.09f, 0.02f, -0.03f), 70f, 0.95f);
        mb.Add(Tomato(), P(0.0f, 0.02f, 0.1f), 140f, 0.9f);
        mb.Add(Tomato(), P(0.02f, 0.1f, 0.0f), 200f, 0.9f);
        return mb;
    }

    // الغرض: تُصنَع علبتين حليب.
    static MB ShowMilk()
    {
        var mb = new MB();
        mb.Add(MilkCarton(), P(-0.06f, 0f, 0f), 10f, 1.1f);
        mb.Add(MilkCarton(), P(0.07f, 0f, 0.02f), -20f, 1.1f);
        return mb;
    }

    // الغرض: يُصنَع صحن فواكه للزينة.
    static MB FruitBowl()
    {
        var mb = new MB();
        Bowl(mb, "basket", "basketDark", 0.2f, 0.07f, 18);
        string[] f = { "orange", "apple", "orange", "apple", "lidRed" };
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad;
            mb.T(P(Mathf.Cos(a) * 0.09f, 0.06f, Mathf.Sin(a) * 0.09f));
            mb.Sphere(f[i] == "lidRed" ? "apple" : f[i], 0.055f, 10, 7);
        }
        mb.T(P(0f, 0.12f, 0f), P(0f, 30f, 70f), P(1f, 1f, 0.6f));
        mb.Lathe("banana", new[] { V(0f, -0.1f), V(0.025f, -0.08f), V(0.03f, 0f), V(0.025f, 0.08f), V(0f, 0.1f) }, 8);
        return mb;
    }

    // الغرض: تُصنَع برطمانات زجاج ملونة.
    static MB JarSet()
    {
        var mb = new MB();
        string[] c = { "jam", "honey", "flour" };
        string[] l = { "lidRed", "gold", "mint" };
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 0.13f, h = 0.12f + (i % 2) * 0.05f;
            mb.T(P(x, 0f, 0f)); mb.Cyl("glass", 0.055f, h, 14);
            mb.T(P(x, 0.004f, 0f)); mb.Cyl(c[i], 0.05f, h * 0.7f, 14);
            mb.T(P(x, h, 0f)); mb.Cyl(l[i], 0.058f, 0.025f, 14);
        }
        return mb;
    }

    // الغرض: تُصنَع قارورات زيت وخل.
    static MB Bottles()
    {
        var mb = new MB();
        mb.T(P(-0.05f, 0f, 0f));
        mb.Lathe("oil", new[] { V(0f, 0f), V(0.045f, 0f), V(0.045f, 0.2f), V(0.015f, 0.26f), V(0.015f, 0.31f), V(0f, 0.31f) }, 12);
        mb.T(P(0.06f, 0f, 0.02f));
        mb.Lathe("leafDark", new[] { V(0f, 0f), V(0.04f, 0f), V(0.04f, 0.17f), V(0.013f, 0.23f), V(0.013f, 0.27f), V(0f, 0.27f) }, 12);
        mb.T(P(-0.05f, 0.31f, 0f)); mb.Cyl("woodDark", 0.017f, 0.025f, 8);
        mb.T(P(0.06f, 0.27f, 0.02f)); mb.Cyl("woodDark", 0.015f, 0.022f, 8);
        return mb;
    }

    // الغرض: يُصنَع وعاء فيه ملاعق ومغارف.
    static MB UtensilCrock()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        mb.Lathe("sky", new[] { V(0f, 0f), V(0.07f, 0f), V(0.075f, 0.16f), V(0.068f, 0.16f), V(0.064f, 0.01f), V(0f, 0.01f) }, 14);
        string[] c = { "wood", "steel", "woodDark", "steel" };
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f * Mathf.Deg2Rad;
            Vector3 b = P(Mathf.Cos(a) * 0.025f, 0.02f, Mathf.Sin(a) * 0.025f);
            Vector3 t = P(Mathf.Cos(a) * 0.06f, 0.33f + (i % 2) * 0.03f, Mathf.Sin(a) * 0.06f);
            mb.T(Vector3.zero);
            mb.Rod(c[i], b, t, 0.008f);
            mb.T(t);
            if (i % 2 == 0) mb.Box(c[i], P(0.045f, 0.06f, 0.012f));
            else mb.Sphere(c[i], 0.025f, 8, 5);
        }
        return mb;
    }

    // الغرض: يُصنَع مقلاة للتعليق.
    static MB Pan()
    {
        var mb = new MB();
        mb.T(Vector3.zero, P(90f, 0f, 0f));
        mb.Lathe("pan", new[] { V(0f, 0f), V(0.12f, 0f), V(0.14f, 0.04f), V(0.13f, 0.04f), V(0.11f, 0.008f), V(0f, 0.008f) }, 18);
        mb.T(Vector3.zero);
        mb.Rod("woodDark", P(0f, 0.13f, -0.01f), P(0f, 0.3f, -0.01f), 0.012f);
        mb.T(P(0f, 0.32f, -0.01f), P(90f, 0f, 0f)); mb.Cyl("steel", 0.012f, 0.006f, 8);
        return mb;
    }

    // الغرض: يُصنَع رف بهارات.
    static MB SpiceRack()
    {
        var mb = new MB();
        mb.T(P(0f, 0.01f, 0f)); mb.Box("wood", P(0.42f, 0.02f, 0.08f));
        mb.T(P(0f, 0.14f, 0f)); mb.Box("wood", P(0.42f, 0.02f, 0.08f));
        mb.T(P(0f, 0.13f, -0.038f)); mb.Box("woodDark", P(0.42f, 0.26f, 0.008f));
        string[] c = { "spiceA", "spiceB", "spiceC", "spiceB", "spiceA", "spiceC" };
        for (int r = 0; r < 2; r++)
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.13f, y = 0.02f + r * 0.13f;
                mb.T(P(x, y, 0f)); mb.Cyl("glass", 0.028f, 0.09f, 10);
                mb.T(P(x, y + 0.003f, 0f)); mb.Cyl(c[r * 3 + i], 0.025f, 0.06f, 10);
                mb.T(P(x, y + 0.09f, 0f)); mb.Cyl("darkSteel", 0.03f, 0.015f, 10);
            }
        return mb;
    }

    // الغرض: تُصنَع كتب طبخ مكدسة.
    static MB BookStack()
    {
        var mb = new MB();
        string[] c = { "bookA", "bookB", "bookC" };
        for (int i = 0; i < 3; i++)
        {
            mb.T(P(0f, 0.02f + i * 0.04f, 0f), P(0f, i * 11f - 10f, 0f)); mb.Box(c[i], P(0.24f, 0.038f, 0.17f));
            mb.T(P(0.003f, 0.02f + i * 0.04f, 0f), P(0f, i * 11f - 10f, 0f)); mb.Box("cream", P(0.235f, 0.03f, 0.165f));
        }
        return mb;
    }

    // الغرض: يُصنَع كيس طحين.
    static MB FlourSack()
    {
        var mb = new MB();
        mb.jitter = 0.01f;
        mb.T(P(0f, 0.2f, 0f), Vector3.zero, P(1f, 1.3f, 0.75f)); mb.Sphere("flour", 0.17f, 12, 8);
        mb.jitter = 0f;
        mb.T(P(0f, 0.4f, 0f)); mb.Cyl("kraftDark", 0.05f, 0.03f, 10);
        mb.T(P(0f, 0.2f, 0.125f)); mb.Box("bookA", P(0.14f, 0.09f, 0.004f));
        return mb;
    }

    // الغرض: تُصنَع سلة بصل وبطاطس.
    static MB OnionBasket()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        mb.Lathe("basket", new[] { V(0f, 0f), V(0.2f, 0f), V(0.23f, 0.14f), V(0.24f, 0.15f) }, 18);
        mb.Lathe("basketDark", new[] { V(0.24f, 0.15f), V(0.22f, 0.15f), V(0.21f, 0.14f), V(0.19f, 0.012f), V(0f, 0.012f) }, 18);
        var rnd = new System.Random(3);
        for (int i = 0; i < 8; i++)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)rnd.NextDouble() * 0.14f;
            mb.T(P(Mathf.Cos(a) * d, 0.13f + (float)rnd.NextDouble() * 0.04f, Mathf.Sin(a) * d), Vector3.zero, P(1f, 0.85f, 1f));
            mb.Sphere(i % 2 == 0 ? "onion" : "potato", 0.055f, 8, 6);
        }
        return mb;
    }

    // الغرض: تُصنَع صحون خلط متداخلة.
    static MB MixingBowls()
    {
        var mb = new MB();
        Bowl(mb, "mint", "white", 0.2f, 0.1f, 18);
        mb.Add(Bowl2("bookB"), P(0f, 0.02f, 0f));
        return mb;
    }

    // الغرض: يُصنَع صحن صغير بلون معيّن.
    static MB Bowl2(string c)
    {
        var mb = new MB();
        Bowl(mb, c, "white", 0.15f, 0.09f, 18);
        return mb;
    }

    // الغرض: يُصنَع الصحن.
    static MB Plate()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        mb.Lathe("white", new[] { V(0f, 0f), V(0.06f, 0f), V(0.066f, 0.006f), V(0.12f, 0.013f), V(0.13f, 0.021f), V(0.124f, 0.023f), V(0.06f, 0.011f), V(0f, 0.011f) }, 20);
        mb.T(P(0f, 0.0008f, 0f));
        mb.Lathe("sky", new[] { V(0.112f, 0.0172f), V(0.118f, 0.0182f) }, 20);
        return mb;
    }

    // الغرض: يُصنَع لوح التقطيع.
    static MB CuttingBoard()
    {
        var mb = new MB();
        mb.T(P(0f, 0.0125f, 0f)); mb.Box("wood", P(0.24f, 0.025f, 0.22f));
        mb.T(P(0f, 0.0125f, 0f)); mb.Box("wood", P(0.3f, 0.025f, 0.16f));
        foreach (var x in new[] { -0.12f, 0.12f })
            foreach (var z in new[] { -0.08f, 0.08f }) { mb.T(P(x, 0f, z)); mb.Cyl("wood", 0.03f, 0.025f, 10); }
        mb.T(P(0.18f, 0.0125f, 0f)); mb.Box("wood", P(0.07f, 0.025f, 0.07f));
        mb.T(P(0.215f, 0f, 0f)); mb.Cyl("wood", 0.035f, 0.025f, 12);
        mb.T(P(0.22f, -0.0005f, 0f)); mb.Cyl("woodDark", 0.011f, 0.026f, 10);
        mb.T(P(-0.02f, 0.0252f, 0f)); mb.Box("woodDark", P(0.2f, 0.0004f, 0.003f));
        return mb;
    }

    // الغرض: تُصنَع السكين.
    static MB Knife()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        mb.Prism("steel", new[] { V(0f, 0.022f), V(0.205f, 0.02f), V(0.17f, -0.01f), V(0.1f, -0.022f), V(0f, -0.022f) }, 0.006f, 0.0095f);
        mb.T(P(-0.05f, 0.009f, 0f)); mb.Box("woodDark", P(0.1f, 0.018f, 0.03f));
        mb.T(P(-0.025f, 0f, 0f)); mb.Cyl("steel", 0.0045f, 0.0185f, 8);
        mb.T(P(-0.07f, 0f, 0f)); mb.Cyl("steel", 0.0045f, 0.0185f, 8);
        mb.T(P(0.004f, 0.009f, 0f)); mb.Box("darkSteel", P(0.01f, 0.02f, 0.034f));
        return mb;
    }

    // الغرض: تُصنَع الخفّاقة.
    static MB Whisk()
    {
        var mb = new MB();
        mb.T(P(0f, 0.1f, 0f));
        mb.Lathe("mint", new[] { V(0f, 0f), V(0.012f, 0f), V(0.015f, 0.08f), V(0.01f, 0.095f), V(0f, 0.095f) }, 10);
        mb.T(P(0f, 0.098f, 0f));
        mb.Cyl("steel", 0.013f, 0.006f, 10);
        for (int k = 0; k < 4; k++)
        {
            var pts = new List<Vector3>();
            float yaw = k * 45f * Mathf.Deg2Rad;
            for (int i = 0; i <= 16; i++)
            {
                float t = Mathf.Lerp(0f, Mathf.PI * 2f, i / 16f);
                float u = (1f - Mathf.Cos(t)) * 0.5f;
                float y = Mathf.Lerp(0.1f, 0.005f, u);
                float x = Mathf.Sign(Mathf.Sin(t)) * 0.045f * Mathf.Sin(u * Mathf.PI * 0.9f + 0.15f);
                pts.Add(P(Mathf.Cos(yaw) * x, y, Mathf.Sin(yaw) * x));
            }
            mb.T(Vector3.zero);
            mb.Path("steel", pts, 0.0018f);
        }
        return mb;
    }

    // الغرض: تُصنَع سلة الزبالة.
    static MB TrashCan()
    {
        var mb = new MB();
        mb.T(Vector3.zero);
        mb.Lathe("darkSteel", new[] { V(0f, 0f), V(0.15f, 0f), V(0.152f, 0.03f), V(0f, 0.03f) }, 18);
        mb.Lathe("mint", new[] { V(0.15f, 0.03f), V(0.158f, 0.3f), V(0.165f, 0.56f) }, 18);
        mb.Lathe("steel", new[] { V(0f, 0.56f), V(0.172f, 0.56f), V(0.172f, 0.585f), V(0.13f, 0.61f), V(0.05f, 0.62f), V(0f, 0.62f) }, 18);
        mb.T(P(0f, 0.63f, 0f)); mb.Box("darkSteel", P(0.07f, 0.015f, 0.025f));
        mb.T(P(0f, 0.025f, 0.17f)); mb.Box("darkSteel", P(0.09f, 0.015f, 0.06f));
        return mb;
    }
}
#endif
