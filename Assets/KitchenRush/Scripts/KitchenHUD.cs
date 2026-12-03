using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// الغرض من الملف: تُبنى واجهة اللعب وتُعرَض (الطلبات، الوقت، الرسائل، الإيقاف، الوصفات، النتيجة).

// الغرض: تُمثَّل واجهة اللعب.
public class KitchenHUD : MonoBehaviour
{
    static KitchenHUD I;

    OrderManager om;
    Font font;
    Sprite round, star;
    RectTransform root, ticketRow;
    Text timerText, scoreText, flashText, hintText;
    Image[] starImgs = new Image[3];
    float flashUntil;
    int hintFrame = -1;
    Vector3 hintWorld;

    // الغرض: يُحفَظ سطر الكلام.
    struct Line { public string speaker, text; public float hold; }
    readonly Queue<Line> captions = new Queue<Line>();
    RectTransform capPanel;
    Text capText;
    bool capActive;
    Line capLine;
    float capChars, capHold;

    readonly Dictionary<Order, RectTransform> tickets = new Dictionary<Order, RectTransform>();
    readonly Dictionary<Object, RectTransform> bars = new Dictionary<Object, RectTransform>();
    readonly Dictionary<Object, int> barFrame = new Dictionary<Object, int>();

    static readonly Color Ink = new Color(0.16f, 0.13f, 0.11f);
    static readonly Color Paper = new Color(1f, 0.97f, 0.92f);
    static readonly Color Dark = new Color(0.12f, 0.09f, 0.08f, 0.82f);
    static readonly Color Pink = new Color(1f, 0.48f, 0.66f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.2f);

    // الغرض: يُتأكَّد من وجود الواجهة.
    public static void Ensure(OrderManager m)
    {
        if (I != null) return;
        var g = new GameObject("Kitchen HUD");
        I = g.AddComponent<KitchenHUD>();
        I.om = m;
        I.Build();
        TouchControls.Ensure();
    }

    // الغرض: تُعرَض رسالة سريعة.
    public static void Flash(string msg) { Flash(msg, Color.white); }

    // الغرض: تُعرَض رسالة سريعة بلون.
    public static void Flash(string msg, Color c)
    {
        if (I == null || I.flashText == null) return;
        I.flashText.text = msg;
        I.flashText.color = c;
        I.flashUntil = Time.unscaledTime + 1.6f;
        I.flashText.transform.SetAsLastSibling();
    }

    // الغرض: يُعرَض شريط تقدّم فوق محطة.
    public static void Bar(Object key, Vector3 world, float value, Color c)
    {
        if (I == null) return;
        RectTransform b;
        if (!I.bars.TryGetValue(key, out b) || b == null)
        {
            b = I.Panel(I.root, "Bar", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 18), Dark);
            var fill = I.Panel(b, "Fill", new Vector2(0f, 0.5f), new Vector2(3, 0), new Vector2(104, 12), c);
            fill.pivot = new Vector2(0f, 0.5f);
            I.bars[key] = b;
        }
        b.gameObject.SetActive(true);
        I.barFrame[key] = Time.frameCount;
        b.GetChild(0).GetComponent<RectTransform>().sizeDelta = new Vector2(104f * Mathf.Clamp01(value), 12f);
        I.PlaceAt(b, world);
    }

    // الغرض: يُعرَض تلميح فوق الطبّاخة.
    public static void Hint(Vector3 world, string text)
    {
        if (I == null || I.hintText == null) return;
        I.hintText.text = TouchControls.Words(text);
        I.hintWorld = world;
        I.hintFrame = Time.frameCount;
    }

    // الغرض: يُضاف كلام الشخصيات.
    public static void Caption(string speaker, string text, float hold = 2.2f)
    {
        if (I == null) return;
        I.captions.Enqueue(new Line { speaker = speaker, text = TouchControls.Words(text), hold = hold });
    }

    public static bool CaptionsBusy { get { return I != null && (I.capActive || I.captions.Count > 0); } }

    // الغرض: تُعرَض شاشة النتيجة.
    public static void ShowResults(OrderManager m)
    {
        if (I != null) I.BuildResults(m);
    }

    // الغرض: تُبنى الواجهة الأساسية.
    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        round = MakeRounded(64, 20);
        star = MakeStar(128);

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var sc = gameObject.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        root = GetComponent<RectTransform>();

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        ticketRow = new GameObject("Orders", typeof(RectTransform)).GetComponent<RectTransform>();
        ticketRow.SetParent(root, false);
        ticketRow.anchorMin = ticketRow.anchorMax = new Vector2(0f, 1f);
        ticketRow.pivot = new Vector2(0f, 1f);
        ticketRow.anchoredPosition = new Vector2(28, -24);
        ticketRow.sizeDelta = new Vector2(900, 150);
        var h = ticketRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 14;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;

        var tp = Panel(root, "Timer", new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(200, 76), Dark);
        tp.pivot = new Vector2(0.5f, 1f); tp.anchoredPosition = new Vector2(0, -24);
        timerText = Label(tp, "03:00", 46, Color.white, TextAnchor.MiddleCenter);

        var sp = Panel(root, "Score", new Vector2(1f, 1f), Vector2.zero, new Vector2(270, 76), Dark);
        sp.pivot = new Vector2(1f, 1f); sp.anchoredPosition = new Vector2(-28, -24);
        scoreText = Label(sp, "0", 40, Gold, TextAnchor.MiddleCenter);
        var stp = Panel(root, "Stars", new Vector2(1f, 1f), Vector2.zero, new Vector2(270, 64), Dark);
        stp.pivot = new Vector2(1f, 1f); stp.anchoredPosition = new Vector2(-28, -110);
        for (int i = 0; i < 3; i++)
        {
            var s = Img(stp, star, new Color(1f, 1f, 1f, 0.2f));
            s.rectTransform.anchorMin = s.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            s.rectTransform.sizeDelta = new Vector2(50, 50);
            s.rectTransform.anchoredPosition = new Vector2((i - 1) * 64, 0);
            starImgs[i] = s;
        }

        var lp = Panel(root, "Level", new Vector2(0f, 0f), Vector2.zero, new Vector2(560, 56), Dark);
        lp.pivot = new Vector2(0f, 0f); lp.anchoredPosition = new Vector2(28, 24);
        var lpt = Label(lp, om.levelTitle + "    [H] Recipes", 22, Color.white, TextAnchor.MiddleCenter);

        flashText = Label(root, "", 38, Color.white, TextAnchor.MiddleCenter);
        var fr = flashText.rectTransform;
        fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.2f);
        fr.sizeDelta = new Vector2(1200, 70);
        var outl = flashText.gameObject.AddComponent<Outline>();
        outl.effectColor = new Color(0, 0, 0, 0.75f); outl.effectDistance = new Vector2(2, -2);

        hintText = Label(root, "", 24, Color.white, TextAnchor.MiddleCenter);
        hintText.rectTransform.anchorMin = hintText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        hintText.rectTransform.sizeDelta = new Vector2(400, 40);
        var ho = hintText.gameObject.AddComponent<Outline>();
        ho.effectColor = new Color(0, 0, 0, 0.8f); ho.effectDistance = new Vector2(2, -2);

        capPanel = Panel(root, "Caption", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1180, 96), new Color(0.1f, 0.08f, 0.08f, 0.85f));
        capPanel.pivot = new Vector2(0.5f, 0f);
        capPanel.anchoredPosition = new Vector2(0, 96);
        capText = Label(capPanel, "", 30, Color.white, TextAnchor.MiddleCenter);
        capText.supportRichText = true;
        capText.horizontalOverflow = HorizontalWrapMode.Wrap;
        capText.rectTransform.sizeDelta = new Vector2(-60, -16);
        capPanel.gameObject.SetActive(false);
        UIFonts.Apply(gameObject);
        // الصندوق يكبر على قد الكلام (بعد ما يتغير الخط) عشان ما ينقص اسم المرحلة من اليسار
        lp.sizeDelta = new Vector2(Mathf.Max(560f, lpt.preferredWidth + 80f), 56);
        // بالجوال مكانه تحت عصا المشي، فنخفيه
        if (TouchControls.Enabled) lp.gameObject.SetActive(false);
    }

    // الغرض: يُعرَض الكلام بالتتابع.
    void UpdateCaptions()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        bool skip = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) || TouchControls.Tapped || Pad.Confirm;
        if (!capActive && captions.Count > 0)
        {
            capLine = captions.Dequeue();
            capActive = true;
            capChars = 0f;
            capHold = capLine.hold;
            capPanel.gameObject.SetActive(true);
            skip = false;
        }
        if (!capActive) { capPanel.gameObject.SetActive(false); return; }

        float dt = Time.unscaledDeltaTime;
        int total = capLine.text.Length;
        if (capChars < total)
        {
            capChars = skip ? total : capChars + dt * 45f;
        }
        else
        {
            capHold -= dt;
            if (skip || capHold <= 0f) { capActive = false; return; }
        }
        string shown = capLine.text.Substring(0, Mathf.Min(total, Mathf.FloorToInt(capChars)));
        capText.text = string.IsNullOrEmpty(capLine.speaker)
            ? "<color=#FFD24D>" + shown + "</color>"
            : "<b><color=#FF9EC4>" + capLine.speaker + ":</color></b>  " + shown;
    }

    // الغرض: تُحدَّث الواجهة كل إطار.
    void LateUpdate()
    {
        if (om != null && timerText != null)
        {
            int t0 = Mathf.CeilToInt(om.timeLeft);
            timerText.text = (t0 / 60).ToString("00") + ":" + (t0 % 60).ToString("00");
        }
        if (CardOpen) { UpdateCard(); return; }
        UpdateCaptions();
        if (om == null) return;

        int t = Mathf.CeilToInt(om.timeLeft);
        timerText.text = (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
        timerText.color = !om.mealMode && om.timeLeft < 30f && !om.ended ? new Color(1f, 0.45f, 0.4f) : Color.white;
        scoreText.text = om.score.ToString();
        int stars = om.Stars;
        for (int i = 0; i < 3; i++) starImgs[i].color = i < stars ? Gold : new Color(1f, 1f, 1f, 0.2f);

        var gone = new List<Order>();
        foreach (var kv in tickets) if (!om.orders.Contains(kv.Key) || !kv.Key.arrived) gone.Add(kv.Key);
        foreach (var o in gone) { if (tickets[o] != null) Destroy(tickets[o].gameObject); tickets.Remove(o); }
        foreach (var o in om.orders) if (o.arrived && !tickets.ContainsKey(o)) tickets[o] = MakeTicket(o);
        float want = tickets.Count >= 3 ? 0.78f : 1f;
        ticketRow.localScale = Vector3.one * Mathf.MoveTowards(ticketRow.localScale.x, want, Time.unscaledDeltaTime * 2f);
        foreach (var kv in tickets)
        {
            float v = Mathf.Clamp01(kv.Key.timeLeft / kv.Key.patience);
            var fill = kv.Value.Find("BarBg/Fill") as RectTransform;
            if (fill != null)
            {
                float bw;
                if (!barWidth.TryGetValue(kv.Value, out bw)) bw = 216f;
                fill.sizeDelta = new Vector2(bw * v, 10f);
                fill.GetComponent<Image>().color = Color.Lerp(new Color(0.9f, 0.3f, 0.25f), new Color(0.46f, 0.69f, 0.25f), v * 1.4f);
            }
        }

        float a = Mathf.Clamp01((flashUntil - Time.unscaledTime) / 0.4f);
        var fc = flashText.color; fc.a = a; flashText.color = fc;

        bool showHint = hintFrame >= Time.frameCount - 1 && !om.ended;
        hintText.gameObject.SetActive(showHint);
        if (showHint) PlaceAt(hintText.rectTransform, hintWorld);

        foreach (var kv in bars)
        {
            int f;
            if (kv.Value != null && (!barFrame.TryGetValue(kv.Key, out f) || f < Time.frameCount - 1)) kv.Value.gameObject.SetActive(false);
        }
    }

    // الغرض: تُرجَع خطوات تحضير الوصفة.
    public static string[] Steps(Recipe r)
    {
        string[] drink = null;
        if (r.name == "COFFEE") drink = new[] { "Take a cup from the cabinet", "Brew it at the coffee machine", "Serve it" };
        else if (r.name == "CAFE LATTE") drink = new[] { "Take a cup from the cabinet", "Brew it at the coffee machine", "Add milk from the fridge", "Serve it" };
        else if (r.name == "MATCHA LATTE") drink = new[] { "Take matcha from the cabinet", "Pour hot water at the kettle", "Whisk it with the bamboo whisk", "Add milk from the fridge", "Serve it" };
        else if (r.name == "BIRTHDAY CAKE") drink = new[] { "Put flour + egg + milk in the bowl", "Hold [Space] to mix the batter", "Bake the batter in the oven", "Chop the strawberries", "Put cake + strawberries on a plate", "Serve it to the family" };
        else if (r.name == "CORNFLAKES") drink = new[] { "Take a bowl of cereal from the cabinet", "Pour milk on it at the fridge", "Serve the bowl" };
        if (drink != null)
        {
            for (int i = 0; i < drink.Length; i++) drink[i] = (i + 1) + ". " + drink[i];
            return drink;
        }
        var chop = new List<string>();
        var raw = new List<string>();
        bool meat = false, fry = false, coffee = false, matcha = false;
        foreach (var p in r.parts)
        {
            switch (p)
            {
                case Ingredient.Meat: meat = true; break;
                case Ingredient.Bun: raw.Add("bun"); break;
                case Ingredient.Milk: case Ingredient.Cereal: raw.Add(p.ToString().ToLower()); break;
                case Ingredient.Coffee: coffee = true; break;
                case Ingredient.Matcha: matcha = true; break;
                case Ingredient.Potato: chop.Add("potato"); fry = true; break;
                default: chop.Add(p.ToString().ToLower()); break;
            }
        }
        var lines = new List<string>();
        if (chop.Count > 0) lines.Add("Chop the " + string.Join(" + ", chop.ToArray()));
        if (coffee) lines.Add("Brew the coffee at the machine");
        if (matcha) lines.Add("Whisk the matcha at the machine");
        if (meat) lines.Add("Grill the meat");
        if (fry) lines.Add("Fry the potato in the fryer");
        string all = string.Join(" + ", System.Array.ConvertAll(r.parts, x => x.ToString().ToLower()));
        lines.Add("Put " + all + " on a plate");
        lines.Add("Serve it");
        for (int i = 0; i < lines.Count; i++) lines[i] = (i + 1) + ". " + lines[i];
        return lines.ToArray();
    }

    // الغرض: تُصنَع تذكرة الطلب.
    RectTransform MakeTicket(Order o)
    {
        var steps = Steps(o.recipe);
        float h = 104 + steps.Length * 22;
        var t = Panel(ticketRow, "Ticket", new Vector2(0f, 1f), Vector2.zero, new Vector2(290, h), Paper);
        var title = Label(t, o.recipe.name, 24, Ink, TextAnchor.UpperLeft);
        title.rectTransform.anchorMin = new Vector2(0, 1); title.rectTransform.anchorMax = new Vector2(1, 1);
        title.rectTransform.pivot = new Vector2(0, 1);
        title.rectTransform.anchoredPosition = new Vector2(14, -10);
        title.rectTransform.sizeDelta = new Vector2(-28, 30);
        if (o.hurry)
        {
            t.GetComponent<Image>().color = new Color(1f, 0.86f, 0.8f);
            var tag = Panel(t, "Hurry", new Vector2(0, 1), Vector2.zero, new Vector2(112, 24), new Color(0.9f, 0.35f, 0.25f));
            tag.pivot = new Vector2(0, 0);
            tag.anchoredPosition = new Vector2(10, -2);
            Label(tag, "HURRY  x2", 13, Color.white, TextAnchor.MiddleCenter);
        }

        if (!o.hurry && !string.IsNullOrEmpty(o.who))
        {
            var wt = Panel(t, "Who", new Vector2(0, 0), Vector2.zero, new Vector2(30 + o.who.Length * 11, 24), new Color(0.36f, 0.6f, 0.85f));
            wt.pivot = new Vector2(0, 1);
            wt.anchoredPosition = new Vector2(10, 2);
            Label(wt, "FOR " + o.who.ToUpper(), 13, Color.white, TextAnchor.MiddleCenter);
        }

        float x = 12;
        foreach (var p in o.recipe.parts)
        {
            string label = p.ToString().ToUpper();
            float w = label.Length * 10 + 14;
            var chip = Panel(t, "Chip", new Vector2(0, 1), Vector2.zero, new Vector2(w, 24), IngColor(p));
            chip.pivot = new Vector2(0, 1);
            chip.anchoredPosition = new Vector2(x, -44);
            Label(chip, label, 13, Color.white, TextAnchor.MiddleCenter);
            x += w + 5;
        }
        float tw = Mathf.Max(290, x + 8);
        var icon = DishIcons.Get(o.recipe.name);
        if (icon != null)
        {
            tw += 70;
            title.rectTransform.sizeDelta = new Vector2(-100, 30);
            var holder = Panel(t, "DishIcon", new Vector2(1, 1), Vector2.zero, new Vector2(70, 70), new Color(1f, 1f, 1f, 0.55f));
            holder.pivot = new Vector2(1, 1);
            holder.anchoredPosition = new Vector2(-8, -6);
            var ri = new GameObject("Pic", typeof(RectTransform)).AddComponent<RawImage>();
            ri.rectTransform.SetParent(holder, false);
            ri.rectTransform.anchorMin = Vector2.zero; ri.rectTransform.anchorMax = Vector2.one;
            ri.rectTransform.offsetMin = Vector2.zero; ri.rectTransform.offsetMax = Vector2.zero;
            ri.texture = icon;
            ri.raycastTarget = false;
        }

        var stepText = Label(t, string.Join("\n", steps), 15, new Color(0.35f, 0.3f, 0.26f), TextAnchor.UpperLeft);
        stepText.fontStyle = FontStyle.Normal;
        stepText.rectTransform.anchorMin = new Vector2(0, 1); stepText.rectTransform.anchorMax = new Vector2(1, 1);
        stepText.rectTransform.pivot = new Vector2(0, 1);
        stepText.rectTransform.anchoredPosition = new Vector2(14, -76);
        stepText.rectTransform.sizeDelta = new Vector2(-24, steps.Length * 22);
        t.sizeDelta = new Vector2(tw, h);

        var bg = Panel(t, "BarBg", new Vector2(0, 0), Vector2.zero, new Vector2(tw - 20, 16), new Color(0.85f, 0.8f, 0.72f));
        bg.pivot = new Vector2(0, 0);
        bg.anchoredPosition = new Vector2(10, 10);
        var fill = Panel(bg, "Fill", new Vector2(0, 0.5f), new Vector2(3, 0), new Vector2(tw - 26, 10), new Color(0.46f, 0.69f, 0.25f));
        fill.pivot = new Vector2(0, 0.5f);
        barWidth[t] = tw - 26;
        UIFonts.Apply(t.gameObject);
        return t;
    }

    readonly Dictionary<RectTransform, float> barWidth = new Dictionary<RectTransform, float>();

    RectTransform card;
    Text cardPress;
    float cardOpenedAt, cardWait;

    // الغرض: يُحدَّد هل بطاقة الفصل مفتوحة.
    public static int CardClosedFrame = -10;
    public static bool CardOpen { get { return I != null && I.card != null && I.card.gameObject.activeSelf; } }

    // الغرض: تُعرَض بطاقة الفصل.
    public static void ShowCard(string chapter, string title, string body)
    {
        if (I == null) return;
        I.BuildCard(chapter, title, body);
        Time.timeScale = 0f;
    }

    // الغرض: تُبنى بطاقة الفصل.
    void BuildCard(string chapter, string title, string body)
    {
        if (card != null) Destroy(card.gameObject);
        card = Panel(root, "StoryCard", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.05f, 0.05f, 0.9f));
        card.GetComponent<Image>().sprite = null;
        card.anchorMin = Vector2.zero; card.anchorMax = Vector2.one; card.sizeDelta = Vector2.zero;

        var page = Panel(card, "Page", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 520), Paper);
        var stripe = Panel(page, "Stripe", new Vector2(0.5f, 1f), new Vector2(0, -6), new Vector2(980, 12), Pink);
        stripe.pivot = new Vector2(0.5f, 1f);

        var ch = Label(page, chapter, 26, Pink, TextAnchor.MiddleCenter);
        ch.rectTransform.anchorMin = ch.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        ch.rectTransform.sizeDelta = new Vector2(900, 40);
        ch.rectTransform.anchoredPosition = new Vector2(0, -62);

        var t = Label(page, title, 58, Ink, TextAnchor.MiddleCenter);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        t.rectTransform.sizeDelta = new Vector2(900, 80);
        t.rectTransform.anchoredPosition = new Vector2(0, -122);

        var b = Label(page, body, 28, new Color(0.32f, 0.27f, 0.23f), TextAnchor.UpperCenter);
        b.fontStyle = FontStyle.Normal;
        b.horizontalOverflow = HorizontalWrapMode.Wrap;
        b.lineSpacing = 1.25f;
        b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        b.rectTransform.pivot = new Vector2(0.5f, 1f);
        b.rectTransform.sizeDelta = new Vector2(860, 220);
        b.rectTransform.anchoredPosition = new Vector2(0, -190);

        cardPress = Label(page, TouchControls.Words(om != null && om.ended ? "Press [Enter] to continue" : "Press [Enter] to start"), 26, new Color(0.55f, 0.48f, 0.42f), TextAnchor.MiddleCenter);
        cardPress.rectTransform.anchorMin = cardPress.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        cardPress.rectTransform.sizeDelta = new Vector2(900, 50);
        cardPress.rectTransform.anchoredPosition = new Vector2(0, 50);
        cardOpenedAt = Time.unscaledTime;
        cardWait = 0f;
        card.gameObject.SetActive(true);
        UIFonts.Apply(gameObject);
    }

    // الغرض: تُغلَق بطاقة الفصل عند الضغط.
    void UpdateCard()
    {
        float a = 0.55f + 0.45f * Mathf.Sin((Time.unscaledTime - cardOpenedAt) * 4f);
        cardPress.color = new Color(0.55f, 0.48f, 0.42f, a);
        cardWait += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (cardWait < 0.6f) return;
        var k = UnityEngine.InputSystem.Keyboard.current;
        bool go = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) || TouchControls.Tapped || Pad.Confirm;
        if (!go) return;
        card.gameObject.SetActive(false);
        CardClosedFrame = Time.frameCount;
        Time.timeScale = om != null && om.ended ? 0f : 1f;
        KitchenAudio.Play("click");
    }

    RectTransform pause, pauseMain, pauseSettings;

    // الغرض: يُحدَّد هل اللعبة موقوفة.
    public static bool Paused { get { return I != null && I.pause != null && I.pause.gameObject.activeSelf; } }

    // الغرض: تُفتَح أو تُغلَق قائمة الإيقاف.
    public static void TogglePause(OrderManager m)
    {
        if (I == null) return;
        if (I.pause == null) I.BuildPause(m);
        bool open = !I.pause.gameObject.activeSelf;
        I.pause.gameObject.SetActive(open);
        I.pauseMain.gameObject.SetActive(true);
        I.pauseSettings.gameObject.SetActive(false);
        I.pause.SetAsLastSibling();
        if (open && I.pauseTime != null)
        {
            int t = Mathf.CeilToInt(m.timeLeft);
            I.pauseTime.text = (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
            I.pauseScore.text = m.score.ToString();
        }
        Time.timeScale = open ? 0f : 1f;
        KitchenAudio.Play("click");
    }

    Text pauseTime, pauseScore;

    // الغرض: تُبنى قائمة الإيقاف.
    void BuildPause(OrderManager m)
    {
        pause = Panel(root, "Pause", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.06f, 0.07f, 0.12f, 0.72f));
        pause.GetComponent<Image>().sprite = null;
        pause.anchorMin = Vector2.zero; pause.anchorMax = Vector2.one; pause.sizeDelta = Vector2.zero;

        pauseMain = PauseCard("Paused", m.levelTitle, 700);
        var chips = new GameObject("Chips", typeof(RectTransform)).GetComponent<RectTransform>();
        chips.SetParent(pauseMain, false);
        chips.anchorMin = chips.anchorMax = new Vector2(0.5f, 1f);
        chips.anchoredPosition = new Vector2(0, -198);
        pauseTime = Chip(chips, new Vector2(-110, 0), "TIME");
        pauseScore = Chip(chips, new Vector2(110, 0), "SCORE");

        PauseRow(pauseMain, "Resume", -250, true, new Color(1f, 0.48f, 0.66f), () => TogglePause(m));
        PauseRow(pauseMain, "Settings", -326, false, new Color(0.42f, 0.62f, 0.86f), () => { pauseMain.gameObject.SetActive(false); pauseSettings.gameObject.SetActive(true); KitchenAudio.Play("click"); });
        PauseRow(pauseMain, "Restart level", -402, false, new Color(1f, 0.72f, 0.3f), m.Retry);
        PauseRow(pauseMain, "Main menu", -478, false, new Color(0.55f, 0.75f, 0.5f), m.GoToMenu);
        PauseRow(pauseMain, "Quit game", -554, false, new Color(0.85f, 0.4f, 0.4f), Quit);
        var hint = Label(pauseMain, "Esc  to resume", 18, new Color(0.6f, 0.55f, 0.5f), TextAnchor.LowerCenter);
        hint.fontStyle = FontStyle.Normal;
        hint.rectTransform.offsetMin = new Vector2(0, 26);

        pauseSettings = PauseCard("Settings", "Sound & screen", 560);
        VolumeRow(pauseSettings, "Music", -200, () => KitchenAudio.MusicVolume, v => KitchenAudio.SetVolumes(v, KitchenAudio.SfxVolume));
        VolumeRow(pauseSettings, "Sounds", -280, () => KitchenAudio.SfxVolume, v => KitchenAudio.SetVolumes(KitchenAudio.MusicVolume, v));
        RectTransform fs = null;
        bool fsOn = Screen.fullScreen;
        fs = PauseRow(pauseSettings, fsOn ? "Fullscreen:  On" : "Fullscreen:  Off", -370, false, new Color(0.42f, 0.62f, 0.86f), () =>
        {
            fsOn = !fsOn;
            Screen.fullScreen = fsOn;
            fs.GetComponentInChildren<Text>().text = fsOn ? "Fullscreen:  On" : "Fullscreen:  Off";
        });
        PauseRow(pauseSettings, "Back", -446, true, new Color(1f, 0.48f, 0.66f), () => { pauseSettings.gameObject.SetActive(false); pauseMain.gameObject.SetActive(true); KitchenAudio.Play("click"); });
        pauseSettings.gameObject.SetActive(false);
        pause.gameObject.SetActive(false);
        UIFonts.Apply(gameObject);
    }

    // الغرض: تُصنَع بطاقة قائمة الإيقاف.
    RectTransform PauseCard(string title, string sub, float h)
    {
        var card = Panel(pause, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, h), Paper);
        var sh = card.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.35f);
        sh.effectDistance = new Vector2(0, -14);
        var band = new GameObject("Band", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        band.rectTransform.SetParent(card, false);
        band.rectTransform.anchorMin = new Vector2(0f, 1f); band.rectTransform.anchorMax = new Vector2(1f, 1f);
        band.rectTransform.pivot = new Vector2(0.5f, 1f);
        band.rectTransform.sizeDelta = new Vector2(-40, 26);
        band.rectTransform.anchoredPosition = new Vector2(0, -20);
        band.texture = PatternArt.Get();
        band.uvRect = new Rect(0f, 0f, 520f / 220f, 26f / 220f);
        band.raycastTarget = false;
        var t = Label(card, title, 64, Pink, TextAnchor.UpperCenter);
        t.fontStyle = FontStyle.BoldAndItalic;
        t.rectTransform.offsetMax = new Vector2(0, -58);
        var st = Label(card, sub, 18, new Color(0.55f, 0.5f, 0.46f), TextAnchor.UpperCenter);
        st.fontStyle = FontStyle.Normal;
        st.rectTransform.offsetMax = new Vector2(0, -136);
        var line = Panel(card, "Line", new Vector2(0.5f, 1f), new Vector2(0, -168), new Vector2(440, 2), new Color(0.88f, 0.83f, 0.76f));
        line.GetComponent<Image>().sprite = null;
        return card;
    }

    // الغرض: تُصنَع شارة صغيرة.
    Text Chip(RectTransform parent, Vector2 pos, string name)
    {
        var c = Panel(parent, "Chip", new Vector2(0.5f, 0.5f), pos, new Vector2(190, 44), new Color(1f, 0.9f, 0.93f));
        var n = Label(c, name, 14, new Color(0.85f, 0.4f, 0.55f), TextAnchor.MiddleLeft);
        n.rectTransform.offsetMin = new Vector2(18, 0);
        var v = Label(c, "", 22, Ink, TextAnchor.MiddleRight);
        v.rectTransform.offsetMax = new Vector2(-18, 0);
        return v;
    }

    // الغرض: يُصنَع زر في قائمة الإيقاف.
    RectTransform PauseRow(RectTransform card, string text, float y, bool primary, Color accent, UnityEngine.Events.UnityAction act)
    {
        var b = Panel(card, "Row", new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(440, 62), primary ? accent : Color.white);
        b.pivot = new Vector2(0.5f, 1f);
        var sh = b.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0.4f, 0.3f, 0.25f, 0.12f);
        sh.effectDistance = new Vector2(0, -4);
        var btn = b.gameObject.AddComponent<UnityEngine.UI.Button>();
        var cb = btn.colors;
        cb.highlightedColor = primary ? new Color(1f, 1f, 1f) : new Color(1f, 0.93f, 0.95f);
        cb.pressedColor = new Color(0.9f, 0.85f, 0.85f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        btn.onClick.AddListener(act);
        if (!primary)
        {
            var dot = Panel(b, "Dot", new Vector2(0f, 0.5f), new Vector2(34, 0), new Vector2(16, 16), accent);
            dot.GetComponent<Image>().sprite = MakeRounded(32, 16);
        }
        var l = Label(b, text, 26, primary ? Color.white : Ink, primary ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
        if (!primary) l.rectTransform.offsetMin = new Vector2(62, 0);
        var arrow = Label(b, ">", 24, primary ? new Color(1f, 1f, 1f, 0.8f) : new Color(0.75f, 0.7f, 0.65f), TextAnchor.MiddleRight);
        arrow.rectTransform.offsetMax = new Vector2(-24, 0);
        return b;
    }

    // الغرض: يُصنَع سطر التحكم بالصوت.
    void VolumeRow(RectTransform c, string name, float y, System.Func<float> get, System.Action<float> set)
    {
        var l = Label(c, name, 28, Ink, TextAnchor.MiddleLeft);
        l.rectTransform.anchorMin = l.rectTransform.anchorMax = new Vector2(0f, 1f);
        l.rectTransform.pivot = new Vector2(0f, 1f);
        l.rectTransform.sizeDelta = new Vector2(130, 64);
        l.rectTransform.anchoredPosition = new Vector2(60, y);
        var barBg = Panel(c, "Bar", new Vector2(0f, 1f), new Vector2(258, y - 22), new Vector2(180, 20), new Color(0.88f, 0.83f, 0.76f));
        barBg.pivot = new Vector2(0f, 1f);
        var fill = Panel(barBg, "Fill", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(180 * get(), 20), Pink);
        fill.pivot = new Vector2(0f, 0.5f);
        System.Action<float> change = d =>
        {
            float v = Mathf.Clamp01(Mathf.Round((get() + d) * 10f) / 10f);
            set(v);
            fill.sizeDelta = new Vector2(180 * v, 20);
            KitchenAudio.Play("click");
        };
        var minus = Panel(c, "Minus", new Vector2(0f, 1f), new Vector2(196, y - 4), new Vector2(54, 54), Ink);
        minus.pivot = new Vector2(0f, 1f);
        minus.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => change(-0.1f));
        Label(minus, "-", 34, Color.white, TextAnchor.MiddleCenter);
        var plus = Panel(c, "Plus", new Vector2(0f, 1f), new Vector2(446, y - 4), new Vector2(54, 54), Ink);
        plus.pivot = new Vector2(0f, 1f);
        plus.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => change(0.1f));
        Label(plus, "+", 34, Color.white, TextAnchor.MiddleCenter);
    }

    // الغرض: تُغلَق اللعبة.
    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        OnlineSession.QuitGame();
#endif
    }

    RectTransform book;

    // الغرض: يُحدَّد هل كتاب الوصفات مفتوح.
    public static bool BookOpen { get { return I != null && I.book != null && I.book.gameObject.activeSelf; } }

    // الغرض: يُفتَح أو يُغلَق كتاب الوصفات.
    public static void ToggleBook(OrderManager m)
    {
        if (I == null) return;
        if (I.book == null) I.BuildBook(m);
        bool open = !I.book.gameObject.activeSelf;
        I.book.gameObject.SetActive(open);
        Time.timeScale = open ? 0f : 1f;
    }

    // الغرض: يُبنى كتاب الوصفات.
    void BuildBook(OrderManager m)
    {
        book = Panel(root, "RecipeBook", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.55f));
        book.GetComponent<Image>().sprite = null;
        book.anchorMin = Vector2.zero; book.anchorMax = Vector2.one; book.sizeDelta = Vector2.zero;
        int n = m.Menu.Count;
        var card = Panel(book, "Page", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 150 + n * 150), Paper);
        var title = Label(card, "RECIPE BOOK", 40, Ink, TextAnchor.MiddleCenter);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        title.rectTransform.sizeDelta = new Vector2(700, 60);
        title.rectTransform.anchoredPosition = new Vector2(0, -50);
        for (int i = 0; i < n; i++)
        {
            var r = m.Menu[i];
            float y = -110 - i * 150;
            var name = Label(card, r.name + "   (" + r.points + " pts)", 26, new Color(0.85f, 0.35f, 0.45f), TextAnchor.UpperLeft);
            name.rectTransform.anchorMin = name.rectTransform.anchorMax = new Vector2(0f, 1f);
            name.rectTransform.pivot = new Vector2(0f, 1f);
            name.rectTransform.sizeDelta = new Vector2(680, 34);
            name.rectTransform.anchoredPosition = new Vector2(40, y);
            var st = Label(card, string.Join("\n", Steps(r)), 20, new Color(0.3f, 0.26f, 0.22f), TextAnchor.UpperLeft);
            st.fontStyle = FontStyle.Normal;
            st.rectTransform.anchorMin = st.rectTransform.anchorMax = new Vector2(0f, 1f);
            st.rectTransform.pivot = new Vector2(0f, 1f);
            st.rectTransform.sizeDelta = new Vector2(680, 110);
            st.rectTransform.anchoredPosition = new Vector2(56, y - 36);
        }
        var close = Label(card, TouchControls.Words("Press [H] to close"), 20, new Color(0.5f, 0.45f, 0.4f), TextAnchor.MiddleCenter);
        close.rectTransform.anchorMin = close.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        close.rectTransform.sizeDelta = new Vector2(600, 40);
        close.rectTransform.anchoredPosition = new Vector2(0, 30);
        book.gameObject.SetActive(false);
        UIFonts.Apply(gameObject);
    }

    // الغرض: تُبنى شاشة النتيجة.
    void BuildResults(OrderManager m)
    {
        var dim = Panel(root, "Results", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.6f));
        dim.GetComponent<Image>().sprite = null;
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.sizeDelta = Vector2.zero;

        var card = Panel(dim, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 470), Paper);
        var title = Label(card, m.mealMode ? "MEAL COMPLETE!" : (m.Stars > 0 ? "LEVEL COMPLETE!" : "TIME'S UP!"), 48, Ink, TextAnchor.MiddleCenter);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        title.rectTransform.sizeDelta = new Vector2(600, 70);
        title.rectTransform.anchoredPosition = new Vector2(0, -60);

        int stars = m.Stars;
        for (int i = 0; i < 3; i++)
        {
            var s = Img(card, star, i < stars ? Gold : new Color(0.8f, 0.76f, 0.7f));
            s.rectTransform.anchorMin = s.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            s.rectTransform.sizeDelta = i == 1 ? new Vector2(120, 120) : new Vector2(96, 96);
            s.rectTransform.anchoredPosition = new Vector2((i - 1) * 130, i == 1 ? -170 : -180);
        }

        System.Func<float, string> mmss = v => { int x = Mathf.CeilToInt(v); return (x / 60) + ":" + (x % 60).ToString("00"); };
        var sc = Label(card, m.mealMode ? "TIME  " + mmss(m.elapsed) : "SCORE  " + m.score, 40, Ink, TextAnchor.MiddleCenter);
        sc.rectTransform.anchorMin = sc.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        sc.rectTransform.sizeDelta = new Vector2(600, 60);
        sc.rectTransform.anchoredPosition = new Vector2(0, -275);

        string needText = m.mealMode
            ? "3 stars under " + mmss(m.starTimes[0]) + "   ·   2 stars under " + mmss(m.starTimes[1])
            : "Stars at:  " + string.Join("  /  ", System.Array.ConvertAll(m.starScores, v => v.ToString()));
        var need = Label(card, needText, 22, new Color(0.45f, 0.4f, 0.35f), TextAnchor.MiddleCenter);
        need.rectTransform.anchorMin = need.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        need.rectTransform.sizeDelta = new Vector2(600, 40);
        need.rectTransform.anchoredPosition = new Vector2(0, -320);

        MakeButton(card, "RETRY  (R)", new Vector2(-140, 60), new Color(0.35f, 0.32f, 0.3f), m.Retry);
        MakeButton(card, "NEXT  (Enter)", new Vector2(140, 60), m.Stars > 0 ? Pink : new Color(0.7f, 0.66f, 0.62f), m.Next);
        var menu = Label(card, "[Esc] Main Menu", 20, new Color(0.5f, 0.45f, 0.4f), TextAnchor.MiddleCenter);
        menu.rectTransform.anchorMin = menu.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        menu.rectTransform.sizeDelta = new Vector2(400, 30);
        menu.rectTransform.anchoredPosition = new Vector2(0, 14);
        UIFonts.Apply(gameObject);
    }

    // الغرض: يُصنَع زر.
    void MakeButton(RectTransform parent, string text, Vector2 pos, Color c, UnityEngine.Events.UnityAction act)
    {
        var b = Panel(parent, "Button", new Vector2(0.5f, 0f), pos, new Vector2(250, 70), c);
        var btn = b.gameObject.AddComponent<UnityEngine.UI.Button>();
        btn.onClick.AddListener(act);
        Label(b, text, 26, Color.white, TextAnchor.MiddleCenter);
    }

    // الغرض: يُوضَع عنصر الواجهة فوق نقطة في المشهد.
    void PlaceAt(RectTransform rt, Vector3 world)
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 sp = cam.WorldToScreenPoint(world);
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out local);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = local;
    }

    // الغرض: تُصنَع لوحة ملوّنة.
    RectTransform Panel(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = g.GetComponent<Image>();
        img.sprite = round;
        img.type = Image.Type.Sliced;
        img.color = c;
        return rt;
    }

    // الغرض: تُصنَع صورة.
    Image Img(RectTransform parent, Sprite s, Color c)
    {
        var g = new GameObject("Image", typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        var img = g.GetComponent<Image>();
        img.sprite = s;
        img.color = c;
        img.preserveAspect = true;
        return img;
    }

    // الغرض: يُصنَع نص.
    Text Label(RectTransform parent, string text, int size, Color c, TextAnchor align)
    {
        var g = new GameObject("Text", typeof(RectTransform), typeof(Text));
        var rt = g.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
        var t = g.GetComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = c;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // الغرض: يُرجَع لون كل مكوّن.
    static Color IngColor(Ingredient i)
    {
        switch (i)
        {
            case Ingredient.Lettuce: return new Color(0.42f, 0.7f, 0.26f);
            case Ingredient.Tomato: return new Color(0.89f, 0.3f, 0.24f);
            case Ingredient.Meat: return new Color(0.55f, 0.32f, 0.24f);
            case Ingredient.Bun: return new Color(0.8f, 0.56f, 0.3f);
            case Ingredient.Potato: return new Color(0.82f, 0.62f, 0.2f);
            case Ingredient.Coffee: return new Color(0.45f, 0.3f, 0.2f);
            case Ingredient.Matcha: return new Color(0.45f, 0.68f, 0.3f);
            case Ingredient.Milk: return new Color(0.55f, 0.7f, 0.9f);
            case Ingredient.Cereal: return new Color(0.9f, 0.65f, 0.25f);
            case Ingredient.Batter: return new Color(0.88f, 0.6f, 0.32f);
            case Ingredient.Strawberry: return new Color(0.9f, 0.25f, 0.35f);
            default: return new Color(0.95f, 0.72f, 0.1f);
        }
    }

    // الغرض: تُرسَم صورة بزوايا دائرية.
    public static Sprite MakeRounded(int size, int r)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(r - x - 0.5f, x + 0.5f - (size - r)));
                float dy = Mathf.Max(0, Mathf.Max(r - y - 0.5f, y + 0.5f - (size - r)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d + 0.5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
    }

    // الغرض: تُرسَم صورة نجمة.
    public static Sprite MakeStar(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float rad = (i % 2 == 0 ? 0.48f : 0.21f) * size;
            pts[i] = new Vector2(size / 2f + Mathf.Cos(ang) * rad, size / 2f + Mathf.Sin(ang) * rad - size * 0.03f);
        }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sx = 0; sx < 2; sx++)
                    for (int sy = 0; sy < 2; sy++)
                        if (Inside(pts, new Vector2(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f))) hits++;
                tex.SetPixel(x, y, new Color(1, 1, 1, hits / 4f));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // الغرض: يُتحقَّق من وقوع نقطة داخل شكل.
    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool c = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) && (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) c = !c;
        return c;
    }
}
