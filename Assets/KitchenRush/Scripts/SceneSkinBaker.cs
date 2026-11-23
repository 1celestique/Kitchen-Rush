#if UNITY_EDITOR
// v2
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: تُحط السكنات الجديدة ونينا الجديدة داخل المشاهد نفسها (مو بس وقت اللعب)،
// عشان لما تفتحين أي مشهد بيونيتي تشوفين الشخصيات الجديدة على طول.

// الغرض: يُركَّب السكنات بكل مشاهد اللعبة ويحفظها.
static class SceneSkinBaker
{
    const string Flag = "Assets/KitchenRush/bakeskins.txt";

    [InitializeOnLoadMethod]
    static void Watch()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset(Flag);
            File.Delete(Flag);
            BakeAll();
        };
    }

    public static void BakeAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string back = SceneManager.GetActiveScene().path;
        int scenes = 0, people = 0;
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (!s.enabled || s.path.Contains("MainMenu")) continue;
            var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
            int n = BakeScene(scene.name);
            if (n > 0) { EditorSceneManager.SaveScene(scene); scenes++; people += n; }
        }
        if (!string.IsNullOrEmpty(back) && File.Exists(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        Debug.Log("Skins baked: " + people + " characters in " + scenes + " scenes");
    }

    // الغرض: يُلبَّس كل شخصية بمشهد واحد.
    static int BakeScene(string sceneName)
    {
        int count = Skin3D.FitFurniture();
        // نينا بمشاهد القصة
        var ninaPrefab = Resources.Load<GameObject>("Nina3D");
        foreach (var cs in Object.FindObjectsByType<IntroCutscene>(FindObjectsInactive.Include))
        {
            if (cs.nina == null || ninaPrefab == null) continue;
            var look = cs.nina.GetComponentInChildren<ChibiAnim>(true);
            var owner = look != null ? look.transform : cs.nina;
            if (owner.Find("Nina3D") != null) continue;
            var go = Place(ninaPrefab, owner, "Nina3D", 1.2f, ninaPrefab.GetComponent<Nina3D>().nativeHeight, false);
            var n = go.GetComponent<Nina3D>();
            n.source = look;
            Hide(look != null ? look.transform : owner, go.transform);
            count++;
        }

        // العائلة والزباين
        int crowd = 0;
        foreach (var a in Object.FindObjectsByType<ChibiAnim>(FindObjectsInactive.Include))
        {
            if (a.GetComponentInParent<ChefController>(true) != null) continue;
            if (a.transform.Find("Nina3D") != null || a.transform.Find("Skin3D") != null) continue;
            int idx = crowd;
            string nm = a.name;
            int u = nm.LastIndexOf('_');
            int num;
            if (u >= 0 && int.TryParse(nm.Substring(u + 1), out num)) idx = num;
            string id = Skin3D.PickFor(nm, idx);
            if (id == null) continue;
            crowd++;
            var prefab = Resources.Load<GameObject>("Skins/Skin_" + id);
            if (prefab == null) continue;
            var go = Place(prefab, a.transform, "Skin3D", 1.3f * a.transform.lossyScale.y, prefab.GetComponent<Skin3D>().nativeHeight, true);
            go.GetComponent<Skin3D>().source = a;
            Hide(a.transform, go.transform);
            count++;
        }

        // الأم القديمة (موديل جالس)
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t.name != "Mom" || t.GetComponent<Animator>() == null) continue;
            if (t.parent != null && t.parent.Find("MomSkin") != null) continue;
            var prefab = Resources.Load<GameObject>("Skins/Skin_d");
            if (prefab == null) continue;
            var holder = new GameObject("MomSkin");
            holder.transform.SetParent(t.parent, false);
            holder.transform.position = t.position;
            holder.transform.rotation = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
            var go = Place(prefab, holder.transform, "Skin3D", 1.3f, prefab.GetComponent<Skin3D>().nativeHeight, true);
            go.GetComponent<Skin3D>().forceSit = true;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            count++;
        }

        // مشهد البداية: الأم واقفة عند الباب وهي تنادي نينا
        if (sceneName == "Intro")
        {
            var cs = Object.FindAnyObjectByType<IntroCutscene>(FindObjectsInactive.Include);
            var prefab = Resources.Load<GameObject>("Skins/Skin_d");
            if (cs != null && prefab != null && GameObject.Find("Mom_AtDoor") == null)
            {
                var holder = new GameObject("Mom_AtDoor");
                holder.transform.SetParent(cs.transform.parent, false);
                // قدام الباب شوي، ووجهها للغرفة
                Vector3 floor = new Vector3(cs.door.x - 0.15f, 0f, cs.door.z - 0.45f);
                holder.transform.position = floor;
                holder.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
                Place(prefab, holder.transform, "Skin3D", 1.3f, prefab.GetComponent<Skin3D>().nativeHeight, true);
                count++;
            }
        }
        return count;
    }

    // الغرض: يُحط قالب الشخصية تحت صاحبها بالطول الصحيح.
    static GameObject Place(GameObject prefab, Transform owner, string name, float worldHeight, float nativeHeight, bool undoParentScale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, owner);
        go.name = name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        float ps = undoParentScale ? Mathf.Max(0.01f, owner.lossyScale.y) : 1f;
        go.transform.localScale = Vector3.one * (worldHeight / Mathf.Max(0.01f, nativeHeight) / ps);
        return go;
    }

    // الغرض: يُخفى الشكل القديم (بدون ما نخفي الجديد).
    static void Hide(Transform oldRoot, Transform keep)
    {
        foreach (var r in oldRoot.GetComponentsInChildren<Renderer>(true))
            if (!r.transform.IsChildOf(keep)) r.enabled = false;
    }
}
#endif
