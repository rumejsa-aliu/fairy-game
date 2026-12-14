using UnityEngine;

public class PotionInterior : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;
    Material plum, wood, stone, fire, gold, black;

    [ContextMenu("Build Interior")]
    void Build()
    {
        Transform old = transform.Find("Interior");
        if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);

        root = new GameObject("Interior").transform;
        root.SetParent(transform, false);
        Random.InitState(3);

        plum = NewMat("5B3560", 0);
        wood = NewMat("7A4A32", 0);
        stone = NewMat("6E6680", 0);
        fire = NewMat("FF8A2A", 2.5f);
        gold = NewMat("FFD36B", 2);
        black = NewMat("17151C", 0);

        WallsAndFloor();
        Fireplace();
        Armchair();
        Bed();
        Cat();
        TeaTable();
        Bookshelf();
        HatAndHelmet();
        Decorations();

        UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Interior");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    void WallsAndFloor()
    {
        // floorboards
        for (int i = 0; i < 13; i++)
            Cube(-3.06f + i * 0.51f, 0.065f, 0, 0.49f, 0.02f, 5.6f, i % 2 == 0 ? wood : Mat("Brown"));

        // plum wallpaper
        Cube(0, 1.55f, 2.79f, 6.6f, 2.9f, 0.02f, plum);
        Cube(-3.29f, 1.55f, 0, 0.02f, 2.9f, 5.6f, plum);
        Cube(3.29f, 1.55f, 0, 0.02f, 2.9f, 5.6f, plum);

        // wooden panels on the lower wall
        for (float z = -2.6f; z <= 2.6f; z += 0.4f)
        {
            Cube(-3.26f, 0.45f, z, 0.04f, 0.8f, 0.34f, wood);
            Cube(3.26f, 0.45f, z, 0.04f, 0.8f, 0.34f, wood);
        }
        for (float x = -3f; x <= 3f; x += 0.4f)
            Cube(x, 0.45f, 2.76f, 0.34f, 0.8f, 0.04f, wood);

        // round windows with curtains, seen from inside
        Material night = NewMat("3A4A9C", 0.8f);
        foreach (float x in new[] { -2.2f, 2.2f })
        {
            Part(PrimitiveType.Cylinder, x, 1.7f, -2.78f, 1.05f, 0.02f, 1.05f, Mat("DarkWood"), new Vector3(90, 0, 0));
            Part(PrimitiveType.Cylinder, x, 1.7f, -2.75f, 0.9f, 0.02f, 0.9f, night, new Vector3(90, 0, 0));
            Cube(x, 1.7f, -2.72f, 0.05f, 0.9f, 0.02f, Mat("DarkWood"));
            Cube(x, 1.7f, -2.72f, 0.9f, 0.05f, 0.02f, Mat("DarkWood"));
            Cube(x, 2.35f, -2.68f, 1.5f, 0.07f, 0.07f, Mat("Brown"));
            foreach (float side in new[] { -0.6f, 0.6f })
                Part(PrimitiveType.Capsule, x + side, 1.65f, -2.68f, 0.3f, 0.7f, 0.12f, Mat("Red"));
        }
    }

    void Fireplace()
    {
        Cube(3.05f, 0.6f, -2.35f, 0.5f, 1.2f, 0.3f, stone);
        Cube(3.05f, 0.6f, -1.25f, 0.5f, 1.2f, 0.3f, stone);
        Cube(3.0f, 1.3f, -1.8f, 0.65f, 0.15f, 1.6f, Mat("DarkWood"));
        Cube(3.15f, 2.15f, -1.8f, 0.3f, 1.55f, 1f, stone);
        Cube(3.23f, 0.6f, -1.8f, 0.05f, 1.1f, 0.8f, black);
        Cube(3f, 0.1f, -1.8f, 0.7f, 0.08f, 1.4f, stone);

        for (int i = 0; i < 3; i++)
            Part(PrimitiveType.Cylinder, 3.0f, 0.2f + i * 0.04f, -2f + i * 0.2f, 0.14f, 0.3f, 0.14f, Mat("Brown"), new Vector3(90, i * 35 - 35, 0));

        for (int i = 0; i < 5; i++)   // flickering flames
        {
            GameObject flame = Part(PrimitiveType.Sphere, 3.02f, 0.4f + (i % 2) * 0.1f, -2.05f + i * 0.12f, 0.16f, 0.36f, 0.16f, fire);
            MagicFloat flicker = flame.AddComponent<MagicFloat>();
            flicker.spinSpeed = 60f;
            flicker.pulseAmount = 0.25f;
            flicker.bobHeight = 0.04f;
        }

        Light glow = new GameObject("FireLight").AddComponent<Light>();
        glow.transform.SetParent(root, false);
        glow.transform.localPosition = new Vector3(2.5f, 0.8f, -1.8f);
        glow.type = LightType.Point;
        glow.color = Hex("FF9A4A");
        glow.intensity = 6f;
        glow.range = 5f;

        Candle(3f, 1.38f, -2.3f);
        Candle(3f, 1.38f, -1.35f);
    }

    void Armchair()
    {
        Cube(1.7f, 0.35f, -1.8f, 0.8f, 0.3f, 0.9f, Mat("Red"));
        Cube(1.3f, 0.8f, -1.8f, 0.22f, 1f, 0.9f, Mat("Red"));
        Cube(1.65f, 0.6f, -2.3f, 0.85f, 0.35f, 0.18f, Mat("DarkWood"));
        Cube(1.65f, 0.6f, -1.3f, 0.85f, 0.35f, 0.18f, Mat("DarkWood"));
        Part(PrimitiveType.Sphere, 1.55f, 0.72f, -1.8f, 0.2f, 0.45f, 0.55f, plum);
    }

    void Bed()
    {
        Cube(-2.75f, 0.25f, 0.3f, 1.1f, 0.35f, 2.2f, Mat("DarkWood"));
        Cube(-2.75f, 0.5f, 0.3f, 1f, 0.2f, 2.1f, Mat("White"));
        Cube(-2.75f, 0.62f, 0f, 1.08f, 0.1f, 1.5f, Mat("Red"));
        Cube(-2.75f, 0.7f, 1.43f, 1.15f, 0.95f, 0.12f, Mat("DarkWood"));
        Part(PrimitiveType.Sphere, -2.75f, 0.68f, 1.05f, 0.75f, 0.2f, 0.45f, Mat("White"));
    }

    void Cat()   // asleep on the bed
    {
        Part(PrimitiveType.Sphere, -2.75f, 0.8f, -0.35f, 0.5f, 0.3f, 0.38f, black);
        Part(PrimitiveType.Sphere, -2.48f, 0.84f, -0.35f, 0.25f, 0.23f, 0.25f, black);
        Cube(-2.47f, 0.97f, -0.42f, 0.07f, 0.09f, 0.05f, black);
        Cube(-2.47f, 0.97f, -0.28f, 0.07f, 0.09f, 0.05f, black);
        Part(PrimitiveType.Capsule, -2.85f, 0.73f, -0.54f, 0.09f, 0.22f, 0.09f, black, new Vector3(0, 0, 90));
    }

    void TeaTable()
    {
        Part(PrimitiveType.Cylinder, -1.7f, 0.65f, -1.7f, 1.1f, 0.04f, 1.1f, wood);
        Part(PrimitiveType.Cylinder, -1.7f, 0.35f, -1.7f, 0.15f, 0.3f, 0.15f, Mat("DarkWood"));
        Part(PrimitiveType.Sphere, -1.7f, 0.86f, -1.7f, 0.34f, 0.3f, 0.34f, Mat("Teal"));
        Part(PrimitiveType.Sphere, -1.7f, 1.03f, -1.7f, 0.08f, 0.08f, 0.08f, gold);
        Part(PrimitiveType.Cylinder, -1.48f, 0.9f, -1.7f, 0.07f, 0.12f, 0.07f, Mat("Teal"), new Vector3(0, 0, -55));
        Part(PrimitiveType.Cylinder, -2.05f, 0.75f, -1.55f, 0.17f, 0.07f, 0.17f, Mat("White"));
        Part(PrimitiveType.Cylinder, -1.45f, 0.75f, -1.95f, 0.17f, 0.07f, 0.17f, Mat("White"));
        Part(PrimitiveType.Cylinder, -2.55f, 0.25f, -1.7f, 0.5f, 0.22f, 0.5f, Mat("Red"));
        Part(PrimitiveType.Cylinder, -1.6f, 0.25f, -0.85f, 0.5f, 0.22f, 0.5f, Mat("Red"));
    }

    void Bookshelf()
    {
        Cube(-2.8f, 1.15f, 2.72f, 1f, 2.2f, 0.06f, Mat("DarkWood"));
        Cube(-3.27f, 1.15f, 2.55f, 0.07f, 2.2f, 0.4f, Mat("DarkWood"));
        Cube(-2.33f, 1.15f, 2.55f, 0.07f, 2.2f, 0.4f, Mat("DarkWood"));
        Material[] covers = { Mat("Red"), Mat("Teal"), Mat("Leaves"), Mat("Path"), plum };
        foreach (float y in new[] { 0.15f, 0.7f, 1.25f, 1.8f })
        {
            Cube(-2.8f, y, 2.55f, 1f, 0.06f, 0.4f, Mat("Brown"));
            for (float x = -3.17f; x < -2.4f; x += 0.11f)
            {
                float h = Random.Range(0.28f, 0.45f);
                Cube(x, y + h / 2, 2.55f, 0.09f, h, 0.28f, covers[Random.Range(0, covers.Length)]);
            }
        }
    }

    void HatAndHelmet()
    {
        Part(PrimitiveType.Cylinder, 2.85f, 0.9f, 2.35f, 0.08f, 0.9f, 0.08f, Mat("DarkWood"));
        // witch hat on top
        Part(PrimitiveType.Cylinder, 2.85f, 1.83f, 2.35f, 0.7f, 0.02f, 0.7f, black);
        Part(PrimitiveType.Cylinder, 2.85f, 1.92f, 2.35f, 0.38f, 0.08f, 0.38f, Mat("Red"));
        Part(PrimitiveType.Cylinder, 2.85f, 2.08f, 2.35f, 0.28f, 0.09f, 0.28f, black);
        Part(PrimitiveType.Capsule, 2.9f, 2.28f, 2.35f, 0.15f, 0.17f, 0.15f, black, new Vector3(0, 0, -25));
        // motorcycle helmet
        Part(PrimitiveType.Sphere, 2.65f, 1.3f, 2.25f, 0.45f, 0.42f, 0.45f, Mat("Red"));
        Part(PrimitiveType.Sphere, 2.6f, 1.3f, 2.1f, 0.32f, 0.16f, 0.24f, black);
    }

    void Decorations()
    {
        // layered round rug
        Part(PrimitiveType.Cylinder, 0, 0.08f, -0.2f, 2.8f, 0.008f, 2.8f, Mat("Red"));
        Part(PrimitiveType.Cylinder, 0, 0.09f, -0.2f, 2.2f, 0.008f, 2.2f, black);
        Part(PrimitiveType.Cylinder, 0, 0.10f, -0.2f, 1.5f, 0.008f, 1.5f, plum);

        // wheel clock above the workbench
        Part(PrimitiveType.Cylinder, 3.25f, 2.15f, 0.4f, 0.9f, 0.03f, 0.9f, black, new Vector3(0, 0, 90));
        Part(PrimitiveType.Cylinder, 3.21f, 2.15f, 0.4f, 0.65f, 0.02f, 0.65f, Mat("White"), new Vector3(0, 0, 90));
        Cube(3.18f, 2.25f, 0.4f, 0.02f, 0.22f, 0.04f, black);
        Cube(3.18f, 2.15f, 0.48f, 0.02f, 0.04f, 0.18f, black);

        // fairy lights along the back wall
        for (int i = 0; i <= 20; i++)
        {
            float x = -3.1f + i * 0.31f;
            float sag = Mathf.Abs(Mathf.Sin(i * Mathf.PI / 5f)) * 0.18f;
            Part(PrimitiveType.Sphere, x, 2.85f - sag, 2.72f, 0.09f, 0.12f, 0.09f, gold);
        }

        Candle(-3.05f, 0.08f, -1.4f);
        Candle(-2.85f, 0.08f, -1.2f);
        Candle(2.95f, 0.08f, 1.8f);
    }

    void Candle(float x, float y, float z)
    {
        Part(PrimitiveType.Cylinder, x, y + 0.14f, z, 0.11f, 0.14f, 0.11f, Mat("White"));
        Part(PrimitiveType.Sphere, x, y + 0.34f, z, 0.08f, 0.13f, 0.08f, gold);
    }

    // ---------- helpers ----------
    void Cube(float x, float y, float z, float sx, float sy, float sz, Material m)
    {
        Part(PrimitiveType.Cube, x, y, z, sx, sy, sz, m);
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

    Color Hex(string code)
    {
        ColorUtility.TryParseHtmlString("#" + code, out Color c);
        return c;
    }

    Material NewMat(string code, float glow)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = Hex(code);
        m.SetFloat("_Smoothness", 0.15f);
        if (glow > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Hex(code) * glow);
        }
        return m;
    }
#endif
}