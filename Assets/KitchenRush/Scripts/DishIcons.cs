using System.Collections.Generic;
using UnityEngine;

// الغرض من الملف: تُصوَّر صور صغيرة للأطباق (من موديلاتها) عشان تطلع على تذاكر الطلبات.

// الغرض: تُصنَع صورة لكل طبق مرة وحدة وتُحفَظ.
public static class DishIcons
{
    const int Layer = 31;
    const int Size = 160;
    static readonly Dictionary<string, RenderTexture> cache = new Dictionary<string, RenderTexture>();
    static Transform stage;
    static int count;

    // الغرض: تُرجَع صورة الطبق، أو null إذا ما له موديل.
    public static Texture Get(string recipeName)
    {
        RenderTexture rt;
        if (cache.TryGetValue(recipeName, out rt) && rt != null) return rt;
        var om = OrderManager.Instance;
        if (om == null) return null;
        var prefab = om.DishModel(recipeName);
        if (prefab == null) return null;

        if (stage == null) stage = new GameObject("Dish Icon Stage").transform;
        var spot = new GameObject("Icon_" + recipeName).transform;
        spot.SetParent(stage, false);
        spot.position = new Vector3(5000f + count * 20f, -5000f, 0f);
        count++;

        var model = Object.Instantiate(prefab, spot);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
        foreach (var c in model.GetComponentsInChildren<Collider>()) Object.Destroy(c);
        foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
        var rs = model.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return null;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        float s = 1f / Mathf.Max(0.001f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)));
        model.transform.localScale *= s;
        b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        model.transform.position += spot.position - b.center;

        var camGo = new GameObject("Camera");
        camGo.transform.SetParent(spot, false);
        camGo.transform.localPosition = new Vector3(0f, 0.9f, -1.35f);
        camGo.transform.LookAt(spot.position);
        var cam = camGo.AddComponent<Camera>();
        cam.cullingMask = 1 << Layer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.fieldOfView = 34f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 10f;
        rt = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        camGo.AddComponent<IconSnap>();
        cache[recipeName] = rt;
        return rt;
    }
}

// الغرض: تُصوَّر الصورة كم فريم بس وبعدها تطفى الكاميرا (عشان ما تأثر على أداء اللعبة).
public class IconSnap : MonoBehaviour
{
    int frames;
    void LateUpdate() { if (++frames >= 3) GetComponent<Camera>().enabled = false; }
}
