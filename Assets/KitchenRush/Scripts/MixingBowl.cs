using UnityEngine;

// الغرض: وعاء الخلط: تنحط فيه المكونات الثلاثة، وبعدها تخلطها نينا وتطلع خليط الكيكة.
public class MixingBowl : Station
{
    public float mixTime = 2.5f;
    public Material batterMat;
    public GameObject fillFlour, fillEgg, fillMilk, fillBatter;
    bool flour, egg, milk;
    float progress;

    bool Full { get { return flour && egg && milk; } }

    // الغرض: يُقبَل الطحين والبيض والحليب (كل واحد مرة وحدة).
    public override bool CanPut(KitchenItem i)
    {
        if (item != null || i == null || i is Plate) return false;
        if (i.ingredient == Ingredient.Flour) return !flour;
        if (i.ingredient == Ingredient.Egg) return !egg;
        if (i.ingredient == Ingredient.Milk) return !milk;
        return false;
    }

    // الغرض: تُرجَع رسالة الخطأ.
    public override string RejectReason(KitchenItem i)
    {
        if (item != null) return "Take the batter out first";
        if (i != null && ((i.ingredient == Ingredient.Flour && flour) || (i.ingredient == Ingredient.Egg && egg) || (i.ingredient == Ingredient.Milk && milk))) return "It's already in the bowl";
        return "Cake batter = flour + egg + milk";
    }

    // الغرض: يُضاف المكوّن للوعاء ويختفي من اليد.
    public override void Put(KitchenItem i)
    {
        if (i.ingredient == Ingredient.Flour) flour = true;
        else if (i.ingredient == Ingredient.Egg) egg = true;
        else if (i.ingredient == Ingredient.Milk) milk = true;
        Destroy(i.gameObject);
        KitchenAudio.Play("drop");
        Refresh();
    }

    // الغرض: يُعطى الخليط الجاهز.
    public override KitchenItem Take(ChefController chef)
    {
        var t = base.Take(chef);
        Refresh();
        return t;
    }

    // الغرض: الخلط بالضغط المستمر على Space.
    public override void Work(ChefController chef, float dt)
    {
        if (!Full || item != null) return;
        chef.MarkWorking();
        float before = progress;
        progress += dt / Mathf.Max(0.1f, mixTime);
        if (Mathf.FloorToInt(before * 8f) != Mathf.FloorToInt(progress * 8f)) KitchenAudio.Play("click", 0.6f);
        if (progress < 1f) return;
        progress = 0f;
        flour = egg = milk = false;
        var b = ItemFactory.Create(Ingredient.Batter, batterMat);
        item = b;
        b.PlaceOn(TopPoint());
        KitchenAudio.Play("pickup", 0.7f);
        Refresh();
    }

    // الغرض: يُرجَع التلميح (وش ناقص، أو اخلطي، أو خذي الخليط).
    public override string Hint(ChefController chef)
    {
        var h = chef.held;
        if (item != null) return h == null ? "Batter ready! [E] Take it to the oven" : null;
        if (h == null && Full) return "Hold [Space] to mix";
        if (h != null && CanPut(h)) return "[E] Add it to the bowl";
        if (h == null)
        {
            string need = (flour ? "" : " flour") + (egg ? "" : " egg") + (milk ? "" : " milk");
            return "Bowl needs:" + need;
        }
        return null;
    }

    // الغرض: يُحدَّث شكل الوعاء حسب اللي فيه.
    void Refresh()
    {
        if (fillFlour != null) fillFlour.SetActive(flour);
        if (fillEgg != null) fillEgg.SetActive(egg);
        if (fillMilk != null) fillMilk.SetActive(milk);
        if (fillBatter != null) fillBatter.SetActive(Full);
    }

    void Start() { Refresh(); }

    // الغرض: يُرسَم شريط الخلط.
    void Update()
    {
        if (Full && item == null && progress > 0f) KitchenHUD.Bar(this, TopPoint() + Vector3.up * 0.7f, progress, new Color(0.95f, 0.8f, 0.5f));
    }
}
