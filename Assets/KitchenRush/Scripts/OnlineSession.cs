using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

// الغرض من الملف: الأونلاين: تسوي غرفة وتعطي كود، أو تدخل غرفة بكود، وبعدين صاحبة الغرفة تبدأ اللعب للكل.

// الغرض: يُدار اتصال الأونلاين (الغرفة والكود واللاعبين).
public class OnlineSession : MonoBehaviour
{
    public const int MaxPlayers = 4;
    // المرحلة اللي تنلعب أونلاين (مطعم نينا - يوم الافتتاح)
    public const int OnlineLevelNumber = 15;

    static OnlineSession instance;
    ISession session;
    public static bool Busy { get; private set; }

    // الغرض: هل فيه غرفة شغالة الحين.
    public static bool InRoom { get { return instance != null && instance.session != null; } }
    // الغرض: هل أنا صاحبة الغرفة.
    public static bool IsHost { get { return InRoom && instance.session.IsHost; } }
    // الغرض: كود الغرفة.
    public static string Code { get { return InRoom ? instance.session.Code : ""; } }
    // الغرض: كم لاعب داخل الغرفة.
    public static int PlayerCount { get { return InRoom ? instance.session.Players.Count : 0; } }
    // الغرض: هل اللعبة شغالة أونلاين الحين.
    public static bool Active { get { return NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening; } }

    // الغرض: يُجهَّز الأونلاين مرة وحدة (خدمات يونيتي + تسجيل دخول بدون حساب + NetworkManager).
    static async Task<OnlineSession> Ready()
    {
        if (instance == null)
        {
            var g = new GameObject("OnlineSession");
            DontDestroyOnLoad(g);
            instance = g.AddComponent<OnlineSession>();
        }
        // اللعبة تكمل شغل حتى لو النافذة مو قدام (عشان ما ينقطع الاتصال)
        Application.runInBackground = true;
        if (NetworkManager.Singleton == null) MakeNetworkManager();
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            // كل نسخة من اللعبة تاخذ اسم مختلف عشان نقدر نجرب نسختين على نفس الجهاز
            var opts = new InitializationOptions().SetProfile("p" + UnityEngine.Random.Range(0, 999999));
            await UnityServices.InitializeAsync(opts);
        }
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        return instance;
    }

    // الغرض: يُصنَع NetworkManager بالكود (بدون ما نحطه بالمشهد).
    static void MakeNetworkManager()
    {
        var g = new GameObject("NetworkManager");
        g.SetActive(false);
        DontDestroyOnLoad(g);
        var transport = g.AddComponent<UnityTransport>();
        var nm = g.AddComponent<NetworkManager>();
        var prefab = Resources.Load<GameObject>("NetPlayer");
        nm.NetworkConfig = new NetworkConfig { NetworkTransport = transport, PlayerPrefab = prefab, EnableSceneManagement = false, ForceSamePrefabs = false };
        // ForceSamePrefabs=false: يونيتي المحرر يضيف قوالب زيادة لحاله، فالمقارنة بين المحرر واللعبة المبنية كانت تفشل وتطرد صاحبتي
        if (prefab != null) nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = prefab });
        else Debug.LogError("Online: NetPlayer prefab is missing from Resources");
        g.SetActive(true);
        nm.OnTransportFailure += () => { Log("transport failure, connection lost"); BackToMenu(); };
        nm.OnClientDisconnectCallback += id =>
        {
            Log("client " + id + " disconnected (me=" + nm.LocalClientId + ") reason: " + nm.DisconnectReason);
            // لو أنا اللي انفصلت (مو صاحبتي) نرجع للقائمة
            if (!nm.IsServer && id == nm.LocalClientId) BackToMenu();
        };
        // نسجل كل خطوات تحميل المشهد عشان نعرف وين يعلق
    }

    // الغرض: سطر بالسجل مع الوقت.
    static void Log(string m) { Debug.Log("Online [" + Time.realtimeSinceStartup.ToString("F1") + "s]: " + m); }

    // الغرض: لو انقطع الاتصال نطلع من الغرفة ونرجع للقائمة بدل ما تعلق اللعبة.
    static void BackToMenu()
    {
        Leave();
        LevelData.Online = -1;
        Time.timeScale = 1f;
        if (SceneManager.GetActiveScene().buildIndex != 0) SceneManager.LoadScene(0);
    }

    // الغرض: تُصنَع غرفة جديدة ويطلع لها كود.
    public static async void Create(Action<string> onError, Action onDone)
    {
        if (Busy) return;
        Busy = true;
        try
        {
            var me = await Ready();
            var options = new SessionOptions { MaxPlayers = MaxPlayers }.WithRelayNetwork();
            me.session = await MultiplayerService.Instance.CreateSessionAsync(options);
            Debug.Log("Online: room created, code " + me.session.Code);
            onDone?.Invoke();
        }
        catch (Exception e) { Debug.LogException(e); onError?.Invoke(Short(e)); }
        Busy = false;
    }

    // الغرض: يُدخَل غرفة موجودة بالكود.
    public static async void Join(string code, Action<string> onError, Action onDone)
    {
        if (Busy) return;
        Busy = true;
        try
        {
            var me = await Ready();
            me.session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code.Trim().ToUpper());
            Debug.Log("Online: joined room " + me.session.Code);
            onDone?.Invoke();
        }
        catch (Exception e) { Debug.LogException(e); onError?.Invoke(Short(e)); }
        Busy = false;
    }

    // الغرض: يُطلَع من الغرفة ويُقفَل الاتصال.
    public static async void Leave()
    {
        if (instance == null || instance.session == null) return;
        var s = instance.session;
        instance.session = null;
        try { await s.LeaveAsync(); } catch (Exception e) { Debug.LogWarning("Online: leave failed " + e.Message); }
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
    }

    // الغرض: تقفل اللعبة حتى لو الاتصال أونلاين معلّق (Application.Quit أحيانا ما يقفل وهي متصلة).
    public static void QuitGame()
    {
        PlayerPrefs.Save();
        try { if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown(); } catch { }
        var t = new System.Threading.Thread(() =>
        {
            System.Threading.Thread.Sleep(1500);
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        });
        t.IsBackground = true;
        t.Start();
        Application.Quit();
    }

    // الغرض: صاحبة الغرفة تبدأ اللعب، والكل ينقل لنفس المطبخ. يرجع نص لو ما قدر يبدأ.
    public static string StartGame()
    {
        if (!InRoom) return "You are not in a room";
        if (!IsHost) return "Only the host can start";
        if (!Active) return "Not connected yet, try again";
        // المراحل مقسومة غيمتين، فلازم لاعبتين (بالمحرر نخليها تشتغل للتجربة)
        if (PlayerCount < 2 && !Application.isEditor) return "Wait for a friend to join";
        int pick = Mathf.Clamp(LevelData.OnlinePick, 0, LevelData.OnlineLevels.Length - 1);
        if (!LevelData.OnlineUnlocked(pick)) return "Get a star in the level before first";
        // كل جهاز يحمّل المرحلة بنفسه (أثبت من إن الشبكة تحمّلها للكل)
        if (!NetPlayer.AnnounceStart(pick)) return "Not ready yet, try again";
        LevelData.Online = pick;
        LevelData.Current = -1;
        Time.timeScale = 1f;
        string scene = LevelData.OnlineLevels[pick].scene;
        Debug.Log("Online: start online level " + (pick + 1) + " -> " + scene);
        SceneManager.LoadScene(scene);
        return null;
    }

    // الغرض: بعد ما تخلص المرحلة: الكل يرجع لغرفة الانتظار.
    public static void BackToLobby()
    {
        if (IsHost) NetPlayer.AnnounceStart(-1);
        LevelData.Online = -1;
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    // الغرض: يُرجَع رقم مرحلة الأونلاين في قائمة المراحل.
    static int OnlineLevelIndex()
    {
        for (int i = 0; i < LevelData.Levels.Length; i++)
            if (LevelData.Levels[i].number == OnlineLevelNumber) return i;
        return 0;
    }

    // الغرض: رسالة الخطأ تكون قصيرة وواضحة.
    static string Short(Exception e)
    {
        string m = e.Message ?? "";
        if (m.Contains("project") || m.Contains("Project") || m.Contains("cloud")) return "Link the project to Unity Cloud first";
        if (m.Contains("not found") || m.Contains("NotFound") || m.Contains("404")) return "No room with this code";
        if (m.Contains("full") || m.Contains("Full")) return "This room is full";
        return m.Length > 60 ? m.Substring(0, 60) + "..." : m;
    }

    // الغرض: لو قفلت اللعبة نطلع من الغرفة.
    void OnApplicationQuit() { Leave(); }
}
