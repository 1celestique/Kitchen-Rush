using UnityEngine;

// الغرض من الملف: يتغير مكان عربة الأكل والإضاءة حسب رقم المرحلة (حديقة، مدينة، بحر، بر، ليل).

// الغرض: يُفعَّل المكان المناسب للمرحلة الحالية.
public class TruckTheme : MonoBehaviour
{
    // الغرض: يُختار المكان والوقت حسب المرحلة.
    void Start()
    {
        int n = LevelData.Current >= 0 && LevelData.Current < LevelData.Levels.Length ? LevelData.Levels[LevelData.Current].number : 5;
        string place = "Park"; int time = 0; // 0 نهار، 1 عصر، 2 ليل، 3 غيم
        switch (n)
        {
            case 5: place = "Park"; break;
            case 6: place = "City"; break;
            case 7: place = "Beach"; break;
            case 8: place = "City"; time = 2; break;
            case 9: place = "City"; time = 1; break;
            case 10: place = "Park"; time = 3; break;
            case 11: place = "Park"; break;
            case 12: place = "City"; break;
            case 13: place = "Desert"; time = 2; break;
            case 14: place = "City"; time = 2; break;
        }
        foreach (Transform t in transform)
        {
            if (t.name.StartsWith("Theme_") && t.name != "Theme_Lights") t.gameObject.SetActive(t.name == "Theme_" + place);
            if (t.name == "Theme_Lights") t.gameObject.SetActive(time == 1 || time == 2);
        }
        Light sun = null;
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) { sun = l; break; }
        if (sun == null) return;
        var cam = Camera.main;
        if (time == 1)
        {
            sun.color = new Color(1f, 0.72f, 0.48f); sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(18f, 140f, 0f);
            RenderSettings.ambientSkyColor = new Color(0.85f, 0.7f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.7f, 0.55f, 0.48f);
        }
        else if (time == 2)
        {
            sun.color = new Color(0.55f, 0.62f, 0.95f); sun.intensity = 0.35f;
            RenderSettings.ambientSkyColor = new Color(0.25f, 0.28f, 0.45f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.1f, 0.12f);
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.07f, 0.08f, 0.16f); }
            var inside = new GameObject("Truck_Inside_Light").AddComponent<Light>();
            inside.transform.SetParent(transform, false);
            inside.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            inside.type = LightType.Point; inside.range = 9f; inside.intensity = 3f; inside.color = new Color(1f, 0.85f, 0.65f);
        }
        else if (time == 3)
        {
            sun.color = new Color(0.8f, 0.84f, 0.9f); sun.intensity = 0.7f;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.64f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.52f, 0.56f);
        }
    }
}
