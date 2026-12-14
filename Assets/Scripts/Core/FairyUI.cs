using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the whole fairy-style UI from code, so there is nothing to set up in the scene.
// Public helpers you can call from any script:
//   FairyUI.ShowHint("E", "Talk to the fairy");   FairyUI.HideHint();
//   FairyUI.Say("Explorer Fairy", "Hello, little one!");
//   FairyUI.Toast("Something happened!");
public class FairyUI : MonoBehaviour
{
    public static FairyUI Instance;

    // Colors from our palette
    static readonly Color Plum = new Color32(43, 32, 54, 235);
    static readonly Color Pink = new Color32(231, 154, 181, 255);
    static readonly Color Gold = new Color32(255, 211, 107, 255);
    static readonly Color Cream = new Color32(242, 235, 221, 255);
    static readonly Color Lilac = new Color32(201, 167, 255, 255);
    static readonly Color[] StarColors = { Gold, Lilac, Pink }; // explorer, potion, gardener

    Font font;
    RectTransform canvasRt;
    Sprite panelSprite, badgeSprite, ringSprite, frameSprite, starSprite;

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

        // Optional: drop a .ttf font into Assets/Resources named "FairyFont" to use it
        font = Resources.Load<Font>("FairyFont");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        panelSprite = RoundedSprite(64, 24f, Plum, Pink, 3f, 26);
        badgeSprite = RoundedSprite(64, 18f, Cream, Gold, 3f, 22);
        ringSprite = RoundedSprite(64, 32f, new Color(1, 1, 1, 0.06f), Pink, 3f, 0);
        frameSprite = FrameSprite();
        starSprite = StarSprite();

        BuildUI();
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
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllCoroutines();
        hintOn = false;
        dialogueOn = false;
        toastOn = false;
        RefreshTray();
        if (scene.name == GameProgress.WelcomeScene) StartCoroutine(WelcomeRoutine());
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
        if (Instance != null) Instance.hintOn = false;
    }

    public static void Say(string who, string text, float hold = 2.5f)
    {
        if (Instance == null) return;
        if (Instance.sayCo != null) Instance.StopCoroutine(Instance.sayCo);
        Instance.sayCo = Instance.StartCoroutine(Instance.SayRoutine(who, text, hold));
    }

    public static void Toast(string message)
    {
        if (Instance == null) return;
        if (Instance.toastCo != null) Instance.StopCoroutine(Instance.toastCo);
        Instance.toastCo = Instance.StartCoroutine(Instance.ToastRoutine(message));
    }

    // ---------- building the UI ----------

    void BuildUI()
    {
        var cgo = new GameObject("Canvas", typeof(RectTransform));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRt = cgo.GetComponent<RectTransform>();

        // 1) fairy dust (drawn first, so it is behind everything)
        Color[] dustColors = { Gold, Pink, Cream };
        for (int i = 0; i < DustCount; i++)
        {
            var d = MakeImage("Dust" + i, canvasRt, starSprite, dustColors[i % 3], false);
            float s = Random.Range(10f, 24f);
            Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                  new Vector2(Random.Range(-900f, 900f), Random.Range(-520f, 520f)), new Vector2(s, s));
            dust[i] = d.rectTransform;
            dustImgs[i] = d;
            dustSpeed[i] = Random.Range(12f, 35f);
            dustPhase[i] = Random.Range(0f, 6.28f);
        }

        // 2) the glowing border
        var frame = MakeImage("Frame", canvasRt, frameSprite, Color.white, true);
        Stretch(frame.rectTransform, 0, 0, 0, 0);

        // corner stars
        Vector2[] cAnchors = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        Vector2[] cOffsets = { new Vector2(34, 34), new Vector2(-34, 34), new Vector2(34, -34), new Vector2(-34, -34) };
        for (int i = 0; i < 4; i++)
        {
            var c = MakeImage("Corner" + i, canvasRt, starSprite, Gold, false);
            Place(c.rectTransform, cAnchors[i], new Vector2(0.5f, 0.5f), cOffsets[i], new Vector2(46, 46));
            corners[i] = c.rectTransform;
        }

        // 3) keepsake tray (top center)
        var tray = MakeImage("Tray", canvasRt, panelSprite, Color.white, true);
        Place(tray.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(330, 100));
        for (int i = 0; i < 3; i++)
        {
            var ring = MakeImage("Slot" + i, tray.rectTransform, ringSprite, Color.white, false);
            Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 100f, 0), new Vector2(74, 74));
            var star = MakeImage("Star", ring.rectTransform, starSprite, Color.white, false);
            Stretch(star.rectTransform, 8, 8, 8, 8);
            slotRts[i] = ring.rectTransform;
            slotStars[i] = star;
        }

        // 4) toast (under the tray)
        var toast = MakeImage("Toast", canvasRt, panelSprite, Color.white, true);
        toastRt = Place(toast.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(640, 96));
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0;
        toastText = MakeText("Text", toast.rectTransform, 42, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(toastText.rectTransform, 10, 0, 10, 0);

        // 5) hint prompt (bottom center)
        var hint = MakeImage("Hint", canvasRt, panelSprite, Color.white, true);
        hintRt = Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(560, 92));
        hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0;
        var badge = MakeImage("KeyBadge", hint.rectTransform, badgeSprite, Color.white, true);
        Place(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(60, 60));
        hintKeyText = MakeText("Key", badge.rectTransform, 40, Plum, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(hintKeyText.rectTransform, 0, 0, 0, 0);
        hintLabelText = MakeText("Label", hint.rectTransform, 34, Cream, TextAnchor.MiddleCenter);
        Stretch(hintLabelText.rectTransform, 96, 0, 20, 0);

        // 6) dialogue box (bottom center)
        var dlg = MakeImage("Dialogue", canvasRt, panelSprite, Color.white, true);
        Place(dlg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(1200, 210));
        dialogueGroup = dlg.gameObject.AddComponent<CanvasGroup>();
        dialogueGroup.alpha = 0;
        var tag = MakeImage("NameTag", dlg.rectTransform, RoundedSprite(64, 20f, Pink, Gold, 3f, 24), Color.white, true);
        Place(tag.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(340, 58));
        nameText = MakeText("Name", tag.rectTransform, 30, Plum, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(nameText.rectTransform, 0, 0, 0, 0);
        bodyText = MakeText("Body", dlg.rectTransform, 34, Cream, TextAnchor.UpperLeft);
        Stretch(bodyText.rectTransform, 50, 25, 50, 55);
    }

    // ---------- every frame ----------

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        // smooth fades
        hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, hintOn ? 1f : 0f, dt * 5f);
        dialogueGroup.alpha = Mathf.MoveTowards(dialogueGroup.alpha, dialogueOn ? 1f : 0f, dt * 4f);
        toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, toastOn ? 1f : 0f, dt * 4f);

        // the hint gently floats up and down
        hintRt.anchoredPosition = new Vector2(0, 150f + Mathf.Sin(t * 2.2f) * 5f);

        // corner stars twinkle and turn
        for (int i = 0; i < 4; i++)
        {
            corners[i].localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t * 2f + i));
            corners[i].localRotation = Quaternion.Euler(0, 0, t * 14f * (i % 2 == 0 ? 1f : -1f));
        }

        // fairy dust drifts upward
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
            c.a = 0.2f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 1.5f + dustPhase[i]));
            dustImgs[i].color = c;
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        // Welcome scene: R to play again
        if (SceneManager.GetActiveScene().name == GameProgress.WelcomeScene && kb.rKey.wasPressedThisFrame)
        {
            GameProgress.ResetAll();
            SceneManager.LoadScene(GameProgress.VillageScene);
        }

#if UNITY_EDITOR
        // Testing keys (Editor only)
        if (kb.f1Key.wasPressedThisFrame) GameProgress.Collect("explorer");
        if (kb.f2Key.wasPressedThisFrame) GameProgress.Collect("potion");
        if (kb.f3Key.wasPressedThisFrame) GameProgress.Collect("gardener");
        if (kb.f4Key.wasPressedThisFrame) { GameProgress.ResetAll(); RefreshTray(); }
#endif
    }

    // ---------- keepsakes ----------

    void RefreshTray()
    {
        for (int i = 0; i < 3; i++)
        {
            bool has = GameProgress.Has(GameProgress.Ids[i]);
            slotStars[i].color = has ? StarColors[i] : new Color(1, 1, 1, 0.12f);
            slotRts[i].localScale = Vector3.one;
        }
    }

    void HandleCollected(string id)
    {
        RefreshTray();
        Toast(GameProgress.NameOf(id) + " found!");
        int i = System.Array.IndexOf(GameProgress.Ids, id);
        if (i >= 0) StartCoroutine(PopSlot(i));
        if (GameProgress.HasAll && SceneManager.GetActiveScene().name != GameProgress.WelcomeScene)
            StartCoroutine(GoToWelcome());
    }

    IEnumerator PopSlot(int i)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
        {
            slotRts[i].localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, EaseOutBack(t));
            yield return null;
        }
        slotRts[i].localScale = Vector3.one;
    }

    IEnumerator GoToWelcome()
    {
        yield return new WaitForSecondsRealtime(5f);
        if (Application.CanStreamedLevelBeLoaded(GameProgress.WelcomeScene))
            SceneManager.LoadScene(GameProgress.WelcomeScene);
        else
            Toast("Add the Welcome scene to Build Settings!");
    }

    IEnumerator WelcomeRoutine()
    {
        yield return new WaitForSecondsRealtime(1.2f);
        yield return SayRoutine("Gardener Fairy", "You found your way, little one! Your heart blooms like my garden.", 2f);
        yield return SayRoutine("Explorer Fairy", "Every trail led you here. I knew you would be a great adventurer!", 2f);
        yield return SayRoutine("Potion Fairy", "And your magic is just right. Not a single wrong ingredient!", 2f);
        yield return SayRoutine("All Three Fairies", "Welcome, fourth fairy. You are home.", 4f);
        ShowHint("R", "Wander the village again");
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
            yield return new WaitForSecondsRealtime(0.025f);
        }
        yield return new WaitForSecondsRealtime(hold);
        dialogueOn = false;
    }

    IEnumerator ToastRoutine(string message)
    {
        toastText.text = message;
        toastOn = true;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
        {
            toastRt.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(t));
            yield return null;
        }
        toastRt.localScale = Vector3.one;
        yield return new WaitForSecondsRealtime(3f);
        toastOn = false;
    }

    // Easing: overshoots the target a little, then settles (a "bouncy pop")
    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    // ---------- small UI helpers ----------

    Image MakeImage(string name, Transform parent, Sprite sprite, Color color, bool sliced)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    Text MakeText(string name, Transform parent, int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform));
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

    static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    // ---------- procedural sprites (no image files needed) ----------

    // How far a pixel is inside a rounded square (0 at the edge, positive inside)
    static float EdgeDepth(int x, int y, float half, float radius)
    {
        Vector2 p = new Vector2(Mathf.Abs(x + 0.5f - half), Mathf.Abs(y + 0.5f - half));
        Vector2 q = p - new Vector2(half - radius, half - radius);
        float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
        float inside = Mathf.Min(Mathf.Max(q.x, q.y), 0f);
        return radius - (outside + inside);
    }

    static Sprite RoundedSprite(int size, float radius, Color fill, Color border, float borderW, int slice)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float depth = EdgeDepth(x, y, half, radius);
                Color c = Color.Lerp(border, fill, Mathf.Clamp01(depth - borderW));
                c.a *= Mathf.Clamp01(depth);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, new Vector4(slice, slice, slice, slice));
    }

    // Border: dark rounded corners, a purple glow, a gold line and a thin rose line
    static Sprite FrameSprite()
    {
        const int size = 128;
        const float radius = 30f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color solid = new Color32(30, 20, 42, 255);
        Color glow = new Color32(120, 70, 150, 255);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float depth = EdgeDepth(x, y, size * 0.5f, radius);
                float g = Mathf.Clamp01(1f - depth / 42f);
                g = g * g * 0.6f;
                Color c = new Color(glow.r, glow.g, glow.b, g);
                float gold = 1f - Mathf.Clamp01(Mathf.Abs(depth - 12f) - 0.8f);
                float rose = 1f - Mathf.Clamp01(Mathf.Abs(depth - 19f) - 0.5f);
                c = Color.Lerp(c, new Color32(231, 154, 181, 255), rose * 0.55f);
                c = Color.Lerp(c, new Color32(255, 211, 107, 255), gold);
                c = Color.Lerp(solid, c, Mathf.Clamp01(depth));
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, new Vector4(48, 48, 48, 48));
    }

    // Four-point sparkle with a soft halo
    static Sprite StarSprite()
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float v = Mathf.Sqrt(Mathf.Abs(nx)) + Mathf.Sqrt(Mathf.Abs(ny));
                float star = Mathf.Clamp01((1f - v) * 5f);
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float halo = Mathf.Pow(Mathf.Clamp01(1f - r), 2f) * 0.35f;
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(star, halo)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}