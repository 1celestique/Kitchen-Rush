using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: كل لاعب أونلاين: نينا حقتي أحركها أنا، وأرسل مكانها للباقين، وأشوف صاحباتي يمشون عندي.

// الغرض: يُمثَّل لاعب أونلاين واحد.
public class NetPlayer : NetworkBehaviour
{
    static readonly Color[] Colors = { new Color(1f, 0.45f, 0.62f), new Color(0.42f, 0.62f, 0.86f), new Color(0.46f, 0.69f, 0.25f), new Color(0.6f, 0.48f, 0.92f) };

    readonly NetworkVariable<Vector3> pos = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<float> yaw = new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<byte> state = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<bool> inKitchen = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    // الشخصية اللي اختارتها اللاعبة (0 = نينا، 1-4 = الطباخات الملونات)
    readonly NetworkVariable<byte> look = new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    // الغرض: الشخصية اللي اخترتها بغرفة الانتظار (تنحفظ).
    public static int MyLook
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("OnlineSkin", 0), 0, Skin3D.OnlineIds.Length - 1); }
        set { PlayerPrefs.SetInt("OnlineSkin", value); PlayerPrefs.Save(); }
    }
    // صاحبة الغرفة تكتب هنا رقم المرحلة لما تضغط START (0 = لسا ما بدأنا)، والباقين يدخلون نفس المرحلة
    readonly NetworkVariable<int> startLevel = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    static NetPlayer hostPlayer;
    static readonly System.Collections.Generic.List<NetPlayer> all = new System.Collections.Generic.List<NetPlayer>();

    // الغرض: شخصية كل لاعبة بالغرفة حسب ترتيب دخولهم (للصور 3D بغرفة الانتظار).
    public static int LookOfSlot(int slot)
    {
        all.RemoveAll(p => p == null);
        all.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
        if (slot < 0 || slot >= all.Count) return 0;
        var p0 = all[slot];
        return p0.IsOwner ? MyLook : Mathf.Clamp(p0.look.Value, 0, Skin3D.OnlineIds.Length - 1);
    }
    int loadedLevel;

    ChefController myChef;   // لو أنا صاحبة هذا اللاعب
    GameObject friend;       // شكل صاحبتي عندي
    Nina3D friend3D;
    Skin3D friendSkin;
    bool placed, dressed;

    // الغرض: اللاعب يبقى موجود حتى لو تغير المشهد.
    public override void OnNetworkSpawn()
    {
        // كل جهاز يحمّل المرحلة بنفسه، فاللاعب لازم يبقى لما يتغير المشهد
        DontDestroyOnLoad(gameObject);
        if (OwnerClientId == NetworkManager.ServerClientId) hostPlayer = this;
        if (!all.Contains(this)) all.Add(this);
        Debug.Log("Online: player " + OwnerClientId + (IsOwner ? " (me)" : "") + " joined");
    }

    // الغرض: يتنظف شكل صاحبتي لما تطلع.
    public override void OnNetworkDespawn()
    {
        if (friend != null) Destroy(friend);
        if (hostPlayer == this) hostPlayer = null;
        all.Remove(this);
    }

    // الغرض: صاحبة الغرفة تعلن بداية المرحلة للكل. يرجع false لو ما قدرت.
    public static bool AnnounceStart(int levelIndex)
    {
        if (hostPlayer == null || !hostPlayer.IsServer) return false;
        hostPlayer.startLevel.Value = levelIndex + 1;
        hostPlayer.loadedLevel = levelIndex + 1;
        return true;
    }

    // الغرض: لو صاحبة الغرفة بدأت مرحلة وأنا لسا ما دخلتها، أدخلها.
    void FollowHost()
    {
        int lv = startLevel.Value;
        if (lv == loadedLevel) return;
        loadedLevel = lv;
        Time.timeScale = 1f;
        if (lv <= 0)
        {
            // صاحبة الغرفة رجعت لغرفة الانتظار
            LevelData.Online = -1;
            if (SceneManager.GetActiveScene().buildIndex != 0) SceneManager.LoadScene(0);
            return;
        }
        int idx = lv - 1;
        if (idx >= LevelData.OnlineLevels.Length) return;
        LevelData.Online = idx;
        LevelData.Current = -1;
        Debug.Log("Online: host started online level " + lv + ", loading " + LevelData.OnlineLevels[idx].scene);
        SceneManager.LoadScene(LevelData.OnlineLevels[idx].scene);
    }

    // الغرض: كل إطار: أرسل مكاني، أو أحرك شكل صاحبتي لمكانها.
    void Update()
    {
        if (!IsSpawned) return;
        if (!IsServer && OwnerClientId == NetworkManager.ServerClientId) FollowHost();
        if (IsOwner)
        {
            // شخصيتي تنرسل حتى واحنا بغرفة الانتظار (عشان صاحباتي يشوفونها)
            if (look.Value != (byte)MyLook) look.Value = (byte)MyLook;
            SendMine();
        }
        else ShowFriend();
    }

    // الغرض: يُرسَل مكان نينا حقتي وحالتها.
    void SendMine()
    {
        if (myChef == null)
        {
            myChef = FindAnyObjectByType<ChefController>();
            placed = false;
            dressed = false;
            if (myChef == null) { if (inKitchen.Value) inKitchen.Value = false; return; }
        }
        if (!placed)
        {
            // كل لاعبة تبدأ بمكان مختلف شوي عشان ما يطلعون فوق بعض
            placed = true;
            int slot = (int)(OwnerClientId % MaxSlots);
            if (slot > 0)
            {
                var cc = myChef.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                // لو المرحلة فيها مكان بداية للاعبة الثانية (مثلاً على الغيمة الثانية) نحطها فيه
                var spot = GameObject.Find("Spawn_" + (slot % 2));
                if (spot != null && slot % 2 == 1) myChef.transform.position = spot.transform.position + new Vector3(0f, 0.05f, slot >= 2 ? -1f : 0f);
                else myChef.transform.position += new Vector3(slot % 2 == 1 ? 1.2f : -1.2f, 0f, slot >= 2 ? -1.2f : 0f);
                if (cc != null) cc.enabled = true;
            }
        }
        byte want = (byte)MyLook;
        if (look.Value != want) look.Value = want;
        // بالستوري مود تبقى نينا دايم، الشخصية المختارة بس لمراحل الأونلاين
        if (!dressed && LevelData.Online >= 0)
        {
            // لو اخترت شخصية غير نينا، ألبسها لطباختي
            dressed = true;
            string id = Skin3D.OnlineIds[want];
            if (!string.IsNullOrEmpty(id) && Skin3D.Prefab(id) != null)
            {
                var n3 = myChef.transform.Find("Nina3D");
                if (n3 != null) Destroy(n3.gameObject);
                var chibi = myChef.GetComponentInChildren<ChibiAnim>(true);
                Skin3D.Attach(myChef.transform, chibi, id, Nina3D.LastHeight);
            }
        }
        var t = myChef.transform;
        if ((pos.Value - t.position).sqrMagnitude > 0.0001f) pos.Value = t.position;
        if (Mathf.Abs(Mathf.DeltaAngle(yaw.Value, t.eulerAngles.y)) > 0.5f) yaw.Value = t.eulerAngles.y;
        var cv = myChef.GetComponent<CharacterController>().velocity; cv.y = 0f;
        byte s = (byte)((cv.magnitude > 0.3f ? 1 : 0) | (myChef.held != null ? 2 : 0) | (myChef.IsWorking ? 4 : 0));
        if (state.Value != s) state.Value = s;
        if (!inKitchen.Value) inKitchen.Value = true;
    }

    const int MaxSlots = 4;

    // الغرض: يُعرَض شكل صاحبتي ويمشي لمكانها بنعومة.
    void ShowFriend()
    {
        if (!inKitchen.Value) { if (friend != null) friend.SetActive(false); return; }
        if (friend == null && !MakeFriend()) return;
        if (!friend.activeSelf) { friend.SetActive(true); friend.transform.position = pos.Value; }
        float k = 1f - Mathf.Exp(-15f * Time.deltaTime);
        friend.transform.position = Vector3.Lerp(friend.transform.position, pos.Value, k);
        friend.transform.rotation = Quaternion.Slerp(friend.transform.rotation, Quaternion.Euler(0f, yaw.Value, 0f), k);
        if (friend3D != null) friend3D.walking = (state.Value & 1) != 0;
        if (friendSkin != null) friendSkin.walking = (state.Value & 1) != 0;
    }

    // الغرض: يُصنَع شكل صاحبتي: نفس موديل نينا الـ 3D (أو كبسولة ملونة لو مو موجود) مع اسم فوق راسها.
    bool MakeFriend()
    {
        if (FindAnyObjectByType<ChefController>() == null) return false;
        friend = new GameObject("Friend_" + OwnerClientId);
        friend.transform.SetPositionAndRotation(pos.Value, Quaternion.Euler(0f, yaw.Value, 0f));
        Color col = Colors[(int)(OwnerClientId % (ulong)Colors.Length)];
        float h = Nina3D.LastHeight;
        int lk = Mathf.Clamp(look.Value, 0, Skin3D.OnlineIds.Length - 1);
        if (lk > 0)
        {
            // صاحبتي اختارت طباخة ملونة
            friendSkin = Skin3D.Attach(friend.transform, null, Skin3D.OnlineIds[lk], h);
            col = Skin3D.OnlineColors[lk];
        }
        if (friendSkin == null) friend3D = Nina3D.Attach(friend.transform, null, h);
        if (friend3D == null && friendSkin == null)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var col0 = body.GetComponent<Collider>();
            if (col0 != null) Destroy(col0);
            body.transform.SetParent(friend.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            body.GetComponent<Renderer>().material.color = col;
            h = 1.2f;
        }
        var tag = new GameObject("NameTag");
        tag.transform.SetParent(friend.transform, false);
        tag.transform.localPosition = new Vector3(0f, h + 0.35f, 0f);
        var tm = tag.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null) { tm.font = font; tag.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
        tm.text = "Player " + (OwnerClientId + 1);
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.06f;
        tm.fontSize = 60;
        tm.color = col;
        tag.AddComponent<FaceCamera>();
        return true;
    }
}
