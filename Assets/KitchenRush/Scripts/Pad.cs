using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// الغرض من الملف: يد التحكم (بلايستيشن أو اكس بوكس).
// ✕ تشيل وتحط، ▢ تقطع، ◯ أو R1 اندفاع، △ كتاب الوصفات، Options إيقاف.
// بالقوائم: العصا تتنقل بين الأزرار، ✕ تختار، ◯ ترجع.
public static class Pad
{
    // الغرض: هل آخر شي استخدمته اللاعبة كان اليد؟ (عشان التلميحات تكتب أزرار اليد)
    public static bool Active;
    static int seen = -1;

    static Gamepad G { get { return Gamepad.current; } }

    // الغرض: نشوف كل فريم وش آخر جهاز انلمس.
    static void Track()
    {
        if (seen == Time.frameCount) return;
        seen = Time.frameCount;
        var g = G;
        if (g != null)
        {
            bool used = g.leftStick.ReadValue().magnitude > 0.4f || g.dpad.ReadValue().sqrMagnitude > 0.1f;
            foreach (var c in g.allControls)
            {
                var b = c as UnityEngine.InputSystem.Controls.ButtonControl;
                if (b != null && b.wasPressedThisFrame) { used = true; break; }
            }
            if (used) Active = true;
        }
        var k = Keyboard.current;
        var m = Mouse.current;
        if ((k != null && k.anyKey.wasPressedThisFrame) || (m != null && (m.leftButton.wasPressedThisFrame || m.delta.ReadValue().sqrMagnitude > 25f))) Active = false;
    }

    // الغرض: اتجاه المشي من العصا اليسار أو الأسهم.
    public static Vector2 Move
    {
        get
        {
            Track();
            var g = G;
            if (g == null) return Vector2.zero;
            Vector2 v = g.leftStick.ReadValue();
            if (v.magnitude < 0.2f) v = Vector2.zero;
            v += g.dpad.ReadValue();
            return Vector2.ClampMagnitude(v, 1f);
        }
    }

    static bool Down(System.Func<Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> pick)
    {
        Track();
        var g = G;
        return g != null && pick(g).wasPressedThisFrame;
    }

    public static bool Grab { get { return Down(g => g.buttonSouth); } }       // ✕
    public static bool Confirm { get { return Down(g => g.buttonSouth); } }    // ✕
    public static bool Back { get { return Down(g => g.buttonEast); } }        // ◯
    public static bool Dash { get { return Down(g => g.buttonEast) || Down(g => g.rightShoulder); } } // ◯ أو R1
    public static bool Book { get { return Down(g => g.buttonNorth); } }       // △
    public static bool Retry { get { return Down(g => g.buttonWest); } }       // ▢
    public static bool Pause { get { return Down(g => g.startButton); } }      // Options

    // الغرض: ▢ مضغوط (للتقطيع والشغل).
    public static bool Work { get { Track(); var g = G; return g != null && g.buttonWest.isPressed; } }

    // الغرض: يغيّر أسماء أزرار الكيبورد في التلميحات لأزرار اليد.
    public static string Words(string s)
    {
        if (string.IsNullOrEmpty(s) || !Active) return s;
        return s.Replace("Hold [Space]", "Hold [SQUARE]").Replace("[Space]", "[SQUARE]").Replace("[E]", "[X]")
                .Replace("Press [Enter] to", "Press [X] to").Replace("[Enter]", "[X]").Replace("[Shift]", "[CIRCLE]")
                .Replace("Press [H] to close", "Press [TRIANGLE] to close").Replace("[H]", "[TRIANGLE]");
    }

    // ===== التنقل بالقوائم =====
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Object.FindAnyObjectByType<PadUI>() != null) return;
        var g = new GameObject("Pad UI");
        Object.DontDestroyOnLoad(g);
        g.AddComponent<PadUI>();
    }
}

// الغرض: لما تمسكين اليد وما فيه زر مختار، نختار أكبر زر بالشاشة (مثل PLAY) عشان تقدرين تتنقلين بالعصا.
public class PadUI : MonoBehaviour
{
    string lastPad = "";

    void Update()
    {
        // نكتب بالكونسول اسم اليد أول ما تنوصل (عشان نتأكد إن Unity شافها)
        var gp = UnityEngine.InputSystem.Gamepad.current;
        string nm = gp != null ? gp.displayName : "";
        if (nm != lastPad) { lastPad = nm; Debug.Log(nm != "" ? "Controller connected: " + nm : "No controller"); }
        Vector2 mv = Pad.Move;
        if (!Pad.Active) return;
        var es = EventSystem.current;
        if (es == null) return;
        var cur = es.currentSelectedGameObject;
        // وقت اللعب (الطبخ) ما نختار أي زر، عشان ✕ تشيل الأغراض بس وما تضغط زر بالغلط
        if (!UiTime())
        {
            if (cur != null) es.SetSelectedGameObject(null);
            return;
        }
        if (cur != null && cur.activeInHierarchy)
        {
            var sel = cur.GetComponent<Selectable>();
            if (sel != null && sel.IsInteractable()) return;
        }
        Selectable best = null; float bestA = 0f;
        foreach (var s in Selectable.allSelectablesArray)
        {
            if (s == null || !s.IsInteractable() || !s.gameObject.activeInHierarchy) continue;
            var rt = s.transform as RectTransform;
            if (rt == null) continue;
            float a = rt.rect.width * rt.rect.height;
            // الأزرار اللي داخل نافذة مفتوحة أهم
            if (InModal(s.transform)) a *= 100f;
            // لو نفس الحجم (مثل RETRY و NEXT) ناخذ اللي يمين
            if (best != null && Mathf.Abs(a - bestA) < 1f && rt.position.x > best.transform.position.x) { best = s; continue; }
            if (a > bestA) { bestA = a; best = s; }
        }
        if (best != null) es.SetSelectedGameObject(best.gameObject);
    }

    static bool InModal(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name == "Modal" || t.name.StartsWith("Pause")) return true;
        return false;
    }

    float menuCheck;
    bool inMenu;

    // الغرض: هل الحين وقت أزرار؟ (القائمة الرئيسية، الإيقاف، أو نهاية المرحلة)
    bool UiTime()
    {
        if (Time.unscaledTime > menuCheck) { menuCheck = Time.unscaledTime + 0.5f; inMenu = FindAnyObjectByType<MainMenu>() != null; }
        if (inMenu) return true;
        if (KitchenHUD.CardOpen) return false;
        if (KitchenHUD.Paused) return true;
        var om = OrderManager.Instance;
        return om != null && om.ended;
    }
}
