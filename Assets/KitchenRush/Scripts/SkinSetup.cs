#if UNITY_EDITOR
// v4
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// الغرض من الملف: يُجهَّز كل سكنات Meshy الجديدة تلقائياً (العائلة والزباين وشخصيات الأونلاين): الاستيراد، المادة، والقالب.

// الغرض: يُصنَع قالب لكل سكن بمجلد Character/Skins.
static class SkinSetup
{
    const string Root = "Assets/KitchenRush/Character/Skins";
    const string Out = "Assets/KitchenRush/Resources/Skins";
    const string Flag = "Assets/KitchenRush/skins.txt";

    [InitializeOnLoadMethod]
    static void Watch()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool flag = File.Exists(Flag);
            bool missing = Ids().Any(id => AssetDatabase.LoadAssetAtPath<GameObject>(Out + "/Skin_" + id + ".prefab") == null);
            if (!flag && !missing) return;
            if (flag) { AssetDatabase.DeleteAsset(Flag); File.Delete(Flag); }
            BuildAll();
        };
    }

    // الغرض: أسماء السكنات الموجودة (اسم المجلد).
    static string[] Ids()
    {
        if (!AssetDatabase.IsValidFolder(Root)) return new string[0];
        return AssetDatabase.GetSubFolders(Root).Select(Path.GetFileName)
            .Where(id => File.Exists(Root + "/" + id + "/Skin_" + id + ".fbx")).ToArray();
    }

    static int tries;

    // الغرض: تُبنى كل القوالب.
    public static void BuildAll()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            if (++tries < 20) { Debug.LogWarning("Skins: URP shader not ready yet, trying again"); EditorApplication.delayCall += BuildAll; }
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/KitchenRush/Resources")) AssetDatabase.CreateFolder("Assets/KitchenRush", "Resources");
        if (!AssetDatabase.IsValidFolder(Out)) AssetDatabase.CreateFolder("Assets/KitchenRush/Resources", "Skins");
        int ok = 0;
        foreach (var id in Ids())
        {
            try { if (Build(id, shader)) ok++; }
            catch (System.Exception e) { Debug.LogError("Skins: " + id + " failed: " + e.Message); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Skins: " + ok + " skins ready");
    }

    // الغرض: إعدادات الاستيراد: كل الحركات تعيد نفسها، بدون مواد من الملف.
    static void PrepModel(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importAnimation = true;
        imp.meshCompression = ModelImporterMeshCompression.Medium;
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = !c.name.ToLower().Contains("to_stand");
            c.lockRootRotation = true;
            c.lockRootHeightY = true;
            c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
            c.keepOriginalPositionXZ = true;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();
    }

    static void PrepTexture(string path, bool normal)
    {
        var t = AssetImporter.GetAtPath(path) as TextureImporter;
        if (t == null) return;
        bool dirty = false;
        if (normal && t.textureType != TextureImporterType.NormalMap) { t.textureType = TextureImporterType.NormalMap; dirty = true; }
        if (t.maxTextureSize != 2048) { t.maxTextureSize = 2048; dirty = true; }
        if (dirty) t.SaveAndReimport();
    }

    // الغرض: يُستلف حركات من سكن ثاني (لو مو موجودة عند هالسكن).
    static AnimationClip[] Borrow(string from, AnimationClip[] have, params string[] names)
    {
        var src = AssetDatabase.LoadAllAssetsAtPath(Root + "/" + from + "/Skin_" + from + ".fbx").OfType<AnimationClip>();
        return src.Where(c => names.Contains(c.name) && !have.Any(h => h.name == c.name)).ToArray();
    }

    static bool Build(string id, Shader shader)
    {
        string dir = Root + "/" + id;
        string fbx = dir + "/Skin_" + id + ".fbx";
        string baseTex = dir + "/Skin_" + id + "_Base.png";
        string nrmTex = dir + "/Skin_" + id + "_Normal.png";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) return false;
        PrepModel(fbx);
        PrepTexture(baseTex, false);
        PrepTexture(nrmTex, true);

        // المادة (نعدل نفس المادة لو موجودة عشان القالب ما يفقدها)
        string matPath = dir + "/Skin_" + id + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        bool newMat = mat == null;
        if (newMat) mat = new Material(shader) { name = "Skin_" + id };
        else mat.shader = shader;
        var bt = AssetDatabase.LoadAssetAtPath<Texture2D>(baseTex);
        var nt = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmTex);
        if (bt != null) { mat.SetTexture("_BaseMap", bt); mat.SetTexture("_MainTex", bt); }
        mat.SetColor("_BaseColor", Color.white);
        if (nt != null) { mat.SetTexture("_BumpMap", nt); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Smoothness", 0.25f);
        mat.SetFloat("_Metallic", 0f);
        if (newMat) AssetDatabase.CreateAsset(mat, matPath); else EditorUtility.SetDirty(mat);

        // القالب: Skin_x (فيه الكود) وتحته الموديل
        var root = new GameObject("Skin_" + id);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var c in model.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
        foreach (var l in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var ms = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < ms.Length; i++) ms[i] = mat;
            r.sharedMaterials = ms;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var smr = r as SkinnedMeshRenderer;
            if (smr != null) smr.updateWhenOffscreen = false;
        }
        var anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = null;
        anim.applyRootMotion = false;

        // الوجه لقدام (+Z): اليد اليمين جهة +X
        Transform rh = null, lh = null;
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            string tn = t.name.ToLower();
            if (rh == null && tn.Contains("righthand")) rh = t;
            if (lh == null && tn.Contains("lefthand")) lh = t;
        }
        if (rh != null && lh != null && rh.position.x < lh.position.x)
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;

        // الطول، والرجلين على الأرض
        float height = 1f;
        var rs = model.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            height = Mathf.Max(0.01f, b.size.y);
            model.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        }

        var s = root.AddComponent<Skin3D>();
        s.id = id;
        var clipList = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
        // لو السكن ما فيه مشي (مثل الطباخات حقت الأونلاين)، نستلف المشي والركض من سكن ثاني (نفس العظام)
        if (!clipList.Any(c => c.name.ToLower().Contains("walk")))
        {
            string donor = Root + "/a/Skin_a.fbx";
            var extra = AssetDatabase.LoadAllAssetsAtPath(donor).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview") && (c.name.ToLower().Contains("walk") || c.name.ToLower().Contains("run"))).ToArray();
            clipList = clipList.Concat(extra).ToArray();
        }
        // كل الشخصيات تقدر تجلس على كرسي (نستلف جلسات الكرسي من سكن الجد e وتصفيق b) ووقفة لو ما عندها
        clipList = clipList.Concat(Borrow("e", clipList, "Sit_and_Drink", "Sit_Finger_Wag_No"))
                           .Concat(Borrow("b", clipList, "Sitting_Clap")).ToArray();
        if (!clipList.Any(c => c.name.ToLower().Contains("idle") || c.name.ToLower().Contains("talk")))
            clipList = clipList.Concat(Borrow("a", clipList, "Idle_6", "Idle_9")).ToArray();
        s.clips = clipList;
        s.nativeHeight = height;

        string prefabPath = Out + "/Skin_" + id + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceUpdate);
        Debug.Log("Skins: " + id + " ready (height " + height.ToString("F2") + ", animations: " + string.Join(", ", clipList.Select(c => c.name)) + ")");
        return true;
    }
}
#endif
