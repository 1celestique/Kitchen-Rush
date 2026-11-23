using UnityEngine;

// الغرض من الملف: مقلاة البطاطس في المطعم: تنحط فيها البطاطس المقطعة وتنقلي، وتحترق إذا انتركت.

// الغرض: تُمثَّل المقلاة (نفس الشواية بس للبطاطس).
public class Fryer : Grill
{
    // الغرض: يُسمَح بالبطاطس المقطعة فقط.
    protected override bool Accepts(KitchenItem i) { return i.ingredient == Ingredient.Potato && i.chopped; }
    protected override string Verb { get { return "Fry it"; } }
    protected override string BurntLine { get { return "The fries burnt!"; } }

    // الغرض: تصير البطاطس ذهبية لما تنقلي.
    protected override void MakeCooked() { item.Tint(new Color(1.05f, 0.8f, 0.35f)); }

    // الغرض: تُرجَع رسالة الخطأ.
    public override string RejectReason(KitchenItem i)
    {
        if (item != null) return "The fryer is busy";
        if (i != null && i.burnt) return "It's burnt! Throw it away";
        if (i != null && i.ingredient == Ingredient.Potato && !i.chopped) return "Chop the potato first";
        return "Only chopped potatoes go in the fryer";
    }
}
