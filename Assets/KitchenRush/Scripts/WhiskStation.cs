using UnityEngine;

// الغرض: المخفقة الخشب: تُخفَق الماتشا بعد الموية.
public class WhiskStation : ChopStation
{
    public override bool CanPut(KitchenItem i) { return item == null && i != null && !(i is Plate) && i.ingredient == Ingredient.Matcha && !i.chopped; }
    public override string RejectReason(KitchenItem i)
    {
        if (item != null) return "The whisk is busy";
        if (i != null && i.ingredient == Ingredient.Matcha) return "It's already whisked!";
        return "Only matcha gets whisked here";
    }
    public override bool CanChop { get { return item != null && item.ingredient == Ingredient.Matcha && item.water && !item.chopped; } }
    protected override Color BarColor { get { return new Color(0.45f, 0.68f, 0.3f); } }
    public override string Hint(ChefController chef)
    {
        var h = chef.held;
        if (item == null && h != null && h.ingredient == Ingredient.Matcha && !h.chopped) return h.water ? "[E] Put it to whisk" : "Pour hot water at the kettle first";
        if (h == null && CanChop) return "Hold [Space] to whisk";
        if (item != null && !item.water) return "Needs hot water from the kettle first";
        if (item != null && item.chopped) return "Whisked! [E] Take it";
        return null;
    }
}
