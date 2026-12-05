using Unity.Collections;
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
    // وش ماسكة بيدها (عشان صاحباتها يشوفونه)
    readonly NetworkVariable<FixedString128Bytes> heldCode = new NetworkVariable<FixedString128Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    GameObject friendHeld;
    string friendHeldCode = "";

    // الغرض: الشخصية اللي اخترتها بغرفة الانتظار (تنحفظ).
    static int myLook = -1;
    public static int MyLook
    {
        get { if (myLook < 0) myLook = Mathf.Clamp(PlayerPrefs.GetInt("OnlineSkin", 0), 0, Skin3D.OnlineIds.Length - 1); return myLook; }
        set { myLook = Mathf.Clamp(value, 0, Skin3D.OnlineIds.Length - 1); PlayerPrefs.SetInt("OnlineSkin", myLook); PlayerPrefs.Save(); }
    }
    // صاحبة الغرفة تكتب هنا رقم المرحلة لما تضغط START (0 = لسا ما بدأنا)، والباقين يدخلون نفس المرحلة
    readonly NetworkVariable<int> startLevel = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // ===== الفريق: نقاط ووقت وطلبات مشتركة، صاحبة الغرفة هي اللي تحسبهم =====
    readonly NetworkVariable<int> teamScore = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    readonly NetworkVariable<float> teamTime = new NetworkVariable<float>(-1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    readonly NetworkVariable<bool> teamEnded = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    readonly NetworkVariable<FixedString512Bytes> teamOrders = new NetworkVariable<FixedString512Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    static NetPlayer me;   // اللاعب حقي أنا

    // الغرض: هل احنا بمرحلة أونلاين ومتصلين (عشان نستخدم الأشياء المشتركة).
    public static bool TeamActive { get { return LevelData.Online >= 0 && hostPlayer != null && hostPlayer.IsSpawned && me != null; } }
    public static bool IsHostPlayer { get { return hostPlayer != null && hostPlayer.IsServer; } }
    public static ulong LocalId { get { return NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0; } }
    public static int TeamScore { get { return hostPlayer != null ? hostPlayer.teamScore.Value : 0; } }
    public static float TeamTime { get { return hostPlayer != null ? hostPlayer.teamTime.Value : -1f; } }
    public static bool TeamEnded { get { return hostPlayer != null && hostPlayer.teamEnded.Value; } }
    public static string TeamOrders { get { return hostPlayer != null ? hostPlayer.teamOrders.Value.ToString() : ""; } }

    // الغرض: صاحبة الغرفة ترسل النقاط والوقت والطلبات للكل.
    public static void HostTick(int score, float timeLeft, bool ended, string orders)
    {
        if (!IsHostPlayer) return;
        var h = hostPlayer;
        if (h.teamScore.Value != score) h.teamScore.Value = score;
        if (Mathf.Abs(h.teamTime.Value - timeLeft) > 0.05f) h.teamTime.Value = timeLeft;
        if (ended && !h.teamEnded.Value) h.teamEnded.Value = true;
        if (orders != null)
        {
            if (orders.Length > 500) orders = orders.Substring(0, 500);
            var fs = new FixedString512Bytes(orders);
            if (!h.teamOrders.Value.Equals(fs)) h.teamOrders.Value = fs;
        }
    }

    // الغرض: سلّمت طبق (صح أو غلط): أبلغ صاحبة الغرفة عشان تحسبه للكل.
    public static void SendServe(int orderId, bool ok) { if (me != null && me.IsSpawned) me.ServeRpc(orderId, ok); }

    [Rpc(SendTo.Server)]
    void ServeRpc(int orderId, bool ok)
    {
        var om = OrderManager.Instance;
        if (om != null) om.HostServe(orderId, ok, OwnerClientId);
    }

    // الغرض: رسالة قصيرة تطلع للفريق كله (مثلاً: Player 2 served BURGER +40).
    public static void Broadcast(ulong who, string text, bool good)
    {
        if (!IsHostPlayer || text == null) return;
        if (text.Length > 120) text = text.Substring(0, 120);
        hostPlayer.FlashRpc(who, new FixedString128Bytes(text), good);
    }

    [Rpc(SendTo.Everyone)]
    void FlashRpc(ulong who, FixedString128Bytes text, bool good)
    {
        if (NetworkManager == null || who == NetworkManager.LocalClientId || OrderManager.Instance == null) return;
        KitchenHUD.Flash(text.ToString(), good ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.6f, 0.55f));
        KitchenAudio.Play(good ? "serve" : "wrong", 0.5f);
    }

    // ===== طاولات التمرير المشتركة =====
    // الغرض: غيرت شي على طاولة تمرير: نبلغ الكل عن طريق صاحبة الغرفة.
    public static void SendPass(int counter, string state)
    {
        if (me == null || !me.IsSpawned || state == null || state.Length > 120) return;
        me.PassRpc(counter, new FixedString128Bytes(state));
    }

    [Rpc(SendTo.Server)]
    void PassRpc(int counter, FixedString128Bytes state)
    {
        // صاحبة الغرفة تطبقه عندها (لو مو هي اللي غيرته) وترسله للباقين
        if (OwnerClientId != NetworkManager.ServerClientId) PassSync.Apply(counter, state.ToString());
        PassOthersRpc(OwnerClientId, counter, state);
    }

    [Rpc(SendTo.NotServer)]
    void PassOthersRpc(ulong who, int counter, FixedString128Bytes state)
    {
        if (NetworkManager == null || who == NetworkManager.LocalClientId) return;
        PassSync.Apply(counter, state.ToString());
    }

    // ===== كل لاعبة لها شخصية مختلفة =====
    // الغرض: هل فيه لاعبة ثانية (غيري) لابسة هالشخصية.
    public static bool LookTakenByOther(int lk)
    {
        all.RemoveAll(p => p == null);
        foreach (var p in all)
            if (!p.IsOwner && p.IsSpawned && p.look.Value == lk) return true;
        return false;
    }

    // الغرض: لو شخصيتي نفس شخصية لاعبة دخلت قبلي، أغيرها لأول وحدة فاضية.
    void KeepLookUnique()
    {
        int mine = MyLook;
        bool clash = false;
        foreach (var p in all)
            if (p != null && p != this && p.IsSpawned && p.OwnerClientId < OwnerClientId && p.look.Value == mine) { clash = true; break; }
        if (!clash) return;
        for (int k = 0; k < Skin3D.OnlineIds.Length; k++)
        {
            if (k > 0 && Skin3D.Prefab(Skin3D.OnlineIds[k]) == null) continue;
            bool used = false;
            foreach (var p in all) if (p != null && p != this && p.IsSpawned && p.look.Value == k) { used = true; break; }
            if (!used) { MyLook = k; return; }
        }
    }

    static NetPlayer hostPlayer;
    static readonly System.Collections.Generic.List<NetPlayer> all = new System.Collections.Generic.List<NetPlayer>();

    // الغرض: رقم اللاعبة (1، 2، 3...) حسب ترتيب دخولهم، عشان الأسماء تكون مرتبة.
    public static int NumberOf(ulong id)
    {
        all.RemoveAll(p => p == null);
        all.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
        for (int i = 0; i < all.Count; i++) if (all[i].OwnerClientId == id) return i + 1;
        return (int)id + 1;
    }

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
        if (IsOwner) me = this;
        if (!all.Contains(this)) all.Add(this);
        Debug.Log("Online: player " + OwnerClientId + (IsOwner ? " (me)" : "") + " joined");
    }

    // الغرض: يتنظف شكل صاحبتي لما تطلع.
    public override void OnNetworkDespawn()
    {
        if (friend != null) Destroy(friend);
        if (hostPlayer == this) hostPlayer = null;
        if (me == this) me = null;
        all.Remove(this);
    }

    // الغرض: صاحبة الغرفة تعلن بداية المرحلة للكل. يرجع false لو ما قدرت.
    public static bool AnnounceStart(int levelIndex)
    {
        if (hostPlayer == null || !hostPlayer.IsServer) return false;
        // مرحلة جديدة: نصفّر نقاط الفريق ووقته
        hostPlayer.teamScore.Value = 0;
        hostPlayer.teamTime.Value = -1f;
        hostPlayer.teamEnded.Value = false;
        hostPlayer.teamOrders.Value = default;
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
            // شخصيتي تنرسل حتى واحنا بغرفة الانتظار (عشان صاحباتي يشوفونها)، وما تتكرر مع وحدة ثانية
            KeepLookUnique();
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
            var cs = myChef.GetComponent<ChefSkin>();
            if (cs != null) cs.chefName = "You";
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
        string hc = PassSync.Encode(myChef.held);
        if (hc.Length > 120) hc = hc.Substring(0, 120);
        if (heldCode.Value.ToString() != hc) heldCode.Value = new FixedString128Bytes(hc);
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
        ShowFriendHeld();
    }

    // الغرض: اللي ماسكته صاحبتي يطلع بيدها عندي (شكل بس، ما ينمسك).
    void ShowFriendHeld()
    {
        string hc = heldCode.Value.ToString();
        if (hc != friendHeldCode)
        {
            friendHeldCode = hc;
            if (friendHeld != null) Destroy(friendHeld);
            friendHeld = null;
            if (!string.IsNullOrEmpty(hc))
            {
                var it = PassSync.Decode(hc);
                if (it != null)
                {
                    friendHeld = it.gameObject;
                    foreach (var c in friendHeld.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    foreach (var rb in friendHeld.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
                    foreach (var mb in friendHeld.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                    friendHeld.transform.SetParent(friend.transform, false);
                    friendHeld.transform.localPosition = new Vector3(0f, Nina3D.LastHeight * 0.5f, 0.42f);
                    friendHeld.transform.localRotation = Quaternion.identity;
                }
            }
        }
        // وهي تقطع أو تطبخ: نهزّ اللي بيدها شوي
        if (friendHeld != null && (state.Value & 4) != 0)
            friendHeld.transform.localPosition = new Vector3(0f, Nina3D.LastHeight * 0.5f + Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.06f, 0.42f);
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
        tm.text = "Player " + NumberOf(OwnerClientId);
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.06f;
        tm.fontSize = 60;
        tm.color = col;
        tag.AddComponent<FaceCamera>();
        return true;
    }
}
