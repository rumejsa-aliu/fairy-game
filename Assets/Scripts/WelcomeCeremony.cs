using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// THE ENDING. Lives in the "Welcome" scene, which is loaded after the player collects
// all three keepsakes. The three fairies fly from their cottages to the Starlight Cottage
// (the player's new home), then keep circling the player while the camera swings around.
// Uses REAL time (unscaled) and forces the game running, so it can never freeze.
public class WelcomeCeremony : MonoBehaviour
{
    class Fairy
    {
        public Transform t;
        public Vector3 start, curve;
        public Transform wingL, wingR;   // only for the simple fallback fairy
        public float baseAngle;
        public float phase;
    }

    Fairy[] fairies = new Fairy[3];   // order: gardener, explorer, potion
    List<Light> glows = new List<Light>();
    Transform cam, player;
    ParticleSystem sparkles;
    bool burst;
    float timer;

    // the stage: in front of the Starlight Cottage door
    Vector3 origin = new Vector3(9f, 0f, 0f);
    Quaternion rot = Quaternion.identity;

    Vector3 W(float x, float y, float z) { return origin + rot * new Vector3(x, y, z); }

    bool ready;
    bool stageFound;

    // The ceremony starts ITSELF whenever the Welcome scene loads, even if the scene
    // has no WelcomeCeremony object in it. No scene setup needed.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);   // in case we started in this scene
    }

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!string.Equals(scene.name, GameProgress.WelcomeScene, System.StringComparison.OrdinalIgnoreCase)) return;
        if (FindFirstObjectByType<WelcomeCeremony>() != null) return;

        Debug.Log("WelcomeCeremony: none in the scene, creating one.");
        new GameObject("WelcomeCeremony").AddComponent<WelcomeCeremony>();
    }

    void Awake()
    {
        try
        {
            Setup();
            ready = true;
        }
        catch (System.Exception e)
        {
            Debug.LogError("WelcomeCeremony failed to set up: " + e);
        }
    }

    void Setup()
    {
        Time.timeScale = 1f;   // never start frozen

        // switch off every gameplay script that could fight with us
        foreach (MonoBehaviour script in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (script == null || script == this) continue;
            string n = script.GetType().Name;
            if (n == "TempPlayer" || n == "LightSwitch" || n == "WelcomeScene"
                || n.Contains("Quest") || n.Contains("Watering")
                || n.Contains("Reveal") || n.Contains("Clearing"))
                script.enabled = false;
        }

        // the Starlight cottage must simply be there in the ending
        foreach (Transform tr in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (tr.name == "CottageVisuals") tr.gameObject.SetActive(true);

        FindStage();
        if (!stageFound) Debug.LogWarning("WelcomeCeremony: no Starlight cottage in this scene. The Welcome scene is probably an OLD copy: open the village scene and run Fairy > Make Welcome Scene.");

        Camera mainCam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        cam = mainCam != null ? mainCam.transform : null;

        BuildFairies();
        BuildPlayer();
        BuildLightsAndSparkles();

        Debug.Log("WelcomeCeremony started at " + origin);
    }

    void FindStage()
    {
        Transform home = null;

        foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (m != null && m.GetType().Name == "StarlightCottageBuilder") { home = m.transform; break; }
        }
        if (home == null)
        {
            GameObject g = GameObject.Find("StarlightCottage");
            if (g != null) home = g.transform;
        }

        if (home != null)
        {
            stageFound = true;
            origin = new Vector3(home.position.x, 0f, home.position.z);
            rot = Quaternion.Euler(0f, home.eulerAngles.y, 0f);
        }
    }

    void BuildFairies()
    {
        string[] names = { "GardenerFairy", "ExplorerFairy", "PotionFairy" };
        Vector3[] fallbackStart = { W(-16, 2, 6), W(-4, 2, 16), W(-18, 2, -8) };

        for (int i = 0; i < 3; i++)
        {
            Fairy f = new Fairy();
            GameObject found = GameObject.Find(names[i]);

            if (found != null)
            {
                f.t = found.transform;
                f.start = f.t.position;
                MagicFloat hover = f.t.GetComponent<MagicFloat>();
                if (hover != null) hover.enabled = false;   // we move them ourselves
            }
            else
            {
                f.t = SimpleFairy(names[i], i, out f.wingL, out f.wingR);
                f.start = fallbackStart[i];
            }

            f.t.gameObject.SetActive(true);
            f.t.position = f.start;
            f.curve = (f.start + W(0, 0, -7)) * 0.5f + Vector3.up * 7f;   // high arc between home and stage
            f.baseAngle = i * 120f + 20f;
            f.phase = i * 2.1f;
            fairies[i] = f;
        }
    }

    void BuildPlayer()
    {
        GameObject p = GameObject.Find("Player");
        if (p == null) return;
        player = p.transform;

        CharacterController cc = p.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        Renderer r = p.GetComponent<Renderer>();
        if (r != null) r.enabled = true;

        // she has no wings yet: they grow when the fairies arrive (see Update)
    }

    void BuildLightsAndSparkles()
    {
        Color[] colors = { new Color(1f, 0.55f, 0.75f), new Color(1f, 0.83f, 0.4f), new Color(0.7f, 0.6f, 1f) };

        for (int i = 0; i < 6; i++)
        {
            Light glow = new GameObject("StageGlow").AddComponent<Light>();
            glow.transform.position = W(Mathf.Cos(i * 1.047f) * 4f, 3f + i % 2, -7f + Mathf.Sin(i * 1.047f) * 4f);
            glow.type = LightType.Point;
            glow.color = colors[i % 3];
            glow.range = 9f;
            glow.intensity = 0f;
            glows.Add(glow);
        }

        GameObject sp = new GameObject("WelcomeSparkles");
        sp.transform.SetPositionAndRotation(W(0, 0.3f, -7f), Quaternion.Euler(-90, 0, 0));
        sparkles = sp.AddComponent<ParticleSystem>();

        var main = sparkles.main;
        main.startLifetime = 5f;
        main.startSpeed = 0.8f;
        main.startSize = 0.15f;
        main.startColor = new Color(1f, 0.85f, 0.5f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = sparkles.emission;
        emission.rateOverTime = 40f;

        var shape = sparkles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(9, 5, 0.5f);

        ParticleSystemRenderer pr = sp.GetComponent<ParticleSystemRenderer>();
        GameObject flies = GameObject.Find("Fireflies");
        ParticleSystemRenderer fr = flies != null ? flies.GetComponent<ParticleSystemRenderer>() : null;
        if (fr != null && fr.sharedMaterial != null) pr.sharedMaterial = fr.sharedMaterial;
        else pr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
    }

    void Update()
    {
        if (!ready) return;
        timer += Time.unscaledDeltaTime;

        float fly = Mathf.SmoothStep(0f, 1f, (timer - 1.5f) / 5.5f);    // 1.5s to 7s: fly in
        float zoom = Mathf.SmoothStep(0f, 1f, timer / 14f);

        Vector3 ringCentre = W(0, 2.4f, -7f);

        for (int i = 0; i < 3; i++)
        {
            Fairy f = fairies[i];
            if (f == null || f.t == null) continue;

            // where the fairy circles once it arrives (keeps moving forever)
            float a = (f.baseAngle + timer * 14f) * Mathf.Deg2Rad;
            Vector3 orbit = ringCentre + rot * new Vector3(Mathf.Cos(a) * 3.6f, Mathf.Sin(timer * 1.6f + f.phase) * 0.35f, Mathf.Sin(a) * 3.6f);

            // Bezier curve from the fairy's cottage to its orbit spot
            Vector3 p0 = Vector3.Lerp(f.start, f.curve, fly);
            Vector3 p1 = Vector3.Lerp(f.curve, orbit, fly);
            f.t.position = Vector3.Lerp(p0, p1, fly);

            // turn to face the camera
            if (cam != null)
            {
                Vector3 toCam = cam.position - f.t.position;
                toCam.y = 0;
                if (toCam.sqrMagnitude > 0.01f)
                    f.t.rotation = Quaternion.Slerp(f.t.rotation, Quaternion.LookRotation(toCam), 4f * Time.unscaledDeltaTime);
            }

            // wing flap (simple fairies only)
            float flap = 30f + 22f * Mathf.Sin(timer * 14f + f.phase);
            if (f.wingL != null) f.wingL.localRotation = Quaternion.Euler(0, 0, flap);
            if (f.wingR != null) f.wingR.localRotation = Quaternion.Euler(0, 0, -flap);
        }

        // the player (fourth fairy) hovers at the door and watches
        if (player != null)
        {
            player.position = W(0, 1.3f + Mathf.Sin(timer * 1.8f) * 0.15f, -6f);
            if (cam != null)
            {
                Vector3 toCam = cam.position - player.position;
                toCam.y = 0;
                if (toCam.sqrMagnitude > 0.01f)
                    player.rotation = Quaternion.LookRotation(toCam);
            }
        }

        // one big burst of sparkles when the fairies arrive
        if (!burst && timer > 6.5f && sparkles != null)
        {
            burst = true;
            sparkles.Emit(150);

            // the fairies give her her wings
            FairyStyler styler = FindFirstObjectByType<FairyStyler>();
            if (styler != null) styler.GrowWings(player);
        }

        // camera: swings slowly side to side while coming closer
        if (cam != null)
        {
            float dist = Mathf.Lerp(19f, 11f, zoom);
            float swing = Mathf.Sin(timer * 0.15f) * 0.4f;
            Vector3 camPos = W(Mathf.Sin(swing) * dist, Mathf.Lerp(7f, 3.4f, zoom), -7f - Mathf.Cos(swing) * dist);
            cam.position = camPos;
            cam.LookAt(W(0, Mathf.Lerp(3.2f, 2.3f, zoom), -4.5f));
        }

        foreach (Light g in glows) g.intensity = zoom * 8f;
    }

    // a small cute fairy, used only if the real one is not found by name
    Transform SimpleFairy(string fairyName, int index, out Transform wingL, out Transform wingR)
    {
        Color[] dress = { new Color(0.95f, 0.6f, 0.75f), new Color(1f, 0.8f, 0.4f), new Color(0.7f, 0.6f, 1f) };

        Transform f = new GameObject(fairyName).transform;
        Ball(f, Vector3.zero, new Vector3(0.45f, 0.65f, 0.45f), dress[index % 3]);
        Ball(f, new Vector3(0, 0.52f, 0), Vector3.one * 0.38f, new Color(0.91f, 0.72f, 0.58f));
        wingL = Ball(f, new Vector3(-0.42f, 0.2f, -0.18f), new Vector3(0.55f, 0.8f, 0.04f), new Color(1f, 0.85f, 0.9f));
        wingR = Ball(f, new Vector3(0.42f, 0.2f, -0.18f), new Vector3(0.55f, 0.8f, 0.04f), new Color(1f, 0.85f, 0.9f));

        Light l = new GameObject("Glow").AddComponent<Light>();
        l.transform.SetParent(f, false);
        l.transform.localPosition = new Vector3(0, 0.3f, 0.4f);
        l.type = LightType.Point;
        l.color = dress[index % 3];
        l.intensity = 4f;
        l.range = 5f;
        return f;
    }

    Transform Ball(Transform parent, Vector3 position, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        return go.transform;
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Fairy/Make Welcome Scene")]
    static void MakeScene()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!string.Equals(scene.name, GameProgress.VillageScene, System.StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("Open the village scene first.");
            return;
        }
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        string village = scene.path;
        string welcome = System.IO.Path.GetDirectoryName(village).Replace("\\", "/") + "/" + GameProgress.WelcomeScene + ".unity";

        if (System.IO.File.Exists(welcome) &&
            !UnityEditor.EditorUtility.DisplayDialog("Welcome scene exists", "Replace it?", "Replace", "Cancel")) return;

        // save a copy of the village under the new name, then add the ceremony
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, welcome);
        new GameObject("WelcomeCeremony").AddComponent<WelcomeCeremony>();
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        // both scenes must be in the build list
        UnityEditor.EditorBuildSettings.scenes = new[]
        {
            new UnityEditor.EditorBuildSettingsScene(village, true),
            new UnityEditor.EditorBuildSettingsScene(welcome, true)
        };
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(village);
        Debug.Log("Welcome scene created.");
    }
#endif
}