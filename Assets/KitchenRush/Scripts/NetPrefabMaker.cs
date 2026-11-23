#if UNITY_EDITOR
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

// الغرض من الملف: يُصنَع قالب لاعب الأونلاين (NetPlayer) تلقائياً لو مو موجود، بدون ما نسويه بيدنا.

// الغرض: يُصنَع قالب لاعب الأونلاين.
static class NetPrefabMaker
{
    const string PrefabPath = "Assets/KitchenRush/Resources/NetPlayer.prefab";

    [InitializeOnLoadMethod]
    static void Watch()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) return;
            var g = new GameObject("NetPlayer");
            g.AddComponent<NetworkObject>();
            g.AddComponent<NetPlayer>();
            PrefabUtility.SaveAsPrefabAsset(g, PrefabPath);
            Object.DestroyImmediate(g);
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();
            Debug.Log("Online: NetPlayer prefab created");
        };
    }
}
#endif
