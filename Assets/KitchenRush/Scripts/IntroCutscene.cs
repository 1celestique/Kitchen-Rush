using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// الغرض من الملف: تُعرَض قصة البداية مثل مشهد فيلم: الكاميرا تتحرك بين اللقطات بنعومة، وشريطين أسود فوق وتحت، والكلام تحت.

// الغرض: تُمثَّل مشهد القصة.
public class IntroCutscene : MonoBehaviour
{
    // الغرض: يُحفَظ سطر القصة (اللقطة والمتكلّم والكلام).
    [System.Serializable]
    public class Line
    {
        public int shot;
        public string speaker;

        // الغرض: يُنشأ سطر فارغ.
        [TextArea] public string text;
        public Line() { }

        // الغرض: يُنشأ سطر بقيمه.
        public Line(int s, string sp, string t) { shot = s; speaker = sp; text = t; }
    }

    public string nextScene = "level1";
    public Transform nina, granny, sketch;
    public Vector3 door;
    public string bookTitle = "Chapter 0  ·  The Dream";
    [Header("لقطات جاهزة (لو موجودة تُستخدم بدل اللقطات الثابتة)")]
    public Transform[] shotCams;
    [Header("رقم المرحلة اللي تبدأ بعد القصة (0 = يفتح nextScene)")]
    public int playLevelNumber = 0;
    [Header("نينا منسدحة على الكنبة")]
    public Vector3 seat = new Vector3(0.2f, 0.49f, 1.41f);
    public bool flipLying = false;
    public float bodyThickness = 0.09f;
    public float seatForward = -0.06f;
    Vector3 ninaCenter, headPos, handsPos, faceDir = Vector3.right;
    bool isLying;

    public Line[] story =
    {
        new Line(0, "", "Every evening, Nina stretched out on the couch with a warm cup of matcha and her sketchbook."),
        new Line(2, "Nina", "Mmm... matcha and drawing. My favorite part of the day."),
        new Line(1, "", "And every evening, she drew the same dream: a little restaurant of her very own."),
        new Line(1, "Nina", "Warm lights, cozy tables, the best food in town... I'll call it \"Nina's Kitchen\"."),
        new Line(3, "Grandma", "That's a lovely drawing, sweetheart. One day it will be real."),
        new Line(4, "Mom", "Ninaaa! Can you come help me cook dinner tonight?"),
        new Line(2, "Nina", "Coming, Mom! ...Maybe today is where it all starts."),
    };

    int Shots = 5;
    Camera cam;
    RenderTexture[] pics;
    bool UseShotCams { get { return shotCams != null && shotCams.Length > 0; } }

    Font font;
    RectTransform page;
    RawImage picture, bgImg;
    readonly System.Collections.Generic.List<RectTransform> bokeh = new System.Collections.Generic.List<RectTransform>();
    readonly System.Collections.Generic.List<float> bokehSeed = new System.Collections.Generic.List<float>();
    CanvasGroup pageGroup;
    Text storyText, nameText, titleText;
    Image fade;
    bool leaving;
    int shown = -1;
    float kbTime;
    Vector2 kbFrom, kbTo;
    // الكاميرا: وين واقفة ووين تطالع، وهل هي تتحرك للقطة الجاية
    Vector3 camPos, camLook;
    bool camMoving;
    RectTransform barTop, barBottom;
    Font hand, handSmall;

    // الغرض: تُجهَّز الشخصيات والواجهة وتُبدأ القصة.
    IEnumerator Start()
    {
        Time.timeScale = 1f;
        cam = Camera.main;
        KitchenAudio.Music("menu");
        BuildUI();

        yield return null;
        yield return null;
        yield return new WaitForSeconds(0.2f);
        Shots = UseShotCams ? shotCams.Length : 5;
        pics = new RenderTexture[Shots];
        if (!UseShotCams) yield return LayOnSofa();
        yield return new WaitForSeconds(0.1f);
        // نبدأ على اللقطة الأولى (المشهد حي، مو صور)
        if (cam != null)
        {
            ShotPose(0, out camPos, out camLook);
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.LookRotation(camLook - camPos);
        }
        yield return Run();
    }

    // الغرض: تُوضَع نينا مستلقية على الكنب.
    IEnumerator LayOnSofa()
    {
        ninaCenter = nina != null ? nina.position + Vector3.up * 0.6f : seat;
        if (nina == null) yield break;
        var ca = nina.GetComponentInChildren<ChibiAnim>();
        if (ca != null)
        {
            // نينا بالشكل الجديد: جالسة على الكنب وترسم بالدفتر اللي بحضنها
            ca.mode = ChibiAnim.Mode.Sit;
            ca.carry = true;
            float s = ca.transform.lossyScale.y;
            nina.rotation = Quaternion.Euler(0f, 180f, 0f);
            nina.position = new Vector3(seat.x, seat.y + 0.03f - 0.42f * s, seat.z - 0.02f);
            // موديل نينا الـ 3D جلستها غير، فكانت تغطس بالكنبة: نرفعها لين حوضها يكون فوق المقعد
            for (int i = 0; i < 4; i++) yield return null;
            Transform hip3d = null;
            foreach (var tr in nina.GetComponentsInChildren<Transform>(true)) if (tr.name.EndsWith("Hips")) { hip3d = tr; break; }
            // ارتفاع مخدة الكنبة الحقيقي (بعد ما صارت الكنبة الجديدة أطول من القديمة)
            float top = seat.y;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (r.name != "Seat_Cushion") continue;
                var sb = r.bounds;
                if (seat.x < sb.min.x - 0.1f || seat.x > sb.max.x + 0.1f || seat.z < sb.min.z - 0.15f || seat.z > sb.max.z + 0.15f) continue;
                top = Mathf.Max(top, sb.max.y);
            }
            if (hip3d != null) nina.position += Vector3.up * (top + 0.09f - hip3d.position.y);
            yield return null;
            Vector3 fwd = nina.forward;
            if (sketch != null)
            {
                sketch.position = nina.position + Vector3.up * (0.42f * s + 0.1f) + fwd * 0.32f * s;
                sketch.rotation = Quaternion.Euler(-25f, 180f, 0f);
            }
            ninaCenter = nina.position + Vector3.up * 0.75f * s;
            headPos = ca.head != null ? ca.head.position + Vector3.up * 0.24f * s : ninaCenter + Vector3.up * 0.4f;
            handsPos = sketch != null ? sketch.position : ninaCenter;
            faceDir = fwd;
            isLying = false;
            yield break;
        }
        var an = nina.GetComponentInChildren<Animator>();
        if (an == null || !an.isHuman) yield break;
        var head = an.GetBoneTransform(HumanBodyBones.Head);
        var hips = an.GetBoneTransform(HumanBodyBones.Hips);
        var fl = an.GetBoneTransform(HumanBodyBones.LeftFoot);
        var fr = an.GetBoneTransform(HumanBodyBones.RightFoot);
        if (head == null || hips == null || fl == null || fr == null) yield break;
        foreach (var sm in nina.GetComponentsInChildren<SkinnedMeshRenderer>()) sm.updateWhenOffscreen = true;
        yield return null;
        yield return null;
        Vector3 axis = head.position - (fl.position + fr.position) * 0.5f;
        axis.y = 0f;
        if (axis.magnitude > 0.6f)
        {
            Vector3 want = flipLying ? Vector3.left : Vector3.right;
            nina.RotateAround(hips.position, Vector3.up, Vector3.SignedAngle(axis, want, Vector3.up));
            yield return null;
        }
        var rs = nina.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) yield break;
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        bool lying = axis.magnitude > 0.6f;
        Vector3 target = lying ? new Vector3(seat.x, seat.y, seat.z) : new Vector3(b.center.x, b.min.y, b.center.z);
        float bottom = b.min.y;
        if (lying)
        {
            float low = float.MaxValue;
            foreach (var bone in new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
            {
                var t = an.GetBoneTransform(bone);
                if (t != null) low = Mathf.Min(low, t.position.y);
            }
            if (low < float.MaxValue) bottom = low - bodyThickness;
        }
        nina.position += new Vector3(target.x - b.center.x, target.y - bottom, target.z + seatForward - b.center.z);
        yield return null;
        b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        ninaCenter = b.center;
        headPos = head.position;
        isLying = lying;
        var hl = an.GetBoneTransform(HumanBodyBones.LeftHand);
        var hr = an.GetBoneTransform(HumanBodyBones.RightHand);
        if (lying && sketch != null && hl != null && hr != null)
        {
            Vector3 h = (hl.position + hr.position) * 0.5f;
            handsPos = h;
            faceDir = h - head.position; faceDir.y = 0f;
            faceDir = faceDir.sqrMagnitude > 0.0001f ? faceDir.normalized : Vector3.right;
            sketch.position = new Vector3(h.x, seat.y + 0.01f, Mathf.Lerp(h.z, seat.z, 0.3f) - 0.05f) + faceDir * 0.06f;
            sketch.rotation = Quaternion.Euler(0f, Mathf.Atan2(-faceDir.x, -faceDir.z) * Mathf.Rad2Deg, 0f);
        }
    }

    // الغرض: يُحدَّد موضع الكاميرا لكل لقطة.
    void ShotPose(int s, out Vector3 pos, out Vector3 look)
    {
        if (UseShotCams && shotCams[s] != null) { pos = shotCams[s].position; look = pos + shotCams[s].forward; return; }
        Vector3 c = ninaCenter;
        Vector3 n = nina != null ? nina.position : Vector3.zero;
        switch (s)
        {
            case 1:
                look = sketch != null ? sketch.position : n;
                pos = isLying ? look + faceDir * 0.12f + Vector3.up * 0.48f + Vector3.back * 0.06f : look + new Vector3(0.05f, 0.75f, -0.45f);
                break;
            case 2:
                if (isLying)
                {
                    look = Vector3.Lerp(c, headPos, 0.35f);
                    pos = look + new Vector3(0.15f, 0.45f, -1.75f);
                }
                else
                {
                    look = c + Vector3.up * 0.05f;
                    pos = c + new Vector3(0.55f, 0.55f, -1.7f);
                }
                break;
            case 3:
                if (granny != null)
                {
                    // نصوب على راسها الحقيقي (الموديل الـ 3D) عشان يبان وجهها مو بس شعرها
                    Transform gh = null;
                    foreach (var tr in granny.GetComponentsInChildren<Transform>()) if (tr.name.EndsWith(":Head")) { gh = tr; break; }
                    if (gh == null) foreach (var tr in granny.GetComponentsInChildren<Transform>()) if (tr.name == "Head") { gh = tr; break; }
                    Vector3 hd = gh != null ? gh.position : granny.position + Vector3.up * 0.95f;
                    look = hd + Vector3.down * 0.02f;
                    pos = hd + granny.forward * 1.75f + Vector3.down * 0.22f + Vector3.Cross(Vector3.up, granny.forward) * 0.4f;
                }
                else { look = n; pos = n + new Vector3(0f, 1.5f, -3f); }
                break;
            case 4:
                look = door;
                pos = c + new Vector3(0.9f, 0.75f, -1.9f);
                break;
            default:
                look = c + new Vector3(0f, -0.15f, -0.4f);
                pos = c + new Vector3(0.0f, 1.05f, -4.4f);
                break;
        }
    }

    // الجدة حركة جلوسها راسها منزل لتحت، فما يبان وجهها: نرفع راسها شوي (تطالع نينا)
    Transform grannyHead;
    bool grannyHeadLooked;
    void LateUpdate()
    {
        if (granny == null) return;
        if (!grannyHeadLooked)
        {
            grannyHeadLooked = true;
            foreach (var tr in granny.GetComponentsInChildren<Transform>()) if (tr.name.EndsWith(":Head")) { grannyHead = tr; break; }
        }
        if (grannyHead == null) { if (Time.frameCount % 30 == 0) grannyHeadLooked = false; return; }
        grannyHead.rotation = Quaternion.AngleAxis(-30f, granny.right) * grannyHead.rotation;
    }

    // الغرض: تُحرَّك الصورة حركة تقريب بطيئة.
    void Update()
    {
        var k = Keyboard.current;
        if (((k != null && k.escapeKey.wasPressedThisFrame) || Pad.Pause) && !leaving) StartCoroutine(Leave());

        if (hintLabel != null) hintLabel.text = Pad.Active ? "X  Next      ·      Options  Skip" : "Enter  Next      ·      Esc  Skip";
        // وهي واقفة على لقطة: تقرب شوي شوي (حركة سينمائية خفيفة)
        if (cam != null && shown >= 0 && !camMoving)
        {
            kbTime += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(kbTime / 10f));
            Vector3 dir = camLook - camPos;
            Vector3 side = Vector3.Cross(Vector3.up, dir.normalized);
            cam.transform.position = camPos + dir * (0.12f * t) + side * (Mathf.Sin(kbTime * 0.25f) * 0.04f * dir.magnitude);
            cam.transform.rotation = Quaternion.LookRotation(camLook - cam.transform.position);
        }
    }

    // الغرض: تُعرَض الجمل بالتتابع.
    IEnumerator Run()
    {
        titleText.text = bookTitle;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f) { fade.color = new Color(0, 0, 0, 1f - t); yield return null; }
        fade.color = new Color(0, 0, 0, 0);
        shown = 0; kbTime = 0f;

        foreach (var l in story)
        {
            if (leaving) yield break;
            if (l.shot != shown) yield return TurnPage(l.shot);
            if (l.speaker == "Mom") KitchenAudio.Play("ding", 0.6f);
            yield return Say(l);
        }
        if (!leaving) yield return Leave();
    }

    // الغرض: الكاميرا تمشي بنعومة للقطة الجديدة (مو قلب صفحة).
    IEnumerator TurnPage(int shot)
    {
        shot = Mathf.Clamp(shot, 0, Shots - 1);
        Vector3 toPos, toLook;
        ShotPose(shot, out toPos, out toLook);
        storyText.text = "";
        nameText.text = "";
        if (cam != null && shown >= 0)
        {
            camMoving = true;
            Vector3 fromPos = cam.transform.position, fromLook = cam.transform.position + cam.transform.forward * Vector3.Distance(camPos, camLook);
            float dur = 1.4f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / dur)
            {
                if (leaving) yield break;
                float e = t * t * (3f - 2f * t);
                Vector3 p = Vector3.Lerp(fromPos, toPos, e);
                // تطلع فوق شوي بالنص عشان الحركة تكون ناعمة وما تدخل بالأشياء
                p += Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.25f;
                cam.transform.position = p;
                cam.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(fromLook, toLook, e) - p);
                yield return null;
            }
            camMoving = false;
        }
        camPos = toPos; camLook = toLook;
        if (cam != null) { cam.transform.position = camPos; cam.transform.rotation = Quaternion.LookRotation(camLook - camPos); }
        shown = shot;
        kbTime = 0f;
    }

    // الغرض: تُكتَب الجملة حرفاً حرفاً.
    IEnumerator Say(Line l)
    {
        bool narrator = string.IsNullOrEmpty(l.speaker);
        nameText.text = narrator ? "" : l.speaker;
        nameText.color = SpeakerColor(l.speaker);
        storyText.fontStyle = FontStyle.Normal;
        storyText.font = narrator ? (handSmall != null ? handSmall : UIFonts.Story) : (hand != null ? hand : UIFonts.Body);
        storyText.fontSize = narrator ? 36 : 40;
        storyText.color = narrator ? new Color(0.79f, 0.82f, 1f) : new Color(1f, 0.984f, 0.91f);
        string full = narrator ? l.text : "“" + l.text + "”";
        // اللي تتكلم تتحرك شوي وهي تتكلم (عشان المشهد ما يكون جامد)
        if (!narrator) StartCoroutine(Talk(Speaker(l.speaker), 1.2f + full.Length * 0.025f));
        float chars = 0f;
        while (chars < full.Length)
        {
            if (leaving) yield break;
            chars += Time.deltaTime * 42f;
            if (Pressed()) chars = full.Length;
            storyText.text = full.Substring(0, Mathf.Min(full.Length, (int)chars));
            yield return null;
        }
        yield return null;
        float wait = 2.6f + full.Length * 0.03f;
        while (wait > 0f && !leaving)
        {
            if (Pressed()) break;
            wait -= Time.deltaTime;
            yield return null;
        }
    }

    // الغرض: نلقى الشخصية اللي تتكلم بالمشهد.
    Transform Speaker(string who)
    {
        if (who == "Nina") return nina;
        if (who == "Grandma" && granny != null) return granny;
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            if (t.parent != null && t.name.Contains(who) && (t.GetComponent<ChibiAnim>() != null || t.GetComponentInChildren<Animator>() != null)) return t;
        return null;
    }

    // الغرض: حركة كلام: تهز راسها/جسمها شوي وتلتفت يمين ويسار بخفة.
    IEnumerator Talk(Transform who, float dur)
    {
        if (who == null) yield break;
        Vector3 sc = who.localScale;
        Quaternion rot = who.localRotation;
        for (float t = 0f; t < dur && !leaving; t += Time.deltaTime)
        {
            float k = Mathf.Min(1f, t / 0.2f) * Mathf.Min(1f, (dur - t) / 0.3f);
            who.localScale = new Vector3(sc.x, sc.y * (1f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.025f * k), sc.z);
            who.localRotation = rot * Quaternion.Euler(0f, Mathf.Sin(t * 2.2f) * 7f * k, 0f);
            yield return null;
        }
        who.localScale = sc;
        who.localRotation = rot;
    }

    // الغرض: يُرجَع لون اسم المتكلّم.
    static Color SpeakerColor(string speaker)
    {
        switch (speaker)
        {
            case "Nina": return new Color(1f, 0.66f, 0.78f);
            case "Mom": return new Color(0.6f, 0.78f, 1f);
            case "Grandma": return new Color(0.7f, 0.92f, 0.7f);
            default: return new Color(1f, 0.82f, 0.48f);
        }
    }

    // الغرض: يُحدَّد هل ضُغِط زر المتابعة.
    bool Pressed()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        return (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
               || (m != null && m.leftButton.wasPressedThisFrame) || TouchControls.Tapped || Pad.Confirm;
    }

    // الغرض: يُنتقَل للمرحلة الأولى.
    IEnumerator Leave()
    {
        if (leaving) yield break;
        leaving = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1f) { fade.color = new Color(0, 0, 0, t); yield return null; }
        fade.color = Color.black;
        if (playLevelNumber > 0)
            for (int i = 0; i < LevelData.Levels.Length; i++)
                if (LevelData.Levels[i].number == playLevelNumber) { LevelData.Play(i); yield break; }
        SceneManager.LoadScene(nextScene);
    }

    // الغرض: تُحذَف الصورة المؤقتة.
    void OnDestroy()
    {
        if (pics != null) foreach (var p in pics) if (p != null) p.Release();
    }

    // الغرض: تُبنى واجهة الفيلم: شريط أسود فوق فيه اسم الفصل، وشريط تحت فيه الكلام.
    void BuildUI()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hand = Resources.Load<Font>("MenuTestFonts/GochiHand-Regular");
        handSmall = Resources.Load<Font>("MenuTestFonts/PatrickHand-Regular");
        var g = new GameObject("Story UI");
        var canvas = g.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = g.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        var root = g.GetComponent<RectTransform>();

        barTop = Box(root, "BarTop", new Vector2(0, 130), Color.black, null);
        barTop.anchorMin = new Vector2(0f, 1f); barTop.anchorMax = new Vector2(1f, 1f); barTop.pivot = new Vector2(0.5f, 1f);
        barTop.sizeDelta = new Vector2(0f, 130f); barTop.anchoredPosition = Vector2.zero;
        barBottom = Box(root, "BarBottom", new Vector2(0, 230), Color.black, null);
        barBottom.anchorMin = new Vector2(0f, 0f); barBottom.anchorMax = new Vector2(1f, 0f); barBottom.pivot = new Vector2(0.5f, 0f);
        barBottom.sizeDelta = new Vector2(0f, 230f); barBottom.anchoredPosition = Vector2.zero;

        titleText = Label(barTop, "", 40, new Color(1f, 0.82f, 0.48f), TextAnchor.MiddleCenter);
        if (hand != null) titleText.font = hand;

        // دائماً موجود عشان باقي الكود (page/pageGroup) ما يطيح
        page = barBottom;
        pageGroup = barBottom.gameObject.AddComponent<CanvasGroup>();

        nameText = Label(barBottom, "", 34, Color.white, TextAnchor.UpperCenter);
        if (hand != null) nameText.font = hand;
        nameText.rectTransform.offsetMin = new Vector2(0, 0);
        nameText.rectTransform.offsetMax = new Vector2(0, -22);
        storyText = Label(barBottom, "", 40, new Color(1f, 0.984f, 0.91f), TextAnchor.MiddleCenter);
        storyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        storyText.rectTransform.offsetMin = new Vector2(220, 20);
        storyText.rectTransform.offsetMax = new Vector2(-220, -50);

        var hint = Label(root, "", 22, new Color(0.79f, 0.82f, 1f, 0.8f), TextAnchor.LowerRight);
        if (handSmall != null) hint.font = handSmall;
        hint.rectTransform.offsetMin = new Vector2(0, 18);
        hint.rectTransform.offsetMax = new Vector2(-40, 0);
        hintLabel = hint;

        fade = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fade.rectTransform.SetParent(root, false);
        fade.rectTransform.anchorMin = Vector2.zero; fade.rectTransform.anchorMax = Vector2.one;
        fade.rectTransform.sizeDelta = Vector2.zero;
        fade.color = Color.black;
        fade.raycastTarget = false;
    }

    Text hintLabel;

    static Texture2D SkyGradient()
    {
        var tex = new Texture2D(4, 256, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color top = new Color(0.36f, 0.48f, 0.6f), mid = new Color(0.5f, 0.55f, 0.66f), bottom = new Color(0.62f, 0.52f, 0.52f);
        for (int y = 0; y < 256; y++)
        {
            float k = y / 255f;
            Color c = k > 0.5f ? Color.Lerp(mid, top, (k - 0.5f) * 2f) : Color.Lerp(bottom, mid, k * 2f);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        return tex;
    }

    // الغرض: تُرسَم دائرة ضوء ناعمة.
    static Sprite SoftCircle()
    {
        int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    // الغرض: يُصنَع مربع ملوّن.
    RectTransform Box(RectTransform parent, string name, Vector2 size, Color c, Sprite s)
    {
        var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.sizeDelta = size;
        var img = rt.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        if (s != null) { img.sprite = s; img.type = Image.Type.Sliced; }
        return rt;
    }

    // الغرض: يُصنَع نص.
    Text Label(RectTransform parent, string text, int size, Color c, TextAnchor align)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
        var t = go.GetComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = c;
        t.alignment = align;
        t.supportRichText = true;
        t.raycastTarget = false;
        return t;
    }
}
