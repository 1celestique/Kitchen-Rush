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
