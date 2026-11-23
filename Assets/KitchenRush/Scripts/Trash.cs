using UnityEngine;

// الغرض من الملف: يُتخلَّص فيها من الأشياء غير المرغوبة.

// الغرض: تُمثَّل الزبالة.
public class Trash : Station
{
    // الغرض: يُمنَع الأخذ منها.
    public override bool CanTake(ChefController chef) { return false; }

    // الغرض: يُسمَح برمي أي شيء.
    public override bool CanPut(KitchenItem i) { return true; }

    // الغرض: يُفرَّغ الصحن ويبقى في اليد.
    public override bool TryCombine(ChefController chef)
    {
        var plate = chef.held as Plate;
        if (plate == null) return false;
        plate.Clear();
        KitchenAudio.Play("drop");
        return true;
    }

    // الغرض: يُحذَف الشيء.
    public override void Put(KitchenItem i)
    {
        if (i != null) Destroy(i.gameObject);
        KitchenAudio.Play("drop");
    }
}
