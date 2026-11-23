using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// الغرض من الملف: تُعرَض اللعبة تلقائياً لتصوير الفيديو (F9 للتشغيل، F10 للإيقاف).

// الغرض: يُمثَّل العرض التلقائي.
public class DemoDirector : MonoBehaviour
{
    public static DemoDirector I;
    public float level2Seconds = 70f;

    ChefController chef;
    bool shownWrong;

    // الغرض: يُبدأ العرض.
    public static void Begin()
    {
        if (I != null) return;
        var g = new GameObject("DemoDirector");
        DontDestroyOnLoad(g);
        I = g.AddComponent<DemoDirector>();
    }

    bool levelOnly;

    // الغرض: تجربة سريعة داخل المرحلة: الطبّاخة تطبخ لحالها (F9 داخل المرحلة، بالمحرر بس).
    public static void BeginLevel()
    {
        if (I != null) return;
        var g = new GameObject("DemoDirector");
        I = g.AddComponent<DemoDirector>();
        I.levelOnly = true;
    }

    // الغرض: يُشغَّل تسلسل العرض.
    void Start() { StartCoroutine(levelOnly ? AutoCook() : Run()); }

    // الغرض: تطبخ الطبّاخة الطلبات لحالها لين تخلص المرحلة.
    IEnumerator AutoCook()
    {
        var om = OrderManager.Instance;
        chef = FindAnyObjectByType<ChefController>();
        if (om == null || chef == null) { Stop(); yield break; }
        shownWrong = true;
        ChefController.BotMode = true;
        while (!om.ended)
        {
            if (om.orders.Count == 0) { yield return null; continue; }
            // يختار الطلب اللي باقي له أطول وقت (عشان يلحق يخلصه)
            Order o = om.orders[0];
            foreach (var x in om.orders) if (x.timeLeft > o.timeLeft) o = x;
            cookDone = false;
            var co = StartCoroutine(CookThen(o.recipe));
            while (!cookDone && !om.ended)
            {
                // إذا الطلب راح (خلص وقته) يوقف ولا يكمل طبخ غلط
                if (!om.orders.Contains(o)) { StopCoroutine(co); break; }
                yield return null;
            }
            chef.botInput = Vector3.zero;
            chef.botWork = false;
            if (!om.ended) yield return Cleanup();
        }
        Stop();
    }

    bool cookDone;
    IEnumerator CookThen(Recipe r) { yield return Cook(r); cookDone = true; }

    // الغرض: ينظّف المطبخ بعد كل طلب: يرمي اللي باليد، ويفضّي الصحن اللي على الكومة، ويشيل المحروق والبقايا.
    IEnumerator Cleanup()
    {
        var trash = Find<Trash>();
        var stack = Find<PlateStack>();
        if (chef.held != null && trash != null)
        {
            yield return Use(trash);
            if (chef.held is Plate && stack != null && stack.item == null) yield return Use(stack);
        }
        if (stack != null && stack.item is Plate && trash != null)
        {
            yield return Use(stack);
            yield return Use(trash);
            if (chef.held is Plate) yield return Use(stack);
        }
        foreach (var g in FindObjectsByType<Grill>(FindObjectsSortMode.None))
            if (g.item != null && g.item.burnt && trash != null) { yield return Use(g); yield return Use(trash); }
        foreach (var b in FindObjectsByType<ChopStation>(FindObjectsSortMode.None))
            if (b.GetType() == typeof(ChopStation) && b.item != null && trash != null) { yield return Use(b); yield return Use(trash); }
    }

    // الغرض: يُوقَف العرض بزر F10.
    void Update()
    {
        var k = Keyboard.current;
        if (k != null && k.f10Key.wasPressedThisFrame) Stop();
    }

    // الغرض: لو انقفل المشهد والبوت شغال (مثلاً بعد الكيكة)، يرجع التحكم للاعب.
    void OnDestroy()
    {
        ChefController.BotMode = false;
        if (I == this) I = null;
    }

    // الغرض: يُوقَف العرض ويُعاد التحكم للاعب.
    void Stop()
    {
        ChefController.BotMode = false;
        I = null;
        Destroy(gameObject);
    }

    // الغرض: يُضغَط زر بشكل آلي.
    IEnumerator Press(Key key)
    {
        var kb = Keyboard.current;
        if (kb == null) yield break;
        InputSystem.QueueStateEvent(kb, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return null;
    }

    // الغرض: يُنتظَر وقت محدد.
    static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

    // الغرض: يُضغَط زر في الواجهة باسمه.
    static bool ClickUI(string label)
    {
        foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null && t.text == label && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); return true; }
        }
        return false;
    }

    // الغرض: يُشغَّل العرض كاملاً.
    IEnumerator Run()
    {
        yield return Wait(1.5f);
        yield return Press(Key.Space);
        yield return Wait(2.5f);
        var mm = FindAnyObjectByType<MainMenu>();
        if (mm != null)
        {
            for (int i = 0; i < 3; i++) { yield return Press(Key.RightArrow); yield return Wait(0.9f); }
            yield return Press(Key.LeftArrow); yield return Wait(0.9f);
            yield return Press(Key.LeftArrow); yield return Wait(0.9f);
            yield return Press(Key.LeftArrow); yield return Wait(1.2f);

            mm.SendMessage("ShowHowTo"); yield return Wait(5f);
            mm.SendMessage("CloseModal"); yield return Wait(1f);

            mm.SendMessage("ShowSettings"); yield return Wait(1.5f);
            for (int i = 0; i < 3; i++) { ClickUI("-"); yield return Wait(0.4f); }
            for (int i = 0; i < 3; i++) { ClickUI("+"); yield return Wait(0.4f); }
            yield return Wait(1.5f);
            mm.SendMessage("CloseModal"); yield return Wait(1f);

            mm.SendMessage("ShowCredits"); yield return Wait(5f);
            mm.SendMessage("CloseModal"); yield return Wait(1.2f);
            mm.SendMessage("PlayStory");
        }

        yield return Wait(1.5f);
        float storyT = 0f;
        while (FindAnyObjectByType<IntroCutscene>() != null && storyT < 90f)
        {
            yield return Wait(2.6f);
            storyT += 2.6f;
            yield return Press(Key.Enter);
        }

        yield return PlayLevel(false);

        yield return PlayLevel(true);

        yield return Wait(4f);
        Stop();
    }

    // الغرض: تُلعَب المرحلة آلياً.
    IEnumerator PlayLevel(bool timed)
    {
        float t = 0f;
        while (OrderManager.Instance == null && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
        var om = OrderManager.Instance;
        if (om == null) yield break;
        chef = FindAnyObjectByType<ChefController>();

        yield return Wait(3f);
        yield return Press(Key.Enter);
        yield return Wait(2f);

        if (!timed)
        {
            KitchenHUD.ToggleBook(om); yield return Wait(3.5f);
            KitchenHUD.ToggleBook(om); yield return Wait(1f);
            KitchenHUD.TogglePause(om); yield return Wait(3.5f);
            KitchenHUD.TogglePause(om); yield return Wait(1f);
        }

        ChefController.BotMode = true;
        float start = Time.time;
        while (!om.ended && !(timed && Time.time - start > level2Seconds))
        {
            if (om.orders.Count > 0) yield return Cook(om.orders[0].recipe);
            else yield return null;
        }
        chef.botInput = Vector3.zero;
        chef.botWork = false;

        if (timed)
        {
            KitchenHUD.TogglePause(om); yield return Wait(3f);
            KitchenHUD.TogglePause(om);
            ChefController.BotMode = false;
            om.GoToMenu();
            yield return Wait(3f);
        }
        else
        {
            yield return Wait(6f);
            ChefController.BotMode = false;
            om.Next();
            yield return Wait(1f);
        }
    }

    T Find<T>() where T : Object { return FindAnyObjectByType<T>(); }

    // الغرض: يُوجَد مصدر المكوّن.
    Crate CrateFor(Ingredient ing)
    {
        foreach (var c in FindObjectsByType<Crate>(FindObjectsSortMode.None)) if (c.ingredient == ing) return c;
        return null;
    }

    T FreeOf<T>() where T : Station
    {
        T best = null;
        foreach (var s in FindObjectsByType<T>(FindObjectsSortMode.None))
        {
            if (s.GetType() != typeof(T)) continue;
            if (s.item == null) return s;
            if (best == null) best = s;
        }
        return best;
    }

    // الغرض: يُوجَد مكان التسليم.
    ServeWindow ServeSpot()
    {
        return FindAnyObjectByType<ServeWindow>();
    }

    // الغرض: تُطبَخ الوصفة خطوة بخطوة.
    IEnumerator Cook(Recipe r)
    {
        if (chef.held != null) yield return Use(Find<Trash>());
        string n = r.name;
        if (n == "COFFEE" || n == "MATCHA LATTE")
        {
            var ing = n == "COFFEE" ? Ingredient.Coffee : Ingredient.Matcha;
            yield return Use(CrateFor(ing));
            if (!shownWrong)
            {
                shownWrong = true;
                yield return Use(FreeOf<ChopStation>());
                yield return Wait(1.2f);
            }
            if (n == "MATCHA LATTE" && Find<KettleStation>() != null)
            {
                var kettle = Find<KettleStation>();
                yield return Use(kettle);
                yield return WorkUntil(kettle, () => kettle.item != null && kettle.item.water);
                yield return Use(kettle);
                var whisk = Find<WhiskStation>();
                yield return Use(whisk);
                yield return WorkUntil(whisk, () => whisk.item != null && whisk.item.chopped);
                yield return Use(whisk);
            }
            else
            {
                var brew = Find<BrewStation>();
                yield return Use(brew);
                yield return WorkUntil(brew, () => brew.item != null && brew.item.chopped);
                yield return Use(brew);
            }
            if (n == "MATCHA LATTE") yield return Use(CrateFor(Ingredient.Milk));
            yield return Use(ServeSpot());
        }
        else if (n == "BIRTHDAY CAKE")
        {
            var bowl = Find<MixingBowl>();
            foreach (var ing in new[] { Ingredient.Flour, Ingredient.Egg, Ingredient.Milk })
            {
                yield return Use(CrateFor(ing));
                yield return Use(bowl);
            }
            yield return WorkUntil(bowl, () => bowl.item != null);
            yield return Use(bowl);
            var oven = Find<Oven>();
            yield return Use(oven);
            float w = 0f;
            while (oven.item != null && !oven.item.cooked && w < 14f) { w += Time.deltaTime; yield return null; }
            yield return Use(oven);
            var stack = Find<PlateStack>();
            yield return Use(stack);
            yield return Use(CrateFor(Ingredient.Strawberry));
            var board = FreeOf<ChopStation>();
            yield return Use(board);
            yield return WorkUntil(board, () => board.item != null && board.item.chopped);
            yield return Use(board);
            yield return Use(stack);
            yield return Use(stack);
            yield return Use(ServeSpot());
        }
        else if (n == "CORNFLAKES")
        {
            yield return Use(CrateFor(Ingredient.Cereal));
            yield return Use(CrateFor(Ingredient.Milk));
            yield return Use(ServeSpot());
        }
        else
        {
            var stack = Find<PlateStack>();
            foreach (var part in r.parts)
            {
                var crate = CrateFor(part);
                if (crate == null) continue;
                yield return Use(crate);
                var it = chef.held;
                if (it == null) continue;
                if (it.Choppable)
                {
                    var board = FreeOf<ChopStation>();
                    yield return Use(board);
                    yield return WorkUntil(board, () => board.item != null && board.item.chopped);
                    yield return Use(board);
                    if (part == Ingredient.Potato)
                    {
                        var f = FreeOf<Fryer>();
                        yield return Use(f);
                        float fw = 0f;
                        while (f != null && f.item != null && !f.item.cooked && fw < 12f) { fw += Time.deltaTime; yield return null; }
                        yield return Use(f);
                    }
                }
                else if (part == Ingredient.Meat)
                {
                    var g = FreeOf<Grill>();
                    yield return Use(g);
                    float w = 0f;
                    while (g.item != null && !g.item.cooked && w < 12f) { w += Time.deltaTime; yield return null; }
                    yield return Use(g);
                }
                yield return Use(stack);
            }
            yield return Use(stack);
            yield return Use(ServeSpot());
        }
        yield return Wait(0.3f);
    }

    // الغرض: يُستمَر العمل على المحطة حتى الانتهاء.
    IEnumerator WorkUntil(Station s, System.Func<bool> done)
    {
        float t = 0f;
        chef.botWork = true;
        while (!done() && t < 8f) { t += Time.deltaTime; yield return null; }
        chef.botWork = false;
        yield return Wait(0.2f);
    }

    // الغرض: يُذهَب للمحطة ويُضغَط E.
    IEnumerator Use(Station s)
    {
        if (s == null || chef == null) yield break;
        Vector3 dir;
        Vector3 target = Approach(s, out dir);
        yield return MoveTo(target);
        chef.transform.rotation = Quaternion.LookRotation(-dir);
        yield return Wait(0.15f);
        chef.botInteract = true;
        yield return null;
        yield return null;
        yield return Wait(0.35f);
    }

    // الغرض: يُحسَب مكان الوقوف أمام المحطة.
    Vector3 Approach(Station s, out Vector3 dir)
    {
        var col = s.GetComponent<Collider>();
        Bounds b = col != null ? col.bounds : new Bounds(s.transform.position, Vector3.one);
        Vector3 c = b.center; c.y = 0f;
        var cands = new System.Collections.Generic.List<Vector3>();
        if (Mathf.Abs(c.z) >= 1.5f && Mathf.Abs(c.x) <= 4.6f) cands.Add(new Vector3(0f, 0f, -Mathf.Sign(c.z)));
        cands.Add(new Vector3(-c.x, 0f, -c.z).normalized);
        cands.Add(Vector3.back); cands.Add(Vector3.forward); cands.Add(Vector3.left); cands.Add(Vector3.right);
        Vector3 first = Vector3.zero; dir = cands[0];
        for (int i = 0; i < cands.Count; i++)
        {
            var d = cands[i];
            float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
            Vector3 p = c + d * (ext + 0.5f);
            p.y = chef.transform.position.y;
            if (i == 0) first = p;
            if (!Blocked(p)) { dir = d; return p; }
        }
        return first;
    }

    // الغرض: يُتأكَّد إن المكان فاضي (مو داخل طاولة).
    bool Blocked(Vector3 p)
    {
        foreach (var h in Physics.OverlapSphere(new Vector3(p.x, 0.5f, p.z), 0.28f))
            if (!h.isTrigger && !h.transform.IsChildOf(chef.transform)) return true;
        return false;
    }

    // الغرض: تُحرَّك الطبّاخة لمكان معيّن.
    IEnumerator MoveTo(Vector3 target)
    {
        float t = 0f, stuck = 0f;
        Vector3 last = chef.transform.position;
        while (true)
        {
            Vector3 d = target - chef.transform.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist < 0.07f) break;
            chef.botInput = d.normalized * Mathf.Clamp(dist * 2.2f, 0.3f, 1f);
            yield return null;
            t += Time.deltaTime;
            if ((chef.transform.position - last).sqrMagnitude < 0.0001f) stuck += Time.deltaTime; else stuck = 0f;
            last = chef.transform.position;
            if (stuck > 0.8f || t > 7f)
            {
                var cc = chef.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                chef.transform.position = new Vector3(target.x, chef.transform.position.y, target.z);
                if (cc != null) cc.enabled = true;
                break;
            }
        }
        chef.botInput = Vector3.zero;
        yield return Wait(0.12f);
    }
}
