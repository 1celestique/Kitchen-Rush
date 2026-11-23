#if UNITY_EDITOR
// v4
using System.Linq;
using UnityEditor;
using UnityEngine;

// الغرض من الملف: يُجهَّز موديل نينا من Meshy تلقائياً: إعدادات الاستيراد، المادة بالألوان، وقالب Nina3D اللي تستخدمه اللعبة.

// الغرض: يُصنَع قالب Nina3D من ملفات Meshy.
static class Nina3DSetup
{
    const string Dir = "Assets/KitchenRush/Character/Nina3D";
    const string IdleFbx = Dir + "/Nina3D_Idle.fbx";
    const string WalkFbx = Dir + "/Nina3D_Walk.fbx";
    const string BaseTex = Dir + "/Nina3D_Base.png";
    const string NormalTex = Dir + "/Nina3D_Normal.png";
    const string Flag = "Assets/KitchenRush/nina3d.txt";
    const string PrefabPath = "Assets/KitchenRush/Resources/Nina3D.prefab";

    [InitializeOnLoadMethod]
    static void Watch()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool flag = System.IO.File.Exists(Flag);
            bool missing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null && AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx) != null;
            if (!flag && !missing) return;
            if (flag) { AssetDatabase.DeleteAsset(Flag); System.IO.File.Delete(Flag); }
            Setup();
        };
    }

    // الغرض: إعدادات الاستيراد: حركات تعيد نفسها، وبدون مواد من الملف (نحط مادتنا).
    static void PrepModel(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (imp == null) return;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importAnimation = true;
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = true;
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

    static AnimationClip FirstClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
    }


    // الغرض: جلسة نينا مأخوذة من حركة "تجلس وتشرب" حق سكن الجد، بس مقاسة على جسم نينا
    // (لو أخذناها زي ما هي، الورك يروح بعيد لأن مقاس الملفين مختلف ونينا تختفي).
    static AnimationClip MakeSit()
    {
        const string donor = "Assets/KitchenRush/Character/Skins/e/Skin_e.fbx";
        const string outPath = Dir + "/Nina3D_Sit.anim";
        var src = AssetDatabase.LoadAllAssetsAtPath(donor).OfType<AnimationClip>().FirstOrDefault(c => c.name.Contains("Sit_and_Drink"));
        var donorRoot = AssetDatabase.LoadAssetAtPath<GameObject>(donor);
        var ninaRoot = AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx);
        if (src == null || donorRoot == null || ninaRoot == null) return null;
        var dh = donorRoot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith("Hips"));
        var nh = ninaRoot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith("Hips"));
        float k = 1f;
        if (dh != null && nh != null && Mathf.Abs(dh.localPosition.y) > 0.0001f) k = nh.localPosition.y / dh.localPosition.y;
        var clip = new AnimationClip { name = "Nina3D_Sit", frameRate = src.frameRate };
        foreach (var b in AnimationUtility.GetCurveBindings(src))
        {
            var c = AnimationUtility.GetEditorCurve(src, b);
            if (c == null) continue;
            if (b.propertyName.StartsWith("m_LocalScale")) continue;
            if (b.propertyName.StartsWith("m_LocalPosition"))
            {
                // نخلي حركة الورك بس (مقاسة)، والباقي يبقى على طول عظام نينا
                if (!b.path.EndsWith("Hips")) continue;
                var keys = c.keys;
                for (int i = 0; i < keys.Length; i++) { keys[i].value *= k; keys[i].inTangent *= k; keys[i].outTangent *= k; }
                c.keys = keys;
            }
            AnimationUtility.SetEditorCurve(clip, b, c);
        }
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        AssetDatabase.DeleteAsset(outPath);
        AssetDatabase.CreateAsset(clip, outPath);
        Debug.Log("Nina3D: sit clip made (hips scale " + k.ToString("F3") + ")");
        return clip;
    }

    static int tries;

    // الغرض: يُصنَع القالب كامل.
    public static void Setup()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx) == null) { Debug.LogWarning("Nina3D: " + IdleFbx + " not found"); return; }
        PrepModel(IdleFbx);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(WalkFbx) != null) PrepModel(WalkFbx);

        var nImp = AssetImporter.GetAtPath(NormalTex) as TextureImporter;
        if (nImp != null && nImp.textureType != TextureImporterType.NormalMap) { nImp.textureType = TextureImporterType.NormalMap; nImp.SaveAndReimport(); }

        // المادة بالألوان
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            var rp = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
            if (rp != null && rp.defaultMaterial != null) shader = rp.defaultMaterial.shader;
        }
        if (shader == null)
        {
            // الشيدر لسا ما تحمل: نعيد المحاولة بعد شوي
            if (++tries < 20) { Debug.LogWarning("Nina3D: URP shader not ready yet, trying again"); EditorApplication.delayCall += Setup; }
            return;
        }
        // نعدل نفس المادة لو موجودة (لو حذفناها وسويناها من جديد، القالب يفقدها ويطلع وردي)
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/Nina3D.mat");
        bool newMat = mat == null;
        if (newMat) mat = new Material(shader) { name = "Nina3D" };
        else mat.shader = shader;
        var baseT = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseTex);
        var nrmT = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalTex);
        if (baseT != null) { mat.SetTexture("_BaseMap", baseT); mat.SetTexture("_MainTex", baseT); }
        mat.SetColor("_BaseColor", Color.white);
        if (nrmT != null) { mat.SetTexture("_BumpMap", nrmT); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Smoothness", 0.25f);
        mat.SetFloat("_Metallic", 0f);
        if (newMat) AssetDatabase.CreateAsset(mat, Dir + "/Nina3D.mat");
        else EditorUtility.SetDirty(mat);

        // القالب: Nina3D (فيه الكود) وتحته الموديل (فيه العظام والـ Animator)
        var root = new GameObject("Nina3D");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(IdleFbx));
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
            if (smr != null) smr.updateWhenOffscreen = true;
        }
        var anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = null;
        anim.applyRootMotion = false;

        // نتأكد إن وجهها لقدام (+Z): يدها اليمين لازم تكون جهة +X
        Transform rh = null, lh = null;
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            string tn = t.name.ToLower();
            if (rh == null && tn.Contains("righthand")) rh = t;
            if (lh == null && tn.Contains("lefthand")) lh = t;
        }
        bool flipped = false;
        if (rh != null && lh != null && rh.position.x < lh.position.x)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.transform.localRotation;
            flipped = true;
        }
        Debug.Log("Nina3D: hands " + (rh != null ? rh.name : "?") + "/" + (lh != null ? lh.name : "?") + (flipped ? " -> turned around to face forward" : " -> already facing forward"));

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

        var n = root.AddComponent<Nina3D>();
        n.idle = FirstClip(IdleFbx);
        n.walk = FirstClip(WalkFbx);
        // جلسة نينا: نستلف "تجلس وتشرب" من سكن الجد (نفس العظام)
        n.sit = MakeSit();
        n.nativeHeight = height;

        if (!AssetDatabase.IsValidFolder("Assets/KitchenRush/Resources")) AssetDatabase.CreateFolder("Assets/KitchenRush", "Resources");
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(Dir + "/Nina3D.mat", ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
        Debug.Log("Nina3D: prefab ready (height " + height.ToString("F2") + ", idle " + (n.idle != null ? n.idle.name : "none") + ", walk " + (n.walk != null ? n.walk.name : "none") + ")");
    }
}
#endif

