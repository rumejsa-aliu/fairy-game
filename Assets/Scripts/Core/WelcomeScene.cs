using UnityEngine;

// Put this on an empty object in the Welcome scene.
// It builds a little ending scene from primitives: ground, big tree, fireflies,
// three fairies that float, and a camera that slowly circles around them.
public class WelcomeScene : MonoBehaviour
{
    static readonly Color Ground = new Color32(110, 139, 61, 255);
    static readonly Color Leaves = new Color32(79, 107, 53, 255);
    static readonly Color Trunk = new Color32(107, 74, 47, 255);
    static readonly Color Gold = new Color32(255, 211, 107, 255);
    static readonly Color Pink = new Color32(231, 154, 181, 255);
    static readonly Color Lilac = new Color32(201, 167, 255, 255);
    static readonly Color Cream = new Color32(242, 235, 221, 255);

    Transform cam;
    Transform[] fairies = new Transform[3];
    Vector3[] fairyHome = new Vector3[3];
    Transform[] flies = new Transform[24];
    Vector3[] flyHome = new Vector3[24];
    float angle;

    void Start()
    {
        cam = Camera.main != null ? Camera.main.transform : null;

        // ground and tree
        Part("Ground", PrimitiveType.Cylinder, transform, new Vector3(0, -0.05f, 0), new Vector3(34, 0.1f, 34), Ground);
        Part("Trunk", PrimitiveType.Cylinder, transform, new Vector3(0, 3f, 0), new Vector3(1.4f, 3f, 1.4f), Trunk);
        Part("Canopy", PrimitiveType.Sphere, transform, new Vector3(0, 7.5f, 0), new Vector3(8f, 6f, 8f), Leaves);
        Part("Canopy2", PrimitiveType.Sphere, transform, new Vector3(2.5f, 6.4f, 1f), new Vector3(5f, 4f, 5f), Leaves);
        Part("Canopy3", PrimitiveType.Sphere, transform, new Vector3(-2.5f, 6.6f, -1f), new Vector3(5f, 4f, 5f), Leaves);

        // three fairies in a circle: explorer (gold), potion (lilac), gardener (pink)
        Color[] colors = { Gold, Lilac, Pink };
        for (int i = 0; i < 3; i++)
        {
            float a = i * 120f * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(a) * 3.6f, 1.6f, Mathf.Sin(a) * 3.6f);
            fairies[i] = MakeFairy(colors[i], pos);
            fairyHome[i] = pos;
        }

        // fireflies
        for (int i = 0; i < flies.Length; i++)
        {
            Vector3 pos = new Vector3(Random.Range(-7f, 7f), Random.Range(0.8f, 6f), Random.Range(-7f, 7f));
            flies[i] = Part("Firefly", PrimitiveType.Sphere, transform, pos, Vector3.one * 0.18f, Gold);
            flyHome[i] = pos;
        }

        // a warm light in the middle
        var lgo = new GameObject("WarmLight");
        lgo.transform.SetParent(transform, false);
        lgo.transform.position = new Vector3(0, 3f, 0);
        var l = lgo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = Gold;
        l.intensity = 25f;
        l.range = 16f;
    }

    void Update()
    {
        float t = Time.time;

        // fairies float and turn
        for (int i = 0; i < 3; i++)
        {
            fairies[i].position = fairyHome[i] + Vector3.up * Mathf.Sin(t * 1.6f + i * 2f) * 0.35f;
            fairies[i].LookAt(new Vector3(0, fairies[i].position.y, 0));
        }

        // fireflies wobble
        for (int i = 0; i < flies.Length; i++)
        {
            flies[i].position = flyHome[i] + new Vector3(Mathf.Sin(t * 0.7f + i), Mathf.Sin(t * 1.1f + i * 1.7f) * 0.5f, Mathf.Cos(t * 0.6f + i));
        }

        // camera circles around the tree
        if (cam != null)
        {
            angle += 10f * Time.deltaTime;
            float a = angle * Mathf.Deg2Rad;
            cam.position = new Vector3(Mathf.Cos(a) * 10f, 3.8f, Mathf.Sin(a) * 10f);
            cam.LookAt(new Vector3(0, 2.8f, 0));
        }
    }

    // A simple fairy: body, head and two flattened wings
    Transform MakeFairy(Color c, Vector3 pos)
    {
        var root = new GameObject("Fairy").transform;
        root.SetParent(transform, false);
        root.position = pos;
        Part("Body", PrimitiveType.Sphere, root, new Vector3(0, 0, 0), new Vector3(0.6f, 0.9f, 0.6f), c);
        Part("Head", PrimitiveType.Sphere, root, new Vector3(0, 0.75f, 0), Vector3.one * 0.5f, Cream);
        Part("WingL", PrimitiveType.Sphere, root, new Vector3(-0.5f, 0.3f, -0.25f), new Vector3(0.7f, 1f, 0.08f), Cream);
        Part("WingR", PrimitiveType.Sphere, root, new Vector3(0.5f, 0.3f, -0.25f), new Vector3(0.7f, 1f, 0.08f), Cream);

        var lgo = new GameObject("Glow");
        lgo.transform.SetParent(root, false);
        lgo.transform.localPosition = new Vector3(0, 0.3f, 0.4f);
        var l = lgo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = 4f;
        l.range = 5f;
        return root;
    }

    // Makes a primitive with a color and no collider
    static Transform Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        return go.transform;
    }
}