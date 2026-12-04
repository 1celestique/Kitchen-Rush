using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: تصليحات للقصص (المشاهد اللي فيها كلام):
// - مفاتيح العربة كانت طايرة بالهوا: نحطها بيد الجدة (قدام يدها شوي عشان تبان).
// - العائلة الجالسة على الطاولة: رجولهم كانت تطلع من الجهة الثانية للطاولة، فنرجعهم لورا شوي.
public class CutsceneFixes : MonoBehaviour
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
        if (Object.FindAnyObjectByType<SeatLift>() == null) new GameObject("SeatLift").AddComponent<SeatLift>();
        if (GameObject.Find("Truck_Keys") == null && GameObject.Find("DiningTable") == null) return;
        new GameObject("CutsceneFixes").AddComponent<CutsceneFixes>();
    }

    System.Collections.IEnumerator Start()
    {
        // نستنى لين موديل الجدة الـ 3D يطلع ويبدأ يتحرك
        for (int i = 0; i < 4; i++) yield return null;
        PushBackSitters();
        var keys = GameObject.Find("Truck_Keys");
        var granny = GameObject.Find("Grandma_Standing");
        if (keys == null || granny == null) yield break;
        Transform hand = null;
        var an = granny.GetComponentInChildren<Animator>();
        if (an != null && an.isHuman) hand = an.GetBoneTransform(HumanBodyBones.RightHand);
        if (hand == null)
            foreach (var t in granny.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLower();
                if ((n.Contains("righthand") || n.Contains("hand_r") || n.Contains("hand.r") || n.Contains("r_hand")) && !n.Contains("index") && !n.Contains("thumb")) { hand = t; break; }
            }
        if (hand == null) yield break;
        // المفتاح يتعلق بيدها (يتحرك معها)، وأصغر شوي عشان يناسب يدها
        Vector3 ws = keys.transform.lossyScale;
        keys.transform.SetParent(hand, true);
        keys.transform.localPosition = Vector3.zero;
        keys.transform.position = hand.position + granny.transform.forward * 0.1f + Vector3.down * 0.02f;
        keys.transform.rotation = Quaternion.LookRotation(granny.transform.forward, Vector3.up);
        float ps = Mathf.Max(0.0001f, hand.lossyScale.y);
        keys.transform.localScale = ws / ps;
        Debug.Log("Keys moved to Grandma's hand: " + hand.name);
    }

    // الغرض: اللي جالسين على طاولة الأكل نبعدهم عنها شوي.
    static void PushBackSitters()
    {
        var table = GameObject.Find("DiningTable");
        if (table == null) return;
        Vector3 c = table.transform.position;
        foreach (var a in FindObjectsByType<ChibiAnim>(FindObjectsInactive.Include))
        {
            if (a.mode != ChibiAnim.Mode.Sit || !a.name.StartsWith("Family_")) continue;
            Vector3 d = a.transform.position - c; d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) continue;
            a.transform.position += d.normalized * 0.14f;
        }
    }
}

// الغرض: الشخصيات الجالسة (على الكنبة والكرسي والكراسي) كانت غاطسة داخل المقعد أو جلستها غلط.
// حركات الجلوس اللي عندنا بعضها قعدة أرض أو ركوع، فنعدل الجلسة بالكود (بدون ملفات من برا):
// الفخذ قدام على المقعد، والساق نازلة لتحت، والركبة على طرف المقعد، والحوض فوق المخدة بالضبط.
public class SeatLift : MonoBehaviour
{
    class Leg { public Transform up, low, foot, toe; }
    class Sitter
    {
        public Transform skin; public System.Func<bool> sit; public Transform hips;
        public Leg l, r; public Vector3 off; public float pose;
    }
    readonly System.Collections.Generic.List<Sitter> sitters = new System.Collections.Generic.List<Sitter>();
    readonly System.Collections.Generic.List<Bounds> seats = new System.Collections.Generic.List<Bounds>();
    float nextScan;

    static bool SeatName(Transform t)
    {
        for (int i = 0; t != null && i < 4; i++, t = t.parent)
        {
            string n = t.name.ToLower();
            if (n.Contains("seat") || n.Contains("cushion") || n.Contains("chair") || n.Contains("sofa") || n.Contains("couch") || n.Contains("stool") || n.Contains("bench")) return true;
        }
        return false;
    }

    void Scan()
    {
        nextScan = Time.time + 2f;
        seats.Clear();
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || r.GetComponentInParent<Skin3D>() != null || r.GetComponentInParent<Nina3D>() != null || r.GetComponentInParent<ChibiAnim>() != null) continue;
            if (!SeatName(r.transform)) continue;
            var b = r.bounds;
            // المقعد نفسه: قطعة مسطحة (مو الظهر ولا الرجول)
            if (b.size.y > 0.26f || b.size.x < 0.22f || b.size.z < 0.22f) continue;
            seats.Add(b);
        }
        foreach (var sk in FindObjectsByType<Skin3D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var k = sk;
            Add(sk.transform, () => k.forceSit || (k.source != null && k.source.mode == ChibiAnim.Mode.Sit));
        }
        foreach (var n3 in FindObjectsByType<Nina3D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var k = n3;
            Add(n3.transform, () => k.source != null && k.source.mode == ChibiAnim.Mode.Sit);
        }
        sitters.RemoveAll(x => x.skin == null);
        intro = FindAnyObjectByType<IntroCutscene>();
    }
    IntroCutscene intro;

    static Transform Bone(Animator an, Transform root, HumanBodyBones hb, string suffix)
    {
        if (an != null && an.isHuman) { var b = an.GetBoneTransform(hb); if (b != null) return b; }
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith(suffix)) return t;
        return null;
    }

    void Add(Transform model, System.Func<bool> sit)
    {
        if (sitters.Exists(x => x.skin == model)) return;
        var an = model.GetComponentInChildren<Animator>();
        var h = Bone(an, model, HumanBodyBones.Hips, "Hips");
        if (h == null) return;
        var st = new Sitter { skin = model, sit = sit, hips = h };
        st.l = new Leg { up = Bone(an, model, HumanBodyBones.LeftUpperLeg, "LeftUpLeg"), low = Bone(an, model, HumanBodyBones.LeftLowerLeg, "LeftLeg"), foot = Bone(an, model, HumanBodyBones.LeftFoot, "LeftFoot"), toe = Bone(an, model, HumanBodyBones.LeftToes, "LeftToeBase") };
        st.r = new Leg { up = Bone(an, model, HumanBodyBones.RightUpperLeg, "RightUpLeg"), low = Bone(an, model, HumanBodyBones.RightLowerLeg, "RightLeg"), foot = Bone(an, model, HumanBodyBones.RightFoot, "RightFoot"), toe = Bone(an, model, HumanBodyBones.RightToes, "RightToeBase") };
        if (st.l.up == null || st.l.low == null || st.l.foot == null || st.r.up == null || st.r.low == null || st.r.foot == null) st.l = st.r = null;
        sitters.Add(st);
    }

    // الغرض: نلف العظمة لين اللي بعدها يصير باتجاه معين (مع نسبة مزج).
    static void Aim(Transform bone, Vector3 childPos, Vector3 dir, float w)
    {
        Vector3 cur = childPos - bone.position;
        if (cur.sqrMagnitude < 1e-6f || w <= 0f) return;
        var q = Quaternion.FromToRotation(cur, dir);
        bone.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * bone.rotation;
    }

    static void PoseLeg(Leg g, Vector3 f, Vector3 side, float w)
    {
        Aim(g.up, g.low.position, (f - Vector3.up * 0.12f + side * 0.1f).normalized, w);
        Aim(g.low, g.foot.position, (Vector3.down + f * 0.12f).normalized, w);
        if (g.toe != null) Aim(g.foot, g.toe.position, (f - Vector3.up * 0.15f).normalized, w);
    }

    void LateUpdate()
    {
        if (Time.time > nextScan) Scan();
        float k = 1f - Mathf.Exp(-10f * Time.deltaTime);
        foreach (var st in sitters)
        {
            if (st.skin == null || st.hips == null) continue;
            bool sit = st.sit();
            Vector3 f = st.skin.forward; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            f.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, f);
            // مكان الحوض بدون تعديلنا
            Vector3 hp = st.hips.position - st.off;
            Bounds seat = default; bool found = false; float top = float.NegativeInfinity;
            if (sit)
                foreach (var b in seats)
                {
                    if (hp.x < b.min.x - 0.25f || hp.x > b.max.x + 0.25f || hp.z < b.min.z - 0.25f || hp.z > b.max.z + 0.25f) continue;
                    if (b.max.y < hp.y - 0.5f || b.max.y > hp.y + 0.5f) continue;
                    if (b.max.y > top) { top = b.max.y; seat = b; found = true; }
                }
            st.pose = Mathf.MoveTowards(st.pose, found ? 1f : 0f, Time.deltaTime * 4f);
            Vector3 want = Vector3.zero;
            if (st.pose > 0f && st.l != null)
            {
                PoseLeg(st.l, f, -right, st.pose);
                PoseLeg(st.r, f, right, st.pose);
            }
            if (found)
            {
                if (st.l != null)
                {
                    float thigh = (Vector3.Distance(st.l.up.position, st.l.low.position) + Vector3.Distance(st.r.up.position, st.r.low.position)) * 0.5f;
                    Vector3 legTop = (st.l.up.position + st.r.up.position) * 0.5f - st.off;
                    Vector3 knee = (st.l.low.position + st.r.low.position) * 0.5f - st.off;
                    // الفخذ (مو العظمة، اللحم) يكون فوق المخدة
                    float dy = top + thigh * 0.28f - legTop.y;
                    // الركبة على طرف المقعد من قدام
                    float front = Mathf.Abs(f.x) * seat.extents.x + Mathf.Abs(f.z) * seat.extents.z;
                    float kneeAlong = Vector3.Dot(knee - seat.center, f);
                    float dz = Mathf.Clamp(front + 0.03f - kneeAlong, -0.4f, 0.4f);
                    // ونخلي الحوض داخل المقعد (مو قدامه)
                    float hipAlong = Vector3.Dot(hp - seat.center, f) + dz;
                    if (hipAlong > front - 0.05f) dz -= hipAlong - (front - 0.05f);
                    want = Vector3.up * Mathf.Clamp(dy, -0.2f, 0.6f) + f * dz;
                }
                else want = Vector3.up * Mathf.Max(0f, top + 0.09f - hp.y);
            }
            Vector3 no = Vector3.Lerp(st.off, want, k);
            if ((want - st.off).magnitude > 0.25f) no = want;
            st.skin.position += no - st.off;
            st.off = no;
            // دفتر نينا بالمقدمة: يكون على ركبها (فوق الفخذين)
            if (found && st.l != null && intro != null && intro.nina != null && intro.sketch != null && st.skin.IsChildOf(intro.nina))
            {
                Vector3 lap = (st.l.up.position + st.l.low.position + st.r.up.position + st.r.low.position) * 0.25f;
                float th = Vector3.Distance(st.l.up.position, st.l.low.position);
                intro.sketch.position = lap + Vector3.up * (th * 0.45f) + f * (th * 0.25f);
            }
        }
    }
}
