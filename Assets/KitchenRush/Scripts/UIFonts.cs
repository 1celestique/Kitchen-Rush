using UnityEngine;
using UnityEngine.UI;

// الغرض من الملف: يُطبَّق خط اللعبة (Nina Rounded) على كل النصوص.

// الغرض: تُدار خطوط الواجهة.
public static class UIFonts
{
    static Font bold, boldItalic, medium, regular, story, fallback;
    static bool loaded;

    // الغرض: تُحمَّل الخطوط مرة واحدة.
    static void Load()
    {
        if (loaded) return;
        loaded = true;
        fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        bold = Resources.Load<Font>("Fonts/NinaRounded-Bold");
        boldItalic = Resources.Load<Font>("Fonts/NinaRounded-BoldItalic");
        medium = Resources.Load<Font>("Fonts/NinaRounded-Medium");
        regular = medium;
        story = Resources.Load<Font>("Fonts/NinaRounded-Italic");
    }

    // الغرض: يُرجَع الخط العريض.
    public static Font Bold { get { Load(); return bold != null ? bold : fallback; } }

    // الغرض: يُرجَع الخط العادي.
    public static Font Body { get { Load(); return medium != null ? medium : fallback; } }

    // الغرض: يُرجَع الخط المائل للقصة.
    public static Font Story { get { Load(); return story != null ? story : (medium != null ? medium : fallback); } }

    // الغرض: يُطبَّق الخط المناسب على نص واحد.
    public static void Apply(Text t)
    {
        if (t == null) return;
        // خطوط الشكل الجديد (خط اليد وخط الشعار) ما نغيرها
        if (t.font != null && (t.font.name.StartsWith("Gochi") || t.font.name.StartsWith("Patrick") || t.font.name.StartsWith("Cormorant"))) return;
        Load();
        if (bold == null) return;
        switch (t.fontStyle)
        {
            case FontStyle.Bold:
                t.font = bold; t.fontStyle = FontStyle.Normal; break;
            case FontStyle.BoldAndItalic:
                t.font = boldItalic != null ? boldItalic : bold; t.fontStyle = FontStyle.Normal; break;
            case FontStyle.Italic:
                t.font = story != null ? story : medium; t.fontStyle = FontStyle.Normal; break;
            default:
                if (t.font == bold || t.font == boldItalic || t.font == story) break;
                t.font = medium != null ? medium : regular; break;
        }
    }

    // الغرض: يُطبَّق الخط على كل النصوص تحت كائن.
    public static void Apply(GameObject root)
    {
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<Text>(true)) Apply(t);
    }
}
