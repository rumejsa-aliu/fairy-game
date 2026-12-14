using System.Collections.Generic;
using UnityEngine;

public class ExploreForestBuilder : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;
    Mesh leafMesh, rockMesh;
    Dictionary<string, Material> materials = new Dictionary<string, Material>();

    // each trail is a list of points; some of them are dead ends
    Vector3[][] trails =
    {
        new[] { P(18, 0), P(27, -2), P(34, 3) },
        new[] { P(34, 3), P(38, 12), P(47, 14), P(54, 20) },
        new[] { P(34, 3), P(33, -8), P(40, -15), P(46, -15) },
        new[] { P(34, 3), P(45, -1), P(52, 6), P(62, 6) },
        new[] { P(47, 14), P(42, 24) },
        new[] { P(45, -1), P(55, -12), P(64, -16) },
        new[] { P(27, -2), P(26, 14) }
    };

    // open spots: x, z and w = radius
    Vector4[] clearings =
    {
        new Vector4(34, 0, 3, 3.5f), new Vector4(54, 0, 23, 4.5f), new Vector4(46, 0, -17, 3.5f), new Vector4(64, 0, 7, 3.8f),
        new Vector4(42, 0, 24, 2.5f), new Vector4(64, 0, -16, 2.5f), new Vector4(26, 0, 14, 2.5f)
    };

    static Vector3 P(float x, float z) { return new Vector3(x, 0, z); }

    [ContextMenu("Build Explore Forest")]
    void Build()
    {
        Transform old = transform.Find("Generated");
        if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
        root = new GameObject("Generated").transform;
        root.SetParent(transform, false);
        materials.Clear();
        Random.InitState(47);

        foreach (MeshFilter f in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (f.name == "Leaves") leafMesh = f.sharedMesh;
            if (f.name == "SteppingStone") rockMesh = f.sharedMesh;
        }

        OpenTheTreeLine();
        Part(root, PrimitiveType.Plane, P(45.75f, 3), new Vector3(5.25f, 1, 5.8f), "4F6B35", 0, true).localPosition += Vector3.down * 0.01f;
        Trails();
        Trees();
        Undergrowth();
        Ruins(P(54, 22));
        FallenLog(P(46, -17));
        RockPile(P(64, 7));
        Items();
        Fairy(new Vector3(7.8f, 1.3f, 1.2f));

        UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Explore Forest");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    void OpenTheTreeLine()
    {
        GameObject scenery = GameObject.Find("Scenery");
        Transform generated = scenery != null ? scenery.transform.Find("Generated") : null;
        if (generated == null) return;
        for (int i = generated.childCount - 1; i >= 0; i--)
        {
            Transform t = generated.GetChild(i);
            if (t.name == "Tree" && t.position.x > 13 && t.position.z > -6 && t.position.z < 7)
                UnityEditor.Undo.DestroyObjectImmediate(t.gameObject);
        }
    }

    bool IsOpen(Vector3 p, float width)
    {
        foreach (Vector4 c in clearings)
            if (Vector3.Distance(p, new Vector3(c.x, 0, c.z)) < c.w) return true;
        foreach (Vector3[] trail in trails)
            for (int i = 0; i < trail.Length - 1; i++)
            {
                // distance from p to this piece of trail (vector projection)
                Vector3 line = trail[i + 1] - trail[i];
                float t = Mathf.Clamp01(Vector3.Dot(p - trail[i], line) / line.sqrMagnitude);
                if (Vector3.Distance(p, trail[i] + line * t) < width) return true;
            }
        return false;
    }

    // stones only at the start of each trail, then the path fades out
    void Trails()
    {
        foreach (Vector3[] trail in trails)
            for (float d = 0; d < Vector3.Distance(trail[0], trail[1]) * 0.6f; d += 1.2f)
            {
                Vector3 p = Vector3.MoveTowards(trail[0], trail[1], d) + new Vector3(Random.Range(-0.3f, 0.3f), 0.03f, Random.Range(-0.3f, 0.3f));
                Rock(p, new Vector3(0.7f, 0.1f, 0.6f), "8D879C", false);
            }
    }

    void Trees()
    {
        string[] greens = { "1F4636", "2F6248", "4A7F55" };
        for (float x = 22; x <= 70; x += 3.1f)
            for (float z = -24; z <= 30; z += 3.1f)
            {
                Vector3 p = P(x + Random.Range(-1f, 1f), z + Random.Range(-1f, 1f));
                if (IsOpen(p, 1.8f)) continue;

                float h = Random.Range(3f, 6f);
                float thick = Random.Range(0.6f, 1.1f);
                Part(root, PrimitiveType.Cylinder, p + Vector3.up * h / 2, new Vector3(thick, h / 2, thick), "4A3326", 0, true);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 offset = new Vector3(Random.Range(-1f, 1f), i * 0.6f, Random.Range(-1f, 1f));
                    Leaf(p + Vector3.up * h + offset, Vector3.one * Random.Range(2.5f, 3.6f), greens[Random.Range(0, 3)]);
                }
            }
    }

    // bushes, ferns, mushrooms and rocks that block the view
    void Undergrowth()
    {
        for (int i = 0; i < 750; i++)
        {
            Vector3 p = P(Random.Range(22f, 69f), Random.Range(-23f, 29f));
            if (IsOpen(p, 1.3f)) continue;
            int kind = i % 10;

            if (kind < 4) Leaf(p + Vector3.up * 0.4f, Vector3.one * Random.Range(0.9f, 1.8f), kind < 2 ? "2F6248" : "4A7F55");
            else if (kind < 8)
                for (int f = 0; f < 6; f++)   // fern
                {
                    Transform blade = Part(root, PrimitiveType.Sphere, p, new Vector3(0.18f, 0.05f, 0.9f), "5E9466", 0);
                    blade.localRotation = Quaternion.Euler(-35, f * 60, 0);
                    blade.localPosition = p + blade.localRotation * Vector3.forward * 0.4f + Vector3.up * 0.1f;
                }
            else if (kind == 8)
            {
                Part(root, PrimitiveType.Cylinder, p + Vector3.up * 0.2f, new Vector3(0.14f, 0.2f, 0.14f), "F2EBDD", 0);
                Part(root, PrimitiveType.Sphere, p + Vector3.up * 0.45f, new Vector3(0.6f, 0.3f, 0.6f), i % 20 == 8 ? "8FD8FF" : "C77DFF", 1.2f);
            }
            else Rock(p + Vector3.up * 0.2f, Vector3.one * Random.Range(0.6f, 1.2f), "7F7A8C", false);
        }
    }

    void Ruins(Vector3 c)
    {
        for (float x = -2.4f; x <= 2.4f; x += 0.8f)   // broken wall that hides the compass
            Box(c + new Vector3(x, 0.8f + Random.Range(-0.2f, 0.2f), 1f), new Vector3(0.78f, 1.6f, 0.5f), "8B8698");
        foreach (float x in new[] { -3f, 3f })
            for (int i = 0; i < 4; i++)
                Box(c + new Vector3(x, 0.4f + i * 0.75f, -1), new Vector3(0.8f, 0.7f, 0.8f), "9C96A8");
        Box(c + new Vector3(-2.2f, 3.3f, -1), new Vector3(2.4f, 0.5f, 0.8f), "8B8698");
    }

    void FallenLog(Vector3 c)
    {
        Transform log = Part(root, PrimitiveType.Cylinder, c + Vector3.up * 0.65f, new Vector3(1.3f, 2.4f, 1.3f), "5A3D2B", 0, true);
        log.localRotation = Quaternion.Euler(0, 0, 90);
        for (int i = 0; i < 8; i++)
            Leaf(c + new Vector3(-2 + i * 0.55f, 1.3f, Random.Range(-0.3f, 0.3f)), new Vector3(0.8f, 0.3f, 0.8f), "4A7F55");
    }

    void RockPile(Vector3 c)
    {
        Rock(c + new Vector3(0, 0.9f, 0), new Vector3(2.6f, 2.4f, 2.6f), "7F7A8C", true);
        Rock(c + new Vector3(-0.8f, 0.5f, 2.3f), Vector3.one * 1.5f, "8B8698", true);
        Rock(c + new Vector3(-1.2f, 0.4f, -2.1f), Vector3.one * 1.2f, "9C96A8", true);
    }

    void Items()
    {
        Transform compass = Item("compass", new Vector3(54, 0.3f, 24));
        Part(compass, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.45f, 0.05f, 0.45f), "FFCB47", 0.7f);
        Part(compass, PrimitiveType.Cylinder, Vector3.up * 0.04f, new Vector3(0.34f, 0.03f, 0.34f), "F2EBDD", 0);
        Part(compass, PrimitiveType.Cube, Vector3.up * 0.09f, new Vector3(0.05f, 0.02f, 0.28f), "B23A48", 0);

        Transform bottle = Item("message in a bottle", new Vector3(46.5f, 0.3f, -18.3f));
        Part(bottle, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.28f, 0.3f, 0.28f), "3E8C8A", 0.5f).localRotation = Quaternion.Euler(0, 30, 80);
        Part(bottle, PrimitiveType.Cylinder, new Vector3(-0.32f, 0.05f, 0.18f), new Vector3(0.1f, 0.07f, 0.1f), "C2A878", 0).localRotation = Quaternion.Euler(0, 30, 80);

        Transform shell = Item("lucky shell", new Vector3(66.2f, 0.25f, 7.4f));
        for (int i = 0; i < 5; i++)
        {
            Quaternion turn = Quaternion.Euler(0, -50 + i * 25, 0);
            Part(shell, PrimitiveType.Sphere, turn * Vector3.forward * 0.14f, new Vector3(0.14f, 0.1f, 0.34f), i % 2 == 0 ? "F4A6C4" : "F4C9B8", 0.4f).localRotation = turn;
        }
    }

    Transform Item(string itemName, Vector3 pos)
    {
        Transform t = new GameObject(itemName).transform;
        t.SetParent(root, false);
        t.localPosition = pos;
        SphereCollider trigger = t.gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.8f;
        t.gameObject.AddComponent<ExplorerItem>().itemName = itemName;
        return t;
    }

    void Fairy(Vector3 pos)
    {
        Transform f = new GameObject("ExplorerFairy").transform;
        f.SetParent(root, false);
        f.localPosition = pos;
        f.gameObject.AddComponent<SphereCollider>().radius = 0.7f;
        f.gameObject.AddComponent<ExplorerQuest>();
        MagicFloat hover = f.gameObject.AddComponent<MagicFloat>();
        hover.spinSpeed = 0;
        hover.bobHeight = 0.15f;

        Part(f, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.4f, 0.35f, 0.4f), "2FA3A0", 0.3f);
        Part(f, PrimitiveType.Sphere, new Vector3(0, 0.52f, 0), Vector3.one * 0.38f, "E8B894", 0);
        Part(f, PrimitiveType.Sphere, new Vector3(0, 0.58f, 0.07f), Vector3.one * 0.42f, "5A3826", 0);
        foreach (float side in new[] { -1f, 1f })
        {
            Part(f, PrimitiveType.Sphere, new Vector3(side * 0.08f, 0.53f, -0.18f), Vector3.one * 0.05f, "3E2A1E", 0);
            Part(f, PrimitiveType.Sphere, new Vector3(side * 0.42f, 0.2f, 0.18f), new Vector3(0.55f, 0.8f, 0.04f), "BFF4FF", 1.2f).localRotation = Quaternion.Euler(0, 0, -side * 35);
        }
    }

    // ---------- helpers ----------
    void Box(Vector3 pos, Vector3 scale, string color)
    {
        Part(root, PrimitiveType.Cube, pos, scale, color, 0, true);
    }

    void Rock(Vector3 pos, Vector3 scale, string color, bool solid)
    {
        Transform t = Part(root, PrimitiveType.Sphere, pos, scale, color, 0, solid);
        if (rockMesh != null) t.GetComponent<MeshFilter>().sharedMesh = rockMesh;
        t.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
    }

    void Leaf(Vector3 pos, Vector3 scale, string color)
    {
        Transform t = Part(root, PrimitiveType.Sphere, pos, scale, color, 0);
        if (leafMesh != null) t.GetComponent<MeshFilter>().sharedMesh = leafMesh;
        t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // faster
    }

    Transform Part(Transform parent, PrimitiveType shape, Vector3 pos, Vector3 scale, string color, float glow, bool solid = false)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = Mat(color, glow);
        if (!solid) DestroyImmediate(go.GetComponent<Collider>());
        return go.transform;
    }

    // one material per colour, shared by all objects
    Material Mat(string code, float glow)
    {
        string key = code + glow;
        if (materials.ContainsKey(key)) return materials[key];

        ColorUtility.TryParseHtmlString("#" + code, out Color c);
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c;
        m.SetFloat("_Smoothness", 0.1f);
        if (glow > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
        }
        materials[key] = m;
        return m;
    }
#endif
}