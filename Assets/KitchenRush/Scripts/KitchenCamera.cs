using UnityEngine;

// الغرض من الملف: تُتابَع الطبّاخة بالكاميرا ويُقرَّب عليها أثناء العمل.

// الغرض: تُمثَّل كاميرا المطبخ.
public class KitchenCamera : MonoBehaviour
{
    public Transform target;
    public float freeZone = 3.5f;
    public float maxShift = 3.5f;
    public float smooth = 4f;

    [Header("تقريب وقت التقطيع")]
    public bool zoomOnWork = true;
    public float zoomAmount = 0.55f;
    public float zoomFov = 34f;

    Vector3 basePos;
    float baseFov;
    float zoom;
    Camera cam;
    ChefController chef;

    // الغرض: يُحفَظ موضع الكاميرا الأصلي وتُحدَّد الطبّاخة.
    void Start()
    {
        basePos = transform.position;
        cam = GetComponent<Camera>();
        if (cam != null) baseFov = cam.fieldOfView;
        if (target == null)
        {
            var c = FindAnyObjectByType<ChefController>();
            if (c != null) target = c.transform;
        }
        if (target != null) chef = target.GetComponent<ChefController>();
    }

    // الغرض: يُحدَّث موضع الكاميرا والتقريب كل إطار.
    void LateUpdate()
    {
        if (target == null) return;
        float dt = Time.deltaTime;
        float x = target.position.x;
        float shift = 0f;
        if (x > freeZone) shift = x - freeZone;
        else if (x < -freeZone) shift = x + freeZone;
        shift = Mathf.Clamp(shift, -maxShift, maxShift);
        Vector3 want = basePos + new Vector3(shift, 0f, 0f);

        bool working = zoomOnWork && chef != null && chef.IsWorking;
        zoom = Mathf.MoveTowards(zoom, working ? 1f : 0f, dt * (working ? 2.2f : 1.6f));
        float z = Mathf.SmoothStep(0f, 1f, zoom);
        if (z > 0.001f)
        {
            Vector3 focus = target.position + Vector3.up * 1.0f;
            Vector3 toFocus = focus - transform.forward * 4.2f;
            want = Vector3.Lerp(want, Vector3.Lerp(basePos, toFocus, zoomAmount * 1.8f), z);
        }
        transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-smooth * 1.5f * dt));
        if (cam != null) cam.fieldOfView = Mathf.Lerp(baseFov, zoomFov, z);
    }
}
