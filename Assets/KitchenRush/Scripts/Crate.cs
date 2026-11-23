using UnityEngine;

// الغرض من الملف: يُؤخَذ منه المكوّن بلا نهاية (كبت، صندوق، أو ثلاجة الحليب).

// الغرض: يُمثَّل مصدر المكوّنات.
public class Crate : Station
{
    public Ingredient ingredient;
    public Material itemMaterial;
    public GameObject itemPrefab;
    public GameObject processedPrefab;
    public Transform door;
    public float doorAngle = -100f;
    public bool isFridge;

    float openUntil = -1f;
    float doorT;

    // الغرض: يُسمَح بالأخذ دائماً.
    public override bool CanTake(ChefController chef) { return true; }

    // الغرض: يُمنَع الوضع فوقه.
    public override bool CanPut(KitchenItem i) { return false; }

    // الغرض: تُرجَع رسالة الخطأ عند محاولة الوضع فوقه.
    public override string RejectReason(KitchenItem i)
    {
        if (isFridge) return i != null && i.ingredient == Ingredient.Matcha && !i.chopped ? (i.water ? "Whisk the matcha first!" : "Pour hot water from the kettle first") : "That doesn't go in the fridge";
        return "Put it on an empty counter";
    }

    // الغرض: يُصنَع مكوّن جديد ويُفتَح الباب.
    public override KitchenItem Take(ChefController chef)
    {
        if (item != null) return base.Take(chef);
        Open();
        return ItemFactory.Create(ingredient, itemMaterial, itemPrefab, processedPrefab);
    }

    // الغرض: يُفتَح الباب لفترة قصيرة.
    void Open() { openUntil = Time.time + 0.6f; }

    // الغرض: يُضاف الحليب للمشروب، أو يُوضَع المكوّن مباشرة في الصحن.
    public override bool TryCombine(ChefController chef)
    {
        if (item != null) return base.TryCombine(chef);
        var h = chef.held;
        if (h == null) return false;

        if (ingredient == Ingredient.Milk && !(h is Plate))
        {
            if (h.CanTakeMilk) { Open(); h.AddMilk(); return true; }
            if (h.ingredient == Ingredient.Matcha && !h.chopped) { KitchenHUD.Flash(h.water ? "Whisk the matcha first!" : "Pour hot water from the kettle first"); return true; }
            return false;
        }

        var plate = h as Plate;
        if (plate == null) return false;
        var it = ItemFactory.Create(ingredient, itemMaterial, itemPrefab, processedPrefab);
        string why;
        if (plate.TryAdd(it, out why)) { Open(); return true; }
        Destroy(it.gameObject);
        if (why != null) KitchenHUD.Flash(why);
        return true;
    }

    // الغرض: يُرجَع تلميح ما بداخله.
    public override string Hint(ChefController chef)
    {
        var h = chef.held;
        if (item != null) return base.Hint(chef);
        if (h == null) return "[E] Take " + Name(ingredient);
        if (ingredient == Ingredient.Milk && !(h is Plate) && h.CanTakeMilk) return "[E] Add milk";
        return null;
    }

    // الغرض: يُرجَع اسم المكوّن للتلميح.
    static string Name(Ingredient i)
    {
        switch (i)
        {
            case Ingredient.Coffee: return "a coffee cup";
            case Ingredient.Matcha: return "matcha";
            case Ingredient.Milk: return "milk";
            case Ingredient.Cereal: return "cereal";
            case Ingredient.Bun: return "bread";
            case Ingredient.Flour: return "flour";
            case Ingredient.Egg: return "an egg";
            case Ingredient.Strawberry: return "strawberries";
            default: return i.ToString().ToLower();
        }
    }

    // الغرض: يُحرَّك الباب بنعومة.
    void Update()
    {
        if (door == null) return;
        float target = Time.time < openUntil ? 1f : 0f;
        doorT = Mathf.MoveTowards(doorT, target, Time.deltaTime * 5f);
        float e = doorT * doorT * (3f - 2f * doorT);
        door.localRotation = Quaternion.Euler(0f, doorAngle * e, 0f);
    }
}
