using UnityEngine;

// الغرض من الملف: حركة الشخصيات الجديدة (راس كبير ووجه واضح): وقفة، مشي، وجلوس على الكرسي، كلها بالكود بدون أنيميشن خارجي.

// الغرض: تُحرَّك أطراف الشخصية حسب حالتها.
public class ChibiAnim : MonoBehaviour
{
    public enum Mode { Idle, Walk, Sit }
    public Mode mode = Mode.Idle;
    public Transform body, head, legL, legR, armL, armR;
    [Tooltip("ترفع يدها اليمين لقدام (مثلاً الجدة ماسكة المفاتيح)")]
    public bool holdOut;
    [Tooltip("شايلة شي بيدينها")]
    public bool carry;
    [Tooltip("تشتغل (تقطع أو تخلط)")]
    public bool work;
    [Tooltip("مستانسة: ترفع يدينها وتنط")]
    public bool cheer;

    Vector3 bodyBase;
    float seed, walkT;

    // الغرض: تُحفَظ البداية، وكل شخصية تبدأ من نقطة مختلفة عشان ما يتحركون سوا.
    void Start()
    {
        seed = Random.value * 20f;
        if (body != null) bodyBase = body.localPosition;
    }

    // الغرض: تُحسَب حركة الأطراف كل إطار.
    void Update()
    {
        float t = Time.time + seed;
        float dt = Time.deltaTime;
        Quaternion lL = Quaternion.identity, lR = Quaternion.identity, aL, aR, hd;
        Vector3 bp = bodyBase;

        if (mode == Mode.Walk)
        {
            walkT += dt * 9f;
            float w = Mathf.Sin(walkT) * 32f;
            lL = Quaternion.Euler(w, 0f, 0f);
            lR = Quaternion.Euler(-w, 0f, 0f);
            aL = Quaternion.Euler(-w * 0.8f, 0f, -6f);
            aR = Quaternion.Euler(w * 0.8f, 0f, 6f);
            bp += Vector3.up * Mathf.Abs(Mathf.Sin(walkT)) * 0.03f;
            hd = Quaternion.Euler(0f, 0f, Mathf.Sin(walkT) * 3f);
        }
        else if (mode == Mode.Sit)
        {
            lL = Quaternion.Euler(-85f, 0f, 0f);
            lR = Quaternion.Euler(-85f, 0f, 0f);
            aL = Quaternion.Euler(-62f + Mathf.Sin(t * 1.3f) * 4f, 0f, -10f);
            aR = Quaternion.Euler(-62f + Mathf.Sin(t * 1.1f + 1f) * 4f, 0f, 10f);
            bp += Vector3.up * Mathf.Sin(t * 1.8f) * 0.006f;
            hd = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 4f, Mathf.Sin(t * 0.45f) * 14f, Mathf.Sin(t * 0.9f) * 3f);
        }
        else
        {
            aL = Quaternion.Euler(0f, 0f, -8f - Mathf.Sin(t * 1.6f) * 3f);
            aR = Quaternion.Euler(0f, 0f, 8f + Mathf.Sin(t * 1.6f) * 3f);
            bp += Vector3.up * Mathf.Sin(t * 2f) * 0.008f;
            hd = Quaternion.Euler(Mathf.Sin(t * 0.8f) * 3f, Mathf.Sin(t * 0.5f) * 12f, Mathf.Sin(t * 1.1f) * 2f);
        }
        if (holdOut) aR = Quaternion.Euler(-80f, 0f, 4f);
        if (cheer)
        {
            float c = Mathf.Sin(t * 9f) * 22f;
            aL = Quaternion.Euler(-165f + c, 0f, -18f);
            aR = Quaternion.Euler(-165f - c, 0f, 18f);
            bp += Vector3.up * Mathf.Abs(Mathf.Sin(t * 7f)) * (mode == Mode.Sit ? 0.03f : 0.08f);
            hd = Quaternion.Euler(-8f, Mathf.Sin(t * 3f) * 10f, Mathf.Sin(t * 6f) * 6f);
        }
        else if (work)
        {
            float c = Mathf.Sin(Time.time * 26f) * 25f;
            aL = Quaternion.Euler(-70f + c, 0f, -8f);
            aR = Quaternion.Euler(-70f - c, 0f, 8f);
        }
        else if (carry)
        {
            aL = Quaternion.Euler(-78f, 0f, -14f);
            aR = Quaternion.Euler(-78f, 0f, 14f);
        }

        float k = 1f - Mathf.Exp(-14f * dt);
        if (legL != null) legL.localRotation = Quaternion.Slerp(legL.localRotation, lL, k);
        if (legR != null) legR.localRotation = Quaternion.Slerp(legR.localRotation, lR, k);
        if (armL != null) armL.localRotation = Quaternion.Slerp(armL.localRotation, aL, k);
        if (armR != null) armR.localRotation = Quaternion.Slerp(armR.localRotation, aR, k);
        if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, hd, k * 0.6f);
        if (body != null) body.localPosition = bp;
    }
}
