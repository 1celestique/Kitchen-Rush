using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// الغرض من الملف: شخصية نينا الجديدة (3D من Meshy): تنحط مكان الشكل القديم، وتمشي أو توقف حسب حركة اللاعبة.

// الغرض: يُشغَّل موديل نينا الـ 3D وحركاته (وقوف ومشي).
public class Nina3D : MonoBehaviour
{
    [Tooltip("حركة الوقوف")] public AnimationClip idle;
    [Tooltip("حركة المشي")] public AnimationClip walk;
    [Tooltip("حركة الجلوس (مستلفة من سكن ثاني، نفس العظام)")] public AnimationClip sit;
    [Tooltip("طول الموديل الأصلي (المحرر يحسبه)")] public float nativeHeight = 1f;

    [Tooltip("الشكل القديم اللي ناخذ منه هل نينا تمشي ولا واقفة")]
    public ChibiAnim source;
    [Tooltip("تمشي الحين (لو ما فيه شكل قديم، مثل شكل صاحبتي بالأونلاين)")]
    public bool walking;

    // آخر طول استخدمناه لنينا، عشان صاحبتي بالأونلاين تطلع بنفس الطول
    public static float LastHeight = 1.25f;

    static GameObject prefab;
    static bool looked;

    // الغرض: هل موديل نينا الجديد موجود باللعبة.
    public static bool Available { get { return Prefab != null; } }

    static GameObject Prefab
    {
        get
        {
            // نعيد البحث لو ما لقيناه (ممكن ينضاف بعدين)
            if (prefab == null && (!looked || Time.frameCount % 120 == 0)) { prefab = Resources.Load<GameObject>("Nina3D"); looked = true; }
            return prefab;
        }
    }

    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    float blend, sitBlend;
    bool sitStarted;

    // الغرض: نينا بمشاهد القصة (البداية وعيد الميلاد) تصير بالشكل الجديد بعد.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void HookScenes()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnScene;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnScene;
        DressCutscenes();
    }

    static void OnScene(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
    {
        DressCutscenes();
        // بعض الطباخات تبني شكلها بأول فريم، فنعيد بعد فريمين
        new GameObject("Nina3D_Later").AddComponent<DressLater>();
    }

    // الغرض: يعيد تلبيس نينا بعد ما المشهد يكمل أول فريمين.
    class DressLater : MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            yield return null;
            yield return null;
            DressCutscenes();
            Destroy(gameObject);
        }
    }

    static void DressCutscenes()
    {
        if (!Available) return;
        foreach (var cs in FindObjectsByType<IntroCutscene>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (cs.nina == null) continue;
            var look = cs.nina.GetComponentInChildren<ChibiAnim>(true);
            Attach(look != null ? look.transform : cs.nina, look, look != null ? 1.2f : 1.2f * cs.nina.lossyScale.y);
        }
        // الطباخة نفسها لو كانت مطفية بمشهد قصة (مثل عيد الميلاد) ما يمديها تلبس نينا الـ 3D، فنلبسها هنا
        var chefs = new System.Collections.Generic.List<Component>();
        chefs.AddRange(FindObjectsByType<ChefController>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        foreach (var sk in FindObjectsByType<ChefSkin>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (sk.GetComponent<ChefController>() == null) chefs.Add(sk);
        // بالأونلاين الطباخة تلبس الشخصية المختارة (NetPlayer)، فما نلمسها هنا
        if (LevelData.Online >= 0) chefs.Clear();
        foreach (var cc in chefs)
        {
            if (cc == null || cc.GetComponentInChildren<Nina3D>(true) != null || cc.GetComponentInChildren<Skin3D>(true) != null) continue;
            var ch = cc.GetComponentInChildren<ChibiAnim>(true);
            if (ch != null) { Attach(cc.transform, ch, 0f); continue; }
            // الطباخة القديمة (شكل Visual) بدون ChibiAnim: نحط نينا الـ 3D بنفس طولها ونخفي القديم
            var vis = cc.transform.Find("Visual");
            if (vis == null) continue;
            var rs = vis.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) continue;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var n = Attach(cc.transform, null, Mathf.Clamp(b.size.y, 0.8f, 1.6f));
            if (n == null) continue;
            foreach (var r in rs) r.enabled = false;
        }
        // أي نينا قديمة ثانية بالمشاهد تصير نينا الـ 3D
        foreach (var a in FindObjectsByType<ChibiAnim>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (a == null || a.GetComponentInParent<ChefController>() != null) continue;
            if (a.name.IndexOf("nina", System.StringComparison.OrdinalIgnoreCase) < 0 && (a.transform.parent == null || a.transform.parent.name.IndexOf("nina", System.StringComparison.OrdinalIgnoreCase) < 0)) continue;
            if (a.GetComponentInChildren<Nina3D>(true) != null) continue;
            Attach(a.transform, a, 1.2f);
        }
    }

    // الغرض: تُجهَّز الحركات (بدون Animator Controller) وتبدأ.
    void Start()
    {
        var anim = GetComponentInChildren<Animator>();
        if (anim == null || idle == null) return;
        anim.runtimeAnimatorController = null;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create("Nina3D");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var output = AnimationPlayableOutput.Create(graph, "Anim", anim);
        mixer = AnimationMixerPlayable.Create(graph, 3);
        graph.Connect(AnimationClipPlayable.Create(graph, idle), 0, mixer, 0);
        graph.Connect(AnimationClipPlayable.Create(graph, walk != null ? walk : idle), 0, mixer, 1);
        graph.Connect(AnimationClipPlayable.Create(graph, sit != null ? sit : idle), 0, mixer, 2);
        mixer.SetInputWeight(0, 1f);
        mixer.SetInputWeight(1, 0f);
        mixer.SetInputWeight(2, 0f);
        output.SetSourcePlayable(mixer);
        graph.Play();
    }

    // الغرض: تنتقل نينا بنعومة بين الوقوف والمشي.
    void Update()
    {
        if (source != null) walking = source.mode == ChibiAnim.Mode.Walk;
        bool sitting = source != null && source.mode == ChibiAnim.Mode.Sit && sit != null;
        blend = Mathf.MoveTowards(blend, walking ? 1f : 0f, Time.deltaTime * 6f);
        sitBlend = sitStarted ? Mathf.MoveTowards(sitBlend, sitting ? 1f : 0f, Time.deltaTime * 6f) : (sitting ? 1f : 0f);
        sitStarted = true;
        if (mixer.IsValid())
        {
            float rest = 1f - sitBlend;
            mixer.SetInputWeight(0, (1f - blend) * rest);
            mixer.SetInputWeight(1, blend * rest);
            mixer.SetInputWeight(2, sitBlend);
        }
    }

    Renderer[] mine;

    // الغرض: شكل نينا الجديد يبقى ظاهر دايم (لو شي خبّى الشكل القديم وخبّاها معه بالغلط نرجعها).
    void LateUpdate()
    {
        if (mine == null) mine = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < mine.Length; i++)
            if (mine[i] != null && !mine[i].enabled) mine[i].enabled = true;
    }

    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }

    // الغرض: يُحط موديل نينا داخل شخصية ويخفي شكلها القديم. height = الطول المطلوب (0 = نفس طول الشكل القديم).
    public static Nina3D Attach(Transform owner, ChibiAnim oldLook, float height)
    {
        if (!Available || owner == null) return null;
        if (owner.Find("Nina3D") != null) return owner.Find("Nina3D").GetComponent<Nina3D>();
        if (height <= 0f) height = MeasureHeight(oldLook);
        var go = Instantiate(Prefab, owner);
        go.name = "Nina3D";
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        var n = go.GetComponent<Nina3D>();
        float s = height / Mathf.Max(0.01f, n.nativeHeight);
        go.transform.localScale = Vector3.one * s;
        n.source = oldLook;
        LastHeight = height;
        if (oldLook != null)
            foreach (var r in oldLook.GetComponentsInChildren<Renderer>(true))
                if (!r.transform.IsChildOf(go.transform)) r.enabled = false;
        return n;
    }

    // الغرض: يُقاس طول الشكل القديم عشان الجديد يطلع بنفس الحجم تقريباً.
    static float MeasureHeight(ChibiAnim oldLook)
    {
        if (oldLook == null) return LastHeight;
        bool any = false;
        Bounds b = new Bounds();
        foreach (var r in oldLook.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any || b.size.y < 0.3f) return LastHeight;
        // القبعة القديمة عالية، فنخلي الجديدة أقصر شوي
        return Mathf.Clamp(b.size.y * 0.95f, 0.9f, 1.8f);
    }
}
