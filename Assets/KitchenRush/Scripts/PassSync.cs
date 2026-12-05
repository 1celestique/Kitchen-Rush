using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: أونلاين: كل الطاولات والمحطات مشتركة (طاولات التمرير، الطاولات العادية، التقطيع، الشواية...).
// اللي تحطه وحدة يطلع عند الثانية، ولما تاخذه يختفي عند الكل. عشان تشوفين صاحبتك وش تسوي بمطبخها.
// (اللي يرسل التغيير هي اللاعبة اللي واقفة جنب المحطة، عشان ما يتلخبط إذا الشواية طبخت عند الاثنين)

// الغرض: يزامن الأغراض اللي على طاولات التمرير بين اللاعبات.
public class PassSync : MonoBehaviour
{
    static PassSync instance;
    readonly List<Station> counters = new List<Station>();
    readonly List<string> last = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
    }

    static void OnLoaded(Scene s, LoadSceneMode m)
    {
        if (LevelData.Online < 0 || FindAnyObjectByType<OrderManager>() == null) return;
        if (instance != null) return;
        new GameObject("PassSync").AddComponent<PassSync>();
    }

    void Awake() { instance = this; }
    void OnDestroy() { if (instance == this) instance = null; }

    void Start()
    {
        foreach (var st in FindObjectsByType<Station>(FindObjectsInactive.Exclude))
        {
            // الصناديق والصحون والزبالة وشباك التسليم والوعاء لهم منطق خاص (نقاط، تكرار)، ما نزامنهم
            if (st is Crate || st is PlateStack || st is Trash || st is ServeWindow || st is MixingBowl) continue;
            counters.Add(st);
        }
        // نفس الترتيب عند كل الأجهزة (حسب المكان)
        counters.Sort((a, b) =>
        {
            int c = Mathf.RoundToInt(a.transform.position.x * 10f).CompareTo(Mathf.RoundToInt(b.transform.position.x * 10f));
            return c != 0 ? c : Mathf.RoundToInt(a.transform.position.z * 10f).CompareTo(Mathf.RoundToInt(b.transform.position.z * 10f));
        });
        foreach (var st in counters) last.Add(Encode(st.item));
    }

    void Update()
    {
        if (!NetPlayer.TeamActive) return;
        // للتجربة بالمحرر بس: F12 يحط صحن سلطة على أول طاولة تمرير، أو يشيله لو موجود
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (Application.isEditor && kb != null && kb.f12Key.wasPressedThisFrame && counters.Count > 0 && counters[0] != null)
        {
            var st = counters[0];
            if (st.item == null) { var it = Decode("p" + (int)Ingredient.Lettuce + ".1+" + (int)Ingredient.Tomato + ".1"); if (it != null) st.Put(it); }
            else { var old = st.item; st.item = null; Destroy(old.gameObject); }
        }
        for (int i = 0; i < counters.Count; i++)
        {
            var st = counters[i];
            if (st == null) continue;
            string s = Encode(st.item);
            if (s == last[i]) continue;
            last[i] = s;
            // نرسل بس لو أنا اللي جنبها (يعني أنا اللي غيرتها). طاولات التمرير دايم
            if (st.name.StartsWith("Counter_Pass") || Near(st)) NetPlayer.SendPass(i, s);
        }
    }

    ChefController me;
    bool Near(Station st)
    {
        if (me == null) me = FindAnyObjectByType<ChefController>();
        if (me == null) return false;
        var d = me.transform.position - st.transform.position; d.y = 0f;
        return d.magnitude < 2.4f;
    }

    // الغرض: وصلنا تغيير من لاعبة ثانية على طاولة تمرير.
    public static void Apply(int i, string s)
    {
        if (instance == null) return;
        instance.ApplyHere(i, s);
    }

    void ApplyHere(int i, string s)
    {
        if (i < 0 || i >= counters.Count || counters[i] == null) return;
        var st = counters[i];
        if (Encode(st.item) == s) { last[i] = s; return; }
        if (st.item != null)
        {
            var old = st.item;
            st.item = null;
            Destroy(old.gameObject);
        }
        if (!string.IsNullOrEmpty(s))
        {
            var it = Decode(s);
            if (it != null) st.Put(it);
        }
        last[i] = Encode(st.item);
        if (st.name.StartsWith("Counter_Pass")) KitchenAudio.Play("drop", 0.5f);
    }

    // ===== تحويل الغرض لنص قصير وبالعكس =====

    public static string Encode(KitchenItem it)
    {
        if (it == null) return "";
        var p = it as Plate;
        if (p != null)
        {
            var sb = new System.Text.StringBuilder("p");
            for (int k = 0; k < p.contents.Count; k++)
            {
                if (p.contents[k] == null) continue;
                if (sb.Length > 1) sb.Append('+');
                sb.Append(One(p.contents[k]));
            }
            return sb.ToString();
        }
        return "i" + One(it);
    }

    static string One(KitchenItem it)
    {
        int f = (it.chopped ? 1 : 0) | (it.cooked ? 2 : 0) | (it.burnt ? 4 : 0) | (it.milk ? 8 : 0) | (it.water ? 16 : 0);
        return (int)it.ingredient + "." + f;
    }

    public static KitchenItem Decode(string s)
    {
        if (s.StartsWith("i")) return Make(s.Substring(1));
        if (!s.StartsWith("p")) return null;
        var stack = FindAnyObjectByType<PlateStack>();
        if (stack == null) return null;
        var plate = stack.MakePlate();
        foreach (var part in s.Substring(1).Split(new[] { '+' }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            var it = Make(part);
            if (it == null) continue;
            string why;
            if (!plate.TryAdd(it, out why)) Destroy(it.gameObject);
        }
        return plate;
    }

    // الغرض: يصنع المكون بنفس حالته (مقطع، مطبوخ، محروق، فيه حليب...).
    static KitchenItem Make(string code)
    {
        var f = code.Split('.');
        int ing, flags;
        if (f.Length < 2 || !int.TryParse(f[0], out ing) || !int.TryParse(f[1], out flags)) return null;
        var ingredient = (Ingredient)ing;
        Crate src = null;
        foreach (var c in FindObjectsByType<Crate>(FindObjectsInactive.Exclude)) if (c.ingredient == ingredient) { src = c; break; }
        var it = src != null ? ItemFactory.Create(ingredient, src.itemMaterial, src.itemPrefab, src.processedPrefab) : ItemFactory.Create(ingredient, null);
        if ((flags & 1) != 0) it.SetChopped();
        if ((flags & 2) != 0)
        {
            it.cooked = true;
            if (ingredient == Ingredient.Potato) it.Tint(new Color(1.05f, 0.8f, 0.35f));
            else if (!it.SwapModel(it.processedPrefab, 0.34f)) it.Tint(new Color(0.55f, 0.36f, 0.24f));
        }
        if ((flags & 4) != 0) { it.burnt = true; it.Tint(new Color(0.12f, 0.1f, 0.09f)); }
        if ((flags & 16) != 0) it.water = true;
        if ((flags & 8) != 0) it.AddMilk();
        return it;
    }
}
