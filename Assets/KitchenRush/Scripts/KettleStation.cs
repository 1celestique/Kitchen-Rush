using UnityEngine;

// الغرض: الغلاية: تُصب موية حارة على وعاء الماتشا.
public class KettleStation : ChopStation
{
    public override bool CanPut(KitchenItem i) { return item == null && i != null && !(i is Plate) && i.ingredient == Ingredient.Matcha && !i.water; }
    public override string RejectReason(KitchenItem i)
    {
        if (item != null) return "The kettle is busy";
        if (i != null && i.ingredient == Ingredient.Matcha) return "It already has hot water";
        return "Only matcha needs hot water";
    }
    public override bool CanChop { get { return item != null && item.ingredient == Ingredient.Matcha && !item.water; } }
    protected override Color BarColor { get { return new Color(0.55f, 0.75f, 0.95f); } }
    protected override string WorkSound { get { return "click"; } }
    protected override void OnDone() { item.water = true; }
    public override string Hint(ChefController chef)
    {
        var h = chef.held;
        if (item == null && h != null && h.ingredient == Ingredient.Matcha && !h.water) return "[E] Put the matcha bowl";
        if (h == null && CanChop) return "Hold [Space] to pour hot water";
        if (item != null && item.water) return "Hot water added! [E] Take it";
        return null;
    }
}
