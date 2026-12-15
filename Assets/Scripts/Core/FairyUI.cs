using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the whole fairy-style UI from code.
// Includes title screen, controls, pause menu, keepsake tray and ending card.
public class FairyUI : MonoBehaviour
{
    public static FairyUI Instance;

    static bool titlePending = true;

    static readonly Color Plum = new Color32(43, 32, 54, 235);
    static readonly Color Pink = new Color32(231, 154, 181, 255);
    static readonly Color Gold = new Color32(255, 211, 107, 255);
    static readonly Color Cream = new Color32(242, 235, 221, 255);
    static readonly Color Lilac = new Color32(201, 167, 255, 255);

    enum Menu { None, Title, Pause, Controls, End }

    class Panel
    {
        public RectTransform rt;
        public CanvasGroup group;
        public bool on;
    }

    Menu menu = Menu.None;
    Menu controlsBack = Menu.Title;
    string currentScene = "";

    Panel titlePanel, pausePanel, controlsPanel, endPanel;

    RectTransform[] titleStars = new RectTransform[2];
    RectTransform[] endIcons = new RectTransform[3];

    TempPlayer frozenPlayer;

    Font font;
    RectTransform canvasRt;

    Sprite panelSprite, badgeSprite, ringSprite, frameSprite, starSprite;
    Sprite[] keepsakeSprites = new Sprite[3];

    CanvasGroup hintGroup, dialogueGroup, toastGroup;
    RectTransform hintRt, toastRt;

    Text hintKeyText, hintLabelText, nameText, bodyText, toastText;

    Image[] slotStars = new Image[3];
    RectTransform[] slotRts = new RectTransform[3];
    RectTransform[] corners = new RectTransform[4];

    const int DustCount = 16;

    RectTransform[] dust = new RectTransform[DustCount];
    Image[] dustImgs = new Image[DustCount];
    float[] dustSpeed = new float[DustCount];
    float[] dustPhase = new float[DustCount];

    bool hintOn, dialogueOn, toastOn;

    Coroutine sayCo, toastCo;

    // ---------- startup ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        titlePending = true;
        Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (Instance != null) return;

        new GameObject("FairyUI").AddComponent<FairyUI>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        font = Resources.Load<Font>("FairyFont");

        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        panelSprite = RoundedSprite(64, 24f, Plum, Pink, 3f, 26);
        badgeSprite = RoundedSprite(64, 18f, Cream, Gold, 3f, 22);

        ringSprite = RoundedSprite(
            64, 32f,
            new Color(1, 1, 1, 0.06f),
            Pink, 3f, 0
        );

        frameSprite = FrameSprite();
        starSprite = StarSprite();

        keepsakeSprites[0] = StarCharmSprite();
        keepsakeSprites[1] = MoonVialSprite();
        keepsakeSprites[2] = SeedSprite();

        // Create an EventSystem if the scene doesn't have one.
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject(
                "EventSystem",
                typeof(EventSystem)
            );

            es.transform.SetParent(transform, false);

            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        BuildUI();
        BuildMenus();
    }

    void OnEnable()
    {
        GameProgress.OnCollected += HandleCollected;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        GameProgress.OnCollected -= HandleCollected;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        OnSceneLoaded(
            SceneManager.GetActiveScene(),
            LoadSceneMode.Single
        );
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        currentScene = scene.name;

        StopAllCoroutines();

        sayCo = null;
        toastCo = null;

        hintOn = false;
        dialogueOn = false;
        toastOn = false;

        frozenPlayer = null;
        controlsBack = Menu.Title;

        RefreshTray();

        if (scene.name == GameProgress.WelcomeScene)
        {
            SetMenu(Menu.None);
            StartCoroutine(WelcomeRoutine());
        }
        else if (
            scene.name == GameProgress.VillageScene &&
            titlePending
        )
        {
            titlePending = false;
            SetMenu(Menu.Title);
        }
        else
        {
            SetMenu(Menu.None);
        }
    }

    // ---------- public helpers ----------

    public static void ShowHint(string key, string label)
    {
        if (Instance == null) return;

        Instance.hintKeyText.text = key;
        Instance.hintLabelText.text = label;
        Instance.hintOn = true;
    }

    public static void HideHint()
    {
        if (Instance != null)
            Instance.hintOn = false;
    }

    public static void Say(
        string who,
        string text,
        float hold = 2.5f
    )
    {
        if (Instance == null) return;

        if (Instance.sayCo != null)
            Instance.StopCoroutine(Instance.sayCo);

        Instance.sayCo = Instance.StartCoroutine(
            Instance.SayRoutine(who, text, hold)
        );
    }

    public static void Toast(string message)
    {
        if (Instance == null) return;

        if (Instance.toastCo != null)
            Instance.StopCoroutine(Instance.toastCo);

        Instance.toastCo = Instance.StartCoroutine(
            Instance.ToastRoutine(message)
        );
    }

    // ---------- building the HUD ----------

    void BuildUI()
    {
        var cgo = new GameObject(
            "Canvas",
            typeof(RectTransform)
        );

        cgo.transform.SetParent(transform, false);

        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        cgo.AddComponent<GraphicRaycaster>();

        canvasRt = cgo.GetComponent<RectTransform>();

        // Fairy dust.
        Color[] dustColors = { Gold, Pink, Cream };

        for (int i = 0; i < DustCount; i++)
        {
            var d = MakeImage(
                "Dust" + i,
                canvasRt,
                starSprite,
                dustColors[i % 3],
                false
            );

            float s = Random.Range(10f, 24f);

            Place(
                d.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(
                    Random.Range(-900f, 900f),
                    Random.Range(-520f, 520f)
                ),
                new Vector2(s, s)
            );

            dust[i] = d.rectTransform;
            dustImgs[i] = d;

            dustSpeed[i] = Random.Range(12f, 35f);
            dustPhase[i] = Random.Range(0f, 6.28f);
        }

        // Glowing border.
        var frame = MakeImage(
            "Frame",
            canvasRt,
            frameSprite,
            Color.white,
            true
        );

        Stretch(frame.rectTransform, 0, 0, 0, 0);

        // Corner stars.
        Vector2[] cAnchors =
        {
            new Vector2(0, 0),
            new Vector2(1, 0),
            new Vector2(0, 1),
            new Vector2(1, 1)
        };

        Vector2[] cOffsets =
        {
            new Vector2(34, 34),
            new Vector2(-34, 34),
            new Vector2(34, -34),
            new Vector2(-34, -34)
        };

        for (int i = 0; i < 4; i++)
        {
            var c = MakeImage(
                "Corner" + i,
                canvasRt,
                starSprite,
                Gold,
                false
            );

            Place(
                c.rectTransform,
                cAnchors[i],
                new Vector2(0.5f, 0.5f),
                cOffsets[i],
                new Vector2(46, 46)
            );

            corners[i] = c.rectTransform;
        }

        // Keepsake tray.
        var tray = MakeImage(
            "Tray",
            canvasRt,
            panelSprite,
            Color.white,
            true
        );

        Place(
            tray.rectTransform,
            new Vector2(0.5f, 1),
            new Vector2(0.5f, 1),
            new Vector2(0, -50),
            new Vector2(330, 100)
        );

        for (int i = 0; i < 3; i++)
        {
            var ring = MakeImage(
                "Slot" + i,
                tray.rectTransform,
                ringSprite,
                Color.white,
                false
            );

            Place(
                ring.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2((i - 1) * 100f, 0),
                new Vector2(74, 74)
            );

            var icon = MakeImage(
                "Icon",
                ring.rectTransform,
                keepsakeSprites[i],
                Color.white,
                false
            );

            icon.preserveAspect = true;

            Stretch(icon.rectTransform, 8, 8, 8, 8);

            slotRts[i] = ring.rectTransform;
            slotStars[i] = icon;
        }

        // Toast.
        var toast = MakeImage(
            "Toast",
            canvasRt,
            panelSprite,
            Color.white,
            true
        );

        toastRt = Place(
            toast.rectTransform,
            new Vector2(0.5f, 1),
            new Vector2(0.5f, 1),
            new Vector2(0, -190),
            new Vector2(640, 96)
        );

        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0;

        toastText = MakeText(
            "Text",
            toast.rectTransform,
            42,
            Gold,
            TextAnchor.MiddleCenter,
            FontStyle.Bold
        );

        Stretch(toastText.rectTransform, 10, 0, 10, 0);

        // Hint prompt.
        var hint = MakeImage(
            "Hint",
            canvasRt,
            panelSprite,
            Color.white,
            true
        );

        hintRt = Place(
            hint.rectTransform,
            new Vector2(0.5f, 0),
            new Vector2(0.5f, 0),
            new Vector2(0, 150),
            new Vector2(560, 92)
        );

        hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0;

        var badge = MakeImage(
            "KeyBadge",
            hint.rectTransform,
            badgeSprite,
            Color.white,
            true
        );

        Place(
            badge.rectTransform,
            new Vector2(0, 0.5f),
            new Vector2(0, 0.5f),
            new Vector2(22, 0),
            new Vector2(60, 60)
        );

        hintKeyText = MakeText(
            "Key",
            badge.rectTransform,
            40,
            Plum,
            TextAnchor.MiddleCenter,
            FontStyle.Bold
        );

        Stretch(hintKeyText.rectTransform, 0, 0, 0, 0);

        hintLabelText = MakeText(
            "Label",
            hint.rectTransform,
            34,
            Cream,
            TextAnchor.MiddleCenter
        );

        Stretch(hintLabelText.rectTransform, 96, 0, 20, 0);

        // Dialogue box.
        var dlg = MakeImage(
            "Dialogue",
            canvasRt,
            panelSprite,
            Color.white,
            true
        );

        Place(
            dlg.rectTransform,
            new Vector2(0.5f, 0),
            new Vector2(0.5f, 0),
            new Vector2(0, 80),
            new Vector2(1200, 210)
        );

        dialogueGroup = dlg.gameObject.AddComponent<CanvasGroup>();
        dialogueGroup.alpha = 0;

        var tag = MakeImage(
            "NameTag",
            dlg.rectTransform,
            RoundedSprite(64, 20f, Pink, Gold, 3f, 24),
            Color.white,
            true
        );

        Place(
            tag.rectTransform,
            new Vector2(0, 1),
            new Vector2(0, 0.5f),
            new Vector2(40, 0),
            new Vector2(340, 58)
        );

        nameText = MakeText(
            "Name",
            tag.rectTransform,
            30,
            Plum,
            TextAnchor.MiddleCenter,
            FontStyle.Bold
        );

        Stretch(nameText.rectTransform, 0, 0, 0, 0);

        bodyText = MakeText(
            "Body",
            dlg.rectTransform,
            34,
            Cream,
            TextAnchor.UpperLeft
        );

        Stretch(bodyText.rectTransform, 50, 25, 50, 55);
    }

    // ---------- building the menus ----------

    void BuildMenus()
    {
        Vector2 mid = new Vector2(0.5f, 0.5f);

        bool webgl =
            Application.platform == RuntimePlatform.WebGLPlayer;

        // Title screen.
        titlePanel = NewPanel(
            "TitleScreen",
            new Color32(24, 16, 36, 235)
        );

        RectTransform t = titlePanel.rt;

        Label(
            t,
            "The Fourth Fairy",
            130,
            Gold,
            new Vector2(0, 270),
            new Vector2(1500, 170),
            FontStyle.Bold
        );

        Label(
            t,
            "A little adventure in the fairy village",
            44,
            Cream,
            new Vector2(0, 160),
            new Vector2(1400, 70)
        );

        for (int i = 0; i < 2; i++)
        {
            var s = MakeImage(
                "TitleStar" + i,
                t,
                starSprite,
                i == 0 ? Gold : Pink,
                false
            );

            Place(
                s.rectTransform,
                mid,
                mid,
                new Vector2(i == 0 ? -640f : 640f, 270),
                new Vector2(100, 100)
            );

            titleStars[i] = s.rectTransform;
        }

        MakeButton(
            t, "Play",
            new Vector2(0, 20),
            new Vector2(440, 100),
            Pink,
            StartGame
        );

        MakeButton(
            t, "Controls",
            new Vector2(0, -100),
            new Vector2(440, 100),
            Cream,
            () => OpenControls(Menu.Title)
        );

        if (!webgl)
        {
            MakeButton(
                t, "Quit",
                new Vector2(0, -220),
                new Vector2(440, 100),
                Cream,
                QuitGame
            );
        }

        Label(
            t,
            "Press Enter to play",
            30,
            Lilac,
            new Vector2(0, -340),
            new Vector2(800, 44)
        );

        Label(
            t,
            "Made by Rumejsa Aliu and Rumesa Ramadani  -  Computer Graphics 2026",
            26,
            Lilac,
            new Vector2(0, -480),
            new Vector2(1400, 40)
        );

        // Controls screen.
        controlsPanel = NewPanel(
            "ControlsScreen",
            new Color(0, 0, 0, 0.6f)
        );

        RectTransform cc = Card(
            controlsPanel,
            new Vector2(1000, 780)
        );

        Label(
            cc,
            "Controls",
            76,
            Gold,
            new Vector2(0, 300),
            new Vector2(800, 100),
            FontStyle.Bold
        );

        Text body = Label(
            cc,
            "W A S D   -   Walk\n" +
            "Mouse   -   Look around\n" +
            "Space / Shift   -   Fly up / down\n" +
            "E   -   Talk, pick up, interact\n" +
            "Q   -   Put an ingredient back\n" +
            "V   -   First / third person view\n" +
            "L   -   Fairy lights on / off\n" +
            "Esc   -   Free the mouse\n" +
            "P   -   Pause",
            38,
            Cream,
            new Vector2(0, 10),
            new Vector2(880, 500)
        );

        body.lineSpacing = 1.3f;

        MakeButton(
            cc, "Back",
            new Vector2(0, -300),
            new Vector2(380, 92),
            Pink,
            () => SetMenu(controlsBack)
        );

        // Pause menu.
        pausePanel = NewPanel(
            "PauseScreen",
            new Color(0, 0, 0, 0.6f)
        );

        RectTransform pc = Card(
            pausePanel,
            new Vector2(760, 860)
        );

        Label(
            pc,
            "Paused",
            80,
            Gold,
            new Vector2(0, 330),
            new Vector2(600, 110),
            FontStyle.Bold
        );

        MakeButton(
            pc, "Resume",
            new Vector2(0, 190),
            new Vector2(420, 92),
            Pink,
            () => SetMenu(Menu.None)
        );

        MakeButton(
            pc, "Controls",
            new Vector2(0, 80),
            new Vector2(420, 92),
            Cream,
            () => OpenControls(Menu.Pause)
        );

        MakeButton(
            pc, "Restart",
            new Vector2(0, -30),
            new Vector2(420, 92),
            Cream,
            Restart
        );

        MakeButton(
            pc, "Main Menu",
            new Vector2(0, -140),
            new Vector2(420, 92),
            Cream,
            MainMenu
        );

        if (!webgl)
        {
            MakeButton(
                pc, "Quit",
                new Vector2(0, -250),
                new Vector2(420, 92),
                Cream,
                QuitGame
            );
        }

        // Ending card.
        endPanel = NewPanel(
            "EndScreen",
            new Color(0, 0, 0, 0.35f)
        );

        RectTransform ec = Card(
            endPanel,
            new Vector2(1300, 860)
        );

        Label(
            ec,
            "Welcome Home",
            100,
            Gold,
            new Vector2(0, 320),
            new Vector2(1200, 130),
            FontStyle.Bold
        );

        Label(
            ec,
            "Three fairies, three keepsakes, one new home.",
            40,
            Cream,
            new Vector2(0, 225),
            new Vector2(1200, 60)
        );

        string[] givers =
        {
            "from the Explorer Fairy",
            "from the Potion Fairy",
            "from the Gardener Fairy"
        };

        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 380f;

            var ic = MakeImage(
                "Keepsake" + i,
                ec,
                keepsakeSprites[i],
                Color.white,
                false
            );

            ic.preserveAspect = true;

            Place(
                ic.rectTransform,
                mid,
                mid,
                new Vector2(x, 30),
                new Vector2(190, 190)
            );

            endIcons[i] = ic.rectTransform;

            Label(
                ec,
                GameProgress.NameOf(GameProgress.Ids[i]),
                38,
                Gold,
                new Vector2(x, -110),
                new Vector2(340, 50),
                FontStyle.Bold
            );

            Label(
                ec,
                givers[i],
                28,
                Cream,
                new Vector2(x, -155),
                new Vector2(340, 44)
            );
        }

        MakeButton(
            ec,
            "Play Again",
            new Vector2(-420, -280),
            new Vector2(350, 92),
            Pink,
            Restart
        );

        MakeButton(
            ec,
            "Keep Exploring",
            new Vector2(0, -280),
            new Vector2(350, 92),
            Lilac,
            KeepExploring
        );

        MakeButton(
            ec,
            "Main Menu",
            new Vector2(420, -280),
            new Vector2(350, 92),
            Cream,
            MainMenu
        );

        Label(
            ec,
            "Thank you for playing!   Made by Rumejsa Aliu and Rumesa Ramadani",
            26,
            Lilac,
            new Vector2(0, -385),
            new Vector2(1200, 40)
        );
    }

    // ---------- panel helpers ----------

    Panel NewPanel(string name, Color dim)
    {
        var img = MakeImage(
            name,
            canvasRt,
            null,
            dim,
            false
        );

        img.raycastTarget = true;

        Stretch(img.rectTransform, 0, 0, 0, 0);

        var p = new Panel();

        p.rt = img.rectTransform;
        p.group = img.gameObject.AddComponent<CanvasGroup>();
        p.group.alpha = 0f;
        p.group.blocksRaycasts = false;
        p.group.interactable = false;

        return p;
    }

    RectTransform Card(Panel p, Vector2 size)
    {
        var card = MakeImage(
            "Card",
            p.rt,
            panelSprite,
            Color.white,
            true
        );

        Place(
            card.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            size
        );

        return card.rectTransform;
    }

    Text Label(
        Transform parent,
        string text,
        int size,
        Color color,
        Vector2 pos,
        Vector2 box,
        FontStyle style = FontStyle.Normal
    )
    {
        Text t = MakeText(
            "Label",
            parent,
            size,
            color,
            TextAnchor.MiddleCenter,
            style
        );

        t.text = text;

        Place(
            t.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            pos,
            box
        );

        return t;
    }

    void MakeButton(
        Transform parent,
        string label,
        Vector2 pos,
        Vector2 size,
        Color fill,
        UnityEngine.Events.UnityAction onClick
    )
    {
        var img = MakeImage(
            "Button_" + label,
            parent,
            RoundedSprite(64, 24f, fill, Gold, 3f, 26),
            Color.white,
            true
        );

        img.raycastTarget = true;

        Place(
            img.rectTransform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            pos,
            size
        );

        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock cb = btn.colors;

        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.93f, 0.78f);
        cb.pressedColor = new Color(0.78f, 0.72f, 0.72f);
        cb.selectedColor = Color.white;

        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        Label(
            img.transform,
            label,
            40,
            Plum,
            Vector2.zero,
            size,
            FontStyle.Bold
        );
    }

    // ---------- menu logic ----------

    bool InWelcome
    {
        get { return currentScene == GameProgress.WelcomeScene; }
    }

    void SetMenu(Menu m)
    {
        menu = m;

        titlePanel.on = m == Menu.Title;
        pausePanel.on = m == Menu.Pause;
        controlsPanel.on = m == Menu.Controls;
        endPanel.on = m == Menu.End;

        // The ending keeps the camera moving.
        Freeze(m != Menu.None && m != Menu.End);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (m != Menu.None || InWelcome)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Freeze(bool freeze)
    {
        Time.timeScale = freeze ? 0f : 1f;

        if (freeze)
        {
            if (frozenPlayer == null)
                frozenPlayer = FindFirstObjectByType<TempPlayer>();

            if (frozenPlayer != null)
                frozenPlayer.enabled = false;
        }
        else if (frozenPlayer != null)
        {
            frozenPlayer.enabled = true;
            frozenPlayer = null;
        }
    }

    void OpenControls(Menu from)
    {
        controlsBack = from;
        SetMenu(Menu.Controls);
    }

    void StartGame()
    {
        SetMenu(Menu.None);

        Say(
            "Welcome",
            "Three fairies live in this village. Visit each cottage and help them, little one!",
            3.5f
        );
    }

    void Restart()
    {
        GameProgress.ResetAll();

        titlePending = false;

        SceneManager.LoadScene(GameProgress.VillageScene);
    }

    void MainMenu()
    {
        GameProgress.ResetAll();

        titlePending = true;

        SceneManager.LoadScene(GameProgress.VillageScene);
    }

    void KeepExploring()
    {
        // Do not reset the keepsakes.
        titlePending = false;

        SetMenu(Menu.None);

        // Return to the village with all quests completed.
        SceneManager.LoadScene(GameProgress.VillageScene);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void FadePanel(Panel p, float dt)
    {
        p.group.alpha = Mathf.MoveTowards(
            p.group.alpha,
            p.on ? 1f : 0f,
            dt * 4f
        );

        p.group.blocksRaycasts = p.on;
        p.group.interactable = p.on;
    }

    // ---------- every frame ----------

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        hintGroup.alpha = Mathf.MoveTowards(
            hintGroup.alpha,
            hintOn ? 1f : 0f,
            dt * 5f
        );

        dialogueGroup.alpha = Mathf.MoveTowards(
            dialogueGroup.alpha,
            dialogueOn ? 1f : 0f,
            dt * 4f
        );

        toastGroup.alpha = Mathf.MoveTowards(
            toastGroup.alpha,
            toastOn ? 1f : 0f,
            dt * 4f
        );

        FadePanel(titlePanel, dt);
        FadePanel(pausePanel, dt);
        FadePanel(controlsPanel, dt);
        FadePanel(endPanel, dt);

        hintRt.anchoredPosition = new Vector2(
            0,
            150f + Mathf.Sin(t * 2.2f) * 5f
        );

        // Corner stars twinkle and turn.
        for (int i = 0; i < 4; i++)
        {
            corners[i].localScale =
                Vector3.one * (1f + 0.18f * Mathf.Sin(t * 2f + i));

            corners[i].localRotation = Quaternion.Euler(
                0,
                0,
                t * 14f * (i % 2 == 0 ? 1f : -1f)
            );
        }

        // Title stars.
        for (int i = 0; i < 2; i++)
        {
            titleStars[i].localScale =
                Vector3.one *
                (1f + 0.25f * Mathf.Sin(t * 2.4f + i * 1.5f));

            titleStars[i].localRotation = Quaternion.Euler(
                0,
                0,
                t * 20f * (i == 0 ? 1f : -1f)
            );
        }

        // Fairy dust drifts upward.
        Vector2 half = canvasRt.rect.size * 0.5f;

        for (int i = 0; i < DustCount; i++)
        {
            Vector2 p = dust[i].anchoredPosition;

            p.y += dustSpeed[i] * dt;
            p.x += Mathf.Sin(t * 0.8f + dustPhase[i]) * 8f * dt;

            if (p.y > half.y + 20f)
            {
                p.y = -half.y - 20f;
                p.x = Random.Range(-half.x, half.x);
            }

            dust[i].anchoredPosition = p;

            Color c = dustImgs[i].color;

            c.a = 0.2f + 0.35f *
                (0.5f + 0.5f * Mathf.Sin(t * 1.5f + dustPhase[i]));

            dustImgs[i].color = c;
        }

        var kb = Keyboard.current;

        if (kb == null) return;

        bool enter =
            kb.enterKey.wasPressedThisFrame ||
            kb.numpadEnterKey.wasPressedThisFrame;

        bool inVillage = currentScene == GameProgress.VillageScene;

        if (menu == Menu.Title &&
            (enter || kb.spaceKey.wasPressedThisFrame))
        {
            StartGame();
        }
        else if (menu == Menu.End && enter)
        {
            Restart();
        }
        else if (menu == Menu.Pause && kb.pKey.wasPressedThisFrame)
        {
            SetMenu(Menu.None);
        }
        else if (
            menu == Menu.None &&
            inVillage &&
            kb.pKey.wasPressedThisFrame
        )
        {
            SetMenu(Menu.Pause);
        }
        else if (
            menu == Menu.Controls &&
            kb.escapeKey.wasPressedThisFrame
        )
        {
            SetMenu(controlsBack);
        }

#if UNITY_EDITOR
        // Testing keys.
        if (kb.f1Key.wasPressedThisFrame)
            GameProgress.Collect("explorer");

        if (kb.f2Key.wasPressedThisFrame)
            GameProgress.Collect("potion");

        if (kb.f3Key.wasPressedThisFrame)
            GameProgress.Collect("gardener");

        if (kb.f4Key.wasPressedThisFrame)
        {
            GameProgress.ResetAll();
            RefreshTray();
        }
#endif
    }

    // Keep the mouse free while a menu is open.
    void LateUpdate()
    {
        if (menu != Menu.None || InWelcome)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    // ---------- keepsakes ----------

    void RefreshTray()
    {
        for (int i = 0; i < 3; i++)
        {
            bool has = GameProgress.Has(GameProgress.Ids[i]);

            slotStars[i].color = has
                ? Color.white
                : new Color(0.35f, 0.3f, 0.45f, 0.45f);

            slotRts[i].localScale = Vector3.one;
        }
    }

    void HandleCollected(string id)
    {
        RefreshTray();

        Toast(GameProgress.NameOf(id) + " found!");

        int i = System.Array.IndexOf(GameProgress.Ids, id);

        if (i >= 0)
            StartCoroutine(PopSlot(i));

        if (
            GameProgress.HasAll &&
            currentScene != GameProgress.WelcomeScene
        )
        {
            StartCoroutine(GoToWelcome());
        }
    }

    IEnumerator PopSlot(int i)
    {
        for (
            float t = 0f;
            t < 1f;
            t += Time.unscaledDeltaTime / 0.6f
        )
        {
            slotRts[i].localScale =
                Vector3.one *
                Mathf.LerpUnclamped(0.4f, 1f, EaseOutBack(t));

            yield return null;
        }

        slotRts[i].localScale = Vector3.one;
    }

    IEnumerator GoToWelcome()
    {
        // Give the Starlight Cottage cinematic time to finish.
        yield return new WaitForSecondsRealtime(11f);

        if (Application.CanStreamedLevelBeLoaded(GameProgress.WelcomeScene))
        {
            SceneManager.LoadScene(GameProgress.WelcomeScene);
        }
        else
        {
            Toast("Add the Welcome scene to Build Settings!");
        }
    }

    // ---------- the ending ----------

    IEnumerator WelcomeRoutine()
    {
        yield return new WaitForSecondsRealtime(1.2f);

        yield return SayRoutine(
            "Gardener Fairy",
            "You found your way, little one! Your heart blooms like my garden.",
            2f
        );

        yield return SayRoutine(
            "Explorer Fairy",
            "Every trail led you here. I knew you would be a great adventurer!",
            2f
        );

        yield return SayRoutine(
            "Potion Fairy",
            "And your magic is just right. Not a single wrong ingredient!",
            2f
        );

        yield return SayRoutine(
            "All Three Fairies",
            "Welcome, fourth fairy. You are home.",
            3f
        );

        yield return new WaitForSecondsRealtime(0.8f);

        SetMenu(Menu.End);

        // The keepsakes pop in one after another.
        for (int i = 0; i < 3; i++)
            endIcons[i].localScale = Vector3.zero;

        yield return new WaitForSecondsRealtime(0.7f);

        for (int i = 0; i < 3; i++)
        {
            for (
                float t = 0f;
                t < 1f;
                t += Time.unscaledDeltaTime / 0.6f
            )
            {
                endIcons[i].localScale =
                    Vector3.one *
                    Mathf.LerpUnclamped(0f, 1f, EaseOutBack(t));

                yield return null;
            }

            endIcons[i].localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(0.25f);
        }
    }

    // ---------- little animations ----------

    IEnumerator SayRoutine(string who, string text, float hold)
    {
        nameText.text = who;
        bodyText.text = "";

        dialogueOn = true;

        for (int i = 1; i <= text.Length; i++)
        {
            bodyText.text = text.Substring(0, i);
            //FairyAudio.Babble(who, text[i - 1]);

            yield return new WaitForSecondsRealtime(0.025f);
        }

        yield return new WaitForSecondsRealtime(hold);

        dialogueOn = false;
    }

    IEnumerator ToastRoutine(string message)
    {
        toastText.text = message;
        toastOn = true;

        for (
            float t = 0f;
            t < 1f;
            t += Time.unscaledDeltaTime / 0.4f
        )
        {
            toastRt.localScale =
                Vector3.one *
                Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(t));

            yield return null;
        }

        toastRt.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(3f);

        toastOn = false;
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        float u = t - 1f;

        return 1f + c3 * u * u * u + c1 * u * u;
    }

    // ---------- small UI helpers ----------

    Image MakeImage(
        string name,
        Transform parent,
        Sprite sprite,
        Color color,
        bool sliced
    )
    {
        var go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image)
        );

        go.transform.SetParent(parent, false);

        var img = go.GetComponent<Image>();

        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;

        img.type = sliced
            ? Image.Type.Sliced
            : Image.Type.Simple;

        return img;
    }

    Text MakeText(
        string name,
        Transform parent,
        int size,
        Color color,
        TextAnchor anchor,
        FontStyle style = FontStyle.Normal
    )
    {
        var go = new GameObject(
            name,
            typeof(RectTransform)
        );

        go.transform.SetParent(parent, false);

        var t = go.AddComponent<Text>();

        t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = anchor;
        t.raycastTarget = false;

        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        var sh = go.AddComponent<Shadow>();

        sh.effectColor = new Color(0, 0, 0, 0.5f);
        sh.effectDistance = new Vector2(2, -2);

        return t;
    }

    static RectTransform Place(
        RectTransform rt,
        Vector2 anchor,
        Vector2 pivot,
        Vector2 pos,
        Vector2 size
    )
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        return rt;
    }

    static void Stretch(
        RectTransform rt,
        float left,
        float bottom,
        float right,
        float top
    )
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;

        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    // ---------- procedural sprites ----------

    static float EdgeDepth(
        int x,
        int y,
        float half,
        float radius
    )
    {
        Vector2 p = new Vector2(
            Mathf.Abs(x + 0.5f - half),
            Mathf.Abs(y + 0.5f - half)
        );

        Vector2 q = p - new Vector2(
            half - radius,
            half - radius
        );

        float outside = new Vector2(
            Mathf.Max(q.x, 0f),
            Mathf.Max(q.y, 0f)
        ).magnitude;

        float inside = Mathf.Min(
            Mathf.Max(q.x, q.y),
            0f
        );

        return radius - (outside + inside);
    }

    static Sprite RoundedSprite(
        int size,
        float radius,
        Color fill,
        Color border,
        float borderW,
        int slice
    )
    {
        var tex = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        tex.wrapMode = TextureWrapMode.Clamp;

        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float depth = EdgeDepth(
                    x, y, half, radius
                );

                Color c = Color.Lerp(
                    border,
                    fill,
                    Mathf.Clamp01(depth - borderW)
                );

                c.a *= Mathf.Clamp01(depth);

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(slice, slice, slice, slice)
        );
    }

    static Sprite FrameSprite()
    {
        const int size = 128;
        const float radius = 30f;

        var tex = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        tex.wrapMode = TextureWrapMode.Clamp;

        Color solid = new Color32(30, 20, 42, 255);
        Color glow = new Color32(120, 70, 150, 255);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float depth = EdgeDepth(
                    x, y, size * 0.5f, radius
                );

                float g = Mathf.Clamp01(1f - depth / 42f);
                g = g * g * 0.6f;

                Color c = new Color(
                    glow.r,
                    glow.g,
                    glow.b,
                    g
                );

                float gold = 1f - Mathf.Clamp01(
                    Mathf.Abs(depth - 12f) - 0.8f
                );

                float rose = 1f - Mathf.Clamp01(
                    Mathf.Abs(depth - 19f) - 0.5f
                );

                c = Color.Lerp(
                    c,
                    new Color32(231, 154, 181, 255),
                    rose * 0.55f
                );

                c = Color.Lerp(
                    c,
                    new Color32(255, 211, 107, 255),
                    gold
                );

                c = Color.Lerp(
                    solid,
                    c,
                    Mathf.Clamp01(depth)
                );

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(48, 48, 48, 48)
        );
    }

    static Sprite StarSprite()
    {
        const int size = 64;

        var tex = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;

                float v =
                    Mathf.Sqrt(Mathf.Abs(nx)) +
                    Mathf.Sqrt(Mathf.Abs(ny));

                float star = Mathf.Clamp01((1f - v) * 5f);

                float r = Mathf.Sqrt(nx * nx + ny * ny);

                float halo =
                    Mathf.Pow(Mathf.Clamp01(1f - r), 2f) * 0.35f;

                tex.SetPixel(
                    x,
                    y,
                    new Color(
                        1,
                        1,
                        1,
                        Mathf.Max(star, halo)
                    )
                );
            }
        }

        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );
    }

    // ---------- keepsake icons ----------

    static Sprite Paint(
        int size,
        System.Func<float, float, Color> shade
    )
    {
        var tex = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = 0f;
                float g = 0f;
                float b = 0f;
                float a = 0f;

                for (int sy = 0; sy < 2; sy++)
                {
                    for (int sx = 0; sx < 2; sx++)
                    {
                        float nx =
                            (x + (sx + 0.5f) * 0.5f) /
                            size * 2f - 1f;

                        float ny =
                            (y + (sy + 0.5f) * 0.5f) /
                            size * 2f - 1f;

                        Color c = shade(nx, ny);

                        r += c.r * c.a;
                        g += c.g * c.a;
                        b += c.b * c.a;
                        a += c.a;
                    }
                }

                Color o = a > 0f
                    ? new Color(r / a, g / a, b / a, a / 4f)
                    : Color.clear;

                tex.SetPixel(x, y, o);
            }
        }

        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );
    }

    static Sprite StarCharmSprite()
    {
        return Paint(128, (x, y) =>
        {
            float rad = Mathf.Sqrt(x * x + y * y);

            float ang = Mathf.Atan2(x, y);

            float sector = Mathf.PI * 2f / 5f;

            float f = 1f - Mathf.Abs(
                Mathf.Repeat(
                    ang + sector * 0.5f,
                    sector
                ) / sector * 2f - 1f
            );

            float edge = Mathf.Lerp(0.40f, 0.95f, f);

            if (rad > edge)
                return Color.clear;

            if (rad > edge - 0.07f)
                return new Color32(201, 138, 30, 255);

            return Color.Lerp(
                new Color32(255, 244, 190, 255),
                new Color32(255, 200, 80, 255),
                Mathf.Clamp01(rad / edge)
            );
        });
    }

    static Sprite MoonVialSprite()
    {
        return Paint(128, (x, y) =>
        {
            float by = y + 0.25f;

            bool body =
                x * x + by * by < 0.5f * 0.5f;

            bool neck =
                Mathf.Abs(x) < 0.17f &&
                y > -0.25f &&
                y < 0.62f;

            bool cork =
                Mathf.Abs(x) < 0.21f &&
                y >= 0.62f &&
                y < 0.82f;

            if (cork)
                return new Color32(139, 94, 60, 255);

            if (!body && !neck)
                return Color.clear;

            bool edge =
                (body && x * x + by * by > 0.44f * 0.44f) ||
                (!body && Mathf.Abs(x) > 0.13f);

            if (edge)
                return new Color32(235, 225, 255, 255);

            float cx = x;
            float cy = y + 0.25f;

            bool moon =
                cx * cx + cy * cy < 0.22f * 0.22f &&
                (cx - 0.09f) * (cx - 0.09f) +
                (cy - 0.05f) * (cy - 0.05f) >
                0.2f * 0.2f;

            if (moon)
                return new Color32(255, 244, 200, 255);

            if (y < 0.05f)
                return new Color32(184, 141, 255, 255);

            return new Color(0.85f, 0.92f, 1f, 0.55f);
        });
    }

    static Sprite SeedSprite()
    {
        return Paint(128, (x, y) =>
        {
            // Seed.
            float sx = x / 0.36f;
            float sy = (y + 0.3f) / 0.5f;

            float d = sx * sx + sy * sy;

            if (d < 1f)
            {
                if (d > 0.82f)
                    return new Color32(150, 80, 95, 255);

                return Color.Lerp(
                    new Color32(231, 154, 181, 255),
                    new Color32(250, 200, 215, 255),
                    Mathf.Clamp01((y + 0.3f) * 1.2f)
                );
            }

            // Stem.
            if (
                Mathf.Abs(x) < 0.04f &&
                y > 0.05f &&
                y < 0.5f
            )
            {
                return new Color32(79, 138, 69, 255);
            }

            // Leaves.
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? 1f : -1f;
                float a = s * 0.45f;

                float dx = x - s * 0.2f;
                float dy = y - 0.5f;

                float u =
                    dx * Mathf.Cos(a) +
                    dy * Mathf.Sin(a);

                float v =
                    -dx * Mathf.Sin(a) +
                    dy * Mathf.Cos(a);

                if (
                    (u / 0.2f) * (u / 0.2f) +
                    (v / 0.09f) * (v / 0.09f) < 1f
                )
                {
                    return new Color32(120, 190, 100, 255);
                }
            }

            return Color.clear;
        });
    }
}