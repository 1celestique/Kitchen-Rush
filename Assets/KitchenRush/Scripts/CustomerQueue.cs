using System.Collections.Generic;
using UnityEngine;

// الغرض من الملف: الزباين يجون يمشون واحد واحد لشباك التقديم لما يطلع طلب، ويوقفون بالطابور، ويمشون لما ينخلص طلبهم.

// الغرض: يُدار طابور الزباين حسب الطلبات.
public class CustomerQueue : MonoBehaviour
{
    public Transform[] customers;
    public Vector3 slotStart, slotStep, spawn, exit;
    public float speed = 1.5f;

    class Guest { public Transform t; public Animator an; public ChibiAnim ch; public Order order; public int state; public string idle, playing; }
    readonly List<Guest> guests = new List<Guest>();

    // الغرض: يُجهَّز الزباين برا الشاشة، وكل واحد ياخذ وقفة عشوائية.
    void Start()
    {
        foreach (var t in customers)
        {
            if (t == null) continue;
            var g = new Guest { t = t, an = t.GetComponent<Animator>(), ch = t.GetComponent<ChibiAnim>() };
            var options = new List<string>();
            foreach (var n in new[] { "Idle_0", "Idle_1" })
                if (g.an != null && g.an.HasState(0, Animator.StringToHash(n))) options.Add(n);
            g.idle = options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
            t.position = spawn;
            t.gameObject.SetActive(false);
            guests.Add(g);
        }
    }

    // الغرض: يُتابَع كل زبون: يدخل، يوقف بمكانه بالطابور، ويطلع لما ينتهي طلبه.
    void Update()
    {
        var om = OrderManager.Instance;
        if (om == null) return;

        foreach (var g in guests)
            if (g.order != null && !om.orders.Contains(g.order)) { if (g.order.angry) Angry(g); g.order = null; g.state = 3; }

        foreach (var o in om.orders)
        {
            bool has = false;
            foreach (var g in guests) if (g.order == o) { has = true; break; }
            if (has) continue;
            foreach (var g in guests)
                if (g.state == 0)
                {
                    g.order = o; g.state = 1; g.t.position = spawn; g.t.gameObject.SetActive(true);
                    g.idle = PickIdle(g);
                    break;
                }
        }

        float dt = Time.deltaTime;
        foreach (var g in guests)
        {
            if (g.state == 0) continue;
            Vector3 target = g.state == 3 ? exit : Slot(om.orders.IndexOf(g.order));
            Vector3 d = target - g.t.position; d.y = 0f;
            if (d.magnitude > 0.05f)
            {
                g.t.position += d.normalized * Mathf.Min(d.magnitude, speed * dt);
                g.t.rotation = Quaternion.Slerp(g.t.rotation, Quaternion.LookRotation(d.normalized), 1f - Mathf.Exp(-10f * dt));
                Play(g, "Walk", false);
            }
            else if (g.state == 3)
            {
                g.state = 0; g.t.gameObject.SetActive(false); g.playing = null;
            }
            else
            {
                g.state = 2;
                // وصل للشباك: الحين يطلب (تطلع التذكرة ويبدأ الوقت)
                if (g.order != null && !g.order.arrived) om.Arrive(g.order);
                g.t.rotation = Quaternion.Slerp(g.t.rotation, Quaternion.identity, 1f - Mathf.Exp(-8f * dt));
                if (g.ch != null) g.ch.mode = ChibiAnim.Mode.Idle;
                else if (g.idle != null) Play(g, g.idle, true);
            }
        }
    }

    // الغرض: الزبون زعلان (انعطى طبق غلط): علامة حمرا فوق راسه وهو طالع.
    void Angry(Guest g)
    {
        float h = 1.6f;
        var rs = g.t.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0)
        {
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            h = b.max.y - g.t.position.y + 0.25f;
        }
        var tag = new GameObject("Angry");
        tag.transform.SetParent(g.t, false);
        tag.transform.position = g.t.position + Vector3.up * h;
        var tm = tag.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) { tm.font = font; tag.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
        tm.text = "!!";
        tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.characterSize = 0.09f;
        tm.fontSize = 80;
        tm.color = new Color(1f, 0.25f, 0.2f);
        tag.AddComponent<FaceCamera>();
        Destroy(tag, 2.5f);
    }

    // الغرض: يُختار وقفة عشوائية كل مرة يدخل الزبون.
    string PickIdle(Guest g)
    {
        var options = new List<string>();
        foreach (var n in new[] { "Idle_0", "Idle_1" })
            if (g.an != null && g.an.HasState(0, Animator.StringToHash(n))) options.Add(n);
        return options.Count > 0 ? options[Random.Range(0, options.Count)] : null;
    }

    // الغرض: يُرجَع مكان الزبون بالطابور حسب ترتيب طلبه.
    Vector3 Slot(int i) { return slotStart + slotStep * Mathf.Max(0, i); }

    // الغرض: تُشغَّل الحركة إذا تغيّرت (والوقفة تبدأ من نقطة عشوائية عشان ما يتحركون كلهم سوا).
    void Play(Guest g, string state, bool randomStart)
    {
        if (g.ch != null) { g.ch.mode = state == "Walk" ? ChibiAnim.Mode.Walk : ChibiAnim.Mode.Idle; return; }
        if (g.an == null || g.playing == state) return;
        if (!g.an.HasState(0, Animator.StringToHash(state))) return;
        g.playing = state;
        if (randomStart) g.an.CrossFade(state, 0.25f, 0, Random.value);
        else g.an.CrossFade(state, 0.2f);
    }
}
