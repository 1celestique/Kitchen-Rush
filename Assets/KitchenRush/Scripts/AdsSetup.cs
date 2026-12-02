#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// الغرض من الملف: أول ما يفتح المشروع نسوي ملف إعدادات الإعلانات (AdsConfig) لو مو موجود،
// عشان الشركة تلقاه جاهز وتحط مفاتيحها فيه من Unity.
static class AdsSetup
{
    const string Dir = "Assets/KitchenRush/Resources";
    const string AssetPath = Dir + "/AdsConfig.asset";

    [InitializeOnLoadMethod]
    static void MakeConfig()
    {
        EditorApplication.delayCall += () =>
        {
            if (File.Exists(AssetPath)) return;
            Directory.CreateDirectory(Dir);
            var c = ScriptableObject.CreateInstance<AdsConfig>();
            AssetDatabase.CreateAsset(c, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Ads config created: " + AssetPath);
        };
    }
}
#endif
