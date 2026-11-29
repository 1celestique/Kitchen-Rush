using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

// الغرض من الملف: السكنات الجديدة من Meshy (العائلة والزباين وشخصيات الأونلاين): تنحط مكان الأشكال القديمة وتستخدم كل حركاتها.
// نينا ما تتغير هنا (لها Nina3D).

// الغرض: يُشغَّل موديل سكن وحركاته (وقوف، مشي، ركض، جلوس، كلام، تصفيق...).
public class Skin3D : MonoBehaviour
{
    [Tooltip("رقم السكن (a لين h للشخصيات، o1 لين o4 للأونلاين)")] public string id;
    [Tooltip("كل الحركات اللي جات مع الموديل")] public AnimationClip[] clips;
    [Tooltip("طول الموديل الأصلي (المحرر يحسبه)")] public float nativeHeight = 1f;

    [Tooltip("الشكل القديم اللي ناخذ منه هل تمشي ولا جالسة")] public ChibiAnim source;
    [Tooltip("تمشي الحين (لو ما فيه شكل قديم)")] public bool walking;
    [Tooltip("جالسة دايم (مثل الأم بالكرسي)")] public bool forceSit;

    // ===== السكنات المتوفرة =====
    // شخصيات الأونلاين اللي تنختار: 0 = نينا، والباقي سكنات الطباخات بالألوان
    public static readonly string[] OnlineIds = { "", "o1", "o2", "o3", "o4" };
    public static readonly string[] OnlineNames = { "NINA", "CHERRY", "MATCHA", "STRAWBERRY", "MINT" };
    public static readonly Color[] OnlineColors =
    {
        new Color(0.3f, 0.36f, 0.62f), new Color(0.85f, 0.35f, 0.22f), new Color(0.45f, 0.62f, 0.4f),
        new Color(0.93f, 0.55f, 0.66f), new Color(0.1f, 0.55f, 0.58f),
    };
    // الزباين والجالسين بالمطعم يتوزعون على هذولي
    static readonly string[] CrowdIds = { "a", "b", "c", "h", "e", "f", "d", "g" };

    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

    // الغرض: يُجاب قالب السكن من Resources/Skins.
    public static GameObject Prefab(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        GameObject p;
        if (!prefabs.TryGetValue(id, out p) || p == null)
        {
            p = Resources.Load<GameObject>("Skins/Skin_" + id);
            prefabs[id] = p;
        }
        return p;
    }

    // الغرض: أي سكن يناسب هالشخصية حسب اسمها (العائلة لها سكن ثابت، والزباين يتوزعون).
    public static string PickFor(string name, int index)
    {
        if (name.Contains("Mom")) return "d";
        if (name.Contains("Dad")) return "f";
        if (name.Contains("Sister")) return "c";
        if (name.Contains("Grandma") || name.Contains("Granny")) return "g";
        if (name.Contains("Grandpa")) return "e";
        if (name.Contains("Sara")) return "b";
        if (name.Contains("Lulu")) return "h";
        if (name.StartsWith("Customer_") || name.StartsWith("Diner_") || name.StartsWith("Guest"))
            return CrowdIds[Mathf.Abs(index) % CrowdIds.Length];
        return null;
    }

    // ===== تركيب السكنات تلقائياً بكل مشهد =====

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Dress();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) { Dress(); }

    // ===== الأثاث على مقاس الشخصيات الجديدة =====
    // الشخصيات الجديدة أقصر من الكراسي والطاولات القديمة (كانت تغرق فيها)، فنوطّي الأثاث اللي يجلسون عليه
    public const float FurnitureScale = 0.8f;
    static readonly string[] FurnitureNames = { "DiningTable", "PartyTable", "Dining_Table", "Sofa", "Armchair", "CoffeeTable", "Bar_Stool" };

    // الغرض: يُوطّى أثاث الجلوس بالمشهد (مرة وحدة بس).
    public static int FitFurniture()
    {
        int n = 0;
        float k = FurnitureScale;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (System.Array.IndexOf(FurnitureNames, t.name) < 0) continue;
            if (t.Find("FitDone") != null) continue;
            foreach (Transform c in t)
            {
                var lp = c.localPosition; lp.y *= k; c.localPosition = lp;
                // الشخصيات اللي جالسة عليها ما نصغرها، بس الأثاث
                bool person = c.GetComponentInChildren<ChibiAnim>(true) != null || c.GetComponentInChildren<Skin3D>(true) != null || c.name == "Mom" || c.name == "MomSkin";
                if (!person) { var ls = c.localScale; ls.y *= k; c.localScale = ls; }
            }
            foreach (var bc in t.GetComponents<BoxCollider>())
            {
                var ce = bc.center; ce.y *= k; bc.center = ce;
                var sz = bc.size; sz.y *= k; bc.size = sz;
            }
            var mark = new GameObject("FitDone");
            mark.transform.SetParent(t, false);
            n++;
        }
        // نينا بمشهد البداية تجلس على الكنب: نوطّي مكان جلستها مع الكنب
        if (n > 0)
            foreach (var cs in Object.FindObjectsByType<IntroCutscene>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                cs.seat.y *= k;
        return n;
    }

    // الغرض: كل الشخصيات الجانبية بالمشهد تلبس سكناتها الجديدة (نينا لا).
    public static void Dress()
    {
        FitFurniture();
        int crowd = 0;
        foreach (var a in Object.FindObjectsByType<ChibiAnim>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (a == null || a.GetComponentInParent<ChefController>() != null) continue;
            int idx = crowd;
            string n = a.name;
            int u = n.LastIndexOf('_');
            int num;
            if (u >= 0 && int.TryParse(n.Substring(u + 1), out num)) idx = num;
            string id = PickFor(n, idx);
            if (id == null) continue;
            crowd++;
            Attach(a.transform, a, id, 1.3f * a.transform.lossyScale.y);
        }
        // زباين الطابور (لو شكلهم موديل قديم مو ChibiAnim) يلبسون سكنات الزباين الجديدة
        foreach (var q in Object.FindObjectsByType<CustomerQueue>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (q.customers == null) continue;
            for (int i = 0; i < q.customers.Length; i++)
            {
                var t = q.customers[i];
                if (t == null || t.Find("Skin3D") != null) continue;
                string id = PickFor("Customer_" + i, i);
                if (id == null) continue;
                var sk = Attach(t, t.GetComponent<ChibiAnim>(), id, 1.3f * t.lossyScale.y);
                if (sk == null) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                    if (!r.transform.IsChildOf(sk.transform)) r.enabled = false;
            }
        }
        // الأم القديمة (موديل FBX جالس) تصير السكن الجديد
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name != "Mom" || t.GetComponent<Animator>() == null) continue;
            if (t.parent != null && t.parent.Find("MomSkin") != null) continue;
            // نحطها جنبها (مو داخلها) عشان ما تاخذ دوران وتكبير ملف الـ FBX القديم
            var holder = new GameObject("MomSkin");
            holder.transform.SetParent(t.parent, false);
            holder.transform.position = t.position;
            holder.transform.rotation = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
            var s = Attach(holder.transform, null, "d", 1.3f);
            if (s == null) { Object.Destroy(holder); continue; }
            holder.SetActive(t.gameObject.activeSelf);
            s.forceSit = true;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }
    }

    // الغرض: يُحط السكن داخل شخصية ويخفي شكلها القديم.
    public static Skin3D Attach(Transform owner, ChibiAnim oldLook, string id, float height)
    {
        var prefab = Prefab(id);
        if (prefab == null || owner == null) return null;
        var old = owner.Find("Skin3D");
        if (old != null) return old.GetComponent<Skin3D>();
        var go = Instantiate(prefab);
        go.name = "Skin3D";
        // نحطه بمكان الشخصية بدون ما ياخذ تكبيرها القديم
        go.transform.SetParent(owner, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        var s = go.GetComponent<Skin3D>();
        float parentScale = Mathf.Max(0.01f, owner.lossyScale.y);
        go.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, s.nativeHeight) / parentScale);
        s.source = oldLook;
        // نخفي الشكل القديم (كل اللي مو داخل السكن)
        var hideRoot = oldLook != null ? oldLook.transform : owner;
        foreach (var r in hideRoot.GetComponentsInChildren<Renderer>(true))
            if (!r.transform.IsChildOf(go.transform)) r.enabled = false;
        return s;
    }

    // ===== الحركات =====
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    float[] weights;
    int idleIdx = -1, walkIdx = -1, runIdx = -1;
    readonly List<int> idles = new List<int>(), sits = new List<int>(), cheers = new List<int>();
    int curIdle, curSit;
    float nextSwap;
    Vector3 lastPos;
    float speed;

    void Start()
    {
        var anim = GetComponentInChildren<Animator>();
        if (anim == null || clips == null || clips.Length == 0) return;
        anim.runtimeAnimatorController = null;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        graph = PlayableGraph.Create("Skin3D_" + id);
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var output = AnimationPlayableOutput.Create(graph, "Anim", anim);
        mixer = AnimationMixerPlayable.Create(graph, clips.Length);
        weights = new float[clips.Length];
        for (int i = 0; i < clips.Length; i++)
        {
            var c = clips[i];
            var p = AnimationClipPlayable.Create(graph, c);
            // كل شخصية تبدأ من نقطة مختلفة عشان ما يتحركون كلهم سوا
            p.SetTime(Random.value * c.length);
            graph.Connect(p, 0, mixer, i);
            string n = c.name.ToLower();
            if (n.Contains("walk")) walkIdx = i;
            else if (n.Contains("run")) runIdx = i;
            else if (n.Contains("clap") || n.Contains("cheer")) { cheers.Add(i); sits.Add(i); }
            else if (n.Contains("sit") && !n.Contains("to_stand")) sits.Add(i);
            else if (n.Contains("idle") || n.Contains("talk")) idles.Add(i);
        }
        if (idles.Count > 0) idleIdx = idles[0];
        else idleIdx = walkIdx >= 0 ? walkIdx : 0;
        // الجلوس: نفضل حركات الكرسي (شرب، كلام، تصفيق) على القعدة على الأرض
        sits.Sort((x, y) => Score(clips[y].name).CompareTo(Score(clips[x].name)));
        curIdle = idleIdx;
        curSit = sits.Count > 0 ? sits[0] : idleIdx;
        output.SetSourcePlayable(mixer);
        lastPos = transform.position;
        nextSwap = Time.time + Random.Range(5f, 10f);
        Blend(true);
        graph.Play();
    }

    static int Score(string n)
    {
        n = n.ToLower();
        if (n.Contains("drink") || n.Contains("wag")) return 3;
        if (n.Contains("clap")) return 2;
        if (n.Contains("cross")) return 0;
        return 1;
    }

    // الغرض: يُختار وش الحركة الحين: جلوس، ركض، مشي، أو وقوف (ويتنوع بين الوقفات والجلسات كل شوي).
    int Pick()
    {
        bool sit = forceSit || (source != null && source.mode == ChibiAnim.Mode.Sit);
        bool cheer = source != null && source.cheer;
        bool walk = source != null ? source.mode == ChibiAnim.Mode.Walk : walking;
        if (Time.time > nextSwap)
        {
            nextSwap = Time.time + Random.Range(6f, 12f);
            if (idles.Count > 1) curIdle = idles[Random.Range(0, idles.Count)];
            if (sits.Count > 1) curSit = sits[Random.Range(0, Mathf.Min(2, sits.Count))];
        }
        if (sit) return cheer && cheers.Count > 0 ? cheers[0] : curSit;
        if (walk || speed > 0.25f)
        {
            if (speed > 2.6f && runIdx >= 0) return runIdx;
            return walkIdx >= 0 ? walkIdx : curIdle;
        }
        return curIdle;
    }

    void Blend(bool snap)
    {
        if (!mixer.IsValid()) return;
        int want = Pick();
        float k = snap ? 1f : Mathf.Clamp01(Time.deltaTime * 6f);
        for (int i = 0; i < weights.Length; i++)
        {
            weights[i] = Mathf.MoveTowards(weights[i], i == want ? 1f : 0f, k);
            mixer.SetInputWeight(i, weights[i]);
        }
    }

    void Update()
    {
        var p = transform.position;
        float dt = Mathf.Max(0.0001f, Time.deltaTime);
        var d = p - lastPos; d.y = 0f;
        speed = Mathf.Lerp(speed, d.magnitude / dt, 1f - Mathf.Exp(-8f * dt));
        lastPos = p;
        Blend(false);
    }

    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }
}
