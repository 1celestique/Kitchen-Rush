using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// الغرض من الملف: كل واجهة داخل اللعب (الوقت، النقاط، النجوم، الطلبات، الإيقاف، بطاقات القصة، النتيجة، كتاب الوصفات)
// تاخذ نفس شكل القائمة الجديد: خلفيات كحلية، خط اليد، كلام كريمي، والعناوين صفرا.
public class GameUIStyle : MonoBehaviour
{
    static readonly Color Navy = new Color(0.1f, 0.11f, 0.26f, 0.96f);
    static readonly Color NavySoft = new Color(0.09f, 0.1f, 0.22f, 0.82f);
    static readonly Color Chalk = new Color(1f, 0.984f, 0.91f);
    static readonly Color ChalkYellow = new Color(1f, 0.82f, 0.48f);
    static readonly Color ChalkPink = new Color(1f, 0.66f, 0.78f);
    static readonly Color ChalkLilac = new Color(0.79f, 0.82f, 1f);
    static readonly Color ButtonNavy = new Color(0.27f, 0.3f, 0.6f, 1f);

    Font hand, handSmall;
    float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<GameUIStyle>() != null) return;
        var g = new GameObject("Game UI Style");
        DontDestroyOnLoad(g);
        g.AddComponent<GameUIStyle>();
    }

    void LateUpdate()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.1f;
        if (hand == null) hand = Resources.Load<Font>("MenuTestFonts/GochiHand-Regular");
        if (handSmall == null) handSmall = Resources.Load<Font>("MenuTestFonts/PatrickHand-Regular");
        if (hand == null) return;
        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (canvas.name != "Kitchen HUD") continue;
            foreach (var ri in canvas.GetComponentsInChildren<RawImage>(true))
                if (ri.name == "Band" && ri.enabled) ri.enabled = false;
            foreach (var im in canvas.GetComponentsInChildren<Image>(true))
            {
                if (im.GetComponent<GameStyled>() != null) continue;
                im.gameObject.AddComponent<GameStyled>();
                StyleImage(im);
            }
            foreach (var t in canvas.GetComponentsInChildren<Text>(true))
            {
                if (t.GetComponent<GameStyled>() != null) continue;
                t.gameObject.AddComponent<GameStyled>();
                StyleText(t);
            }
        }
    }

    static float Lum(Color c) { return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }
    static float Sat(Color c) { return Mathf.Max(c.r, c.g, c.b) - Mathf.Min(c.r, c.g, c.b); }

    void StyleImage(Image im)
    {
        var c = im.color;
        string n = im.name;
        switch (n)
        {
            case "Page": case "Card": im.color = Navy; return;
            case "Ticket": im.color = new Color(0.15f, 0.16f, 0.34f, 0.96f); return;
            case "Timer": case "Score": case "Stars": case "Level": case "Caption": im.color = NavySoft; return;
            case "Line": im.color = new Color(ChalkYellow.r, ChalkYellow.g, ChalkYellow.b, 0.45f); return;
            case "Bar": case "BarBg": im.color = new Color(1f, 1f, 1f, 0.1f); return;
            case "Minus": case "Plus": im.color = ButtonNavy; return;
            case "DishIcon": im.color = new Color(1f, 1f, 1f, 0.07f); return;
            case "Chip":
                if (Sat(c) < 0.15f) { im.color = new Color(1f, 1f, 1f, 0.07f); return; }
                break;
            case "Row":
                if (Sat(c) < 0.15f) { im.color = ButtonNavy; return; }
                break;
        }
        // النجوم: أكبر شوي ومايلة (كأنها مرسومة باليد)
        if (n == "Image" && im.transform.parent != null && im.transform.parent.name == "Stars")
        {
            var r = im.rectTransform;
            r.sizeDelta = new Vector2(58f, 58f);
            r.localRotation = Quaternion.Euler(0f, 0f, (r.anchoredPosition.x > 1f ? -9f : r.anchoredPosition.x < -1f ? 8f : -3f));
            return;
        }
        // باقي اللوحات الفاتحة (ورق كريمي، أبيض) تصير كحلية
        if (c.a > 0.75f && Lum(c) > 0.7f && Sat(c) < 0.2f && im.sprite != null && im.GetComponentInParent<Button>() == null) im.color = Navy;
        else if (c.a > 0.75f && Lum(c) > 0.7f && Sat(c) < 0.2f && im.GetComponent<Button>() != null) im.color = ButtonNavy;
    }

    void StyleText(Text t)
    {
        bool big = t.fontSize >= 30;
        t.font = big ? hand : handSmall;
        t.fontSize = Mathf.RoundToInt(t.fontSize * (big ? 1.2f : 1.05f));
        // خط اليد سطوره أطول شوي، فنقربها عشان الكلام اللي بأكثر من سطر ما يركب على بعض
        if (t.text.Contains("\n")) t.lineSpacing = 0.82f;
        var c = t.color;
        var parentImg = t.transform.parent != null ? t.transform.parent.GetComponent<Image>() : null;
        // كلام على لون فاتح وملون (مثل رقاقات المكونات) نخليه زي ما هو
        if (parentImg != null && parentImg.color.a > 0.8f && Lum(parentImg.color) > 0.6f && Sat(parentImg.color) > 0.2f) return;
        if (t.text == "0" || t.name == "Text" && t.transform.parent != null && t.transform.parent.name == "Score") { t.color = ChalkYellow; return; }
        if (Sat(c) > 0.3f && Lum(c) > 0.35f) { t.color = Lum(c) > 0.7f ? ChalkYellow : ChalkPink; return; }
        if (Lum(c) < 0.6f) t.color = new Color(Chalk.r, Chalk.g, Chalk.b, Mathf.Max(0.8f, c.a));
        else t.color = new Color(Chalk.r, Chalk.g, Chalk.b, c.a);
        // العناوين الكبيرة بالبطاقات (اسم المرحلة، RECIPE BOOK، Paused) صفرا
        if (t.fontSize >= 44 && t.transform.parent != null && (t.transform.parent.name == "Page" || t.transform.parent.name == "Card")) t.color = ChalkYellow;
    }
}

public class GameStyled : MonoBehaviour { }
