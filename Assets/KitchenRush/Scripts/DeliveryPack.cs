#if UNITY_EDITOR
// pack v2
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

// الغرض من الملف: نجهز ملفات التسليم للمشرفة بمجلد واحد في التنزيلات (Blue Orbit - Delivery):
// 1) البيلد: نسخة الجوال (APK) + نسخة الكمبيوتر (ويندوز، مضغوطة)
// 2) البرمجة: كل سكربتات اللعبة (مضغوطة)
// 3) نسخة اليونتي: المشروع كامل بدون المجلدات المؤقتة (Library و Temp) عشان ينفتح بأي جهاز
// يشتغل لما يكون فيه ملف Assets/KitchenRush/deliverypack.txt
static class DeliveryPack
{
    const string Flag = "Assets/KitchenRush/deliverypack.txt";
    const string Out = "C:/Users/nin27/Downloads/Blue Orbit - Delivery";
    const string WinDir = "C:/Users/nin27/Downloads/Blue Orbit";
    const string Apk = "C:/Users/nin27/Downloads/Blue Orbit Android/BlueOrbit.apk";

    [InitializeOnLoadMethod]
    static void Watch()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(Flag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset(Flag);
            File.Delete(Flag);
            string log = "";
            try { log = Make(); }
            catch (Exception e) { log += "\nFAILED: " + e; Debug.LogException(e); }
            finally { EditorUtility.ClearProgressBar(); }
            Directory.CreateDirectory(Out);
            File.WriteAllText(Out + "/delivery_result.txt", log);
            Debug.Log("Delivery pack:\n" + log);
        };
    }

    static string Make()
    {
        string log = "";
        string project = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        PlayerSettings.productName = "Blue Orbit";
        // نسخة الكمبيوتر: تفتح شاشة كاملة، والنافذة تقدرين تكبرينها وتصغرينها
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;

        // ===== نسخة الكمبيوتر =====
        EditorUtility.DisplayProgressBar("Delivery", "Windows build...", 0.05f);
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
        if (Directory.Exists(WinDir)) Directory.Delete(WinDir, true);
        var win = BuildPipeline.BuildPlayer(scenes, WinDir + "/Blue Orbit.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        log += "Windows build: " + win.summary.result + "\n";

        // ===== نسخة الجوال =====
        EditorUtility.DisplayProgressBar("Delivery", "Android build...", 0.3f);
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        Directory.CreateDirectory(Path.GetDirectoryName(Apk));
        var and = BuildPipeline.BuildPlayer(scenes, Apk, BuildTarget.Android, BuildOptions.None);
        log += "Android build: " + and.summary.result + "\n";

        // ===== المجلد =====
        if (Directory.Exists(Out)) Directory.Delete(Out, true);
        string b = Out + "/1 - Build", c = Out + "/2 - Code", u = Out + "/3 - Unity Project", s = Out + "/4 - Story and Idea";
        foreach (var d in new[] { b, c, u, s }) Directory.CreateDirectory(d);

        if (File.Exists(Apk)) { File.Copy(Apk, b + "/BlueOrbit_Android.apk", true); log += "APK copied\n"; }
        EditorUtility.DisplayProgressBar("Delivery", "Zipping Windows build...", 0.55f);
        if (Directory.Exists(WinDir))
            log += "Windows zip: " + Zip(b + "/BlueOrbit_Windows.zip", WinDir, "Blue Orbit", p => !p.Contains("_BackUpThisFolder_") && !p.Contains("_BurstDebugInformation_")) + " files\n";

        EditorUtility.DisplayProgressBar("Delivery", "Zipping code...", 0.65f);
        log += "Code zip: " + Zip(c + "/BlueOrbit_Code.zip", project + "/Assets/KitchenRush/Scripts", "Scripts", p => p.EndsWith(".cs") || p.EndsWith(".txt") || p.EndsWith(".shader")) + " files\n";
        string shaders = project + "/Assets/KitchenRush/Shaders";
        if (Directory.Exists(shaders))
            log += "Shaders zip: " + Zip(c + "/BlueOrbit_Shaders.zip", shaders, "Shaders", p => !p.EndsWith(".meta")) + " files\n";

        foreach (var rd in new[] { "Ads_README.txt", "Ads_README_AR.txt" })
            if (File.Exists(project + "/Assets/KitchenRush/" + rd)) File.Copy(project + "/Assets/KitchenRush/" + rd, c + "/" + rd, true);

        EditorUtility.DisplayProgressBar("Delivery", "Zipping Unity project...", 0.75f);
        log += "Project zip: " + ZipProject(u + "/BlueOrbit_UnityProject.zip", project) + " files\n";

        File.WriteAllText(Out + "/README.txt",
            "Blue Orbit Kitchen - Nouf Alsharqi\n\n" +
            "1 - Build: BlueOrbit_Android.apk (Android phones) and BlueOrbit_Windows.zip (PC: unzip, run Blue Orbit.exe)\n" +
            "2 - Code: all C# scripts of the game\n" +
            "3 - Unity Project: open the unzipped folder with Unity 6000.6.0f1 (Unity Hub > Add > select folder)\n" +
            "4 - Story and Idea: the game story and idea document\n");
        return log;
    }

    // الغرض: مجلد واحد في ملف zip (مع فلتر للملفات).
    static int Zip(string zip, string dir, string root, Func<string, bool> keep)
    {
        int n = 0;
        using (var fs = new FileStream(zip, FileMode.Create))
        using (var za = new ZipArchive(fs, ZipArchiveMode.Create))
            foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
            {
                string rel = f.Substring(dir.Length).Replace('\\', '/').TrimStart('/');
                if (!keep(rel)) continue;
                Add(za, f, root + "/" + rel);
                n++;
            }
        return n;
    }

    // الغرض: المشروع كامل بدون الملفات المؤقتة والكبيرة اللي Unity يسويها من جديد.
    static int ZipProject(string zip, string project)
    {
        int n = 0;
        using (var fs = new FileStream(zip, FileMode.Create))
        using (var za = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            foreach (var top in new[] { "Assets", "Packages", "ProjectSettings" })
            {
                string dir = project + "/" + top;
                foreach (var f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                {
                    string rel = f.Substring(project.Length).Replace('\\', '/').TrimStart('/');
                    if (rel.StartsWith("Assets/KitchenRush/") && rel.EndsWith(".txt") && !rel.Contains("/Scripts/")) continue;
                    Add(za, f, "Blue Orbit Kitchen/" + rel);
                    if (++n % 200 == 0) EditorUtility.DisplayProgressBar("Delivery", "Zipping Unity project... " + n, 0.8f);
                }
            }
            foreach (var f in new[] { ".gitignore", ".gitattributes", ".vsconfig" })
                if (File.Exists(project + "/" + f)) { Add(za, project + "/" + f, "Blue Orbit Kitchen/" + f); n++; }
        }
        return n;
    }

    static void Add(ZipArchive za, string file, string name)
    {
        var e = za.CreateEntry(name, System.IO.Compression.CompressionLevel.Optimal);
        using (var es = e.Open())
        using (var src = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            src.CopyTo(es);
    }
}
#endif
