using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Builds a yellow-and-black bee house: wooden stand, striped skep hive, flowers, and flying bees.
// Use: add to an empty GameObject, drag the cottage into "Cottage", then right-click the
// component header -> "Build Bee House" (it places itself OUTSIDE the cottage automatically).
public class BeeHouseBuilder : MonoBehaviour
{
    public int beeCount = 5;
    public int seed = 3;

    [Header("Placement")]
    public Transform cottage;   // drag the Gardener cottage here
    // Which side of the cottage the hive goes on (tick = left, untick = right).
    public bool leftSide = true;
    // How much free space to leave between the cottage's right edge (greenhouse included) and the hive.
    public float clearance = 2.6f;
    // Slide along the cottage front/back (negative = toward the front, where the path is).
    public float sideShift = -1.5f;
    public bool snapToGround = true;

    Material fallbackMat;

    Material LoadMat(string matName)
    {
#if UNITY_EDITOR
        Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + matName + ".mat");
        if (m == null) Debug.LogWarning("Missing material: " + matName + " (using a plain fallback so it doesn't turn magenta)");
        return m;
#else
        return null;
#endif
    }

    // Loads a material, or creates it the first time if it does not exist yet
    Material GetOrCreateMat(string matName, Color color)
    {
#if UNITY_EDITOR
        string path = "Assets/Materials/" + matName + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.3f);
            AssetDatabase.CreateAsset(m, path);
            AssetDatabase.SaveAssets();
        }
        return m;
#else
        return null;
#endif
    }

    GameObject Make(PrimitiveType type, string objName, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        // A null material leaves Unity's built-in default, which renders MAGENTA in URP. Always assign something.
        go.GetComponent<Renderer>().sharedMaterial = mat != null ? mat : fallbackMat;
        DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    [ContextMenu("Build Bee House")]
    public void Build()
    {
        // Remove an old bee house so we can rebuild safely
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
        DestroyImmediate(GetComponent<BoxCollider>());

        Random.InitState(seed);

        fallbackMat = GetOrCreateMat("BeeFallbackWhite", new Color(0.95f, 0.93f, 0.88f));
        Material yellow = GetOrCreateMat("BeeYellow", new Color(1f, 0.8f, 0.1f));
        Material black = GetOrCreateMat("BeeBlack", new Color(0.08f, 0.07f, 0.06f));
        Material wood = LoadMat("DarkWood");
        Material white = LoadMat("White");
        Material leaf = LoadMat("Leaves");
        Material pink = LoadMat("Pink");
        Material glow = LoadMat("Glow");

        // 1. Wooden stand
        GameObject stand = new GameObject("Stand");
        stand.transform.SetParent(transform, false);
        Make(PrimitiveType.Cylinder, "Platform", stand.transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.9f, 0.04f, 1.9f), wood);
        float[] legs = { -0.7f, 0.7f };
        foreach (float lx in legs)
            foreach (float lz in legs)
                Make(PrimitiveType.Cylinder, "Leg", stand.transform, new Vector3(lx, 0.17f, lz), new Vector3(0.12f, 0.17f, 0.12f), wood);

        // 2. Striped skep hive: stacked squashed spheres, yellow and black, getting narrower
        GameObject hive = new GameObject("Hive");
        hive.transform.SetParent(transform, false);
        float[] widths = { 1.5f, 1.45f, 1.3f, 1.05f, 0.7f };
        for (int i = 0; i < widths.Length; i++)
        {
            float y = 0.55f + i * 0.36f;
            Material m = (i % 2 == 0) ? yellow : black;
            Make(PrimitiveType.Sphere, "Layer" + i, hive.transform, new Vector3(0f, y, 0f), new Vector3(widths[i], 0.5f, widths[i]), m);
        }
        // little leaf on top
        Make(PrimitiveType.Sphere, "TopLeaf", hive.transform, new Vector3(0f, 2.2f, 0f), new Vector3(0.35f, 0.12f, 0.2f), leaf);

        // 3. Entrance hole and landing board (front faces -Z, toward the path)
        Make(PrimitiveType.Sphere, "Entrance", hive.transform, new Vector3(0f, 0.55f, -0.68f), new Vector3(0.32f, 0.3f, 0.14f), black);
        Make(PrimitiveType.Cube, "LandingBoard", hive.transform, new Vector3(0f, 0.41f, -0.85f), new Vector3(0.5f, 0.04f, 0.3f), wood);

        // 4. Flowers around the base for the bees
        GameObject flowers = new GameObject("Flowers");
        flowers.transform.SetParent(transform, false);
        for (int i = 0; i < 6; i++)
        {
            float a = (float)i / 6 * Mathf.PI * 2f + 0.4f;
            float r = Random.Range(1.5f, 1.9f);
            float h = Random.Range(0.35f, 0.6f);
            Vector3 basePos = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            Make(PrimitiveType.Cylinder, "Stem", flowers.transform, basePos + new Vector3(0f, h * 0.5f, 0f), new Vector3(0.04f, h * 0.5f, 0.04f), leaf);
            Make(PrimitiveType.Sphere, "Bloom", flowers.transform, basePos + new Vector3(0f, h + 0.05f, 0f), new Vector3(0.22f, 0.1f, 0.22f), (i % 2 == 0) ? pink : yellow);
            Make(PrimitiveType.Sphere, "Center", flowers.transform, basePos + new Vector3(0f, h + 0.1f, 0f), new Vector3(0.08f, 0.06f, 0.08f), glow);
        }

        // 5. Flying bees
        GameObject bees = new GameObject("Bees");
        bees.transform.SetParent(transform, false);
        for (int i = 0; i < beeCount; i++)
        {
            GameObject bee = new GameObject("Bee" + i);
            bee.transform.SetParent(bees.transform, false);
            Make(PrimitiveType.Sphere, "Body", bee.transform, Vector3.zero, new Vector3(0.14f, 0.12f, 0.2f), yellow);
            Make(PrimitiveType.Sphere, "Stripe", bee.transform, new Vector3(0f, 0f, 0.02f), new Vector3(0.15f, 0.13f, 0.06f), black);
            Make(PrimitiveType.Sphere, "WingL", bee.transform, new Vector3(-0.08f, 0.08f, 0f), new Vector3(0.1f, 0.012f, 0.06f), white);
            Make(PrimitiveType.Sphere, "WingR", bee.transform, new Vector3(0.08f, 0.08f, 0f), new Vector3(0.1f, 0.012f, 0.06f), white);

            BeeFlutter f = bee.AddComponent<BeeFlutter>();
            f.center = new Vector3(0f, 0f, 0f);
            f.radius = Random.Range(1.2f, 2.0f);
            f.height = Random.Range(0.8f, 1.8f);
            f.speed = Random.Range(0.6f, 1.2f);
            f.phase = Random.Range(0f, 6.28f);
        }

        // 6. Warm honey light
        GameObject lightObj = new GameObject("HoneyLight");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 1.3f, -1.2f);
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.75f, 0.25f);
        l.intensity = 1.2f;
        l.range = 4f;
        l.shadows = LightShadows.None;

        // 7. One collider so the player cannot walk through the hive
        BoxCollider bc = gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 1.1f, 0f);
        bc.size = new Vector3(1.6f, 2.2f, 1.6f);

        if (cottage != null) PlaceOutside();

        Debug.Log("Bee house built!");
    }

    // Moves the bee house to the LEFT (or right) side of the cottage, beyond everything that belongs to it
    // (walls, greenhouse, fence...), so it can never end up inside. Works whatever the cottage's
    // scale or rotation is, because it measures the real size of the cottage.
    [ContextMenu("Place Outside Cottage")]
    public void PlaceOutside()
    {
        if (cottage == null)
        {
            Debug.LogWarning("BeeHouseBuilder: drag the Gardener cottage into the 'Cottage' field first.");
            return;
        }

        // 1. how far does the cottage stick out on the chosen side?
        Vector3 side = leftSide ? -cottage.right : cottage.right;
        float maxRight = 0f;
        foreach (Renderer r in CottageRenderers())
        {
            Bounds b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                maxRight = Mathf.Max(maxRight, Vector3.Dot(corner - cottage.position, side));
            }
        }

        // 2. start just beyond that, then keep sliding away until nothing overlaps
        float dist = maxRight + clearance;
        Vector3 p = Vector3.zero;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            p = cottage.position + side * dist + cottage.forward * sideShift;
            p = Ground(p);

            Bounds mine = new Bounds(p + Vector3.up * 1.3f, new Vector3(4.2f, 2.6f, 4.2f)); // hive + flowers + bee orbit
            bool hit = false;
            foreach (Renderer r in CottageRenderers())
                if (r.bounds.Intersects(mine)) { hit = true; break; }

            if (!hit) break;
            dist += 0.6f;
        }

        transform.position = p;
        transform.rotation = Quaternion.Euler(0f, cottage.eulerAngles.y, 0f); // entrance faces the same way as the cottage front
    }

    // every visible part of the cottage, except this bee house and particles
    System.Collections.Generic.List<Renderer> CottageRenderers()
    {
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in cottage.GetComponentsInChildren<Renderer>())
        {
            if (r.transform.IsChildOf(transform)) continue;       // ourselves
            if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
            list.Add(r);
        }
        return list;
    }

    Vector3 Ground(Vector3 p)
    {
        if (!snapToGround) return p;

        // temporarily switch off our own collider so the ray can't hit it
        Collider own = GetComponent<Collider>();
        bool wasOn = own != null && own.enabled;
        if (own != null) own.enabled = false;

        if (Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore))
            p.y = hit.point.y;

        if (own != null) own.enabled = wasOn;
        return p;
    }
}