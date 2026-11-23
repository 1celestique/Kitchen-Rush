using UnityEngine;

// الغرض من الملف: يُقطَّع المكوّن على لوح التقطيع بالضغط المستمر على Space.

// الغرض: يُمثَّل لوح التقطيع.
public class ChopStation : Station
{
    public float chopTime = 2f;
    float progress;
    bool replace;

    // الغرض: يُسمَح بوضع ما يُقطَّع فقط.
    public override bool CanPut(KitchenItem i) { return item == null && i != null && !(i is Plate) && i.Choppable; }

    // الغرض: تُرجَع رسالة الخطأ عند وضع شيء لا يُقطَّع.
    public override string RejectReason(KitchenItem i)
    {
        if (item != null) return "The board is busy";
        return i is Plate ? "Plates don't go on the cutting board" : "You can't chop that!";
    }

    // الغرض: يُعاد التقدّم للصفر عند أخذ المكوّن.
    public override KitchenItem Take(ChefController chef)
    {
        progress = 0f;
        return base.Take(chef);
    }

    // الغرض: يُحدَّد هل يوجد مكوّن جاهز للتقطيع.
    public virtual bool CanChop { get { return item != null && !(item is Plate) && item.Choppable && !item.chopped; } }

    // الغرض: يُحدَّد لون شريط التقدّم.
    protected virtual Color BarColor { get { return new Color(0.46f, 0.69f, 0.25f); } }

    // الغرض: يُحدَّد صوت العمل.
    protected virtual string WorkSound { get { return "chop"; } }

    // الغرض: يُزاد التقدّم ويُشغَّل الصوت، ويُقطَّع المكوّن عند الاكتمال.
    public override void Work(ChefController chef, float dt)
    {
        if (!CanChop) return;
        chef.MarkWorking();
        float before = progress;
        progress += dt / Mathf.Max(0.1f, chopTime);
        if (Mathf.FloorToInt(before * chopTime * 4f) != Mathf.FloorToInt(progress * chopTime * 4f)) KitchenAudio.Play(WorkSound, 0.8f);
        if (progress >= 1f)
        {
            progress = 0f;
            OnDone();
            replace = true;
            KitchenAudio.Play("pickup", 0.6f);
        }
    }

    // الغرض: يُنفَّذ عند اكتمال الشغل (التقطيع يقطّع المكوّن).
    protected virtual void OnDone() { item.SetChopped(); }

    // الغرض: يُرجَع تلميح التقطيع.
    public override string Hint(ChefController chef)
    {
        return chef.held == null && CanChop ? "Hold [Space] to chop" : null;
    }

    // الغرض: يُرسَم شريط التقدّم ويُعاد المكوّن لمكانه بعد تغيّر شكله.
    void Update()
    {
        if (replace && item != null) { item.PlaceOn(TopPoint()); replace = false; }
        if (CanChop && progress > 0f) KitchenHUD.Bar(this, TopPoint() + Vector3.up * 0.7f, progress, BarColor);
    }
}
