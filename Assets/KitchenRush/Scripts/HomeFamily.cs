using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: مين جالس على طاولة البيت يتغير حسب المرحلة (الأم بس، العائلة، صديقات الأخت، أو الكل مع الجدة).

// الغرض: يُفعَّل أفراد العائلة المناسبين للمرحلة.
public class HomeFamily : MonoBehaviour
{
    GameObject cake;

    // الغرض: العائلة كلها تنبسط (ترفع يدينها وتنط) ومعهم نينا.
    void Cheer()
    {
        foreach (var a in GetComponentsInChildren<ChibiAnim>()) a.cheer = true;
        var chef = FindAnyObjectByType<ChefController>();
        if (chef != null) { var c = chef.GetComponentInChildren<ChibiAnim>(); if (c != null) c.cheer = true; }
    }

    // الغرض: تطلع الكيكة على الطاولة بعد ما تسلّمها نينا.
    void Update()
    {
        var om = OrderManager.Instance;
        if (cake != null && !cake.activeSelf && om != null && om.mealMode && om.introDone && om.MealLeft == 0)
        {
            cake.SetActive(true);
            Cheer();
        }
    }

    // الغرض: يُختار مين يجلس ويتغير نص التسليم.
    void Start()
    {
        int n = LevelData.Current >= 0 && LevelData.Current < LevelData.Levels.Length ? LevelData.Levels[LevelData.Current].number : 1;
        bool party = SceneManager.GetActiveScene().name == "Birthday";
        string who;
        if (party) who = "Mom Dad Sister";
        else if (n == 2) who = "Mom Dad Sister";
        else if (n == 3) who = "Sister Sara Lulu";
        else if (n == 4) who = "Mom Dad Sister Grandma";
        else who = "Mom";

        foreach (Transform t in transform)
        {
            if (!t.name.StartsWith("Family_")) continue;
            string k = t.name.Substring(7);
            t.gameObject.SetActive((" " + who + " ").Contains(" " + k + " "));
        }
        bool partyTime = party || n == 4;
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "PartyHat") t.gameObject.SetActive(partyTime);
            if (t.name == "Deco_Party") t.gameObject.SetActive(n == 4 && !party);
        }
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t.name == "Party_Cake") { cake = t.gameObject; cake.SetActive(false); }
        if (party) Cheer();
        var sv = GetComponent<ServeWindow>();
        if (sv != null) sv.hint = who == "Mom" ? "[E] Serve to Mom" : "[E] Serve to the table";
    }
}
