using UnityEngine;

// الغرض من الملف: صور 3D حية للشخصيات بغرفة انتظار الأونلاين (كل لاعبة تشوف شخصيتها وشخصيات صاحباتها وهي تتحرك).

// الغرض: يُصوَّر موديل الشخصية بكاميرا صغيرة مخفية ويرجع الصورة للواجهة.
public class CharPreview : MonoBehaviour
{
    const int Slots = 6;               // 4 لاعبات + اختيار كبير + احتياط
    const float Spacing = 6f;
    static readonly Vector3 StageOrigin = new Vector3(0f, -400f, 0f);

    static CharPreview instance;
    readonly RenderTexture[] textures = new RenderTexture[Slots];
    readonly Camera[] cams = new Camera[Slots];
    readonly GameObject[] models = new GameObject[Slots];
    readonly int[] shownLook = new int[Slots];
    readonly Transform[] spots = new Transform[Slots];

    // الغرض: صورة الشخصية رقم look (0 = نينا) بالخانة slot.
    public static Texture Get(int slot, int look)
    {
        if (instance == null)
        {
            var g = new GameObject("CharPreview");
            DontDestroyOnLoad(g);
            instance = g.AddComponent<CharPreview>();
            instance.Setup();
        }
        return instance.Show(Mathf.Clamp(slot, 0, Slots - 1), look);
    }

    void Setup()
    {
        // نور خاص للمسرح المخفي
        var lg = new GameObject("PreviewLight");
        lg.transform.SetParent(transform, false);
        lg.transform.position = StageOrigin + new Vector3(0f, 5f, -5f);
        lg.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.1f;
        l.color = new Color(1f, 0.97f, 0.92f);
        for (int i = 0; i < Slots; i++)
        {
            shownLook[i] = -1;
            var spot = new GameObject("Spot" + i).transform;
            spot.SetParent(transform, false);
            spot.position = StageOrigin + new Vector3(i * Spacing, 0f, 0f);
            spots[i] = spot;
            textures[i] = new RenderTexture(256, 256, 16) { name = "CharPreview" + i };
            var cg = new GameObject("Cam" + i);
            cg.transform.SetParent(transform, false);
            cg.transform.position = spot.position + new Vector3(0f, 0.75f, -2.6f);
            cg.transform.LookAt(spot.position + new Vector3(0f, 0.62f, 0f));
            var c = cg.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0f, 0f, 0f, 0f);
            c.fieldOfView = 30f;
            c.nearClipPlane = 0.1f;
            c.farClipPlane = 6f;
            c.targetTexture = textures[i];
            c.depth = -50;
            cams[i] = c;
        }
    }

    Texture Show(int slot, int look)
    {
        if (shownLook[slot] != look || models[slot] == null)
        {
            if (models[slot] != null) Destroy(models[slot]);
            models[slot] = Spawn(look, spots[slot]);
            shownLook[slot] = look;
        }
        return textures[slot];
    }

    // الغرض: يُصنَع موديل الشخصية بالمسرح (نينا أو طباخة ملونة)، واقفة وتتحرك.
    static GameObject Spawn(int look, Transform spot)
    {
        GameObject prefab = null;
        float native = 1f;
        string id = look > 0 && look < Skin3D.OnlineIds.Length ? Skin3D.OnlineIds[look] : "";
        if (!string.IsNullOrEmpty(id)) prefab = Skin3D.Prefab(id);
        if (prefab != null) native = prefab.GetComponent<Skin3D>().nativeHeight;
        else
        {
            prefab = Resources.Load<GameObject>("Nina3D");
            if (prefab != null) native = prefab.GetComponent<Nina3D>().nativeHeight;
        }
        if (prefab == null) return null;
        var go = Instantiate(prefab, spot);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one * (1.25f / Mathf.Max(0.01f, native));
        return go;
    }

    // الغرض: الشخصيات تلف شوي يمين ويسار عشان تبان 3D.
    void Update()
    {
        float a = Mathf.Sin(Time.unscaledTime * 0.8f) * 30f;
        for (int i = 0; i < Slots; i++)
            if (spots[i] != null) spots[i].localRotation = Quaternion.Euler(0f, a + i * 9f, 0f);
    }
}
