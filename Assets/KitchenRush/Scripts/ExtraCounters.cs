using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: لو المطبخ فيه أماكن قليلة تحطين فيها الأغراض، نضيف طاولات فاضية جنب الطاولات اللي على الأطراف.
// ننسخ طاولة موجودة (نفس الشكل) ونحطها بمكان فاضي بنفس الصف، عشان ما نسكر طريق المشي.
public class ExtraCounters : MonoBehaviour
{
    const int Want = 4;      // كم طاولة فاضية نبي على الأقل
    const int MaxAdd = 3;    // أكثر شي نضيف

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        if (FindAnyObjectByType<ChefController>() == null) return;   // بس بالمطابخ
        if (LevelData.Online >= 0) return;   // مطابخ الأونلاين مصممة جاهزة (ولازم تكون نفسها عند كل اللاعبات)
        new GameObject("ExtraCounters").AddComponent<ExtraCounters>();
    }

    System.Collections.IEnumerator Start()
    {
        // نستنى فريمين لين المرحلة تخلص ترتيب المطبخ
        yield return null;
        yield return null;
        var plain = new List<Station>();
        var all = FindObjectsByType<Station>(FindObjectsInactive.Exclude);
        if (all.Length == 0) yield break;
        float zMin = float.MaxValue, zMax = float.MinValue;
        foreach (var st in all)
        {
            zMin = Mathf.Min(zMin, st.transform.position.z); zMax = Mathf.Max(zMax, st.transform.position.z);
            if (st.GetType() == typeof(Station) && st.name.StartsWith("Counter")) plain.Add(st);
        }
        OpenPath(all, zMin, zMax);
        if (plain.Count >= Want || plain.Count == 0) yield break;
        int added = 0;
        var template = plain[0];
        // نبدأ من أي شي على الصف اللي قدام أو اللي ورا (مو بس الطاولات الفاضية)
        var frontier = new List<Station>();
        foreach (var st in FindObjectsByType<Station>(FindObjectsInactive.Exclude))
        {
            float z = st.transform.position.z;
            if (Mathf.Abs(z - zMin) < 0.3f || Mathf.Abs(z - zMax) < 0.3f) frontier.Add(st);
        }
        while (added < MaxAdd && frontier.Count > 0)
        {
            var next = new List<Station>();
            foreach (var st in frontier)
            {
                var p = st.transform.position;
                // بس الطاولات اللي على طرف المطبخ (قدام أو ورا)، عشان الجديدة تكون لاصقة بالجدار
                if (Mathf.Abs(p.z - zMin) > 0.3f && Mathf.Abs(p.z - zMax) > 0.3f) continue;
                foreach (float dx in new[] { 1f, -1f })
                {
                    if (added >= MaxAdd) break;
                    var q = p + new Vector3(dx, 0f, 0f);
                    if (!Free(q)) continue;
                    var c = Instantiate(template.gameObject, q, st.transform.rotation, template.transform.parent);
                    c.name = "Counter_Extra";
                    var cs = c.GetComponent<Station>();
                    cs.item = null;
                    foreach (var it in c.GetComponentsInChildren<KitchenItem>(true)) Destroy(it.gameObject);
                    Physics.SyncTransforms();
                    next.Add(cs);
                    added++;
                }
            }
            frontier = next;
        }
        if (added > 0) Debug.Log("Extra counters added: " + added);
    }

    // الغرض: لو الجزيرة اللي بالنص لاصقة بطاولة الأكل وسكرت الطريق (نينا ما تقدر تروح للصف اللي قدام)،
    // ننقل آخر قطعة من الجزيرة للصف اللي قدام عشان ينفتح ممر.
    void OpenPath(Station[] all, float zMin, float zMax)
    {
        var table = GameObject.Find("DiningTable");
        if (table == null) return;
        float zMid = (zMin + zMax) * 0.5f;
        Station end = null;
        foreach (var st in all)
        {
            var p = st.transform.position;
            if (Mathf.Abs(p.z - zMid) > 0.3f) continue;
            if (end == null || p.x > end.transform.position.x) end = st;
        }
        if (end == null) return;
        Vector3 e = end.transform.position;
        // كم المسافة الفاضية يمين آخر قطعة؟
        float gap = 0f;
        for (float x = 0.55f; x < 1.6f; x += 0.1f)
        {
            if (Physics.CheckBox(e + new Vector3(x, 0.5f, 0f), new Vector3(0.04f, 0.35f, 0.45f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) break;
            gap = x - 0.5f;
        }
        if (gap >= 0.8f) return;
        // أقرب مكان فاضي بالصف اللي قدام (من اليمين لليسار حول مكانها)
        Station front = null;
        foreach (var st in all)
            if (Mathf.Abs(st.transform.position.z - zMin) < 0.3f && (front == null || st.transform.position.x > front.transform.position.x)) front = st;
        if (front == null) return;
        Vector3 f = front.transform.position;
        for (int i = 1; i <= 4; i++)
        {
            var q = f + new Vector3(i, 0f, 0f);
            if (!Free(q)) continue;
            end.transform.position = q;
            end.transform.rotation = front.transform.rotation;
            Physics.SyncTransforms();
            Debug.Log("Opened a path: moved " + end.name + " to the front row");
            return;
        }
    }

    // الغرض: هل المكان فاضي وفيه أرضية؟
    static bool Free(Vector3 q)
    {
        foreach (var c in Physics.OverlapBox(q + Vector3.up * 0.5f, new Vector3(0.42f, 0.38f, 0.42f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
        {
            var b = c.bounds.size;
            if (b.x > 4f || b.z > 4f) continue;   // الأرض والجدران الكبيرة
            return false;
        }
        // لازم تحته أرضية (ما نحطها برا المطبخ)
        return Physics.Raycast(q + Vector3.up * 2f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore);
    }
}
