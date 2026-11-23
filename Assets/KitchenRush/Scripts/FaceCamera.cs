using UnityEngine;

// الغرض: الاسم فوق الراس يلف مع الكاميرا عشان ينقرا.
public class FaceCamera : MonoBehaviour
{
    void LateUpdate()
    {
        var c = Camera.main;
        if (c != null) transform.rotation = c.transform.rotation;
    }
}
