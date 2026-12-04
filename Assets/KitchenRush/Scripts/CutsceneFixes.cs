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

// الغرض: الشخصيات الجالسة (على الكنبة والكرسي والكراسي) كانت غاطسة داخل المقعد.
// كل فريم نشوف وش المقعد اللي تحت حوضها، ونرفع الموديل لين يصير قاعد فوقه بالضبط.
public class SeatLift : MonoBehaviour
{
    class Sitter { public Transform skin; public System.Func<bool> sit; public Transform hips; public float lift; }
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
    }

    void Add(Transform model, System.Func<bool> sit)
    {
        if (sitters.Exists(x => x.skin == model)) return;
        // نينا بالمقدمة: المقدمة نفسها تقعدها على الكنبة بالضبط
        var ic = FindAnyObjectByType<IntroCutscene>();
        if (ic != null && ic.nina != null && model.IsChildOf(ic.nina)) return;
        Transform h = null;
        var an = model.GetComponentInChildren<Animator>();
        if (an != null && an.isHuman) h = an.GetBoneTransform(HumanBodyBones.Hips);
        if (h == null) foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("Hips")) { h = t; break; }
        if (h != null) sitters.Add(new Sitter { skin = model, sit = sit, hips = h });
    }

    void LateUpdate()
    {
        if (Time.time > nextScan) Scan();
        foreach (var st in sitters)
        {
            if (st.skin == null || st.hips == null) continue;
            bool sit = st.sit();
            Vector3 hp = st.hips.position;
            float baseY = hp.y - st.lift;
            float want = 0f;
            if (sit)
            {
                float top = float.NegativeInfinity;
                foreach (var b in seats)
                {
                    if (hp.x < b.min.x - 0.1f || hp.x > b.max.x + 0.1f || hp.z < b.min.z - 0.1f || hp.z > b.max.z + 0.1f) continue;
                    if (b.max.y < baseY - 0.4f || b.max.y > baseY + 0.45f) continue;
                    top = Mathf.Max(top, b.max.y);
                }
                if (!float.IsNegativeInfinity(top)) want = Mathf.Max(0f, top + 0.09f - baseY);
            }
            float nl = Mathf.Lerp(st.lift, want, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (Mathf.Abs(want - st.lift) > 0.2f) nl = want;
            st.skin.position += Vector3.up * (nl - st.lift);
            st.lift = nl;
        }
    }
}
