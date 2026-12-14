using UnityEngine;

public class GardenerInterior : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;

    [ContextMenu("Build Interior")]
    void Build()
    {
        Transform old = transform.Find("Interior");
        if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
        root = new GameObject("Interior").transform;
        root.SetParent(transform, false);
        Random.InitState(4);

        WallsAndFloor();
        Bed();
        Bunny();
        TeaCorner();
        Cupboards();
        HangingPlants();
        ThirstyFlowers();
        RugAndLights();

        UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Interior");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    void WallsAndFloor()
    {
        Material light = NewMat("D9A878", 0), dark = NewMat("C8956A", 0);
        for (int i = 0; i < 13; i++)
            Cube(-3.06f + i * 0.51f, 0.065f, 0, 0.49f, 0.02f, 5.6f, i % 2 == 0 ? light : dark);

        Material paper = NewMat("F7CFDD", 0), dot = NewMat("E2779F", 0);
        Cube(0, 1.55f, 2.79f, 6.6f, 2.9f, 0.02f, paper);
        Cube(-3.29f, 1.55f, 0, 0.02f, 2.9f, 5.6f, paper);
        Cube(3.29f, 1.55f, 0, 0.02f, 2.9f, 5.6f, paper);
        for (int row = 0; row < 4; row++)
            for (float z = -2.5f + (row % 2) * 0.3f; z < 2.6f; z += 0.6f)
            {
                Ball(-3.27f, 1.1f + row * 0.5f, z, 0.02f, 0.09f, 0.09f, dot);
                Ball(3.27f, 1.1f + row * 0.5f, z, 0.02f, 0.09f, 0.09f, dot);
            }

        Material sky = NewMat("9FC8FF", 0.8f);
        foreach (float x in new[] { -2.2f, 2.2f })
        {
            Part(PrimitiveType.Cylinder, x, 1.7f, -2.77f, 1.05f, 0.02f, 1.05f, Mat("White"), new Vector3(90, 0, 0));
            Part(PrimitiveType.Cylinder, x, 1.7f, -2.74f, 0.9f, 0.02f, 0.9f, sky, new Vector3(90, 0, 0));
            foreach (float side in new[] { -0.6f, 0.6f })
                Part(PrimitiveType.Capsule, x + side, 1.65f, -2.68f, 0.3f, 0.7f, 0.12f, Mat("Pink"));
        }
    }

    void Bed()
    {
        Cube(2.75f, 0.25f, -0.1f, 1.1f, 0.35f, 2.2f, Mat("White"));
        Cube(2.75f, 0.5f, -0.1f, 1f, 0.2f, 2.1f, Mat("White"));
        Cube(2.75f, 0.62f, -0.4f, 1.08f, 0.1f, 1.5f, Mat("Pink"));
        Cube(2.75f, 0.75f, 1.03f, 1.15f, 1f, 0.12f, Mat("White"));
        Ball(2.75f, 0.68f, 0.65f, 0.75f, 0.2f, 0.45f, NewMat("FFF1F6", 0));
        for (int i = 0; i < 8; i++)   // flowers on the quilt
            Flower(2.45f + (i % 2) * 0.6f, 0.69f, -1f + (i / 2) * 0.4f);
    }

    void Bunny()
    {
        Material fur = Mat("White"), pink = Mat("Pink");
        Ball(2.7f, 0.82f, -0.5f, 0.35f, 0.3f, 0.45f, fur);
        Ball(2.7f, 0.95f, -0.75f, 0.25f, 0.25f, 0.25f, fur);
        foreach (float side in new[] { -0.07f, 0.07f })
        {
            Part(PrimitiveType.Capsule, 2.7f + side, 1.17f, -0.72f, 0.07f, 0.14f, 0.05f, fur, new Vector3(0, 0, -side * 150));
            Ball(2.7f + side * 0.8f, 0.98f, -0.87f, 0.04f, 0.04f, 0.04f, Mat("DarkWood"));
        }
        Ball(2.7f, 0.92f, -0.88f, 0.05f, 0.04f, 0.04f, pink);
        Ball(2.7f, 0.82f, -0.26f, 0.15f, 0.15f, 0.15f, fur);
    }

    void TeaCorner()
    {
        Part(PrimitiveType.Cylinder, -1.7f, 0.65f, -1.6f, 1.1f, 0.04f, 1.1f, Mat("White"));
        Part(PrimitiveType.Cylinder, -1.7f, 0.35f, -1.6f, 0.15f, 0.3f, 0.15f, Mat("Brown"));
        Ball(-1.7f, 0.85f, -1.6f, 0.34f, 0.3f, 0.34f, Mat("Pink"));
        Part(PrimitiveType.Cylinder, -1.48f, 0.9f, -1.6f, 0.07f, 0.12f, 0.07f, Mat("Pink"), new Vector3(0, 0, -55));
        Part(PrimitiveType.Cylinder, -2.05f, 0.75f, -1.45f, 0.17f, 0.07f, 0.17f, Mat("Teal"));
        Part(PrimitiveType.Cylinder, -1.45f, 0.75f, -1.85f, 0.17f, 0.07f, 0.17f, Mat("Teal"));
        Ball(-1.7f, 0.72f, -1.95f, 0.3f, 0.06f, 0.3f, Mat("Path"));   // plate of biscuits
        foreach (Vector3 p in new[] { new Vector3(-2.5f, 0.25f, -1.6f), new Vector3(-1.5f, 0.25f, -0.75f) })
            Part(PrimitiveType.Cylinder, p.x, p.y, p.z, 0.55f, 0.22f, 0.55f, NewMat("B9E4C9", 0));
    }

    void Cupboards()
    {
        // jam and seed jars, back left
        Cube(-2.85f, 1.1f, 2.6f, 0.85f, 2.1f, 0.35f, Mat("White"));
        string[] jam = { "E2557A", "F2A93B", "8FBF6A", "B06FD0" };
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 3; i++)
            {
                float x = -3.1f + i * 0.25f, y = 0.6f + row * 0.55f;
                Part(PrimitiveType.Cylinder, x, y, 2.38f, 0.17f, 0.12f, 0.17f, NewMat(jam[(row + i) % 4], 0));
                Part(PrimitiveType.Cylinder, x, y + 0.14f, 2.38f, 0.19f, 0.02f, 0.19f, Mat("Brown"));
            }
        // dresser with mirror, back right
        Cube(2.8f, 0.45f, 2.5f, 0.9f, 0.8f, 0.5f, Mat("White"));
        Part(PrimitiveType.Cylinder, 2.8f, 1.6f, 2.75f, 0.8f, 0.02f, 0.8f, Mat("Path"), new Vector3(90, 0, 0));
        Part(PrimitiveType.Cylinder, 2.8f, 1.6f, 2.72f, 0.65f, 0.02f, 0.65f, NewMat("DCEBFF", 0.4f), new Vector3(90, 0, 0));
        Part(PrimitiveType.Cylinder, 2.6f, 1f, 2.45f, 0.2f, 0.14f, 0.2f, Mat("Teal"));
        Flower(2.6f, 1.25f, 2.45f);
    }

    void HangingPlants()
    {
        foreach (Vector3 p in new[] { new Vector3(-2.3f, 2.3f, -0.8f), new Vector3(-1.2f, 2.45f, 2f),
                                      new Vector3(1.3f, 2.35f, 1.9f), new Vector3(2.4f, 2.3f, -1.8f) })
        {
            Part(PrimitiveType.Cylinder, p.x, p.y + 0.4f, p.z, 0.02f, 0.3f, 0.02f, Mat("Brown"));
            Part(PrimitiveType.Cylinder, p.x, p.y, p.z, 0.35f, 0.13f, 0.35f, Mat("Brown"));
            Ball(p.x, p.y + 0.2f, p.z, 0.45f, 0.3f, 0.45f, Mat("Leaves"));
            for (int i = 0; i < 14; i++)   // trailing vines
            {
                float a = (i % 3) * 2.1f;
                Ball(p.x + Mathf.Cos(a) * 0.2f, p.y - (i / 3) * 0.17f, p.z + Mathf.Sin(a) * 0.2f, 0.12f, 0.15f, 0.12f, Mat("Leaves"));
            }
        }
    }

    // three drooping flowers, for the watering activity later
    void ThirstyFlowers()
    {
        for (int i = 0; i < 3; i++)
        {
            float x = -0.8f + i * 0.8f;
            Part(PrimitiveType.Cylinder, x, 0.22f, 1.7f, 0.4f, 0.17f, 0.4f, Mat("Brown"));
            Part(PrimitiveType.Cylinder, x, 0.55f, 1.7f, 0.05f, 0.18f, 0.05f, Mat("Leaves"), new Vector3(-20, 0, 0));
            Ball(x, 0.7f, 1.6f, 0.18f, 0.13f, 0.18f, NewMat("B89AA8", 0));
        }
    }

    void RugAndLights()
    {
        Material pink = NewMat("F4A6C4", 0);
        for (int i = 0; i < 8; i++)
        {
            Quaternion turn = Quaternion.Euler(0, i * 45, 0);
            Vector3 p = turn * Vector3.forward * 0.9f;
            Part(PrimitiveType.Cylinder, p.x, 0.082f + i * 0.0005f, p.z - 0.2f, 1f, 0.008f, 1f, pink);
        }
        Part(PrimitiveType.Cylinder, 0, 0.095f, -0.2f, 1.4f, 0.008f, 1.4f, Mat("Glow"));

        for (int i = 0; i <= 20; i++)
        {
            float x = -3.1f + i * 0.31f;
            float sag = Mathf.Abs(Mathf.Sin(i * Mathf.PI / 5f)) * 0.18f;
            Ball(x, 2.9f - sag, 2.72f, 0.09f, 0.12f, 0.09f, Mat("Glow"));
        }
    }

    // ---------- helpers ----------
    void Flower(float x, float y, float z)
    {
        Material m = NewMat("FF6F91", 0);
        for (int i = 0; i < 5; i++)
        {
            Vector3 o = Quaternion.Euler(0, i * 72, 0) * Vector3.forward * 0.07f;
            Ball(x + o.x, y, z + o.z, 0.09f, 0.04f, 0.09f, m);
        }
        Ball(x, y + 0.02f, z, 0.06f, 0.05f, 0.06f, Mat("Glow"));
    }

    void Cube(float x, float y, float z, float sx, float sy, float sz, Material m)
    {
        Part(PrimitiveType.Cube, x, y, z, sx, sy, sz, m);
    }

    void Ball(float x, float y, float z, float sx, float sy, float sz, Material m)
    {
        Part(PrimitiveType.Sphere, x, y, z, sx, sy, sz, m);
    }

    void Part(PrimitiveType shape, float x, float y, float z, float sx, float sy, float sz, Material m, Vector3 rotation = default)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.transform.SetParent(root, false);
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localEulerAngles = rotation;
        go.transform.localScale = new Vector3(sx, sy, sz);
        go.GetComponent<Renderer>().sharedMaterial = m;
        DestroyImmediate(go.GetComponent<Collider>());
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