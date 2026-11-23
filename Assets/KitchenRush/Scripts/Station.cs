using UnityEngine;

// الغرض من الملف: يُعرَّف الأساس المشترك لكل طاولة أو محطة في المطبخ يُوضَع عليها شيء أو يُؤخَذ منها.

// الغرض: تُمثَّل الطاولة العادية، وتُورَث منها باقي المحطات.
public class Station : MonoBehaviour
{
    public KitchenItem item;
    public float topExtra = 0f;

    // الغرض: يُحدَّد هل يُمكن الأخذ من المحطة.
    public virtual bool CanTake(ChefController chef) { return item != null; }

    // الغرض: يُعطى الشيء الموجود على المحطة وتُفرَّغ.
    public virtual KitchenItem Take(ChefController chef)
    {
        var i = item;
        item = null;
        return i;
    }

    // الغرض: يُحدَّد هل يُمكن وضع الشيء على المحطة.
    public virtual bool CanPut(KitchenItem i) { return item == null; }

    // الغرض: يُوضَع الشيء على سطح المحطة.
    public virtual void Put(KitchenItem i)
    {
        item = i;
        i.transform.SetParent(null);
        i.transform.rotation = Quaternion.identity;
        i.PlaceOn(TopPoint());
    }

    // الغرض: يُدمَج ما في اليد مع ما على المحطة (مكوّن في صحن، أو حليب مع مشروب).
    public virtual bool TryCombine(ChefController chef)
    {
        var h = chef.held;
        if (h == null) return false;
        string why;

        if (item != null && !(h is Plate) && !(item is Plate))
        {
            if (h.ingredient == Ingredient.Milk && item.CanTakeMilk) { item.AddMilk(); Destroy(chef.Release().gameObject); return true; }
            if (item.ingredient == Ingredient.Milk && h.CanTakeMilk) { h.AddMilk(); Destroy(item.gameObject); item = null; return true; }
        }

        var plateHere = item as Plate;
        if (plateHere != null && !(h is Plate))
        {
            if (plateHere.TryAdd(h, out why)) { chef.Release(); return true; }
            if (why != null) { KitchenHUD.Flash(why); return true; }
            return false;
        }

        var held = h as Plate;
        if (held != null && item != null && !(item is Plate))
        {
            if (held.TryAdd(item, out why)) { item = null; return true; }
            if (why != null) KitchenHUD.Flash(why);
            return true;
        }
        return false;
    }

    // الغرض: تُرجَع رسالة الخطأ عند محاولة الوضع في مكان غير مناسب.
    public virtual string RejectReason(KitchenItem i)
    {
        return item != null ? "There's something here already" : "You can't put that here";
    }

    // الغرض: يُنفَّذ العمل على المحطة أثناء الضغط على Space.
    public virtual void Work(ChefController chef, float dt) { }

    // الغرض: يُرجَع التلميح الذي يُعرَض فوق الطبّاخة.
    public virtual string Hint(ChefController chef)
    {
        var h = chef.held;
        if (h != null && item != null && !(h is Plate) && !(item is Plate))
            if ((h.ingredient == Ingredient.Milk && item.CanTakeMilk) || (item.ingredient == Ingredient.Milk && h.CanTakeMilk)) return "[E] Add the milk";
        return null;
    }

    // الغرض: تُحسَب نقطة سطح المحطة لوضع الأشياء عليها.
    public Vector3 TopPoint()
    {
        var c = GetComponent<Collider>();
        if (c != null)
        {
            var b = c.bounds;
            return new Vector3(b.center.x, b.max.y + topExtra, b.center.z);
        }
        return transform.position + Vector3.up * (1f + topExtra);
    }
}
