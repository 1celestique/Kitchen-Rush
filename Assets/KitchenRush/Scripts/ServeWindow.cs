using UnityEngine;

// الغرض من الملف: تُسلَّم الطلبات للأم أو للضيوف.

// الغرض: يُمثَّل مكان التسليم.
public class ServeWindow : Station
{
    public string hint = "[E] Serve";

    // الغرض: يُمنَع الأخذ من مكان التسليم.
    public override bool CanTake(ChefController chef) { return false; }

    // الغرض: يُمنَع الوضع العادي (يُسلَّم بالدمج).
    public override bool CanPut(KitchenItem i) { return false; }

    // الغرض: يُسلَّم الصحن أو المشروب ويُحسَب الطلب.
    public override bool TryCombine(ChefController chef)
    {
        var h = chef.held;
        if (h == null) return false;
        var p = h as Plate;
        if (p == null)
        {
            if (h.IsDrink)
            {
                if (!h.Servable)
                {
                    if (h.ingredient == Ingredient.Cereal || h.ingredient == Ingredient.Milk) KitchenHUD.Flash("Add milk from the fridge first");
                    else KitchenHUD.Flash(h.ingredient == Ingredient.Matcha ? (h.water ? "Whisk the matcha first!" : "Pour hot water from the kettle first") : "Brew the coffee first!");
                    return true;
                }
                var om2 = OrderManager.Instance;
                if (om2 != null && om2.DeliverDrink(h)) { chef.Release(); Destroy(h.gameObject); }
                else { KitchenHUD.Flash("No customer is waiting yet"); KitchenAudio.Play("wrong"); }
                return true;
            }
            KitchenHUD.Flash("Put it on a plate first");
            return true;
        }
        if (p.contents.Count == 0) { KitchenHUD.Flash("The plate is empty"); return true; }
        var om = OrderManager.Instance;
        if (om != null && om.Deliver(p))
        {
            chef.Release();
            Destroy(p.gameObject);
        }
        else { KitchenHUD.Flash("No customer is waiting yet"); KitchenAudio.Play("wrong"); }
        return true;
    }

    // الغرض: يُوضَّح ليش الطلب انرفض (مكوّن ني، محروق، أو مكوّنات ما تطابق أي طلب).
    static string WrongReason(Plate p)
    {
        foreach (var c in p.contents)
        {
            if (c == null) continue;
            if (c.burnt) return "Wrong order! Something is burnt";
            if (!c.Ready) return c.Choppable && !c.chopped ? "Wrong order! The " + c.ingredient.ToString().ToLower() + " isn't chopped" : (c.ingredient == Ingredient.Potato ? "Wrong order! The fries aren't fried" : c.ingredient == Ingredient.Batter ? "Wrong order! The cake isn't baked" : "Wrong order! The " + c.ingredient.ToString().ToLower() + " isn't cooked");
        }
        return "Wrong order! Check the ticket";
    }

    // الغرض: يُرجَع تلميح التسليم.
    public override string Hint(ChefController chef)
    {
        var h = chef.held;
        return h != null && (h is Plate || h.Servable) ? hint : null;
    }
}
