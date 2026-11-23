using System.Collections.Generic;
using UnityEngine;

// الغرض من الملف: يتغير جو المطعم حسب المرحلة: الوقت (نهار، عصر، ليل، غيم، انقطاع كهرباء) والزينة (بالونات، فوانيس رمضان، ورد، تصوير تلفزيون...).

// الغرض: يُفعَّل جو المطعم المناسب للمرحلة الحالية.
public class RestaurantTheme : MonoBehaviour
{
    readonly List<Transform> rain = new List<Transform>();

    // الغرض: يُختار الوقت والزينة حسب رقم المرحلة.
    void Start()
    {
        int n = LevelData.Current >= 0 && LevelData.Current < LevelData.Levels.Length ? LevelData.Levels[LevelData.Current].number : 15;
        int time = 0; // 0 نهار، 1 عصر، 2 ليل، 3 غيم، 4 انقطاع كهرباء
        string deco = "", banner = null;
        switch (n)
        {
            case 15: deco = "Banner Balloons Confetti"; banner = "GRAND OPENING"; break;
            case 17: time = 3; deco = "Rain"; break;
            case 19: time = 1; deco = "Banner Balloons Lights Hats Confetti"; banner = "HAPPY BIRTHDAY!"; break;
            case 20: deco = "Banner Balloons Hats Confetti"; banner = "KIDS' MENU DAY"; break;
            case 21: time = 2; deco = "Candles"; break;
            case 22: deco = "Flowers"; break;
            case 23: time = 4; deco = "Candles Rain"; break;
            case 24: time = 1; deco = "Banner Balloons Hats Confetti"; banner = "CONGRATS GRADS!"; break;
            case 25: time = 2; deco = "Lanterns Lights"; break;
            case 26: deco = "Banner Balloons Lights Confetti"; banner = "EID MUBARAK"; break;
            case 27: deco = "TV"; break;
            case 29: time = 2; deco = "Flowers Lights Candles Confetti"; break;
            case 30: time = 2; deco = "Lights Candles Rain"; break;
            case 31: time = 1; break;
            case 32: time = 2; deco = "Candles"; break;
            case 33: deco = "Banner Balloons Confetti"; banner = "OUR SECOND BRANCH!"; break;
            case 34: time = 2; deco = "Banner Balloons Lights Hats Confetti"; banner = "1 YEAR OF NINA'S"; break;
        }

        foreach (Transform t in transform)
        {
            if (!t.name.StartsWith("Deco_")) continue;
            string key = t.name.Substring(5);
            t.gameObject.SetActive((" " + deco + " ").Contains(" " + key + " "));
            if (key == "Banner" && banner != null)
                foreach (var tm in t.GetComponentsInChildren<TextMesh>(true)) tm.text = banner;
            if (key == "Rain") foreach (Transform r in t) rain.Add(r);
        }

        bool hats = (" " + deco + " ").Contains(" Hats ");
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t.name == "PartyHat") t.gameObject.SetActive(hats);

        Color sky = new Color(0.62f, 0.82f, 0.95f);
        Light sun = null;
        foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) { sun = l; break; }
        if (time == 1)
        {
            sky = new Color(1f, 0.62f, 0.38f);
            if (sun != null) { sun.color = new Color(1f, 0.74f, 0.5f); sun.intensity = 1.05f; sun.transform.rotation = Quaternion.Euler(20f, 140f, 0f); }
            RenderSettings.ambientSkyColor = new Color(0.86f, 0.72f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.7f, 0.56f, 0.46f);
        }
        else if (time == 2)
        {
            sky = new Color(0.07f, 0.09f, 0.22f);
            if (sun != null) { sun.color = new Color(0.62f, 0.66f, 0.95f); sun.intensity = 0.45f; }
            RenderSettings.ambientSkyColor = new Color(0.4f, 0.4f, 0.55f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.32f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.13f, 0.12f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Point) l.intensity *= 1.5f;
        }
        else if (time == 3)
        {
            sky = new Color(0.55f, 0.6f, 0.66f);
            if (sun != null) { sun.color = new Color(0.82f, 0.86f, 0.92f); sun.intensity = 0.8f; }
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.7f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.56f, 0.6f);
        }
        else if (time == 4)
        {
            // انقطعت الكهرباء: كل الأنوار طافية إلا الشموع
            sky = new Color(0.12f, 0.13f, 0.2f);
            if (sun != null) { sun.color = new Color(0.55f, 0.6f, 0.85f); sun.intensity = 0.25f; }
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.22f, 0.32f);
            RenderSettings.ambientEquatorColor = new Color(0.2f, 0.18f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.07f, 0.07f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Point && !l.transform.IsChildOf(transform.Find("Deco_Candles"))) l.enabled = false;
            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.name == "LampGlow") r.enabled = false;
        }

        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r.name != "Window_Sky") continue;
            var m = r.material;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", sky);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", sky * 0.6f);
        }
    }

    // الغرض: ينزل المطر ورا الشبابيك.
    void Update()
    {
        float dt = Time.deltaTime;
        foreach (var r in rain)
        {
            var p = r.localPosition;
            p.y -= 3.2f * dt;
            p.x -= 0.4f * dt;
            if (p.y < 1.12f) { p.y = 2.2f; p.x += 0.4f * 0.33f; }
            r.localPosition = p;
        }
    }
}
