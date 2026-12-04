#if UNITY_EDITOR
// build v87
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// الغرض من الملف: لتجربة الأونلاين على نفس الجهاز: نسوي نسخة ويندوز من اللعبة وتنفتح لحالها، ونلعب فيها كلاعب ثاني مع المحرر.

// الغرض: تُبنى نسخة تجربة وتُشغَّل لما يكون فيه ملف buildtest.txt.
static class NetTestBuild
{
    const string Flag = "Assets/KitchenRush/buildtest.txt";
    // كل مرة مجلد جديد عشان لو النسخة القديمة مفتوحة ما يعلق البناء
    static string OutDir { get { return "C:/Users/nin27/Downloads/BlueOrbitTest/194842"; } }

    // الغرض: نطفي Burst بالمحرر لأن ويندوز (Smart App Control) يمنع ملفاته وهذا يطيّح اللعبة.
    [InitializeOnLoadMethod]
    static void NoBurst()
    {
        Unity.Burst.BurstCompiler.Options.EnableBurstCompilation = false;
    }

    [InitializeOnLoadMethod]
    static void Watch()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset(Flag);
            File.Delete(Flag);
            Build();
        };
    }

    const string ReleaseFlag = "Assets/KitchenRush/releasebuild.txt";

    // الغرض: لو فيه ملف releasebuild.txt تنبني النسخة النهائية (مو نسخة تجربة) بمجلد التنزيلات.
    [InitializeOnLoadMethod]
    static void WatchRelease()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(ReleaseFlag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset(ReleaseFlag);
            File.Delete(ReleaseFlag);
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            string exe = "C:/Users/nin27/Downloads/BlueOrbitKitchen_Final/BlueOrbitKitchen.exe";
            var report = BuildPipeline.BuildPlayer(scenes, exe, BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log("Release build: " + report.summary.result + " (" + report.summary.totalTime + ")");
        };
    }

    const string FinalFlag = "Assets/KitchenRush/finalbuild.txt";
    const string IconPath = "Assets/KitchenRush/Branding/BlueOrbit_Icon.png";

    // الغرض: لو فيه ملف finalbuild.txt: اسم اللعبة "Blue Orbit" وأيقونتها، وتنبني النسخة النهائية بمجلد Blue Orbit.
    [InitializeOnLoadMethod]
    static void WatchFinal()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(FinalFlag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset(FinalFlag);
            File.Delete(FinalFlag);
            PlayerSettings.productName = "Blue Orbit";
            AssetDatabase.ImportAsset(IconPath);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            // بدون أيقونة مخصصة: الأيقونة تعدل ملف exe وتخرب توقيع Unity، وويندوز (Smart App Control) يمنعه
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new Texture2D[0], IconKind.Any);
            icon = null;
            AssetDatabase.SaveAssets();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            string exe = "C:/Users/nin27/Downloads/Blue Orbit/Blue Orbit.exe";
            var report = BuildPipeline.BuildPlayer(scenes, exe, BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log("Blue Orbit final build: " + report.summary.result + " (" + report.summary.totalTime + ")");
            // نشغلها مرة للتأكد إن ويندوز يسمح لها
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) });
        };
    }

    const string AndroidFlag = "Assets/KitchenRush/androidbuild.txt";

    // الغرض: لو فيه ملف androidbuild.txt تنبني نسخة أندرويد (APK) بمجلد "Blue Orbit Android".
    [InitializeOnLoadMethod]
    static void WatchAndroid()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(AndroidFlag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset(AndroidFlag);
            File.Delete(AndroidFlag);
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.productName = "Blue Orbit";
            PlayerSettings.companyName = "Nouf Alsharqi";
            PlayerSettings.SetApplicationIdentifier(android, "com.noufalsharqi.blueorbit");
            // اللعبة بالعرض بس
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            // IL2CPP + ARM64: المطلوب لجوالات أندرويد الحديثة ولمتجر قوقل
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            EditorUserBuildSettings.buildAppBundle = false;
            AssetDatabase.SaveAssets();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            string apk = "C:/Users/nin27/Downloads/Blue Orbit Android/BlueOrbit.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(apk));
            var report = BuildPipeline.BuildPlayer(scenes, apk, BuildTarget.Android, BuildOptions.None);
            Debug.Log("Blue Orbit Android build: " + report.summary.result + " (" + report.summary.totalTime + ")");
            File.WriteAllText("C:/Users/nin27/Downloads/Blue Orbit Android/build_result.txt", report.summary.result + "\n" + string.Join("\n", report.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Select(m => m.content)));
        };
    }

    // الغرض: تُبنى نسخة ويندوز وتنفتح.
    public static void Build()
    {
        // لازم نحول المنصة لويندوز أول: لو بنينا وهي على أندرويد، إعدادات الرسم حق الكمبيوتر تنشال والشاشة تطلع سوداء
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        string exe = OutDir + "/BlueOrbit.exe";
        var report = BuildPipeline.BuildPlayer(scenes, exe, BuildTarget.StandaloneWindows64, BuildOptions.Development);
        Debug.Log("Online test build: " + report.summary.result + " (" + report.summary.totalTime + ")");
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            System.Diagnostics.Process.Start(exe, "-logFile \"" + Path.GetDirectoryName(exe) + "/client.log\" --burst-disable-compilation -screen-fullscreen 0 -screen-width 960 -screen-height 540");
    }
}
#endif
