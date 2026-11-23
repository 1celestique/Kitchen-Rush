using UnityEngine;

// الغرض من الملف: يُشوى اللحم على الشواية مع مرور الوقت، ويحترق إذا تُرِك.

// الغرض: تُمثَّل الشواية.
public class Grill : Station
{
    public float cookTime = 5f;
    public float burnTime = 8f;
    public Renderer coals;
    public Color hot = new Color(1f, 0.45f, 0.1f);
    public Color idle = new Color(0.35f, 0.12f, 0.05f);

    float t;

    // الغرض: يُسمَح بوضع اللحم غير المحروق فقط.
    public override bool CanPut(KitchenItem i)
    {
        return item == null && i != null && !(i is Plate) && Accepts(i) && !i.burnt;
    }

    // الغرض: يُحدَّد وش ينحط هنا (الشواية: لحم، المقلاة: بطاطس مقطعة).
    protected virtual bool Accepts(KitchenItem i) { return i.ingredient == Ingredient.Meat; }
    protected virtual string Verb { get { return "Grill it"; } }
    protected virtual string BurntLine { get { return "The meat burnt!"; } }

    // الغرض: مكان الأكل وهو ينطبخ (الشواية: فوقها).
    protected virtual Vector3 FoodPoint() { return TopPoint(); }

    // الغرض: يُغيَّر شكل الأكل لما ينضج.
    protected virtual void MakeCooked()
    {
        if (!item.SwapModel(item.processedPrefab, 0.34f)) item.Tint(new Color(0.55f, 0.36f, 0.24f));
    }

    // الغرض: تُرجَع رسالة الخطأ.
    public override string RejectReason(KitchenItem i)
    {
        if (item != null) return "The grill is busy";
        if (i != null && i.burnt) return "It's burnt! Throw it away";
        return "Only meat goes on the grill";
    }

    // الغرض: يُبدأ الشوي عند وضع اللحم.
    public override void Put(KitchenItem i)
    {
        base.Put(i);
        t = i.cooked ? cookTime : 0f;
        KitchenAudio.Play("drop");
    }

    // الغرض: يُوقَف الشوي عند أخذ اللحم.
    public override KitchenItem Take(ChefController chef)
    {
        KitchenAudio.Loop(this, "sizzle", false);
        return base.Take(chef);
    }

    // الغرض: يُوضَع اللحم المشوي في الصحن.
    public override bool TryCombine(ChefController chef)
    {
        bool had = item != null;
        bool r = base.TryCombine(chef);
        if (had && item == null) KitchenAudio.Loop(this, "sizzle", false);
        return r;
    }

    // الغرض: يُرجَع تلميح الشوي.
    public override string Hint(ChefController chef)
    {
        var h = chef.held;
        if (item == null && h != null && !(h is Plate) && Accepts(h) && !h.cooked) return "[E] " + Verb;
        if (item != null && item.cooked && !item.burnt) return h is Plate ? "[E] Put it on the plate" : "Ready! [E] Take it";
        if (item != null && item.burnt) return "Burnt! Throw it away";
        return null;
    }

    // الغرض: يُحسَب وقت الشوي ويُغيَّر الشكل عند النضج أو الاحتراق.
    protected virtual void Update()
    {
        bool cooking = item != null && !item.burnt;
        KitchenAudio.Loop(this, "sizzle", cooking, 0.35f);
        if (coals != null)
        {
            var c = cooking ? hot * (1.6f + Mathf.Sin(Time.time * 6f) * 0.3f) : idle;
            var b = new MaterialPropertyBlock();
            coals.GetPropertyBlock(b);
            b.SetColor("_EmissionColor", c);
            coals.SetPropertyBlock(b);
        }
        if (!cooking) return;

        t += Time.deltaTime;
        Vector3 barPos = TopPoint() + Vector3.up * 0.75f;
        if (!item.cooked)
        {
            KitchenHUD.Bar(this, barPos, t / cookTime, new Color(1f, 0.6f, 0.15f));
            if (t >= cookTime)
            {
                item.cooked = true;
                MakeCooked();
                item.PlaceOn(FoodPoint());
                KitchenAudio.Play("ding");
            }
        }
        else
        {
            float w = (t - cookTime) / burnTime;
            if (w > 0.4f && Mathf.Repeat(Time.time * 4f, 1f) < 0.65f)
                KitchenHUD.Bar(this, barPos, w, new Color(0.9f, 0.2f, 0.15f));
            if (w >= 1f)
            {
                item.burnt = true;
                item.Tint(new Color(0.12f, 0.1f, 0.09f));
                KitchenAudio.Play("burnt");
                KitchenHUD.Flash(BurntLine, new Color(1f, 0.45f, 0.4f));
            }
        }
    }

    // الغرض: يُوقَف صوت التشويح.
    void OnDisable() { KitchenAudio.Loop(this, "sizzle", false); }
}
