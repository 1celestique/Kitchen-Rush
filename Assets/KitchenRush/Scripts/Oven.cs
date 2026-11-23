using UnityEngine;

// الغرض: الفرن: يخبز خليط الكيكة، ويحترق إذا انترك.
public class Oven : Grill
{
    public Transform door, inside;
    float doorT;

    // الغرض: الخليط يدخل داخل الفرن (مو فوقه).
    protected override Vector3 FoodPoint() { return inside != null ? inside.position : TopPoint(); }

    // الغرض: يُوضَع الخليط داخل الفرن.
    public override void Put(KitchenItem i)
    {
        base.Put(i);
        i.PlaceOn(FoodPoint());
    }

    // الغرض: باب الفرن يتسكر وقت الخَبز وينفتح لما تجهز الكيكة.
    protected override void Update()
    {
        base.Update();
        if (door == null) return;
        bool open = item != null && (item.cooked || item.burnt);
        doorT = Mathf.MoveTowards(doorT, open ? 1f : 0f, Time.deltaTime * 3f);
        float e = doorT * doorT * (3f - 2f * doorT);
        door.localRotation = Quaternion.Euler(85f * e, 0f, 0f);
    }

    protected override bool Accepts(KitchenItem i) { return i.ingredient == Ingredient.Batter; }
    protected override string Verb { get { return "Bake it"; } }
    protected override string BurntLine { get { return "The cake burnt!"; } }

    // الغرض: يتحول الخليط لكيكة إسفنجية ذهبية.
    protected override void MakeCooked()
    {
        Transform old = item.transform.childCount > 0 ? item.transform.GetChild(0) : null;
        var m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(m.GetComponent<Collider>());
        m.name = "Model";
        m.transform.SetParent(item.transform, false);
        m.transform.localScale = new Vector3(0.38f, 0.08f, 0.38f);
        var r = m.GetComponent<Renderer>();
        var oldR = old != null ? old.GetComponentInChildren<Renderer>() : null;
        if (oldR != null) r.material = new Material(oldR.sharedMaterial);
        var c = new Color(0.92f, 0.64f, 0.34f);
        if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", c);
        if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", c);
        var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(top.GetComponent<Collider>());
        top.transform.SetParent(m.transform, false);
        top.transform.localPosition = new Vector3(0f, 1f, 0f);
        top.transform.localScale = new Vector3(0.92f, 0.25f, 0.92f);
        var tr = top.GetComponent<Renderer>();
        tr.material = new Material(r.material);
        var cream = new Color(0.99f, 0.95f, 0.9f);
        if (tr.material.HasProperty("_BaseColor")) tr.material.SetColor("_BaseColor", cream);
        if (tr.material.HasProperty("_Color")) tr.material.SetColor("_Color", cream);
        if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
    }

    // الغرض: تُرجَع رسالة الخطأ.
    public override string RejectReason(KitchenItem i)
    {
        if (item != null) return "The oven is busy";
        if (i != null && i.burnt) return "It's burnt! Throw it away";
        if (i != null && (i.ingredient == Ingredient.Flour || i.ingredient == Ingredient.Egg || i.ingredient == Ingredient.Milk)) return "Mix it in the bowl first";
        return "Only cake batter goes in the oven";
    }
}
