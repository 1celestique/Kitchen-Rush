using UnityEngine;

// الغرض من الملف: تُحضَّر القهوة والماتشا في المكينة.

// الغرض: تُمثَّل مكينة القهوة والماتشا (مبنية على فكرة لوح التقطيع).
public class BrewStation : ChopStation
{
    // الغرض: يُسمَح بوضع القهوة أو الماتشا غير المُحضَّرة فقط.
    public override bool CanPut(KitchenItem i) { return item == null && i != null && !(i is Plate) && i.ingredient == Ingredient.Coffee && !i.chopped; }

    // الغرض: تُرجَع رسالة الخطأ عند وضع شيء آخر.
    public override string RejectReason(KitchenItem i)
    {
        if (item != null) return "The machine is busy";
        if (i != null && i.Brewable && i.chopped) return "It's already ready!";
        if (i != null && i.ingredient == Ingredient.Matcha) return i.water ? "Whisk it with the bamboo whisk!" : "Pour hot water from the kettle first";
        return "Only coffee goes in the machine";
    }

    // الغرض: يُحدَّد هل يوجد مشروب جاهز للتحضير.
    public override bool CanChop { get { return item != null && !(item is Plate) && item.ingredient == Ingredient.Coffee && !item.chopped; } }

    // الغرض: يُحدَّد لون شريط التحضير.
    protected override Color BarColor { get { return new Color(0.6f, 0.4f, 0.25f); } }

    // الغرض: يُحدَّد صوت المكينة.
    protected override string WorkSound { get { return "click"; } }

    // الغرض: يُرجَع تلميح المكينة.
    public override string Hint(ChefController chef)
    {
        var h = chef.held;
        if (item == null && h != null && !(h is Plate) && h.ingredient == Ingredient.Coffee && !h.chopped) return "[E] Put it in the machine";
        if (chef.held == null && CanChop) return "Hold [Space] to brew";
        if (item != null && item.chopped && h != null && h.ingredient == Ingredient.Milk && item.CanTakeMilk) return "[E] Add the milk";
        if (item != null && item.chopped) return "Ready! [E] Take it";
        return null;
    }
}
