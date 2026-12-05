using UnityEngine;

// الغرض: نسخة الكمبيوتر كانت لما تكبرينها لشاشة كاملة تطلع الجودة مغبشة:
// كانت تكبّر الصورة الصغيرة (مثلاً 960×540) بدل ما ترسم بدقة الشاشة الحقيقية.
// (اللعبة تحفظ آخر حجم نافذة، عشان كذا عند صاحبتك كانت زينة وعندك لا)
// الحين: الشاشة الكاملة دايم بدقة الشاشة نفسها، والنافذة العادية 1280×720.
// يشتغل مع زر Fullscreen في الإعدادات ومع Alt+Enter.
public class DisplayFix : MonoBehaviour
{
    bool was;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (Application.isEditor || Application.isMobilePlatform) return;
        var g = new GameObject("DisplayFix");
        DontDestroyOnLoad(g);
        g.AddComponent<DisplayFix>();
    }

    void Start() { Fix(true); }

    void Update()
    {
        if (Screen.fullScreen != was) Fix(false);
    }

    void Fix(bool first)
    {
        was = Screen.fullScreen;
        // دقة الشاشة اللي اللعبة عليها (لو فيه أكثر من شاشة)
        int sw = Screen.currentResolution.width, sh = Screen.currentResolution.height;
        if (sw <= 0 || sh <= 0) { sw = Display.main.systemWidth; sh = Display.main.systemHeight; }
        if (sw <= 0 || sh <= 0) return;
        Debug.Log("Display: window " + Screen.width + "x" + Screen.height + " fullscreen=" + Screen.fullScreen + ", screen " + sw + "x" + sh + ", display " + Display.main.systemWidth + "x" + Display.main.systemHeight);
        if (Screen.fullScreen)
        {
            // شاشة كاملة بدقة الشاشة الحقيقية
            if (Screen.width < sw - 1 || Screen.height < sh - 1)
                Screen.SetResolution(sw, sh, FullScreenMode.FullScreenWindow);
        }
        else
        {
            // نافذة: حجم مريح (مو صغيرة مرة ولا بحجم الشاشة كلها)
            int w = Mathf.Min(1280, sw - 80), h = Mathf.Min(720, sh - 120);
            if (first ? Screen.width < 1000 : Screen.width >= sw - 1)
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
        }
    }
}
