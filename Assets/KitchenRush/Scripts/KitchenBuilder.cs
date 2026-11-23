#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// الغرض من الملف: تُبنى كل مشاهد اللعبة داخل محرر يونتي بضغطة واحدة (Ctrl+Shift+G).

// الغرض: يُمثَّل باني اللعبة.
public static class KitchenBuilder
{
    const string Root = "Assets/KitchenRush";
    const string MatFolder = "Assets/KitchenRush/Materials";
    const float CounterH = 0.9f;

    const float ModelFrontOffset = 0f;

    // الغرض: تُرسَم خريطة المرحلة الأولى.
    static readonly string[] Level1 =
    {
        "## L  T  BR CH CH OV PL FR TR",
        ".. .. .. .. CF .. .. .. .. ..",
        "KT CO MA CR B  C  WH .. .. ..",
        ".. .. .. .. .. .. .. .. .. ..",
        "FL EG ST MX ## .. .. .. .. ..",
    };

    // الغرض: تُبنى المرحلة الأولى في المشهد المفتوح.
    static void BuildLevel1() { serveAtTable = true; outdoor = false; Build("Kitchen_Level1", Level1); }

    // الغرض: تُرسَم خريطة المرحلة الثانية.
    static readonly string[] Level2 =
    {
        "## M  B  ## GR GR ## PL ## ##",
        ".. .. .. .. .. .. .. .. .. ..",
        ".. .. .. .. CF .. .. .. .. ..",
        ".. .. .. .. .. .. .. .. .. ..",
        "## L  T  C  CH CH ## ## TR ##",
    };

    static bool serveAtTable;
    static bool outdoor;
    static bool truck;

    // الغرض: خريطة عربة الأكل (الفصل الثاني): ورا الشواية والمكونات، وقدام شباك التقديم.
    static readonly string[] TruckMap =
    {
        "## M  B  ## GR GR ## PL ## ##",
        ".. .. .. .. .. .. .. .. .. ..",
        ".. .. .. .. CF .. .. .. .. ..",
        "TR L  T  C  CH CH ## SV SV ##",
    };
    static bool hasFridgeTile;
    static bool restaurant;
    // نينا: false = الشكل الجديد (راس كبير ووجه واضح مثل العائلة)، true = موديل Mixamo القديم
    static bool MixamoNina = false;

    // الغرض: خريطة مطبخ المطعم (الفصل الثالث): ورا الشوايات والمقالي، بالنص جزيرة تقطيع، قدام المشروبات، ويمين شباك التقديم على الصالة.
    static readonly string[] RestaurantMap =
    {
        "FR M  B  GR GR FY FY ## PL ##",
        ".. .. .. .. .. .. .. .. .. SV",
        "L  .. CH CH ## ## CH .. .. SV",
        "T  .. .. .. CF .. .. .. .. SV",
        "C  P  TR CO BR MA KT WH ## ##",
    };

    // ===== مراحل الأونلاين: مطابخ فوق الغيوم =====
    // ".." غيمة تمشين عليها، "~~" فراغ (سما، ما تقدرين تمشين فيه)، "RB" جسر قوس قزح
    static bool sky;
    static int skyLevel;
    static readonly string[][] SkyMaps =
    {
        // 1 فوق الغيمة: غيمتين، يسار المكونات والتقطيع، ويمين الطبخ والتقديم، وبينهم طاولات تمررون عليها
        new[]
        {
            "M  B  P  CH ~~ GR GR FY FY PL",
            ".. .. .. .. ## .. .. .. .. ..",
            "L  .. CF .. ~~ .. .. C2 .. TR",
            "T  .. CH .. ## .. .. .. .. ..",
            "## ## ## ## ~~ ## SV SV ## ##",
        },
        // 2 الجزيرتين: البرقر يسار والقهوة والبطاطس يمين، وبينهم طاولة تمرير وحدة
        new[]
        {
            "M  B  GR GR ## ~~ CO BR PL ##",
            ".. .. .. .. .. ## .. .. .. ..",
            "L  .. CH .. ## ~~ ## CH .. P ",
            "C  .. .. CF .. ## .. C2 .. FY",
            "## ## ## SV SV ~~ SV SV ## TR",
        },
        // 3 جسر قوس قزح: الأكل فوق، المشروبات والتقديم تحت، وبينهم جسر قوس قزح بس
        new[]
        {
            "L  T  C  ## CH CH ## B  ## PL",
            ".. .. .. .. .. C2 .. .. .. ..",
            "~~ ~~ ~~ ~~ RB RB ~~ ~~ ~~ ~~",
            ".. .. .. CF .. .. .. .. .. ..",
            "FR MA KT WH ## SV SV ## ## TR",
        },
        // 4 الغيوم المتحركة: غيمتين مفصولة وبينهم طاولتين تمرير
        new[]
        {
            "M  B  GR GR ~~ .. FY FY PL ##",
            ".. .. .. .. ## .. .. .. .. ..",
            "L  .. CH .. ~~ .. C2 CH .. P ",
            "C  .. .. CF ## .. .. .. .. T ",
            "## ## SV SV ~~ ## ## ## ## TR",
        },
        // 5 المناطيد: فراغ كبير فوق بالنص
        new[]
        {
            "CO BR ## ~~ ~~ ~~ ~~ B  C  T ",
            ".. .. .. ~~ ~~ ~~ ~~ .. .. ..",
            ".. .. .. .. .. .. .. .. CH ..",
            "FR .. CF .. CH ## .. C2 .. PL",
            "MA KT WH SV SV ## P  FY ## TR",
        },
        // 6 العاصفة: حلقة حول فراغ بالنص
        new[]
        {
            "M  B  GR GR ## FY FY ## CO BR",
            ".. .. .. .. .. .. .. C2 .. ..",
            "L  .. ~~ ~~ ~~ ~~ ~~ ~~ .. P ",
            "T  .. CF .. .. .. .. .. .. CH",
            "C  CH ## SV SV ## PL ## ## TR",
        },
        // 7 مطبخ النجوم: أكبر مطبخ وكل شي فيه
        new[]
        {
            "FR M  B  GR GR FY FY ## CO BR PL ##",
            ".. .. .. .. .. .. .. .. .. .. .. ..",
            "L  .. CH ~~ ~~ CH CH ~~ ~~ CH .. MA",
            "T  .. .. .. .. CF .. .. C2 .. .. KT",
            "C  P  ## ## SV SV SV ## ## TR ## WH",
        },
    };

    const string SceneFolder = "Assets/Scenes";

    // الغرض: تُبنى كل المشاهد.
    static void BuildGame()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string back = SceneManager.GetActiveScene().path;
        string l1 = FindScene("level1");
        if (l1 != null)
        {
            EditorSceneManager.OpenScene(l1, OpenSceneMode.Single);
            BuildLevel1();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
        BuildLevel2Scene();
        BuildIntroScene();
        BuildMenuScene();
        SetupBuildSettings();
        if (!string.IsNullOrEmpty(back) && File.Exists(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        Debug.Log("Kitchen Rush: MainMenu + Intro + level1 + level2 built. Build Settings: MainMenu, Intro, level1, level2. Press Play in MainMenu to test.");
    }

    // الغرض: تُبنى المرحلة الثانية في المشهد المفتوح.
    static void BuildLevel2Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildLevel2Scene();
        SetupBuildSettings();
    }

    // الغرض: يُبنى مشهد المرحلة الثانية ويُحفَظ.
    static void BuildLevel2Scene()
    {
        OpenOrNewScene("level2");
        serveAtTable = false;
        outdoor = true;
        truck = true;
        var oldYard = GameObject.Find("Backyard_Level2");
        if (oldYard != null) Object.DestroyImmediate(oldYard);
        Build("FoodTruck_Level2", TruckMap);
        truck = false;
        outdoor = false;
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }

    // الغرض: يُبنى مشهد المطعم (الفصل الثالث) ويُحفَظ.
    static void BuildLevel3Scene()
    {
        OpenOrNewScene("level3");
        serveAtTable = false;
        outdoor = false;
        truck = false;
        restaurant = true;
        Build("Restaurant_Level3", RestaurantMap);
        restaurant = false;
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }

    // الغرض: يُبنى مشهد قصة عيد ميلاد الأم (بعد الفصل الأول): المطبخ نفسه، كيكة وبالونات، الجدة تعطي نينا مفاتيح العربة، وبعدها العربة قدام البيت.
    static void BuildBirthdayScene()
    {
        OpenOrNewScene("Birthday");
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.GetComponent<Camera>() == null && go.GetComponent<Light>() == null) Object.DestroyImmediate(go);
        serveAtTable = true; outdoor = false;
        Build("Kitchen_Level1", Level1);
        var lm = GameObject.Find("Level Manager"); if (lm != null) Object.DestroyImmediate(lm);
        var chef = GameObject.Find("Chef");
        if (chef != null)
        {
            var ctl = chef.GetComponent<ChefController>(); if (ctl != null) Object.DestroyImmediate(ctl);
            var sk = chef.GetComponent<ChefSkin>(); if (sk != null) sk.showName = false;
            foreach (var tm in chef.GetComponentsInChildren<TextMesh>(true)) tm.gameObject.SetActive(false);
            var cc = chef.GetComponent<CharacterController>(); if (cc != null) Object.DestroyImmediate(cc);
            var rb = chef.GetComponent<Rigidbody>(); if (rb != null) Object.DestroyImmediate(rb);
        }
        var cam = Camera.main;
        if (cam != null) { var kc = cam.GetComponent<KitchenCamera>(); if (kc != null) Object.DestroyImmediate(kc); }

        var root = new GameObject("Birthday_Set");
        var table = GameObject.Find("DiningTable");
        Vector3 tc = table != null ? table.transform.position : new Vector3(3.7f, 0f, -0.75f);
        // كيكة
        var cake = new GameObject("Cake"); cake.transform.SetParent(root.transform); cake.transform.position = tc + new Vector3(-0.15f, 0.77f, -0.05f);
        Part(cake, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(0.42f, 0.01f, 0.42f), Mat("Cake_Plate", new Color(0.97f, 0.97f, 0.97f)));
        Part(cake, PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.32f, 0.09f, 0.32f), MatS("Cake_Pink", new Color(0.97f, 0.72f, 0.8f), 0.4f));
        Part(cake, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.24f, 0.06f, 0.24f), MatS("Cake_Cream", new Color(0.99f, 0.96f, 0.9f), 0.4f));
        for (int i = 0; i < 8; i++) { float a = i * 45f * Mathf.Deg2Rad; Part(cake, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.14f, 0.27f, Mathf.Sin(a) * 0.14f), Vector3.one * 0.035f, MatS("Cake_Berry", new Color(0.85f, 0.2f, 0.3f), 0.6f)); }
        for (int i = 0; i < 3; i++)
        {
            Part(cake, PrimitiveType.Cylinder, new Vector3(-0.05f + i * 0.05f, 0.31f, 0f), new Vector3(0.012f, 0.04f, 0.012f), Mat("Candle", new Color(0.6f, 0.8f, 0.95f)));
            Part(cake, PrimitiveType.Sphere, new Vector3(-0.05f + i * 0.05f, 0.37f, 0f), new Vector3(0.02f, 0.035f, 0.02f), MatGlow("Candle_Flame", new Color(1f, 0.75f, 0.3f), 2.5f));
        }
        var cl = new GameObject("Candle_Light").AddComponent<Light>(); cl.transform.SetParent(cake.transform, false); cl.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        cl.type = LightType.Point; cl.color = new Color(1f, 0.75f, 0.45f); cl.range = 2.5f; cl.intensity = 1.5f;
        Balloons(root.transform, tc + new Vector3(1.25f, 0f, 0.6f), 0);
        Balloons(root.transform, tc + new Vector3(-1.3f, 0f, 0.9f), 1);
        // لافتة
        var z = Level1.Length / 2f;
        for (int i = 0; i < 9; i++)
        {
            var f = Part(root, PrimitiveType.Cube, new Vector3(-1.6f + i * 0.4f, 2.45f - Mathf.Sin(i / 8f * Mathf.PI) * 0.2f, z - 0.05f), new Vector3(0.28f, 0.32f, 0.01f), Mat("Flag_" + (i % 3), i % 3 == 0 ? TruckPink : i % 3 == 1 ? new Color(0.98f, 0.85f, 0.4f) : TruckMint));
            f.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        }
        // الجدة واقفة جنب الطاولة ونينا قدامها
        Vector3 gp = tc + new Vector3(-1.75f, 0f, -0.2f);
        var granny = Chibi(root.transform, "Grandma_Standing", gp, 270f, LookGrandma(), ChibiAnim.Mode.Idle);
        granny.GetComponent<ChibiAnim>().holdOut = true;
        Vector3 np = gp + new Vector3(-1.0f, 0f, 0.0f);
        if (chef != null) { chef.transform.position = np; chef.transform.rotation = Quaternion.Euler(0f, 90f, 0f); }
        // المفاتيح بيد الجدة
        var keys = new GameObject("Truck_Keys"); keys.transform.SetParent(root.transform); keys.transform.position = gp + new Vector3(-0.32f, 0.76f, 0.2f); keys.transform.localScale = Vector3.one * 1.8f;
        var gold = MatS("Key_Gold", new Color(0.92f, 0.74f, 0.3f), 0.9f);
        Part(keys, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.05f, 0.005f, 0.05f), gold).transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        Part(keys, PrimitiveType.Cube, new Vector3(0f, -0.06f, 0f), new Vector3(0.006f, 0.08f, 0.012f), gold);
        Part(keys, PrimitiveType.Cube, new Vector3(0f, -0.09f, 0.01f), new Vector3(0.006f, 0.012f, 0.012f), gold);
        Part(keys, PrimitiveType.Sphere, new Vector3(0f, 0.035f, 0.035f), new Vector3(0.02f, 0.035f, 0.035f), MatS("Key_Charm", TruckPink, 0.5f));

        // العربة قدام البيت (بعيد عن المطبخ)
        var yard = new GameObject("Truck_Morning"); yard.transform.SetParent(root.transform);
        Vector3 o = new Vector3(60f, 0f, 0f);
        Block(yard, "Grass", o + new Vector3(0f, -0.1f, 0f), new Vector3(30f, 0.2f, 20f), TexMat("Grass", "GrassTex", GrassTex(), new Vector2(9f, 6f)), false);
        Block(yard, "Driveway", o + new Vector3(0f, 0.005f, -0.5f), new Vector3(9f, 0.02f, 4.5f), Mat("Driveway", new Color(0.72f, 0.71f, 0.68f)), false);
        Block(yard, "House", o + new Vector3(0f, 2f, 3.2f), new Vector3(14f, 4f, 0.4f), Mat("House_Cream", new Color(0.94f, 0.9f, 0.81f)), false);
        Block(yard, "Roof", o + new Vector3(0f, 4.2f, 2.6f), new Vector3(14.6f, 0.4f, 1.8f), Mat("Roof_Brown", new Color(0.55f, 0.32f, 0.25f)), false);
        Block(yard, "Sky", o + new Vector3(0f, 6f, 14f), new Vector3(80f, 30f, 0.2f), MatGlow("Morning_Sky", new Color(0.62f, 0.8f, 0.95f), 1.0f), false);
        Block(yard, "House_Door", o + new Vector3(-3.5f, 1.05f, 2.98f), new Vector3(1f, 2.1f, 0.06f), MatS("Door_Blue", new Color(0.35f, 0.5f, 0.75f), 0.4f), false);
        BuildWindow(yard, o + new Vector3(2.5f, 1.3f, 3.0f));
        Tree(yard.transform, o + new Vector3(-6.5f, 0f, 1.5f), 0);
        Tree(yard.transform, o + new Vector3(6.2f, 0f, 2.0f), 1);
        var paint = MatS("Truck_Mint", TruckMint, 0.55f); var pink = MatS("Truck_Pink", TruckPink, 0.55f);
        var glass = MatS("Truck_Glass", new Color(0.55f, 0.75f, 0.85f), 0.9f); var dark = MatS("Truck_Dark", new Color(0.12f, 0.12f, 0.14f), 0.4f);
        Vector3 t0 = o + new Vector3(0.5f, 0f, -0.5f);
        PrettyTruck(yard, t0);
        // نينا قدام العربة (بعيد عن اللوحة عشان ما يطلع الكلام فوق راسها)
        if (chef != null) { var nina2 = Object.Instantiate(chef, t0 + new Vector3(-0.6f, 0f, -2.3f), Quaternion.Euler(0f, 195f, 0f), yard.transform); nina2.name = "Nina_Truck"; }

        // اللقطات
        var shots = new List<Transform>();
        System.Func<string, Vector3, Vector3, Transform> Shot = (nm, pos, look) =>
        {
            var g = new GameObject("Shot_" + nm); g.transform.SetParent(root.transform);
            g.transform.position = pos; g.transform.rotation = Quaternion.LookRotation(look - pos); shots.Add(g.transform); return g.transform;
        };
        Shot("Party", tc + new Vector3(-1.6f, 1.9f, -3.6f), tc + new Vector3(-0.8f, 0.8f, 0f));
        Shot("Grandma", gp + new Vector3(-1.3f, 1.4f, -1.4f), gp + new Vector3(-0.2f, 1.05f, 0f));
        Shot("Keys", keys.transform.position + new Vector3(-1.0f, 0.45f, -1.9f), keys.transform.position + new Vector3(0.15f, 0.15f, 0f));
        Shot("Nina", np + new Vector3(0.9f, 1.35f, -1.6f), np + new Vector3(0f, 1.0f, 0f));
        Shot("Truck", t0 + new Vector3(-3.0f, 1.9f, -7.0f), t0 + new Vector3(0.1f, 1.35f, -0.6f));

        var cs = root.AddComponent<IntroCutscene>();
        cs.shotCams = shots.ToArray();
        cs.playLevelNumber = 5;
        cs.bookTitle = "Chapter 1  ·  A Birthday Surprise";
        cs.story = new[]
        {
            new IntroCutscene.Line(0, "", "The cake was ready! Everyone cheered for Nina."),
            new IntroCutscene.Line(0, "Mom", "Happy birthday, Nina! You baked it all by yourself!"),
            new IntroCutscene.Line(1, "Grandma", "Happy birthday, sweetheart. I have a special gift for you."),
            new IntroCutscene.Line(2, "Grandma", "These are the keys to my old food truck. It's been waiting in the garage for years."),
            new IntroCutscene.Line(3, "Nina", "Your food truck?! For me?"),
            new IntroCutscene.Line(1, "Grandma", "Your food should reach more people. Take it on the road!"),
            new IntroCutscene.Line(4, "", "The next morning, the old truck was shining in front of the house."),
            new IntroCutscene.Line(4, "Nina", "Nina's Kitchen... on wheels! Let's go!"),
        };
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        report.Add("Birthday scene built");
    }

    // الغرض: يُفتَح المشهد أو يُنشأ.
    static Scene OpenOrNewScene(string name)
    {
        if (!AssetDatabase.IsValidFolder(SceneFolder)) AssetDatabase.CreateFolder("Assets", "Scenes");
        string path = SceneFolder + "/" + name + ".unity";
        if (File.Exists(path)) return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var sc = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(sc, path);
        return sc;
    }

    // الغرض: يُبحَث عن ملف المشهد.
    static string FindScene(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Scene " + name))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p).ToLower() == name.ToLower()) return p;
        }
        return null;
    }

    // الغرض: تُرتَّب المشاهد في إعدادات البناء.
    static void SetupBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>();
        foreach (var n in new[] { "MainMenu", "Intro", "level1", "level2", "Birthday", "level3" })
        {
            string p = FindScene(n);
            if (p != null) list.Add(new EditorBuildSettingsScene(p, true));
        }
        for (int i = 1; i <= SkyMaps.Length; i++)
        {
            string p = FindScene("sky" + i);
            if (p != null) list.Add(new EditorBuildSettingsScene(p, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    // الغرض: يُبنى مشهد القصة.
    static void BuildIntroScene()
    {
        OpenOrNewScene("Intro");
        ConvertPinkMaterials();
        FindAllModels();
        report.Clear();
        foreach (var nm in new[] { "Intro_Set", "Chef" })
        {
            var old = GameObject.Find(nm);
            if (old != null) Object.DestroyImmediate(old);
        }
        var root = new GameObject("Intro_Set");
        var t = root.transform;

        Block(root, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(9f, 0.2f, 7f), TexMat("Floor_Wood_Intro", "FloorWood", WoodTex(), new Vector2(2.5f, 3.5f)), true);
        var paint = Mat("Living_Wall", new Color(0.72f, 0.82f, 0.78f));
        Block(root, "Wall_Back", new Vector3(0f, 1.5f, 2.3f), new Vector3(9f, 3f, 0.2f), paint, false);
        Block(root, "Wall_Left", new Vector3(-3.6f, 1.5f, 0f), new Vector3(0.2f, 3f, 7f), paint, false);
        Block(root, "Wall_Right", new Vector3(3.6f, 1.5f, 0f), new Vector3(0.2f, 3f, 7f), paint, false);
        var trim = Mat("Wall_Trim", new Color(0.9f, 0.86f, 0.78f));
        Block(root, "Skirting", new Vector3(0f, 0.06f, 2.19f), new Vector3(9f, 0.12f, 0.04f), trim, false);
        BuildWindow(root, new Vector3(-1.6f, 1.2f, 2.2f));
        Block(root, "Kitchen_Door_Glow", new Vector3(2.5f, 1.05f, 2.19f), new Vector3(1.0f, 2.1f, 0.02f), MatGlow("Kitchen_Glow", new Color(1f, 0.82f, 0.55f), 1.4f), false);
        Block(root, "Door_Frame_L", new Vector3(1.97f, 1.05f, 2.17f), new Vector3(0.07f, 2.15f, 0.07f), trim, false);
        Block(root, "Door_Frame_R", new Vector3(3.03f, 1.05f, 2.17f), new Vector3(0.07f, 2.15f, 0.07f), trim, false);
        Block(root, "Door_Frame_T", new Vector3(2.5f, 2.13f, 2.17f), new Vector3(1.13f, 0.07f, 0.07f), trim, false);
        var dl = new GameObject("Kitchen_Light").AddComponent<Light>();
        dl.transform.SetParent(t); dl.transform.position = new Vector3(2.5f, 1.4f, 1.8f);
        dl.type = LightType.Point; dl.color = new Color(1f, 0.8f, 0.55f); dl.range = 3.5f; dl.intensity = 2f;

        ArtFrame(t, new Vector3(0.0f, 1.75f, 2.19f), 0f, 0);
        ArtFrame(t, new Vector3(0.75f, 1.6f, 2.19f), 0f, 2);
        WavyMirror(t, new Vector3(3.49f, 1.6f, 0.3f));

        var rug = Part(root, PrimitiveType.Cylinder, new Vector3(0.2f, 0.005f, 0.6f), new Vector3(3.2f, 0.005f, 2.3f), TexMat("Rug_Living", "RugChecker", CheckerSmallTex(new Color(0.95f, 0.7f, 0.6f)), new Vector2(6f, 5f)));
        rug.name = "Rug";

        var sofa = new GameObject("Sofa");
        sofa.transform.SetParent(t);
        sofa.transform.position = new Vector3(0.2f, 0f, 1.45f);
        var blue = MatS("Sofa_Blue", DustyBlue, 0.15f);
        var blueD = MatS("Sofa_BlueDark", new Color(0.45f, 0.6f, 0.76f), 0.15f);
        Part(sofa, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(2.2f, 0.36f, 0.85f), blueD);
        Part(sofa, PrimitiveType.Cube, new Vector3(-0.52f, 0.44f, -0.04f), new Vector3(1.02f, 0.1f, 0.74f), blue);
        Part(sofa, PrimitiveType.Cube, new Vector3(0.52f, 0.44f, -0.04f), new Vector3(1.02f, 0.1f, 0.74f), blue);
        Part(sofa, PrimitiveType.Cube, new Vector3(0f, 0.72f, 0.36f), new Vector3(2.2f, 0.62f, 0.18f), blueD);
        Part(sofa, PrimitiveType.Cube, new Vector3(-1.1f, 0.5f, 0f), new Vector3(0.2f, 0.5f, 0.85f), blueD);
        Part(sofa, PrimitiveType.Cube, new Vector3(1.1f, 0.5f, 0f), new Vector3(0.2f, 0.5f, 0.85f), blueD);
        var pillow = Part(sofa, PrimitiveType.Cube, new Vector3(0.82f, 0.62f, 0.22f), new Vector3(0.36f, 0.32f, 0.12f), Mat("Pillow_Pink", new Color(1f, 0.62f, 0.7f)));
        pillow.transform.localRotation = Quaternion.Euler(-12f, -15f, 8f);
        var pillow2 = Part(sofa, PrimitiveType.Cube, new Vector3(-0.85f, 0.62f, 0.22f), new Vector3(0.36f, 0.32f, 0.12f), TexMat("Pillow_Floral", "Floral_0", FloralTex(0), Vector2.one));
        pillow2.transform.localRotation = Quaternion.Euler(-12f, 12f, -6f);
        for (int a = -1; a <= 1; a += 2)
            for (int b = -1; b <= 1; b += 2)
                Part(sofa, PrimitiveType.Cylinder, new Vector3(a * 1.0f, 0.02f, b * 0.33f), new Vector3(0.06f, 0.02f, 0.06f), Mat("Wood_Dark", new Color(0.4f, 0.28f, 0.18f)));

        var table = new GameObject("CoffeeTable");
        table.transform.SetParent(t);
        table.transform.position = new Vector3(0.2f, 0f, 0.35f);
        var wood = MatS("Table_Wood", new Color(0.86f, 0.72f, 0.5f), 0.4f);
        Part(table, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.05f, 0.62f), wood);
        for (int a = -1; a <= 1; a += 2)
            for (int b = -1; b <= 1; b += 2)
                Part(table, PrimitiveType.Cylinder, new Vector3(a * 0.52f, 0.19f, b * 0.24f), new Vector3(0.05f, 0.19f, 0.05f), wood);
        var book = new GameObject("Sketchbook");
        book.transform.SetParent(t);
        book.transform.position = new Vector3(0.05f, 0.425f, 0.32f);
        book.transform.rotation = Quaternion.Euler(0f, -8f, 0f);
        Part(book, PrimitiveType.Cube, new Vector3(0f, 0.008f, 0f), new Vector3(0.46f, 0.016f, 0.34f), Mat("Book_Cover", new Color(0.32f, 0.45f, 0.62f)));
        var page = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(page.GetComponent<Collider>());
        page.name = "Drawing";
        page.transform.SetParent(book.transform, false);
        page.transform.localPosition = new Vector3(0f, 0.0175f, 0f);
        page.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        page.transform.localScale = new Vector3(0.44f, 0.32f, 1f);
        var drawMat = TexMat("Drawing_Restaurant", "RestaurantSketch", RestaurantSketchTex(), Vector2.one);
        if (drawMat.HasProperty("_Smoothness")) drawMat.SetFloat("_Smoothness", 0f);
        page.GetComponent<Renderer>().sharedMaterial = drawMat;
        var pencil = Part(book, PrimitiveType.Cylinder, new Vector3(0.3f, 0.02f, 0.05f), new Vector3(0.012f, 0.09f, 0.012f), Mat("Pencil", new Color(1f, 0.8f, 0.25f)));
        pencil.transform.localRotation = Quaternion.Euler(90f, 30f, 0f);

        var arm = new GameObject("Armchair");
        arm.transform.SetParent(t);
        arm.transform.position = new Vector3(-1.85f, 0f, 0.75f);
        arm.transform.rotation = Quaternion.Euler(0f, 282f, 0f);
        var mustard = MatS("Armchair_Mustard", new Color(0.93f, 0.72f, 0.33f), 0.15f);
        Part(arm, PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), new Vector3(0.85f, 0.4f, 0.8f), mustard);
        Part(arm, PrimitiveType.Cube, new Vector3(0f, 0.75f, 0.34f), new Vector3(0.85f, 0.65f, 0.14f), mustard);
        Part(arm, PrimitiveType.Cube, new Vector3(-0.38f, 0.55f, 0f), new Vector3(0.12f, 0.3f, 0.8f), mustard);
        Part(arm, PrimitiveType.Cube, new Vector3(0.38f, 0.55f, 0f), new Vector3(0.12f, 0.3f, 0.8f), mustard);
        Chibi(arm.transform, "Grandma", arm.transform.position + arm.transform.forward * 0.03f, 102f, LookGrandma(), ChibiAnim.Mode.Sit);

        var lamp = new GameObject("FloorLamp");
        lamp.transform.SetParent(t);
        lamp.transform.position = new Vector3(-1.2f, 0f, 1.85f);
        Part(lamp, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.02f, 0.3f), Mat("Appliance_Dark", new Color(0.2f, 0.2f, 0.2f)));
        Part(lamp, PrimitiveType.Cylinder, new Vector3(0f, 0.75f, 0f), new Vector3(0.025f, 0.75f, 0.025f), MatS("Brass", new Color(0.85f, 0.68f, 0.3f), 0.8f));
        Part(lamp, PrimitiveType.Cylinder, new Vector3(0f, 1.55f, 0f), new Vector3(0.42f, 0.16f, 0.42f), MatGlow("Lamp_Shade", new Color(1f, 0.9f, 0.6f), 0.8f));
        var ll = new GameObject("Lamp_Light").AddComponent<Light>();
        ll.transform.SetParent(lamp.transform, false);
        ll.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        ll.type = LightType.Point; ll.color = new Color(1f, 0.8f, 0.55f); ll.range = 4f; ll.intensity = 2.2f;
        BigPlant(t, new Vector3(1.62f, 0f, 1.85f), 3);
        BigPlant(t, new Vector3(-2.9f, 0f, 1.7f), 1);
        CutePlant(t, new Vector3(-1.6f, 1.21f, 2.1f), 0.3f, 5);

        BuildChef(new Vector3(0.0f, 0f, 1.43f));
        var chef = GameObject.Find("Chef");
        if (chef != null)
        {
            if (MixamoNina) ApplyCharacter(chef);
            chef.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var cc = chef.GetComponent<ChefController>(); if (cc != null) Object.DestroyImmediate(cc);
            var ch = chef.GetComponent<CharacterController>(); if (ch != null) Object.DestroyImmediate(ch);
            var sk = chef.GetComponent<ChefSkin>(); if (sk != null) { sk.showName = false; sk.accessories = false; }
            var an = chef.GetComponentInChildren<Animator>();
            var lieCtrl = PoseController("lay", "LieAnimator");
            if (lieCtrl == null) lieCtrl = SitController();
            if (an != null && lieCtrl != null) an.runtimeAnimatorController = lieCtrl;
        }

        var cup = new GameObject("Matcha");
        cup.transform.SetParent(t);
        cup.transform.position = new Vector3(0.52f, 0.425f, 0.4f);
        var ceramic = MatS("Cup_Cream", new Color(0.98f, 0.95f, 0.88f), 0.7f);
        Part(cup, PrimitiveType.Cylinder, new Vector3(0f, 0.006f, 0f), new Vector3(0.16f, 0.006f, 0.16f), ceramic).name = "Saucer";
        Part(cup, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(0.09f, 0.044f, 0.09f), ceramic).name = "Cup";
        Part(cup, PrimitiveType.Cylinder, new Vector3(0f, 0.092f, 0f), new Vector3(0.078f, 0.003f, 0.078f), MatS("Matcha", new Color(0.55f, 0.75f, 0.35f), 0.6f)).name = "Matcha";
        Part(cup, PrimitiveType.Sphere, new Vector3(0f, 0.095f, 0f), new Vector3(0.03f, 0.004f, 0.02f), Mat("Matcha_Foam", new Color(0.85f, 0.95f, 0.7f))).name = "LatteArt";
        var ring = Part(cup, PrimitiveType.Cube, new Vector3(0.055f, 0.055f, 0f), new Vector3(0.014f, 0.045f, 0.03f), ceramic);
        ring.name = "Handle";

        var cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera");
            g.tag = "MainCamera";
            cam = g.AddComponent<Camera>();
            g.AddComponent<AudioListener>();
        }
        var oldFollow = cam.GetComponent<KitchenCamera>();
        if (oldFollow != null) Object.DestroyImmediate(oldFollow);
        cam.transform.position = new Vector3(0.2f, 1.7f, -3.2f);
        cam.transform.LookAt(new Vector3(0.1f, 0.8f, 1.2f));
        cam.fieldOfView = 45f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.08f, 0.07f);
        var data = cam.GetUniversalAdditionalCameraData();
        if (data != null) { data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
        SetupLights(root, 6, 4);
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { l.intensity = 1.3f; l.transform.rotation = Quaternion.Euler(35f, 200f, 0f); }
        SetupPost(root);

        var cut = new GameObject("Intro Cutscene").AddComponent<IntroCutscene>();
        cut.transform.SetParent(t);
        cut.nina = chef != null ? chef.transform : null;
        cut.sketch = book.transform;
        cut.door = new Vector3(2.5f, 1.2f, 2.2f);
        var gran = arm.transform.Find("Grandma");
        cut.granny = gran != null ? gran.transform : arm.transform;
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Kitchen Rush: Intro built.\n" + string.Join("\n", report));
    }

    // الغرض: تُرسَم رسمة المطعم.
    static Texture2D RestaurantSketchTex()
    {
        int W = 512, H = 372;
        var tex = new Texture2D(W, H);
        var paper = new Color(0.99f, 0.97f, 0.92f);
        var px = new Color[W * H];
        for (int i = 0; i < px.Length; i++) px[i] = paper;
        System.Action<int, int, Color> dot = (x, y, c) => { if (x >= 0 && x < W && y >= 0 && y < H) px[y * W + x] = c; };
        System.Action<float, float, float, float, Color, int> line = (x0, y0, x1, y1, c, th) =>
        {
            int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)));
            for (int i = 0; i <= steps; i++)
            {
                float k = steps == 0 ? 0f : i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, k)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, k));
                for (int a = -th; a <= th; a++) for (int b = -th; b <= th; b++) dot(x + a, y + b, c);
            }
        };
        System.Action<int, int, int, int, Color> fill = (x0, y0, x1, y1, c) =>
        {
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) dot(x, y, Color.Lerp(px[Mathf.Clamp(y, 0, H - 1) * W + Mathf.Clamp(x, 0, W - 1)], c, 0.55f));
        };
        var pen = new Color(0.25f, 0.25f, 0.3f);
        var pink = new Color(1f, 0.55f, 0.65f);
        var blue = new Color(0.5f, 0.7f, 0.9f);
        var warm = new Color(1f, 0.85f, 0.45f);
        for (int y = 30; y < H; y += 26) line(0, y, W, y, new Color(0.85f, 0.9f, 0.97f), 0);
        fill(110, 60, 400, 250, new Color(0.98f, 0.92f, 0.82f));
        line(110, 60, 110, 250, pen, 1); line(400, 60, 400, 250, pen, 1); line(110, 250, 400, 250, pen, 1); line(105, 60, 405, 60, pen, 1);
        for (int i = 0; i < 10; i++)
        {
            int x0 = 100 + i * 31;
            fill(x0, 250, x0 + 31, 285, i % 2 == 0 ? pink : Color.white);
            line(x0, 285, x0 + 15, 295, pen, 0); line(x0 + 15, 295, x0 + 31, 285, pen, 0);
        }
        line(100, 250, 410, 250, pen, 1); line(100, 285, 410, 285, pen, 0);
        fill(170, 296, 340, 340, blue);
        line(170, 296, 340, 296, pen, 1); line(170, 340, 340, 340, pen, 1); line(170, 296, 170, 340, pen, 1); line(340, 296, 340, 340, pen, 1);
        for (int i = 0; i < 6; i++) line(190 + i * 25, 310, 202 + i * 25, 328, Color.white, 1);
        fill(225, 60, 285, 175, new Color(0.85f, 0.55f, 0.4f));
        line(225, 60, 225, 175, pen, 1); line(285, 60, 285, 175, pen, 1); line(225, 175, 285, 175, pen, 1);
        foreach (int wx in new[] { 135, 310 })
        {
            fill(wx, 120, wx + 65, 200, warm);
            line(wx, 120, wx + 65, 120, pen, 1); line(wx, 200, wx + 65, 200, pen, 1); line(wx, 120, wx, 200, pen, 1); line(wx + 65, 120, wx + 65, 200, pen, 1);
            line(wx + 32, 120, wx + 32, 200, pen, 0); line(wx, 160, wx + 65, 160, pen, 0);
        }
        for (int i = 0; i < 2; i++)
        {
            int cx = i == 0 ? 80 : 430;
            fill(cx - 14, 60, cx + 14, 88, new Color(0.9f, 0.55f, 0.35f));
            for (int a = 0; a < 360; a += 4) dot(cx + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * 24), 112 + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * 22), new Color(0.35f, 0.65f, 0.35f));
            line(cx, 88, cx, 100, pen, 0);
        }
        foreach (var hpos in new[] { new Vector2(60, 300), new Vector2(450, 320), new Vector2(470, 200) })
        {
            for (int a = 0; a < 360; a += 3)
            {
                float r = a * Mathf.Deg2Rad;
                float hx = 16f * Mathf.Pow(Mathf.Sin(r), 3), hy = 13f * Mathf.Cos(r) - 5f * Mathf.Cos(2 * r) - 2f * Mathf.Cos(3 * r) - Mathf.Cos(4 * r);
                dot(Mathf.RoundToInt(hpos.x + hx * 0.7f), Mathf.RoundToInt(hpos.y + hy * 0.7f), pink);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // الغرض: يُبنى مشهد القائمة.
    static void BuildMenuScene()
    {
        OpenOrNewScene("MainMenu");
        ConvertPinkMaterials();
        FindAllModels();
        var old = GameObject.Find("Menu_Set");
        if (old != null) Object.DestroyImmediate(old);
        var oldChef = GameObject.Find("Chef");
        if (oldChef != null) Object.DestroyImmediate(oldChef);
        var root = new GameObject("Menu_Set");

        float ty = 0.75f;
        Block(root, "Table", new Vector3(0.4f, ty - 0.03f, 0.2f), new Vector3(6f, 0.06f, 4f), TexMat("Table_LightWood", "LightWood", LightWoodTex(), new Vector2(2.2f, 1.6f)), false);
        Block(root, "Floor", new Vector3(0f, -0.1f, 0f), new Vector3(14f, 0.2f, 10f), Mat("Floor_Dark", new Color(0.3f, 0.2f, 0.14f)), false);

        var mat = Part(root, PrimitiveType.Cube, new Vector3(0.62f, ty + 0.002f, 0.12f), new Vector3(1.15f, 0.004f, 0.85f), TexMat("Placemat", "PlacematChecker", CheckerSmallTex(new Color(0.62f, 0.75f, 0.92f)), new Vector2(5f, 4f)));
        mat.transform.rotation = Quaternion.Euler(0f, 6f, 0f);

        var book = new GameObject("Sketchbook");
        book.transform.SetParent(root.transform);
        book.transform.position = new Vector3(0.6f, ty + 0.006f, 0.1f);
        book.transform.rotation = Quaternion.Euler(0f, -9f, 0f);
        Part(book, PrimitiveType.Cube, new Vector3(0f, 0.01f, 0f), new Vector3(0.74f, 0.02f, 0.54f), Mat("Book_Cover", new Color(0.32f, 0.45f, 0.62f)));
        var page = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(page.GetComponent<Collider>());
        page.name = "Drawing";
        page.transform.SetParent(book.transform, false);
        page.transform.localPosition = new Vector3(0f, 0.0215f, 0f);
        page.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        page.transform.localScale = new Vector3(0.7f, 0.5f, 1f);
        var drawMat = TexMat("Drawing_Restaurant", "RestaurantSketch", RestaurantSketchTex(), Vector2.one);
        if (drawMat.HasProperty("_Smoothness")) drawMat.SetFloat("_Smoothness", 0f);
        page.GetComponent<Renderer>().sharedMaterial = drawMat;
        for (int i = 0; i < 12; i++)
            Part(book, PrimitiveType.Cylinder, new Vector3(-0.33f + i * 0.06f, 0.025f, 0.275f), new Vector3(0.018f, 0.004f, 0.018f), MatS("Chrome", new Color(0.85f, 0.86f, 0.88f), 0.85f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        Color[] pens = { new Color(1f, 0.55f, 0.65f), new Color(1f, 0.82f, 0.3f), new Color(0.5f, 0.75f, 0.45f) };
        for (int i = 0; i < 3; i++)
        {
            var pen = Part(root, PrimitiveType.Cylinder, new Vector3(1.08f + i * 0.05f, ty + 0.012f, -0.05f + i * 0.03f), new Vector3(0.022f, 0.13f, 0.022f), Mat("Pencil_" + i, pens[i]));
            pen.transform.rotation = Quaternion.Euler(90f, 12f + i * 9f, 0f);
            var tip = Part(root, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.022f, 0.035f, 0.022f), Mat("Pencil_Tip", new Color(0.95f, 0.85f, 0.7f)));
            tip.transform.position = pen.transform.position + pen.transform.up * 0.13f;
        }

        var cup = new GameObject("CoffeeCup");
        cup.transform.SetParent(root.transform);
        cup.transform.position = new Vector3(1.12f, ty, 0.5f);
        cup.transform.localScale = Vector3.one * 1.45f;
        var ceramic = MatS("Cup_Cream", new Color(0.98f, 0.95f, 0.88f), 0.7f);
        var white = ceramic;
        Part(cup, PrimitiveType.Cylinder, new Vector3(0f, 0.008f, 0f), new Vector3(0.26f, 0.008f, 0.26f), white).name = "Saucer";
        Part(cup, PrimitiveType.Cylinder, new Vector3(0f, 0.075f, 0f), new Vector3(0.15f, 0.065f, 0.15f), ceramic).name = "Cup";
        Part(cup, PrimitiveType.Cylinder, new Vector3(0f, 0.137f, 0f), new Vector3(0.13f, 0.003f, 0.13f), MatS("Matcha", new Color(0.55f, 0.74f, 0.36f), 0.6f)).name = "Matcha";
        Part(cup, PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(0.152f, 0.012f, 0.152f), Mat("Cup_Band", new Color(0.62f, 0.78f, 0.55f))).name = "Band";
        Part(cup, PrimitiveType.Sphere, new Vector3(-0.012f, 0.14f, 0.008f), new Vector3(0.035f, 0.004f, 0.035f), Mat("Matcha_Foam", new Color(0.9f, 0.96f, 0.82f)));
        Part(cup, PrimitiveType.Sphere, new Vector3(0.012f, 0.14f, 0.008f), new Vector3(0.035f, 0.004f, 0.035f), Mat("Matcha_Foam", new Color(0.9f, 0.96f, 0.82f)));
        Part(cup, PrimitiveType.Sphere, new Vector3(0f, 0.14f, -0.014f), new Vector3(0.03f, 0.004f, 0.03f), Mat("Matcha_Foam", new Color(0.9f, 0.96f, 0.82f)));
        var handle = Part(cup, PrimitiveType.Cube, new Vector3(0.09f, 0.08f, 0f), new Vector3(0.022f, 0.07f, 0.04f), ceramic);
        handle.name = "Handle";

        var plate = new GameObject("Cookies");
        plate.transform.SetParent(root.transform);
        plate.transform.position = new Vector3(1.32f, ty, -0.3f);
        Part(plate, PrimitiveType.Cylinder, new Vector3(0f, 0.006f, 0f), new Vector3(0.3f, 0.006f, 0.3f), white);
        for (int i = 0; i < 3; i++)
        {
            var ck = Part(plate, PrimitiveType.Cylinder, new Vector3((i - 1) * 0.07f, 0.02f + i * 0.008f, (i % 2) * 0.04f), new Vector3(0.1f, 0.008f, 0.1f), Mat("Cookie", new Color(0.82f, 0.6f, 0.35f)));
            ck.transform.rotation = Quaternion.Euler(8f * (i - 1), 0f, 6f);
            Part(plate, PrimitiveType.Sphere, ck.transform.localPosition + new Vector3(0.015f, 0.006f, 0f), new Vector3(0.018f, 0.008f, 0.018f), Mat("Choc", new Color(0.3f, 0.18f, 0.1f)));
        }
        CutePlant(root.transform, new Vector3(1.62f, ty, 0.95f), 0.42f, 3);

        var cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera");
            g.tag = "MainCamera";
            cam = g.AddComponent<Camera>();
            g.AddComponent<AudioListener>();
        }
        var oldFollow = cam.GetComponent<KitchenCamera>();
        if (oldFollow != null) Object.DestroyImmediate(oldFollow);
        cam.transform.position = new Vector3(0.15f, 2.15f, -0.95f);
        cam.transform.LookAt(new Vector3(0.35f, ty, 0.25f));
        cam.fieldOfView = 42f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.12f, 0.1f);
        var data = cam.GetUniversalAdditionalCameraData();
        if (data != null) { data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
        SetupLights(root, 6, 4);
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { l.intensity = 1.25f; l.color = new Color(1f, 0.93f, 0.84f); l.transform.rotation = Quaternion.Euler(70f, 200f, 0f); l.shadowStrength = 0.35f; }
        SetupPost(root);
        SoftMenuPost(root);
        GameObject chef = null;

        var menu = new GameObject("Main Menu").AddComponent<MainMenu>();
        menu.transform.SetParent(root.transform);
        if (chef != null) menu.preview = chef.transform;
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }

    static GameObject mCounter, mSink, mTrash, mBoard, mKnife, mPlate, mPot, mPan, mFridge;
    static GameObject mPlantBig, mPlantSmall, mRug, mShelf, mLamp, mCoffee, mToaster, mStool, mWhisk;
    static readonly Dictionary<Ingredient, GameObject> mFood = new Dictionary<Ingredient, GameObject>();
    static readonly Dictionary<Ingredient, GameObject> mDisplay = new Dictionary<Ingredient, GameObject>();
    static readonly Dictionary<string, GameObject> mDeco = new Dictionary<string, GameObject>();
    static readonly Dictionary<Ingredient, GameObject> mProcessed = new Dictionary<Ingredient, GameObject>();
    static readonly Dictionary<string, GameObject> mDish = new Dictionary<string, GameObject>();
    static List<string> modelPaths;
    static readonly List<string> report = new List<string>();

    // الغرض: تُجلَب الموديلات من KitchenArt.
    static void FindAllModels()
    {
        KitchenArt.EnsureGenerated();
        modelPaths = new List<string>();
        foreach (var t in new[] { "t:Prefab", "t:Model" })
            foreach (var guid in AssetDatabase.FindAssets(t, new[] { KitchenArt.Folder }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.StartsWith(MatFolder)) continue;
                if (!modelPaths.Contains(p)) modelPaths.Add(p);
            }
        report.Clear();

        mCounter = Find("Counter", new[] { "kitchencabinet", "kitchen-cabinet", "cabinet", "cupboard", "drawer" }, new[] { "wall", "corner", "upper", "hanging", "top", "door", "sink", "stove", "oven", "glass", "tv", "bed", "bath" });
        mSink = Find("Sink", new[] { "kitchen-sink", "sink", "kitchencounter" }, new[] { "bath", "toilet" });
        mTrash = Find("Trash", new[] { "trash-can", "trashcan", "garbage", "trash", "bin" }, new[] { "cabinet", "bag" });
        mBoard = Find("Cutting board", new[] { "cutting-board", "chopping-board", "cuttingboard", "board" }, new[] { "skate", "sign", "black", "cupboard" });
        mKnife = Find("Knife", new[] { "knife", "cleaver" }, new[] { "fork", "block" });
        mPlate = Find("Plate", new[] { "plate", "dish" }, new[] { "broken", "rack", "washer", "dishes", "full" });
        mPot = Find("Pot", new[] { "pot", "cooking-pot", "saucepan" }, new[] { "potato", "plant", "flower", "lid", "teapot" });
        mPan = Find("Pan", new[] { "frying-pan", "pan" }, new[] { "pancake", "panel", "dustpan" });
        mFridge = Find("Fridge", new[] { "kitchenfridgelarge", "kitchenfridge", "fridge", "refrigerator" }, new[] { "small", "built" });
        mPlantBig = Find("Big plant", new[] { "pottedplant", "plant-large", "plantlarge", "potted-plant", "plant" }, new[] { "small", "seed", "egg" });
        mPlantSmall = Find("Small plant", new[] { "plantsmall1", "plantsmall", "plant-small", "cactus", "succulent" }, null);
        mRug = Find("Rug", new[] { "rugrounded", "ruground", "rug" }, null);
        mShelf = Find("Shelf", new[] { "bookcaseopen", "bookcase", "shelf" }, new[] { "low", "books" });
        mLamp = Find("Floor lamp", new[] { "lamproundfloor", "lampsquarefloor", "floorlamp", "lamp" }, new[] { "wall", "table", "ceiling" });
        mCoffee = Find("Coffee machine", new[] { "kitchencoffeemachine", "coffeemachine", "coffee" }, new[] { "table", "cup", "mug" });
        mToaster = Find("Toaster", new[] { "toaster", "kitchenblender", "blender", "kitchenmicrowave", "microwave" }, null);
        mStool = Find("Stool", new[] { "stoolbar", "stool" }, null);
        mWhisk = Find("Whisk", new[] { "whisk" }, null);

        mFood.Clear();
        mFood[Ingredient.Lettuce] = Find("Lettuce", new[] { "lettuce-whole" }, null);
        mFood[Ingredient.Tomato] = Find("Tomato", new[] { "tomato" }, null);
        mFood[Ingredient.Meat] = Find("Meat", new[] { "burgerpatty-raw" }, null);
        mFood[Ingredient.Bun] = Find("Bun", new[] { "burger-bread" }, null);
        mFood[Ingredient.Potato] = Find("Potato", new[] { "potato" }, null);
        mFood[Ingredient.Cheese] = Find("Cheese", new[] { "cheese" }, null);
        mFood[Ingredient.Coffee] = Find("Coffee cup", new[] { "mug" }, null);
        mFood[Ingredient.Matcha] = Find("Matcha cup", new[] { "cup" }, null);
        mFood[Ingredient.Milk] = Find("Milk", new[] { "carton" }, null);
        mFood[Ingredient.Cereal] = Find("Cereal bowl dry", new[] { "bowl-dry" }, null);

        mDisplay.Clear();
        mDisplay[Ingredient.Coffee] = Find("Show coffee", new[] { "show-coffee" }, null);
        mDisplay[Ingredient.Matcha] = Find("Show matcha", new[] { "show-matcha" }, null);
        mDisplay[Ingredient.Cereal] = Find("Show cereal", new[] { "show-cereal" }, null);
        mDisplay[Ingredient.Bun] = Find("Show bread", new[] { "show-bread" }, null);
        mDisplay[Ingredient.Cheese] = Find("Show cheese", new[] { "show-cheese" }, null);
        mDisplay[Ingredient.Lettuce] = Find("Show lettuce", new[] { "show-lettuce" }, null);
        mDisplay[Ingredient.Tomato] = Find("Show tomato", new[] { "show-tomato" }, null);
        mDisplay[Ingredient.Milk] = Find("Show milk", new[] { "show-milk" }, null);
        mDeco.Clear();
        foreach (var n in new[] { "fruit-bowl", "jar-set", "bottles", "utensil-crock", "pan", "spice-rack", "book-stack", "flour-sack", "onion-basket", "mixing-bowls", "plate", "cutting-board", "mug" })
            mDeco[n] = Find("Deco " + n, new[] { n }, null);

        mProcessed.Clear();
        mProcessed[Ingredient.Lettuce] = Find("Lettuce chopped", new[] { "lettuce" }, null);
        mProcessed[Ingredient.Tomato] = Find("Tomato slice", new[] { "tomato-slice" }, null);
        mProcessed[Ingredient.Cheese] = Find("Cheese slices", new[] { "cheese-singles" }, null);
        mProcessed[Ingredient.Meat] = Find("Meat cooked", new[] { "burgerpatty-cooked" }, null);
        mProcessed[Ingredient.Coffee] = Find("Coffee ready", new[] { "cup-coffee" }, null);
        mProcessed[Ingredient.Matcha] = Find("Matcha ready", new[] { "cup-tea" }, null);
        mProcessed[Ingredient.Cereal] = Find("Cereal bowl", new[] { "bowl-cereal" }, null);

        mDish.Clear();
        mDish["SALAD"] = Find("Dish salad", new[] { "salad" }, null);
        mDish["CHEESE SALAD"] = mDish["SALAD"];
        mDish["SANDWICH"] = Find("Dish sandwich", new[] { "sandwich" }, null);
        mDish["BURGER"] = Find("Dish burger", new[] { "burger" }, null);
        mDish["CHEESEBURGER"] = Find("Dish cheeseburger", new[] { "cheeseburger" }, null);
        mDish["FRIES"] = Find("Dish fries", new[] { "fries" }, null);
        mDish["BIRTHDAY CAKE"] = CakeDishPrefab();
        mDish["COFFEE"] = Find("Dish coffee", new[] { "cup-coffee" }, null);
        mDish["MATCHA LATTE"] = Find("Dish matcha", new[] { "cup-tea" }, null);
        mDish["CORNFLAKES"] = Find("Dish cereal", new[] { "bowl-cereal" }, null);
    }

    // الغرض: تُصلَح المواد الوردية.
    static void ConvertPinkMaterials()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.StartsWith(MatFolder)) continue;
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) continue;
            var sh = m.shader;
            bool bad = sh == null || !sh.isSupported || sh.name == "Standard" || sh.name == "Standard (Specular setup)"
                       || sh.name.StartsWith("Legacy Shaders") || sh.name.Contains("InternalError");
            if (!bad) continue;
            Color c = ReadColor(m, "_Color", Color.white);
            Texture t = ReadTex(m, "_MainTex");
            float gloss = ReadFloat(m, "_Glossiness", 0.3f);
            m.shader = lit;
            m.SetColor("_BaseColor", c);
            if (t != null) m.SetTexture("_BaseMap", t);
            m.SetFloat("_Smoothness", Mathf.Clamp01(gloss * 0.6f));
            EditorUtility.SetDirty(m);
            n++;
        }
        if (n > 0) { AssetDatabase.SaveAssets(); Debug.Log("Kitchen Rush: converted " + n + " pink materials to URP."); }
    }

    // الغرض: تُقرَأ قيمة محفوظة في مادة.
    static SerializedProperty Saved(Material m, string list, string prop)
    {
        var so = new SerializedObject(m);
        var arr = so.FindProperty("m_SavedProperties." + list);
        if (arr == null) return null;
        for (int i = 0; i < arr.arraySize; i++)
        {
            var e = arr.GetArrayElementAtIndex(i);
            var first = e.FindPropertyRelative("first");
            if (first != null && first.stringValue == prop) return e.FindPropertyRelative("second");
        }
        return null;
    }

    // الغرض: يُقرَأ لون من مادة.
    static Color ReadColor(Material m, string prop, Color def)
    {
        if (m.HasProperty(prop)) return m.GetColor(prop);
        var v = Saved(m, "m_Colors", prop);
        return v != null ? v.colorValue : def;
    }

    // الغرض: تُقرَأ صورة من مادة.
    static Texture ReadTex(Material m, string prop)
    {
        if (m.HasProperty(prop)) return m.GetTexture(prop);
        var v = Saved(m, "m_TexEnvs", prop);
        if (v == null) return null;
        var t = v.FindPropertyRelative("m_Texture");
        return t != null ? t.objectReferenceValue as Texture : null;
    }

    // الغرض: يُقرَأ رقم من مادة.
    static float ReadFloat(Material m, string prop, float def)
    {
        if (m.HasProperty(prop)) return m.GetFloat(prop);
        var v = Saved(m, "m_Floats", prop);
        return v != null ? v.floatValue : def;
    }

    // الغرض: يُوحَّد شكل اسم الملف.
    static string Norm(string path)
    {
        return Path.GetFileNameWithoutExtension(path).ToLower().Replace('_', '-').Replace(' ', '-');
    }

    // الغرض: يُبحَث عن موديل بالاسم.
    static GameObject Find(string what, string[] keys, string[] exclude)
    {
        string hit = null;
        foreach (var k in keys)
        {
            foreach (var p in modelPaths) if (Norm(p) == k) { hit = p; break; }
            if (hit != null) break;
        }
        if (hit == null)
            foreach (var k in keys)
            {
                foreach (var p in modelPaths)
                {
                    string n = Norm(p);
                    if (!n.Contains(k)) continue;
                    bool bad = false;
                    if (exclude != null) foreach (var e in exclude) if (n.Contains(e)) bad = true;
                    if (!bad) { hit = p; break; }
                }
                if (hit != null) break;
            }
        report.Add(what + ": " + (hit != null ? hit : "(not found, using simple shape)"));
        return hit != null ? AssetDatabase.LoadAssetAtPath<GameObject>(hit) : null;
    }

    // الغرض: تُبنى المرحلة من الخريطة.
    static void Build(string rootName, string[] map)
    {
        ApplyStyle();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();

        ConvertPinkMaterials();
        FindAllModels();

        var old = GameObject.Find(rootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var oldChef = GameObject.Find("Chef");
        if (oldChef != null) Undo.DestroyObjectImmediate(oldChef);

        var root = new GameObject(rootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Kitchen");

        var rows = new List<string[]>();
        foreach (var r in map) rows.Add(r.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
        hasFridgeTile = false;
        foreach (var r in rows) foreach (var code in r) if (code == "FR") hasFridgeTile = true;
        int R = rows.Count, C = rows[0].Length;

        if (sky) BuildSky(root, rows, C, R); else if (truck) BuildTruck(root, C, R); else if (restaurant) BuildRestaurant(root, C, R); else if (outdoor) BuildYard(root, C, R); else BuildRoom(root, C, R);

        Vector3 chefPos = Vector3.zero;
        bool ovenDone = false;
        for (int r = 0; r < R; r++)
        {
            for (int c = 0; c < C; c++)
            {
                string code = rows[r][c];
                Vector3 pos = new Vector3(c - (C - 1) / 2f, 0f, (R - 1) / 2f - r);
                float face = Facing(r, c, R, C);
                switch (code)
                {
                    case "##":
                        bool corner = (r == 0 || r == R - 1) && (c == 0 || c == C - 1);
                        if (corner) DecorCounter(root, pos, face, r * 7 + c);
                        else Counter(root, sky && (((c > 0 && rows[r][c - 1] == "~~") && (c < C - 1 && rows[r][c + 1] == "~~")) || ((r > 0 && rows[r - 1][c] == "~~") && (r < R - 1 && rows[r + 1][c] == "~~"))) ? "Counter_Pass" : "Counter", pos, face, !outdoor && r == 0 && !ovenDone && c > C / 2 && (ovenDone = true));
                        break;
                    case "L": CrateTile(root, pos, face, Ingredient.Lettuce); break;
                    case "T": CrateTile(root, pos, face, Ingredient.Tomato); break;
                    case "M": CrateTile(root, pos, face, Ingredient.Meat); break;
                    case "B": CrateTile(root, pos, face, Ingredient.Bun); break;
                    case "P": CrateTile(root, pos, face, Ingredient.Potato); break;
                    case "C": CrateTile(root, pos, face, Ingredient.Cheese); break;
                    case "CO": CrateTile(root, pos, face, Ingredient.Coffee); break;
                    case "MA": CrateTile(root, pos, face, Ingredient.Matcha); break;
                    case "MI": CrateTile(root, pos, face, Ingredient.Milk); break;
                    case "CR": CrateTile(root, pos, face, Ingredient.Cereal); break;
                    case "BR": BrewTile(root, pos, face); break;
                    case "KT": KettleTile(root, pos, face); break;
                    case "WH": WhiskTile(root, pos, face); break;
                    case "FR": FridgeTile(root, pos, face); break;
                    case "CH": ChopTile(root, pos, face); break;
                    case "GR": GrillTile(root, pos, face); break;
                    case "FY": FryerTile(root, pos, face); break;
                    case "FL": CrateTile(root, pos, face, Ingredient.Flour); break;
                    case "EG": CrateTile(root, pos, face, Ingredient.Egg); break;
                    case "ST": CrateTile(root, pos, face, Ingredient.Strawberry); break;
                    case "MX": MixTile(root, pos, face); break;
                    case "OV": OvenTile(root, pos, face); break;
                    case "PL": PlatesTile(root, pos, face); break;
                    case "SV": ServeTile(root, pos); break;
                    case "TR": TrashTile(root, pos, face); break;
                    case "CF": chefPos = pos; break;
                    case "C2": { var sp = new GameObject("Spawn_1"); sp.transform.SetParent(root.transform); sp.transform.position = pos; } break;
                    case "~~": Invisible(root, "Gap (invisible)", pos + Vector3.up * 1.2f, new Vector3(1f, 2.4f, 1f)); break;
                }
            }
        }

        if (sky) SkyRestyle(root);
        if (!outdoor && !restaurant && !sky) AddClutter(root, rows, R, C);
        if (Modern && !sky) IslandExtras(root, rows, R, C);
        BuildChef(chefPos + Vector3.up * 0.05f);
        var chefGo = GameObject.Find("Chef");
        if (chefGo != null && MixamoNina && ApplyCharacter(chefGo)) report.Add("Character: model from " + CharFolder);
        AddLevelManager(root);
        SetupCamera();
        SetupLights(root, C, R);
        SetupPost(root);

        AssetDatabase.SaveAssets();
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log("Kitchen Rush: " + rootName + " built.\n" + string.Join("\n", report));
    }

    // ===== إعادة البناء بدون قائمة Tools: يكفي وجود ملف rebuild.txt =====
    const string RebuildFlag = "Assets/KitchenRush/rebuild.txt";

    // الغرض: يُراقَب ملف rebuild.txt، وإذا انوجد تُعاد صناعة الموديلات والمشاهد ثم يُحذَف.
    [InitializeOnLoadMethod]
    static void WatchRebuild()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(RebuildFlag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset(RebuildFlag);
            File.Delete(RebuildFlag);
            KitchenArt.Generate();
            string back = SceneManager.GetActiveScene().path;
            string l1 = FindScene("level1");
            if (l1 != null)
            {
                EditorSceneManager.OpenScene(l1, OpenSceneMode.Single);
                BuildLevel1();
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            }
            BuildLevel2Scene();
            BuildLevel3Scene();
            BuildBirthdayScene();
            BuildIntroScene();
            BuildMenuScene();
            SetupBuildSettings();
            if (!string.IsNullOrEmpty(back) && File.Exists(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
            Debug.Log("Kitchen Rush: rebuilt art + level1 + level2 + level3 + birthday + menu.");
        };
    }

    // الغرض: يُملأ المطبخ بأغراض زينة على الكاونترات والجدران والأرض بدون ما تعيق اللعب.
    static void AddClutter(GameObject root, List<string[]> rows, int R, int C)
    {
        var deco = new GameObject("Clutter");
        deco.transform.SetParent(root.transform);
        var d = deco.transform;
        string[] counterSet = { "fruit-bowl", "jar-set", "bottles", "utensil-crock", "spice-rack", "mixing-bowls", "book-stack", "plate" };
        int k = 0;
        for (int r = 0; r < R; r++)
            for (int c = 0; c < C; c++)
            {
                if (rows[r][c] != "##") continue;
                bool corner = (r == 0 || r == R - 1) && (c == 0 || c == C - 1);
                if (corner) continue;
                Vector3 pos = new Vector3(c - (C - 1) / 2f, 0f, (R - 1) / 2f - r);
                float back = r == 0 ? 0.3f : (r == R - 1 ? -0.32f : 0f);
                foreach (float side in new[] { -0.27f, 0.27f })
                {
                    string n = counterSet[k++ % counterSet.Length];
                    GameObject m;
                    if (!mDeco.TryGetValue(n, out m) || m == null) continue;
                    Fit(m, d, new Vector3(pos.x + side, CounterH, pos.z + back), new Vector3(0.34f, 0.32f, 0.22f), false, r == 0 ? 180f : 0f);
                }
            }

        float z = R / 2f;
        // سكة معلّقة فيها مقالي ومغارف فوق الكاونتر الخلفي
        var rail = Mat("Rail_Brass", Brass);
        // رف صغير على الجدار يسار الشباك فيه بهارات وبرطمانات
        Block(root, "Ledge", new Vector3(-2.7f, 1.42f, z - 0.09f), new Vector3(2.9f, 0.04f, 0.18f), Mat("Shelf_Wood", ShelfWood), false);
        string[] ledge = { "spice-rack", "jar-set", "mug", "bottles", "jar-set", "spice-rack" };
        for (int i = 0; i < ledge.Length; i++)
        {
            GameObject m;
            if (!mDeco.TryGetValue(ledge[i], out m) || m == null) continue;
            Fit(m, d, new Vector3(-3.95f + i * 0.5f, 1.44f, z - 0.1f), new Vector3(0.36f, 0.26f, 0.14f), false, 180f);
        }
        foreach (float rx in new[] { 2.6f })
        {
            Block(root, "Rail", new Vector3(rx, 1.66f, z - 0.06f), new Vector3(1.6f, 0.03f, 0.03f), rail, false);
            for (int i = 0; i < 4; i++)
            {
                float x = rx - 0.6f + i * 0.4f;
                GameObject m;
                if (i % 2 == 0 && mDeco.TryGetValue("pan", out m) && m != null)
                    Fit(m, d, new Vector3(x, 1.28f, z - 0.07f), new Vector3(0.3f, 0.38f, 0.06f), false, 0f);
                else
                {
                    var hook = new GameObject("Ladle"); hook.transform.SetParent(d); hook.transform.position = new Vector3(x, 1.64f, z - 0.07f);
                    Part(hook, PrimitiveType.Cube, new Vector3(0f, -0.15f, 0f), new Vector3(0.025f, 0.3f, 0.015f), Mat("Steel_Light", new Color(0.82f, 0.84f, 0.86f)));
                    Part(hook, PrimitiveType.Sphere, new Vector3(0f, -0.33f, 0.02f), new Vector3(0.1f, 0.06f, 0.1f), Mat("Steel_Light", new Color(0.82f, 0.84f, 0.86f)));
                }
            }
        }

        // ساعة حائط وتقويم ومطبخ مليان على الجدران
        float W = C + Side * 2f;
        var clock = new GameObject("WallClock"); clock.transform.SetParent(d); clock.transform.position = new Vector3(-W / 2f + 0.04f, 2.05f, -0.4f); clock.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        Part(clock, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.42f, 0.02f, 0.42f), Mat("Clock_Rim", new Color(0.95f, 0.55f, 0.6f))).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(clock, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.012f), new Vector3(0.36f, 0.01f, 0.36f), Mat("Clock_Face", new Color(0.99f, 0.97f, 0.92f))).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(clock, PrimitiveType.Cube, new Vector3(0f, 0.05f, -0.025f), new Vector3(0.015f, 0.11f, 0.01f), Mat("Clock_Hand", new Color(0.2f, 0.15f, 0.12f)));
        Part(clock, PrimitiveType.Cube, new Vector3(0.04f, 0f, -0.025f), new Vector3(0.08f, 0.012f, 0.01f), Mat("Clock_Hand", new Color(0.2f, 0.15f, 0.12f)));

        var cal = new GameObject("Calendar"); cal.transform.SetParent(d); cal.transform.position = new Vector3(W / 2f - 0.04f, 1.35f, -1.1f); cal.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        Part(cal, PrimitiveType.Cube, Vector3.zero, new Vector3(0.36f, 0.48f, 0.01f), Mat("Calendar_Paper", new Color(0.99f, 0.98f, 0.95f)));
        Part(cal, PrimitiveType.Cube, new Vector3(0f, 0.17f, -0.006f), new Vector3(0.36f, 0.12f, 0.01f), Mat("Calendar_Top", new Color(0.36f, 0.6f, 0.86f)));
        for (int i = 0; i < 12; i++)
            Part(cal, PrimitiveType.Cube, new Vector3(-0.12f + (i % 4) * 0.08f, 0.04f - (i / 4) * 0.08f, -0.007f), new Vector3(0.05f, 0.05f, 0.005f), Mat(i == 6 ? "Calendar_Mark" : "Calendar_Day", i == 6 ? new Color(0.95f, 0.4f, 0.45f) : new Color(0.88f, 0.86f, 0.82f)));

        // سجادة وأغراض على الأرض في الأطراف
        if (!Modern)
        {
            var rug = Part(root, PrimitiveType.Cube, new Vector3(0f, 0.006f, -0.1f), new Vector3(3.2f, 0.01f, 1.6f), TexMat("Rug_Stripes", "RugStripes", StripeTex(), new Vector2(1f, 1f)));
            rug.name = "Rug";
        }
        float lx = -C / 2f - Side / 2f, rxx = C / 2f + Side / 2f;
        GameObject g;
        if (mDeco.TryGetValue("flour-sack", out g) && g != null) Fit(g, d, new Vector3(rxx - 0.55f, 0f, z - 1.35f), new Vector3(0.45f, 0.5f, 0.4f), false, -20f);
        if (mDeco.TryGetValue("onion-basket", out g) && g != null) Fit(g, d, new Vector3(rxx - 0.1f, 0f, z - 1.45f), new Vector3(0.45f, 0.3f, 0.45f), false, 0f);
        if (mDeco.TryGetValue("onion-basket", out g) && g != null) Fit(g, d, new Vector3(lx + 0.2f, 0f, z - 1.25f), new Vector3(0.4f, 0.28f, 0.4f), false, 40f);
    }

    // الغرض: تُرسَم صورة خطوط للسجادة.
    static Texture2D StripeTex()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color[] c = { new Color(0.96f, 0.86f, 0.74f), new Color(0.9f, 0.55f, 0.5f), new Color(0.96f, 0.86f, 0.74f), new Color(0.55f, 0.72f, 0.85f) };
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 64; y++)
            {
                bool edge = x < 3 || x > 60 || y < 3 || y > 60;
                tex.SetPixel(x, y, edge ? new Color(0.82f, 0.45f, 0.4f) : c[(y / 8) % c.Length]);
            }
        tex.Apply();
        return tex;
    }

    const string CharFolder = "Assets/KitchenRush/Character";

    // الغرض: تُطبَّق شخصية Mixamo على الطبّاخة.
    static void UseCharacterMenu()
    {
        var chef = GameObject.Find("Chef");
        if (chef == null) { Debug.LogWarning("Kitchen Rush: build the kitchen first."); return; }
        if (ApplyCharacter(chef))
        {
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Kitchen Rush: character model applied.");
        }
        else Debug.LogWarning("Kitchen Rush: no character model found in " + CharFolder);
    }

    // الغرض: يُركَّب موديل الطبّاخة مع الأنيميشن.
    static bool ApplyCharacter(GameObject chef)
    {
        if (!AssetDatabase.IsValidFolder(CharFolder)) return false;
        var all = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharFolder }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Norm(p).StartsWith("mom")) continue;
            if (!all.Contains(p)) all.Add(p);
        }
        if (all.Count == 0) return false;

        foreach (var p in all)
        {
            var imp = AssetImporter.GetAtPath(p) as ModelImporter;
            if (imp == null) continue;
            bool changed = false;
            if (imp.animationType != ModelImporterAnimationType.Human) { imp.animationType = ModelImporterAnimationType.Human; changed = true; }
            string n = Norm(p);
            bool isAnim = n.Contains("idle") || n.Contains("walk") || n.Contains("carr") || n.Contains("run");
            if (changed) { imp.SaveAndReimport(); changed = false; }
            if (isAnim)
            {
                var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
                bool need = imp.clipAnimations.Length == 0;
                foreach (var c in clips)
                {
                    if (!c.loopTime || c.lockRootPositionXZ || !c.lockRootRotation || !c.lockRootHeightY) need = true;
                    c.loopTime = true;
                    c.lockRootRotation = true;
                    c.lockRootHeightY = true;
                    c.lockRootPositionXZ = false;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = true;
                    c.keepOriginalPositionXZ = true;
                }
                if (need && clips.Length > 0) { imp.clipAnimations = clips; changed = true; }
            }
            if (changed) imp.SaveAndReimport();
        }

        string model = null, idle = null, walk = null, carry = null;
        foreach (var p in all)
        {
            string n = Norm(p);
            if (n.Contains("idle")) { if (idle == null) idle = p; continue; }
            if (n.Contains("walk")) { if (walk == null) walk = p; continue; }
            if (n.Contains("carr")) { if (carry == null) carry = p; continue; }
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (model == null && go != null && go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0) model = p;
        }
        if (model == null)
            foreach (var p in new[] { idle, walk, carry })
            {
                if (p == null) continue;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go != null && go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0) { model = p; break; }
            }
        if (model == null) return false;

        string ctrlPath = CharFolder + "/ChefAnimator.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Carry", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Fidget", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle");
        sIdle.motion = Clip(idle);
        sIdle.speed = 0.25f;
        var sFidget = sm.AddState("IdleFidget");
        sFidget.motion = Clip(idle);
        sFidget.speed = 0.8f;
        var tf = Trans(sIdle, sFidget); tf.duration = 0.4f; tf.AddCondition(AnimatorConditionMode.If, 0f, "Fidget");
        var tb = sFidget.AddTransition(sIdle); tb.hasExitTime = true; tb.exitTime = 0.95f; tb.duration = 0.4f;
        var tfw = Trans(sFidget, sIdle); tfw.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed"); tfw.duration = 0.1f;
        var sWalk = sm.AddState("Walk");
        sWalk.motion = Clip(walk) != null ? Clip(walk) : Clip(idle);
        sm.defaultState = sIdle;
        var cClip = Clip(carry);
        if (cClip != null)
        {
            var sCarry = sm.AddState("CarryWalk");
            sCarry.motion = cClip;
            var tw = Trans(sIdle, sWalk);
            tw.AddCondition(AnimatorConditionMode.IfNot, 0f, "Carry");
            tw.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            var t2 = Trans(sIdle, sCarry); t2.AddCondition(AnimatorConditionMode.If, 0f, "Carry"); t2.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            Trans(sWalk, sIdle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            Trans(sWalk, sCarry).AddCondition(AnimatorConditionMode.If, 0f, "Carry");
            Trans(sCarry, sIdle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            Trans(sCarry, sWalk).AddCondition(AnimatorConditionMode.IfNot, 0f, "Carry");
        }
        else
        {
            Trans(sIdle, sWalk).AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            Trans(sWalk, sIdle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        }
        AssetDatabase.SaveAssets();

        var remove = new List<GameObject>();
        foreach (Transform c in chef.transform) if (c.name != "Hand") remove.Add(c.gameObject);
        foreach (var g in remove) Undo.DestroyObjectImmediate(g);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(model);
        var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        DisableExtraCameras(m);
        Undo.RegisterCreatedObjectUndo(m, "Character");
        m.name = "Model";
        m.transform.SetParent(chef.transform, false);
        m.transform.localPosition = Vector3.zero;
        m.transform.localRotation = Quaternion.identity;
        foreach (var col in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
        Bounds b;
        if (GetBounds(m, out b) && b.size.y > 0.01f)
        {
            m.transform.localScale *= 1.65f / b.size.y;
            GetBounds(m, out b);
            m.transform.position += Vector3.up * (chef.transform.position.y - b.min.y);
        }
        FixCharacterMaterials(m);
        var animator = m.GetComponent<Animator>();
        if (animator == null) animator = m.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var hand = chef.transform.Find("Hand");
        if (hand != null) hand.localPosition = new Vector3(0f, 1.0f, 0.45f);

        var skin = chef.GetComponent<ChefSkin>();
        if (skin != null) { skin.recolor = false; skin.pressKToChange = false; }
        var ctrlr = chef.GetComponent<ChefController>();
        if (ctrlr != null)
        {
            ctrlr.animateBody = false;
            ctrlr.speed = 4.5f;
            ctrlr.deceleration = 70f;
        }
        return true;
    }

    // الغرض: تُصلَح مواد الشخصية.
    static void FixCharacterMaterials(GameObject m)
    {
        Texture2D diff = null, nrm = null;
        string nrmPath = null;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CharFolder }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string n = Norm(p);
            if (diff == null && (n.Contains("diffuse") || n.Contains("albedo") || n.Contains("basecolor") || n.Contains("color"))) diff = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            else if (nrm == null && n.Contains("normal")) { nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(p); nrmPath = p; }
        }
        if (diff == null) return;
        if (nrmPath != null)
        {
            var ti = AssetImporter.GetAtPath(nrmPath) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }
        var mat = Mat("Nina_Body", Color.white);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", diff);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", diff);
        if (nrm != null && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.3f);
        EditorUtility.SetDirty(mat);
        foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var arr = r.sharedMaterials;
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            r.sharedMaterials = arr;
        }
    }

    // الغرض: يُجلَب الأنيميشن من الملف.
    static AnimationClip Clip(string path)
    {
        if (path == null) return null;
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            var c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview__")) return c;
        }
        return null;
    }

    // الغرض: يُضاف انتقال بين حالتين.
    static AnimatorStateTransition Trans(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.12f;
        return t;
    }

    // الغرض: يُضاف مدير المرحلة بإعداداته.
    static void AddLevelManager(GameObject root)
    {
        var g = new GameObject("Level Manager");
        g.transform.SetParent(root.transform);
        var om = g.AddComponent<OrderManager>();
        var dn = new List<string>(); var dm = new List<GameObject>();
        foreach (var kv in mDish) if (kv.Value != null) { dn.Add(kv.Key); dm.Add(kv.Value); }
        om.dishNames = dn.ToArray();
        om.dishModels = dm.ToArray();
        if (outdoor)
        {
            om.levelTitle = "LEVEL 2 · BACKYARD PARTY";
            om.levelTime = 210f;
            om.maxOrders = 2;
            om.patience = 85f;
            om.starScores = new[] { 100, 180, 260 };
            om.salad = true;
            om.cheeseSalad = false;
            om.sandwich = false;
            om.burger = true;
            om.cheeseburger = true;
            om.chapterLabel = "CHAPTER 2";
            om.chapterTitle = "Backyard Party";
            om.chapterText = "Mom loved dinner so much that she told the whole neighborhood!\nNow everyone is coming to a party in the backyard,\nand they all want burgers. Time to fire up the grill!";
            om.introCaptions = new[]
            {
                "Wow... the whole neighborhood is here!",
                "Burgers need grilled meat. I can't let it burn!",
                "Tip: Put raw meat on the grill. Take it off when it turns brown, before the red bar fills!",
            };
            om.firstServeLine = "They love the burgers!";
            om.missedLine = "Oh no... a guest left hungry.";
            om.hurryLine = "The party is almost over, hurry!";
            return;
        }
        om.levelTitle = "LEVEL 1 · NINA'S KITCHEN";
        om.levelTime = 180f;
        om.mealMode = true;
        om.starTimes = new[] { 120f, 200f };
        om.maxOrders = 1;
        om.patience = 95f;
        om.firstOrderDelay = 2f;
        om.nextOrderDelay = 6f;
        om.starScores = new[] { 50, 90, 130 };
        om.salad = true;
        om.cheeseSalad = true;
        om.sandwich = true;
    }

    // الغرض: يُحسَب اتجاه الطاولة.
    static float Facing(int r, int c, int R, int C)
    {
        float y = 0f;
        if (r == 0) y = 180f;
        else if (r == R - 1) y = 0f;
        else if (c == 0) y = 90f;
        else if (c == C - 1) y = 270f;
        return y + ModelFrontOffset;
    }

    const float Side = 2.3f;

    static readonly Color Cream = new Color(0.97f, 0.94f, 0.87f);
    static readonly Color CabinetWhite = new Color(0.95f, 0.94f, 0.9f);
    static readonly Color TopGrey = new Color(0.8f, 0.79f, 0.76f);
    static readonly Color ShelfWood = new Color(0.78f, 0.57f, 0.36f);
    static readonly Color DustyBlue = new Color(0.55f, 0.7f, 0.84f);

    static readonly Color Walnut = new Color(0.45f, 0.28f, 0.16f);
    static readonly Color WalnutLight = new Color(0.56f, 0.36f, 0.21f);
    static readonly Color Mustard = new Color(0.87f, 0.65f, 0.2f);
    static readonly Color McmTeal = new Color(0.2f, 0.48f, 0.48f);
    static readonly Color BurntOrange = new Color(0.83f, 0.43f, 0.18f);
    static readonly Color Olive = new Color(0.52f, 0.55f, 0.26f);
    static readonly Color Charcoal = new Color(0.17f, 0.16f, 0.15f);
    static readonly Color CounterCream = new Color(0.93f, 0.9f, 0.82f);
    static readonly Color Brass = new Color(0.82f, 0.64f, 0.3f);
    static Color SkyBlue = new Color(0.6f, 0.8f, 0.93f);
    static Color LightOak = new Color(0.86f, 0.7f, 0.5f);

    // ستايل مودرن دافي لمطبخ البيت: دواليب بيضاء، سطح خشب، بلاط أبيض طولي، شباك كبير، شمس ذهبية.
    static bool modernStyle;
    static bool Modern { get { return modernStyle; } }
    static readonly Color Navy = new Color(0.95f, 0.94f, 0.91f);
    static readonly Color NavySoft = new Color(0.93f, 0.92f, 0.89f);
    static readonly Color ProSteel = new Color(0.74f, 0.76f, 0.79f);

    // الغرض: تُضبَط ألوان الدواليب حسب المشهد.
    static void ApplyStyle()
    {
        modernStyle = !outdoor && !restaurant;
        SkyBlue = Modern ? Navy : new Color(0.6f, 0.8f, 0.93f);
        LightOak = Modern ? NavySoft : new Color(0.86f, 0.7f, 0.5f);
        if (restaurant) { SkyBlue = ProSteel; LightOak = ProSteel; }
    }

    static readonly Color[] Pastels =
    {
        McmTeal, new Color(0.4f, 0.66f, 0.64f),
        BurntOrange, Olive, new Color(0.3f, 0.55f, 0.58f),
        new Color(0.93f, 0.8f, 0.62f), Mustard, new Color(0.72f, 0.3f, 0.2f),
        new Color(0.66f, 0.7f, 0.42f), new Color(0.92f, 0.62f, 0.32f)
    };

    // الغرض: تُبنى غرفة المطبخ.
    static void BuildRoom(GameObject root, int C, int R)
    {
        float W = C + Side * 2f;
        float z = R / 2f;

        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(root.transform);
        floor.transform.position = new Vector3(0f, -0.1f, 0f);
        floor.transform.localScale = new Vector3(W, 0.2f, R);
        floor.GetComponent<Renderer>().sharedMaterial = TexMat("Floor_Wood", "FloorWood", WoodTex(), new Vector2(W / 4f, R / 2f));
        Block(root, "Base", new Vector3(0f, -0.35f, 0f), new Vector3(W + 0.6f, 0.3f, R + 0.6f), Mat("Kitchen_Base", new Color(0.5f, 0.36f, 0.25f)), false);

        var paint = Modern ? Mat("Wall_Paint_Warm", new Color(0.96f, 0.93f, 0.88f)) : Mat("Wall_Paint", Cream);
        Block(root, "Wall_Back", new Vector3(0f, 1.3f, z + 0.15f), new Vector3(W + 0.6f, 2.6f, 0.3f), paint, true);
        Block(root, "Wall_Left", new Vector3(-W / 2f - 0.15f, 1.3f, 0f), new Vector3(0.3f, 2.6f, R), paint, true);
        Block(root, "Wall_Right", new Vector3(W / 2f + 0.15f, 1.3f, 0f), new Vector3(0.3f, 2.6f, R), paint, true);
        var trim = Mat("Wall_Trim", new Color(0.9f, 0.86f, 0.78f));
        Block(root, "Skirting_Back", new Vector3(0f, 0.06f, z - 0.01f), new Vector3(W, 0.12f, 0.04f), trim, false);
        Block(root, "Skirting_Left", new Vector3(-W / 2f + 0.01f, 0.06f, 0f), new Vector3(0.04f, 0.12f, R), trim, false);
        Block(root, "Skirting_Right", new Vector3(W / 2f - 0.01f, 0.06f, 0f), new Vector3(0.04f, 0.12f, R), trim, false);

        var tileMat = Modern ? TexMat("Backsplash_Subway", "SubwayTiles_White", SubwayTex(), Vector2.one) : TexMat("Backsplash", "PatchworkTiles_mcm", PatchworkTex(), Vector2.one);
        if (tileMat.HasProperty("_Smoothness")) tileMat.SetFloat("_Smoothness", 0.75f);
        var tiles = Block(root, "Backsplash", new Vector3(0f, 1.32f, z - 0.005f), new Vector3(C, 0.84f, 0.02f), tileMat, false);
        SetTiling(tiles, Modern ? new Vector2(C / 0.6f, 3.5f) : new Vector2(C / 2f, 1f));

        Invisible(root, "Wall_Front (invisible)", new Vector3(0f, 1f, -R / 2f - 0.15f), new Vector3(W, 2f, 0.3f));
        if (!serveAtTable) Invisible(root, "Wall_PlayLeft (invisible)", new Vector3(-C / 2f - 0.1f, 1f, 0f), new Vector3(0.2f, 2f, R));
        Invisible(root, "Wall_PlayRight (invisible)", new Vector3(C / 2f + 0.1f, 1f, 0f), new Vector3(0.2f, 2f, R));

        if (Modern) { BigWindow(root, new Vector3(0f, 1.0f, z)); Pendants(root, z - 0.55f); }
        else BuildWindow(root, new Vector3(0f, 1.3f, z));
        float shelfW = C / 2f - 1.4f;
        float sxL = -C / 4f - 0.35f, sxR = C / 4f + 0.35f;
        for (int k = 0; k < 2; k++)
        {
            float sx = k == 0 ? sxL : sxR;
            for (int lvl = 0; lvl < 2; lvl++)
            {
                float y = 1.95f + lvl * 0.42f;
                Block(root, "Shelf", new Vector3(sx, y, z - 0.16f), new Vector3(shelfW, 0.05f, 0.32f), Mat("Shelf_Wood", ShelfWood), false);
                int n = Mathf.Max(2, Mathf.RoundToInt(shelfW / 0.55f));
                for (int i = 0; i < n; i++)
                {
                    float x = sx - shelfW / 2f + 0.3f + i * (shelfW - 0.6f) / Mathf.Max(1, n - 1);
                    Vector3 p = new Vector3(x, y + 0.025f, z - 0.16f);
                    int seed = k * 10 + lvl * 5 + i;
                    if ((i + lvl) % 3 == 0) DutchOven(root.transform, p, seed);
                    else if ((i + lvl) % 3 == 1) Canister(root.transform, p, seed);
                    else CutePlant(root.transform, p, 0.36f, seed);
                }
            }
            TrailingPlant(root.transform, new Vector3(sx + (k == 0 ? -1 : 1) * (shelfW / 2f - 0.15f), 2.395f, z - 0.16f), k);
        }

        float lx = -C / 2f - Side / 2f, rx = C / 2f + Side / 2f;

        if (!hasFridgeTile)
        {
            RetroFridge(root.transform, new Vector3(lx + 0.35f, 0f, z - 0.5f));
            CutePlant(root.transform, new Vector3(lx + 0.35f, 1.98f, z - 0.5f), 0.55f, 7);
        }
        if (Modern)
        {
            DiningNook(root.transform, new Vector3(3.7f, 0f, -0.75f));
            BigPlant(root.transform, new Vector3(lx + 0.4f, 0f, -R / 2f + 0.7f), 2);
            BigPlant(root.transform, new Vector3(lx + 0.3f, 0f, z - 0.6f), 3);
        }
        else DiningNook(root.transform, new Vector3(lx, 0f, -R / 2f + 1.1f));

        Bookshelf(root.transform, new Vector3(rx + 0.2f, 0f, z - 0.4f));
        BigPlant(root.transform, new Vector3(rx + 0.4f, 0f, -R / 2f + 0.7f), 1);

        ArtFrame(root.transform, new Vector3(-W / 2f + 0.02f, 1.7f, 0.2f), 90f, 0);
        ArtFrame(root.transform, new Vector3(-W / 2f + 0.02f, 1.55f, -0.75f), 90f, 1);
        ArtFrame(root.transform, new Vector3(W / 2f - 0.02f, 1.7f, -0.3f), -90f, 2);
        WavyMirror(root.transform, new Vector3(W / 2f - 0.02f, 1.6f, 0.7f));
    }

    // الغرض: يُضاف جدار مخفي.
    static void Invisible(GameObject root, string name, Vector3 pos, Vector3 size)
    {
        var g = new GameObject(name);
        g.transform.SetParent(root.transform);
        g.transform.position = pos;
        g.AddComponent<BoxCollider>().size = size;
    }

    // الغرض: يُبنى الشبّاك.
    static void BuildWindow(GameObject root, Vector3 wallPoint)
    {
        var win = new GameObject("Window");
        win.transform.SetParent(root.transform);
        win.transform.position = wallPoint + new Vector3(0f, 0f, -0.02f);
        var frame = Mat("Window_Frame", new Color(0.98f, 0.97f, 0.95f));
        var sky = MatGlow("Window_Sky", new Color(1f, 0.83f, 0.6f), 1.3f);
        Part(win, PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(1.3f, 1.1f, 0.04f), sky).name = "Glass";
        Part(win, PrimitiveType.Cube, new Vector3(0f, 1.12f, -0.02f), new Vector3(1.42f, 0.07f, 0.07f), frame);
        Part(win, PrimitiveType.Cube, new Vector3(0f, -0.02f, -0.07f), new Vector3(1.5f, 0.05f, 0.18f), frame).name = "Sill";
        Part(win, PrimitiveType.Cube, new Vector3(-0.68f, 0.55f, -0.02f), new Vector3(0.07f, 1.17f, 0.07f), frame);
        Part(win, PrimitiveType.Cube, new Vector3(0.68f, 0.55f, -0.02f), new Vector3(0.07f, 1.17f, 0.07f), frame);
        Part(win, PrimitiveType.Cube, new Vector3(0f, 0.55f, -0.02f), new Vector3(0.045f, 1.1f, 0.045f), frame);
        Part(win, PrimitiveType.Cube, new Vector3(0f, 0.75f, -0.02f), new Vector3(1.3f, 0.045f, 0.045f), frame);
        CutePlant(win.transform, wallPoint + new Vector3(-0.42f, 0.01f, -0.1f), 0.32f, 3);
        Vase(win.transform, wallPoint + new Vector3(0.4f, 0.01f, -0.1f));
    }

    // الغرض: تُبنى طاولة الزاوية.
    static void DecorCounter(GameObject root, Vector3 pos, float face, int seed)
    {
        var t = Tile(root, "Counter_Decor", pos);
        CounterBody(t, face, Walnut, CounterCream);
        Vector3 top = pos + Vector3.up * CounterH;
        if (seed % 2 == 0)
        {
            Kettle(t.transform, top + new Vector3(-0.18f, 0f, 0.05f));
            Canister(t.transform, top + new Vector3(0.22f, 0f, -0.1f), seed);
        }
        else
        {
            Toaster(t.transform, top + new Vector3(-0.1f, 0f, 0f));
            CutePlant(t.transform, top + new Vector3(0.25f, 0f, 0.1f), 0.38f, seed);
        }
    }

    // الغرض: تُبنى نبتة صغيرة.
    static void CutePlant(Transform parent, Vector3 worldBottom, float size, int seed)
    {
        var p = new GameObject("Plant");
        p.transform.SetParent(parent, true);
        p.transform.position = worldBottom;
        var pot = Mat("Pot_" + (seed % Pastels.Length), Color.Lerp(Pastels[seed % Pastels.Length], Color.white, 0.25f));
        var leaf = Mat("Leaf", new Color(0.3f, 0.58f, 0.3f));
        var leaf2 = Mat("Leaf_Light", new Color(0.46f, 0.72f, 0.36f));
        float s = size;
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.18f * s, 0f), new Vector3(0.5f * s, 0.18f * s, 0.5f * s), pot);
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.36f * s, 0f), new Vector3(0.56f * s, 0.03f * s, 0.56f * s), pot);
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.6f * s, 0f), new Vector3(0.55f * s, 0.45f * s, 0.55f * s), leaf);
        Part(p, PrimitiveType.Sphere, new Vector3(-0.15f * s, 0.75f * s, 0.05f * s), new Vector3(0.35f * s, 0.4f * s, 0.35f * s), leaf2);
        Part(p, PrimitiveType.Sphere, new Vector3(0.14f * s, 0.8f * s, -0.06f * s), new Vector3(0.3f * s, 0.42f * s, 0.3f * s), leaf);
    }

    // الغرض: تُبنى نبتة متدلية.
    static void TrailingPlant(Transform parent, Vector3 bottom, int seed)
    {
        var p = new GameObject("TrailingPlant");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        var pot = Mat("Pot_Trail", new Color(0.93f, 0.9f, 0.84f));
        var leaf = Mat("Leaf", new Color(0.3f, 0.58f, 0.3f));
        var leaf2 = Mat("Leaf_Light", new Color(0.46f, 0.72f, 0.36f));
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.2f, 0.08f, 0.2f), pot);
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0f), new Vector3(0.28f, 0.16f, 0.28f), leaf);
        for (int vine = 0; vine < 3; vine++)
        {
            float ox = (vine - 1) * 0.08f;
            int len = 5 + (vine + seed) % 3;
            for (int i = 0; i < len; i++)
                Part(p, PrimitiveType.Sphere, new Vector3(ox + Mathf.Sin(i * 1.3f + vine) * 0.03f, 0.1f - i * 0.11f, -0.1f), Vector3.one * (0.09f - i * 0.004f), i % 2 == 0 ? leaf : leaf2);
        }
    }

    // الغرض: تُبنى نبتة كبيرة.
    static void BigPlant(Transform parent, Vector3 bottom, int seed)
    {
        var p = new GameObject("BigPlant");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        var pot = Mat("Pot_Big", new Color(0.86f, 0.5f, 0.36f));
        var leaf = Mat("Leaf", new Color(0.3f, 0.58f, 0.3f));
        var leaf2 = Mat("Leaf_Light", new Color(0.46f, 0.72f, 0.36f));
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.25f, 0.5f), pot);
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.8f, 0f), new Vector3(0.04f, 0.3f, 0.04f), Mat("Stem", new Color(0.4f, 0.3f, 0.2f)));
        for (int i = 0; i < 7; i++)
        {
            float a = i * 51f + seed * 20f;
            var l = Part(p, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 0.3f, 1.0f + (i % 3) * 0.18f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.3f), new Vector3(0.42f, 0.06f, 0.3f), i % 2 == 0 ? leaf : leaf2);
            l.transform.localRotation = Quaternion.Euler(0f, -a, 25f);
        }
    }

    // الغرض: يُبنى قدر ملوّن.
    static void DutchOven(Transform parent, Vector3 bottom, int seed)
    {
        Color[] cs = { BurntOrange, McmTeal, Olive, Mustard, new Color(0.72f, 0.3f, 0.2f) };
        var m = MatS("Pot_Enamel_" + (seed % cs.Length), cs[seed % cs.Length], 0.7f);
        var p = new GameObject("DutchOven");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0f), new Vector3(0.3f, 0.09f, 0.3f), m);
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), new Vector3(0.31f, 0.07f, 0.31f), m);
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.23f, 0f), new Vector3(0.06f, 0.04f, 0.06f), Mat("Pot_Knob", new Color(0.25f, 0.22f, 0.2f)));
        Part(p, PrimitiveType.Cube, new Vector3(0.17f, 0.12f, 0f), new Vector3(0.05f, 0.03f, 0.08f), m);
        Part(p, PrimitiveType.Cube, new Vector3(-0.17f, 0.12f, 0f), new Vector3(0.05f, 0.03f, 0.08f), m);
    }

    // الغرض: تُبنى علبة.
    static void Canister(Transform parent, Vector3 bottom, int seed)
    {
        Color c = Pastels[(seed * 3) % Pastels.Length];
        var tex = CheckerSmallTex(c);
        var m = TexMat("Canister_" + ColorUtility.ToHtmlStringRGB(c), "Checker_" + ColorUtility.ToHtmlStringRGB(c), tex, new Vector2(3f, 2f));
        var p = new GameObject("Canister");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.12f, 0f), new Vector3(0.18f, 0.12f, 0.18f), m);
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0f), new Vector3(0.19f, 0.05f, 0.19f), Mat("Canister_Lid", new Color(0.97f, 0.95f, 0.9f)));
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.28f, 0f), Vector3.one * 0.04f, Mat("Canister_Lid", new Color(0.97f, 0.95f, 0.9f)));
    }

    // الغرض: تُبنى غلّاية.
    static void Kettle(Transform parent, Vector3 bottom)
    {
        var cream = Mat("Appliance_Cream", new Color(0.93f, 0.9f, 0.8f));
        var steel = Mat("Steel", new Color(0.8f, 0.83f, 0.86f));
        var p = new GameObject("Kettle");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.24f, 0.02f, 0.24f), steel);
        Part(p, PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), new Vector3(0.24f, 0.24f, 0.24f), cream);
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.27f, 0f), new Vector3(0.12f, 0.02f, 0.12f), steel);
        Part(p, PrimitiveType.Cube, new Vector3(0f, 0.24f, -0.12f), new Vector3(0.04f, 0.12f, 0.06f), cream);
        var spout = Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0.14f), new Vector3(0.04f, 0.06f, 0.04f), cream);
        spout.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
    }

    // الغرض: يُبنى توستر.
    static void Toaster(Transform parent, Vector3 bottom)
    {
        var cream = Mat("Appliance_Cream", new Color(0.93f, 0.9f, 0.8f));
        var dark = Mat("Appliance_Dark", new Color(0.2f, 0.2f, 0.2f));
        var p = new GameObject("Toaster");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        Part(p, PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), new Vector3(0.3f, 0.2f, 0.18f), cream);
        Part(p, PrimitiveType.Cube, new Vector3(-0.05f, 0.215f, 0f), new Vector3(0.18f, 0.01f, 0.03f), dark);
        Part(p, PrimitiveType.Cube, new Vector3(-0.05f, 0.215f, 0.05f), new Vector3(0.18f, 0.01f, 0.03f), dark);
        Part(p, PrimitiveType.Cube, new Vector3(0.155f, 0.13f, 0f), new Vector3(0.01f, 0.03f, 0.05f), dark);
    }

    // الغرض: تُبنى فازة.
    static void Vase(Transform parent, Vector3 bottom)
    {
        var p = new GameObject("Tulips");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.1f, 0.1f, 0.1f), Mat("Vase", new Color(0.98f, 0.97f, 0.94f)));
        var stem = Mat("Stem_Green", new Color(0.35f, 0.6f, 0.3f));
        Color[] tc = { new Color(1f, 0.45f, 0.4f), new Color(1f, 0.75f, 0.3f), new Color(1f, 0.6f, 0.7f) };
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.1f;
            var st = Part(p, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 0.03f, 0.27f, Mathf.Sin(a) * 0.03f), new Vector3(0.012f, 0.1f, 0.012f), stem);
            st.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 10f, 0f, Mathf.Cos(a) * 10f);
            Part(p, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.05f, 0.38f, Mathf.Sin(a) * 0.05f), new Vector3(0.06f, 0.08f, 0.06f), Mat("Tulip_" + i, tc[i]));
        }
    }

    // الغرض: تُبنى ثلاجة.
    static GameObject RetroFridge(Transform parent, Vector3 bottom, float yRot = 0f, float scale = 1f, string colName = "Fridge_Cream", Color? col = null)
    {
        var cream = MatS(colName, col ?? new Color(0.96f, 0.93f, 0.85f), 0.45f);
        var steel = Mat("Steel", new Color(0.8f, 0.83f, 0.86f));
        var p = new GameObject("RetroFridge");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        p.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        p.transform.localScale = Vector3.one * scale;
        var fc = p.AddComponent<BoxCollider>();
        fc.center = new Vector3(0f, 1f, 0f);
        fc.size = new Vector3(0.85f, 2f, 0.75f);
        Part(p, PrimitiveType.Cube, new Vector3(0f, 0.95f, 0f), new Vector3(0.8f, 1.7f, 0.7f), cream);
        var top = Part(p, PrimitiveType.Cylinder, new Vector3(0f, 1.8f, 0f), new Vector3(0.7f, 0.4f, 0.8f), cream);
        top.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        top.transform.localScale = new Vector3(0.12f, 0.4f, 0.7f);
        Part(p, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.72f, 0.1f, 0.62f), Mat("Appliance_Dark", new Color(0.2f, 0.2f, 0.2f)));
        Part(p, PrimitiveType.Cube, new Vector3(0f, 1.35f, -0.355f), new Vector3(0.78f, 0.015f, 0.01f), Mat("Fridge_Line", new Color(0.8f, 0.77f, 0.7f)));
        Part(p, PrimitiveType.Cube, new Vector3(0.3f, 1.55f, -0.38f), new Vector3(0.05f, 0.25f, 0.04f), steel);
        Part(p, PrimitiveType.Cube, new Vector3(0.3f, 1.05f, -0.38f), new Vector3(0.05f, 0.3f, 0.04f), steel);
        Part(p, PrimitiveType.Sphere, new Vector3(-0.2f, 1.5f, -0.355f), new Vector3(0.09f, 0.09f, 0.02f), Mat("Magnet_Pink", new Color(1f, 0.55f, 0.6f)));
        Part(p, PrimitiveType.Sphere, new Vector3(-0.05f, 1.2f, -0.355f), new Vector3(0.08f, 0.08f, 0.02f), Mat("Magnet_Yellow", new Color(1f, 0.82f, 0.35f)));
        Part(p, PrimitiveType.Cube, new Vector3(-0.15f, 0.9f, -0.355f), new Vector3(0.16f, 0.2f, 0.01f), Mat("Note_Paper", new Color(1f, 0.98f, 0.9f)));
        return p;
    }

    // الغرض: يُبنى ركن الأكل مع الأم.
    static void DiningNook(Transform parent, Vector3 center)
    {
        var p = new GameObject("DiningTable");
        p.transform.SetParent(parent, true);
        p.transform.position = center;
        var wood = MatS("Table_Wood", new Color(0.86f, 0.72f, 0.5f), 0.4f);
        var seat = Modern ? Mat("Chair_Grey", new Color(0.45f, 0.45f, 0.47f)) : Mat("Chair_Blue", new Color(0.4f, 0.6f, 0.85f));
        var chrome = MatS("Chrome", new Color(0.85f, 0.86f, 0.88f), 0.85f);
        bool big = Modern;
        float tw = big ? 1.9f : 0.95f, td = big ? 1.05f : 0.95f, mx = big ? 0.45f : 0f;
        if (big)
        {
            var black = MatS("Table_Leg_Black", new Color(0.1f, 0.1f, 0.11f), 0.4f);
            Part(p, PrimitiveType.Cube, new Vector3(0f, 0.74f, 0f), new Vector3(tw, 0.05f, td), OakTopMat());
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Part(p, PrimitiveType.Cube, new Vector3(a * (tw / 2f - 0.12f), 0.36f, b * (td / 2f - 0.12f)), new Vector3(0.06f, 0.72f, 0.06f), black);
            for (int i = 0; i < 4; i++)
                Part(p, PrimitiveType.Cylinder, new Vector3((i % 2 == 0 ? -1 : 1) * mx, 0.768f, (i < 2 ? 1 : -1) * 0.24f), new Vector3(0.3f, 0.004f, 0.3f), Mat("Placemat", new Color(0.36f, 0.33f, 0.3f)));
        }
        else
        {
            Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.74f, 0f), new Vector3(0.95f, 0.025f, 0.95f), wood);
            Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.37f, 0f), new Vector3(0.06f, 0.37f, 0.06f), chrome);
            Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.45f, 0.02f, 0.45f), chrome);
        }
        Vector3[] seats = { new Vector3(-mx, 0f, 0.76f), new Vector3(mx, 0f, 0.76f), new Vector3(-(tw / 2f + 0.34f), 0f, 0f), new Vector3(tw / 2f + 0.34f, 0f, 0f) };
        float[] seatYaw = { 180f, 180f, 90f, 270f };
        if (big)
            for (int k = 0; k < 4; k++)
            {
                var ch = new GameObject(k == 1 ? "Chair_Mom" : "Chair");
                ch.transform.SetParent(p.transform, false);
                ch.transform.localPosition = new Vector3(seats[k].x * (k >= 2 ? 0.97f : 1f), 0f, k < 2 ? 0.72f : 0f);
                ch.transform.localRotation = Quaternion.Euler(0f, k == 2 ? -90f : (k == 3 ? 90f : 0f), 0f);
                Part(ch, PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.42f, 0.06f, 0.42f), seat);
                Part(ch, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0.2f), new Vector3(0.42f, 0.36f, 0.05f), seat);
                for (int a = -1; a <= 1; a += 2)
                    for (int b = -1; b <= 1; b += 2)
                        Part(ch, PrimitiveType.Cylinder, new Vector3(a * 0.18f, 0.22f, b * 0.18f), new Vector3(0.03f, 0.22f, 0.03f), chrome);
            }
        for (int k = 0; k < (big ? 0 : 2); k++)
        {
            int s = big ? (k < 2 ? 1 : -1) : (k == 0 ? 1 : -1);
            float cx = big ? (k % 2 == 0 ? -mx : mx) : 0f;
            var ch = new GameObject(s > 0 && cx >= 0f ? "Chair_Mom" : "Chair");
            ch.transform.SetParent(p.transform, false);
            ch.transform.localPosition = new Vector3(cx, 0f, s * (big ? 0.72f : 0.68f));
            ch.transform.localRotation = Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f);
            Part(ch, PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.42f, 0.06f, 0.42f), seat);
            Part(ch, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0.2f), new Vector3(0.42f, 0.36f, 0.05f), seat);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Part(ch, PrimitiveType.Cylinder, new Vector3(a * 0.18f, 0.22f, b * 0.18f), new Vector3(0.03f, 0.22f, 0.03f), chrome);
        }
        Vase(p.transform, center + (big ? new Vector3(0f, 0.765f, 0f) : new Vector3(0.25f, 0.765f, 0.2f)));
        if (!big)
        {
            Part(p, PrimitiveType.Cylinder, new Vector3(0f, 2.35f, 0f), new Vector3(0.01f, 0.3f, 0.01f), Mat("Appliance_Dark", new Color(0.2f, 0.2f, 0.2f)));
            Part(p, PrimitiveType.Sphere, new Vector3(0f, 1.98f, 0f), new Vector3(0.4f, 0.3f, 0.4f), MatGlow("Lamp_Shade", new Color(1f, 0.9f, 0.6f), 0.8f));
        }
        var pl = new GameObject("Lamp_Light").AddComponent<Light>();
        pl.transform.SetParent(p.transform, false);
        pl.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        pl.type = LightType.Point;
        pl.color = new Color(1f, 0.8f, 0.55f);
        pl.range = 3.5f;
        pl.intensity = 2.5f;

        var bc = p.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.39f, 0f);
        bc.size = new Vector3(tw + 0.05f, 0.78f, td + 0.05f);
        var chairs = p.AddComponent<BoxCollider>();
        chairs.center = new Vector3(0f, 0.5f, big ? 0.72f : 0.7f);
        chairs.size = new Vector3(big ? 1.5f : 0.5f, 1f, 0.5f);
        if (big)
            foreach (int sx in new[] { -1, 1 })
            {
                var end = p.AddComponent<BoxCollider>();
                end.center = new Vector3(sx * (tw / 2f + 0.32f), 0.5f, 0f); end.size = new Vector3(0.5f, 1f, 0.5f);
            }
        if (serveAtTable)
        {
            var sv = p.AddComponent<ServeWindow>();
            sv.hint = "[E] Serve to Mom";
            Part(p, PrimitiveType.Cylinder, new Vector3(mx, 0.775f, 0.26f), new Vector3(0.24f, 0.01f, 0.24f), Mat("Plate", new Color(0.97f, 0.97f, 0.97f)));
            if (big)
            {
                string[] names = { "Mom", "Dad", "Sister", "Grandma", "Sara", "Lulu" };
                ChibiLook[] looks = { LookMom(), LookDad(), LookSister(), LookGrandma(), LookSara(), LookLulu() };
                int[] at = { 1, 0, 2, 3, 0, 3 };
                for (int i = 0; i < names.Length; i++)
                {
                    var person = Chibi(p.transform, "Family_" + names[i], center + seats[at[i]], seatYaw[at[i]], looks[i], ChibiAnim.Mode.Sit);
                    PartyHat(person, i);
                }
                HomeParty(p.transform, center);
                p.AddComponent<HomeFamily>();
            }
            else PlaceMom(p.transform, center + new Vector3(mx, 0f, 0.72f));
        }
    }

    // الغرض: تُوضَع الأم جالسة.
    static GameObject PlaceMom(Transform parent, Vector3 seatFloor)
    {
        var momFiles = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharFolder }))
        {
            string pth = AssetDatabase.GUIDToAssetPath(guid);
            if (Norm(pth).StartsWith("mom") && !momFiles.Contains(pth)) momFiles.Add(pth);
        }
        if (momFiles.Count == 0) { report.Add("Mom: not found (put Mom.fbx + Mom@Sitting.fbx in " + CharFolder + ")"); return null; }

        string model = null, sit = null;
        foreach (var pth in momFiles)
        {
            var imp = AssetImporter.GetAtPath(pth) as ModelImporter;
            if (imp == null) continue;
            if (imp.animationType != ModelImporterAnimationType.Human) { imp.animationType = ModelImporterAnimationType.Human; imp.SaveAndReimport(); }
            bool isSit = Norm(pth).Contains("sit");
            if (isSit)
            {
                sit = pth;
                var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
                bool need = imp.clipAnimations.Length == 0;
                foreach (var c in clips)
                {
                    if (!c.loopTime || c.lockRootPositionXZ) need = true;
                    c.loopTime = true;
                    c.lockRootRotation = true;
                    c.lockRootHeightY = true;
                    c.lockRootPositionXZ = false;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = true;
                    c.keepOriginalPositionXZ = true;
                }
                if (need && clips.Length > 0) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
            }
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(pth);
            if (model == null && go != null && go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0) model = pth;
        }
        if (model == null) { report.Add("Mom: no character mesh found"); return null; }

        string ctrlPath = CharFolder + "/MomAnimator.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var st = ctrl.layers[0].stateMachine.AddState("Sit");
        st.motion = Clip(sit != null ? sit : model);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(model);
        var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        DisableExtraCameras(m);
        m.name = "Mom";
        m.transform.SetParent(parent, true);
        m.transform.position = seatFloor;
        m.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        foreach (var col in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
        Bounds bb;
        if (GetBounds(m, out bb) && bb.size.y > 0.01f)
        {
            m.transform.localScale *= 1.62f / bb.size.y;
            GetBounds(m, out bb);
            m.transform.position += Vector3.up * (seatFloor.y - bb.min.y);
        }
        var an = m.GetComponent<Animator>();
        if (an == null) an = m.AddComponent<Animator>();
        an.runtimeAnimatorController = ctrl;
        an.applyRootMotion = false;
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        PersonMaterials(m, model);
        report.Add("Mom: " + model + (sit != null ? " + " + sit : ""));
        return m;
    }

    const string PeopleFolder = "Assets/KitchenRush/People";

    // الغرض: يُوضَع الضيف جالساً.
    static GameObject PlaceGuest(Transform parent, string key, Vector3 seatFloor, float yaw, float height = 1.62f, RuntimeAnimatorController useCtrl = null)
    {
        if (!AssetDatabase.IsValidFolder(PeopleFolder)) { report.Add("Guest " + key + ": no People folder"); return null; }
        string model = null;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { PeopleFolder }))
        {
            string pth = AssetDatabase.GUIDToAssetPath(guid);
            if (Norm(pth).Contains(key.ToLower())) { model = pth; break; }
        }
        if (model == null) { report.Add("Guest " + key + ": not found"); return null; }
        var imp = AssetImporter.GetAtPath(model) as ModelImporter;
        if (imp != null && imp.animationType != ModelImporterAnimationType.Human) { imp.animationType = ModelImporterAnimationType.Human; imp.SaveAndReimport(); }
        var ctrl = useCtrl != null ? useCtrl : SitController();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(model);
        if (prefab == null) return null;
        var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        DisableExtraCameras(m);
        m.name = "Guest_" + key;
        m.transform.SetParent(parent, true);
        m.transform.position = seatFloor;
        m.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        foreach (var col in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
        Bounds bb;
        if (GetBounds(m, out bb) && bb.size.y > 0.01f)
        {
            m.transform.localScale *= height / bb.size.y;
            GetBounds(m, out bb);
            m.transform.position += Vector3.up * (seatFloor.y - bb.min.y);
        }
        var an = m.GetComponent<Animator>();
        if (an == null) an = m.AddComponent<Animator>();
        an.runtimeAnimatorController = ctrl;
        an.applyRootMotion = false;
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        PersonMaterials(m, model);
        report.Add("Guest " + key + ": " + model);
        return m;
    }

    // الغرض: يُنشأ Animator لوضعية ثابتة.
    static RuntimeAnimatorController PoseController(string key, string ctrlName)
    {
        string path = CharFolder + "/" + ctrlName + ".controller";
        string src = null;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharFolder }))
        {
            string pth = AssetDatabase.GUIDToAssetPath(guid);
            if (Norm(pth).Contains(key)) { src = pth; break; }
        }
        if (src == null) return null;
        var imp = AssetImporter.GetAtPath(src) as ModelImporter;
        if (imp != null && imp.animationType != ModelImporterAnimationType.Human) { imp.animationType = ModelImporterAnimationType.Human; imp.SaveAndReimport(); }
        if (imp != null)
        {
            var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = true; c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
            }
            if (clips.Length > 0) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
        }
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var st = ctrl.layers[0].stateMachine.AddState("Pose");
        st.motion = Clip(src);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // الغرض: يُنشأ Animator الجلوس.
    static RuntimeAnimatorController SitController()
    {
        string path = CharFolder + "/SitAnimator.controller";
        var have = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
        if (have != null) return have;
        string sit = null;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharFolder }))
        {
            string pth = AssetDatabase.GUIDToAssetPath(guid);
            if (Norm(pth).Contains("sit")) { sit = pth; break; }
        }
        if (sit == null) return null;
        var imp = AssetImporter.GetAtPath(sit) as ModelImporter;
        if (imp != null)
        {
            bool need = imp.animationType != ModelImporterAnimationType.Human;
            imp.animationType = ModelImporterAnimationType.Human;
            var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
            if (imp.clipAnimations.Length == 0) need = true;
            foreach (var c in clips)
            {
                c.loopTime = true; c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = false;
                c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
            }
            if (need && clips.Length > 0) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
        }
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var st = ctrl.layers[0].stateMachine.AddState("Sit");
        st.motion = Clip(sit);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    // الغرض: تُنشأ مواد الشخصية.
    static void PersonMaterials(GameObject inst, string modelPath)
    {
        string key = Path.GetFileNameWithoutExtension(modelPath).Replace(" ", "_").Replace("@", "_");
        string baseDir = Root + "/PeopleTex";
        if (!AssetDatabase.IsValidFolder(baseDir)) AssetDatabase.CreateFolder(Root, "PeopleTex");
        string dir = baseDir + "/" + key;
        if (!AssetDatabase.IsValidFolder(dir))
        {
            AssetDatabase.CreateFolder(baseDir, key);
            var imp = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (imp != null)
            {
                try { imp.ExtractTextures(dir); } catch (System.Exception e) { Debug.LogWarning("Kitchen Rush: textures " + key + ": " + e.Message); }
                AssetDatabase.Refresh();
            }
        }
        Texture2D diff = null, nrm = null;
        string nrmPath = null;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            string pth = AssetDatabase.GUIDToAssetPath(guid);
            string n = Norm(pth);
            if (diff == null && (n.Contains("diffuse") || n.Contains("albedo") || n.Contains("basecolor"))) diff = AssetDatabase.LoadAssetAtPath<Texture2D>(pth);
            else if (nrm == null && n.Contains("normal")) { nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(pth); nrmPath = pth; }
        }
        if (diff == null) return;
        if (nrmPath != null)
        {
            var ti = AssetImporter.GetAtPath(nrmPath) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }
        var mat = Mat("Person_" + key, Color.white);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", diff);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", diff);
        if (nrm != null && mat.HasProperty("_BumpMap")) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.3f);
        EditorUtility.SetDirty(mat);
        foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var arr = r.sharedMaterials;
            for (int i = 0; i < arr.Length; i++) arr[i] = mat;
            r.sharedMaterials = arr;
        }
    }

    // الغرض: تُصلَح المواد الوردية في نسخة.
    static void FixPinkInstance(GameObject m)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;
        foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            foreach (var mat in r.sharedMaterials)
                if (mat != null && (mat.shader == null || !mat.shader.isSupported || mat.shader.name == "Standard"))
                    Debug.Log("Kitchen Rush: Mom material " + mat.name + " may need URP conversion.");
    }

    // الغرض: يُبنى رف الكتب.
    static void Bookshelf(Transform parent, Vector3 bottom)
    {
        var p = new GameObject("Bookshelf");
        p.transform.SetParent(parent, true);
        p.transform.position = bottom;
        var wood = Mat("Shelf_Wood", ShelfWood);
        Part(p, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0.15f), new Vector3(1.1f, 1.8f, 0.05f), wood);
        Part(p, PrimitiveType.Cube, new Vector3(-0.53f, 0.9f, 0f), new Vector3(0.05f, 1.8f, 0.35f), wood);
        Part(p, PrimitiveType.Cube, new Vector3(0.53f, 0.9f, 0f), new Vector3(0.05f, 1.8f, 0.35f), wood);
        for (int i = 0; i < 4; i++)
        {
            float y = 0.05f + i * 0.58f;
            Part(p, PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(1.1f, 0.05f, 0.35f), wood);
            if (i == 3) continue;
            if (i == 1) { DutchOven(p.transform, bottom + new Vector3(-0.2f, y + 0.025f, 0f), 2); CutePlant(p.transform, bottom + new Vector3(0.25f, y + 0.025f, 0f), 0.4f, 5); continue; }
            for (int b = 0; b < 5; b++)
                Part(p, PrimitiveType.Cube, new Vector3(-0.4f + b * 0.16f, y + 0.18f, 0f), new Vector3(0.12f, 0.3f, 0.25f), Mat("Book_" + b, Pastels[(b * 2 + i) % Pastels.Length]));
        }
    }

    // الغرض: تُبنى لوحة الجدار.
    static void ArtFrame(Transform parent, Vector3 pos, float yRot, int seed)
    {
        var p = new GameObject("Art");
        p.transform.SetParent(parent, true);
        p.transform.position = pos;
        p.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        float w = seed == 1 ? 0.45f : 0.55f, h = seed == 1 ? 0.55f : 0.7f;
        Part(p, PrimitiveType.Cube, Vector3.zero, new Vector3(w, h, 0.03f), Mat("Frame_" + (seed % 2), seed % 2 == 0 ? new Color(0.12f, 0.1f, 0.1f) : ShelfWood));
        Part(p, PrimitiveType.Cube, new Vector3(0f, 0f, -0.017f), new Vector3(w - 0.07f, h - 0.07f, 0.01f), Mat("Canvas_" + seed, Color.Lerp(Pastels[(seed * 3 + 3) % Pastels.Length], Color.white, 0.75f)));
        for (int i = 0; i < 3; i++)
        {
            Color fc = Pastels[(seed + i * 2) % Pastels.Length];
            Part(p, PrimitiveType.Sphere, new Vector3((i - 1) * 0.12f, (i % 2) * 0.12f - 0.05f, -0.03f), new Vector3(0.12f, 0.12f, 0.02f), Mat("Fruit_" + ColorUtility.ToHtmlStringRGB(fc), fc));
        }
    }

    // الغرض: تُبنى المرآة.
    static void WavyMirror(Transform parent, Vector3 pos)
    {
        var p = new GameObject("WavyMirror");
        p.transform.SetParent(parent, true);
        p.transform.position = pos;
        p.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        var frame = Mat("Mirror_Frame", ShelfWood);
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f * Mathf.Deg2Rad;
            Part(p, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.38f, 0f), new Vector3(0.2f, 0.2f, 0.03f), frame);
        }
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.02f), new Vector3(0.6f, 0.01f, 0.75f), Mat("Mirror_Glass", new Color(0.85f, 0.9f, 0.92f))).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    static readonly Color Wood = new Color(0.72f, 0.55f, 0.38f);
    static readonly Color WoodTop = new Color(0.93f, 0.9f, 0.84f);

    // الغرض: تُنشأ خانة في المطبخ.
    static GameObject Tile(GameObject root, string name, Vector3 pos)
    {
        var t = new GameObject(name);
        t.transform.SetParent(root.transform);
        t.transform.position = pos;
        var bc = t.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, CounterH / 2f, 0f);
        bc.size = new Vector3(1f, CounterH, 1f);
        return t;
    }

    // الغرض: يُبنى جسم الكبت.
    static void CounterBody(GameObject t, float face, Color body, Color top, GameObject model = null)
    {
        var m = model != null ? model : mCounter;
        if (m != null)
        {
            Fit(m, t.transform, Vector3.zero, new Vector3(1f, CounterH, 1f), true, face);
            return;
        }
        if (body == Walnut || body == McmTeal) body = t.transform.position.z > 0f ? SkyBlue : LightOak;
        var cab = new GameObject("Cabinet");
        cab.transform.SetParent(t.transform, false);
        cab.transform.localRotation = Quaternion.Euler(0f, face, 0f);
        var bodyM = MatS("Cabinet_" + ColorUtility.ToHtmlStringRGB(body), body, 0.35f);
        var line = Mat("Cabinet_Line_" + ColorUtility.ToHtmlStringRGB(body), body * 0.8f);
        var handle = MatS("Cabinet_Handle", Brass, 0.8f);
        Part(cab, PrimitiveType.Cube, new Vector3(0f, (CounterH - 0.05f) / 2f + 0.06f, 0f), new Vector3(0.98f, CounterH - 0.13f, 0.94f), bodyM);
        Part(cab, PrimitiveType.Cube, new Vector3(0f, CounterH - 0.025f, 0.01f), new Vector3(1.0f, 0.05f, 1.0f), restaurant ? MatS("Pro_Steel_Top", new Color(0.86f, 0.87f, 0.89f), 0.85f) : (Modern ? OakTopMat() : MatS("Counter_Top_Cream", top, 0.45f)));
        Part(cab, PrimitiveType.Cube, new Vector3(0f, 0.05f, -0.05f), new Vector3(0.94f, 0.1f, 0.82f), Mat("Counter_Kick_Light", new Color(0.62f, 0.58f, 0.54f)));
        Part(cab, PrimitiveType.Cube, new Vector3(0f, 0.68f, 0.472f), new Vector3(0.94f, 0.012f, 0.01f), line);
        Part(cab, PrimitiveType.Cube, new Vector3(0f, 0.4f, 0.472f), new Vector3(0.012f, 0.54f, 0.01f), line);
        Part(cab, PrimitiveType.Cube, new Vector3(-0.22f, 0.78f, 0.485f), new Vector3(0.26f, 0.018f, 0.022f), handle);
        Part(cab, PrimitiveType.Cube, new Vector3(0.22f, 0.78f, 0.485f), new Vector3(0.26f, 0.018f, 0.022f), handle);
        Part(cab, PrimitiveType.Cube, new Vector3(-0.04f, 0.56f, 0.485f), new Vector3(0.018f, 0.16f, 0.022f), handle);
        Part(cab, PrimitiveType.Cube, new Vector3(0.04f, 0.56f, 0.485f), new Vector3(0.018f, 0.16f, 0.022f), handle);
    }

    // الغرض: يُبنى الفرن.
    static void OvenFront(GameObject t, float face, int seed)
    {
        var g = new GameObject("Oven");
        g.transform.SetParent(t.transform, false);
        g.transform.localRotation = Quaternion.Euler(0f, face, 0f);
        var steel = MatS("Oven_Steel", new Color(0.78f, 0.8f, 0.82f), 0.75f);
        var black = MatS("Oven_Black", new Color(0.08f, 0.08f, 0.09f), 0.85f);
        var glow = MatGlow("Oven_Inside", new Color(1f, 0.6f, 0.25f), 0.9f);
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.478f), new Vector3(0.86f, 0.66f, 0.02f), steel).name = "Oven_Door";
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.38f, 0.49f), new Vector3(0.64f, 0.38f, 0.01f), black).name = "Oven_Glass";
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.34f, 0.486f), new Vector3(0.5f, 0.22f, 0.01f), glow).name = "Oven_Light";
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.65f, 0.53f), new Vector3(0.025f, 0.34f, 0.025f), steel).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Part(g, PrimitiveType.Cube, new Vector3(-0.3f, 0.65f, 0.51f), new Vector3(0.02f, 0.02f, 0.05f), steel);
        Part(g, PrimitiveType.Cube, new Vector3(0.3f, 0.65f, 0.51f), new Vector3(0.02f, 0.02f, 0.05f), steel);
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0.478f), new Vector3(0.86f, 0.1f, 0.02f), black);
        for (int i = 0; i < 4; i++)
        {
            float x = -0.32f + i * 0.2f + (i > 1 ? 0.04f : 0f);
            Part(g, PrimitiveType.Cylinder, new Vector3(x, 0.8f, 0.5f), new Vector3(0.05f, 0.012f, 0.05f), steel).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        Part(g, PrimitiveType.Cube, new Vector3(0.02f, 0.8f, 0.489f), new Vector3(0.1f, 0.04f, 0.005f), MatGlow("Oven_Display", new Color(0.3f, 0.9f, 0.6f), 1.2f));
        Part(g, PrimitiveType.Cube, new Vector3(0f, CounterH + 0.004f, 0.02f), new Vector3(0.8f, 0.01f, 0.7f), black).name = "Cooktop";
        for (int bx = -1; bx <= 1; bx += 2)
            for (int bz = -1; bz <= 1; bz += 2)
            {
                Part(g, PrimitiveType.Cylinder, new Vector3(bx * 0.18f, CounterH + 0.01f, 0.02f + bz * 0.16f), new Vector3(0.22f, 0.002f, 0.22f), MatS("Burner_Ring", new Color(0.3f, 0.3f, 0.32f), 0.6f));
                Part(g, PrimitiveType.Cylinder, new Vector3(bx * 0.18f, CounterH + 0.012f, 0.02f + bz * 0.16f), new Vector3(0.16f, 0.002f, 0.16f), black);
            }
        for (int i = 0; i < 2; i++)
        {
            var towel = Part(g, PrimitiveType.Cube, new Vector3(-0.14f + i * 0.3f, 0.5f, 0.545f), new Vector3(0.2f, 0.32f, 0.012f), TexMat("Towel_" + ((seed + i) % 2), "Floral_" + ((seed + i) % 2), FloralTex((seed + i) % 2), new Vector2(1f, 2f)));
            towel.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 3f : -2f);
        }
    }

    // الغرض: تُبنى طاولة عادية.
    static void Counter(GameObject root, string name, Vector3 pos, float face, bool oven = false)
    {
        var t = Tile(root, name, pos);
        CounterBody(t, face, pos.z < 0f ? McmTeal : Walnut, CounterCream);
        if (oven && !sky) OvenFront(t, face, Mathf.RoundToInt(pos.x));
        t.AddComponent<Station>();
    }

    // الغرض: يُبنى كبت المكوّن.
    static void CrateTile(GameObject root, Vector3 pos, float face, Ingredient ing)
    {
        if (outdoor || sky) { BasketTile(root, pos, face, ing); return; }
        var t = Tile(root, "Cabinet_" + ing, pos);
        CounterBody(t, face, Walnut, CounterCream);

        var front = new GameObject("CabFront");
        front.transform.SetParent(t.transform, false);
        front.transform.localRotation = Quaternion.Euler(0f, face, 0f);
        Color tag = TagColor(ing);
        Part(front, PrimitiveType.Cube, new Vector3(0f, 0.46f, 0.45f), new Vector3(0.84f, 0.7f, 0.04f), Mat("Cabinet_Inside", new Color(0.35f, 0.3f, 0.26f)));
        var hinge = new GameObject("DoorHinge");
        hinge.transform.SetParent(front.transform, false);
        hinge.transform.localPosition = new Vector3(-0.44f, 0f, 0.505f);
        Color doorC = pos.z > 0f ? SkyBlue : LightOak;
        string dn = ColorUtility.ToHtmlStringRGB(doorC);
        Part(hinge, PrimitiveType.Cube, new Vector3(0.44f, 0.46f, 0.015f), new Vector3(0.86f, 0.74f, 0.03f), MatS("Cabinet_Door_" + dn, doorC, 0.35f));
        Part(hinge, PrimitiveType.Cube, new Vector3(0.44f, 0.46f, 0.033f), new Vector3(0.74f, 0.62f, 0.006f), MatS("Cabinet_DoorPanel_" + dn, Color.Lerp(doorC, Color.white, Modern ? 0.07f : 0.25f), 0.35f));
        Part(hinge, PrimitiveType.Cube, new Vector3(0.78f, 0.5f, 0.05f), new Vector3(0.018f, 0.3f, 0.022f), MatS("Cabinet_Handle", Brass, 0.8f));
        Part(hinge, PrimitiveType.Cube, new Vector3(0.44f, 0.62f, 0.04f), new Vector3(0.3f, 0.12f, 0.006f), Mat("Tag_" + ing, tag));

        var im = ItemMat(ing);
        GameObject food;
        mFood.TryGetValue(ing, out food);
        GameObject show;
        mDisplay.TryGetValue(ing, out show);
        Part(t, PrimitiveType.Cylinder, new Vector3(0f, CounterH + 0.01f, 0f), new Vector3(0.62f, 0.01f, 0.62f), Mat("TagMat_" + ing, Color.Lerp(tag, Color.white, 0.45f)));
        if (show != null) Fit(show, t.transform, new Vector3(0f, CounterH + 0.02f, 0f), new Vector3(0.6f, 0.5f, 0.5f), false, pos.z > 0f ? 180f : 0f);
        else if (food != null) Fit(food, t.transform, new Vector3(0f, CounterH + 0.02f, 0f), Vector3.one * 0.3f, false, 20f);
        else Part(t, PrimitiveType.Sphere, new Vector3(0f, CounterH + 0.13f, 0f), Vector3.one * 0.22f, im);

        var crate = t.AddComponent<Crate>();
        crate.ingredient = ing;
        crate.itemMaterial = im;
        crate.itemPrefab = food;
        GameObject proc;
        mProcessed.TryGetValue(ing, out proc);
        crate.processedPrefab = proc;
        crate.door = hinge.transform;
        crate.doorAngle = -100f;
        crate.topExtra = 0.3f;
    }

    // الغرض: يُبنى صندوق المكوّن.
    static void BasketTile(GameObject root, Vector3 pos, float face, Ingredient ing)
    {
        var t = Tile(root, "Crate_" + ing, pos);
        CounterBody(t, face, Walnut, CounterCream);
        if (sky) SkyBasket(t, TagColor(ing), Mathf.RoundToInt(pos.x * 7f + pos.z * 3f));
        else
        {
        var crateMat = Mat("Crate", new Color(0.62f, 0.4f, 0.22f));
        var slat = Mat("Crate_Dark", new Color(0.45f, 0.28f, 0.15f));
        Part(t, PrimitiveType.Cube, new Vector3(0f, CounterH + 0.03f, 0f), new Vector3(0.82f, 0.06f, 0.82f), slat);
        Part(t, PrimitiveType.Cube, new Vector3(0f, CounterH + 0.14f, 0.38f), new Vector3(0.82f, 0.22f, 0.06f), crateMat);
        Part(t, PrimitiveType.Cube, new Vector3(0f, CounterH + 0.14f, -0.38f), new Vector3(0.82f, 0.22f, 0.06f), crateMat);
        Part(t, PrimitiveType.Cube, new Vector3(0.38f, CounterH + 0.14f, 0f), new Vector3(0.06f, 0.22f, 0.7f), crateMat);
        Part(t, PrimitiveType.Cube, new Vector3(-0.38f, CounterH + 0.14f, 0f), new Vector3(0.06f, 0.22f, 0.7f), crateMat);
        }

        var im = ItemMat(ing);
        GameObject food;
        mFood.TryGetValue(ing, out food);
        Vector3[] spots = { new Vector3(-0.17f, 0, -0.16f), new Vector3(0.16f, 0, -0.15f), new Vector3(-0.15f, 0, 0.16f), new Vector3(0.17f, 0, 0.17f), new Vector3(0f, 0.08f, 0f) };
        for (int i = 0; i < spots.Length; i++)
        {
            Vector3 p = new Vector3(spots[i].x, CounterH + (sky ? 0.14f : 0.06f) + spots[i].y, spots[i].z);
            if (food != null) Fit(food, t.transform, p, Vector3.one * 0.3f, false, i * 67f);
            else Part(t, PrimitiveType.Sphere, p + Vector3.up * 0.1f, Vector3.one * 0.22f, im);
        }

        var crate = t.AddComponent<Crate>();
        crate.ingredient = ing;
        crate.itemMaterial = im;
        crate.itemPrefab = food;
        GameObject proc;
        mProcessed.TryGetValue(ing, out proc);
        crate.processedPrefab = proc;
        crate.topExtra = 0.3f;
    }

    // الغرض: يُرجَع لون ملصق المكوّن.
    static Color TagColor(Ingredient i)
    {
        switch (i)
        {
            case Ingredient.Lettuce: return Olive;
            case Ingredient.Tomato: return new Color(0.78f, 0.3f, 0.2f);
            case Ingredient.Meat: return new Color(0.6f, 0.25f, 0.2f);
            case Ingredient.Bun: return new Color(0.9f, 0.72f, 0.45f);
            case Ingredient.Potato: return new Color(0.78f, 0.62f, 0.4f);
            case Ingredient.Cheese: return Mustard;
            case Ingredient.Coffee: return new Color(0.32f, 0.21f, 0.14f);
            case Ingredient.Matcha: return new Color(0.42f, 0.6f, 0.3f);
            case Ingredient.Milk: return new Color(0.5f, 0.72f, 0.7f);
            case Ingredient.Flour: return new Color(0.9f, 0.86f, 0.76f);
            case Ingredient.Egg: return new Color(0.95f, 0.8f, 0.5f);
            case Ingredient.Strawberry: return new Color(0.9f, 0.25f, 0.35f);
            default: return BurntOrange;
        }
    }

    // الغرض: تُبنى ثلاجة الحليب.
    static void FridgeTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "Fridge_Milk", pos);
        var fr = RetroFridge(t.transform, pos, face + 180f, 0.92f, restaurant ? "Fridge_Steel" : (Modern ? "Fridge_White" : "Fridge_Sky"), restaurant ? new Color(0.8f, 0.82f, 0.85f) : (Modern ? new Color(0.95f, 0.95f, 0.93f) : new Color(0.52f, 0.74f, 0.9f)));
        Part(fr, PrimitiveType.Cube, new Vector3(-0.12f, 1.12f, -0.36f), new Vector3(0.26f, 0.14f, 0.01f), Mat("Tag_Milk_Cream", CounterCream));
        GameObject food;
        mFood.TryGetValue(Ingredient.Milk, out food);
        var crate = t.AddComponent<Crate>();
        crate.ingredient = Ingredient.Milk;
        crate.itemMaterial = ItemMat(Ingredient.Milk);
        crate.itemPrefab = food;
        crate.isFridge = true;
    }

    // الغرض: يُبنى لوح التقطيع.
    static void ChopTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "ChopBoard", pos);
        CounterBody(t, face, Walnut, CounterCream);
        if (mBoard != null) Fit(mBoard, t.transform, new Vector3(0f, CounterH, 0f), new Vector3(0.75f, 0.12f, 0.55f), false, 0f);
        else Part(t, PrimitiveType.Cube, new Vector3(0f, CounterH + 0.025f, 0f), new Vector3(0.7f, 0.05f, 0.5f), Mat("Board", new Color(0.94f, 0.82f, 0.6f)));
        if (mKnife != null) Fit(mKnife, t.transform, new Vector3(0.1f, CounterH + 0.06f, 0.2f), new Vector3(0.4f, 0.06f, 0.4f), false, 90f);
        else
        {
            Part(t, PrimitiveType.Cube, new Vector3(0.12f, CounterH + 0.06f, 0.15f), new Vector3(0.32f, 0.02f, 0.06f), Mat("Steel", new Color(0.8f, 0.83f, 0.86f)));
            Part(t, PrimitiveType.Cube, new Vector3(-0.1f, CounterH + 0.065f, 0.15f), new Vector3(0.12f, 0.03f, 0.06f), Mat("Handle", new Color(0.24f, 0.15f, 0.12f)));
        }
        t.AddComponent<ChopStation>().topExtra = 0.05f;
    }

    // الغرض: تُبنى كومة الصحون.
    static void PlatesTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "Plates", pos);
        CounterBody(t, face, Walnut, CounterCream);
        var white = Mat("Plate", new Color(0.97f, 0.97f, 0.97f));
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = new Vector3(0f, CounterH + i * 0.045f, 0f);
            if (mPlate != null) Fit(mPlate, t.transform, p, new Vector3(0.55f, 0.05f, 0.55f), false, 0f);
            else Part(t, PrimitiveType.Cylinder, p + Vector3.up * 0.02f, new Vector3(0.5f, 0.02f, 0.5f), white);
        }
        var ps = t.AddComponent<PlateStack>();
        ps.topExtra = 0.2f;
        ps.plateModel = mPlate;
        ps.plateMaterial = white;
    }

    // الغرض: يُبنى مكان التسليم.
    static void ServeTile(GameObject root, Vector3 pos)
    {
        var t = Tile(root, "ServeWindow", pos);
        var green = truck ? MatS("Truck_Pink", TruckPink, 0.55f) : (restaurant ? MatS("Rest_Pass_Body", new Color(0.3f, 0.3f, 0.32f), 0.6f) : Mat("Serve_Body", new Color(0.27f, 0.55f, 0.2f)));
        var glow = truck ? MatS("Serve_Ledge", new Color(0.98f, 0.96f, 0.92f), 0.5f) : (restaurant ? MatS("Rest_Pass_Top", new Color(0.88f, 0.89f, 0.91f), 0.9f) : MatGlow("Serve_Top", new Color(0.55f, 0.85f, 0.3f), 0.6f));
        Part(t, PrimitiveType.Cube, new Vector3(0f, (CounterH - 0.08f) / 2f, 0f), new Vector3(0.96f, CounterH - 0.08f, 0.96f), green);
        Part(t, PrimitiveType.Cube, new Vector3(0f, CounterH - 0.04f, 0f), new Vector3(1f, 0.08f, 1f), glow);
        Part(t, PrimitiveType.Cylinder, new Vector3(0f, CounterH + 0.03f, 0f), new Vector3(0.14f, 0.03f, 0.14f), Mat("Bell_Base", new Color(0.2f, 0.2f, 0.2f)));
        Part(t, PrimitiveType.Sphere, new Vector3(0f, CounterH + 0.08f, 0f), new Vector3(0.16f, 0.12f, 0.16f), Mat("Bell", new Color(0.96f, 0.71f, 0f)));
        t.AddComponent<ServeWindow>();
    }

    // الغرض: تُبنى الزبالة.
    static void TrashTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "Trash", pos);
        if (mTrash != null) Fit(mTrash, t.transform, Vector3.zero, new Vector3(0.75f, 0.95f, 0.75f), false, face);
        else
        {
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.42f, 0f), new Vector3(0.65f, 0.42f, 0.65f), Mat("TrashBin", new Color(0.32f, 0.34f, 0.36f)));
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.85f, 0f), new Vector3(0.7f, 0.02f, 0.7f), Mat("TrashLid", new Color(0.2f, 0.21f, 0.22f)));
        }
        t.AddComponent<Trash>();
    }

    // الغرض: تُبنى مكينة القهوة.
    static void BrewTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "BrewMachine", pos);
        CounterBody(t, face, Walnut, CounterCream);
        var g = new GameObject("Machine");
        g.transform.SetParent(t.transform, false);
        g.transform.localRotation = Quaternion.Euler(0f, face, 0f);
        var body = MatS("Machine_Cream", new Color(0.93f, 0.86f, 0.74f), 0.55f);
        var accent = MatS("Machine_Mustard", Mustard, 0.6f);
        var steel = MatS("Machine_Steel", new Color(0.78f, 0.8f, 0.83f), 0.85f);
        var dark = MatS("Machine_Dark", new Color(0.12f, 0.11f, 0.11f), 0.5f);
        float y0 = CounterH;
        Part(g, PrimitiveType.Cube, new Vector3(0f, y0 + 0.29f, -0.24f), new Vector3(0.56f, 0.58f, 0.26f), body);
        Part(g, PrimitiveType.Cube, new Vector3(0f, y0 + 0.3f, -0.105f), new Vector3(0.5f, 0.06f, 0.012f), accent);
        Part(g, PrimitiveType.Cube, new Vector3(0f, y0 + 0.55f, -0.1f), new Vector3(0.56f, 0.1f, 0.42f), body);
        Part(g, PrimitiveType.Cube, new Vector3(0f, y0 + 0.555f, 0.112f), new Vector3(0.56f, 0.04f, 0.01f), accent);
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, y0 + 0.47f, 0.02f), new Vector3(0.13f, 0.03f, 0.13f), steel);
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, y0 + 0.43f, 0.02f), new Vector3(0.11f, 0.02f, 0.11f), steel);
        Part(g, PrimitiveType.Cube, new Vector3(0f, y0 + 0.43f, 0.15f), new Vector3(0.04f, 0.03f, 0.18f), dark);
        Part(g, PrimitiveType.Cube, new Vector3(0f, y0 + 0.02f, 0.02f), new Vector3(0.5f, 0.04f, 0.32f), steel);
        for (int i = 0; i < 5; i++)
            Part(g, PrimitiveType.Cube, new Vector3(0f, y0 + 0.042f, -0.1f + i * 0.06f), new Vector3(0.46f, 0.005f, 0.015f), dark);
        var gauge = Part(g, PrimitiveType.Cylinder, new Vector3(-0.15f, y0 + 0.36f, -0.105f), new Vector3(0.11f, 0.01f, 0.11f), Mat("Gauge_Face", new Color(0.98f, 0.97f, 0.94f)));
        gauge.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(g, PrimitiveType.Sphere, new Vector3(0.17f, y0 + 0.36f, -0.105f), Vector3.one * 0.05f, MatGlow("Machine_Light", new Color(0.5f, 1f, 0.7f), 1.2f));
        var cupM = Mat("Cup_White", new Color(0.97f, 0.96f, 0.93f));
        Part(g, PrimitiveType.Cylinder, new Vector3(-0.12f, y0 + 0.635f, -0.15f), new Vector3(0.09f, 0.035f, 0.09f), cupM);
        Part(g, PrimitiveType.Cylinder, new Vector3(0.1f, y0 + 0.635f, -0.12f), new Vector3(0.09f, 0.035f, 0.09f), cupM);
        if (mWhisk != null) Fit(mWhisk, g.transform, new Vector3(0.36f, y0, 0.25f), Vector3.one * 0.16f, false, 30f);
        var b = t.AddComponent<BrewStation>();
        b.topExtra = 0.04f;
        b.chopTime = 2.2f;
    }

    // الغرض: تُبنى الشواية.
    static void GrillTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "Grill", pos);
        var g = new GameObject("GrillBody");
        g.transform.SetParent(t.transform, false);
        g.transform.localRotation = Quaternion.Euler(0f, face, 0f);
        var body = MatS("Grill_Black", new Color(0.12f, 0.12f, 0.13f), 0.6f);
        var steel = MatS("Grill_Steel", new Color(0.7f, 0.72f, 0.75f), 0.8f);
        var red = MatS("Grill_Red", new Color(0.82f, 0.25f, 0.2f), 0.55f);
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), new Vector3(0.96f, 0.84f, 0.94f), body);
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0.475f), new Vector3(0.8f, 0.5f, 0.02f), red).name = "Grill_Door";
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.62f, 0.51f), new Vector3(0.025f, 0.28f, 0.025f), steel).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        for (int i = 0; i < 3; i++)
            Part(g, PrimitiveType.Cylinder, new Vector3(-0.2f + i * 0.2f, 0.78f, 0.49f), new Vector3(0.06f, 0.015f, 0.06f), steel).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var coals = Part(g, PrimitiveType.Cube, new Vector3(0f, CounterH - 0.03f, 0f), new Vector3(0.82f, 0.04f, 0.8f), MatGlow("Grill_Coals", new Color(1f, 0.42f, 0.1f), 1.2f));
        coals.name = "Coals";
        for (int i = 0; i < 8; i++)
            Part(g, PrimitiveType.Cube, new Vector3(-0.35f + i * 0.1f, CounterH + 0.005f, 0f), new Vector3(0.025f, 0.02f, 0.82f), steel);
        Part(g, PrimitiveType.Cube, new Vector3(0f, CounterH + 0.01f, 0.43f), new Vector3(0.96f, 0.04f, 0.06f), body);
        Part(g, PrimitiveType.Cube, new Vector3(0f, CounterH + 0.01f, -0.43f), new Vector3(0.96f, 0.04f, 0.06f), body);
        var gr = t.AddComponent<Grill>();
        gr.topExtra = 0.02f;
        gr.coals = coals.GetComponent<Renderer>();
    }

    static readonly Color Grass = new Color(0.45f, 0.68f, 0.32f);
    static readonly Color HouseBlue = new Color(0.62f, 0.76f, 0.88f);
    static readonly Color Teak = new Color(0.62f, 0.4f, 0.22f);

    // الغرض: يُبنى الحوش.
    static void BuildYard(GameObject root, int C, int R)
    {
        float W = C + Side * 2f;
        float z = R / 2f;

        var grass = Block(root, "Grass", new Vector3(0f, -0.12f, -1f), new Vector3(W + 10f, 0.2f, R + 10f), TexMat("Grass", "GrassTex", GrassTex(), new Vector2((W + 10f) / 3f, (R + 10f) / 3f)), true);
        var deck = Block(root, "Deck", new Vector3(0f, -0.1f, 0f), new Vector3(C + 0.6f, 0.2f, R + 0.3f), TexMat("Deck_Wood", "FloorWood", WoodTex(), new Vector2((C + 0.6f) / 4f, R / 2f)), true);
        Block(root, "Deck_Edge", new Vector3(0f, -0.06f, -R / 2f - 0.17f), new Vector3(C + 0.7f, 0.14f, 0.08f), Mat("Deck_Edge", new Color(0.55f, 0.38f, 0.24f)), false);

        var siding = Mat("House_Cream", new Color(0.94f, 0.9f, 0.81f));
        Block(root, "House_Wall", new Vector3(0f, 1.5f, z + 0.15f), new Vector3(W + 0.6f, 3f, 0.3f), siding, true);
        var teak = MatS("House_Teak", Teak, 0.3f);
        var teakDark = Mat("House_TeakLine", Teak * 0.7f);
        float panelW = 3.2f;
        Block(root, "Teak_Panel", new Vector3(0f, 1.5f, z - 0.01f), new Vector3(panelW, 3f, 0.03f), teak, false);
        for (int i = 0; i <= 16; i++)
            Block(root, "Teak_Line", new Vector3(-panelW / 2f + i * (panelW / 16f), 1.5f, z - 0.03f), new Vector3(0.015f, 3f, 0.01f), teakDark, false);
        Block(root, "Roof_Edge", new Vector3(0f, 3.02f, z - 0.25f), new Vector3(W + 0.8f, 0.12f, 0.8f), Mat("Roof_Dark", Charcoal), false);
        var white = Mat("Trim_Charcoal", Charcoal);
        foreach (float wx in new[] { -C / 4f - 1.0f, C / 4f + 1.0f })
        {
            BuildWindow(root, new Vector3(wx, 1.2f, z));
            McmPlanter(root.transform, new Vector3(wx + (wx > 0f ? 0.95f : -0.95f), 0f, z - 0.35f), wx > 0f ? 1 : 0);
        }
        BreezeBlocks(root.transform, new Vector3(-panelW / 2f - 0.55f, 0f, z - 0.07f));
        Block(root, "Door", new Vector3(0f, 1.05f, z - 0.04f), new Vector3(0.9f, 2.1f, 0.05f), MatS("Door_Orange", BurntOrange, 0.4f), false);
        for (int i = 0; i < 3; i++)
            Block(root, "Door_Glass", new Vector3(0f, 1.45f - i * 0.28f, z - 0.07f), new Vector3(0.12f, 0.16f, 0.01f), MatGlow("Door_GlassGlow", new Color(1f, 0.85f, 0.6f), 0.8f), false);
        Block(root, "Door_Frame", new Vector3(0f, 2.13f, z - 0.05f), new Vector3(1.05f, 0.08f, 0.06f), white, false);
        Part(root, PrimitiveType.Sphere, new Vector3(0.32f, 1.0f, z - 0.06f), Vector3.one * 0.07f, MatS("Brass", new Color(0.85f, 0.68f, 0.3f), 0.8f)).name = "Door_Knob";

        StringLights(root, new Vector3(-W / 2f + 0.2f, 2.5f, z - 0.05f), new Vector3(W / 2f - 0.2f, 2.5f, z - 0.05f), 0.35f, 0);

        PicketFence(root, new Vector3(-W / 2f, 0f, -R / 2f - 0.2f), new Vector3(-W / 2f, 0f, z));
        PicketFence(root, new Vector3(W / 2f, 0f, -R / 2f - 0.2f), new Vector3(W / 2f, 0f, z));

        Invisible(root, "Wall_Front (invisible)", new Vector3(0f, 1f, -R / 2f - 0.15f), new Vector3(W, 2f, 0.3f));
        if (!serveAtTable) Invisible(root, "Wall_PlayLeft (invisible)", new Vector3(-C / 2f - 0.1f, 1f, 0f), new Vector3(0.2f, 2f, R));
        Invisible(root, "Wall_PlayRight (invisible)", new Vector3(C / 2f + 0.1f, 1f, 0f), new Vector3(0.2f, 2f, R));
        Invisible(root, "Wall_Left (invisible)", new Vector3(-W / 2f + 0.1f, 1f, 0f), new Vector3(0.2f, 2f, R));

        float lx = -C / 2f - Side / 2f, rx = C / 2f + Side / 2f;

        PicnicTable(root.transform, new Vector3(lx, 0f, -R / 2f + 1.4f));
        Balloons(root.transform, new Vector3(lx - 0.6f, 0f, z - 0.5f), 0);

        Cooler(root.transform, new Vector3(rx, 0f, -R / 2f + 0.9f));
        Tree(root.transform, new Vector3(rx + 0.3f, 0f, z - 0.6f), 1);
        Balloons(root.transform, new Vector3(rx - 0.5f, 0f, z - 0.3f), 1);
        CutePlant(root.transform, new Vector3(lx + 0.8f, 0f, z - 0.35f), 0.7f, 4);
    }

    // ===================== عربة الأكل =====================
    static readonly Color TruckMint = new Color(0.55f, 0.82f, 0.78f);
    static readonly Color TruckPink = new Color(0.95f, 0.6f, 0.66f);
    const float GroundY = -0.85f;

    // الغرض: تُبنى عربة أكل كاملة (من الداخل مكشوفة من فوق) مع المقصورة والكفرات والزباين برا، وأماكن تتغير حسب المرحلة.
    static void BuildTruck(GameObject root, int C, int R)
    {
        float hx = C / 2f + 0.12f, hz = R / 2f + 0.12f;
        var paint = MatS("Truck_Mint", TruckMint, 0.55f);
        var pink = MatS("Truck_Pink", TruckPink, 0.55f);
        var inner = Mat("Truck_Inner", new Color(0.96f, 0.94f, 0.9f));
        var steel = MatS("Truck_Steel", new Color(0.78f, 0.8f, 0.83f), 0.75f);
        var dark = MatS("Truck_Dark", new Color(0.12f, 0.12f, 0.14f), 0.4f);
        var glass = MatS("Truck_Glass", new Color(0.55f, 0.75f, 0.85f), 0.9f);

        // أرضية العربة (معدن) وجسمها تحت
        var floor = Block(root, "Truck_Floor", new Vector3(0f, -0.06f, 0f), new Vector3(hx * 2f, 0.12f, hz * 2f), TexMat("Truck_FloorPlate", "TruckPlate", PlateTex(), new Vector2(C / 1.5f, R / 1.5f)), true);
        Block(root, "Truck_Chassis", new Vector3(0f, -0.38f, 0f), new Vector3(hx * 2f + 0.1f, 0.55f, hz * 2f + 0.1f), paint, false);
        Block(root, "Truck_Stripe_Front", new Vector3(0f, -0.3f, -hz - 0.06f), new Vector3(hx * 2f + 0.1f, 0.12f, 0.02f), pink, false);
        Block(root, "Truck_Bumper", new Vector3(0f, -0.62f, -hz - 0.04f), new Vector3(hx * 2f + 0.2f, 0.1f, 0.08f), steel, false);

        // الجدران: ورا عالي، والجوانب، وقدام قصير لين مستوى الطاولة
        Block(root, "Truck_Wall_Back", new Vector3(0f, 1.2f, hz + 0.06f), new Vector3(hx * 2f + 0.12f, 2.4f, 0.12f), inner, true);
        Block(root, "Truck_Wall_Back_Out", new Vector3(0f, 1.2f, hz + 0.13f), new Vector3(hx * 2f + 0.14f, 2.4f, 0.02f), paint, false);
        foreach (int sx in new[] { -1, 1 })
        {
            Block(root, "Truck_Wall_Side", new Vector3(sx * (hx + 0.06f), 1.2f, 0f), new Vector3(0.12f, 2.4f, hz * 2f + 0.12f), inner, true);
            Block(root, "Truck_Wall_Side_Out", new Vector3(sx * (hx + 0.13f), 1.2f, 0f), new Vector3(0.02f, 2.4f, hz * 2f + 0.14f), paint, false);
            Block(root, "Truck_Side_Stripe", new Vector3(sx * (hx + 0.145f), 0.35f, 0f), new Vector3(0.01f, 0.14f, hz * 2f + 0.1f), pink, false);
        }
        Block(root, "Truck_Wall_Front", new Vector3(0f, 0.42f, -hz - 0.06f), new Vector3(hx * 2f + 0.12f, 0.84f, 0.12f), paint, true);
        Block(root, "Truck_Roof_Trim", new Vector3(0f, 2.42f, hz + 0.06f), new Vector3(hx * 2f + 0.3f, 0.08f, 0.2f), pink, false);
        // لوحة المنيو من الداخل
        Block(root, "Menu_Board", new Vector3(-2.3f, 1.95f, hz - 0.01f), new Vector3(2.2f, 0.7f, 0.03f), Mat("Menu_Board", new Color(0.18f, 0.2f, 0.2f)), false);
        for (int i = 0; i < 4; i++)
            Block(root, "Menu_Line", new Vector3(-2.3f + (i % 2 == 0 ? -0.45f : 0.45f), 2.08f - (i / 2) * 0.22f, hz - 0.03f), new Vector3(0.8f, 0.05f, 0.01f), Mat("Menu_Chalk", new Color(0.92f, 0.9f, 0.85f)), false);
        BuildTruckWindow(root, new Vector3(2.4f, 1.7f, hz), glass);
        Label3D(root, "NINA'S KITCHEN", new Vector3(-1.6f, 0.22f, -hz - 0.135f), 0.075f, new Color(0.98f, 0.97f, 0.94f));

        // المقصورة (قمرة السواق) يسار
        float cx0 = -hx - 0.12f;
        var cab = new GameObject("Truck_Cab"); cab.transform.SetParent(root.transform);
        Block(cab, "Cab_Body", new Vector3(cx0 - 1.0f, 0.35f, 0f), new Vector3(2.0f, 1.9f, hz * 2f), paint, true);
        Block(cab, "Cab_Hood", new Vector3(cx0 - 2.25f, -0.2f, 0f), new Vector3(0.6f, 0.8f, hz * 2f - 0.2f), paint, true);
        Block(cab, "Cab_Windshield", new Vector3(cx0 - 2.01f, 0.85f, 0f), new Vector3(0.04f, 0.75f, hz * 2f - 0.5f), glass, false);
        Block(cab, "Cab_Window_Front", new Vector3(cx0 - 1.0f, 0.85f, -hz - 0.01f), new Vector3(1.1f, 0.6f, 0.04f), glass, false);
        Block(cab, "Cab_Roof", new Vector3(cx0 - 1.0f, 1.32f, 0f), new Vector3(2.1f, 0.06f, hz * 2f + 0.06f), pink, false);
        foreach (int sz in new[] { -1, 1 })
        {
            Part(cab, PrimitiveType.Sphere, new Vector3(cx0 - 2.56f, -0.1f, sz * (hz - 0.35f)), new Vector3(0.05f, 0.18f, 0.18f), MatGlow("Headlight", new Color(1f, 0.95f, 0.8f), 1.2f));
        }
        Block(cab, "Cab_Grille", new Vector3(cx0 - 2.56f, -0.35f, 0f), new Vector3(0.04f, 0.25f, 0.9f), steel, false);

        // الكفرات
        foreach (float wx in new[] { cx0 - 1.7f, -2.6f, 2.8f })
            foreach (int sz in new[] { -1, 1 })
            {
                var w = Part(root, PrimitiveType.Cylinder, new Vector3(wx, GroundY + 0.42f, sz * (hz + 0.02f)), new Vector3(0.84f, 0.12f, 0.84f), dark);
                w.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var hub = Part(root, PrimitiveType.Cylinder, new Vector3(wx, GroundY + 0.42f, sz * (hz + 0.1f)), new Vector3(0.38f, 0.05f, 0.38f), steel);
                hub.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }

        // مظلة مخططة فوق شباك التقديم من برا (جهة اليمين)
        var aw = new GameObject("Awning"); aw.transform.SetParent(root.transform);
        for (int i = 0; i < 8; i++)
        {
            var st = Part(aw, PrimitiveType.Cube, new Vector3(hx + 0.55f, 2.25f, -hz + 0.35f + i * ((hz * 2f - 0.7f) / 7f)), new Vector3(0.95f, 0.04f, (hz * 2f - 0.7f) / 7f), i % 2 == 0 ? pink : Mat("Awning_White", new Color(0.98f, 0.97f, 0.94f)));
            st.transform.rotation = Quaternion.Euler(0f, 0f, -18f);
        }

        // جدران مخفية للعب
        Invisible(root, "Wall_Front (invisible)", new Vector3(0f, 1f, -hz - 0.1f), new Vector3(hx * 2f, 2f, 0.2f));

        // الزباين واقفين برا قدام شباك التقديم
        var looks = CustomerLooks();
        var list = new List<Transform>();
        Vector3 spawn = new Vector3(hx + 6f, GroundY, -hz - 1.3f);
        for (int i = 0; i < 5; i++)
            list.Add(Chibi(root.transform, "Customer_" + i, spawn, 270f, looks[i], ChibiAnim.Mode.Walk).transform);
        var q = root.AddComponent<CustomerQueue>();
        q.customers = list.ToArray();
        q.slotStart = new Vector3(2.9f, GroundY, -hz - 0.75f);
        q.slotStep = new Vector3(1.0f, 0f, -0.3f);
        q.spawn = spawn;
        q.exit = new Vector3(-hx - 7f, GroundY, -hz - 1.5f);

        // الأماكن (تتغير حسب المرحلة)
        ThemePark(root, hx, hz);
        ThemeCity(root, hx, hz);
        ThemeBeach(root, hx, hz);
        ThemeDesert(root, hx, hz);
        var lights = new GameObject("Theme_Lights"); lights.transform.SetParent(root.transform);
        StringLights(lights, new Vector3(-hx - 2.8f, 2.7f, hz + 0.5f), new Vector3(hx + 2.5f, 2.7f, hz + 0.5f), 0.25f, 2);
        root.AddComponent<TruckTheme>();
    }

    // الغرض: يُصنَع Animator للزباين: وقفتين (Idle) ومشي، بدون حركة الجذر.
    static RuntimeAnimatorController GuestController()
    {
        string path = CharFolder + "/GuestAnimator.controller";
        var have = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
        if (have != null && have.animationClips.Length >= 2) return have;
        var idles = new List<string>();
        string walk = null;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { CharFolder }))
        {
            string pth = AssetDatabase.GUIDToAssetPath(guid);
            string n = Norm(pth);
            if (n.Contains("guest@")) idles.Add(pth);
            else if (n.Contains("walking")) walk = pth;
        }
        idles.Sort();
        var all = new List<string>(idles);
        if (walk != null) all.Add(walk);
        foreach (var src in all)
        {
            var imp = AssetImporter.GetAtPath(src) as ModelImporter;
            if (imp == null) continue;
            bool changed = false;
            if (imp.animationType != ModelImporterAnimationType.Human) { imp.animationType = ModelImporterAnimationType.Human; changed = true; }
            var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                if (!c.loopTime) changed = true;
                c.loopTime = true; c.lockRootRotation = true; c.lockRootHeightY = true;
                c.keepOriginalOrientation = true; c.keepOriginalPositionY = true;
                if (src != walk) { c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true; }
            }
            if (imp.clipAnimations.Length == 0) changed = true;
            if (changed && clips.Length > 0) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
        }
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        for (int i = 0; i < idles.Count && i < 2; i++) sm.AddState("Idle_" + i).motion = Clip(idles[i]);
        if (walk != null) sm.AddState("Walk").motion = Clip(walk);
        report.Add("Guests: " + idles.Count + " idle animations" + (walk != null ? " + walking" : ""));
        return ctrl;
    }

    // الغرض: خانة الغلاية (موية حارة للماتشا).
    static void KettleTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "Kettle", pos);
        CounterBody(t, face, Walnut, CounterCream);
        var white = MatS("Kettle_White", new Color(0.95f, 0.95f, 0.93f), 0.7f);
        var black = MatS("Kettle_Black", new Color(0.12f, 0.12f, 0.13f), 0.5f);
        float y = CounterH;
        Part(t, PrimitiveType.Cylinder, new Vector3(0.1f, y + 0.015f, 0.05f), new Vector3(0.3f, 0.015f, 0.3f), black).name = "Kettle_Base";
        Part(t, PrimitiveType.Cylinder, new Vector3(0.1f, y + 0.16f, 0.05f), new Vector3(0.24f, 0.13f, 0.24f), white).name = "Kettle_Body";
        Part(t, PrimitiveType.Sphere, new Vector3(0.1f, y + 0.3f, 0.05f), new Vector3(0.2f, 0.06f, 0.2f), white);
        var spout = Part(t, PrimitiveType.Cylinder, new Vector3(-0.04f, y + 0.24f, 0.05f), new Vector3(0.04f, 0.08f, 0.04f), white);
        spout.transform.localRotation = Quaternion.Euler(0f, 0f, 50f);
        Part(t, PrimitiveType.Cube, new Vector3(0.24f, y + 0.2f, 0.05f), new Vector3(0.03f, 0.18f, 0.06f), black).name = "Kettle_Handle";
        Part(t, PrimitiveType.Sphere, new Vector3(0.1f, y + 0.35f, 0.05f), Vector3.one * 0.04f, black);
        Part(t, PrimitiveType.Cylinder, new Vector3(-0.2f, y + 0.012f, -0.15f), new Vector3(0.22f, 0.012f, 0.22f), Mat("Kettle_Mat", new Color(0.55f, 0.75f, 0.95f)));
        t.AddComponent<KettleStation>().chopTime = 1.2f;
    }

    // الغرض: خانة المخفقة الخشب (خفق الماتشا).
    static void WhiskTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "Whisk", pos);
        CounterBody(t, face, Walnut, CounterCream);
        var bamboo = MatS("Whisk_Bamboo", new Color(0.86f, 0.74f, 0.5f), 0.4f);
        var bowl = MatS("Whisk_Bowl", new Color(0.32f, 0.44f, 0.3f), 0.6f);
        float y = CounterH;
        Part(t, PrimitiveType.Cylinder, new Vector3(0.15f, y + 0.012f, -0.1f), new Vector3(0.3f, 0.012f, 0.3f), Mat("Whisk_Tray", new Color(0.62f, 0.45f, 0.3f)));
        Part(t, PrimitiveType.Sphere, new Vector3(0.15f, y + 0.07f, -0.1f), new Vector3(0.22f, 0.12f, 0.22f), bowl).name = "Matcha_Bowl";
        var w = new GameObject("Bamboo_Whisk"); w.transform.SetParent(t.transform, false); w.transform.localPosition = new Vector3(-0.18f, y, 0.12f);
        Part(w, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.035f, 0.08f, 0.035f), bamboo);
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * Mathf.Deg2Rad;
            var tine = Part(w, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.035f, 0.07f, Mathf.Sin(a) * 0.035f), new Vector3(0.008f, 0.12f, 0.008f), bamboo);
            tine.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 14f, 0f, -Mathf.Cos(a) * 14f);
        }
        t.AddComponent<WhiskStation>().chopTime = 2f;
    }

    // الغرض: شباك صغير بالجدار اللي ورا يطل على المكان.
    static void BuildTruckWindow(GameObject root, Vector3 at, Material glass)
    {
        var frame = Mat("Truck_WinFrame", new Color(0.98f, 0.97f, 0.94f));
        Block(root, "Truck_Window", at + new Vector3(0f, 0f, -0.01f), new Vector3(1.6f, 0.8f, 0.03f), MatGlow("Truck_WinSky", new Color(0.75f, 0.88f, 0.95f), 0.6f), false);
        Block(root, "Truck_Window_F1", at + new Vector3(0f, 0.42f, -0.03f), new Vector3(1.7f, 0.06f, 0.05f), frame, false);
        Block(root, "Truck_Window_F2", at + new Vector3(0f, -0.42f, -0.03f), new Vector3(1.7f, 0.06f, 0.05f), frame, false);
        Block(root, "Truck_Window_F3", at + new Vector3(0f, 0f, -0.03f), new Vector3(0.05f, 0.8f, 0.05f), frame, false);
    }

    // الغرض: كتابة ثلاثية الأبعاد بسيطة.
    static void Label3D(GameObject root, string text, Vector3 pos, float size, Color col)
    {
        var g = new GameObject("Label_" + text);
        g.transform.SetParent(root.transform);
        g.transform.position = pos;
        var tm = g.AddComponent<TextMesh>();
        tm.text = text; tm.characterSize = size; tm.fontSize = 64; tm.anchor = TextAnchor.MiddleCenter; tm.color = col; tm.fontStyle = FontStyle.Bold;
        var mr = g.GetComponent<MeshRenderer>();
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null) { tm.font = f; mr.sharedMaterial = f.material; }
    }

    static GameObject ThemeGroup(GameObject root, string name)
    {
        var g = new GameObject("Theme_" + name); g.transform.SetParent(root.transform); return g;
    }

    // الغرض: حديقة: عشب وأشجار وكراسي.
    static void ThemePark(GameObject root, float hx, float hz)
    {
        var g = ThemeGroup(root, "Park");
        Block(g, "Ground", new Vector3(0f, GroundY - 0.1f, 0f), new Vector3(40f, 0.2f, 30f), TexMat("Grass", "GrassTex", GrassTex(), new Vector2(12f, 9f)), true);
        Block(g, "Path", new Vector3(0f, GroundY + 0.005f, -hz - 1.6f), new Vector3(30f, 0.02f, 2.2f), Mat("Park_Path", new Color(0.86f, 0.8f, 0.68f)), false);
        Tree(g.transform, new Vector3(-hx - 4.2f, GroundY, hz + 1.5f), 0);
        Tree(g.transform, new Vector3(hx + 3.5f, GroundY, hz + 1.2f), 1);
        Tree(g.transform, new Vector3(1.0f, GroundY, hz + 3.5f), 2);
        Tree(g.transform, new Vector3(-3.5f, GroundY, hz + 3.8f), 3);
        Bench(g, new Vector3(hx + 2.2f, GroundY, -0.5f));
        Bench(g, new Vector3(-hx - 4.5f, GroundY, -hz - 1.0f));
    }

    // الغرض: مدينة: شارع ورصيف ومباني وأعمدة إنارة.
    static void ThemeCity(GameObject root, float hx, float hz)
    {
        var g = ThemeGroup(root, "City");
        Block(g, "Road", new Vector3(0f, GroundY - 0.1f, 0f), new Vector3(40f, 0.2f, 30f), Mat("Asphalt", new Color(0.32f, 0.33f, 0.36f)), true);
        Block(g, "Sidewalk", new Vector3(0f, GroundY + 0.03f, -hz - 1.7f), new Vector3(40f, 0.08f, 2.4f), Mat("Sidewalk", new Color(0.78f, 0.77f, 0.74f)), false);
        for (int i = 0; i < 12; i++) Block(g, "Road_Line", new Vector3(-16f + i * 3f, GroundY + 0.002f, hz + 1.3f), new Vector3(1.4f, 0.01f, 0.12f), Mat("Road_Line", new Color(0.95f, 0.85f, 0.4f)), false);
        Color[] cols = { new Color(0.93f, 0.82f, 0.7f), new Color(0.75f, 0.83f, 0.9f), new Color(0.95f, 0.75f, 0.72f), new Color(0.82f, 0.88f, 0.76f), new Color(0.9f, 0.88f, 0.82f) };
        for (int i = 0; i < 7; i++)
        {
            float x = -14f + i * 4.6f, h = 4f + (i * 37 % 5) * 0.8f;
            var bm = Mat("Building_" + i % 5, cols[i % 5]);
            Block(g, "Building", new Vector3(x, GroundY + h / 2f, hz + 4.5f), new Vector3(4.3f, h, 3f), bm, false);
            for (int wy = 0; wy < (int)(h / 1.2f); wy++)
                for (int wx = 0; wx < 3; wx++)
                    Block(g, "Building_Win", new Vector3(x - 1.3f + wx * 1.3f, GroundY + 1.2f + wy * 1.2f, hz + 2.98f), new Vector3(0.7f, 0.6f, 0.03f), MatGlow("Building_WinGlow", new Color(1f, 0.88f, 0.6f), 0.5f), false);
        }
        foreach (float lx in new[] { -hx - 3.5f, hx + 2.0f })
        {
            Part(g, PrimitiveType.Cylinder, new Vector3(lx, GroundY + 1.5f, -hz - 2.6f), new Vector3(0.08f, 1.5f, 0.08f), Mat("Lamp_Post", new Color(0.15f, 0.16f, 0.18f)));
            Part(g, PrimitiveType.Sphere, new Vector3(lx, GroundY + 3.05f, -hz - 2.6f), new Vector3(0.3f, 0.3f, 0.3f), MatGlow("Lamp_Post_Glow", new Color(1f, 0.9f, 0.65f), 1.4f));
        }
    }

    // الغرض: بحر: رمل وموية ونخل ومظلات.
    static void ThemeBeach(GameObject root, float hx, float hz)
    {
        var g = ThemeGroup(root, "Beach");
        Block(g, "Sand", new Vector3(0f, GroundY - 0.1f, -2f), new Vector3(40f, 0.2f, 26f), Mat("Sand", new Color(0.95f, 0.87f, 0.68f)), true);
        Block(g, "Sea", new Vector3(0f, GroundY - 0.05f, hz + 9f), new Vector3(40f, 0.1f, 14f), MatS("Sea", new Color(0.35f, 0.72f, 0.85f), 0.9f), false);
        Block(g, "Foam", new Vector3(0f, GroundY - 0.02f, hz + 2.1f), new Vector3(40f, 0.06f, 0.3f), Mat("Foam", new Color(0.97f, 0.98f, 0.98f)), false);
        foreach (var pt in new[] { new Vector3(-hx - 4f, 0, hz + 0.5f), new Vector3(hx + 3.2f, 0, hz + 0.8f), new Vector3(hx + 4.5f, 0, -hz - 2f) })
            Palm(g, pt + Vector3.up * GroundY);
        Umbrella(g, new Vector3(-hx - 4.3f, GroundY, -hz - 1.6f), TruckPink);
        Umbrella(g, new Vector3(hx + 2.0f, GroundY, hz + 1.5f), new Color(0.98f, 0.82f, 0.35f));
    }

    // الغرض: بر: رمل وكثبان وخيام ونار.
    static void ThemeDesert(GameObject root, float hx, float hz)
    {
        var g = ThemeGroup(root, "Desert");
        Block(g, "Dunes_Ground", new Vector3(0f, GroundY - 0.1f, 0f), new Vector3(40f, 0.2f, 30f), Mat("Desert_Sand", new Color(0.88f, 0.7f, 0.5f)), true);
        for (int i = 0; i < 5; i++)
            Part(g, PrimitiveType.Sphere, new Vector3(-14f + i * 7f, GroundY - 0.6f, hz + 6f + (i % 2) * 2f), new Vector3(9f, 3.5f, 5f), Mat("Dune", new Color(0.85f, 0.66f, 0.46f)));
        Tent(g, new Vector3(-hx - 4.2f, GroundY, hz + 0.8f), new Color(0.75f, 0.35f, 0.25f));
        Tent(g, new Vector3(hx + 3.8f, GroundY, hz + 1.2f), new Color(0.35f, 0.4f, 0.6f));
        var fire = new GameObject("Campfire"); fire.transform.SetParent(g.transform); fire.transform.position = new Vector3(hx + 2.4f, GroundY, -hz - 1.2f);
        for (int i = 0; i < 5; i++) { var l = Part(fire, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.08f, 0.3f, 0.08f), Mat("Firewood", new Color(0.4f, 0.26f, 0.16f))); l.transform.localRotation = Quaternion.Euler(80f, i * 72f, 0f); }
        Part(fire, PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0f), new Vector3(0.35f, 0.5f, 0.35f), MatGlow("Fire", new Color(1f, 0.55f, 0.15f), 2.5f));
        var fl = new GameObject("Fire_Light").AddComponent<Light>(); fl.transform.SetParent(fire.transform, false); fl.transform.localPosition = Vector3.up * 0.6f;
        fl.type = LightType.Point; fl.color = new Color(1f, 0.6f, 0.3f); fl.range = 5f; fl.intensity = 2.5f;
    }

    static void Bench(GameObject g, Vector3 at)
    {
        var w = Mat("Bench_Wood", new Color(0.62f, 0.42f, 0.26f)); var m = Mat("Bench_Metal", new Color(0.2f, 0.22f, 0.24f));
        Part(g, PrimitiveType.Cube, at + new Vector3(0f, 0.45f, 0f), new Vector3(1.4f, 0.06f, 0.45f), w);
        Part(g, PrimitiveType.Cube, at + new Vector3(0f, 0.75f, 0.2f), new Vector3(1.4f, 0.35f, 0.05f), w);
        foreach (int s in new[] { -1, 1 }) Part(g, PrimitiveType.Cube, at + new Vector3(s * 0.6f, 0.22f, 0f), new Vector3(0.06f, 0.45f, 0.4f), m);
    }

    static void Palm(GameObject g, Vector3 at)
    {
        var bark = Mat("Palm_Bark", new Color(0.62f, 0.47f, 0.3f)); var leaf = Mat("Palm_Leaf", new Color(0.3f, 0.62f, 0.35f));
        for (int i = 0; i < 6; i++) Part(g, PrimitiveType.Cylinder, at + new Vector3(i * 0.05f, 0.25f + i * 0.5f, 0f), new Vector3(0.28f - i * 0.02f, 0.26f, 0.28f - i * 0.02f), bark);
        for (int i = 0; i < 6; i++)
        {
            var l = Part(g, PrimitiveType.Sphere, at + new Vector3(0.3f + Mathf.Cos(i * 60f * Mathf.Deg2Rad) * 0.8f, 3.2f, Mathf.Sin(i * 60f * Mathf.Deg2Rad) * 0.8f), new Vector3(1.4f, 0.12f, 0.45f), leaf);
            l.transform.rotation = Quaternion.Euler(0f, -i * 60f, -20f);
        }
    }

    static void Umbrella(GameObject g, Vector3 at, Color c)
    {
        Part(g, PrimitiveType.Cylinder, at + new Vector3(0f, 1.1f, 0f), new Vector3(0.05f, 1.1f, 0.05f), Mat("Umbrella_Pole", new Color(0.95f, 0.95f, 0.93f)));
        Part(g, PrimitiveType.Sphere, at + new Vector3(0f, 2.1f, 0f), new Vector3(1.8f, 0.45f, 1.8f), MatS("Umbrella_" + ColorUtility.ToHtmlStringRGB(c), c, 0.4f));
        Part(g, PrimitiveType.Cube, at + new Vector3(0.6f, 0.15f, 0.2f), new Vector3(1.2f, 0.06f, 0.6f), Mat("Beach_Towel", new Color(0.4f, 0.7f, 0.9f)));
    }

    static void Tent(GameObject g, Vector3 at, Color c)
    {
        var t = Part(g, PrimitiveType.Cube, at + new Vector3(0f, 0.8f, 0f), new Vector3(1.6f, 1.6f, 1.6f), MatS("Tent_" + ColorUtility.ToHtmlStringRGB(c), c, 0.3f));
        t.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        t.transform.localScale = new Vector3(1.4f, 1.4f, 2.2f);
        Part(g, PrimitiveType.Cube, at + new Vector3(0f, 0.6f, -1.12f), new Vector3(0.5f, 0.9f, 0.02f), Mat("Tent_Door", new Color(0.2f, 0.15f, 0.12f)));
    }

    // الغرض: تُرسَم صورة أرضية معدن مخططة.
    static Texture2D PlateTex()
    {
        int n = 64; var tex = new Texture2D(n, n); tex.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int cx = x % 16, cy = y % 16; bool even = ((x / 16) + (y / 16)) % 2 == 0;
                float d = even ? Mathf.Abs((cx - cy)) : Mathf.Abs(cx + cy - 15);
                float v = 0.66f + (d < 1.6f && cx > 3 && cx < 12 ? 0.12f : 0f);
                tex.SetPixel(x, y, new Color(v, v * 1.01f, v * 1.03f));
            }
        tex.Apply(); return tex;
    }

    // الغرض: يُبنى السور.
    static void PicketFence(GameObject root, Vector3 a, Vector3 b)
    {
        var f = new GameObject("Fence");
        f.transform.SetParent(root.transform);
        var wood = MatS("Fence_Teak", Teak, 0.3f);
        var post = Mat("Fence_Post", Charcoal);
        float len = Vector3.Distance(a, b);
        var rot = Quaternion.LookRotation(b - a);
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.5f));
        for (int i = 0; i <= posts; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)posts);
            Part(f, PrimitiveType.Cube, p + new Vector3(0f, 0.55f, 0f), new Vector3(0.08f, 1.1f, 0.08f), post).transform.rotation = rot;
        }
        for (int k = 0; k < 7; k++)
        {
            var board = Part(f, PrimitiveType.Cube, (a + b) / 2f + new Vector3(0f, 0.12f + k * 0.145f, 0f), new Vector3(0.03f, 0.11f, len), wood);
            board.transform.rotation = rot;
        }
    }

    // الغرض: يُبنى أصيص النبتة.
    static void McmPlanter(Transform parent, Vector3 bottom, int seed)
    {
        var g = new GameObject("Mcm_Planter");
        g.transform.SetParent(parent, true);
        g.transform.position = bottom;
        var legs = Mat("Planter_Legs", Charcoal);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 120f * Mathf.Deg2Rad;
            var l = Part(g, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 0.12f, 0.15f, Mathf.Sin(a) * 0.12f), new Vector3(0.02f, 0.15f, 0.02f), legs);
            l.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * 12f, 0f, -Mathf.Cos(a) * 12f);
        }
        Color pc = seed % 2 == 0 ? Mustard : BurntOrange;
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(0.36f, 0.1f, 0.36f), MatS("Planter_" + (seed % 2), pc, 0.5f));
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0f), new Vector3(0.24f, 0.05f, 0.24f), MatS("Planter_" + (seed % 2), pc, 0.5f));
        CutePlant(g.transform, bottom + new Vector3(0f, 0.46f, 0f), 0.55f, seed + 2);
    }

    // الغرض: يُبنى جدار الطوب المفرّغ.
    static void BreezeBlocks(Transform parent, Vector3 bottom)
    {
        var g = new GameObject("Breeze_Blocks");
        g.transform.SetParent(parent, true);
        g.transform.position = bottom;
        var block = Mat("Breeze_Cream", new Color(0.96f, 0.93f, 0.86f));
        var hole = Mat("Breeze_Shadow", new Color(0.55f, 0.5f, 0.44f));
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 6; y++)
            {
                Vector3 c = new Vector3((x - 1) * 0.36f, 0.2f + y * 0.36f, 0f);
                Part(g, PrimitiveType.Cube, c, new Vector3(0.34f, 0.34f, 0.12f), block);
                var h = Part(g, PrimitiveType.Cylinder, c + new Vector3(0f, 0f, -0.061f), new Vector3(0.22f, 0.005f, 0.22f), hole);
                h.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
    }

    // الغرض: تُبنى الأضواء المعلّقة.
    static void StringLights(GameObject root, Vector3 a, Vector3 b, float sag, int seed)
    {
        var g = new GameObject("String_Lights");
        g.transform.SetParent(root.transform);
        var wire = Mat("Wire", new Color(0.15f, 0.15f, 0.15f));
        Color[] cols = { new Color(1f, 0.85f, 0.55f), new Color(1f, 0.7f, 0.35f), new Color(1f, 0.92f, 0.75f), new Color(1f, 0.78f, 0.45f) };
        int n = Mathf.RoundToInt(Vector3.Distance(a, b) / 0.35f);
        Vector3 prev = a;
        for (int i = 1; i <= n; i++)
        {
            float t = i / (float)n;
            Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t) * 1f;
            p.y -= Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * sag;
            var w = Part(g, PrimitiveType.Cube, (prev + p) / 2f, new Vector3(0.01f, 0.01f, Vector3.Distance(prev, p)), wire);
            w.transform.rotation = Quaternion.LookRotation(p - prev);
            if (i < n) Part(g, PrimitiveType.Sphere, p + Vector3.down * 0.05f, new Vector3(0.07f, 0.09f, 0.07f), MatGlow("Bulb_Warm" + ((i + seed) % cols.Length), cols[(i + seed) % cols.Length], 1.6f));
            prev = p;
        }
    }

    // الغرض: تُبنى البالونات.
    static void Balloons(Transform parent, Vector3 bottom, int seed)
    {
        var g = new GameObject("Balloons");
        g.transform.SetParent(parent, true);
        g.transform.position = bottom;
        Color[] cols = { BurntOrange, McmTeal, Mustard };
        var str = Mat("Balloon_String", new Color(0.9f, 0.9f, 0.9f));
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.12f, 0.1f, 0.12f), Mat("Balloon_Weight", new Color(0.5f, 0.45f, 0.5f)));
        for (int i = 0; i < 3; i++)
        {
            Vector3 top = new Vector3((i - 1) * 0.22f, 1.75f + (i % 2) * 0.22f, (i % 2) * 0.12f);
            var s = Part(g, PrimitiveType.Cylinder, top / 2f, new Vector3(0.008f, top.magnitude / 2f, 0.008f), str);
            s.transform.localRotation = Quaternion.FromToRotation(Vector3.up, top);
            Part(g, PrimitiveType.Sphere, top + Vector3.up * 0.15f, new Vector3(0.28f, 0.34f, 0.28f), MatS("Balloon_Mcm" + ((i + seed) % 3), cols[(i + seed) % 3], 0.85f));
        }
    }

    // الغرض: تُبنى الشجرة.
    static void Tree(Transform parent, Vector3 bottom, int seed)
    {
        var g = new GameObject("Tree");
        g.transform.SetParent(parent, true);
        g.transform.position = bottom;
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.9f, 0f), new Vector3(0.22f, 0.9f, 0.22f), Mat("Bark", new Color(0.45f, 0.32f, 0.22f)));
        var l1 = Mat("Leaf", new Color(0.3f, 0.58f, 0.3f));
        var l2 = Mat("Leaf_Light", new Color(0.46f, 0.72f, 0.36f));
        Part(g, PrimitiveType.Sphere, new Vector3(0f, 2.2f, 0f), new Vector3(1.4f, 1.1f, 1.4f), l1);
        Part(g, PrimitiveType.Sphere, new Vector3(-0.35f, 2.0f, -0.25f), new Vector3(0.9f, 0.8f, 0.9f), l2);
        Part(g, PrimitiveType.Sphere, new Vector3(0.4f, 2.5f, 0.1f), new Vector3(0.8f, 0.7f, 0.8f), l2);
    }

    // الغرض: يُبنى صندوق الثلج.
    static void Cooler(Transform parent, Vector3 bottom)
    {
        var g = new GameObject("Cooler");
        g.transform.SetParent(parent, true);
        g.transform.position = bottom;
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.7f, 0.44f, 0.45f), MatS("Cooler_Teal", McmTeal, 0.5f));
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.47f, 0f), new Vector3(0.74f, 0.07f, 0.49f), Mat("Cooler_Lid", CounterCream));
        Color[] cans = { BurntOrange, Olive, Mustard };
        for (int i = 0; i < 3; i++)
            Part(g, PrimitiveType.Cylinder, new Vector3(-0.2f + i * 0.2f, 0.57f, 0f), new Vector3(0.07f, 0.06f, 0.07f), MatS("Can_Mcm" + i, cans[i], 0.7f));
    }

    // الغرض: تُبنى طاولة الحفلة مع الضيوف.
    static void PicnicTable(Transform parent, Vector3 center)
    {
        var p = new GameObject("PartyTable");
        p.transform.SetParent(parent, true);
        p.transform.position = center;
        var wood = MatS("Picnic_Teak", Teak, 0.35f);
        var cloth = TexMat("Picnic_Cloth_Mustard", "CheckerMustard", CheckerSmallTex(Mustard), new Vector2(3f, 2f));
        Part(p, PrimitiveType.Cube, new Vector3(0f, 0.74f, 0f), new Vector3(1.5f, 0.05f, 0.85f), wood);
        Part(p, PrimitiveType.Cube, new Vector3(0f, 0.77f, 0f), new Vector3(1.3f, 0.01f, 0.88f), cloth);
        for (int a = -1; a <= 1; a += 2)
            Part(p, PrimitiveType.Cube, new Vector3(a * 0.6f, 0.37f, 0f), new Vector3(0.06f, 0.74f, 0.7f), wood);
        Color[] seatCols = { BurntOrange, McmTeal, Mustard, Olive };
        var chrome = MatS("Chair_Legs_Dark", Charcoal, 0.5f);
        int seatN = 0;
        foreach (float cx in new[] { -0.35f, 0.35f })
            for (int s = -1; s <= 1; s += 2)
            {
                var seat = MatS("Chair_Shell" + seatN, seatCols[seatN % 4], 0.6f);
                seatN++;
                var ch = new GameObject(s > 0 && cx < 0f ? "Chair_Mom" : "Chair");
                ch.transform.SetParent(p.transform, false);
                ch.transform.localPosition = new Vector3(cx, 0f, s * 0.68f);
                ch.transform.localRotation = Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f);
                Part(ch, PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.42f, 0.06f, 0.42f), seat);
                Part(ch, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0.2f), new Vector3(0.42f, 0.36f, 0.05f), seat);
                for (int a = -1; a <= 1; a += 2)
                    for (int b = -1; b <= 1; b += 2)
                        Part(ch, PrimitiveType.Cylinder, new Vector3(a * 0.18f, 0.22f, b * 0.18f), new Vector3(0.03f, 0.22f, 0.03f), chrome);
            }
        var plate = Mat("Plate", new Color(0.97f, 0.97f, 0.97f));
        Part(p, PrimitiveType.Cylinder, new Vector3(-0.35f, 0.785f, 0.25f), new Vector3(0.28f, 0.01f, 0.28f), plate);
        Part(p, PrimitiveType.Cylinder, new Vector3(0.35f, 0.785f, -0.25f), new Vector3(0.28f, 0.01f, 0.28f), plate);
        Part(p, PrimitiveType.Cylinder, new Vector3(0.45f, 0.88f, 0.2f), new Vector3(0.14f, 0.11f, 0.14f), MatS("Lemonade", new Color(1f, 0.9f, 0.45f), 0.9f));
        Vase(p.transform, center + new Vector3(0f, 0.78f, 0f));

        var bc = p.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.39f, 0f);
        bc.size = new Vector3(1.5f, 0.78f, 0.9f);
        var chairs = p.AddComponent<BoxCollider>();
        chairs.center = new Vector3(0f, 0.5f, 0.7f);
        chairs.size = new Vector3(1.2f, 1f, 0.5f);
        var sv = p.AddComponent<ServeWindow>();
        sv.hint = "[E] Serve the guests";
        PlaceMom(p.transform, center + new Vector3(-0.35f, 0f, 0.72f));
        PlaceGuest(p.transform, "granny", center + new Vector3(0.35f, 0f, 0.72f), 180f, 1.58f);
        PlaceGuest(p.transform, "aj", center + new Vector3(-0.35f, 0f, -0.72f), 0f, 1.55f);
        PlaceGuest(p.transform, "ch03", center + new Vector3(0.35f, 0f, -0.72f), 0f, 1.7f);
        var front = p.AddComponent<BoxCollider>();
        front.center = new Vector3(0f, 0.5f, -0.7f);
        front.size = new Vector3(1.2f, 1f, 0.5f);
    }

    // الغرض: تُرسَم صورة العشب.
    static Texture2D GrassTex()
    {
        int n = 128;
        var tex = new Texture2D(n, n);
        tex.wrapMode = TextureWrapMode.Repeat;
        var rnd = new System.Random(5);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.12f + (float)rnd.NextDouble() * 0.06f;
                tex.SetPixel(x, y, new Color(Grass.r - 0.05f + v, Grass.g - 0.05f + v, Grass.b - 0.04f + v * 0.5f));
            }
        tex.Apply();
        return tex;
    }

    // الغرض: تُنشأ الطبّاخة.
    static void BuildChef(Vector3 pos)
    {
        var chef = new GameObject("Chef");
        Undo.RegisterCreatedObjectUndo(chef, "Build Chef");
        chef.transform.position = pos;
        chef.tag = "Player";

        var cc = chef.AddComponent<CharacterController>();
        cc.height = 1.6f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.8f, 0f);

        if (!MixamoNina)
        {
            var n_look = new ChibiLook(HexC("F4D6D8"), HexC("D6337F"), HexC("3FC2A0"), 6) { scale = 0.9f, shoes = HexC("C9783F") };
            var n_vis = Chibi(chef.transform, "Visual", pos, 0f, n_look, ChibiAnim.Mode.Idle);
            var n_body = n_vis.transform.Find("Body"); var n_head = n_vis.transform.Find("Body/Head");
            var n_hatM = MatS("Nina_Hat", Color.white, 0.4f);
            var n_apronM = MatS("Nina_Apron", HexC("2F6FE0"), 0.4f);
            var n_bowM = MatS("Nina_Bow", HexC("2F6FE0"), 0.5f);
            Part(n_body.gameObject, PrimitiveType.Cube, new Vector3(0f, 0.1f, 0.135f), new Vector3(0.3f, 0.3f, 0.03f), n_apronM).name = "Apron";
            Part(n_body.gameObject, PrimitiveType.Sphere, new Vector3(0f, 0.27f, 0.15f), new Vector3(0.12f, 0.06f, 0.04f), n_bowM).name = "Bow_Neck";
            Part(n_body.gameObject, PrimitiveType.Sphere, new Vector3(0f, 0.02f, 0.155f), new Vector3(0.1f, 0.06f, 0.03f), n_apronM).name = "Apron_Pocket";
            foreach (int sx in new[] { -1, 1 })
                Part(n_body.gameObject, PrimitiveType.Sphere, new Vector3(sx * 0.07f, 0.0f, -0.15f), new Vector3(0.11f, 0.07f, 0.05f), n_bowM).name = "Bow_Back";
            var n_hat = new GameObject("Hat"); n_hat.transform.SetParent(n_head, false);
            n_hat.transform.localPosition = new Vector3(0.02f, 0.5f, -0.03f);
            n_hat.transform.localRotation = Quaternion.Euler(-6f, 0f, -10f);
            Part(n_hat, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.36f, 0.05f, 0.36f), n_hatM).name = "Hat_Band";
            Part(n_hat, PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0f), new Vector3(0.44f, 0.26f, 0.44f), n_hatM).name = "Hat_Top";
            Part(n_hat, PrimitiveType.Sphere, new Vector3(-0.1f, 0.12f, 0.05f), new Vector3(0.24f, 0.2f, 0.24f), n_hatM).name = "Hat_PuffL";
            Part(n_hat, PrimitiveType.Sphere, new Vector3(0.1f, 0.12f, -0.05f), new Vector3(0.24f, 0.2f, 0.24f), n_hatM).name = "Hat_PuffR";
            var nh = new GameObject("Hand"); nh.transform.SetParent(chef.transform, false);
            nh.transform.localPosition = new Vector3(0f, 0.72f, 0.4f);
            var nctrl = chef.AddComponent<ChefController>();
            nctrl.hand = nh.transform;
            chef.AddComponent<ChefSkin>();
            return;
        }
        var white = Mat("Chef_White", new Color(0.97f, 0.97f, 0.95f));
        var dark = Mat("Chef_Pants", new Color(0.17f, 0.18f, 0.23f));
        var skin = Mat("Chef_Skin", new Color(0.98f, 0.82f, 0.7f));
        var red = Mat("Chef_Apron", new Color(0.89f, 0.34f, 0.18f));
        var hairM = Mat("Chef_Hair", new Color(0.29f, 0.17f, 0.14f));
        var shoe = Mat("Chef_Shoes", new Color(0.25f, 0.18f, 0.2f));
        var eye = Mat("Chef_Eyes", new Color(0.12f, 0.08f, 0.1f));
        var shine = MatGlow("Chef_EyeShine", Color.white, 0.4f);
        var blush = Mat("Chef_Blush", new Color(1f, 0.55f, 0.6f));

        Part(chef, PrimitiveType.Capsule, new Vector3(-0.12f, 0.2f, 0f), new Vector3(0.18f, 0.16f, 0.2f), dark).name = "Pants_L";
        Part(chef, PrimitiveType.Capsule, new Vector3(0.12f, 0.2f, 0f), new Vector3(0.18f, 0.16f, 0.2f), dark).name = "Pants_R";
        Part(chef, PrimitiveType.Sphere, new Vector3(-0.12f, 0.06f, 0.04f), new Vector3(0.2f, 0.12f, 0.26f), shoe).name = "Shoe_L";
        Part(chef, PrimitiveType.Sphere, new Vector3(0.12f, 0.06f, 0.04f), new Vector3(0.2f, 0.12f, 0.26f), shoe).name = "Shoe_R";

        Part(chef, PrimitiveType.Capsule, new Vector3(0f, 0.72f, 0f), new Vector3(0.58f, 0.4f, 0.5f), white).name = "Coat_Body";
        Part(chef, PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.25f), new Vector3(0.38f, 0.36f, 0.04f), red).name = "Apron";
        Part(chef, PrimitiveType.Sphere, new Vector3(0f, 0.86f, 0.255f), new Vector3(0.12f, 0.08f, 0.04f), red).name = "Apron_Pocket";
        Part(chef, PrimitiveType.Sphere, new Vector3(-0.08f, 1.0f, 0.24f), new Vector3(0.14f, 0.1f, 0.06f), red).name = "Bow_L";
        Part(chef, PrimitiveType.Sphere, new Vector3(0.08f, 1.0f, 0.24f), new Vector3(0.14f, 0.1f, 0.06f), red).name = "Bow_R";
        Part(chef, PrimitiveType.Sphere, new Vector3(0f, 1.0f, 0.26f), Vector3.one * 0.06f, red).name = "Bow_Knot";
        Part(chef, PrimitiveType.Capsule, new Vector3(-0.34f, 0.76f, 0.06f), new Vector3(0.15f, 0.2f, 0.15f), white).name = "Coat_ArmL";
        Part(chef, PrimitiveType.Capsule, new Vector3(0.34f, 0.76f, 0.06f), new Vector3(0.15f, 0.2f, 0.15f), white).name = "Coat_ArmR";

        Part(chef, PrimitiveType.Sphere, new Vector3(0f, 1.34f, 0f), new Vector3(0.56f, 0.54f, 0.54f), skin).name = "Head";
        Part(chef, PrimitiveType.Sphere, new Vector3(0f, 1.39f, -0.05f), new Vector3(0.6f, 0.58f, 0.54f), hairM).name = "Hair_Back";
        Part(chef, PrimitiveType.Sphere, new Vector3(0f, 1.54f, 0.07f), new Vector3(0.58f, 0.24f, 0.44f), hairM).name = "Hair_Bangs";
        Part(chef, PrimitiveType.Sphere, new Vector3(-0.33f, 1.2f, -0.04f), new Vector3(0.2f, 0.32f, 0.2f), hairM).name = "Hair_TailL";
        Part(chef, PrimitiveType.Sphere, new Vector3(0.33f, 1.2f, -0.04f), new Vector3(0.2f, 0.32f, 0.2f), hairM).name = "Hair_TailR";
        Part(chef, PrimitiveType.Sphere, new Vector3(-0.3f, 1.37f, -0.04f), Vector3.one * 0.09f, red).name = "Bow_TieL";
        Part(chef, PrimitiveType.Sphere, new Vector3(0.3f, 1.37f, -0.04f), Vector3.one * 0.09f, red).name = "Bow_TieR";

        Part(chef, PrimitiveType.Sphere, new Vector3(-0.1f, 1.33f, 0.245f), new Vector3(0.085f, 0.12f, 0.05f), eye).name = "Eye_L";
        Part(chef, PrimitiveType.Sphere, new Vector3(0.1f, 1.33f, 0.245f), new Vector3(0.085f, 0.12f, 0.05f), eye).name = "Eye_R";
        Part(chef, PrimitiveType.Sphere, new Vector3(-0.085f, 1.36f, 0.27f), Vector3.one * 0.035f, shine).name = "Eye_ShineL";
        Part(chef, PrimitiveType.Sphere, new Vector3(0.115f, 1.36f, 0.27f), Vector3.one * 0.035f, shine).name = "Eye_ShineR";
        Part(chef, PrimitiveType.Sphere, new Vector3(-0.17f, 1.26f, 0.21f), new Vector3(0.1f, 0.05f, 0.04f), blush).name = "Blush_L";
        Part(chef, PrimitiveType.Sphere, new Vector3(0.17f, 1.26f, 0.21f), new Vector3(0.1f, 0.05f, 0.04f), blush).name = "Blush_R";
        Part(chef, PrimitiveType.Sphere, new Vector3(0f, 1.24f, 0.26f), new Vector3(0.06f, 0.025f, 0.03f), eye).name = "Mouth";

        var hat = new GameObject("Hat");
        hat.transform.SetParent(chef.transform, false);
        hat.transform.localPosition = new Vector3(0.04f, 1.62f, -0.02f);
        hat.transform.localRotation = Quaternion.Euler(-6f, 0f, -12f);
        Part(hat, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.34f, 0.06f, 0.34f), white).name = "Hat_Band";
        Part(hat, PrimitiveType.Sphere, new Vector3(0f, 0.13f, 0f), new Vector3(0.42f, 0.26f, 0.42f), white).name = "Hat_Top";
        Part(hat, PrimitiveType.Sphere, new Vector3(-0.1f, 0.12f, 0.05f), new Vector3(0.24f, 0.2f, 0.24f), white).name = "Hat_PuffL";
        Part(hat, PrimitiveType.Sphere, new Vector3(0.1f, 0.12f, -0.05f), new Vector3(0.24f, 0.2f, 0.24f), white).name = "Hat_PuffR";

        var hand = new GameObject("Hand");
        hand.transform.SetParent(chef.transform, false);
        hand.transform.localPosition = new Vector3(0f, 0.95f, 0.55f);

        var ctrl = chef.AddComponent<ChefController>();
        ctrl.hand = hand.transform;
        chef.AddComponent<ChefSkin>();
    }

    // الغرض: تُجهَّز الكاميرا.
    static void SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var g = new GameObject("Main Camera");
            Undo.RegisterCreatedObjectUndo(g, "Camera");
            g.tag = "MainCamera";
            cam = g.AddComponent<Camera>();
            g.AddComponent<AudioListener>();
        }
        Undo.RecordObject(cam.transform, "Camera");
        Undo.RecordObject(cam, "Camera");
        cam.transform.position = restaurant ? new Vector3(2.3f, 8.7f, -7.0f) : new Vector3(0f, 8.2f, -6.6f);
        cam.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
        cam.fieldOfView = restaurant ? 47f : 44f;
        if (sky) { cam.transform.position = new Vector3(0f, 8.6f, -7.6f); cam.fieldOfView = 46f + skyWidthExtra; }
        var follow = cam.GetComponent<KitchenCamera>();
        if (follow == null) follow = Undo.AddComponent<KitchenCamera>(cam.gameObject);
        var chefGo = GameObject.Find("Chef");
        if (chefGo != null) follow.target = chefGo.transform;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = outdoor ? new Color(0.98f, 0.8f, 0.62f) : new Color(0.16f, 0.12f, 0.1f);
        if (sky) cam.backgroundColor = new Color(0.55f, 0.78f, 0.98f);

        var data = cam.GetUniversalAdditionalCameraData();
        if (data != null)
        {
            Undo.RecordObject(data, "Camera");
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        }
    }

    // الغرض: تُجهَّز الإضاءة.
    static void SetupLights(GameObject root, int C, int R)
    {
        Light sun = null;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun == null)
        {
            var g = new GameObject("Directional Light");
            Undo.RegisterCreatedObjectUndo(g, "Light");
            sun = g.AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        Undo.RecordObject(sun, "Light");
        Undo.RecordObject(sun.transform, "Light");
        sun.color = new Color(1f, 0.9f, 0.78f);
        sun.intensity = 1.45f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.45f;
        sun.transform.rotation = Quaternion.Euler(32f, 155f, 0f);
        if (Modern)
        {
            sun.color = new Color(1f, 0.85f, 0.66f);
            sun.intensity = 1.35f;
            sun.shadowStrength = 0.6f;
            sun.transform.rotation = Quaternion.Euler(26f, 158f, 0f);
        }
        if (restaurant)
        {
            sun.color = new Color(1f, 0.94f, 0.86f);
            sun.intensity = 1.3f;
            sun.shadowStrength = 0.55f;
            sun.transform.rotation = Quaternion.Euler(40f, 160f, 0f);
        }
        if (outdoor)
        {
            sun.intensity = 1.6f;
            sun.color = new Color(1f, 0.86f, 0.66f);
            sun.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.86f, 0.88f, 0.92f);
        RenderSettings.ambientEquatorColor = new Color(0.74f, 0.7f, 0.64f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.32f, 0.24f);
        if (Modern)
        {
            RenderSettings.ambientSkyColor = new Color(0.9f, 0.84f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.78f, 0.66f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.44f, 0.31f, 0.21f);
        }

        foreach (float x in new[] { -C / 4f, C / 4f })
        {
            var lamp = new GameObject("Lamp");
            lamp.transform.SetParent(root.transform);
            lamp.transform.position = new Vector3(x, 0f, 0.3f);
            var pl = new GameObject("Lamp_Light").AddComponent<Light>();
            pl.transform.SetParent(lamp.transform, false);
            pl.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            pl.type = LightType.Point;
            pl.color = new Color(1f, 0.8f, 0.58f);
            pl.range = 6f;
            pl.intensity = 1.1f;
        }
    }

    // الغرض: تُجهَّز تأثيرات الصورة.
    static void SetupPost(GameObject root)
    {
        EnsureFolders();
        string path = Root + (Modern ? "/KitchenPostHome.asset" : "/KitchenPost.asset");
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }

        var bloom = Get<Bloom>(profile);
        bloom.intensity.Override(0.22f);
        bloom.threshold.Override(1.1f);
        bloom.scatter.Override(0.6f);

        var tone = Get<Tonemapping>(profile);
        tone.mode.Override(TonemappingMode.ACES);

        var color = Get<ColorAdjustments>(profile);
        color.postExposure.Override(0.3f);
        color.contrast.Override(10f);
        color.saturation.Override(4f);
        color.colorFilter.Override(new Color(1f, 0.98f, 0.95f));

        var wb = Get<WhiteBalance>(profile);
        wb.temperature.Override(Modern ? 9f : 6f);
        if (Modern) { color.colorFilter.Override(new Color(1f, 0.97f, 0.93f)); color.postExposure.Override(0.15f); }

        var vig = Get<Vignette>(profile);
        vig.intensity.Override(0.22f);
        vig.smoothness.Override(0.5f);

        EditorUtility.SetDirty(profile);

        var go = new GameObject("Kitchen Volume");
        go.transform.SetParent(root.transform);
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.sharedProfile = profile;
    }

    static T Get<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T comp;
        if (profile.TryGet(out comp)) return comp;
        comp = profile.Add<T>(true);
        comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(comp, profile);
        return comp;
    }

    // الغرض: يُوضَع الموديل بحجم ومكان محددين.
    static GameObject Fit(GameObject model, Transform parent, Vector3 bottomLocal, Vector3 size, bool stretch, float yRot)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(model);
        DisableExtraCameras(g);
        if (g == null) g = Object.Instantiate(model);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = Vector3.zero;
        g.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
        foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        Bounds b;
        if (!GetBounds(g, out b)) return g;
        Vector3 s = b.size;
        if (stretch)
        {
            bool side = Mathf.Abs(Mathf.DeltaAngle(yRot, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(yRot, 270f)) < 1f;
            float fx = size.x / Mathf.Max(0.001f, s.x);
            float fy = size.y / Mathf.Max(0.001f, s.y);
            float fz = size.z / Mathf.Max(0.001f, s.z);
            Vector3 ls = g.transform.localScale;
            g.transform.localScale = side ? new Vector3(ls.x * fz, ls.y * fy, ls.z * fx) : new Vector3(ls.x * fx, ls.y * fy, ls.z * fz);
        }
        else
        {
            float f = Mathf.Min(size.x / Mathf.Max(0.001f, s.x), Mathf.Min(size.y / Mathf.Max(0.001f, s.y), size.z / Mathf.Max(0.001f, s.z)));
            g.transform.localScale *= f;
        }
        GetBounds(g, out b);
        Vector3 target = parent.TransformPoint(bottomLocal);
        g.transform.position += target - new Vector3(b.center.x, b.min.y, b.center.z);
        return g;
    }

    // الغرض: يُحسَب حجم الكائن.
    static bool GetBounds(GameObject g, out Bounds b)
    {
        b = new Bounds(g.transform.position, Vector3.zero);
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return false;
        b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return true;
    }

    // الغرض: يُنشأ جزء بسيط بمادة.
    static GameObject Part(GameObject parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = type.ToString();
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent.transform, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    // الغرض: تُطفأ الكاميرات المخفية في ملفات الشخصيات.
    static void DisableExtraCameras(GameObject g)
    {
        if (g == null) return;
        foreach (var c in g.GetComponentsInChildren<Camera>(true)) c.enabled = false;
        foreach (var l in g.GetComponentsInChildren<AudioListener>(true)) l.enabled = false;
    }

    // الغرض: يُنشأ مكعب كبير.
    static GameObject Block(GameObject root, string name, Vector3 pos, Vector3 size, Material m, bool keepCollider)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(root.transform);
        g.transform.position = pos;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    // الغرض: يُرجَع لون المكوّن.
    static Material ItemMat(Ingredient ing)
    {
        switch (ing)
        {
            case Ingredient.Lettuce: return Mat("Item_Lettuce", new Color(0.44f, 0.75f, 0.23f));
            case Ingredient.Tomato: return Mat("Item_Tomato", new Color(0.9f, 0.22f, 0.21f));
            case Ingredient.Meat: return Mat("Item_Meat", new Color(0.61f, 0.29f, 0.23f));
            case Ingredient.Bun: return Mat("Item_Bun", new Color(0.88f, 0.64f, 0.35f));
            case Ingredient.Potato: return Mat("Item_Potato", new Color(0.85f, 0.7f, 0.37f));
            case Ingredient.Coffee: return Mat("Item_Coffee", new Color(0.95f, 0.93f, 0.9f));
            case Ingredient.Matcha: return Mat("Item_Matcha", new Color(0.6f, 0.78f, 0.45f));
            case Ingredient.Milk: return Mat("Item_Milk", new Color(0.95f, 0.97f, 1f));
            case Ingredient.Cereal: return Mat("Item_Cereal", new Color(0.95f, 0.7f, 0.25f));
            case Ingredient.Flour: return Mat("Item_Flour", new Color(0.96f, 0.94f, 0.88f));
            case Ingredient.Egg: return Mat("Item_Egg", new Color(0.98f, 0.92f, 0.8f));
            case Ingredient.Batter: return Mat("Item_Batter", new Color(0.98f, 0.86f, 0.58f));
            case Ingredient.Strawberry: return Mat("Item_Strawberry", new Color(0.9f, 0.18f, 0.28f));
            default: return Mat("Item_Cheese", new Color(1f, 0.84f, 0.31f));
        }
    }

    // الغرض: تُنشأ مجلدات المشروع.
    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets", "KitchenRush");
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder(Root, "Materials");
    }

    // الغرض: تُنشأ مادة بلون.
    static Material Mat(string name, Color col)
    {
        EnsureFolders();
        string path = MatFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // الغرض: تُنشأ مادة بلون ولمعة.
    static Material MatS(string name, Color col, float smooth)
    {
        var m = Mat(name, col);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    // الغرض: تُنشأ مادة متوهجة.
    static Material MatGlow(string name, Color col, float strength)
    {
        var m = Mat(name, col);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", col * strength);
        EditorUtility.SetDirty(m);
        return m;
    }

    // الغرض: تُنشأ مادة بصورة.
    static Material TexMat(string name, string texName, Texture2D fresh, Vector2 tiling)
    {
        var m = Mat(name, Color.white);
        string texPath = MatFolder + "/" + texName + ".asset";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null) { AssetDatabase.CreateAsset(fresh, texPath); tex = fresh; }
        else Object.DestroyImmediate(fresh);
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
        if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", tiling); }
        EditorUtility.SetDirty(m);
        return m;
    }

    // الغرض: تُلوَّن المادة.
    static void TintMat(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        EditorUtility.SetDirty(m);
    }

    // الغرض: يُضبَط تكرار الصورة.
    static void SetTiling(GameObject g, Vector2 tiling)
    {
        var r = g.GetComponent<Renderer>();
        var baseMat = r.sharedMaterial;
        string path = MatFolder + "/" + baseMat.name + "_" + g.name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(baseMat); AssetDatabase.CreateAsset(m, path); }
        else m.CopyPropertiesFromMaterial(baseMat);
        if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", tiling);
        if (m.HasProperty("_MainTex")) m.SetTextureScale("_MainTex", tiling);
        EditorUtility.SetDirty(m);
        r.sharedMaterial = m;
    }

    // الغرض: تُرسَم صورة خشب فاتح.
    static Texture2D LightWoodTex()
    {
        int w = 256, h = 256, plank = 64;
        var tex = new Texture2D(w, h);
        tex.wrapMode = TextureWrapMode.Repeat;
        var rnd = new System.Random(9);
        Color baseC = new Color(0.9f, 0.8f, 0.66f);
        for (int row = 0; row < h / plank; row++)
        {
            float tint = (float)rnd.NextDouble() * 0.04f - 0.02f;
            for (int y = row * plank; y < (row + 1) * plank; y++)
                for (int x = 0; x < w; x++)
                {
                    float grain = Mathf.Sin(x * 0.05f + y * 0.35f + row * 2f) * 0.012f + Mathf.Sin(x * 0.17f + row) * 0.006f;
                    Color c = new Color(baseC.r + tint + grain, baseC.g + tint * 0.9f + grain, baseC.b + tint * 0.8f + grain);
                    if (y % plank < 1) c *= 0.96f;
                    tex.SetPixel(x, y, c);
                }
        }
        tex.Apply();
        return tex;
    }

    // الغرض: تُجهَّز تأثيرات صورة القائمة.
    static void SoftMenuPost(GameObject root)
    {
        string path = Root + "/MenuPost.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, path); }
        var color = Get<ColorAdjustments>(profile);
        color.saturation.Override(-18f);
        color.postExposure.Override(0.25f);
        color.contrast.Override(-5f);
        color.colorFilter.Override(new Color(1f, 0.99f, 0.97f));
        var wb = Get<WhiteBalance>(profile);
        wb.temperature.Override(4f);
        EditorUtility.SetDirty(profile);
        var go = new GameObject("Menu Volume");
        go.transform.SetParent(root.transform);
        var vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 20f;
        vol.sharedProfile = profile;
    }

    // الغرض: تُرسَم صورة الأرضية الخشبية.
    static Texture2D WoodTex()
    {
        int w = 256, h = 256, plank = 32;
        var tex = new Texture2D(w, h);
        tex.wrapMode = TextureWrapMode.Repeat;
        var rnd = new System.Random(7);
        Color baseC = new Color(0.66f, 0.47f, 0.31f);
        for (int row = 0; row < h / plank; row++)
        {
            float tint = (float)rnd.NextDouble() * 0.12f - 0.06f;
            int seam = rnd.Next(w);
            for (int y = row * plank; y < (row + 1) * plank; y++)
                for (int x = 0; x < w; x++)
                {
                    float grain = Mathf.Sin(x * 0.09f + y * 0.6f + row) * 0.025f + Mathf.Sin(x * 0.31f) * 0.012f;
                    Color c = new Color(baseC.r + tint + grain, baseC.g + tint * 0.8f + grain, baseC.b + tint * 0.6f + grain);
                    if (y % plank < 1 || Mathf.Abs(x - seam) < 1) c *= 0.7f;
                    tex.SetPixel(x, y, c);
                }
        }
        tex.Apply();
        return tex;
    }

    // الغرض: تُضاف للجزيرة (الصف اللي بالنص) حافة خشب بارزة وكراسي بار من قدام.
    static void IslandExtras(GameObject root, List<string[]> rows, int R, int C)
    {
        int ir = -1, c0 = C, c1 = -1;
        for (int r = 1; r < R - 1 && ir < 0; r++)
            for (int c = 0; c < C; c++)
                if (rows[r][c] != ".." && rows[r][c] != "CF") { ir = r; c0 = Mathf.Min(c0, c); c1 = Mathf.Max(c1, c); }
        if (ir < 0) return;
        float z = (R - 1) / 2f - ir;
        float x0 = c0 - (C - 1) / 2f - 0.5f, x1 = c1 - (C - 1) / 2f + 0.5f;
        var g = new GameObject("Island_Extras");
        g.transform.SetParent(root.transform);
        var oak = OakTopMat();
        var seat = MatS("Stool_Seat", new Color(0.93f, 0.9f, 0.85f), 0.3f);
        var gold = MatS("Stool_Gold", new Color(0.82f, 0.66f, 0.34f), 0.85f);
        // الكراسي العالية انشالت لأنها تسد الطريق بين الجزيرة وركن الخَبز
        int n = 0;
        for (int i = 0; i < n; i++)
        {
            float x = x0 + (i + 0.5f) * (x1 - x0) / n;
            var st = new GameObject("Bar_Stool");
            st.transform.SetParent(g.transform);
            st.transform.position = new Vector3(x, 0f, z - 0.82f);
            Part(st, PrimitiveType.Cylinder, new Vector3(0f, 0.66f, 0f), new Vector3(0.36f, 0.05f, 0.36f), seat);
            Part(st, PrimitiveType.Cylinder, new Vector3(0f, 0.33f, 0f), new Vector3(0.04f, 0.33f, 0.04f), gold);
            Part(st, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.28f, 0.008f, 0.28f), gold);
            Part(st, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(0.26f, 0.01f, 0.26f), gold);
            var bc = st.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.35f, 0f); bc.size = new Vector3(0.38f, 0.7f, 0.38f);
        }
    }

    // الغرض: تُصنَع مادة سطح خشب البلوط.
    static Material OakTopMat()
    {
        var m = TexMat("Counter_Oak2", "OakTop2", OakTopTex(), Vector2.one);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.45f);
        return m;
    }

    // الغرض: تُرسَم صورة خشب بلوط دافي للسطح.
    static Texture2D OakTopTex()
    {
        int n = 128;
        var tex = new Texture2D(n, n);
        tex.wrapMode = TextureWrapMode.Repeat;
        Color baseC = new Color(0.8f, 0.66f, 0.5f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float grain = Mathf.Sin(v * 70f + Mathf.PerlinNoise(u * 3f, v * 2f) * 6f) * 0.03f + (Mathf.PerlinNoise(u * 20f, v * 2f) - 0.5f) * 0.06f;
                tex.SetPixel(x, y, new Color(baseC.r + grain, baseC.g + grain * 0.8f, baseC.b + grain * 0.6f));
            }
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم صورة بلاط أبيض طولي (Subway).
    static Texture2D SubwayTex()
    {
        int w = 128, h = 64;
        var tex = new Texture2D(w, h);
        tex.wrapMode = TextureWrapMode.Repeat;
        Color grout = new Color(0.84f, 0.83f, 0.81f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int row = y / 32;
                int xx = (x + (row % 2 == 1 ? 32 : 0)) % 64;
                int yy = y % 32;
                bool g = xx < 2 || yy < 2;
                float edge = Mathf.Min(Mathf.Min(xx, 63 - xx), Mathf.Min(yy, 31 - yy));
                float shade = 0.97f - (edge < 5 ? (5 - edge) * 0.006f : 0f);
                tex.SetPixel(x, y, g ? grout : new Color(shade, shade * 0.995f, shade * 0.985f));
            }
        tex.Apply();
        return tex;
    }

    // الغرض: يُبنى شباك كبير بإطار أسود يطل على حديقة وقت الغروب.
    static void BigWindow(GameObject root, Vector3 wallPoint)
    {
        var win = new GameObject("Window_Big");
        win.transform.SetParent(root.transform);
        win.transform.position = wallPoint + new Vector3(0f, 0f, -0.02f);
        var frame = MatS("Window_Frame_Black", new Color(0.09f, 0.09f, 0.1f), 0.5f);
        var sky = MatGlow("Window_Sunset", new Color(0.98f, 0.8f, 0.58f), 0.75f);
        var trees = MatGlow("Window_Trees", new Color(0.42f, 0.5f, 0.26f), 0.5f);
        float w = 1.9f, h = 1.25f;
        Part(win, PrimitiveType.Cube, new Vector3(0f, h / 2f, 0f), new Vector3(w, h, 0.03f), sky).name = "Glass";
        // تلال وأشجار ورا الزجاج
        for (int i = 0; i < 7; i++)
        {
            float x = -w / 2f + 0.18f + i * (w - 0.36f) / 6f;
            float s = 0.28f + ((i * 37) % 5) * 0.05f;
            var t = Part(win, PrimitiveType.Sphere, new Vector3(x, 0.22f + s * 0.3f, -0.022f), new Vector3(s * 1.3f, s, 0.01f), trees);
            t.name = "Tree";
        }
        Part(win, PrimitiveType.Cube, new Vector3(0f, 0.09f, -0.026f), new Vector3(w, 0.18f, 0.01f), MatGlow("Window_Grass", new Color(0.55f, 0.58f, 0.3f), 0.5f));
        Part(win, PrimitiveType.Cube, new Vector3(0f, h + 0.03f, -0.02f), new Vector3(w + 0.12f, 0.06f, 0.06f), frame);
        Part(win, PrimitiveType.Cube, new Vector3(0f, -0.03f, -0.02f), new Vector3(w + 0.12f, 0.06f, 0.06f), frame);
        Part(win, PrimitiveType.Cube, new Vector3(-w / 2f - 0.03f, h / 2f, -0.02f), new Vector3(0.06f, h + 0.12f, 0.06f), frame);
        Part(win, PrimitiveType.Cube, new Vector3(w / 2f + 0.03f, h / 2f, -0.02f), new Vector3(0.06f, h + 0.12f, 0.06f), frame);
        Part(win, PrimitiveType.Cube, new Vector3(0f, h / 2f, -0.02f), new Vector3(0.04f, h, 0.04f), frame);
    }

    // الغرض: تُعلَّق لمبتين سوداء فوق الطاولة اللي ورا.
    static void Pendants(GameObject root, float z)
    {
        var black = MatS("Pendant_Black", new Color(0.08f, 0.08f, 0.09f), 0.55f);
        var glow = MatGlow("Pendant_Bulb", new Color(1f, 0.82f, 0.55f), 2f);
        foreach (float x in new[] { -1.55f, 1.55f })
        {
            var p = new GameObject("Pendant");
            p.transform.SetParent(root.transform);
            p.transform.position = new Vector3(x, 0f, z);
            Part(p, PrimitiveType.Cylinder, new Vector3(0f, 2.45f, 0f), new Vector3(0.012f, 0.3f, 0.012f), black);
            Part(p, PrimitiveType.Cylinder, new Vector3(0f, 2.12f, 0f), new Vector3(0.09f, 0.05f, 0.09f), black);
            Part(p, PrimitiveType.Sphere, new Vector3(0f, 2.0f, 0f), new Vector3(0.36f, 0.22f, 0.36f), black);
            Part(p, PrimitiveType.Sphere, new Vector3(0f, 1.93f, 0f), new Vector3(0.12f, 0.08f, 0.12f), glow);
        }
    }

    // الغرض: تُصنَع مادة الرخام الأبيض.
    static Material MarbleMat()
    {
        var m = TexMat("Counter_Marble", "MarbleWhite", MarbleTex(), Vector2.one);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.72f);
        return m;
    }

    // الغرض: تُرسَم صورة رخام أبيض بعروق رمادية خفيفة.
    static Texture2D MarbleTex()
    {
        int n = 256;
        var tex = new Texture2D(n, n);
        tex.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float t = u * 6f + v * 3f + Mathf.PerlinNoise(u * 4f, v * 4f) * 4f + Mathf.PerlinNoise(u * 13f + 5f, v * 13f) * 1.2f;
                float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(t * Mathf.PI)), 18f);
                float t2 = u * 2f - v * 5f + Mathf.PerlinNoise(u * 6f + 9f, v * 6f) * 3f;
                float vein2 = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(t2 * Mathf.PI)), 30f) * 0.6f;
                float cloud = Mathf.PerlinNoise(u * 3f + 2f, v * 3f + 7f) * 0.04f;
                float g = 0.97f - cloud - (vein + vein2) * 0.28f;
                tex.SetPixel(x, y, new Color(g, g, g + 0.008f));
            }
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم صورة بلاط أبيض سداسي.
    static Texture2D HexTex()
    {
        int w = 208, h = 180;
        var tex = new Texture2D(w, h);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        float r = 60f, hx = r * Mathf.Sqrt(3f);
        Color grout = new Color(0.78f, 0.79f, 0.8f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float best = 1e9f, second = 1e9f;
                int bi = 0;
                for (int row = -1; row <= 3; row++)
                    for (int col = -1; col <= 2; col++)
                    {
                        float cx = col * hx + (row % 2 != 0 ? hx / 2f : 0f), cy = row * r * 1.5f;
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        if (d < best) { second = best; best = d; bi = row * 7 + col; }
                        else if (d < second) second = d;
                    }
                bool g = second - best < 3.2f;
                float shade = 0.97f - ((bi * 37) & 7) * 0.006f + (y % 9) * 0.001f;
                tex.SetPixel(x, y, g ? grout : new Color(shade, shade, shade + 0.005f));
            }
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم سجادة كحلي بخطوط بيضاء وذهبي.
    static Texture2D NavyRugTex()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color navy = new Color(0.17f, 0.23f, 0.38f), cream = new Color(0.95f, 0.93f, 0.88f), gold = new Color(0.85f, 0.68f, 0.32f);
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 64; y++)
            {
                bool edge = x < 3 || x > 60 || y < 3 || y > 60;
                bool inner = (x == 6 || x == 57 || y == 6 || y == 57) && x >= 6 && x <= 57 && y >= 6 && y <= 57;
                bool stripe = (y / 6) % 3 == 1 && x > 8 && x < 55;
                tex.SetPixel(x, y, edge ? cream : inner ? gold : stripe ? Color.Lerp(navy, cream, 0.25f) : navy);
            }
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم صورة البلاط الملوّن.
    static Texture2D PatchworkTex()
    {
        int cell = 32, cols = 8, rows = 4;
        var tex = new Texture2D(cell * cols, cell * rows);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        var rnd = new System.Random(3);
        Color grout = new Color(0.93f, 0.9f, 0.84f);
        for (int ty = 0; ty < rows; ty++)
            for (int tx = 0; tx < cols; tx++)
            {
                Color c = Color.Lerp(Pastels[rnd.Next(Pastels.Length)], Color.white, 0.12f + (float)rnd.NextDouble() * 0.1f);
                for (int y = 0; y < cell; y++)
                    for (int x = 0; x < cell; x++)
                    {
                        bool g = x < 2 || y < 2;
                        float shade = 1f - ((x + y) % 7) * 0.006f;
                        tex.SetPixel(tx * cell + x, ty * cell + y, g ? grout : c * shade);
                    }
            }
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم صورة مربعات صغيرة.
    static Texture2D CheckerSmallTex(Color c)
    {
        var tex = new Texture2D(8, 8);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                tex.SetPixel(x, y, ((x / 2 + y / 2) % 2 == 0) ? c : new Color(0.98f, 0.96f, 0.92f));
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم صورة الورد.
    static Texture2D FloralTex(int v)
    {
        int n = 64;
        var tex = new Texture2D(n, n);
        tex.wrapMode = TextureWrapMode.Repeat;
        Color bg = v == 0 ? new Color(0.99f, 0.96f, 0.86f) : new Color(0.98f, 0.92f, 0.9f);
        Color[] fl = { new Color(0.95f, 0.5f, 0.3f), new Color(0.55f, 0.72f, 0.4f), new Color(0.98f, 0.78f, 0.3f), new Color(0.9f, 0.45f, 0.55f) };
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) tex.SetPixel(x, y, bg);
        var rnd = new System.Random(11 + v);
        for (int k = 0; k < 9; k++)
        {
            int cx = rnd.Next(n), cy = rnd.Next(n), r = 4 + rnd.Next(4);
            Color c = fl[rnd.Next(fl.Length)];
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r) tex.SetPixel((cx + x + n) % n, (cy + y + n) % n, c);
        }
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم صورة المربعات.
    static Texture2D CheckerTex()
    {
        var tex = new Texture2D(2, 2);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;
        Color a = new Color(0.93f, 0.89f, 0.82f), b = new Color(0.8f, 0.72f, 0.62f);
        tex.SetPixels(new[] { a, b, b, a });
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم صورة الجدار.
    static Texture2D WallTex()
    {
        int w = 64, h = 32;
        var tex = new Texture2D(w, h);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        Color tile = new Color(0.96f, 0.95f, 0.92f), grout = new Color(0.78f, 0.75f, 0.7f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int xx = (y < h / 2) ? x : (x + w / 2) % w;
                bool line = y % (h / 2) < 2 || xx < 2;
                tex.SetPixel(x, y, line ? grout : tile);
            }
        tex.Apply();
        return tex;
    }

    // ===== المطعم (الفصل الثالث) =====

    // الغرض: يُبنى المطعم: مطبخ احترافي ستيل، وعلى اليمين صالة فيها طاولات وزباين جالسين، وزينة تتغير حسب المرحلة.
    static readonly Color[] SkyPastels =
    {
        new Color(1f, 0.86f, 0.92f), new Color(0.9f, 0.86f, 1f), new Color(0.84f, 0.97f, 0.92f),
        new Color(1f, 0.91f, 0.82f), new Color(0.85f, 0.93f, 1f),
    };

    // الغرض: مراحل الغيوم: كل الكبوت والأجسام اللي تحت سطح الطاولة تختفي، ومكانها غيمة ملونة منفوخة.
    static void SkyRestyle(GameObject root)
    {
        foreach (Transform tile in root.transform)
        {
            var bc = tile.GetComponent<BoxCollider>();
            if (bc == null || Mathf.Abs(bc.center.y - CounterH / 2f) > 0.01f) continue;
            bool fridge = tile.name.StartsWith("Fridge");
            if (fridge)
            {
                // الثلاجة شكلها صندوق غريب فوق الغيم: نخليها سلة حليب على غيمة زرقا فاتحة
                foreach (var r in tile.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                CloudPedestal(tile.gameObject, new Color(0.74f, 0.88f, 1f), 7, false, true);
                SkyBasket(tile.gameObject, new Color(0.95f, 0.97f, 1f), 1);
                var milk = MatS("Sky_MilkBottle", new Color(0.97f, 0.98f, 1f), 0.4f);
                var cap = MatS("Sky_MilkCap", new Color(0.4f, 0.65f, 1f), 0.4f);
                for (int i = 0; i < 3; i++)
                {
                    var bp = new Vector3(-0.18f + i * 0.18f, CounterH + 0.28f, (i % 2) * 0.08f);
                    Part(tile.gameObject, PrimitiveType.Cylinder, bp, new Vector3(0.13f, 0.14f, 0.13f), milk);
                    Part(tile.gameObject, PrimitiveType.Cylinder, bp + Vector3.up * 0.16f, new Vector3(0.08f, 0.03f, 0.08f), cap);
                }
                continue;
            }
            bool tall = tile.name == "Trash";
            if (!tall)
                foreach (var r in tile.GetComponentsInChildren<Renderer>(true))
                    if (r.bounds.max.y < CounterH + 0.012f) r.enabled = false;
            int seed = Mathf.Abs(Mathf.RoundToInt(tile.position.x * 7f + tile.position.z * 13f));
            // الطاولات العادية والسلال: غيمة بيضا. أماكن الطبخ: غيمة بلون قوي عشان تنعرف من بعيد
            Color tint; bool station = true;
            string n = tile.name;
            if (n == "ServeWindow") tint = new Color(1f, 0.82f, 0.25f);
            else if (n == "Grill") tint = new Color(1f, 0.5f, 0.32f);
            else if (n == "Fryer") tint = new Color(1f, 0.74f, 0.2f);
            else if (n == "ChopBoard") tint = new Color(0.45f, 0.82f, 0.45f);
            else if (n == "BrewMachine" || n == "Kettle" || n == "Whisk" || n == "MixingBowl") tint = new Color(0.45f, 0.68f, 1f);
            else if (n == "Plates") tint = new Color(1f, 0.55f, 0.75f);
            else if (n == "Trash") tint = new Color(0.55f, 0.55f, 0.66f);
            else if (n == "Counter_Pass") tint = new Color(0.72f, 0.58f, 1f);
            else { tint = new Color(0.9f, 0.93f, 1f); station = false; }
            CloudPedestal(tile.gameObject, tint, seed, tall, station);
        }
    }

    // الغرض: غيمة على شكل طاولة: فوق أبيض ناعم تنحط عليه الأغراض، وتحت كرات ملونة باستيل.
    static void CloudPedestal(GameObject t, Color tint, int seed, bool small, bool station)
    {
        var g = new GameObject("CloudPedestal");
        g.transform.SetParent(t.transform, false);
        // فوق نفس لون الطاولة (بدون أبيض) عشان كل طاولة لونها واضح
        var top = small ? MatGlow("Sky_Ped_Top", new Color(1f, 1f, 1f), 0.22f) : MatGlow("Sky_PedTop_" + ColorUtility.ToHtmlStringRGB(tint), Color.Lerp(tint, Color.white, 0.12f), 0.25f);
        string tn = ColorUtility.ToHtmlStringRGB(tint);
        var mid = MatGlow("Sky_Ped_" + tn, tint, 0.18f);
        var low = MatGlow("Sky_PedLow_" + tn, tint * 0.88f, 0.1f);
        var ring = MatGlow("Sky_PedRing_" + tn, tint, 0.45f);
        var rnd = new System.Random(seed);
        System.Func<float, float, float> rf = (a, b) => a + (float)rnd.NextDouble() * (b - a);
        if (small)
        {
            // للزبالة والثلاجة: بس غيوم حول الرجول
            for (int i = 0; i < 5; i++)
            {
                float an = i * Mathf.PI * 2f / 5f + rf(0f, 0.5f);
                Part(g, PrimitiveType.Sphere, new Vector3(Mathf.Cos(an) * 0.42f, rf(0.05f, 0.15f), Mathf.Sin(an) * 0.42f), new Vector3(rf(0.45f, 0.6f), rf(0.32f, 0.42f), rf(0.45f, 0.6f)), i % 2 == 0 ? top : mid);
            }
            return;
        }
        // السطح: غيمة بيضا شبه مستوية عشان الأكل يوقف عليها
        Part(g, PrimitiveType.Sphere, new Vector3(0f, CounterH - 0.08f, 0f), new Vector3(1.04f, 0.18f, 1.04f), top);
        for (int i = 0; i < 6; i++)
        {
            float an = i * Mathf.PI / 3f + rf(0f, 0.4f);
            Part(g, PrimitiveType.Sphere, new Vector3(Mathf.Cos(an) * 0.4f, CounterH - 0.13f, Mathf.Sin(an) * 0.4f), new Vector3(rf(0.38f, 0.46f), rf(0.24f, 0.3f), rf(0.38f, 0.46f)), station ? ring : top);
        }
        // الجسم: كرات باستيل فوق بعض
        for (int i = 0; i < 5; i++)
        {
            float an = i * Mathf.PI * 2f / 5f + rf(0f, 0.6f);
            Part(g, PrimitiveType.Sphere, new Vector3(Mathf.Cos(an) * 0.24f, rf(0.45f, 0.6f), Mathf.Sin(an) * 0.24f), new Vector3(rf(0.55f, 0.68f), rf(0.48f, 0.58f), rf(0.55f, 0.68f)), mid);
        }
        Part(g, PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0f), new Vector3(rf(0.75f, 0.85f), 0.4f, rf(0.75f, 0.85f)), low);
    }

    // الغرض: سلة خوص مدورة معلقة ببالونة (بدل الكبت) للمكونات.
    static void SkyBasket(GameObject t, Color tag, int seed)
    {
        var wick = MatS("Sky_Wicker", new Color(0.82f, 0.6f, 0.36f), 0.2f);
        var wickD = MatS("Sky_Wicker_Dark", new Color(0.62f, 0.42f, 0.24f), 0.2f);
        Part(t, PrimitiveType.Cylinder, new Vector3(0f, CounterH + 0.1f, 0f), new Vector3(0.74f, 0.1f, 0.74f), wick);
        Part(t, PrimitiveType.Cylinder, new Vector3(0f, CounterH + 0.2f, 0f), new Vector3(0.8f, 0.02f, 0.8f), wickD);
        for (int i = 0; i < 4; i++)
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, CounterH + 0.04f + i * 0.045f, 0f), new Vector3(0.755f, 0.008f, 0.755f), wickD);
        // يد السلة: قوس
        for (int i = 0; i <= 8; i++)
        {
            float a = Mathf.PI * i / 8f;
            var h = Part(t, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.36f, CounterH + 0.2f + Mathf.Sin(a) * 0.32f, 0f), new Vector3(0.07f, 0.05f, 0.05f), wickD);
            h.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg);
        }
        // بالونة بلون المكون مربوطة بالسلة
        float side = seed % 2 == 0 ? 1f : -1f;
        var tip = new Vector3(0.3f * side, CounterH + 1.25f, 0.18f);
        Part(t, PrimitiveType.Sphere, tip, new Vector3(0.34f, 0.4f, 0.34f), MatGlow("Sky_Balloon_" + ColorUtility.ToHtmlStringRGB(tag), Color.Lerp(tag, Color.white, 0.15f), 0.35f));
        var from = new Vector3(0.2f * side, CounterH + 0.52f, 0.05f);
        var str = Part(t, PrimitiveType.Cylinder, (from + tip) / 2f + Vector3.down * 0.1f, new Vector3(0.01f, (tip - from).magnitude / 2f - 0.1f, 0.01f), Mat("Sky_String", new Color(0.95f, 0.95f, 0.95f)));
        str.transform.localRotation = Quaternion.FromToRotation(Vector3.up, tip - from);
    }

    static float skyWidthExtra;

    // الغرض: يُبنى مطبخ فوق الغيوم: كل خانة غيمة تمشين عليها، والفراغات سما، والزباين يجون على ممشى غيمة قدام.
    static void BuildSky(GameObject root, List<string[]> rows, int C, int R)
    {
        skyWidthExtra = (C - 10) * 2.5f;
        var cloud = MatGlow("Sky_Cloud_Top", new Color(0.98f, 0.99f, 1f), 0.18f);
        var soft = MatGlow("Sky_Cloud_Soft", new Color(0.93f, 0.95f, 1f), 0.12f);
        var shade = MatGlow("Sky_Cloud_Shade", new Color(0.8f, 0.86f, 0.98f), 0.08f);
        var deep = MatGlow("Sky_Cloud_Deep", new Color(0.7f, 0.78f, 0.95f), 0.05f);
        Color[] bowCols =
        {
            new Color(1f, 0.42f, 0.42f), new Color(1f, 0.66f, 0.36f), new Color(1f, 0.9f, 0.4f),
            new Color(0.5f, 0.85f, 0.48f), new Color(0.42f, 0.68f, 1f), new Color(0.66f, 0.5f, 0.95f),
        };
        var puffs = new GameObject("Cloud_Puffs");
        puffs.transform.SetParent(root.transform, false);
        var rnd = new System.Random(skyLevel * 97 + C * 13 + R);
        System.Func<float, float, float> rf = (a, b) => a + (float)rnd.NextDouble() * (b - a);
        System.Func<int, int, bool> walk = (r, c) => r >= 0 && r < R && c >= 0 && c < C && rows[r][c] != "~~";
        // كرة غيمة مبططة شوي (الغيوم كلها كرات فوق بعض، ما فيه شي مسطح)
        System.Action<Vector3, float, float, Material> puff = (p, w, h, m) =>
            Part(puffs, PrimitiveType.Sphere, p, new Vector3(w * rf(0.9f, 1.1f), h, w * rf(0.9f, 1.1f)), m);

        float minSv = 99f;
        for (int r = 0; r < R; r++)
            for (int c = 0; c < C; c++)
            {
                string code = rows[r][c];
                if (code == "~~") continue;
                Vector3 pos = new Vector3(c - (C - 1) / 2f, 0f, (R - 1) / 2f - r);
                if (code == "SV") minSv = Mathf.Min(minSv, pos.x);
                if (code == "RB")
                {
                    // جسر قوس قزح: 6 خطوط ملونة مدورة
                    for (int i = 0; i < 6; i++)
                    {
                        var stripe = Part(puffs, PrimitiveType.Capsule, pos + new Vector3(0f, -0.06f, -0.5f + (i + 0.5f) / 6f), new Vector3(0.17f, 0.55f, 0.17f), MatGlow("Sky_Bow_" + i, bowCols[i], 0.35f));
                        stripe.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                    }
                    var bf = Block(root, "Floor_Rainbow", pos + new Vector3(0f, -0.1f, 0f), new Vector3(1f, 0.2f, 1f), cloud, true);
                    bf.GetComponent<Renderer>().enabled = false;
                    continue;
                }
                // الأرضية: نص مخفي يمسك اللاعبة، والشكل كرات غيمة منفوخة
                var f = Block(root, "Floor_Cloud", pos + new Vector3(0f, -0.1f, 0f), new Vector3(1f, 0.2f, 1f), cloud, true);
                f.GetComponent<Renderer>().enabled = false;
                // لو جنبها فراغ (بين الغيمتين) نسحب الكرات لداخل عشان الفراغ يبان واضح
                Vector3 away = Vector3.zero;
                if (!walk(r, c - 1) && c - 1 >= 0) away.x += 1f;
                if (!walk(r, c + 1) && c + 1 < C) away.x -= 1f;
                if (!walk(r - 1, c) && r - 1 >= 0) away.z -= 1f;
                if (!walk(r + 1, c) && r + 1 < R) away.z += 1f;
                bool nearGap = away != Vector3.zero;
                for (int k = 0; k < 2; k++)
                    puff(pos + away * 0.22f + new Vector3(rf(-0.12f, 0.12f), rf(-0.17f, -0.13f), rf(-0.12f, 0.12f)), nearGap ? rf(0.72f, 0.8f) : rf(1.1f, 1.35f), rf(0.3f, 0.38f), k == 0 ? cloud : soft);
                // تحت: طبقات غيمة أغمق شوي عشان تبان منفوخة وطايرة
                puff(pos + away * 0.2f + new Vector3(rf(-0.1f, 0.1f), rf(-0.5f, -0.4f), rf(-0.1f, 0.1f)), nearGap ? 1f : rf(1.4f, 1.7f), rf(0.7f, 0.9f), shade);
                if (!nearGap && rnd.NextDouble() < 0.45)
                    puff(pos + new Vector3(rf(-0.3f, 0.3f), rf(-1.2f, -0.9f), rf(-0.3f, 0.3f)), rf(1.2f, 1.8f), rf(0.8f, 1.1f), deep);
                // الحواف اللي على السما: كرات كبيرة منفوخة طالعة لبرا
                int[,] dirs = { { 0, 1 }, { 0, -1 }, { 1, 0 }, { -1, 0 } };
                for (int d = 0; d < 4; d++)
                {
                    int nr = r + dirs[d, 0], nc = c + dirs[d, 1];
                    if (walk(nr, nc)) continue;
                    var outDir = new Vector3(dirs[d, 1], 0f, -dirs[d, 0]);
                    bool inner = nr >= 0 && nr < R && nc >= 0 && nc < C;
                    if (inner)
                    {
                        // حافة على فراغ بين غيمتين: كرات صغيرة لازقة بالحافة بس
                        var sd = new Vector3(outDir.z, 0f, outDir.x);
                        for (int j = -1; j <= 1; j++)
                            puff(pos + outDir * 0.24f + sd * (0.3f * j) + Vector3.up * rf(-0.2f, -0.12f), rf(0.28f, 0.34f), rf(0.28f, 0.34f), j == 0 ? soft : cloud);
                        puff(pos + outDir * 0.1f + Vector3.up * rf(-0.6f, -0.5f), 0.5f, 0.45f, shade);
                        continue;
                    }
                    // الحافة اللي قدام (جهة الكاميرا) أصغر عشان ما تغطي الكاونترات
                    bool front = dirs[d, 0] == 1;
                    float big = front ? 0.75f : 1f;
                    var side = new Vector3(outDir.z, 0f, outDir.x);
                    for (int j = -1; j <= 1; j += 2)
                        puff(pos + outDir * rf(0.45f, 0.6f) + side * (0.25f * j + rf(-0.1f, 0.1f)) + Vector3.up * rf(-0.12f, 0.02f), rf(0.6f, 0.8f) * big, rf(0.45f, 0.6f) * big, cloud);
                    puff(pos + outDir * rf(0.65f, 0.85f) + Vector3.up * rf(-0.45f, -0.3f), rf(0.9f, 1.15f) * big, rf(0.6f, 0.75f) * big, soft);
                    puff(pos + outDir * rf(0.5f, 0.7f) + Vector3.up * rf(-0.85f, -0.7f), rf(0.9f, 1.2f) * big, rf(0.6f, 0.8f) * big, shade);
                }
            }

        // ممشى غيمة قدام للزباين (كرات بس، بدون لوح)
        float zq = -R / 2f - 0.75f;
        float wx0 = -C / 2f - 8f, wx1 = C / 2f + 7f;
        var wf = Block(root, "Floor_Walkway", new Vector3((wx0 + wx1) / 2f, -0.1f, zq - 0.35f), new Vector3(wx1 - wx0, 0.2f, 1.1f), cloud, false);
        wf.GetComponent<Renderer>().enabled = false;
        for (float x = wx0; x <= wx1; x += 0.65f)
        {
            puff(new Vector3(x + rf(-0.15f, 0.15f), rf(-0.17f, -0.13f), zq - 0.2f + rf(-0.08f, 0.08f)), rf(0.85f, 1f), rf(0.28f, 0.34f), cloud);
            puff(new Vector3(x + rf(-0.15f, 0.15f), rf(-0.22f, -0.16f), zq - 0.75f + rf(-0.08f, 0.08f)), rf(0.7f, 0.85f), rf(0.28f, 0.34f), soft);
            puff(new Vector3(x + rf(-0.2f, 0.2f), rf(-0.55f, -0.45f), zq - 0.5f), rf(1f, 1.2f), rf(0.45f, 0.6f), shade);
        }

        // جدران مخفية حول المطبخ
        Invisible(root, "Wall_Front (invisible)", new Vector3(0f, 1f, -R / 2f - 0.15f), new Vector3(C + 0.6f, 2f, 0.3f));
        Invisible(root, "Wall_Back (invisible)", new Vector3(0f, 1f, R / 2f + 0.15f), new Vector3(C + 0.6f, 2f, 0.3f));
        Invisible(root, "Wall_PlayLeft (invisible)", new Vector3(-C / 2f - 0.15f, 1f, 0f), new Vector3(0.3f, 2f, R + 0.6f));
        Invisible(root, "Wall_PlayRight (invisible)", new Vector3(C / 2f + 0.15f, 1f, 0f), new Vector3(0.3f, 2f, R + 0.6f));

        // الزباين يجون من اليمين على الممشى ويوقفون قدام التقديم
        var looks = CustomerLooks();
        var list = new List<Transform>();
        Vector3 spawn = new Vector3(wx1 - 0.5f, 0f, zq - 0.5f);
        for (int i = 0; i < 5; i++)
            list.Add(Chibi(root.transform, "Customer_" + i, spawn, 270f, looks[i], ChibiAnim.Mode.Walk).transform);
        var q = root.AddComponent<CustomerQueue>();
        q.customers = list.ToArray();
        q.slotStart = new Vector3(minSv < 90f ? minSv : 0f, 0f, zq);
        q.slotStep = new Vector3(1.0f, 0f, -0.3f);
        q.spawn = spawn;
        q.exit = new Vector3(wx0 + 0.5f, 0f, zq - 0.6f);
    }

    // الغرض: تُبنى كل مراحل الأونلاين (sky1 لين sky7).
    static void BuildSkyScenes()
    {
        for (int i = 0; i < SkyMaps.Length; i++)
        {
            OpenOrNewScene("sky" + (i + 1));
            serveAtTable = false; outdoor = false; truck = false; restaurant = false;
            sky = true; skyLevel = i;
            try { Build("Sky_Level" + (i + 1), SkyMaps[i]); }
            finally { sky = false; }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
        SetupBuildSettings();
    }

    const string SkyFlag = "Assets/KitchenRush/skylevels.txt";

    // الغرض: لو فيه ملف skylevels.txt تنبني مراحل الغيوم وينحذف الملف.
    [InitializeOnLoadMethod]
    static void WatchSky()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(SkyFlag) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            AssetDatabase.DeleteAsset(SkyFlag);
            File.Delete(SkyFlag);
            string back = SceneManager.GetActiveScene().path;
            BuildSkyScenes();
            if (!string.IsNullOrEmpty(back) && File.Exists(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
            Debug.Log("Kitchen Rush: sky levels built (" + SkyMaps.Length + ")");
        };
    }

    static void BuildRestaurant(GameObject root, int C, int R)
    {
        float z = R / 2f;
        float kl = -C / 2f - Side, kr = C / 2f;
        float dr = kr + 7.6f, df = -z - 2.2f;
        var steel = MatS("Rest_Steel", new Color(0.8f, 0.82f, 0.85f), 0.85f);
        var dark = MatS("Rest_Dark", new Color(0.14f, 0.14f, 0.15f), 0.5f);
        var wood = MatS("Rest_Wood", new Color(0.5f, 0.32f, 0.2f), 0.45f);
        var sage = Mat("Rest_Wall_Sage", new Color(0.45f, 0.58f, 0.5f));
        var paint = Mat("Rest_Wall_White", new Color(0.94f, 0.94f, 0.93f));

        // الأرضيات: بلاط للمطبخ وخشب للصالة
        Block(root, "Floor_Kitchen", new Vector3((kl + kr) / 2f, -0.1f, 0f), new Vector3(kr - kl, 0.2f, R), TexMat("Rest_Floor_Tiles", "ProTiles", ProTileTex(), new Vector2((kr - kl) / 1.6f, R / 1.6f)), true);
        Block(root, "Floor_Dining", new Vector3((kr + dr) / 2f, -0.1f, (z + df) / 2f), new Vector3(dr - kr, 0.2f, z - df), TexMat("Rest_Floor_Wood", "FloorWood", WoodTex(), new Vector2((dr - kr) / 4f, (z - df) / 2f)), true);
        Block(root, "Floor_Dining_Front", new Vector3((kl + kr) / 2f, -0.1f, (-z + df) / 2f), new Vector3(kr - kl, 0.2f, -z - df), TexMat("Rest_Floor_Wood2", "FloorWood", WoodTex(), new Vector2((kr - kl) / 4f, (-z - df) / 2f)), true);
        Block(root, "Base", new Vector3((kl + dr) / 2f, -0.35f, (z + df) / 2f), new Vector3(dr - kl + 0.6f, 0.3f, z - df + 0.6f), Mat("Rest_Base", new Color(0.3f, 0.24f, 0.2f)), false);

        // الجدران
        Block(root, "Wall_Back_Kitchen", new Vector3((kl + kr) / 2f, 1.5f, z + 0.15f), new Vector3(kr - kl + 0.3f, 3f, 0.3f), paint, true);
        var tileMat = TexMat("Rest_Backsplash", "SubwayTiles_White", SubwayTex(), Vector2.one);
        if (tileMat.HasProperty("_Smoothness")) tileMat.SetFloat("_Smoothness", 0.75f);
        var tiles = Block(root, "Backsplash", new Vector3((kl + kr) / 2f, 1.55f, z - 0.005f), new Vector3(kr - kl, 1.3f, 0.02f), tileMat, false);
        SetTiling(tiles, new Vector2((kr - kl) / 0.6f, 5.5f));
        Block(root, "Wall_Left", new Vector3(kl - 0.15f, 1.5f, 0f), new Vector3(0.3f, 3f, R), paint, true);
        Block(root, "Wall_Back_Dining", new Vector3((kr + dr) / 2f, 1.5f, z + 0.15f), new Vector3(dr - kr, 3f, 0.3f), sage, true);
        Block(root, "Wainscot", new Vector3((kr + dr) / 2f, 0.45f, z - 0.02f), new Vector3(dr - kr, 0.9f, 0.04f), wood, false);
        Block(root, "Wainscot_Cap", new Vector3((kr + dr) / 2f, 0.92f, z - 0.04f), new Vector3(dr - kr, 0.05f, 0.08f), wood, false);
        Block(root, "Wall_Right", new Vector3(dr + 0.15f, 1.5f, (z + df) / 2f), new Vector3(0.3f, 3f, z - df), sage, true);

        // جدران مخفية للعب
        Invisible(root, "Wall_Front (invisible)", new Vector3(0f, 1f, -z - 0.15f), new Vector3(C + 2f * Side, 2f, 0.3f));
        Invisible(root, "Wall_PlayLeft (invisible)", new Vector3(-C / 2f - 0.1f, 1f, 0f), new Vector3(0.2f, 2f, R));
        Invisible(root, "Wall_PlayRight (invisible)", new Vector3(kr + 0.1f, 1f, 0f), new Vector3(0.2f, 2f, R));

        // شفاط كبير فوق الشوايات والمقالي
        Block(root, "Hood", new Vector3(0f, 2.3f, z - 0.45f), new Vector3(4.3f, 0.45f, 0.9f), steel, false);
        Block(root, "Hood_Lip", new Vector3(0f, 2.06f, z - 0.88f), new Vector3(4.3f, 0.04f, 0.06f), dark, false);
        Block(root, "Hood_Duct", new Vector3(0f, 2.8f, z - 0.3f), new Vector3(0.9f, 0.6f, 0.5f), steel, false);

        // رفوف ستيل فوق المكونات فيها قدور
        for (int lvl = 0; lvl < 2; lvl++)
        {
            float y = 1.95f + lvl * 0.42f;
            Block(root, "Shelf_Steel", new Vector3(-3.6f, y, z - 0.16f), new Vector3(2.4f, 0.04f, 0.32f), steel, false);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = new Vector3(-4.5f + i * 0.6f, y + 0.02f, z - 0.16f);
                if ((i + lvl) % 2 == 0) DutchOven(root.transform, p, i + lvl * 3); else Canister(root.transform, p, i + lvl * 2);
            }
        }
        Block(root, "Shelf_Steel", new Vector3(3.3f, 2.0f, z - 0.16f), new Vector3(1.6f, 0.04f, 0.32f), steel, false);
        for (int i = 0; i < 3; i++) Canister(root.transform, new Vector3(2.8f + i * 0.5f, 2.02f, z - 0.16f), i + 5);

        // مخزن صغير يسار: رف ستيل وأكياس
        var rack = new GameObject("Storage_Rack"); rack.transform.SetParent(root.transform); rack.transform.position = new Vector3(kl + 0.9f, 0f, z - 0.45f);
        foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
                Part(rack, PrimitiveType.Cube, new Vector3(a * 0.6f, 0.95f, b * 0.2f), new Vector3(0.04f, 1.9f, 0.04f), steel);
        for (int i = 0; i < 4; i++)
        {
            Part(rack, PrimitiveType.Cube, new Vector3(0f, 0.2f + i * 0.5f, 0f), new Vector3(1.24f, 0.03f, 0.44f), steel);
            for (int k = 0; k < 3; k++) Canister(rack.transform, rack.transform.position + new Vector3(-0.4f + k * 0.4f, 0.22f + i * 0.5f, 0f), i * 3 + k);
        }
        GameObject g;
        if (mDeco.TryGetValue("flour-sack", out g) && g != null)
        {
            Fit(g, root.transform, new Vector3(kl + 0.5f, 0f, -0.4f), new Vector3(0.45f, 0.5f, 0.4f), false, -20f);
            Fit(g, root.transform, new Vector3(kl + 0.6f, 0f, -1.0f), new Vector3(0.45f, 0.5f, 0.4f), false, 25f);
        }
        if (mDeco.TryGetValue("onion-basket", out g) && g != null) Fit(g, root.transform, new Vector3(kl + 1.3f, 0f, -0.6f), new Vector3(0.45f, 0.3f, 0.45f), false, 0f);
        BigPlant(root.transform, new Vector3(kl + 0.5f, 0f, -z + 0.5f), 4);

        // فوق شباك التقديم: عارضة ولمبات تدفئة
        var heat = MatGlow("Rest_HeatLamp", new Color(1f, 0.55f, 0.2f), 1.6f);
        foreach (float lz in new[] { 1f, 0f, -1f })
        {
            Part(root, PrimitiveType.Cylinder, new Vector3(kr - 0.5f, 2.4f, lz), new Vector3(0.012f, 0.65f, 0.012f), dark);
            Part(root, PrimitiveType.Sphere, new Vector3(kr - 0.5f, 1.72f, lz), new Vector3(0.3f, 0.14f, 0.22f), steel);
            Part(root, PrimitiveType.Sphere, new Vector3(kr - 0.5f, 1.66f, lz), new Vector3(0.2f, 0.06f, 0.14f), heat).name = "LampGlow";
        }

        // الصالة: شبابيك على الشارع، ولوحة اسم المطعم بالنص
        foreach (float wx in new[] { kr + 1.9f, kr + 5.4f }) RestWindow(root, new Vector3(wx, 1.65f, z));
        Block(root, "Sign_Back", new Vector3(kr + 3.65f, 1.65f, z - 0.03f), new Vector3(1.4f, 0.5f, 0.03f), dark, false);
        Label3D(root, "NINA'S", new Vector3(kr + 3.65f, 1.65f, z - 0.06f), 0.06f, new Color(1f, 0.62f, 0.72f));
        BigPlant(root.transform, new Vector3(dr - 0.45f, 0f, z - 0.5f), 5);
        BigPlant(root.transform, new Vector3(kr + 0.55f, 0f, df + 0.6f), 6);

        // الطاولات والزباين
        var diners = new GameObject("Diners"); diners.transform.SetParent(root.transform);
        var candles = DecoGroup(root, "Candles");
        var flowers = DecoGroup(root, "Flowers");
        Vector3[] tables = { new Vector3(kr + 1.4f, 0f, 1.1f), new Vector3(kr + 3.9f, 0f, 1.1f), new Vector3(kr + 6.3f, 0f, 1.1f),
                             new Vector3(kr + 1.4f, 0f, -1.4f), new Vector3(kr + 3.9f, 0f, -1.4f), new Vector3(kr + 6.3f, 0f, -1.4f),
                             new Vector3(kr + 2.6f, 0f, -3.6f), new Vector3(-3.6f, 0f, -3.75f), new Vector3(-0.6f, 0f, -3.75f), new Vector3(2.4f, 0f, -3.75f) };
        var dl = CustomerLooks();
        int gi = 0;
        for (int i = 0; i < tables.Length; i++)
        {
            var t = tables[i];
            RestTable(root.transform, t, i);
            bool back = i % 3 != 2 && i < 7, front = i % 2 == 0 || i >= 7;
            if (back) { PartyHat(Chibi(diners.transform, "Diner_" + gi, t + new Vector3(0f, 0f, 0.72f), 180f, dl[gi % dl.Length], ChibiAnim.Mode.Sit), gi); gi++; }
            if (front) { PartyHat(Chibi(diners.transform, "Diner_" + gi, t + new Vector3(0f, 0f, -0.72f), 0f, dl[gi % dl.Length], ChibiAnim.Mode.Sit), gi); gi++; }
            Candle(candles.transform, t + new Vector3(0.12f, 0.77f, 0.08f));
            FlowerVase(flowers.transform, t + new Vector3(-0.1f, 0.77f, -0.05f), i);
            if (i >= 7) continue;
            var pend = new GameObject("Pendant"); pend.transform.SetParent(root.transform); pend.transform.position = t;
            Part(pend, PrimitiveType.Cylinder, new Vector3(0f, 2.75f, 0f), new Vector3(0.01f, 0.25f, 0.01f), dark);
            Part(pend, PrimitiveType.Cylinder, new Vector3(0f, 2.46f, 0f), new Vector3(0.3f, 0.06f, 0.3f), dark);
            Part(pend, PrimitiveType.Sphere, new Vector3(0f, 2.4f, 0f), new Vector3(0.12f, 0.07f, 0.12f), MatGlow("Rest_Pendant_Bulb", new Color(1f, 0.84f, 0.58f), 2f)).name = "LampGlow";
        }
        foreach (var lp in new[] { new Vector3(kr + 2.6f, 2.5f, 0f), new Vector3(kr + 5.5f, 2.5f, 0f), new Vector3(kr + 2.6f, 2.5f, -2.8f) })
        {
            var l = new GameObject("Dining_Light").AddComponent<Light>();
            l.transform.SetParent(root.transform); l.transform.position = lp;
            l.type = LightType.Point; l.color = new Color(1f, 0.82f, 0.6f); l.range = 5.5f; l.intensity = 1.3f;
        }
        foreach (var cp in new[] { new Vector3(kr + 2.6f, 0.95f, 0f), new Vector3(kr + 3f, 0.95f, -2.6f) })
        {
            var l = new GameObject("Candle_Light").AddComponent<Light>();
            l.transform.SetParent(candles.transform); l.transform.position = cp;
            l.type = LightType.Point; l.color = new Color(1f, 0.65f, 0.3f); l.range = 4f; l.intensity = 1.6f;
        }
        // شموع للمطبخ وقت انقطاع الكهرباء
        Candle(candles.transform, new Vector3(-2f, CounterH, 0f));
        Candle(candles.transform, new Vector3(1.5f, CounterH, -2f));
        var kc = new GameObject("Candle_Light").AddComponent<Light>();
        kc.transform.SetParent(candles.transform); kc.transform.position = new Vector3(0f, 1.6f, -0.5f);
        kc.type = LightType.Point; kc.color = new Color(1f, 0.65f, 0.3f); kc.range = 6f; kc.intensity = 1.8f;

        // الزينة اللي تتغير حسب المرحلة
        var conf = DecoGroup(root, "Confetti");
        foreach (var t in tables) Confetti(conf.transform, t, new Vector2(0.8f, 0.8f), 0.77f, 14, (int)(t.x * 10 + t.z));
        Confetti(conf.transform, new Vector3(kr + 3.6f, 0f, -1.2f), new Vector2(7f, 6f), 0f, 90, 11);
        Confetti(conf.transform, new Vector3(-1f, 0f, -3.6f), new Vector2(9f, 1.8f), 0f, 50, 13);
        for (int i = 0; i < 4; i++) GiftBox(conf.transform, new Vector3(kr + 0.7f + i * 0.35f, 0f, -z - 1.9f + (i % 2) * 0.25f), 0.2f + (i % 3) * 0.06f, i);

        var bal = DecoGroup(root, "Balloons");
        Balloons(bal.transform, new Vector3(kr + 0.6f, 0f, z - 0.4f), 0);
        Balloons(bal.transform, new Vector3(dr - 1.1f, 0f, z - 0.4f), 1);
        Balloons(bal.transform, new Vector3(kl + 1.9f, 0f, z - 0.4f), 2);
        Balloons(bal.transform, new Vector3(dr - 0.5f, 0f, -1.9f), 0);

        var ban = DecoGroup(root, "Banner");
        Block(ban, "Banner_Cloth", new Vector3(0f, 2.3f, z - 0.93f), new Vector3(3.8f, 0.4f, 0.02f), Mat("Rest_Banner", new Color(0.98f, 0.95f, 0.88f)), false);
        Label3D(ban, "GRAND OPENING", new Vector3(0f, 2.3f, z - 0.95f), 0.042f, new Color(0.72f, 0.12f, 0.22f));
        Bunting(ban, new Vector3(kl + 0.3f, 2.75f, z - 0.1f), new Vector3(kr - 0.3f, 2.75f, z - 0.1f));

        var lights = DecoGroup(root, "Lights");
        StringLights(lights, new Vector3(kr + 0.3f, 2.85f, z - 0.2f), new Vector3(dr - 0.2f, 2.85f, z - 0.2f), 0.2f, 1);
        StringLights(lights, new Vector3(kr + 0.3f, 2.85f, -1.0f), new Vector3(dr - 0.2f, 2.85f, -1.0f), 0.25f, 3);
        StringLights(lights, new Vector3(kl + 0.3f, 2.9f, z - 0.2f), new Vector3(-2.3f, 2.9f, z - 0.2f), 0.15f, 2);

        var lan = DecoGroup(root, "Lanterns");
        for (int i = 0; i < 6; i++) Lantern(lan.transform, new Vector3(kr + 0.9f + i * 1.25f, 2.95f, i % 2 == 0 ? 0.2f : -2.2f), 0.6f + (i % 3) * 0.2f, i);
        Lantern(lan.transform, new Vector3(kl + 1.6f, 2.95f, -1f), 0.7f, 7);
        Block(lan, "Ramadan_Cloth", new Vector3(0f, 2.3f, z - 0.93f), new Vector3(3.8f, 0.4f, 0.02f), Mat("Rest_Ramadan_Banner", new Color(0.16f, 0.2f, 0.38f)), false);
        Label3D(lan, "RAMADAN KAREEM", new Vector3(0f, 2.3f, z - 0.95f), 0.04f, new Color(1f, 0.82f, 0.4f));

        var tv = DecoGroup(root, "TV");
        TvCamera(tv.transform, new Vector3(0.9f, 0f, -3.3f), -10f);
        TvCamera(tv.transform, new Vector3(-5.8f, 0f, -1.7f), 55f);
        SoftBox(tv.transform, new Vector3(-2.1f, 0f, -3.3f), 20f);
        SoftBox(tv.transform, new Vector3(kr - 0.3f, 0f, -z - 0.6f), -30f);
        Block(tv, "OnAir_Back", new Vector3(3.5f, 2.62f, z - 0.03f), new Vector3(1.0f, 0.34f, 0.03f), dark, false);
        Label3D(tv, "ON AIR", new Vector3(3.5f, 2.62f, z - 0.06f), 0.035f, new Color(1f, 0.25f, 0.2f));

        var rain = DecoGroup(root, "Rain");
        var drop = Mat("Rest_Rain", new Color(0.82f, 0.88f, 0.95f));
        foreach (float wx in new[] { kr + 1.9f, kr + 5.4f })
            for (int i = 0; i < 14; i++)
            {
                float rx = wx - 0.8f + (i * 0.37f) % 1.6f, ry = 1.15f + (i * 0.53f) % 1.05f;
                Block(rain, "Drop", new Vector3(rx, ry, z - 0.012f), new Vector3(0.012f, 0.16f, 0.004f), drop, false);
            }

        root.AddComponent<RestaurantTheme>();
    }

    // الغرض: مجموعة زينة باسم ثابت عشان RestaurantTheme يشغّلها أو يطفيها.
    static GameObject DecoGroup(GameObject root, string name)
    {
        var g = new GameObject("Deco_" + name); g.transform.SetParent(root.transform); return g;
    }

    // الغرض: شباك بالصالة يطل على الشارع (لون السما يتغير حسب الوقت).
    static void RestWindow(GameObject root, Vector3 c)
    {
        var w = new GameObject("Dining_Window"); w.transform.SetParent(root.transform); w.transform.position = c;
        var frame = MatS("Rest_WinFrame", new Color(0.22f, 0.18f, 0.15f), 0.4f);
        Part(w, PrimitiveType.Cube, new Vector3(0f, 0f, -0.005f), new Vector3(1.8f, 1.2f, 0.01f), MatGlow("Rest_Window_Sky", new Color(0.62f, 0.82f, 0.95f), 0.6f)).name = "Window_Sky";
        var city = Mat("Rest_City", new Color(0.4f, 0.45f, 0.55f));
        float[] hs = { 0.35f, 0.6f, 0.45f, 0.75f, 0.3f, 0.55f };
        for (int i = 0; i < hs.Length; i++)
            Part(w, PrimitiveType.Cube, new Vector3(-0.75f + i * 0.3f, -0.6f + hs[i] / 2f, -0.008f), new Vector3(0.26f, hs[i], 0.004f), city);
        Part(w, PrimitiveType.Cube, new Vector3(0f, 0.62f, -0.03f), new Vector3(1.92f, 0.07f, 0.05f), frame);
        Part(w, PrimitiveType.Cube, new Vector3(0f, -0.62f, -0.04f), new Vector3(1.96f, 0.07f, 0.1f), frame);
        Part(w, PrimitiveType.Cube, new Vector3(-0.93f, 0f, -0.03f), new Vector3(0.07f, 1.3f, 0.05f), frame);
        Part(w, PrimitiveType.Cube, new Vector3(0.93f, 0f, -0.03f), new Vector3(0.07f, 1.3f, 0.05f), frame);
        Part(w, PrimitiveType.Cube, new Vector3(0f, 0f, -0.03f), new Vector3(0.04f, 1.2f, 0.04f), frame);
        Part(w, PrimitiveType.Cube, new Vector3(0f, 0.15f, -0.03f), new Vector3(1.8f, 0.04f, 0.04f), frame);
    }

    // الغرض: طاولة صالة بمفرش وكرسيين.
    static void RestTable(Transform parent, Vector3 center, int seed)
    {
        var p = new GameObject("Dining_Table"); p.transform.SetParent(parent, true); p.transform.position = center;
        var cloth = Mat("Rest_Cloth", new Color(0.97f, 0.96f, 0.93f));
        var chairM = MatS("Rest_Chair", new Color(0.42f, 0.27f, 0.17f), 0.45f);
        var seatM = Mat(seed % 2 == 0 ? "Rest_Seat_Green" : "Rest_Seat_Rose", seed % 2 == 0 ? new Color(0.36f, 0.5f, 0.42f) : new Color(0.82f, 0.5f, 0.52f));
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(0.9f, 0.38f, 0.9f), cloth);
        Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.765f, 0f), new Vector3(0.94f, 0.006f, 0.94f), cloth);
        foreach (int s in new[] { 1, -1 })
        {
            var ch = new GameObject("Chair"); ch.transform.SetParent(p.transform, false);
            ch.transform.localPosition = new Vector3(0f, 0f, s * 0.72f);
            ch.transform.localRotation = Quaternion.Euler(0f, s > 0 ? 0f : 180f, 0f);
            Part(ch, PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.42f, 0.06f, 0.42f), seatM);
            Part(ch, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0.2f), new Vector3(0.42f, 0.4f, 0.05f), chairM);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Part(ch, PrimitiveType.Cube, new Vector3(a * 0.18f, 0.22f, b * 0.18f), new Vector3(0.04f, 0.44f, 0.04f), chairM);
        }
        var plate = Mat("Plate", new Color(0.97f, 0.97f, 0.97f));
        foreach (int s in new[] { 1, -1 })
            Part(p, PrimitiveType.Cylinder, new Vector3(0f, 0.775f, s * 0.26f), new Vector3(0.24f, 0.008f, 0.24f), plate);
    }

    // الغرض: شمعة صغيرة على الطاولة.
    static void Candle(Transform parent, Vector3 bottom)
    {
        var g = new GameObject("Candle"); g.transform.SetParent(parent, true); g.transform.position = bottom;
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0f), new Vector3(0.1f, 0.015f, 0.1f), MatS("Rest_Candle_Glass", new Color(0.85f, 0.6f, 0.3f), 0.8f));
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.07f, 0f), new Vector3(0.05f, 0.05f, 0.05f), Mat("Rest_Candle_Wax", new Color(0.98f, 0.95f, 0.88f)));
        Part(g, PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), new Vector3(0.025f, 0.045f, 0.025f), MatGlow("Rest_Flame", new Color(1f, 0.7f, 0.25f), 3f));
    }

    // الغرض: مزهرية ورد أبيض ووردي (للعرس والبرنش).
    static void FlowerVase(Transform parent, Vector3 bottom, int seed)
    {
        var g = new GameObject("Flowers"); g.transform.SetParent(parent, true); g.transform.position = bottom;
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.09f, 0.08f, 0.09f), MatS("Rest_Vase", new Color(0.9f, 0.93f, 0.95f), 0.9f));
        var white = Mat("Rest_Flower_White", new Color(0.99f, 0.98f, 0.96f));
        var pink = Mat("Rest_Flower_Pink", new Color(0.98f, 0.7f, 0.76f));
        var leaf = Mat("Leaf", new Color(0.3f, 0.58f, 0.3f));
        for (int i = 0; i < 5; i++)
        {
            float a = (i * 72f + seed * 15f) * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Cos(a) * 0.06f, 0.2f + (i % 2) * 0.04f, Mathf.Sin(a) * 0.06f);
            Part(g, PrimitiveType.Sphere, p, Vector3.one * 0.08f, (i + seed) % 3 == 0 ? pink : white);
            Part(g, PrimitiveType.Sphere, p * 0.8f + Vector3.down * 0.05f, new Vector3(0.06f, 0.03f, 0.04f), leaf);
        }
    }

    // الغرض: فانوس رمضان معلّق.
    static void Lantern(Transform parent, Vector3 top, float hang, int seed)
    {
        var g = new GameObject("Lantern"); g.transform.SetParent(parent, true); g.transform.position = top;
        var gold = MatS("Rest_Lantern_Gold", new Color(0.85f, 0.64f, 0.25f), 0.85f);
        Color[] cs = { new Color(1f, 0.75f, 0.35f), new Color(0.95f, 0.4f, 0.4f), new Color(0.45f, 0.75f, 1f) };
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, -hang / 2f, 0f), new Vector3(0.008f, hang / 2f, 0.008f), Mat("Wire", new Color(0.15f, 0.15f, 0.15f)));
        float y = -hang - 0.2f;
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, y, 0f), new Vector3(0.16f, 0.16f, 0.16f), MatGlow("Rest_Lantern_Glow" + seed % 3, cs[seed % 3], 1.8f));
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, y + 0.18f, 0f), new Vector3(0.2f, 0.025f, 0.2f), gold);
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, y - 0.18f, 0f), new Vector3(0.2f, 0.025f, 0.2f), gold);
        Part(g, PrimitiveType.Sphere, new Vector3(0f, y + 0.24f, 0f), new Vector3(0.14f, 0.1f, 0.14f), gold);
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f * Mathf.Deg2Rad;
            Part(g, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.082f, y, Mathf.Sin(a) * 0.082f), new Vector3(0.015f, 0.34f, 0.015f), gold);
        }
    }

    // الغرض: أعلام مثلثات ملوّنة على حبل.
    static void Bunting(GameObject root, Vector3 a, Vector3 b)
    {
        var g = new GameObject("Bunting"); g.transform.SetParent(root.transform);
        Color[] cs = { new Color(0.95f, 0.45f, 0.5f), Mustard, McmTeal, new Color(0.98f, 0.96f, 0.92f) };
        int n = Mathf.RoundToInt(Vector3.Distance(a, b) / 0.35f);
        var wire = Mat("Wire", new Color(0.15f, 0.15f, 0.15f));
        var mid = (a + b) / 2f + Vector3.down * 0.1f;
        Part(g, PrimitiveType.Cube, mid, new Vector3(Vector3.Distance(a, b), 0.008f, 0.008f), wire);
        for (int i = 0; i < n; i++)
        {
            float t = (i + 0.5f) / n;
            Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * (0.1f + 0.08f);
            var f = Part(g, PrimitiveType.Cube, p, new Vector3(0.18f, 0.18f, 0.01f), Mat("Rest_Flag" + i % cs.Length, cs[i % cs.Length]));
            f.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }

    // الغرض: كاميرا تصوير تلفزيون على ستاند.
    static void TvCamera(Transform parent, Vector3 bottom, float yaw)
    {
        var g = new GameObject("TV_Camera"); g.transform.SetParent(parent, true); g.transform.position = bottom;
        g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var black = MatS("Rest_TV_Black", new Color(0.08f, 0.08f, 0.09f), 0.6f);
        for (int i = 0; i < 3; i++)
        {
            float a = i * 120f * Mathf.Deg2Rad;
            var leg = Part(g, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 0.22f, 0.6f, Mathf.Sin(a) * 0.22f), new Vector3(0.03f, 0.62f, 0.03f), black);
            leg.transform.localRotation = Quaternion.Euler(Mathf.Sin(a) * -18f, 0f, Mathf.Cos(a) * 18f);
        }
        Part(g, PrimitiveType.Cube, new Vector3(0f, 1.32f, 0f), new Vector3(0.28f, 0.3f, 0.55f), black);
        var lens = Part(g, PrimitiveType.Cylinder, new Vector3(0f, 1.34f, 0.36f), new Vector3(0.18f, 0.1f, 0.18f), black);
        lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Part(g, PrimitiveType.Sphere, new Vector3(0.1f, 1.5f, 0.2f), Vector3.one * 0.05f, MatGlow("Rest_Rec", new Color(1f, 0.15f, 0.1f), 3f));
    }

    // الغرض: إضاءة تصوير (سوفت بوكس).
    static void SoftBox(Transform parent, Vector3 bottom, float yaw)
    {
        var g = new GameObject("SoftBox"); g.transform.SetParent(parent, true); g.transform.position = bottom;
        g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var black = MatS("Rest_TV_Black", new Color(0.08f, 0.08f, 0.09f), 0.6f);
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.85f, 0f), new Vector3(0.03f, 0.85f, 0.03f), black);
        Part(g, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.5f, 0.02f, 0.5f), black);
        Part(g, PrimitiveType.Cube, new Vector3(0f, 1.8f, 0f), new Vector3(0.6f, 0.45f, 0.2f), black);
        Part(g, PrimitiveType.Cube, new Vector3(0f, 1.8f, 0.105f), new Vector3(0.54f, 0.4f, 0.01f), MatGlow("Rest_SoftBox", new Color(1f, 0.97f, 0.9f), 1.5f));
    }

    // الغرض: مقلاة البطاطس.
    static void FryerTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "Fryer", pos);
        var g = new GameObject("FryerBody");
        g.transform.SetParent(t.transform, false);
        g.transform.localRotation = Quaternion.Euler(0f, face, 0f);
        var steel = MatS("Fryer_Steel", new Color(0.8f, 0.82f, 0.85f), 0.85f);
        var dark = MatS("Fryer_Dark", new Color(0.12f, 0.12f, 0.13f), 0.5f);
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), new Vector3(0.96f, 0.84f, 0.94f), steel);
        Part(g, PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.475f), new Vector3(0.8f, 0.5f, 0.02f), dark).name = "Fryer_Door";
        for (int i = 0; i < 2; i++)
            Part(g, PrimitiveType.Cylinder, new Vector3(-0.2f + i * 0.4f, 0.76f, 0.49f), new Vector3(0.06f, 0.015f, 0.06f), dark).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var oil = Part(g, PrimitiveType.Cube, new Vector3(0f, CounterH - 0.03f, -0.02f), new Vector3(0.8f, 0.03f, 0.66f), MatGlow("Fryer_Oil", new Color(0.95f, 0.7f, 0.25f), 0.6f));
        oil.name = "Oil";
        Part(g, PrimitiveType.Cube, new Vector3(0f, CounterH, 0.36f), new Vector3(0.96f, 0.04f, 0.2f), steel);
        Part(g, PrimitiveType.Cube, new Vector3(0f, CounterH, -0.4f), new Vector3(0.96f, 0.04f, 0.14f), steel);
        Part(g, PrimitiveType.Cube, new Vector3(0f, CounterH, -0.02f), new Vector3(0.04f, 0.04f, 0.66f), steel);
        foreach (float bx in new[] { -0.22f, 0.22f })
        {
            Part(g, PrimitiveType.Cube, new Vector3(bx, CounterH + 0.01f, -0.02f), new Vector3(0.32f, 0.02f, 0.5f), MatS("Fryer_Basket", new Color(0.6f, 0.62f, 0.65f), 0.7f));
            var h = Part(g, PrimitiveType.Cube, new Vector3(bx, CounterH + 0.08f, 0.32f), new Vector3(0.03f, 0.03f, 0.22f), dark);
            h.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
        }
        var fr = t.AddComponent<Fryer>();
        fr.topExtra = 0.02f;
        fr.coals = oil.GetComponent<Renderer>();
        fr.cookTime = 6f;
        fr.burnTime = 9f;
        fr.hot = new Color(1f, 0.75f, 0.25f) * 0.7f;
        fr.idle = new Color(0.5f, 0.34f, 0.1f);
    }

    // الغرض: تُرسَم صورة بلاط أرضية المطعم (أبيض ورمادي مثل الشطرنج).
    static Texture2D ProTileTex()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        Color a = new Color(0.9f, 0.9f, 0.88f), b = new Color(0.62f, 0.64f, 0.66f), grout = new Color(0.5f, 0.5f, 0.5f);
        for (int x = 0; x < 64; x++)
            for (int y = 0; y < 64; y++)
            {
                bool line = x % 32 == 0 || y % 32 == 0;
                bool odd = (x / 32 + y / 32) % 2 == 1;
                tex.SetPixel(x, y, line ? grout : (odd ? b : a));
            }
        tex.Apply();
        return tex;
    }

    // ===== شخصيات جديدة (راس كبير ووجه واضح) =====

    // الغرض: شكل الشخصية: الألوان ونوع الشعر والإكسسوار.
    class ChibiLook
    {
        public Color skin = new Color(0.98f, 0.82f, 0.7f), hair = new Color(0.29f, 0.17f, 0.14f), shirt = Color.white, pants = new Color(0.25f, 0.3f, 0.45f), shoes = new Color(0.95f, 0.95f, 0.95f), hat = Color.white;
        public int hairStyle; // 0 قصير، 1 طويل، 2 كعكة، 3 ضفيرتين، 4 طاقية صوف، 5 كاب
        public bool skirt, mustache, apron;
        public float scale = 1f;
        public ChibiLook(Color shirt, Color pants, Color hair, int style) { this.shirt = shirt; this.pants = pants; this.hair = hair; hairStyle = style; }
    }

    static Color HexC(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

    static readonly Color HairBrown = new Color(0.29f, 0.17f, 0.14f), HairBlack = new Color(0.12f, 0.1f, 0.1f), HairGrey = new Color(0.82f, 0.8f, 0.78f), HairBlond = new Color(0.9f, 0.76f, 0.46f), HairAuburn = new Color(0.55f, 0.27f, 0.17f);

    // الغرض: أشكال العائلة والزباين.
    static ChibiLook LookMom() { return new ChibiLook(HexC("E86F8E"), HexC("6B4E71"), HairBrown, 1) { skirt = true }; }
    static ChibiLook LookDad() { return new ChibiLook(HexC("5C8FD6"), HexC("3B3F4C"), HairBlack, 0) { mustache = true, scale = 1.06f }; }
    static ChibiLook LookSister() { return new ChibiLook(HexC("F6C945"), HexC("E9E4DA"), HairBrown, 3) { scale = 0.85f, skirt = true }; }
    static ChibiLook LookGrandma() { return new ChibiLook(HexC("9C7BC8"), HexC("7C6A8E"), HairGrey, 2) { scale = 1.0f, skirt = true }; }
    static ChibiLook LookSara() { return new ChibiLook(HexC("6CC3A0"), HexC("4A5A7A"), HairBlack, 1) { scale = 0.86f }; }
    static ChibiLook LookLulu() { return new ChibiLook(HexC("F29A5E"), HexC("8A6A4F"), HairAuburn, 4) { scale = 0.86f, hat = HexC("F4E3C9") }; }

    static ChibiLook[] CustomerLooks()
    {
        return new[]
        {
            new ChibiLook(HexC("4F86C6"), HexC("2E3E5C"), HairBlack, 5) { hat = HexC("E8505B") },
            new ChibiLook(HexC("F2C14E"), HexC("F4EFE6"), HairBlond, 1) { skirt = true },
            new ChibiLook(HexC("78B86E"), HexC("4D4D4D"), HairBrown, 0),
            new ChibiLook(HexC("C77DD1"), HexC("3D3A55"), HairBlack, 3) { skirt = true },
            new ChibiLook(HexC("E57B4E"), HexC("2F4A3A"), HairAuburn, 4) { hat = HexC("3E7CB1") },
            new ChibiLook(HexC("F4F1EA"), HexC("6E8FB3"), HairGrey, 2) { skirt = true },
            new ChibiLook(HexC("3FA7A0"), HexC("D9C9A8"), HairBrown, 0) { mustache = true },
            new ChibiLook(HexC("F08BA8"), HexC("5A4A6A"), HairBrown, 1),
        };
    }

    // الغرض: تُبنى شخصية بالكامل من أشكال بسيطة، وتاخذ حركتها من ChibiAnim.
    static GameObject Chibi(Transform parent, string name, Vector3 floorPos, float yaw, ChibiLook L, ChibiAnim.Mode mode)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, true);
        root.transform.position = floorPos + (mode == ChibiAnim.Mode.Sit ? Vector3.up * 0.08f : Vector3.zero);
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        root.transform.localScale = Vector3.one * L.scale;
        string k(Color c) => ColorUtility.ToHtmlStringRGB(c);
        var skin = MatS("Chibi_Skin_" + k(L.skin), L.skin, 0.35f);
        var hair = MatS("Chibi_Hair_" + k(L.hair), L.hair, 0.5f);
        var shirt = MatS("Chibi_Cloth_" + k(L.shirt), L.shirt, 0.3f);
        var pants = MatS("Chibi_Cloth_" + k(L.pants), L.pants, 0.3f);
        var shoe = MatS("Chibi_Shoe_" + k(L.shoes), L.shoes, 0.5f);
        var eye = MatS("Chibi_Eye", new Color(0.08f, 0.06f, 0.07f), 0.9f);
        var shine = MatGlow("Chibi_EyeShine", Color.white, 0.6f);
        var blush = Mat("Chibi_Blush", new Color(1f, 0.55f, 0.6f));
        var mouth = Mat("Chibi_Mouth", new Color(0.55f, 0.18f, 0.2f));

        // الوسط والرجلين
        var hips = new GameObject("Hips"); hips.transform.SetParent(root.transform, false); hips.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        Part(hips, PrimitiveType.Sphere, new Vector3(0f, 0.03f, 0f), new Vector3(0.34f, 0.2f, 0.27f), pants).name = "Pants_Hips";
        if (L.skirt) Part(hips, PrimitiveType.Cylinder, new Vector3(0f, -0.04f, 0f), new Vector3(0.42f, 0.08f, 0.36f), pants).name = "Pants_Skirt";
        Transform[] legs = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var lg = new GameObject(i == 0 ? "Leg_L" : "Leg_R"); lg.transform.SetParent(hips.transform, false);
            lg.transform.localPosition = new Vector3(i == 0 ? -0.09f : 0.09f, 0f, 0f);
            Part(lg, PrimitiveType.Capsule, new Vector3(0f, -0.2f, 0f), new Vector3(0.12f, 0.13f, 0.12f), L.skirt ? skin : pants).name = L.skirt ? "Leg" : "Pants_Leg";
            Part(lg, PrimitiveType.Sphere, new Vector3(0f, -0.38f, 0.04f), new Vector3(0.15f, 0.09f, 0.21f), shoe);
            legs[i] = lg.transform;
        }

        // الجسم واليدين
        var body = new GameObject("Body"); body.transform.SetParent(root.transform, false); body.transform.localPosition = new Vector3(0f, 0.46f, 0f);
        Part(body, PrimitiveType.Capsule, new Vector3(0f, 0.17f, 0f), new Vector3(0.36f, 0.21f, 0.28f), shirt).name = "Coat_Body";
        Transform[] arms = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var ar = new GameObject(i == 0 ? "Arm_L" : "Arm_R"); ar.transform.SetParent(body.transform, false);
            ar.transform.localPosition = new Vector3(i == 0 ? -0.2f : 0.2f, 0.3f, 0f);
            Part(ar, PrimitiveType.Capsule, new Vector3(0f, -0.12f, 0f), new Vector3(0.1f, 0.12f, 0.1f), shirt).name = "Coat_Arm";
            Part(ar, PrimitiveType.Sphere, new Vector3(0f, -0.26f, 0f), Vector3.one * 0.09f, skin);
            arms[i] = ar.transform;
        }

        // الراس والوجه
        var head = new GameObject("Head"); head.transform.SetParent(body.transform, false); head.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        float hy = 0.24f;
        Part(head, PrimitiveType.Sphere, new Vector3(0f, hy, 0f), new Vector3(0.5f, 0.48f, 0.48f), skin);
        foreach (int sx in new[] { -1, 1 })
        {
            Part(head, PrimitiveType.Sphere, new Vector3(sx * 0.095f, hy - 0.02f, 0.205f), new Vector3(0.085f, 0.11f, 0.05f), eye).name = "Eye";
            Part(head, PrimitiveType.Sphere, new Vector3(sx * 0.095f + 0.02f, hy + 0.01f, 0.228f), Vector3.one * 0.035f, shine);
            var b = Part(head, PrimitiveType.Sphere, new Vector3(sx * 0.155f, hy - 0.08f, 0.172f), new Vector3(0.09f, 0.045f, 0.03f), blush);
            b.transform.localRotation = Quaternion.Euler(0f, sx * 40f, 0f);
        }
        Part(head, PrimitiveType.Sphere, new Vector3(0f, hy - 0.1f, 0.216f), new Vector3(0.055f, 0.022f, 0.03f), mouth);
        if (L.mustache) Part(head, PrimitiveType.Sphere, new Vector3(0f, hy - 0.065f, 0.225f), new Vector3(0.11f, 0.03f, 0.035f), hair);

        // الشعر
        if (L.hairStyle == 4 || L.hairStyle == 5)
        {
            var hatM = MatS("Chibi_Hat_" + k(L.hat), L.hat, 0.35f);
            Part(head, PrimitiveType.Sphere, new Vector3(0f, hy + 0.03f, -0.07f), new Vector3(0.53f, 0.48f, 0.48f), hair);
            if (L.hairStyle == 4)
            {
                Part(head, PrimitiveType.Sphere, new Vector3(0f, hy + 0.1f, -0.03f), new Vector3(0.56f, 0.42f, 0.53f), hatM);
                Part(head, PrimitiveType.Cylinder, new Vector3(0f, hy + 0.07f, 0f), new Vector3(0.55f, 0.03f, 0.52f), hatM);
                Part(head, PrimitiveType.Sphere, new Vector3(0f, hy + 0.32f, -0.03f), Vector3.one * 0.11f, hatM);
            }
            else
            {
                Part(head, PrimitiveType.Sphere, new Vector3(0f, hy + 0.12f, -0.03f), new Vector3(0.54f, 0.36f, 0.52f), hatM);
                Part(head, PrimitiveType.Cube, new Vector3(0f, hy + 0.11f, 0.25f), new Vector3(0.36f, 0.025f, 0.2f), hatM);
            }
        }
        else
        {
            Part(head, PrimitiveType.Sphere, new Vector3(0f, hy + 0.04f, -0.06f), new Vector3(0.54f, 0.5f, 0.5f), hair).name = "Hair_Back";
            Part(head, PrimitiveType.Sphere, new Vector3(0f, hy + 0.16f, 0.09f), new Vector3(0.48f, 0.16f, 0.32f), hair).name = "Hair_Bangs";
            if (L.hairStyle == 1)
            {
                Part(head, PrimitiveType.Sphere, new Vector3(0f, hy - 0.12f, -0.13f), new Vector3(0.5f, 0.44f, 0.3f), hair);
                foreach (int sx in new[] { -1, 1 })
                    Part(head, PrimitiveType.Sphere, new Vector3(sx * 0.24f, hy - 0.1f, 0f), new Vector3(0.12f, 0.32f, 0.16f), hair);
            }
            else if (L.hairStyle == 2)
                Part(head, PrimitiveType.Sphere, new Vector3(0f, hy + 0.3f, -0.1f), Vector3.one * 0.2f, hair);
            else if (L.hairStyle == 6)
            {
                Part(head, PrimitiveType.Sphere, new Vector3(0f, hy - 0.06f, -0.12f), new Vector3(0.54f, 0.32f, 0.32f), hair).name = "Hair_BobBack";
                foreach (int sx in new[] { -1, 1 })
                    Part(head, PrimitiveType.Sphere, new Vector3(sx * 0.235f, hy - 0.06f, 0.02f), new Vector3(0.14f, 0.26f, 0.22f), hair).name = "Hair_BobSide";
            }
            else if (L.hairStyle == 3)
                foreach (int sx in new[] { -1, 1 })
                {
                    Part(head, PrimitiveType.Sphere, new Vector3(sx * 0.3f, hy - 0.08f, -0.05f), new Vector3(0.16f, 0.26f, 0.16f), hair).name = "Hair_Tail";
                    Part(head, PrimitiveType.Sphere, new Vector3(sx * 0.27f, hy + 0.04f, -0.05f), Vector3.one * 0.07f, MatS("Chibi_Tie", new Color(0.95f, 0.35f, 0.45f), 0.5f)).name = "Bow_Tie";
                }
        }

        foreach (var c in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var an = root.AddComponent<ChibiAnim>();
        an.mode = mode;
        an.body = body.transform; an.head = head.transform;
        an.legL = legs[0]; an.legR = legs[1]; an.armL = arms[0]; an.armR = arms[1];
        return root;
    }

    // ===== زينة الحفلات =====

    static readonly Color[] PartyCols = { new Color(0.95f, 0.45f, 0.55f), new Color(0.98f, 0.8f, 0.3f), new Color(0.4f, 0.75f, 0.95f), new Color(0.55f, 0.85f, 0.55f), new Color(0.75f, 0.55f, 0.95f) };

    // الغرض: طاقية حفلة مخروطية فوق راس الشخصية (تطلع بس في الحفلات).
    static void PartyHat(GameObject person, int seed)
    {
        var head = person.transform.Find("Body/Head");
        if (head == null) return;
        var h = new GameObject("PartyHat"); h.transform.SetParent(head, false);
        h.transform.localPosition = new Vector3(0.04f, 0.5f, -0.02f);
        h.transform.localRotation = Quaternion.Euler(-8f, 0f, -14f + (seed % 3) * 9f);
        var a = MatS("Party_Hat_" + seed % PartyCols.Length, PartyCols[seed % PartyCols.Length], 0.5f);
        var b = Mat("Party_Hat_Stripe", new Color(0.99f, 0.97f, 0.92f));
        for (int i = 0; i < 6; i++)
        {
            float r = 0.2f * (1f - i / 6f);
            Part(h, PrimitiveType.Cylinder, new Vector3(0f, i * 0.045f, 0f), new Vector3(r, 0.024f, r), i % 2 == 0 ? a : b);
        }
        Part(h, PrimitiveType.Sphere, new Vector3(0f, 0.29f, 0f), Vector3.one * 0.07f, b);
    }

    // الغرض: كيكة عيد ميلاد بشموع منوّرة.
    static void BirthdayCake(Transform parent, Vector3 bottom)
    {
        var cake = new GameObject("Cake"); cake.transform.SetParent(parent, true); cake.transform.position = bottom;
        Part(cake, PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(0.42f, 0.01f, 0.42f), Mat("Cake_Plate", new Color(0.97f, 0.97f, 0.97f)));
        Part(cake, PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.32f, 0.09f, 0.32f), MatS("Cake_Pink", new Color(0.97f, 0.72f, 0.8f), 0.4f));
        Part(cake, PrimitiveType.Cylinder, new Vector3(0f, 0.2f, 0f), new Vector3(0.24f, 0.06f, 0.24f), MatS("Cake_Cream", new Color(0.99f, 0.96f, 0.9f), 0.4f));
        for (int i = 0; i < 8; i++) { float an = i * 45f * Mathf.Deg2Rad; Part(cake, PrimitiveType.Sphere, new Vector3(Mathf.Cos(an) * 0.14f, 0.27f, Mathf.Sin(an) * 0.14f), Vector3.one * 0.035f, MatS("Cake_Berry", new Color(0.85f, 0.2f, 0.3f), 0.6f)); }
        for (int i = 0; i < 3; i++)
        {
            Part(cake, PrimitiveType.Cylinder, new Vector3(-0.05f + i * 0.05f, 0.31f, 0f), new Vector3(0.012f, 0.04f, 0.012f), Mat("Candle", new Color(0.6f, 0.8f, 0.95f)));
            Part(cake, PrimitiveType.Sphere, new Vector3(-0.05f + i * 0.05f, 0.37f, 0f), new Vector3(0.02f, 0.035f, 0.02f), MatGlow("Candle_Flame", new Color(1f, 0.75f, 0.3f), 2.5f));
        }
        var cl = new GameObject("Candle_Light").AddComponent<Light>(); cl.transform.SetParent(cake.transform, false); cl.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        cl.type = LightType.Point; cl.color = new Color(1f, 0.75f, 0.45f); cl.range = 2.5f; cl.intensity = 1.5f;
    }

    // الغرض: علبة هدية بشريطة.
    static void GiftBox(Transform parent, Vector3 bottom, float size, int seed)
    {
        var g = new GameObject("Gift"); g.transform.SetParent(parent, true); g.transform.position = bottom;
        g.transform.rotation = Quaternion.Euler(0f, seed * 23f, 0f);
        var box = MatS("Gift_" + seed % PartyCols.Length, PartyCols[seed % PartyCols.Length], 0.45f);
        var rib = MatS("Gift_Ribbon", new Color(0.99f, 0.97f, 0.92f), 0.6f);
        Part(g, PrimitiveType.Cube, new Vector3(0f, size / 2f, 0f), Vector3.one * size, box);
        Part(g, PrimitiveType.Cube, new Vector3(0f, size / 2f, 0f), new Vector3(size * 1.02f, size * 1.02f, size * 0.18f), rib);
        Part(g, PrimitiveType.Cube, new Vector3(0f, size / 2f, 0f), new Vector3(size * 0.18f, size * 1.02f, size * 1.02f), rib);
        foreach (int sx in new[] { -1, 1 })
            Part(g, PrimitiveType.Sphere, new Vector3(sx * size * 0.15f, size + 0.03f, 0f), new Vector3(size * 0.32f, size * 0.18f, size * 0.14f), rib);
    }

    // الغرض: قصاصات ملوّنة (كونفيتي) مبعثرة على سطح.
    static void Confetti(Transform parent, Vector3 center, Vector2 area, float y, int count, int seed)
    {
        var g = new GameObject("Confetti"); g.transform.SetParent(parent, true);
        var rnd = new System.Random(seed);
        for (int i = 0; i < count; i++)
        {
            float x = (float)(rnd.NextDouble() - 0.5) * area.x, z = (float)(rnd.NextDouble() - 0.5) * area.y;
            var c = Part(g, PrimitiveType.Cube, center + new Vector3(x, y + 0.004f, z), new Vector3(0.05f, 0.006f, 0.035f), Mat("Confetti_" + i % PartyCols.Length, PartyCols[i % PartyCols.Length]));
            c.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 180f, 0f);
        }
    }

    // الغرض: زينة عيد ميلاد الأم في مطبخ البيت (تطلع في المرحلة 4 بس).
    static void HomeParty(Transform table, Vector3 tc)
    {
        var g = new GameObject("Deco_Party"); g.transform.SetParent(table, true);
        float z = Level1.Length / 2f;
        // لافتة فوق الشباك
        var ban = new GameObject("Party_Banner"); ban.transform.SetParent(g.transform, true);
        Vector3 bc = tc + new Vector3(0f, 2.0f, 1.08f);
        Block(ban, "Banner_Cloth", bc, new Vector3(2.3f, 0.34f, 0.02f), Mat("Party_Banner", new Color(0.99f, 0.95f, 0.88f)), false);
        Label3D(ban, "HAPPY BIRTHDAY NINA!", bc + new Vector3(0f, 0f, -0.02f), 0.032f, new Color(0.85f, 0.25f, 0.4f));
        var pole = MatS("Party_Pole", new Color(0.85f, 0.7f, 0.45f), 0.4f);
        foreach (int sx in new[] { -1, 1 })
            Part(ban, PrimitiveType.Cylinder, new Vector3(bc.x + sx * 1.18f, 1.08f, bc.z), new Vector3(0.04f, 1.08f, 0.04f), pole);
        Bunting(g, new Vector3(-4.6f, 2.62f, z - 0.45f), new Vector3(-1.4f, 2.62f, z - 0.45f));
        Bunting(g, new Vector3(1.4f, 2.62f, z - 0.45f), new Vector3(4.6f, 2.62f, z - 0.45f));
        StringLights(g, new Vector3(-1.3f, 2.25f, z - 0.12f), new Vector3(1.3f, 2.25f, z - 0.12f), 0.08f, 1);
        // بالونات
        Balloons(g.transform, tc + new Vector3(1.55f, 0f, 0.55f), 0);
        Balloons(g.transform, tc + new Vector3(-1.6f, 0f, 0.6f), 1);
        Balloons(g.transform, new Vector3(-6.0f, 0f, 1.6f), 2);
        Balloons(g.transform, new Vector3(6.3f, 0f, 1.7f), 0);
        Balloons(g.transform, new Vector3(-6.2f, 0f, -1.6f), 1);
        // الكيكة والهدايا والكونفيتي
        var cakeHolder = new GameObject("Party_Cake"); cakeHolder.transform.SetParent(g.transform, true);
        BirthdayCake(cakeHolder.transform, tc + new Vector3(-0.15f, 0.77f, -0.05f));
        GiftBox(g.transform, tc + new Vector3(0.55f, 0f, -0.95f), 0.32f, 0);
        GiftBox(g.transform, tc + new Vector3(0.05f, 0f, -1.0f), 0.24f, 1);
        GiftBox(g.transform, tc + new Vector3(0.95f, 0.32f, -0.95f), 0.18f, 2);
        GiftBox(g.transform, tc + new Vector3(-0.55f, 0.77f, 0.3f), 0.14f, 3);
        Confetti(g.transform, tc, new Vector2(1.7f, 0.9f), 0.765f, 40, 3);
        Confetti(g.transform, tc + new Vector3(0f, 0f, -0.4f), new Vector2(3.2f, 2.2f), 0f, 60, 7);
    }

    // ===== محطات الكيكة =====

    // الغرض: وعاء الخلط على الكاونتر.
    static void MixTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "MixingBowl", pos);
        CounterBody(t, face, Walnut, CounterCream);
        float y = CounterH;
        var bowl = MatS("Bowl_Mint", new Color(0.62f, 0.85f, 0.8f), 0.7f);
        Part(t, PrimitiveType.Cylinder, new Vector3(0f, y + 0.02f, 0f), new Vector3(0.36f, 0.02f, 0.36f), bowl);
        Part(t, PrimitiveType.Sphere, new Vector3(0f, y + 0.1f, 0f), new Vector3(0.5f, 0.24f, 0.5f), bowl);
        Part(t, PrimitiveType.Cylinder, new Vector3(0f, y + 0.2f, 0f), new Vector3(0.44f, 0.01f, 0.44f), Mat("Bowl_Inside", new Color(0.92f, 0.96f, 0.95f)));
        var ff = Part(t, PrimitiveType.Sphere, new Vector3(-0.08f, y + 0.21f, 0.02f), new Vector3(0.22f, 0.06f, 0.2f), ItemMat(Ingredient.Flour)); ff.name = "Fill_Flour";
        var fe = new GameObject("Fill_Egg"); fe.transform.SetParent(t.transform, false);
        Part(fe, PrimitiveType.Sphere, new Vector3(0.08f, y + 0.22f, -0.04f), new Vector3(0.1f, 0.03f, 0.1f), Mat("Egg_White", new Color(0.99f, 0.99f, 0.97f)));
        Part(fe, PrimitiveType.Sphere, new Vector3(0.08f, y + 0.235f, -0.04f), new Vector3(0.05f, 0.025f, 0.05f), Mat("Egg_Yolk", new Color(1f, 0.75f, 0.2f)));
        var fm = Part(t, PrimitiveType.Cylinder, new Vector3(0.05f, y + 0.205f, 0.08f), new Vector3(0.16f, 0.006f, 0.16f), ItemMat(Ingredient.Milk)); fm.name = "Fill_Milk";
        var fb = Part(t, PrimitiveType.Cylinder, new Vector3(0f, y + 0.215f, 0f), new Vector3(0.42f, 0.012f, 0.42f), ItemMat(Ingredient.Batter)); fb.name = "Fill_Batter";
        var sp = Part(t, PrimitiveType.Cube, new Vector3(0.22f, y + 0.28f, -0.1f), new Vector3(0.03f, 0.3f, 0.02f), MatS("Spoon_Wood", new Color(0.78f, 0.6f, 0.4f), 0.4f));
        sp.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
        var mb = t.AddComponent<MixingBowl>();
        mb.topExtra = 0.25f;
        mb.batterMat = ItemMat(Ingredient.Batter);
        mb.fillFlour = ff; mb.fillEgg = fe; mb.fillMilk = fm; mb.fillBatter = fb;
    }

    // الغرض: الفرن (يخبز خليط الكيكة).
    static void OvenTile(GameObject root, Vector3 pos, float face)
    {
        var t = Tile(root, "Oven", pos);
        OvenFront(t, face, Mathf.RoundToInt(pos.x));
        Renderer glow = null;
        foreach (var r in t.GetComponentsInChildren<Renderer>()) if (r.name == "Oven_Light") glow = r;
        var ov = t.AddComponent<Oven>();
        ov.topExtra = 0.02f;
        var og = t.transform.Find("Oven");
        if (og != null)
        {
            var hinge = new GameObject("OvenDoorHinge").transform;
            hinge.SetParent(og, false);
            hinge.localPosition = new Vector3(0f, 0.09f, 0.48f);
            var move = new List<Transform>();
            foreach (Transform c in og)
            {
                if (c == hinge || c.name == "Oven_Light" || c.name == "Cooktop") continue;
                if (c.localPosition.z > 0.46f && c.localPosition.y < 0.75f) move.Add(c);
            }
            foreach (var c in move) c.SetParent(hinge, true);
            var light = og.Find("Oven_Light");
            if (light != null) { light.localPosition = new Vector3(0f, 0.62f, -0.2f); light.localScale = new Vector3(0.6f, 0.04f, 0.5f); }
            // جسم الفرن مفتوح من قدام (عشان يبان اللي داخله لما ينفتح الباب)
            var shell = MatS("Oven_Shell", new Color(0.8f, 0.81f, 0.83f), 0.7f);
            var cavM = Mat("Oven_Cavity", new Color(0.16f, 0.13f, 0.12f));
            Part(og.gameObject, PrimitiveType.Cube, new Vector3(0f, CounterH - 0.025f, 0.01f), new Vector3(1f, 0.05f, 1f), Modern ? OakTopMat() : MatS("Counter_Top_Cream", CounterCream, 0.45f));
            foreach (int sx in new[] { -1, 1 })
                Part(og.gameObject, PrimitiveType.Cube, new Vector3(sx * 0.46f, (CounterH - 0.05f) / 2f, 0f), new Vector3(0.06f, CounterH - 0.05f, 0.94f), shell);
            Part(og.gameObject, PrimitiveType.Cube, new Vector3(0f, (CounterH - 0.05f) / 2f, -0.45f), new Vector3(0.94f, CounterH - 0.05f, 0.04f), cavM);
            Part(og.gameObject, PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), new Vector3(0.94f, 0.1f, 0.94f), shell);
            Part(og.gameObject, PrimitiveType.Cube, new Vector3(0f, 0.11f, -0.02f), new Vector3(0.86f, 0.02f, 0.86f), cavM);
            Part(og.gameObject, PrimitiveType.Cube, new Vector3(0f, 0.74f, -0.02f), new Vector3(0.86f, 0.02f, 0.86f), cavM);
            Part(og.gameObject, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0.0f), new Vector3(0.94f, 0.1f, 0.9f), shell);
            var rack = Part(og.gameObject, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0.1f), new Vector3(0.66f, 0.015f, 0.6f), MatS("Oven_Rack", new Color(0.7f, 0.72f, 0.75f), 0.8f));
            rack.name = "Oven_Rack";
            var ins = new GameObject("Oven_Inside").transform;
            ins.SetParent(og, false);
            ins.localPosition = new Vector3(0f, 0.26f, 0.12f);
            ov.door = hinge;
            ov.inside = ins;
        }
        ov.coals = glow;
        ov.cookTime = 7f;
        ov.burnTime = 10f;
        ov.hot = new Color(1f, 0.55f, 0.2f) * 0.9f;
        ov.idle = new Color(0.25f, 0.12f, 0.05f);
    }

    // الغرض: موديل الكيكة الجاهزة (يطلع على الصحن لما تكتمل وفي تذكرة الطلب).
    static GameObject CakeDishPrefab()
    {
        EnsureFolders();
        string path = Root + "/CakeDish.prefab";
        var tmp = new GameObject("CakeDish");
        BirthdayCake(tmp.transform, Vector3.zero);
        foreach (var l in tmp.GetComponentsInChildren<Light>()) Object.DestroyImmediate(l.gameObject);
        foreach (var c in tmp.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var pf = PrefabUtility.SaveAsPrefabAsset(tmp, path);
        Object.DestroyImmediate(tmp);
        return pf;
    }

    // الغرض: عربة أكل حلوة من برا (لمشهد الصباح): سقف مدوّر، مظلة مخططة، شباك تقديم، لوحة باسم نينا، وشريطة هدية.
    static void PrettyTruck(GameObject parent, Vector3 t0)
    {
        var g = new GameObject("Pretty_Truck"); g.transform.SetParent(parent.transform, true); g.transform.position = t0;
        var mint = MatS("PT_Mint", new Color(0.62f, 0.86f, 0.78f), 0.55f);
        var mintD = MatS("PT_MintDark", new Color(0.45f, 0.72f, 0.65f), 0.5f);
        var pink = MatS("PT_Pink", new Color(0.96f, 0.55f, 0.66f), 0.5f);
        var cream = MatS("PT_Cream", new Color(0.99f, 0.96f, 0.9f), 0.4f);
        var glass = MatS("PT_Glass", new Color(0.6f, 0.82f, 0.92f), 0.95f);
        var tire = MatS("PT_Tire", new Color(0.1f, 0.1f, 0.11f), 0.3f);
        var steel = MatS("PT_Steel", new Color(0.82f, 0.84f, 0.87f), 0.85f);
        var inside = Mat("PT_Inside", new Color(0.35f, 0.25f, 0.22f));
        var bow = MatS("PT_Bow", new Color(0.92f, 0.22f, 0.3f), 0.55f);
        var wood = MatS("PT_Wood", new Color(0.78f, 0.58f, 0.38f), 0.4f);
        var tr = g.transform;
        System.Func<string, Vector3, Vector3, Material, GameObject> P = (n, lp, sc, m) =>
        {
            var o = GameObject.CreatePrimitive(n.StartsWith("cyl") ? PrimitiveType.Cylinder : n.StartsWith("sph") ? PrimitiveType.Sphere : PrimitiveType.Cube);
            Object.DestroyImmediate(o.GetComponent<Collider>());
            o.name = n; o.transform.SetParent(tr, false); o.transform.localPosition = lp; o.transform.localScale = sc;
            o.GetComponent<Renderer>().sharedMaterial = m; return o;
        };
        // الجسم والسقف المدوّر
        P("box_Body", new Vector3(0.6f, 1.35f, 0f), new Vector3(3.8f, 1.9f, 2.0f), mint);
        var roof = P("cyl_Roof", new Vector3(0.6f, 2.3f, 0f), new Vector3(2.0f, 1.9f, 0.5f), mint);
        roof.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        roof.transform.localScale = new Vector3(0.5f, 1.9f, 2.0f);
        P("box_Skirt", new Vector3(0.6f, 0.5f, 0f), new Vector3(3.84f, 0.22f, 2.04f), pink);
        P("box_Stripe", new Vector3(0.6f, 0.92f, 0f), new Vector3(3.82f, 0.08f, 2.02f), cream);
        // المقصورة
        P("box_Cab", new Vector3(-1.95f, 1.05f, 0f), new Vector3(1.3f, 1.3f, 1.9f), mint);
        var cabTop = P("cyl_CabRoof", new Vector3(-1.95f, 1.7f, 0f), Vector3.one, mint);
        cabTop.transform.localRotation = Quaternion.Euler(0f, 0f, 90f); cabTop.transform.localScale = new Vector3(0.34f, 0.65f, 1.9f);
        P("box_Windshield", new Vector3(-2.61f, 1.35f, 0f), new Vector3(0.03f, 0.55f, 1.6f), glass);
        P("box_CabWindow", new Vector3(-1.95f, 1.35f, -0.96f), new Vector3(0.8f, 0.5f, 0.03f), glass);
        P("box_Hood", new Vector3(-2.75f, 0.75f, 0f), new Vector3(0.4f, 0.6f, 1.8f), mint);
        P("box_Bumper", new Vector3(-2.97f, 0.5f, 0f), new Vector3(0.1f, 0.16f, 2.0f), steel);
        P("box_Grille", new Vector3(-2.96f, 0.8f, 0f), new Vector3(0.04f, 0.28f, 0.8f), steel);
        foreach (int sz in new[] { -1, 1 })
        {
            P("sph_Headlight", new Vector3(-2.96f, 0.85f, sz * 0.7f), new Vector3(0.06f, 0.2f, 0.2f), MatGlow("PT_Headlight", new Color(1f, 0.95f, 0.8f), 1.2f));
            P("box_Mirror", new Vector3(-2.3f, 1.45f, sz * 1.06f), new Vector3(0.08f, 0.16f, 0.1f), mintD);
        }
        // الكفرات
        foreach (float wx in new[] { -1.9f, 1.6f })
            foreach (int sz in new[] { -1, 1 })
            {
                var w = P("cyl_Tire", new Vector3(wx, 0.38f, sz * 0.98f), new Vector3(0.76f, 0.1f, 0.76f), tire); w.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var h = P("cyl_Hub", new Vector3(wx, 0.38f, sz * 1.06f), new Vector3(0.36f, 0.03f, 0.36f), steel); h.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var a = P("cyl_Arch", new Vector3(wx, 0.6f, sz * 1.0f), new Vector3(0.9f, 0.04f, 0.9f), pink); a.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        // شباك التقديم والكاونتر
        P("box_WindowHole", new Vector3(0.9f, 1.5f, -1.0f), new Vector3(1.9f, 0.75f, 0.03f), inside);
        P("box_WindowFrame", new Vector3(0.9f, 1.9f, -1.02f), new Vector3(2.0f, 0.06f, 0.04f), cream);
        P("box_Counter", new Vector3(0.9f, 1.1f, -1.12f), new Vector3(2.1f, 0.06f, 0.26f), wood);
        P("cyl_Cup1", new Vector3(0.4f, 1.18f, -1.12f), new Vector3(0.09f, 0.06f, 0.09f), cream);
        P("cyl_Cup2", new Vector3(0.55f, 1.18f, -1.14f), new Vector3(0.09f, 0.06f, 0.09f), pink);
        P("sph_Plant", new Vector3(1.75f, 1.22f, -1.12f), new Vector3(0.2f, 0.18f, 0.2f), Mat("Leaf", new Color(0.3f, 0.58f, 0.3f)));
        P("cyl_Pot", new Vector3(1.75f, 1.16f, -1.12f), new Vector3(0.12f, 0.05f, 0.12f), Mat("Pot_Big", new Color(0.86f, 0.5f, 0.36f)));
        // مظلة مخططة
        for (int i = 0; i < 8; i++)
        {
            var st = P("box_Awning", new Vector3(-0.05f + i * 0.27f, 2.0f, -1.3f), new Vector3(0.27f, 0.03f, 0.62f), i % 2 == 0 ? pink : cream);
            st.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            var sc = P("sph_Scallop", new Vector3(-0.05f + i * 0.27f, 1.86f, -1.6f), new Vector3(0.27f, 0.1f, 0.06f), i % 2 == 0 ? pink : cream);
        }
        // اللوحة فوق
        P("box_SignBoard", new Vector3(0.6f, 2.35f, -1.03f), new Vector3(2.6f, 0.4f, 0.04f), cream);
        P("box_SignTrim", new Vector3(0.6f, 2.35f, -1.025f), new Vector3(2.7f, 0.46f, 0.03f), pink);
        Label3D(g, "NINA'S KITCHEN", t0 + new Vector3(0.6f, 2.35f, -1.07f), 0.055f, new Color(0.9f, 0.35f, 0.48f));
        // قلوب ونجوم على الجنب
        for (int i = 0; i < 3; i++)
            P("sph_Dot", new Vector3(2.15f, 0.75f + i * 0.0f, -0.7f + i * 0.7f), new Vector3(0.02f, 0.18f, 0.18f), i % 2 == 0 ? pink : cream).transform.localPosition = new Vector3(2.51f, 1.4f, -0.6f + i * 0.6f);
        // منيو صغير جنب الشباك
        P("box_Menu", new Vector3(-0.55f, 1.45f, -1.02f), new Vector3(0.55f, 0.7f, 0.03f), Mat("Menu_Board", new Color(0.18f, 0.2f, 0.2f)));
        for (int i = 0; i < 3; i++) P("box_MenuLine", new Vector3(-0.55f, 1.65f - i * 0.18f, -1.04f), new Vector3(0.38f, 0.04f, 0.01f), Mat("Menu_Chalk", new Color(0.92f, 0.9f, 0.85f)));
        // أنوار صغيرة على المظلة
        StringLights(g, t0 + new Vector3(-0.15f, 1.83f, -1.66f), t0 + new Vector3(2.05f, 1.83f, -1.66f), 0.06f, 2);
        // شريطة الهدية
        P("box_RibbonA", new Vector3(0.6f, 2.56f, 0f), new Vector3(0.22f, 0.06f, 2.06f), bow);
        P("box_RibbonB", new Vector3(0.6f, 1.45f, 1.02f), new Vector3(0.22f, 2.2f, 0.02f), bow);
        foreach (int sx in new[] { -1, 1 })
        {
            var l = P("sph_BowLoop", new Vector3(0.6f + sx * 0.28f, 2.75f, 0f), new Vector3(0.5f, 0.3f, 0.22f), bow);
            l.transform.localRotation = Quaternion.Euler(0f, 0f, sx * -25f);
            var tail = P("box_BowTail", new Vector3(0.6f + sx * 0.18f, 2.55f, -0.15f), new Vector3(0.08f, 0.3f, 0.03f), bow);
            tail.transform.localRotation = Quaternion.Euler(0f, 0f, sx * 20f);
        }
        P("sph_BowKnot", new Vector3(0.6f, 2.73f, 0f), new Vector3(0.18f, 0.18f, 0.18f), bow);
    }
}
#endif



