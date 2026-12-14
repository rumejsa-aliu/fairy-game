using System.Collections.Generic;
using UnityEngine;

public class WelcomeCeremony : MonoBehaviour
{
    // order: gardener, explorer, potion
    Transform[] fairies = new Transform[3];
    Vector3[] starts = { new Vector3(-10, 1.5f, 2), new Vector3(10, 1.5f, 2), new Vector3(5, 1.5f, 9) };
    Vector3[] curves = { new Vector3(-8, 4, -6), new Vector3(8, 4, -6), new Vector3(9, 4, -3) };
    Vector3[] ends = { new Vector3(-2.3f, 1.5f, -3.4f), new Vector3(2.3f, 1.5f, -3.4f), new Vector3(0, 2.5f, -2.8f) };
    List<Light> glows = new List<Light>();
    Transform cam;
    float timer;

    void Awake()
    {
        // switch off gameplay scripts (LightSwitch off = fairy lights stay lit)
        foreach (MonoBehaviour script in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            string n = script.GetType().Name;
            if (n == "TempPlayer" || n == "LightSwitch" || n.Contains("Quest") || n.Contains("Watering"))
                script.enabled = false;
        }
        cam = Camera.main.transform;

        string[] names = { "GardenerFairy", "ExplorerFairy", "PotionFairy" };
        for (int i = 0; i < 3; i++)
        {
            GameObject found = GameObject.Find(names[i]);
            fairies[i] = found != null ? found.transform : SimpleFairy(names[i]);
            MagicFloat hover = fairies[i].GetComponent<MagicFloat>();
            if (hover != null) hover.enabled = false;   // we move them ourselves
            fairies[i].position = starts[i];
        }

        // the player becomes the fourth fairy
        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            player.transform.SetPositionAndRotation(new Vector3(0, 1, -4.8f), Quaternion.identity);
            player.GetComponent<Renderer>().enabled = true;
            foreach (float side in new[] { -1f, 1f })
            {
                Transform wing = Ball(player.transform, new Vector3(side * 0.8f, 0.2f, 0.3f), new Vector3(0.9f, 1.3f, 0.06f), new Color(0.75f, 0.95f, 1f));
                wing.localRotation = Quaternion.Euler(0, 0, -side * 35);
            }
        }

        LightTheTree();
    }

    void Update()
    {
        timer += Time.deltaTime;
        float fly = Mathf.SmoothStep(0, 1, timer / 5f);     // ease in and out
        float zoom = Mathf.SmoothStep(0, 1, timer / 12f);

        for (int i = 0; i < 3; i++)
        {
            // Bezier curve from the cottage to the tree
            Vector3 a = Vector3.Lerp(starts[i], curves[i], fly);
            Vector3 b = Vector3.Lerp(curves[i], ends[i], fly);
            fairies[i].position = Vector3.Lerp(a, b, fly) + Vector3.up * Mathf.Sin(timer * 2f + i) * 0.15f;

            // turn to face the camera
            Vector3 away = fairies[i].position - cam.position;
            away.y = 0;
            fairies[i].rotation = Quaternion.Slerp(fairies[i].rotation, Quaternion.LookRotation(away), 4f * Time.deltaTime);
        }

        cam.position = Vector3.Lerp(new Vector3(0, 6, -17), new Vector3(0, 3, -11), zoom);
        cam.LookAt(new Vector3(0, 1.6f, -2.5f));

        foreach (Light glow in glows) glow.intensity = zoom * 8f;
    }

    void LightTheTree()
    {
        Color[] colors = { new Color(1f, 0.55f, 0.75f), new Color(1f, 0.83f, 0.4f), new Color(0.7f, 0.6f, 1f) };
        for (int i = 0; i < 6; i++)
        {
            Light glow = new GameObject("TreeGlow").AddComponent<Light>();
            glow.transform.position = Quaternion.Euler(0, i * 60, 0) * new Vector3(0, 3.5f + i % 2, 2.8f);
            glow.type = LightType.Point;
            glow.color = colors[i % 3];
            glow.range = 9f;
            glow.intensity = 0f;
            glows.Add(glow);
        }

        // rising sparkles
        GameObject sparkles = new GameObject("WelcomeSparkles");
        sparkles.transform.SetPositionAndRotation(new Vector3(0, 0.3f, -1), Quaternion.Euler(-90, 0, 0));
        ParticleSystem ps = sparkles.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 5f;
        main.startSpeed = 0.8f;
        main.startSize = 0.15f;
        main.startColor = new Color(1f, 0.85f, 0.5f);
        var emission = ps.emission;
        emission.rateOverTime = 40f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(9, 5, 0.5f);

        GameObject flies = GameObject.Find("Fireflies");
        if (flies != null)
            sparkles.GetComponent<ParticleSystemRenderer>().sharedMaterial = flies.GetComponent<ParticleSystemRenderer>().sharedMaterial;
    }

    // used only if a fairy with that name is not found
    Transform SimpleFairy(string fairyName)
    {
        Transform f = new GameObject(fairyName).transform;
        Ball(f, Vector3.zero, new Vector3(0.45f, 0.65f, 0.45f), new Color(0.9f, 0.6f, 0.7f));
        Ball(f, new Vector3(0, 0.52f, 0), Vector3.one * 0.38f, new Color(0.91f, 0.72f, 0.58f));
        foreach (float side in new[] { -1f, 1f })
            Ball(f, new Vector3(side * 0.42f, 0.2f, 0.18f), new Vector3(0.55f, 0.8f, 0.04f), new Color(1f, 0.85f, 0.9f));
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