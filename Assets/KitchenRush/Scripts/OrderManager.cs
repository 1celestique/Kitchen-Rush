using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// الغرض من الملف: تُدار المرحلة: الطلبات والوقت والنقاط والنجوم ونهاية المرحلة.

// الغرض: تُمثَّل الوصفة (اسم ونقاط ومكوّنات).
[System.Serializable]
public class Recipe
{
    public string name;
    public int points;
    public Ingredient[] parts;

    // الغرض: تُنشأ وصفة فارغة.
    public Recipe() { }

    // الغرض: تُنشأ وصفة بمكوّناتها.
    public Recipe(string n, int p, params Ingredient[] i) { name = n; points = p; parts = i; }
}

// الغرض: يُمثَّل الطلب الواحد ووقت صبره.
public class Order
{
    public Recipe recipe;
    public float timeLeft;
    public float patience;
    public bool hurry;
    public string who;
    public int id;
    // الطلب يبدأ (تطلع تذكرته ويمشي وقته) لما يوصل الزبون للشباك
    public bool arrived = true;
    public float waitT;
    // انعطى طبق غلط وزعل
    public bool angry;
}

// الغرض: يُمثَّل مدير المرحلة.
public class OrderManager : MonoBehaviour
{
    public static OrderManager Instance;

    [Header("المرحلة")]
    public string levelTitle = "LEVEL 1 · NINA'S KITCHEN";
    public float levelTime = 180f;
    public float patience = 60f;
    public int maxOrders = 1;
    public float firstOrderDelay = 2f;
    public float nextOrderDelay = 4f;
    public int[] starScores = { 60, 100, 140 };

    [Header("بطاقة القصة أول المرحلة (Enter يبدأ)")]
    public bool showChapter = true;
    public string chapterLabel = "CHAPTER 1";
    public string chapterTitle = "Dinner for Mom";
    [TextArea(3, 6)]
    public string chapterText = "Nina has always dreamed of opening her own restaurant one day.\nTonight, Mom asked her to cook dinner for the family.\nIt's her first real test in the kitchen!";

    [Header("القصة: كلام تحت الشاشة قبل ما تبدأ الطلبات (Enter يسرّعها)")]
    public string speaker = "Nina";
    public string[] introCaptions =
    {
        "Mom asked me to make her something tonight!",
        "Okay... deep breath. One dish at a time.",
        "Mom is waiting at the dining table.",
        "Tip: Each order shows its steps. Press [H] any time to open the recipe book.",
    };
    public string firstServeLine = "Mom loves it!";
    public string missedLine = "Oops... I was too slow.";
    public string hurryLine = "Hurry, dinner time is almost over!";
    public bool introDone;
    bool saidFirst, saidHurry;

    [Header("الأطباق في هالمرحلة")]
    public bool salad = true;
    public bool cheeseSalad = false;
    public bool sandwich = false;
    public bool burger = false;
    public bool cheeseburger = false;
    public bool fries = false;

    [Header("أطباق المرحلة بالاسم (تُعبّأ من LevelData)")]
    public string[] recipeNames;

    [Header("تحدي ساعة الذروة: الطلبات أسرع بضعف في آخر 60 ثانية")]
    public bool rushHour;
    bool rushStarted;

    [Header("تحدي الزبون المستعجل: بعض الطلبات صبرها نص الوقت ونقاطها ضعف")]
    public bool hurryGuests;
    bool saidHurryGuest;

    [Header("وجبة الأم (المرحلة ١): طلب ورا طلب، وتخلص المرحلة لما تخلص الوجبة")]
    public bool mealMode = false;
    public float[] starTimes = { 100f, 160f };
    public string mealName;
    readonly List<Recipe> mealQueue = new List<Recipe>();
    public float elapsed;
    float endT;
    [Tooltip("طلبات محددة بالترتيب (مراحل البيت): الوجبة تخلص لما يخلصون")]
    public string[] fixedMeal;
    public string[] mealWho;
    public string mealDoneWho = "Mom";
    public string mealDoneLine = "Everything was perfect, Nina! I'm so proud of you!";
    int mealIndex;

    [Header("مجسمات الأطباق الجاهزة (Food Kit)")]
    public string[] dishNames;
    public GameObject[] dishModels;

    [Header("الطبق الغلط: ينقبل بس الزبون يزعل وتنقص النقاط")]
    public int wrongPenalty = 15;
    public float wrongMealPenalty = 15f;
    public int mistakes;
    int nextId = 1;
    CustomerQueue queue;
    readonly HashSet<int> servedIds = new HashSet<int>();
    string lastOrdersSync = "";
    static readonly string[] AngryLines = { "This is NOT what I ordered!", "Hey! That's the wrong dish!", "Ugh... I wanted something else!" };
    static readonly string[] ScoldLines = { "Nina, that's not what I asked for!", "Hmm... that's the wrong dish, sweetie.", "Wrong one! Try again, Nina." };

    bool HasGuests { get { return queue != null && queue.customers != null && queue.customers.Length > 0; } }
    bool TeamClient { get { return !mealMode && NetPlayer.TeamActive && !NetPlayer.IsHostPlayer; } }
    bool TeamHost { get { return !mealMode && NetPlayer.TeamActive && NetPlayer.IsHostPlayer; } }

    [Header("النقاط")]
    public int missedPenalty = 10;
    public int maxSpeedBonus = 10;

    [Header("للتجربة")]
    public int score;
    public float timeLeft;
    public bool ended;

    public readonly List<Order> orders = new List<Order>();
    readonly List<Recipe> menu = new List<Recipe>();
    float spawnT;

    public static readonly Recipe Salad = new Recipe("SALAD", 20, Ingredient.Lettuce, Ingredient.Tomato);
    public static readonly Recipe Burger = new Recipe("BURGER", 35, Ingredient.Bun, Ingredient.Meat, Ingredient.Lettuce);
    public static readonly Recipe Cheeseburger = new Recipe("CHEESEBURGER", 50, Ingredient.Bun, Ingredient.Meat, Ingredient.Cheese, Ingredient.Lettuce);
    public static readonly Recipe Fries = new Recipe("FRIES", 25, Ingredient.Potato);
    public static readonly Recipe CheeseSalad = new Recipe("CHEESE SALAD", 30, Ingredient.Lettuce, Ingredient.Tomato, Ingredient.Cheese);
    public static readonly Recipe Sandwich = new Recipe("SANDWICH", 30, Ingredient.Bun, Ingredient.Cheese, Ingredient.Tomato);
    public static readonly Recipe Coffee = new Recipe("COFFEE", 20, Ingredient.Coffee);
    public static readonly Recipe CafeLatte = new Recipe("CAFE LATTE", 35, Ingredient.Coffee, Ingredient.Milk);
    public static readonly Recipe MatchaLatte = new Recipe("MATCHA LATTE", 30, Ingredient.Matcha, Ingredient.Milk);
    public static readonly Recipe Cornflakes = new Recipe("CORNFLAKES", 20, Ingredient.Cereal, Ingredient.Milk);
    public static readonly Recipe BirthdayCake = new Recipe("BIRTHDAY CAKE", 80, Ingredient.Batter, Ingredient.Strawberry);

    public static readonly Recipe[] All = { Salad, CheeseSalad, Sandwich, Burger, Cheeseburger, Fries, Coffee, MatchaLatte, Cornflakes, BirthdayCake, CafeLatte };
    public Recipe[] AllRecipes { get { return All; } }

    static readonly string[] MealNames = { "Coffee & Cereal", "Matcha Night", "Fresh Greens", "Cozy Dinner" };
    static readonly Recipe[][] Meals =
    {
        new[] { Coffee, Cornflakes },
        new[] { MatchaLatte, Sandwich },
        new[] { Salad, CheeseSalad },
        new[] { Sandwich, Salad, Coffee },
    };

    // الغرض: يُرجَع موديل الطبق الجاهز.
    public GameObject DishModel(string recipeName)
    {
        if (recipeName == "CAFE LATTE") recipeName = "COFFEE";
        if (dishNames == null || dishModels == null) return null;
        for (int i = 0; i < dishNames.Length && i < dishModels.Length; i++)
            if (dishNames[i] == recipeName) return dishModels[i];
        return null;
    }

    public List<Recipe> Menu { get { return menu; } }

    // الغرض: يُحفَظ المدير ليُوصَل إليه من أي مكان.
    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        LevelData.Apply(this);
    }

    // الغرض: تُجهَّز المرحلة والواجهة وبطاقة الفصل.
    void Start()
    {
        if (salad) menu.Add(Salad);
        if (cheeseSalad) menu.Add(CheeseSalad);
        if (sandwich) menu.Add(Sandwich);
        if (burger) menu.Add(Burger);
        if (cheeseburger) menu.Add(Cheeseburger);
        if (fries) menu.Add(Fries);
        if (recipeNames != null && recipeNames.Length > 0)
        {
            menu.Clear();
            foreach (var n in recipeNames)
                foreach (var r in All) if (r.name == n && !menu.Contains(r)) menu.Add(r);
        }
        if (menu.Count == 0) menu.Add(Salad);
        if (mealMode && fixedMeal != null && fixedMeal.Length > 0)
        {
            foreach (var n in fixedMeal)
                foreach (var r in All) if (r.name == n) { mealQueue.Add(r); break; }
            menu.Clear();
            foreach (var r in mealQueue) if (!menu.Contains(r)) menu.Add(r);
        }
        else if (mealMode)
        {
            int last = PlayerPrefs.GetInt("LastMeal", -1);
            int pick = Random.Range(0, Meals.Length);
            if (Meals.Length > 1 && pick == last) pick = (pick + 1) % Meals.Length;
            PlayerPrefs.SetInt("LastMeal", pick);
            mealName = MealNames[pick];
            mealQueue.AddRange(Meals[pick]);
            menu.Clear();
            foreach (var r in mealQueue) if (!menu.Contains(r)) menu.Add(r);
            var names = new List<string>();
            foreach (var r in mealQueue) names.Add(Nice(r.name));
            string list = names.Count > 1 ? string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()) + " and " + names[names.Count - 1] : names[0];
            var lines = new List<string>(introCaptions);
            lines.Insert(Mathf.Min(2, lines.Count), "Tonight Mom wants: " + list + ".");
            introCaptions = lines.ToArray();
            levelTitle = levelTitle + "  ·  " + mealName.ToUpper();
        }
        // وجبة الأم وقتها يعد من صفر، فما نبي يطلع 03:00 قبل البداية
        timeLeft = mealMode ? 0f : levelTime;
        spawnT = firstOrderDelay;
        queue = FindAnyObjectByType<CustomerQueue>();
        KitchenHUD.Ensure(this);
        KitchenAudio.Music("music");
        if (showChapter) KitchenHUD.ShowCard(chapterLabel, chapterTitle, chapterText);
        foreach (var line in introCaptions)
        {
            if (line.StartsWith("Tip:")) KitchenHUD.Caption("", line, 3f);
            else KitchenHUD.Caption(speaker, line);
        }
    }

    // الغرض: يُحدَّث الوقت والطلبات وتُقرَأ أزرار الإيقاف والوصفات.
    void Update()
    {
        // وقت الإعلان اللعبة واقفة
        if (Ads.Busy) return;
        // أونلاين: النقاط والوقت مشتركين للفريق كله
        if (NetPlayer.TeamActive && !mealMode && SyncTeam()) return;
        var k = Keyboard.current;
        if (!ended && !KitchenHUD.CardOpen && ((k != null && k.escapeKey.wasPressedThisFrame) || Pad.Pause))
        {
            if (KitchenHUD.BookOpen) KitchenHUD.ToggleBook(this);
            else KitchenHUD.TogglePause(this);
            return;
        }
        if (KitchenHUD.Paused) return;
        if (!ended && !KitchenHUD.CardOpen && ((k != null && k.hKey.wasPressedThisFrame) || Pad.Book)) KitchenHUD.ToggleBook(this);
        if (KitchenHUD.BookOpen || KitchenHUD.CardOpen) return;
        if (ended)
        {
            if (Time.frameCount - KitchenHUD.CardClosedFrame <= 2) return;
            if ((k != null && k.rKey.wasPressedThisFrame) || Pad.Retry) Retry();
            if (k != null && (k.enterKey.wasPressedThisFrame || k.nKey.wasPressedThisFrame)) Next();
            if ((k != null && k.escapeKey.wasPressedThisFrame) || Pad.Back) GoToMenu();
            return;
        }

        if (!introDone)
        {
            if (KitchenHUD.CaptionsBusy) return;
            introDone = true;
            if (NetPlayer.TeamActive) KitchenHUD.Flash("TEAM MODE  ·  shared orders, shared score!", new Color(0.55f, 0.85f, 1f));
        }

        if (Application.isEditor && k != null && k.f9Key.wasPressedThisFrame) DemoDirector.BeginLevel();
        // F3 بالمحرر: الوقت يخلص على طول (لتجربة إعلان المكافأة)
        if (Application.isEditor && k != null && k.f3Key.wasPressedThisFrame && !mealMode) timeLeft = Mathf.Min(timeLeft, 2f);
        // F4 بالمحرر: تطلع/تختفي أزرار اللمس عشان نجربها بالماوس
        if (Application.isEditor && k != null && k.f4Key.wasPressedThisFrame)
        {
            TouchControls.ForceShow = !TouchControls.ForceShow;
            if (TouchControls.ForceShow) TouchControls.Ensure();
            else if (TouchControls.I != null) Destroy(TouchControls.I.gameObject);
        }
        // للتجربة بالمحرر بس: F10 يسلّم أول طلب صح، F11 يسلّم طبق غلط
        if (Application.isEditor && k != null && (k.f10Key.wasPressedThisFrame || k.f11Key.wasPressedThisFrame))
        {
            bool good = k.f10Key.wasPressedThisFrame;
            var first = orders.Find(o => o.arrived);
            if (first != null) Deliver(r => good && r == first.recipe);
        }
        if (Application.isEditor && k != null && k.f6Key.wasPressedThisFrame && LevelData.HasNext) { LevelData.Play(LevelData.Current + 1); return; }

        if (Application.isEditor && k != null && k.f7Key.wasPressedThisFrame)
        {
            score = starScores[starScores.Length - 1];
            if (mealMode) { mealQueue.Clear(); orders.Clear(); elapsed = 0f; }
            End();
            return;
        }

        float dt = Time.deltaTime;
        if (mealMode) { UpdateMeal(dt); return; }
        if (TeamClient)
        {
            // اللاعبة الثانية: الطلبات والوقت جايين من صاحبة الغرفة، بس نمشي العداد بنعومة
            foreach (var o in orders) if (o.arrived) o.timeLeft = Mathf.Max(0f, o.timeLeft - dt);
            return;
        }
        timeLeft -= dt;
        if (rushHour && !rushStarted && timeLeft <= 60f)
        {
            rushStarted = true;
            saidHurry = true;
            spawnT = Mathf.Min(spawnT, 1f);
            KitchenHUD.Flash("RUSH HOUR!  Orders come faster", new Color(1f, 0.75f, 0.3f));
            KitchenAudio.Play("ding", 0.8f);
            KitchenHUD.Caption(speaker, hurryLine, 1.8f);
            if (TeamHost) NetPlayer.Broadcast(NetPlayer.LocalId, "RUSH HOUR!  Orders come faster", true);
        }
        if (!saidHurry && timeLeft < 30f) { saidHurry = true; KitchenHUD.Caption(speaker, hurryLine, 1.8f); }
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            // إعلان بمكافأة: مرة وحدة بكل مرحلة "شوفي إعلان وخذي وقت زيادة"
            if (!continueUsed && Ads.CanOfferContinue)
            {
                continueUsed = true;
                Ads.OfferContinue(ok =>
                {
                    if (ok) { timeLeft = AdsConfig.Get().continueExtraSeconds; saidHurry = false; KitchenHUD.Flash("+" + AdsConfig.Get().continueExtraSeconds + " SECONDS!", new Color(0.5f, 1f, 0.7f)); }
                    else End();
                });
                return;
            }
            End();
            return;
        }

        for (int i = orders.Count - 1; i >= 0; i--)
        {
            var o = orders[i];
            if (!o.arrived)
            {
                // الزبون لسا يمشي للشباك (ولو علق لأي سبب نبدأ الطلب بعد شوي)
                o.waitT += dt;
                if (o.waitT > 9f) Arrive(o);
                continue;
            }
            o.timeLeft -= dt;
            if (o.timeLeft <= 0f)
            {
                orders.RemoveAt(i);
                score = Mathf.Max(0, score - missedPenalty);
                KitchenHUD.Flash("Order missed! -" + missedPenalty, new Color(1f, 0.45f, 0.4f));
                KitchenAudio.Play("wrong");
                if (!KitchenHUD.CaptionsBusy) KitchenHUD.Caption(speaker, missedLine, 1.6f);
                if (TeamHost) NetPlayer.Broadcast(NetPlayer.LocalId, "Order missed! -" + missedPenalty, false);
                spawnT = Mathf.Max(spawnT, 1.5f);
            }
        }

        if (orders.Count < maxOrders)
        {
            spawnT -= dt;
            if (spawnT <= 0f)
            {
                var r = menu[Random.Range(0, menu.Count)];
                bool hurry = hurryGuests && Random.value < 0.3f;
                float p = hurry ? patience * 0.5f : patience;
                NewOrder(r, p, hurry, null);
                spawnT = rushStarted ? nextOrderDelay * 0.5f : nextOrderDelay;
            }
        }
    }

    // الغرض: طلب جديد. لو فيه زباين، الطلب يستنى لين يوصل الزبون للشباك.
    Order NewOrder(Recipe r, float p, bool hurry, string who)
    {
        var o = new Order { recipe = r, timeLeft = p, patience = p, hurry = hurry, who = who, id = nextId++ };
        o.arrived = !HasGuests;
        orders.Add(o);
        if (o.arrived) OnArrive(o);
        return o;
    }

    // الغرض: الزبون وصل للشباك: تطلع التذكرة ويبدأ الوقت.
    public void Arrive(Order o)
    {
        if (o == null || o.arrived) return;
        o.arrived = true;
        OnArrive(o);
    }

    void OnArrive(Order o)
    {
        KitchenAudio.Play("ding", 0.5f);
        if (!o.hurry) return;
        KitchenHUD.Flash("HURRY GUEST!  Double points", new Color(1f, 0.55f, 0.35f));
        if (!saidHurryGuest) { saidHurryGuest = true; KitchenHUD.Caption(speaker, "That guest is in a hurry... serve them first!", 1.8f); }
    }

    // الغرض: تُدار وجبة الأم في المرحلة الأولى.
    void UpdateMeal(float dt)
    {
        elapsed += dt;
        timeLeft = elapsed;
        if (orders.Count == 0 && mealQueue.Count == 0) { endT += dt; if (endT > 2.2f) End(); return; }
        if (orders.Count < Mathf.Max(1, maxOrders) && mealQueue.Count > 0)
        {
            spawnT -= dt;
            if (spawnT <= 0f)
            {
                var r = mealQueue[0];
                mealQueue.RemoveAt(0);
                string w = mealWho != null && mealWho.Length > 0 ? mealWho[mealIndex % mealWho.Length] : null;
                mealIndex++;
                NewOrder(r, 1f, false, w);
                spawnT = nextOrderDelay;
            }
        }
    }

    // الغرض: أونلاين: صاحبة الغرفة ترسل كل شي (النقاط، الوقت، الطلبات)، والباقي ياخذونه منها. يرجع true لو المرحلة خلصت هالفريم.
    bool SyncTeam()
    {
        if (NetPlayer.IsHostPlayer)
        {
            NetPlayer.HostTick(score, timeLeft, ended, OrdersString());
            return false;
        }
        score = NetPlayer.TeamScore;
        if (ended) return false;
        float t = NetPlayer.TeamTime;
        if (t >= 0f) timeLeft = t;
        ApplyOrders(NetPlayer.TeamOrders);
        if (NetPlayer.TeamEnded || (t >= 0f && t <= 0.01f))
        {
            timeLeft = 0f;
            End();
            return true;
        }
        return false;
    }

    // الغرض: الطلبات كنص قصير ينرسل للكل: رقم،وصفة،مستعجل،وصل،وقت،صبر;
    string OrdersString()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var o in orders)
            sb.Append(o.id).Append(',').Append(System.Array.IndexOf(All, o.recipe)).Append(',').Append(o.hurry ? 1 : 0).Append(',')
              .Append(o.arrived ? 1 : 0).Append(',').Append(Mathf.CeilToInt(o.timeLeft)).Append(',').Append(Mathf.RoundToInt(o.patience)).Append(';');
        return sb.ToString();
    }

    // الغرض: اللاعبة الثانية تحدّث طلباتها من صاحبة الغرفة (نفس الطلبات ونفس الزباين عند الكل).
    void ApplyOrders(string s)
    {
        if (s == null || s == lastOrdersSync) return;
        lastOrdersSync = s;
        var seen = new HashSet<int>();
        foreach (var part in s.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries))
        {
            var f = part.Split(',');
            if (f.Length < 6) continue;
            int id, ri, hu, ar, tl, pa;
            if (!int.TryParse(f[0], out id) || !int.TryParse(f[1], out ri) || !int.TryParse(f[2], out hu) || !int.TryParse(f[3], out ar) || !int.TryParse(f[4], out tl) || !int.TryParse(f[5], out pa)) continue;
            if (ri < 0 || ri >= All.Length) continue;
            seen.Add(id);
            if (servedIds.Contains(id)) continue;
            var o = orders.Find(x => x.id == id);
            if (o == null)
            {
                o = new Order { id = id, recipe = All[ri], hurry = hu == 1, patience = Mathf.Max(1, pa), timeLeft = tl, arrived = false };
                orders.Add(o);
            }
            o.timeLeft = tl;
            o.patience = Mathf.Max(1f, pa);
            if (ar == 1) Arrive(o);
        }
        for (int i = orders.Count - 1; i >= 0; i--)
            if (!seen.Contains(orders[i].id)) orders.RemoveAt(i);
        servedIds.RemoveWhere(id => !seen.Contains(id));
    }

    // الغرض: صاحبة الغرفة تستلم تسليم من لاعبة ثانية.
    public void HostServe(int id, bool ok, ulong who)
    {
        if (ended) return;
        var o = orders.Find(x => x.id == id);
        if (o == null) return;
        Apply(o, ok, who, false);
    }

    // الغرض: يُنسَّق الاسم للعرض.
    static string Nice(string n)
    {
        n = n.ToLower();
        return char.ToUpper(n[0]) + n.Substring(1);
    }

    // الغرض: يُرجَع عدد الأطباق المتبقية.
    public int MealLeft { get { return mealQueue.Count + orders.Count; } }

    // الغرض: يُسلَّم الصحن.
    public bool Deliver(Plate p) { return Deliver(r => p.Matches(r)); }

    // الغرض: يُسلَّم المشروب.
    public bool DeliverDrink(KitchenItem d) { return Deliver(r => d.MatchesDrink(r)); }

    // الغرض: يُبحَث عن طلب مطابق. لو الطبق غلط ينعطى لأول زبون واقف، ويزعل وتنقص النقاط.
    bool Deliver(System.Func<Recipe, bool> match)
    {
        if (ended) return false;
        Order hit = null, first = null;
        foreach (var o in orders)
        {
            if (!o.arrived) continue;
            if (first == null) first = o;
            if (hit == null && match(o.recipe)) hit = o;
        }
        if (hit == null && first == null) return false;   // ما فيه أحد واقف ينتظر
        var target = hit ?? first;
        bool ok = hit != null;
        if (TeamClient)
        {
            // نشيله عندي على طول، وصاحبة الغرفة تحسب النقاط للكل
            servedIds.Add(target.id);
            if (!ok) target.angry = true;
            orders.Remove(target);
            NetPlayer.SendServe(target.id, ok);
            if (!ok) mistakes++;
            Feedback(target, ok, ok ? Gain(target) : wrongPenalty);
            return true;
        }
        Apply(target, ok, NetPlayer.LocalId, true);
        return true;
    }

    // الغرض: نقاط الطلب الصح (أسرع = أكثر).
    int Gain(Order o)
    {
        int bonus = Mathf.CeilToInt(maxSpeedBonus * Mathf.Clamp01(o.timeLeft / Mathf.Max(0.01f, o.patience)));
        return o.recipe.points * (o.hurry ? 2 : 1) + bonus;
    }

    // الغرض: يُحسَب التسليم (صح أو غلط) ويُعلَن للفريق.
    void Apply(Order o, bool ok, ulong who, bool local)
    {
        if (ok)
        {
            int gain = Gain(o);
            score += gain;
            orders.Remove(o);
            spawnT = Mathf.Min(spawnT, 2f);
            if (local) Feedback(o, true, gain);
            if (TeamHost) NetPlayer.Broadcast(who, "Player " + NetPlayer.NumberOf(who) + " served " + o.recipe.name + "  +" + gain, true);
            return;
        }
        mistakes++;
        if (mealMode) elapsed += wrongMealPenalty;
        else
        {
            o.angry = true;
            orders.Remove(o);
            score = Mathf.Max(0, score - wrongPenalty);
            spawnT = Mathf.Min(spawnT, 2f);
        }
        if (local) Feedback(o, false, wrongPenalty);
        if (TeamHost) NetPlayer.Broadcast(who, "Player " + NetPlayer.NumberOf(who) + " gave a wrong dish!  -" + wrongPenalty, false);
    }

    // الغرض: الكلام والصوت بعد التسليم.
    void Feedback(Order o, bool ok, int amount)
    {
        if (ok)
        {
            KitchenHUD.Flash(o.recipe.name + "  +" + amount, new Color(0.6f, 1f, 0.5f));
            KitchenAudio.Play("serve");
            if (!saidFirst) { saidFirst = true; KitchenHUD.Caption(speaker, firstServeLine, 1.8f); }
            if (mealMode && MealLeft > 0) KitchenHUD.Caption(o.who != null ? o.who : "Mom", Thanks[Random.Range(0, Thanks.Length)], 1.6f);
            if (mealMode && MealLeft == 0) KitchenHUD.Caption(mealDoneWho, mealDoneLine, 2.2f);
            return;
        }
        KitchenAudio.Play("wrong");
        if (mealMode)
        {
            KitchenHUD.Flash("Wrong dish!  +" + Mathf.RoundToInt(wrongMealPenalty) + "s", new Color(1f, 0.45f, 0.4f));
            KitchenHUD.Caption(o.who != null ? o.who : "Mom", ScoldLines[Random.Range(0, ScoldLines.Length)], 2f);
        }
        else
        {
            KitchenHUD.Flash("Wrong dish! The customer is angry  -" + amount, new Color(1f, 0.45f, 0.4f));
            KitchenHUD.Caption("Customer", AngryLines[Random.Range(0, AngryLines.Length)], 2f);
        }
    }

    static readonly string[] Thanks = { "Mmm, that's delicious!", "Just how I like it!", "Thank you, sweetie!" };

    // الغرض: يُحسَب عدد النجوم.
    public int Stars
    {
        get
        {
            if (mealMode)
            {
                if (!ended && MealLeft > 0) return 0;
                int st = 1;
                foreach (var t in starTimes) if (elapsed <= t) st++;
                return Mathf.Min(3, st);
            }
            int s = 0;
            foreach (var t in starScores) if (score >= t) s++;
            return s;
        }
    }

    // الغرض: تُنهى المرحلة وتُحفَظ النجوم وتُعرَض النتيجة.
    bool continueUsed, adDone;

    void End()
    {
        ended = true;
        Ads.LevelDone();
        orders.Clear();
        bool firstClear = LevelData.Current >= 0 && LevelData.IsChapterFinal && Stars > 0 && LevelData.Stars(LevelData.Current) == 0;
        if (LevelData.Current >= 0 || LevelData.Online >= 0) LevelData.SaveStars(Stars);
        if (firstClear)
        {
            int ch = LevelData.ChapterOf(LevelData.Levels[LevelData.Current].number);
            PlayerPrefs.SetInt("NewChapter", ch + 1);
            PlayerPrefs.Save();
        }
        else
        {
            string key = "Stars_" + SceneManager.GetActiveScene().name;
            if (Stars > PlayerPrefs.GetInt(key, 0)) { PlayerPrefs.SetInt(key, Stars); PlayerPrefs.Save(); }
        }
        if (Stars > 0 && LevelData.Current >= 0 && LevelData.IsChapterFinal && LevelData.ChapterOf(LevelData.Levels[LevelData.Current].number) == 1 && Application.CanStreamedLevelBeLoaded("Birthday"))
        {
            // بعد الكيكة على طول: العائلة تنبسط شوي، وبعدها تبدأ قصة الجدة
            KitchenAudio.Play("serve");
            StartCoroutine(ToBirthday());
            return;
        }
        Time.timeScale = 0f;
        KitchenAudio.Play(Stars > 0 ? "serve" : "wrong");
        KitchenHUD.ShowResults(this);
        if (LevelData.Current >= 0 && LevelData.IsChapterFinal && Stars > 0)
        {
            int ch = LevelData.ChapterOf(LevelData.Levels[LevelData.Current].number);
            KitchenAudio.Play("serve");
            KitchenHUD.ShowCard("CHAPTER " + ch + " COMPLETE", ChapterEndTitle[Mathf.Clamp(ch - 1, 0, 2)], ChapterEndText[Mathf.Clamp(ch - 1, 0, 2)]);
            Time.timeScale = 0f;
        }
    }

    // الغرض: يُنتظَر شوي والعائلة مستانسة، ثم يُفتَح مشهد الجدة.
    System.Collections.IEnumerator ToBirthday()
    {
        yield return new WaitForSecondsRealtime(4f);
        Time.timeScale = 1f;
        SceneManager.LoadScene("Birthday");
    }

    static readonly string[] ChapterEndTitle = { "Grandma's surprise!", "Best Street Food!", "One year of dreams!" };
    static readonly string[] ChapterEndText =
    {
        "Nina's birthday was perfect.\nAfter the cake, Grandma gave Nina the keys\nto her old food truck: \"Your food should reach more people.\"",
        "Nina's truck won Best Street Food at the city festival!\nWith the prize money, she rents a small place downtown...\nHer very own restaurant.",
        "One year ago it was just Mom's kitchen.\nNow the restaurant is full every night.\nNina: \"I really did it. My dream came true.\"",
    };

    // الغرض: تُعاد المرحلة.
    public void Retry()
    {
        if (LevelData.Online >= 0) { OnlineLeave(); return; }
        // إعلان بملء الشاشة لو جا دوره، وبعده نكمل
        if (!adDone && Ads.MaybeInterstitial(() => { adDone = true; Retry(); })) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // الغرض: يُنتقَل للمرحلة التالية.
    public void Next()
    {
        if (LevelData.Online >= 0) { OnlineLeave(); return; }
        if (Stars == 0) { KitchenHUD.Flash("Get at least 1 star to unlock the next level", new Color(1f, 0.6f, 0.5f)); KitchenAudio.Play("wrong"); return; }
        if (!adDone && Ads.MaybeInterstitial(() => { adDone = true; Next(); })) return;
        Time.timeScale = 1f;
        if (LevelData.Current >= 0)
        {
            if (LevelData.IsChapterFinal && LevelData.ChapterOf(LevelData.Levels[LevelData.Current].number) == 1 && Application.CanStreamedLevelBeLoaded("Birthday"))
            { SceneManager.LoadScene("Birthday"); return; }
            if (LevelData.HasNext) LevelData.Play(LevelData.Current + 1);
            else GoToMenu();
            return;
        }
        int i = SceneManager.GetActiveScene().buildIndex + 1;
        if (i > 0 && i < SceneManager.sceneCountInBuildSettings) SceneManager.LoadScene(i);
        else GoToMenu();
    }

    // الغرض: أونلاين: نرجع لغرفة الانتظار، وقبلها إعلان لو جا دوره (بس إذا المرحلة خلصت).
    void OnlineLeave()
    {
        if (ended && !adDone && Ads.MaybeOnlineInterstitial(() => { adDone = true; OnlineSession.BackToLobby(); })) return;
        OnlineSession.BackToLobby();
    }

    // الغرض: يُرجَع للقائمة الرئيسية.
    public void GoToMenu()
    {
        if (LevelData.Online >= 0) { OnlineLeave(); return; }
        if (ended && !adDone && Ads.MaybeInterstitial(() => { adDone = true; GoToMenu(); })) return;
        Time.timeScale = 1f;
        if (SceneManager.sceneCountInBuildSettings > 0 && SceneManager.GetActiveScene().buildIndex != 0) SceneManager.LoadScene(0);
        else Retry();
    }
}
