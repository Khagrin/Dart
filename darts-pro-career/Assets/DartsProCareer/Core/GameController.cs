using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DartsProCareer
{
    public class GameController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindFirstObjectByType<GameController>() != null) return;
            var go = new GameObject("DartsProCareer");
            DontDestroyOnLoad(go);
            go.AddComponent<GameController>();
        }

        BalanceConfig config;
        CareerProfile profile;
        SceneRefs refs;
        AimSwaySystem sway;
        FatigueSystem fatigue;
        PowerSystem power;
        MatchSession session;
        GamePhase phase = GamePhase.Idle;
        readonly System.Random rng = new System.Random();
        Vector2 aim = new Vector2(0f, 0.1034f);
        Vector2 aimVelocity;
        Vector2 currentSway;
        float pressure;
        string menuTab = "home";
        string shopType = "darts";
        string shopBrand = "Wszystkie";
        readonly Dictionary<string,float> selectedWeights = new Dictionary<string,float>();

        Canvas canvas;
        GameObject menuRoot, hudRoot, modalRoot;
        RectTransform menuContent;
        Text menuTitle, menuSubtitle, walletText;
        Text hudTarget, hudMessage, hudVisit, hudStatus, resultText, resultSub;
        // TV scoreboard table (championship broadcast style)
        Text sbTitle, sbFormat;
        Text sbNameP, sbScoreP, sbLegsP, sbAvgP, sbVisitP;
        Text sbNameO, sbScoreO, sbLegsO, sbAvgO, sbVisitO;
        Image sbRowP, sbRowO;
        string lastVisitPlayer = "—", lastVisitOpponent = "—";
        Image powerFill, fatigueFill, powerFillV;
        RectTransform crosshair;
        VirtualJoystick joystick;
        Button throwButton;
        Text throwButtonText;
        GameObject resultPop;
        readonly List<GameObject> boardDarts = new List<GameObject>();
        readonly List<Vector2> boardDartPositions = new List<Vector2>();
        GameObject projectileObject;
        DartFlightModel projectile;
        bool projectileIsPlayer;
        float projectilePower = 0.68f;
        bool throwAnimating;
        int sessionGeneration;
        CareerStats statsSnapshot;
        float projectileAccumulator;
        float impactTimer;
        Vector3 cameraLookTarget = new Vector3(0f,1.73f,0f);
        AudioSource audioSource;
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
        Coroutine aiCoroutine;

        string lastError;
        void OnGUI()
        {
            if (string.IsNullOrEmpty(lastError)) return;
            GUI.color = Color.white;
            GUI.Label(new Rect(20, 80, Screen.width - 40, Screen.height - 160),
                "Błąd uruchomienia:\n" + lastError);
        }
        void Awake()
        {
            Application.logMessageReceived += (condition, stackTrace, type) => {
                if ((type == LogType.Exception || type == LogType.Error) && string.IsNullOrEmpty(lastError))
                    lastError = condition + "\n" + stackTrace;
            };
            try { AwakeInternal(); }
            catch (Exception e) { lastError = e.ToString(); Debug.LogException(e); }
        }
        void AwakeInternal()
        {
            Application.targetFrameRate = 90;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            config = BalanceConfig.Defaults();
            profile = SaveSystem.Load();
            sway = new AimSwaySystem(config);
            fatigue = new FatigueSystem(config, profile.fatigue);
            power = new PowerSystem(config);
            session = CareerLogic.NewCareerMatch(profile);
            refs = SceneBuilder.Build(session, profile);
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            BuildAudio();
            BuildUi();
            ApplyQuality();
            ShowMenu("home");
            SpawnHandDart();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveProfile();
        }
        void OnApplicationQuit() => SaveProfile();
        void SaveProfile()
        {
            if (profile == null) return;
            profile.fatigue = fatigue != null ? fatigue.Value : profile.fatigue;
            SaveSystem.Save(profile);
        }

        public static bool IsEmulator =>
            (SystemInfo.deviceModel + " " + SystemInfo.deviceName + " " + SystemInfo.graphicsDeviceName)
            .ToLowerInvariant().Contains("sdk") ||
            (SystemInfo.deviceModel + " " + SystemInfo.graphicsDeviceName).ToLowerInvariant().Contains("emulator") ||
            SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("swiftshader");

        void ApplyQuality()
        {
            // Quality level 0 is the Android/Mobile URP profile. Level 1 is the
            // PC profile (excluded on Android), so never select it on a phone:
            // tune the active Mobile pipeline asset instead. This keeps the
            // default profile fluid on a Galaxy A34 while Ultra pushes detail.
            QualitySettings.SetQualityLevel(0, true);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (IsEmulator)
            {
                QualitySettings.shadows = UnityEngine.ShadowQuality.Disable;
                QualitySettings.antiAliasing = 0;
                Application.targetFrameRate = 30;
                if (urp != null)
                {
                    urp.renderScale = 0.75f;
                    urp.msaaSampleCount = 1;
                }
                return;
            }
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.shadowDistance = 14f;
            if (profile.quality == 0)
            {
                QualitySettings.shadowResolution = UnityEngine.ShadowResolution.Medium;
                Application.targetFrameRate = 60;
                if (urp != null)
                {
                    urp.renderScale = 0.8f;
                    urp.msaaSampleCount = 1;
                    urp.mainLightShadowmapResolution = 1024;
                }
            }
            else if (profile.quality == 2)
            {
                QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh;
                Application.targetFrameRate = 120;
                if (urp != null)
                {
                    urp.renderScale = 1f;
                    urp.msaaSampleCount = 4;
                    urp.mainLightShadowmapResolution = 2048;
                }
            }
            else
            {
                // Balanced/high default tuned for mid-range phones (e.g. A34).
                QualitySettings.shadowResolution = UnityEngine.ShadowResolution.High;
                Application.targetFrameRate = 60;
                if (urp != null)
                {
                    urp.renderScale = 0.92f;
                    urp.msaaSampleCount = 2;
                    urp.mainLightShadowmapResolution = 2048;
                }
            }
            if (urp != null) urp.shadowDistance = 14f;
        }

        void BuildAudio()
        {
            clips["thud"] = ToneClip("thud", 0.16f, t => Mathf.Sin(t * 2f * Mathf.PI * 82f) * Mathf.Exp(-t * 24f)
                + Noise(t) * Mathf.Exp(-t * 42f) * 0.35f);
            clips["wire"] = ToneClip("wire", 0.28f, t => Mathf.Sin(t * 2f * Mathf.PI * 2350f) * Mathf.Exp(-t * 18f) * 0.45f
                + Mathf.Sin(t * 2f * Mathf.PI * 3170f) * Mathf.Exp(-t * 24f) * 0.25f);
            clips["throw"] = ToneClip("throw", 0.22f, t => Noise(t * 3.1f) * Mathf.Sin(Mathf.Clamp01(t / 0.22f) * Mathf.PI) * 0.18f);
            clips["good"] = ToneClip("good", 0.42f, t => (Mathf.Sin(t*2f*Mathf.PI*523f) + Mathf.Sin(t*2f*Mathf.PI*784f)*0.7f)
                * Mathf.Exp(-t*5f) * 0.22f);
            clips["cheer"] = ToneClip("cheer", 0.9f, t => Noise(t*1.7f) * Mathf.Sin(Mathf.Clamp01(t/0.9f)*Mathf.PI) * 0.28f);
        }
        float Noise(float t)
        {
            int n = Mathf.FloorToInt(t * 44100f);
            n = (n << 13) ^ n;
            return 1f - ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 1073741824f;
        }
        AudioClip ToneClip(string name, float duration, Func<float,float> sample)
        {
            int rate = 44100, count = Mathf.CeilToInt(rate * duration);
            var data = new float[count];
            for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(sample(i / (float)rate), -1f, 1f);
            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
        void PlaySound(string name)
        {
            if (!profile.sound || !clips.TryGetValue(name, out var clip)) return;
            audioSource.PlayOneShot(clip);
        }

        void BuildUi()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var eventGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                DontDestroyOnLoad(eventGo);
            }
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            DontDestroyOnLoad(canvasGo);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(412, 915);
            scaler.matchWidthOrHeight = 0f; // portrait: scale by width

            BuildMenu(canvasGo.transform);
            BuildHud(canvasGo.transform);
            menuRoot.AddComponent<SafeAreaFitter>();
            hudRoot.AddComponent<SafeAreaFitter>();
            modalRoot = new GameObject("Modal", typeof(RectTransform));
            UiFactory.Rect(modalRoot, canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            modalRoot.SetActive(false);
        }

        void BuildMenu(Transform parent)
        {
            menuRoot = new GameObject("Menu", typeof(RectTransform), typeof(Image));
            UiFactory.Rect(menuRoot,parent,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var menuBg = menuRoot.GetComponent<Image>();
            menuBg.sprite = UiFactory.HeroBackground; menuBg.color = Color.white; menuBg.raycastTarget = false;

            var header = UiFactory.Panel("Header",menuRoot.transform,new Color(0.005f,0.004f,0.010f,0.30f),
                new Vector2(0,1),new Vector2(1,1),new Vector2(0,-196),Vector2.zero);
            menuTitle = UiFactory.Label("Title",header.transform,"DARTS PRO\nCAREER",42,UiFactory.GoldLight,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiFactory.SetRect(menuTitle,new Vector2(0,0.30f),new Vector2(0.72f,1),new Vector2(18,0),Vector2.zero);
            var versionBadge = UiFactory.Panel("VersionBadge",header.transform,UiFactory.Gold,
                new Vector2(0,0),new Vector2(0,0),new Vector2(18,14),new Vector2(238,48));
            var versionLabel = UiFactory.Label("Version",versionBadge.transform,"WERSJA " + Application.version + " · ARENA 3D",15,new Color(0.08f,0.05f,0f),TextAnchor.MiddleCenter,FontStyle.Bold);
            UiFactory.SetRect(versionLabel,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            menuSubtitle = UiFactory.Label("Subtitle",header.transform,"",16,UiFactory.TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiFactory.SetRect(menuSubtitle,new Vector2(0,0),new Vector2(0.60f,0.30f),new Vector2(252,10),Vector2.zero);
            walletText = UiFactory.Label("Wallet",header.transform,"",19,UiFactory.GoldLight,TextAnchor.MiddleRight,FontStyle.Bold);
            UiFactory.SetRect(walletText,new Vector2(0.60f,0),Vector2.one,new Vector2(0,10),new Vector2(-16,-10));

            var tabs = new GameObject("Tabs",typeof(RectTransform),typeof(GridLayoutGroup));
            UiFactory.Rect(tabs,menuRoot.transform,new Vector2(0,1),new Vector2(1,1),new Vector2(10,-272),new Vector2(-10,-204));
            var grid = tabs.GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
            grid.cellSize = new Vector2(126,30); grid.spacing = new Vector2(6,6);
            foreach (var tab in new[]{("home","Centrum"),("career","Kariera"),("training","Treningi"),
                                      ("shop","Sklep"),("player","Zawodnik"),("stats","Statystyki")})
            {
                string id = tab.Item1;
                var button = UiFactory.Button("Tab_"+id,tabs.transform,tab.Item2,UiFactory.CardLight,UiFactory.TextColor,
                    () => ShowMenu(id),16);
                button.name = "Tab_" + id;
            }

            var scrollGo = new GameObject("Scroll",typeof(RectTransform),typeof(Image),typeof(ScrollRect));
            UiFactory.Rect(scrollGo,menuRoot.transform,Vector2.zero,Vector2.one,new Vector2(0,0),new Vector2(0,-282));
            scrollGo.GetComponent<Image>().color = new Color(0,0,0,0.01f);
            var viewport = new GameObject("Viewport",typeof(RectTransform),typeof(RectMask2D));
            UiFactory.Rect(viewport,scrollGo.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var content = UiFactory.VerticalGroup("Content",viewport.transform,12,16);
            menuContent = content.GetComponent<RectTransform>();
            menuContent.anchorMin = new Vector2(0,1); menuContent.anchorMax = new Vector2(1,1);
            menuContent.pivot = new Vector2(0.5f,1f);
            menuContent.offsetMin = Vector2.zero; menuContent.offsetMax = Vector2.zero;
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = menuContent;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42f;
        }

        void BuildHud(Transform parent)
        {
            hudRoot = new GameObject("Hud",typeof(RectTransform));
            UiFactory.Rect(hudRoot,parent,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);

            BuildScoreboard();

            var exit = UiFactory.Button("Exit",hudRoot.transform,"← Wyjdź",new Color(0.01f,0.02f,0.05f,0.62f),Color.white,ExitToMenu,17);
            UiFactory.SetRect(exit,new Vector2(0,1),new Vector2(0,1),new Vector2(10,-168),new Vector2(98,-130));
            var sound = UiFactory.Button("Sound",hudRoot.transform,"♪",new Color(0.01f,0.02f,0.05f,0.62f),Color.white,() => {
                profile.sound = !profile.sound; SaveProfile(); UpdateHud();
            },22);
            UiFactory.SetRect(sound,new Vector2(1,1),new Vector2(1,1),new Vector2(-52,-168),new Vector2(-10,-130));

            var targetPanel = UiFactory.Panel("TargetPanel",hudRoot.transform,new Color(0.01f,0.02f,0.05f,0.60f),
                new Vector2(0.5f,1),new Vector2(0.5f,1),new Vector2(-92,-168),new Vector2(92,-130));
            targetPanel.raycastTarget = false;
            hudTarget = UiFactory.Label("Target",targetPanel.transform,"",15,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            hudTarget.raycastTarget = false;
            UiFactory.SetRect(hudTarget,Vector2.zero,Vector2.one,new Vector2(8,4),new Vector2(-8,-4));

            crosshair = new GameObject("Crosshair",typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            crosshair.SetParent(hudRoot.transform,false);
            crosshair.sizeDelta = new Vector2(46,46);
            var crossImage = crosshair.GetComponent<Image>();
            crossImage.color = new Color(1f,0.84f,0.38f,0.92f);
            crossImage.raycastTarget = false;
            // A ring texture would be ideal; four ticks read clearly on device.
            crossImage.enabled = false;
            for (int i = 0; i < 4; i++)
            {
                var tick = UiFactory.Panel("Tick",crosshair,Color.white,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);
                tick.raycastTarget = false;
                var r = tick.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0.5f,0.5f);
                if (i == 0) { r.sizeDelta = new Vector2(2,15); r.anchoredPosition = new Vector2(0,15); }
                if (i == 1) { r.sizeDelta = new Vector2(2,15); r.anchoredPosition = new Vector2(0,-15); }
                if (i == 2) { r.sizeDelta = new Vector2(15,2); r.anchoredPosition = new Vector2(-15,0); }
                if (i == 3) { r.sizeDelta = new Vector2(15,2); r.anchoredPosition = new Vector2(15,0); }
            }
            var dot = UiFactory.Panel("Dot",crosshair,UiFactory.GoldLight,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);
            dot.raycastTarget = false;
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f,0.5f);
            dot.rectTransform.sizeDelta = new Vector2(5,5);

            hudVisit = UiFactory.Label("Visit",hudRoot.transform,"",16,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiFactory.SetRect(hudVisit,new Vector2(0.30f,0),new Vector2(0.64f,0),new Vector2(0,118),new Vector2(0,144));
            var visitBg = UiFactory.Panel("VisitBg",hudRoot.transform,new Color(0.01f,0.008f,0.016f,0.72f),
                new Vector2(0.30f,0),new Vector2(0.64f,0),new Vector2(0,118),new Vector2(0,144));
            visitBg.transform.SetSiblingIndex(hudVisit.transform.GetSiblingIndex());

            var bottom = UiFactory.Panel("Bottom",hudRoot.transform,new Color(0.01f,0.008f,0.016f,0.82f),
                Vector2.zero,new Vector2(1,0),new Vector2(10,8),new Vector2(-10,112));
            hudMessage = UiFactory.Label("Message",bottom.transform,"",15,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiFactory.SetRect(hudMessage,Vector2.zero,Vector2.zero,new Vector2(14,84),new Vector2(512,110));
            hudMessage.rectTransform.anchorMax = new Vector2(1,0);
            hudMessage.rectTransform.offsetMax = new Vector2(-14,110);
            hudStatus = UiFactory.Label("Status",bottom.transform,"",12,UiFactory.Muted,TextAnchor.MiddleLeft);
            UiFactory.SetRect(hudStatus,Vector2.zero,new Vector2(1,0),new Vector2(14,62),new Vector2(-14,84));

            var fatigueLabel = UiFactory.Label("FatigueLabel",bottom.transform,"Zmęczenie ręki",12,UiFactory.Muted,TextAnchor.MiddleLeft);
            UiFactory.SetRect(fatigueLabel,Vector2.zero,Vector2.zero,new Vector2(14,40),new Vector2(150,60));
            var fatigueBg = UiFactory.Panel("FatigueBg",bottom.transform,new Color(1,1,1,0.14f),
                Vector2.zero,new Vector2(1,0),new Vector2(160,45),new Vector2(-14,55));
            fatigueFill = UiFactory.Panel("FatigueFill",fatigueBg.transform,UiFactory.Green,
                Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            fatigueFill.rectTransform.anchorMax = new Vector2(0,1);

            var powerLabel = UiFactory.Label("PowerLabel",bottom.transform,"Moc · zielona = idealna",12,UiFactory.Muted,TextAnchor.MiddleLeft);
            UiFactory.SetRect(powerLabel,Vector2.zero,Vector2.zero,new Vector2(14,16),new Vector2(190,36));
            var powerBg = UiFactory.Panel("PowerBg",bottom.transform,new Color(1,1,1,0.14f),
                Vector2.zero,new Vector2(1,0),new Vector2(200,20),new Vector2(-14,32));
            var ideal = UiFactory.Panel("PowerIdeal",powerBg.transform,UiFactory.Green,
                new Vector2(0.63f,0),new Vector2(0.73f,1),Vector2.zero,Vector2.zero);
            ideal.raycastTarget = false;
            powerFill = UiFactory.Panel("PowerFill",powerBg.transform,UiFactory.Gold,
                Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            powerFill.rectTransform.anchorMax = new Vector2(0.68f,1);

            // Virtual joystick, left thumb.
            var joyGo = new GameObject("Joystick",typeof(RectTransform),typeof(Image),typeof(VirtualJoystick));
            UiFactory.Rect(joyGo,hudRoot.transform,new Vector2(0,0),new Vector2(0,0),new Vector2(16,116),new Vector2(148,248));
            var joyImage = joyGo.GetComponent<Image>();
            joyImage.sprite = UiFactory.Circle;
            joyImage.color = new Color(0.10f,0.10f,0.14f,0.88f);
            joystick = joyGo.GetComponent<VirtualJoystick>();
            var knob = UiFactory.Panel("Knob",joyGo.transform,UiFactory.Crimson,
                new Vector2(0.5f,0.5f),new Vector2(0.5f,0.5f),new Vector2(-30,-30),new Vector2(30,30));
            knob.sprite = UiFactory.Circle; knob.raycastTarget = false;
            joystick.knob = knob.rectTransform;
            var joyLabel = UiFactory.Label("JoyLabel",joyGo.transform,"CEL",14,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiFactory.SetRect(joyLabel,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            joyLabel.transform.SetAsLastSibling();

            // One gesture: hold to charge POWER, release to throw at once.
            // The joystick keeps aiming live while this is held (multitouch).
            throwButton = UiFactory.Button("ThrowButton",hudRoot.transform,"RZUT\nprzytrzymaj",UiFactory.Crimson,Color.white,null,19);
            UiFactory.SetRect(throwButton,new Vector2(1,0),new Vector2(1,0),new Vector2(-148,116),new Vector2(-16,248));
            throwButton.image.sprite = UiFactory.Circle; throwButton.image.type = Image.Type.Simple;
            throwButtonText = throwButton.GetComponentInChildren<Text>();
            var hold = throwButton.gameObject.AddComponent<HoldButton>();
            hold.onDown = BeginPower;
            hold.onUp = ReleaseThrow;

            // Vertical TV-style POWER meter above the THROW button.
            var powerBgV = UiFactory.Panel("PowerBgV",hudRoot.transform,new Color(0.01f,0.008f,0.016f,0.82f),
                new Vector2(1,0),new Vector2(1,0),new Vector2(-184,140),new Vector2(-162,232));
            powerBgV.raycastTarget = false;
            var idealV = UiFactory.Panel("PowerIdealV",powerBgV.transform,new Color(0.16f,0.90f,0.55f,0.45f),
                new Vector2(0,0.63f),new Vector2(1,0.73f),Vector2.zero,Vector2.zero);
            idealV.raycastTarget = false;
            powerFillV = UiFactory.Panel("PowerFillV",powerBgV.transform,UiFactory.Gold,
                Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            powerFillV.raycastTarget = false;
            powerFillV.rectTransform.anchorMax = new Vector2(1f,0f);
            var powerLabelV = UiFactory.Label("PowerLabelV",hudRoot.transform,"POWER",11,UiFactory.GoldLight,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiFactory.SetRect(powerLabelV,new Vector2(1,0),new Vector2(1,0),new Vector2(-204,234),new Vector2(-142,254));

            // TV lower-third points graphic after every dart.
            resultPop = new GameObject("ResultPop",typeof(RectTransform),typeof(Image));
            UiFactory.Rect(resultPop,hudRoot.transform,new Vector2(0.5f,0),new Vector2(0.5f,0),
                new Vector2(-186,262),new Vector2(186,356));
            resultPop.GetComponent<Image>().color = new Color(0.008f,0.008f,0.020f,0.92f);
            var popStripe = UiFactory.Panel("ResultStripe",resultPop.transform,UiFactory.Crimson,
                Vector2.zero,new Vector2(0,1),Vector2.zero,new Vector2(14,0));
            popStripe.raycastTarget = false;
            var popGold = UiFactory.Panel("ResultGold",resultPop.transform,UiFactory.Gold,
                new Vector2(0,1),Vector2.one,new Vector2(0,-5),Vector2.zero);
            popGold.raycastTarget = false;
            resultText = UiFactory.Label("Result",resultPop.transform,"",46,UiFactory.GoldLight,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiFactory.SetRect(resultText,new Vector2(0,0.36f),Vector2.one,new Vector2(16,0),new Vector2(-8,-4));
            resultSub = UiFactory.Label("ResultSub",resultPop.transform,"",17,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiFactory.SetRect(resultSub,Vector2.zero,new Vector2(1,0.38f),new Vector2(22,4),new Vector2(-10,0));
            resultPop.SetActive(false);
            hudRoot.SetActive(false);
        }

        // Championship TV scoreboard: one table, two player rows,
        // remaining points big, legs / 3-dart average / last visit,
        // active thrower highlighted.
        void BuildScoreboard()
        {
            var table = UiFactory.Panel("Scoreboard",hudRoot.transform,new Color(0.008f,0.008f,0.020f,0.94f),
                new Vector2(0,1),new Vector2(1,1),new Vector2(6,-124),new Vector2(-6,-6));
            table.raycastTarget = false;
            var header = UiFactory.Panel("SbHeader",table.transform,UiFactory.Crimson,
                new Vector2(0,1),Vector2.one,new Vector2(0,-26),Vector2.zero);
            header.raycastTarget = false;
            sbTitle = UiFactory.Label("SbTitle",header.transform,"GD MISTRZOSTWA",14,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiFactory.SetRect(sbTitle,Vector2.zero,new Vector2(0.62f,1),new Vector2(12,0),Vector2.zero);
            sbFormat = UiFactory.Label("SbFormat",header.transform,"",13,UiFactory.GoldLight,TextAnchor.MiddleRight,FontStyle.Bold);
            UiFactory.SetRect(sbFormat,new Vector2(0.62f,0),Vector2.one,new Vector2(0,0),new Vector2(-12,0));
            // Column headers
            string[] cols = {"ZAWODNIK","ZOSTAŁO","LEGI","ŚREDNIA","WIZYTA"};
            float[] colX = {0.015f,0.335f,0.545f,0.665f,0.815f};
            float[] colW = {0.315f,0.205f,0.115f,0.145f,0.175f};
            for (int i = 0; i < cols.Length; i++)
            {
                var h = UiFactory.Label("SbCol"+i,table.transform,cols[i],10,UiFactory.Muted,
                    i==0?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter,FontStyle.Bold);
                UiFactory.SetRect(h,new Vector2(colX[i],1),new Vector2(colX[i]+colW[i],1),
                    new Vector2(i==0?12:0,-42),new Vector2(0,-26));
            }
            sbRowP = ScoreboardRow(table.transform,-84,
                out sbNameP,out sbScoreP,out sbLegsP,out sbAvgP,out sbVisitP);
            sbRowO = ScoreboardRow(table.transform,-124,
                out sbNameO,out sbScoreO,out sbLegsO,out sbAvgO,out sbVisitO);
        }
        Image ScoreboardRow(Transform parent,float topOffset,
            out Text name,out Text score,out Text legs,out Text avg,out Text visit)
        {
            var row = UiFactory.Panel("SbRow",parent,new Color(0.05f,0.02f,0.03f,0.85f),
                new Vector2(0,1),new Vector2(1,1),new Vector2(4,topOffset),new Vector2(-4,topOffset+38));
            row.raycastTarget = false;
            name = SbCell(row.transform,0.015f,0.315f,12,16,Color.white,TextAnchor.MiddleLeft);
            score = SbCell(row.transform,0.335f,0.205f,0,30,UiFactory.GoldLight,TextAnchor.MiddleCenter);
            legs = SbCell(row.transform,0.545f,0.115f,0,17,Color.white,TextAnchor.MiddleCenter);
            avg = SbCell(row.transform,0.665f,0.145f,0,16,Color.white,TextAnchor.MiddleCenter);
            visit = SbCell(row.transform,0.815f,0.175f,0,13,UiFactory.Muted,TextAnchor.MiddleCenter);
            return row;
        }
        Text SbCell(Transform parent,float x,float w,float leftPad,int size,Color color,TextAnchor anchor)
        {
            var label = UiFactory.Label("SbCell",parent,"",size,color,anchor,FontStyle.Bold);
            UiFactory.SetRect(label,new Vector2(x,0),new Vector2(x+w,1),new Vector2(leftPad,2),new Vector2(-2,-2));
            return label;
        }

        void ShowMenu(string tab)
        {
            sessionGeneration++;
            throwAnimating = false;
            StopAllCoroutines();
            aiCoroutine = null;
            if (projectileObject != null) { Destroy(projectileObject); projectileObject = null; }
            projectile = null;
            menuTab = tab;
            phase = GamePhase.Idle;
            if (aiCoroutine != null) { StopCoroutine(aiCoroutine); aiCoroutine = null; }
            menuRoot.SetActive(true);
            hudRoot.SetActive(false);
            modalRoot.SetActive(false);
            foreach (Transform child in menuRoot.transform.Find("Tabs"))
            {
                var button = child.GetComponent<Button>();
                bool active = child.name == "Tab_" + tab;
                button.image.color = active ? UiFactory.Crimson : UiFactory.CardLight;
                button.GetComponentInChildren<Text>().color = UiFactory.TextColor;
            }
            RenderMenu();
        }

        void RenderMenu()
        {
            foreach (Transform child in menuContent) Destroy(child.gameObject);
            var division = Catalog.Divisions[profile.divisionIndex];
            menuSubtitle.text = division.name + " · poziom " + profile.level + " · sezon " + profile.season;
            walletText.text = profile.credits + " kredytów\n" + profile.skillPoints + " pkt rozwoju";
            switch (menuTab)
            {
                case "career": RenderCareerTab(); break;
                case "training": RenderTrainingTab(); break;
                case "shop": RenderShopTab(); break;
                case "player": RenderPlayerTab(); break;
                case "stats": RenderStatsTab(); break;
                default: RenderHomeTab(); break;
            }
            Canvas.ForceUpdateCanvases();
        }

        GameObject Card(string title, string body, float height = 118f, bool featured = false)
        {
            var panel = UiFactory.Panel("Card",menuContent,featured ? UiFactory.CardLight : UiFactory.Card,
                Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);
            UiFactory.Layout(panel,height,1f);
            var titleLabel = UiFactory.Label("Title",panel.transform,title,21,UiFactory.TextColor,TextAnchor.UpperLeft,FontStyle.Bold);
            UiFactory.SetRect(titleLabel,new Vector2(0,0.64f),Vector2.one,new Vector2(16,0),new Vector2(-16,-8));
            var bodyLabel = UiFactory.Label("Body",panel.transform,body,16,UiFactory.Muted,TextAnchor.UpperLeft);
            UiFactory.SetRect(bodyLabel,Vector2.zero,new Vector2(1,0.66f),new Vector2(16,8),new Vector2(-16,0));
            return panel.gameObject;
        }
        Button MenuButton(Transform parent,string text,Action action,bool primary = false,float height = 66f)
        {
            var button = UiFactory.Button("Button",parent,text,
                primary ? UiFactory.Crimson : UiFactory.CardLight,
                UiFactory.TextColor,action,21);
            UiFactory.Layout(button,height,1f);
            return button;
        }
        Text SectionTitle(string text)
        {
            var label = UiFactory.Label("Section",menuContent,text,26,UiFactory.TextColor,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiFactory.Layout(label,42,1f);
            return label;
        }

        void RenderHomeTab()
        {
            var division = Catalog.Divisions[profile.divisionIndex];
            var next = CareerLogic.NewCareerMatch(profile);
            var dart = Catalog.EquippedDart(profile,out float weight);
            Card("Następny mecz: " + next.opponentName,
                division.name + " · " + division.venue + "\n501 double out · pierwszy do " + division.legsToWin +
                " legów · rywal śr. " + division.opponentAverage.ToString("0") +
                "\nNagroda " + division.reward + " kredytów i " + division.xp + " XP",150,true);
            MenuButton(menuContent,"★  GRAJ MECZ KARIERY",() => StartSession(CareerLogic.NewCareerMatch(profile)),true,80);
            MenuButton(menuContent,"◆  Sparing 501",() => StartSession(CareerLogic.NewCareerMatch(profile,true)));
            MenuButton(menuContent,"◆  Sparing 301 double out",() => StartSession(CareerLogic.NewCareerMatch(profile,true,301)));
            MenuButton(menuContent,"♛  TURNIEJ · sety do 2, legi do 3",() => StartSession(CareerLogic.NewCareerMatch(profile,false,501,true)),true,72);
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            bool dailyDone = profile.dailyDone && profile.dailyDate == today;
            MenuButton(menuContent,dailyDone ? "Wyzwanie dnia ukończone" : "Wyzwanie dnia: Grupowanie T20 (+60 kredytów)",
                () => { if (!dailyDone) StartSession(CareerLogic.NewTraining(profile,"grouping",true)); });
            Card("Twój zestaw",
                dart.brand + " " + dart.model + " · " + weight.ToString("0.#") + " g · wolfram " + dart.tungsten + "%\n" +
                Catalog.AccessoryById(profile.equippedFlight).name + " · " +
                Catalog.AccessoryById(profile.equippedShaft).name + " · " +
                Catalog.AccessoryById(profile.equippedPoint).name,112);
            Card("Jak rzucać",
                "1. Lewym analogiem celuj na żywo — celownik chodzi cały czas za palcem.\n" +
                "2. Przytrzymaj RZUT, żeby ładować siłę; analog dalej działa.\n" +
                "3. Puść RZUT w zielonej strefie — lotka leci od razu.",150);
            Card("Forma",
                "Średnia kariery " + profile.stats.Average.ToString("0.0") +
                " · checkout " + profile.stats.CheckoutPercent.ToString("0") + "%" +
                " · bilans " + profile.stats.wins + "–" + profile.stats.losses +
                "\nZmęczenie ręki " + Mathf.RoundToInt(fatigue.Value*100f) + "% · odpoczynek w menu je regeneruje.",112);
        }

        void RenderCareerTab()
        {
            SectionTitle("Droga do mistrzostwa świata");
            for (int i = 0; i < Catalog.Divisions.Count; i++)
            {
                var d = Catalog.Divisions[i];
                string state = i < profile.divisionIndex ? "Ukończona" : i == profile.divisionIndex ? "Aktualna" : "Zablokowana";
                string progress = i == profile.divisionIndex
                    ? "\nPunkty awansu " + profile.divisionPoints + "/" + (d.promotionPoints*2) : "";
                Card((i+1) + ". " + d.name + " · " + state,
                    d.venue + " · rywale śr. " + d.opponentAverage.ToString("0") +
                    " · do " + d.legsToWin + " legów · nagroda " + d.reward + progress,104,i == profile.divisionIndex);
            }
            if (profile.titles.Count > 0)
                Card("Tytuły",string.Join("\n",profile.titles),90 + profile.titles.Count*24,true);
            MenuButton(menuContent,"▶  Graj następny mecz",() => StartSession(CareerLogic.NewCareerMatch(profile)),true,64);
        }

        void RenderTrainingTab()
        {
            SectionTitle("Treningi 3D");
            foreach (var def in Catalog.Trainings)
            {
                var captured = def;
                int best = profile.TrainingBest(def.id);
                Card(def.name,
                    def.description + "\n" + def.darts + " lotek · nagroda do " + def.reward +
                    " kredytów · rozwija: " + CareerLogic.AttributeName(def.attributeId) +
                    (best >= 0 ? " · rekord " + best : ""),132);
                MenuButton(menuContent,"Start: " + def.name,() => StartSession(CareerLogic.NewTraining(profile,captured.id)),false,52);
            }
        }

        void RenderShopTab()
        {
            SectionTitle("Sklep z lotkami");
            var note = UiFactory.Label("Note",menuContent,
                "Modele, gramatury i ceny w kredytach są wzorowane na realnej ofercie rynkowej z grudnia 2026 r. i służą tylko do gry.",
                15,UiFactory.Muted);
            UiFactory.Layout(note,52,1f);
            var row = new GameObject("ShopRow",typeof(RectTransform),typeof(HorizontalLayoutGroup));
            row.transform.SetParent(menuContent,false);
            UiFactory.Layout(row.GetComponent<RectTransform>(),52,1f);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8; layout.childControlWidth = true; layout.childForceExpandWidth = true;
            var dartsButton = UiFactory.Button("Darts",row.transform,"Lotki",shopType=="darts"?UiFactory.Gold:UiFactory.CardLight,
                shopType=="darts"?new Color(0.08f,0.05f,0f):UiFactory.TextColor,() => { shopType="darts"; RenderMenu(); },18);
            var accButton = UiFactory.Button("Accessories",row.transform,"Akcesoria",shopType=="accessories"?UiFactory.Gold:UiFactory.CardLight,
                shopType=="accessories"?new Color(0.08f,0.05f,0f):UiFactory.TextColor,() => { shopType="accessories"; RenderMenu(); },18);

            if (shopType == "accessories") { RenderAccessories(); return; }

            var brands = new List<string>{"Wszystkie"};
            brands.AddRange(Catalog.Darts.Select(d => d.brand).Distinct());
            var brandRow = new GameObject("Brands",typeof(RectTransform),typeof(GridLayoutGroup));
            brandRow.transform.SetParent(menuContent,false);
            UiFactory.Layout(brandRow.GetComponent<RectTransform>(),112,1f);
            var brandGrid = brandRow.GetComponent<GridLayoutGroup>();
            brandGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; brandGrid.constraintCount = 4;
            brandGrid.cellSize = new Vector2(92,34); brandGrid.spacing = new Vector2(5,5);
            foreach (string brand in brands)
            {
                string captured = brand;
                UiFactory.Button("Brand",brandRow.transform,brand,shopBrand==brand?UiFactory.Gold:UiFactory.CardLight,
                    shopBrand==brand?new Color(0.08f,0.05f,0f):UiFactory.TextColor,
                    () => { shopBrand=captured; RenderMenu(); },14);
            }

            foreach (var dart in Catalog.Darts.Where(d => shopBrand=="Wszystkie" || d.brand==shopBrand).OrderBy(d => d.price))
            {
                var captured = dart;
                if (!selectedWeights.TryGetValue(dart.id,out float weight)) weight = dart.weights[0];
                string key = dart.Key(weight);
                bool owned = profile.ownedDarts.Contains(key);
                bool equipped = profile.equippedDartKey == key;
                Card(dart.brand + " " + dart.model,
                    weight.ToString("0.#") + " g · wolfram " + dart.tungsten + "% · grip " + dart.grip + "/5 · " +
                    dart.lengthMm.ToString("0.#") + " × " + dart.diameterMm.ToString("0.#") + " mm\n" + dart.description +
                    "\n" + (owned ? (equipped ? "Wybrany zestaw" : "Posiadasz ten zestaw") : dart.price + " kredytów"),154,equipped);
                var weightRow = new GameObject("Weights",typeof(RectTransform),typeof(HorizontalLayoutGroup));
                weightRow.transform.SetParent(menuContent,false);
                UiFactory.Layout(weightRow.GetComponent<RectTransform>(),44,1f);
                var weightLayout = weightRow.GetComponent<HorizontalLayoutGroup>();
                weightLayout.spacing = 6; weightLayout.childControlWidth = true; weightLayout.childForceExpandWidth = true;
                foreach (float w in dart.weights)
                {
                    float capturedWeight = w;
                    UiFactory.Button("Weight",weightRow.transform,w.ToString("0.#")+" g",
                        Mathf.Approximately(w,weight)?UiFactory.Gold:UiFactory.CardLight,
                        Mathf.Approximately(w,weight)?new Color(0.08f,0.05f,0f):UiFactory.TextColor,
                        () => { selectedWeights[captured.id]=capturedWeight; RenderMenu(); },16);
                }
                MenuButton(menuContent,
                    equipped ? "Wybrany" : owned ? "Wybierz zestaw" : "Kup za " + dart.price + " kredytów",
                    () => BuyOrEquipDart(captured,weight),equipped || !owned,52);
            }
        }

        void RenderAccessories()
        {
            foreach (var acc in Catalog.Accessories.OrderBy(a => a.type).ThenBy(a => a.price))
            {
                var captured = acc;
                bool owned = profile.ownedAccessories.Contains(acc.id);
                bool equipped = profile.equippedFlight == acc.id || profile.equippedShaft == acc.id || profile.equippedPoint == acc.id;
                string typeName = acc.type=="flight"?"Piórka":acc.type=="shaft"?"Shaft":"Grot";
                Card(typeName + ": " + acc.brand + " " + acc.name,
                    acc.description + "\nStabilność " + acc.stability.ToString("+0.0;-0.0;0") +
                    " · kontrola " + acc.control.ToString("+0.0;-0.0;0") +
                    " · " + (owned ? (equipped?"Wybrane":"Posiadasz") : acc.price+" kredytów"),126,equipped);
                MenuButton(menuContent,equipped?"Wybrane":owned?"Wybierz":"Kup za "+acc.price+" kredytów",
                    () => BuyOrEquipAccessory(captured),equipped || !owned,52);
            }
        }

        void BuyOrEquipDart(DartItem dart,float weight)
        {
            string key = dart.Key(weight);
            if (!profile.ownedDarts.Contains(key))
            {
                if (profile.credits < dart.price) { ShowModal("Za mało kredytów","Brakuje Ci " + (dart.price-profile.credits) + " kredytów. Wygraj mecz albo ukończ trening."); return; }
                ShowModal("Kupić zestaw?",dart.brand+" "+dart.model+" · "+weight.ToString("0.#")+" g\nCena: "+dart.price+" kredytów",() => {
                    if (profile.ownedDarts.Contains(key) || profile.credits < dart.price) { RenderMenu(); return; }
                    profile.credits -= dart.price;
                    profile.ownedDarts.Add(key);
                    profile.equippedDartKey = key;
                    var notes = new List<string>();
                    CareerLogic.Unlock(profile,"collector",profile.ownedDarts.Count>=6,notes);
                    SaveProfile(); SpawnHandDart(); RenderMenu();
                    if (notes.Count > 0) ShowModal("Osiągnięcie", string.Join("\n", notes));
                });
                return;
            }
            profile.equippedDartKey = key; SaveProfile(); SpawnHandDart(); RenderMenu();
        }
        void BuyOrEquipAccessory(AccessoryItem acc)
        {
            if (!profile.ownedAccessories.Contains(acc.id))
            {
                if (profile.credits < acc.price) { ShowModal("Za mało kredytów","Brakuje Ci " + (acc.price-profile.credits) + " kredytów."); return; }
                ShowModal("Kupić akcesorium?",acc.brand+" "+acc.name+"\nCena: "+acc.price+" kredytów",() => {
                    if (profile.ownedAccessories.Contains(acc.id) || profile.credits < acc.price) { RenderMenu(); return; }
                    profile.credits -= acc.price; profile.ownedAccessories.Add(acc.id);
                    EquipAccessory(acc); SaveProfile(); SpawnHandDart(); RenderMenu();
                });
                return;
            }
            EquipAccessory(acc); SaveProfile(); SpawnHandDart(); RenderMenu();
        }
        void EquipAccessory(AccessoryItem acc)
        {
            if (acc.type=="flight") profile.equippedFlight = acc.id;
            else if (acc.type=="shaft") profile.equippedShaft = acc.id;
            else profile.equippedPoint = acc.id;
        }

        void RenderPlayerTab()
        {
            SectionTitle("Zawodnik · poziom " + profile.level);
            Card("Postęp","XP " + profile.xp + "/" + CareerLogic.XpForLevel(profile.level) +
                " · punkty rozwoju " + profile.skillPoints +
                "\nKażdy atrybut realnie zmienia zachowanie celownika, mocy albo rzutu.",104,true);
            foreach (var item in new[]{
                ("accuracy","Celność","Mniejszy błąd wypuszczenia lotki."),
                ("stability","Stabilność","Mniejsze chwianie celownika."),
                ("control","Kontrola","Precyzyjniejszy analog i mniej ściągania rzutu."),
                ("consistency","Powtarzalność","Równiejsze rzuty i szybsza regeneracja ręki."),
                ("focus","Koncentracja","Mniejszy wpływ presji i finishów."),
                ("powerControl","Kontrola mocy","Wolniejszy, spokojniejszy wskaźnik POWER.")})
            {
                string id = item.Item1;
                float value = profile.attributes.Get(id);
                Card(item.Item2 + " · " + Mathf.RoundToInt(value) + "/100",item.Item3,86);
                var barBg = UiFactory.Panel("AttrBar",menuContent,new Color(1,1,1,0.13f),Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);
                UiFactory.Layout(barBg,16,1f);
                var fill = UiFactory.Panel("Fill",barBg.transform,UiFactory.Gold,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
                fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value/100f),1f);
                if (profile.skillPoints > 0 && value < 100f)
                    MenuButton(menuContent,"+1 " + item.Item2 + " (1 pkt)",() => {
                        if (profile.skillPoints<=0) return;
                        profile.skillPoints--; profile.attributes.Add(id,1f); SaveProfile(); RenderMenu();
                    },false,48);
            }
            SectionTitle("Ustawienia");
            MenuButton(menuContent,"Czułość analoga: " + profile.sensitivity.ToString("0.00") + "  (zmień)",() => {
                profile.sensitivity = profile.sensitivity >= 1.55f ? 0.65f : profile.sensitivity + 0.15f;
                SaveProfile(); RenderMenu();
            });
            MenuButton(menuContent,"Jakość grafiki: " + (profile.quality==0?"Oszczędna":profile.quality==2?"Ultra":"Wysoka"),() => {
                profile.quality = (profile.quality+1)%3; ApplyQuality(); SaveProfile(); RenderMenu();
            });
            MenuButton(menuContent,"Kamera podążająca: " + (profile.cameraFollow?"włączona":"wyłączona"),() => {
                profile.cameraFollow=!profile.cameraFollow; SaveProfile(); RenderMenu();
            });
            MenuButton(menuContent,"Dźwięk: " + (profile.sound?"włączony":"wyłączony"),() => {
                profile.sound=!profile.sound; SaveProfile(); RenderMenu();
            });
            MenuButton(menuContent,"Resetuj karierę",() => ShowModal("Resetować karierę?",
                "Usunie poziom, kredyty, sprzęt i statystyki tej gry. Tej operacji nie można cofnąć.",() => {
                    SaveSystem.Delete(); profile = new CareerProfile(); profile.Normalize();
                    fatigue.Reset(); selectedWeights.Clear(); shopBrand = "Wszystkie"; shopType = "darts";
                    session = CareerLogic.NewCareerMatch(profile); statsSnapshot = null;
                    SaveProfile(); SpawnHandDart(); RenderMenu();
                }));
        }

        void RenderStatsTab()
        {
            SectionTitle("Statystyki kariery");
            var s = profile.stats;
            Card("Mecze","Bilans " + s.wins + "–" + s.losses + " · legi " + s.legsWon + ":" + s.legsLost +
                "\nŚrednia " + s.Average.ToString("0.0") + " · first 9 " + s.First9Average.ToString("0.0"),104,true);
            Card("Rzuty","Lotki " + s.darts + " · wizyty 100+ " + s.visits100 + " · 140+ " + s.visits140 +
                " · 180: " + s.count180 + " · odbicia " + s.bounceOuts,96);
            Card("Finisze","Checkout " + s.CheckoutPercent.ToString("0") + "% (" + s.checkoutHits + "/" + s.checkoutAttempts + ")" +
                "\nNajwyższy checkout " + s.highestCheckout +
                (s.bestLegDarts>0 ? " · najlepszy leg " + s.bestLegDarts + " lotek" : ""),104);
            Card("Treningi","Ukończone " + s.trainings + " · punkty treningowe " + s.trainingPoints +
                "\nZestawy lotek " + profile.ownedDarts.Count + " · osiągnięcia " + profile.achievements.Count + "/10",96);
            if (profile.achievements.Count > 0)
                Card("Osiągnięcia",string.Join("\n",profile.achievements.Select(CareerLogic.AchievementName)),70+profile.achievements.Count*25);
            if (profile.history.Count > 0)
                Card("Ostatnie wyniki",string.Join("\n",profile.history.Take(12)),70+Mathf.Min(12,profile.history.Count)*25);
        }

        void ShowModal(string title,string body,Action confirm = null)
        {
            foreach (Transform child in modalRoot.transform) Destroy(child.gameObject);
            modalRoot.SetActive(true);
            var shade = UiFactory.Panel("Shade",modalRoot.transform,new Color(0,0,0,0.68f),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var panel = UiFactory.Panel("Panel",shade.transform,UiFactory.Card,
                new Vector2(0.5f,0.5f),new Vector2(0.5f,0.5f),new Vector2(-176,-170),new Vector2(176,170));
            var titleLabel = UiFactory.Label("Title",panel.transform,title,27,UiFactory.TextColor,TextAnchor.UpperLeft,FontStyle.Bold);
            UiFactory.SetRect(titleLabel,new Vector2(0,0.72f),Vector2.one,new Vector2(20,0),new Vector2(-20,-18));
            var bodyLabel = UiFactory.Label("Body",panel.transform,body,19,UiFactory.Muted,TextAnchor.UpperLeft);
            UiFactory.SetRect(bodyLabel,new Vector2(0,0.30f),new Vector2(1,0.74f),new Vector2(20,0),new Vector2(-20,0));
            if (confirm != null)
            {
                var ok = UiFactory.Button("Confirm",panel.transform,"Potwierdź",UiFactory.Gold,new Color(0.08f,0.05f,0f),() => {
                    modalRoot.SetActive(false); confirm();
                },20);
                UiFactory.SetRect(ok,new Vector2(0,0),new Vector2(0.52f,0),new Vector2(20,20),new Vector2(-6,82));
                var cancel = UiFactory.Button("Cancel",panel.transform,"Anuluj",UiFactory.CardLight,UiFactory.TextColor,
                    () => modalRoot.SetActive(false),20);
                UiFactory.SetRect(cancel,new Vector2(0.52f,0),Vector2.zero,new Vector2(6,20),new Vector2(-20,82));
                cancel.GetComponent<RectTransform>().anchorMax = new Vector2(1,0);
            }
            else
            {
                var ok = UiFactory.Button("Ok",panel.transform,"OK",UiFactory.Gold,new Color(0.08f,0.05f,0f),
                    () => modalRoot.SetActive(false),20);
                UiFactory.SetRect(ok,new Vector2(0,0),new Vector2(1,0),new Vector2(20,20),new Vector2(-20,82));
            }
        }

        void StartSession(MatchSession newSession)
        {
            sessionGeneration++;
            throwAnimating = false;
            StopAllCoroutines();
            aiCoroutine = null;
            if (projectileObject != null) { Destroy(projectileObject); projectileObject = null; }
            projectile = null;
            session = newSession;
            lastVisitPlayer = "—"; lastVisitOpponent = "—";
            // Snapshot career stats so abandoning a match cannot farm them.
            statsSnapshot = JsonUtility.FromJson<CareerStats>(JsonUtility.ToJson(profile.stats));
            ClearBoardDarts();
            menuRoot.SetActive(false);
            hudRoot.SetActive(true);
            modalRoot.SetActive(false);
            phase = GamePhase.Aiming;
            power.Reset();
            aim = DartboardScoring.TargetCoords(CurrentTargetLabel());
            aimVelocity = Vector2.zero;
            SpawnHandDart();
            UpdateHud(session.lastMessage);
            if (session.kind != SessionKind.Training && !session.playerTurn)
                aiCoroutine = StartCoroutine(AiTurn(sessionGeneration));
        }

        void ExitToMenu()
        {
            if (phase == GamePhase.Throwing) return;
            ShowModal("Wyjść z rozgrywki?","Bieżąca rozgrywka zostanie porzucona bez nagrody. Postęp kariery i zmęczenie ręki są zapisane.",
                () => {
                    if (statsSnapshot != null && session != null && !session.finished)
                        profile.stats = statsSnapshot;
                    statsSnapshot = null;
                    SaveProfile(); ShowMenu(menuTab);
                });
        }

        string CurrentTargetLabel()
        {
            if (session == null) return "T20";
            if (session.kind == SessionKind.Training) return CareerLogic.TrainingTarget(session);
            int remaining = session.playerTurn ? session.playerScore : session.opponentScore;
            string route = DartboardScoring.CheckoutSuggestion(remaining,Mathf.Max(1,3-session.visitValues.Count));
            return string.IsNullOrEmpty(route) ? "T20" : route.Split(' ')[0];
        }

        void SpawnHandDart()
        {
            if (refs == null) return;
            if (refs.handDart != null) Destroy(refs.handDart);
            var dart = Catalog.EquippedDart(profile,out float weight);
            refs.handDart = DartFactory.Create(dart,weight,profile,false);
            refs.handDart.transform.localScale = Vector3.one;
            refs.handDart.transform.SetParent(refs.boardDartsRoot.parent,false);
            UpdateHandDart();
        }
        void ClearBoardDarts()
        {
            foreach (var dart in boardDarts) if (dart != null) Destroy(dart);
            boardDarts.Clear(); boardDartPositions.Clear();
        }

        void Update()
        {
            if (profile == null || session == null || hudRoot == null || refs == null) return;
            float dt = Mathf.Min(Time.deltaTime,0.05f);
            pressure = PressureSystem.Evaluate(session,profile.attributes);
            bool playerAiming = hudRoot.activeSelf && session != null && !session.finished &&
                (session.kind == SessionKind.Training || session.playerTurn) &&
                (phase == GamePhase.Aiming || phase == GamePhase.PowerCharging || phase == GamePhase.ThrowReady);
            fatigue.Update(dt,playerAiming,profile.attributes,pressure);
            Catalog.EquipmentEffect(profile,out float equipmentStability,out _);
            currentSway = sway.Evaluate(Time.time,profile.attributes,fatigue.Value,pressure,equipmentStability);

            if (playerAiming)
            {
                Vector2 input = joystick != null ? joystick.Value : Vector2.zero;
                float control = Mathf.Clamp01(profile.attributes.control/100f);
                float maxSpeed = Mathf.Lerp(0.34f,0.52f,control) * profile.sensitivity;
                float acceleration = Mathf.Lerp(9f,15f,control);
                Vector2 desired = input * maxSpeed;
                aimVelocity = Vector2.Lerp(aimVelocity,desired,1f-Mathf.Exp(-acceleration*dt));
                if (input.sqrMagnitude < 0.001f) aimVelocity *= Mathf.Exp(-dt*Mathf.Lerp(3f,8f,control));
                aim += aimVelocity * dt;
                aim = new Vector2(Mathf.Clamp(aim.x,-0.27f,0.27f),Mathf.Clamp(aim.y,-0.27f,0.27f));
            }

            if (phase == GamePhase.PowerCharging)
            {
                float shown = power.Update(dt,profile.attributes,fatigue.Value,pressure);
                SetPowerMeter(shown);
            }

            UpdateAimVisuals();
            UpdateHandDart();
            UpdateProjectile(dt);
            UpdateCamera(dt);
            if (hudRoot.activeSelf) UpdateMeters();
            SceneBuilder.AnimateCrowd(Time.time);
            SceneBuilder.AnimatePeople(Time.time,
                session != null && !session.playerTurn && session.kind != SessionKind.Training);
            if (refs.ledMaterial != null && refs.ledMaterial.HasProperty("_EmissionColor"))
                refs.ledMaterial.SetColor("_EmissionColor",new Color(1f,0.78f,0.34f)*(0.42f+Mathf.Sin(Time.time*2.2f)*0.05f));
        }

        void UpdateAimVisuals()
        {
            if (refs == null || session == null) return;
            Vector2 shownAim = aim + currentSway;
            bool visible = hudRoot.activeSelf && !session.finished &&
                (session.kind == SessionKind.Training || session.playerTurn) &&
                phase != GamePhase.Throwing && phase != GamePhase.Scoring;
            refs.aimRing.gameObject.SetActive(visible);
            refs.targetRing.gameObject.SetActive(visible);
            refs.aimRing.position = new Vector3(-shownAim.x,DartboardDimensions.BullHeight+shownAim.y,0.007f);
            Vector2 target = DartboardScoring.TargetCoords(CurrentTargetLabel());
            refs.targetRing.position = new Vector3(-target.x,DartboardDimensions.BullHeight+target.y,0.006f);
            float pulse = 1f + Mathf.Sin(Time.time*5.2f)*0.14f;
            string label = CurrentTargetLabel();
            float baseScale = label=="Bull"?1.35f:label.StartsWith("D")?0.82f:label.StartsWith("T")?0.78f:1.25f;
            refs.targetRing.localScale = Vector3.one * pulse * baseScale;
            if (crosshair != null)
            {
                crosshair.gameObject.SetActive(visible);
                Vector3 screen = refs.camera.WorldToScreenPoint(new Vector3(-shownAim.x,DartboardDimensions.BullHeight+shownAim.y,0f));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    hudRoot.GetComponent<RectTransform>(),screen,null,out Vector2 local);
                crosshair.anchoredPosition = local;
            }
        }

        Vector3 HandPosition()
        {
            // Dart alone (no hand), small in the lower-right of frame.
            // World -x is screen-right; camera z=1.78.
            return new Vector3(-0.080f - aim.x*0.04f,1.62f + aim.y*0.04f + Mathf.Sin(Time.time*1.8f)*0.002f,0.90f);
        }
        void UpdateHandDart()
        {
            if (refs == null || refs.handDart == null) return;
            bool visible = hudRoot.activeSelf && session != null && !session.finished &&
                (session.kind == SessionKind.Training || session.playerTurn) &&
                (throwAnimating || (phase != GamePhase.Throwing && phase != GamePhase.Scoring));
            refs.handDart.SetActive(visible);
            if (!visible || throwAnimating) return;
            Vector3 hand = HandPosition();
            refs.handDart.transform.position = hand;
            Vector2 shownAim = aim + currentSway;
            Vector3 look = new Vector3(-shownAim.x,DartboardDimensions.BullHeight+shownAim.y,0f);
            refs.handDart.transform.rotation = Quaternion.LookRotation((look-hand).normalized,Vector3.up);
        }

        void BeginPower()
        {
            if (!CanPlayerAct() || phase != GamePhase.Aiming) return;
            phase = GamePhase.PowerCharging;
            power.Begin();
            SetPowerMeter(power.Value);
            UpdateHud("Trzymaj siłę — puść, aby rzucić. Analog działa cały czas.");
            UpdateHud();
        }
        void ReleaseThrow()
        {
            if (phase != GamePhase.PowerCharging) return;
            float confirmed = power.Confirm(profile.attributes,fatigue.Value,rng);
            phase = GamePhase.ThrowReady;
            SetPowerMeter(confirmed);
            ExecuteThrow();
        }
        bool CanPlayerAct()
        {
            return hudRoot.activeSelf && session != null && !session.finished && projectile == null &&
                (session.kind == SessionKind.Training || session.playerTurn) &&
                (phase == GamePhase.Aiming || phase == GamePhase.ThrowReady || phase == GamePhase.PowerCharging);
        }

        void ExecuteThrow()
        {
            if (!CanPlayerAct()) return;
            if (phase != GamePhase.ThrowReady)
            {
                UpdateHud("Przytrzymaj RZUT, żeby ładować siłę, i puść, aby rzucić.");
                return;
            }
            Catalog.EquipmentEffect(profile,out float equipmentStability,out float equipmentControl);
            float accuracy = Mathf.Clamp01(profile.attributes.accuracy/100f);
            float consistency = Mathf.Clamp01(profile.attributes.consistency/100f);
            float sigma = Mathf.Lerp(0.016f,0.0038f,accuracy)
                        * Mathf.Lerp(1.22f,0.78f,consistency)
                        * (1f + fatigue.Value*config.fatigueAccuracyPenalty)
                        * (1f + pressure*Mathf.Lerp(0.55f,0.16f,Mathf.Clamp01(profile.attributes.focus/100f)))
                        * Mathf.Clamp(1f-equipmentStability*0.025f,0.86f,1.10f);
            Vector2 releaseError = new Vector2(CareerLogic.Gaussian(rng),CareerLogic.Gaussian(rng)) * sigma;
            Vector2 aimPoint2D = aim + currentSway + releaseError;
            float speed = power.SpeedFor(power.ConfirmedValue);
            float lateral = -aimVelocity.x*0.10f*(1f-equipmentControl*0.04f);
            fatigue.AddThrowEffort(power.ConfirmedValue);
            phase = GamePhase.Throwing;
            StartCoroutine(ThrowAnimation(aimPoint2D,speed,lateral,sessionGeneration));
        }

        // Short, readable throwing motion: draw back, drive forward and
        // release. The launch itself uses the aim/power captured at THROW,
        // so the animation never changes where the dart goes.
        IEnumerator ThrowAnimation(Vector2 aimPoint2D,float speed,float lateral,int generation)
        {
            throwAnimating = true;
            Vector3 startHand = HandPosition();
            float duration = 0.24f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (generation != sessionGeneration) { throwAnimating = false; yield break; }
                float k = t / duration;
                float back = Mathf.Sin(Mathf.Clamp01(k / 0.45f) * Mathf.PI * 0.5f);
                float forward = Mathf.Clamp01((k - 0.45f) / 0.55f);
                forward = forward * forward * (3f - 2f * forward);
                if (refs != null && refs.handDart != null)
                {
                    refs.handDart.SetActive(true);
                    refs.handDart.transform.position = startHand +
                        new Vector3(0f, back * 0.035f - forward * 0.055f,
                            back * 0.06f - forward * 0.26f);
                    Vector3 look = new Vector3(-aimPoint2D.x,
                        DartboardDimensions.BullHeight + aimPoint2D.y, 0f);
                    refs.handDart.transform.rotation = Quaternion.LookRotation(
                        (look - refs.handDart.transform.position).normalized, Vector3.up) *
                        Quaternion.Euler(-forward * 38f, 0f, 0f);
                }
                yield return null;
            }
            throwAnimating = false;
            if (generation != sessionGeneration) yield break;
            LaunchDart(true,aimPoint2D,speed,lateral);
        }

        void LaunchDart(bool isPlayer,Vector2 aimPoint2D,float speed,float lateralVelocity = 0f)
        {
            phase = GamePhase.Throwing;
            projectileIsPlayer = isPlayer;
            projectilePower = Mathf.Clamp01((speed - config.minimumSpeed) /
                Mathf.Max(0.01f, config.maximumSpeed - config.minimumSpeed));
            Vector3 start = isPlayer ? HandPosition() : new Vector3(0.055f,1.46f,1.52f);
            Vector3 aimPoint = new Vector3(-aimPoint2D.x,DartboardDimensions.BullHeight+aimPoint2D.y,0f);
            Vector3 velocity = DartFlightModel.LaunchVelocity(start,aimPoint,speed,config,lateralVelocity);
            DartItem dart; float weight;
            if (isPlayer) dart = Catalog.EquippedDart(profile,out weight);
            else { dart = Catalog.DartById("winmau-mvg-exact"); weight = 23f; }
            projectileObject = DartFactory.Create(dart,weight,profile,!isPlayer);
            projectileObject.transform.SetParent(refs.boardDartsRoot.parent,false);
            projectileObject.transform.position = start;
            projectileObject.transform.rotation = Quaternion.LookRotation(velocity.normalized,Vector3.up);
            if (isPlayer && refs.handDart != null) refs.handDart.SetActive(false);
            projectile = new DartFlightModel(config,start,velocity,weight/1000f,
                new Vector3(CareerLogic.Gaussian(rng)*0.4f,CareerLogic.Gaussian(rng)*0.4f,0f));
            projectileAccumulator = 0f;
            PlaySound("throw");
            UpdateHud(isPlayer ? "Lotka leci..." : session.opponentName + " rzuca...");
        }

        void UpdateProjectile(float dt)
        {
            if (projectile == null || projectileObject == null) return;
            projectileAccumulator += dt;
            int guard = 0;
            while (projectileAccumulator >= DartFlightModel.FixedDelta && guard++ < 40)
            {
                projectileAccumulator -= DartFlightModel.FixedDelta;
                Vector3 previous = projectile.State.position;
                if (projectile.State.bounced)
                {
                    projectile.StepBounced(DartFlightModel.FixedDelta);
                    projectileObject.transform.position = projectile.State.position;
                    projectileObject.transform.rotation = projectile.State.rotation;
                    if (projectile.State.age > 1.15f)
                    {
                        Destroy(projectileObject); projectileObject = null; projectile = null;
                        projectileAccumulator = 0f;
                        UpdateHud();
                        return;
                    }
                    continue;
                }
                projectile.Step(DartFlightModel.FixedDelta);
                Vector3 current = projectile.State.position;
                if (previous.z > 0f && current.z <= 0f)
                {
                    float alpha = previous.z / Mathf.Max(0.0001f,previous.z-current.z);
                    Vector3 hit = Vector3.Lerp(previous,current,alpha);
                    FinalizeImpact(hit);
                    return;
                }
                if (projectile.State.age > 2.2f)
                {
                    FinalizeImpact(new Vector3(current.x,current.y,0f),true);
                    return;
                }
            }
            if (projectile != null && projectileObject != null)
            {
                projectileObject.transform.position = projectile.State.position;
                projectileObject.transform.rotation = projectile.State.rotation;
            }
        }

        void FinalizeImpact(Vector3 hit,bool forcedMiss = false)
        {
            // Board coordinates are seen by the player (positive x = right,
            // sector 1 right of 20). The camera looks along -Z, so a point on
            // the player's right has negative world x: convert, do not mirror
            // the score. Visual placement below converts back with -x.
            float x = -hit.x;
            float y = hit.y - DartboardDimensions.BullHeight;
            var score = DartboardScoring.ScoreAt(x,y);
            bool bounce = forcedMiss || score.radius > 0.288f;
            var dart = projectileIsPlayer ? Catalog.EquippedDart(profile,out _) : Catalog.DartById("winmau-mvg-exact");
            if (!bounce && score.radius <= DartboardDimensions.ScoringRadius && score.wireDistance < 0.00125f)
            {
                float chance = Mathf.Clamp(0.38f - (dart.grip-3)*0.045f,0.10f,0.52f);
                bounce = rng.NextDouble() < chance;
            }
            float nearest = float.MaxValue; Vector2 nearestPos = Vector2.zero;
            foreach (var pos in boardDartPositions)
            {
                float dist = Vector2.Distance(new Vector2(x,y),pos);
                if (dist < nearest) { nearest = dist; nearestPos = pos; }
            }
            if (!bounce && nearest < 0.0105f)
            {
                if (rng.NextDouble() < 0.18) bounce = true;
                else
                {
                    Vector2 delta = new Vector2(x,y) - nearestPos;
                    if (delta.sqrMagnitude < 0.000001f) delta = Vector2.right;
                    Vector2 deflected = new Vector2(x,y) + delta.normalized * 0.007f;
                    x = deflected.x; y = deflected.y;
                    score = DartboardScoring.ScoreAt(x,y);
                }
            }
            if (!bounce && score.radius <= DartboardDimensions.ScoringRadius && projectilePower < 0.30f && rng.NextDouble() < 0.35)
                bounce = true;

            phase = GamePhase.Scoring;
            impactTimer = Time.time;
            if (bounce)
            {
                score = new DartScore(0,1,"Odbicie",false,x,y) { bounce = true, wireDistance = score.wireDistance };
                projectile.BounceFromBoard(new Vector3(-x,DartboardDimensions.BullHeight+y,0f),rng);
                PlaySound("wire");
                if (projectileIsPlayer) Handheld.Vibrate();
            }
            else
            {
                float penetration = Mathf.Clamp(0.007f + projectilePower*0.010f,0.008f,0.019f);
                projectileObject.transform.position = new Vector3(-x,DartboardDimensions.BullHeight+y,-penetration);
                float droop = Mathf.Clamp(0.055f + (dart.weights[0])*0.0016f - projectilePower*0.025f,0.035f,0.11f);
                Vector3 dir = new Vector3(projectile.State.velocity.x*0.018f,-droop,-1f).normalized;
                projectileObject.transform.rotation = Quaternion.LookRotation(dir,Vector3.up);
                projectileObject.transform.SetParent(refs.boardDartsRoot,true);
                boardDarts.Add(projectileObject);
                boardDartPositions.Add(new Vector2(x,y));
                projectileObject = null;
                projectile = null;
                PlaySound("thud");
                if (projectileIsPlayer && score.value >= 50) Handheld.Vibrate();
            }
            StartCoroutine(AfterDart(projectileIsPlayer,score,sessionGeneration));
        }

        IEnumerator AfterDart(bool isPlayer,DartScore score,int generation)
        {
            var labelsBefore = new List<string>(session.visitLabels);
            int totalBefore = session.VisitTotal;
            var outcome = CareerLogic.ApplyDart(profile,session,isPlayer,score);
            if (session.kind == SessionKind.Training)
            {
                lastVisitPlayer = score.label + " = " + score.value;
            }
            else if (outcome.bust)
            {
                if (isPlayer) lastVisitPlayer = "BUST = 0"; else lastVisitOpponent = "BUST = 0";
            }
            else
            {
                labelsBefore.Add(score.label);
                string visitText = string.Join(" ",labelsBefore) + " = " + (totalBefore + score.value);
                if (isPlayer) lastVisitPlayer = visitText; else lastVisitOpponent = visitText;
            }
            session.lastMessage = outcome.message;
            ShowResult(score,outcome.message,isPlayer,outcome);
            if (score.value >= 100 || outcome.legEnded) PlaySound("cheer");
            else if (score.value >= 40) PlaySound("good");
            UpdateHud(outcome.message);
            yield return new WaitForSeconds(outcome.visitEnded || outcome.legEnded ? 1.05f : 0.48f);
            if (generation != sessionGeneration) yield break;

            if (outcome.matchEnded)
            {
                yield return new WaitForSeconds(0.45f);
                if (generation != sessionGeneration) yield break;
                FinishCurrentSession();
                yield break;
            }
            if (outcome.visitEnded || outcome.legEnded)
            {
                ClearBoardDarts();
                power.Reset(); SetPowerMeter(power.Value);
                aim = DartboardScoring.TargetCoords(CurrentTargetLabel());
                aimVelocity = Vector2.zero;
                if (session.kind != SessionKind.Training && !session.playerTurn)
                {
                    phase = GamePhase.OpponentTurn;
                    UpdateHud(session.opponentName + " przy tarczy.");
                    if (aiCoroutine == null)
                        aiCoroutine = StartCoroutine(AiTurn(sessionGeneration));
                }
                else
                {
                    phase = GamePhase.Aiming;
                    SpawnHandDart();
                    UpdateHud(outcome.message);
                }
            }
            else
            {
                phase = isPlayer || session.kind == SessionKind.Training ? GamePhase.Aiming : GamePhase.OpponentTurn;
                if (isPlayer) SpawnHandDart();
                UpdateHud(outcome.message);
            }
        }

        IEnumerator AiTurn(int generation)
        {
            yield return new WaitForSeconds(0.65f);
            if (generation != sessionGeneration) yield break;
            while (generation == sessionGeneration && session != null && !session.finished && !session.playerTurn && hudRoot.activeSelf)
            {
                Vector2 target = CareerLogic.AiTarget(session,rng,out _);
                float aiPower = Mathf.Clamp01(config.idealPower + CareerLogic.Gaussian(rng)*0.025f);
                power.Reset();
                LaunchDart(false,target,power.SpeedFor(aiPower));
                while (projectile != null || phase == GamePhase.Throwing || phase == GamePhase.Scoring)
                    yield return null;
                if (session.playerTurn || session.finished) break;
                yield return new WaitForSeconds(0.42f);
            }
            aiCoroutine = null;
        }

        void FinishCurrentSession()
        {
            phase = GamePhase.Finished;
            var notes = CareerLogic.FinishSession(profile,session);
            SaveProfile();
            string title = session.kind == SessionKind.Training ? "Trening ukończony"
                : session.playerWon ? "Wygrana" : "Koniec meczu";
            string body = session.kind == SessionKind.Training
                ? session.title + ": " + session.trainingScore + " pkt\n" + string.Join("\n",notes)
                : session.title + " vs " + session.opponentName + " · " + session.playerLegs + ":" + session.opponentLegs +
                  "\n" + string.Join("\n",notes);
            ShowModal(title,body,() => ShowMenu(session.kind == SessionKind.Training ? "training" : "home"));
        }

        void ShowResult(DartScore score,string message,bool isPlayer,DartOutcome outcome)
        {
            if (score.bounce)
            {
                resultText.text = "ODBICIE · 0 PKT";
            }
            else if (outcome.bust)
            {
                resultText.text = "BUST!";
            }
            else if (outcome.checkout)
            {
                resultText.text = "CHECKOUT " + outcome.checkoutValue + "!";
            }
            else
            {
                resultText.text = score.label + "  ·  " + score.value + " PKT";
            }
            if (session.kind == SessionKind.Training)
            {
                resultSub.text = "Wynik treningu: " + session.trainingScore + " pkt";
            }
            else
            {
                int remaining = isPlayer ? session.playerScore : session.opponentScore;
                string visit = isPlayer ? lastVisitPlayer : lastVisitOpponent;
                resultSub.text = (isPlayer ? "TY" : ShortHudName(session.opponentName).ToUpperInvariant()) +
                    " · wizyta " + visit + " · zostało " + remaining;
            }
            resultPop.SetActive(true);
            StopCoroutine(nameof(HideResult));
            StartCoroutine(HideResult());
        }
        IEnumerator HideResult()
        {
            yield return new WaitForSeconds(1.35f);
            if (resultPop != null) resultPop.SetActive(false);
        }

        void UpdateCamera(float dt)
        {
            if (refs == null || refs.camera == null) return;
            Vector3 desiredPos = new Vector3(0f,1.82f,1.78f);
            Vector3 desiredLook = new Vector3(0f,1.88f,0f);
            if (profile.cameraFollow && projectile != null && !projectile.State.bounced)
            {
                Vector3 p = projectile.State.position;
                desiredPos = new Vector3(-p.x*0.18f,1.74f+Mathf.Max(0f,p.y-1.58f)*0.10f,1.70f);
                desiredLook = p;
            }
            else if (profile.cameraFollow && phase == GamePhase.Scoring && boardDartPositions.Count > 0)
            {
                Vector2 last = boardDartPositions[boardDartPositions.Count-1];
                desiredPos = new Vector3(-last.x*0.42f,1.76f+last.y*0.28f,1.30f);
                desiredLook = new Vector3(-last.x,DartboardDimensions.BullHeight+last.y,0f);
            }
            float blend = 1f - Mathf.Exp(-dt*7f);
            refs.camera.transform.position = Vector3.Lerp(refs.camera.transform.position,desiredPos,blend);
            cameraLookTarget = Vector3.Lerp(cameraLookTarget,desiredLook,blend);
            refs.camera.transform.LookAt(cameraLookTarget);
            float targetFov = Screen.width < Screen.height ? 50f : 44f;
            refs.camera.fieldOfView = Mathf.Lerp(refs.camera.fieldOfView,targetFov,blend);
        }

        void SetPowerMeter(float value)
        {
            if (powerFill == null) return;
            powerFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value),1f);
            Color meterColor = value >= 0.63f && value <= 0.73f ? UiFactory.Green
                : value > 0.86f ? UiFactory.Red : UiFactory.Gold;
            powerFill.color = meterColor;
            if (powerFillV != null)
            {
                powerFillV.rectTransform.anchorMax = new Vector2(1f,Mathf.Clamp01(value));
                powerFillV.color = meterColor;
            }
        }
        void UpdateMeters()
        {
            if (fatigueFill != null)
            {
                fatigueFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fatigue.Value),1f);
                fatigueFill.color = fatigue.Value > 0.72f ? UiFactory.Red : fatigue.Value > 0.42f ? UiFactory.Gold : UiFactory.Green;
            }
            if (phase != GamePhase.PowerCharging) SetPowerMeter(power.ConfirmedValue);
        }

        void UpdateHud(string message = null)
        {
            if (session == null || sbNameP == null) return;
            if (!string.IsNullOrEmpty(message)) session.lastMessage = message;
            if (session.kind == SessionKind.Training)
            {
                sbTitle.text = "GD TRENING";
                sbFormat.text = session.title.ToUpperInvariant();
                sbNameP.text = "▶ TY"; sbScoreP.text = session.trainingScore.ToString();
                sbLegsP.text = "—"; sbAvgP.text = "—"; sbVisitP.text = lastVisitPlayer;
                sbNameO.text = "POSTĘP"; sbScoreO.text = session.dartsThrown + "/" + session.maxDarts;
                sbLegsO.text = "—"; sbAvgO.text = "—"; sbVisitO.text = "lotek";
                sbRowP.color = new Color(0.45f,0.03f,0.06f,0.95f);
                sbRowO.color = new Color(0.03f,0.02f,0.04f,0.85f);
            }
            else
            {
                sbTitle.text = "GD MISTRZOSTWA · " + session.title.ToUpperInvariant();
                sbFormat.text = session.startScore + " · double-out" +
                    (session.setsToWin > 1 ? " · sety " + session.playerSets + ":" + session.opponentSets : "") +
                    " · legi do " + session.legsToWin;
                sbNameP.text = (session.playerTurn && !session.finished ? "▶ " : "") + "TY";
                sbScoreP.text = session.playerScore.ToString();
                sbLegsP.text = session.playerLegs + " : " + session.opponentLegs;
                sbAvgP.text = session.playerDarts > 0
                    ? (session.playerPoints*3f/session.playerDarts).ToString("0.0") : "—";
                sbVisitP.text = lastVisitPlayer;
                sbNameO.text = (!session.playerTurn && !session.finished ? "▶ " : "") +
                    ShortHudName(session.opponentName).ToUpperInvariant();
                sbScoreO.text = session.opponentScore.ToString();
                sbLegsO.text = session.opponentLegs + " : " + session.playerLegs;
                sbAvgO.text = session.opponentDarts > 0
                    ? (session.opponentPoints*3f/session.opponentDarts).ToString("0.0") : "—";
                sbVisitO.text = lastVisitOpponent;
                sbRowP.color = session.playerTurn && !session.finished
                    ? new Color(0.45f,0.03f,0.06f,0.95f) : new Color(0.03f,0.02f,0.04f,0.85f);
                sbRowO.color = !session.playerTurn && !session.finished
                    ? new Color(0.45f,0.03f,0.06f,0.95f) : new Color(0.03f,0.02f,0.04f,0.85f);
            }
            SceneBuilder.UpdateMonitors(refs,session,lastVisitPlayer,lastVisitOpponent);
            string target = CurrentTargetLabel();
            string route = session.kind == SessionKind.Training ? "" :
                DartboardScoring.CheckoutSuggestion(session.playerTurn?session.playerScore:session.opponentScore,
                    Mathf.Max(1,3-session.visitValues.Count));
            hudTarget.text = "Cel: " + TargetName(target) +
                (string.IsNullOrEmpty(route) ? "" : " · " + route) +
                "\n" + (session.playerTurn || session.kind==SessionKind.Training ? "Twój rzut" : "Rzut rywala");
            hudMessage.text = session.lastMessage;
            var dart = Catalog.EquippedDart(profile,out float weight);
            hudStatus.text = dart.brand + " " + dart.model + " · " + weight.ToString("0.#") + " g" +
                " · presja " + Mathf.RoundToInt(pressure*100f) + "% · chwianie " +
                (sway.Amplitude*1000f).ToString("0") + " mm";
            var visit = new List<string>();
            for (int i = 0; i < 3; i++) visit.Add(i < session.visitLabels.Count ? session.visitLabels[i] : "—");
            hudVisit.text = string.Join("  ",visit) +
                (session.visitValues.Count > 0 ? "  = " + session.VisitTotal : "");
            bool canAct = CanPlayerAct();
            throwButton.interactable = canAct;
            throwButtonText.text = phase == GamePhase.PowerCharging ? "PUŚĆ!\nrzut" : "RZUT\nprzytrzymaj";
        }
        static string ShortHudName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            // Keep only the surname: drop any quoted nickname, e.g.
            // Marek „Piwny” Zieliński -> Zieliński, and cap at 14 chars
            // so the right HUD card (0.36 width) never overflows.
            var parts = name.Replace("„"," ").Replace("”"," ").Replace("\""," ")
                .Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            string surname = parts.Length > 0 ? parts[parts.Length-1] : name;
            return surname.Length > 14 ? surname.Substring(0,14) : surname;
        }
        string TargetName(string label)
        {
            if (label == "Bull") return "bull";
            if (label == "25") return "outer bull";
            if (label.StartsWith("T")) return "treble " + label.Substring(1);
            if (label.StartsWith("D")) return "double " + label.Substring(1);
            if (label.StartsWith("S")) return "single " + label.Substring(1);
            return label;
        }
    }
}
