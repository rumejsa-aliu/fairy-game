using UnityEngine;

public class ExplorerInterior : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;
    Material wood, darkWood, rope, gold, paper, sea, land, red;

    [ContextMenu("Build Interior")]
    void Build()
    {
        Transform old = transform.Find("Interior");
        if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
        foreach (string n in new[] { "Rug", "Map", "MapMark", "Shelf", "ShellPink", "ShellWhite", "Jar", "CrateBig", "CrateSmall", "BeachBall" })
        {
            Transform t = transform.Find(n);
            if (t != null) UnityEditor.Undo.DestroyObjectImmediate(t.gameObject);
        }
        root = new GameObject("Interior").transform;
        root.SetParent(transform, false);
        Random.InitState(13);

        wood = NewMat("7A5236", 0);
        darkWood = NewMat("3E2A1E", 0);
        rope = NewMat("D8B98A", 0);
        gold = NewMat("FFCB47", 1.2f);
        paper = NewMat("E9D8B0", 0);
        sea = NewMat("3E7FA8", 0);
        land = NewMat("7FA05A", 0);
        red = NewMat("B23A48", 0);

        WallsAndFloor();
        TreasureMap();
        Hammock();
        Desk();
        Globe();
        TreasureChest();
        Collection();
        Owl();
        RugAndLights();

        UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Interior");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    void WallsAndFloor()
    {
        for (int i = 0; i < 13; i++)
            Cube(-3.06f + i * 0.51f, 0.065f, 0, 0.49f, 0.02f, 5.6f, i % 2 == 0 ? wood : darkWood);

        Material green = NewMat("2E4A42", 0);
        Cube(0, 1.55f, 2.79f, 6.6f, 2.9f, 0.02f, green);
        Cube(-3.29f, 1.55f, 0, 0.02f, 2.9f, 5.6f, green);
        Cube(3.29f, 1.55f, 0, 0.02f, 2.9f, 5.6f, green);
        foreach (float z in new[] { -2.7f, -0.9f, 0.9f, 2.7f })   // timber posts
        {
            Cube(-3.24f, 1.5f, z, 0.1f, 3, 0.18f, darkWood);
            Cube(3.24f, 1.5f, z, 0.1f, 3, 0.18f, darkWood);
        }
        foreach (float x in new[] { -2.2f, 2.2f })   // portholes from inside
        {
            Part(PrimitiveType.Cylinder, x, 1.7f, -2.78f, 1.1f, 0.02f, 1.1f, darkWood, new Vector3(90, 0, 0));
            Part(PrimitiveType.Cylinder, x, 1.7f, -2.75f, 0.85f, 0.02f, 0.85f, NewMat("4B63B8", 0.8f), new Vector3(90, 0, 0));
            Cube(x, 1.7f, -2.72f, 0.05f, 0.85f, 0.02f, darkWood);
            Cube(x, 1.7f, -2.72f, 0.85f, 0.05f, 0.02f, darkWood);
        }
    }

    void TreasureMap()
    {
        Cube(0, 1.75f, 2.76f, 3, 1.8f, 0.03f, darkWood);
        Cube(0, 1.75f, 2.74f, 2.8f, 1.6f, 0.02f, sea);
        float[,] islands = { { -0.8f, 2.1f, 0.7f, 0.4f }, { -0.55f, 1.9f, 0.4f, 0.5f }, { 0.7f, 2f, 0.8f, 0.5f }, { 0.3f, 1.3f, 0.5f, 0.3f }, { -0.9f, 1.3f, 0.35f, 0.25f } };
        for (int i = 0; i < 5; i++)
            Ball(islands[i, 0], islands[i, 1], 2.73f, islands[i, 2], islands[i, 3], 0.02f, land);
        for (int i = 0; i <= 12; i++)   // dotted route
        {
            float t = i / 12f;
            Ball(Mathf.Lerp(-0.8f, 0.75f, t), 2.05f - Mathf.Sin(t * Mathf.PI) * 0.6f, 2.71f, 0.05f, 0.05f, 0.02f, paper);
        }
        Cube(0.75f, 2.05f, 2.7f, 0.22f, 0.05f, 0.02f, red, new Vector3(0, 0, 45));
        Cube(0.75f, 2.05f, 2.7f, 0.22f, 0.05f, 0.02f, red, new Vector3(0, 0, -45));
    }

    void Hammock()
    {
        Cube(-2.6f, 0.9f, -0.9f, 0.14f, 1.8f, 0.14f, darkWood);
        Cube(-2.6f, 0.9f, 1.9f, 0.14f, 1.8f, 0.14f, darkWood);
        for (int i = 0; i <= 16; i++)   // the cloth follows a curve
        {
            float t = i / 16f;
            float y = 1.25f - Mathf.Sin(t * Mathf.PI) * 0.65f;
            float width = 0.15f + Mathf.Sin(t * Mathf.PI) * 0.85f;
            float slope = Mathf.Cos(t * Mathf.PI) * 45f;
            Cube(-2.6f, y, -0.75f + t * 2.5f, width, 0.05f, 0.2f, i % 4 < 2 ? paper : red, new Vector3(slope, 0, 0));
        }
        Ball(-2.6f, 0.75f, 1f, 0.6f, 0.2f, 0.4f, sea);   // pillow
    }

    void Desk()
    {
        Cube(2.7f, 0.8f, 0.3f, 1, 0.1f, 1.8f, wood);
        foreach (float z in new[] { -0.5f, 1.1f })
            foreach (float x in new[] { 2.3f, 3.1f })
                Cube(x, 0.4f, z, 0.1f, 0.75f, 0.1f, darkWood);
        Cube(2.6f, 0.86f, 0.2f, 0.7f, 0.02f, 0.9f, paper, new Vector3(0, 8, 0));
        // compass with a turning needle
        Part(PrimitiveType.Cylinder, 2.5f, 0.9f, 0.45f, 0.3f, 0.03f, 0.3f, gold);
        GameObject needle = Cube(2.5f, 0.94f, 0.45f, 0.03f, 0.02f, 0.24f, red);
        needle.AddComponent<MagicFloat>().spinSpeed = 60;
        // spyglass
        Part(PrimitiveType.Cylinder, 2.9f, 0.93f, -0.3f, 0.14f, 0.3f, 0.14f, darkWood, new Vector3(90, 25, 0));
        Part(PrimitiveType.Cylinder, 2.77f, 0.93f, -0.58f, 0.18f, 0.06f, 0.18f, gold, new Vector3(90, 25, 0));
        for (int i = 0; i < 4; i++)   // rolled maps in a basket
            Part(PrimitiveType.Cylinder, 2.6f + i * 0.13f, 0.5f, 1.5f, 0.11f, 0.4f, 0.11f, paper, new Vector3(10 - i * 6, 0, 12 - i * 8));
        Part(PrimitiveType.Cylinder, 2.8f, 0.25f, 1.5f, 0.6f, 0.2f, 0.6f, rope);
    }

    void Globe()
    {
        Part(PrimitiveType.Cylinder, -2.5f, 0.1f, -1.9f, 0.6f, 0.05f, 0.6f, darkWood);
        Part(PrimitiveType.Cylinder, -2.5f, 0.4f, -1.9f, 0.1f, 0.3f, 0.1f, darkWood);
        GameObject globe = Ball(-2.5f, 1.05f, -1.9f, 0.75f, 0.75f, 0.75f, sea);
        globe.transform.localEulerAngles = new Vector3(0, 0, 23);   // tilted like Earth
        for (int i = 0; i < 9; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            GameObject patch = Ball(0, 0, 0, 1, 1, 1, land);
            patch.transform.SetParent(globe.transform, false);
            patch.transform.localPosition = dir * 0.47f;
            patch.transform.localRotation = Quaternion.LookRotation(dir);
            patch.transform.localScale = new Vector3(0.35f, 0.25f, 0.08f);
        }
        globe.AddComponent<MagicFloat>().spinSpeed = 25;
    }

    void TreasureChest()
    {
        Cube(2.6f, 0.3f, -1.9f, 0.7f, 0.45f, 1, wood);
        Cube(2.98f, 0.8f, -1.9f, 0.12f, 0.6f, 1, wood, new Vector3(0, 0, -15));   // open lid
        foreach (float z in new[] { -2.3f, -1.5f })
            Cube(2.6f, 0.3f, z, 0.74f, 0.49f, 0.09f, gold);
        for (int i = 0; i < 30; i++)
            Part(PrimitiveType.Cylinder, 2.6f + Random.Range(-0.25f, 0.2f), 0.55f + Random.Range(0f, 0.08f), -1.9f + Random.Range(-0.35f, 0.35f),
                 0.14f, 0.012f, 0.14f, gold, new Vector3(Random.Range(-20, 20), 0, Random.Range(-20, 20)));
        Cube(2.55f, 0.68f, -1.8f, 0.14f, 0.28f, 0.14f, NewMat("6FE8FF", 1.5f), new Vector3(15, 45, 20));
    }

    void Collection()
    {
        Material shell = NewMat("F4C9B8", 0);
        string[] glows = { "6FE8FF", "C77DFF", "9BFFC4" };
        foreach (float x in new[] { -2.4f, 2.4f })
            for (int row = 0; row < 3; row++)
            {
                float y = 0.9f + row * 0.6f;
                Cube(x, y, 2.6f, 1.4f, 0.07f, 0.38f, wood);
                for (int i = 0; i < 4; i++)
                {
                    float px = x - 0.5f + i * 0.33f;
                    int kind = (i + row) % 3;
                    if (kind == 0) Ball(px, y + 0.11f, 2.6f, 0.25f, 0.16f, 0.2f, shell);
                    else if (kind == 1)   // glowing jar
                    {
                        Part(PrimitiveType.Cylinder, px, y + 0.17f, 2.6f, 0.18f, 0.13f, 0.18f, NewMat(glows[row], 1));
                        Part(PrimitiveType.Cylinder, px, y + 0.32f, 2.6f, 0.2f, 0.02f, 0.2f, darkWood);
                    }
                    else Cube(px, y + 0.13f, 2.6f, 0.12f, 0.2f, 0.12f, Mat("Path"), new Vector3(0, 40, 12));
                }
            }
    }

    void Owl()   // the mysterious house guard
    {
        Material feathers = NewMat("8A6A55", 0);
        Ball(2.9f, 2.55f, 2.55f, 0.36f, 0.45f, 0.3f, feathers);
        Ball(2.9f, 2.86f, 2.52f, 0.36f, 0.3f, 0.3f, feathers);
        foreach (float side in new[] { -1f, 1f })
        {
            Ball(2.9f + side * 0.08f, 2.89f, 2.38f, 0.11f, 0.11f, 0.05f, gold);
            Ball(2.9f + side * 0.08f, 2.89f, 2.35f, 0.05f, 0.05f, 0.03f, darkWood);
            Cube(2.9f + side * 0.12f, 3.02f, 2.52f, 0.07f, 0.13f, 0.07f, feathers, new Vector3(0, 0, -side * 25));
        }
        Cube(2.9f, 2.8f, 2.37f, 0.06f, 0.07f, 0.05f, rope, new Vector3(0, 0, 45));
    }

    void RugAndLights()
    {
        Part(PrimitiveType.Cylinder, 0, 0.08f, -0.2f, 2.8f, 0.008f, 2.8f, sea);
        Part(PrimitiveType.Cylinder, 0, 0.09f, -0.2f, 2.3f, 0.008f, 2.3f, paper);
        for (int i = 0; i < 8; i++)   // compass rose
        {
            Quaternion turn = Quaternion.Euler(0, i * 45, 0);
            Vector3 p = turn * Vector3.forward * (i % 2 == 0 ? 0.5f : 0.3f);
            Cube(p.x, 0.1f + i * 0.0005f, p.z - 0.2f, 0.16f, 0.008f, i % 2 == 0 ? 1f : 0.6f, i % 2 == 0 ? red : darkWood, new Vector3(0, i * 45, 0));
        }
        Material amber = NewMat("FFB347", 2);
        foreach (Vector3 p in new[] { new Vector3(-1.9f, 2.35f, 1.9f), new Vector3(1.9f, 2.35f, -1.5f) })
        {
            Cube(p.x, p.y + 0.4f, p.z, 0.03f, 0.55f, 0.03f, rope);
            Ball(p.x, p.y, p.z, 0.22f, 0.3f, 0.22f, amber);
            Part(PrimitiveType.Cylinder, p.x, p.y + 0.16f, p.z, 0.26f, 0.03f, 0.26f, darkWood);
            Part(PrimitiveType.Cylinder, p.x, p.y - 0.16f, p.z, 0.2f, 0.03f, 0.2f, darkWood);
        }
    }

    // ---------- helpers ----------
    GameObject Cube(float x, float y, float z, float sx, float sy, float sz, Material m, Vector3 rotation = default)
    {
        return Part(PrimitiveType.Cube, x, y, z, sx, sy, sz, m, rotation);
    }

    GameObject Ball(float x, float y, float z, float sx, float sy, float sz, Material m)
    {
        return Part(PrimitiveType.Sphere, x, y, z, sx, sy, sz, m);
    }

    GameObject Part(PrimitiveType shape, float x, float y, float z, float sx, float sy, float sz, Material m, Vector3 rotation = default)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localEulerAngles = rotation;
        go.transform.localScale = new Vector3(sx, sy, sz);
        go.GetComponent<Renderer>().sharedMaterial = m;
        DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    Material Mat(string n)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + n + ".mat");
    }

    Material NewMat(string code, float glow)
    {
        ColorUtility.TryParseHtmlString("#" + code, out Color c);
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c;
        m.SetFloat("_Smoothness", 0.15f);
        if (glow > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
        }
        return m;
    }
#endif
}