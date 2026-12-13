using UnityEngine;

public class SceneryBuilder : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;
    Material bark, leafDark, leafMid, leafLight, stone, white;
    Material[] glows;

    [ContextMenu("Build Scenery")]
    void Build()
    {
        Transform old = transform.Find("Generated");
        if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
        root = Empty(transform, "Generated", Vector3.zero);
        Random.InitState(7);   // same seed = same layout every time
        MakeMaterials();

        CentralTree();
        Forest();
        Paths();
        Plants();
        Grass();
        FairyLights();
        Sky();

        UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Scenery");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    void MakeMaterials()
    {
        bark = Mat("5A3D2B", 0);
        leafDark = Mat("2F5D46", 0);
        leafMid = Mat("4E8A5A", 0);
        leafLight = Mat("8FBF6A", 0);
        stone = Mat("A79FB5", 0);
        white = Mat("F2EBDD", 0);
        glows = new[] { Mat("FF8FC7", 2), Mat("8FD8FF", 2), Mat("FFD36B", 2), Mat("B99BFF", 2), Mat("9BFFC4", 2) };
    }

    void CentralTree()
    {
        GameObject tree = GameObject.Find("CentralTree");
        if (tree == null) return;
        for (int i = tree.transform.childCount - 1; i >= 0; i--)
            UnityEditor.Undo.DestroyObjectImmediate(tree.transform.GetChild(i).gameObject);

        Transform t = Empty(tree.transform, "LeafyTree", Vector3.zero);
        Part(t, PrimitiveType.Cylinder, "Trunk", new Vector3(0, 2.4f, 0), new Vector3(1.3f, 2.4f, 1.3f), bark, true);

        for (int i = 0; i < 6; i++)   // roots and branches
        {
            Quaternion turn = Quaternion.Euler(0, i * 60, 0);
            Part(t, PrimitiveType.Capsule, "Root", turn * new Vector3(0, 0.15f, 0.8f), new Vector3(0.4f, 0.7f, 0.4f), bark).localRotation = turn * Quaternion.Euler(75, 0, 0);
            Part(t, PrimitiveType.Capsule, "Branch", turn * new Vector3(0, 4.6f, 0.9f), new Vector3(0.3f, 1.2f, 0.3f), bark).localRotation = turn * Quaternion.Euler(50, 0, 0);
        }

        Canopy(t, new Vector3(0, 6.2f, 0), 3f, 110);

        for (int i = 0; i < 10; i++)   // coloured lanterns on strings
        {
            Vector3 p = Quaternion.Euler(0, i * 36, 0) * new Vector3(0, 0, Random.Range(1.7f, 2.8f));
            p.y = Random.Range(2.9f, 4f);
            Part(t, PrimitiveType.Cylinder, "String", p + Vector3.up * 0.7f, new Vector3(0.02f, 0.7f, 0.02f), bark);
            Part(t, PrimitiveType.Cylinder, "Cap", p + Vector3.up * 0.2f, new Vector3(0.2f, 0.03f, 0.2f), bark);
            Part(t, PrimitiveType.Sphere, "Lantern", p, new Vector3(0.28f, 0.36f, 0.28f), glows[i % glows.Length]);
        }
        UnityEditor.Undo.RegisterCreatedObjectUndo(t.gameObject, "Build Scenery");
    }

    void Canopy(Transform parent, Vector3 centre, float radius, int clumps)
    {
        Material[] leaves = { leafDark, leafMid, leafLight };
        for (int i = 0; i < clumps; i++)
        {
            Vector3 offset = Random.insideUnitSphere * radius;
            offset.y *= 0.6f;   // wider than tall
            float size = Random.Range(0.3f, 0.55f) * radius;
            int shade = offset.y > 0.4f ? 2 : offset.y > -0.4f ? 1 : 0;   // lighter on top
            Part(parent, PrimitiveType.Sphere, "Leaves", centre + offset, Vector3.one * size, leaves[shade]);
        }
    }

    void Forest()
    {
        for (int i = 0; i < 46; i++)
        {
            float angle = i * Mathf.PI * 2f / 46;
            float distance = Random.Range(17f, 19.5f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * distance, 0, Mathf.Sin(angle) * distance);
            if (pos.z < -9f) continue;   // keep the camera view open

            float height = Random.Range(3f, 7f);
            Transform t = Empty(root, "Tree", pos);
            Part(t, PrimitiveType.Cylinder, "Trunk", new Vector3(0, height / 2, 0), new Vector3(0.7f, height / 2, 0.7f), bark, true);
            Canopy(t, new Vector3(0, height + 0.8f, 0), Random.Range(1.7f, 2.6f), 16);
            if (i % 4 == 0)
                Part(t, PrimitiveType.Sphere, "Lantern", new Vector3(0, height * 0.6f, -0.55f), Vector3.one * 0.4f, glows[i % glows.Length]);
        }
    }

    void Paths()
    {
        Path(new Vector3(0, 0, -13), new Vector3(0, 0, -2.5f));
        foreach (CottageBuilder house in FindObjectsByType<CottageBuilder>(FindObjectsSortMode.None))
        {
            Vector3 door = house.transform.position + new Vector3(0, 0, -4);
            Path(door.normalized * 2.5f, door);
        }
    }

    void Path(Vector3 from, Vector3 to)
    {
        int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / 0.8f);
        for (int i = 0; i <= steps; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, (float)i / steps);
            p += new Vector3(Random.Range(-0.2f, 0.2f), 0.03f, Random.Range(-0.2f, 0.2f));
            Part(root, PrimitiveType.Cylinder, "SteppingStone", p, new Vector3(Random.Range(0.7f, 1f), 0.03f, Random.Range(0.6f, 0.9f)), stone);
        }
    }

    bool IsFree(Vector3 p)
    {
        if (p.magnitude < 2f) return false;
        if (Vector3.Distance(p, new Vector3(-8, 0, -7)) < 4f) return false;   // saved for the pond
        if (Mathf.Abs(p.x) < 1f && p.z < 0) return false;                     // front path
        foreach (CottageBuilder house in FindObjectsByType<CottageBuilder>(FindObjectsSortMode.None))
        {
            Vector3 d = p - house.transform.position;
            if (Mathf.Abs(d.x) < 4.3f && d.z > -5f && d.z < 3.8f) return false;
        }
        return true;
    }

    Vector3 RandomSpot()
    {
        return new Vector3(Random.Range(-17f, 17f), 0, Random.Range(-13f, 17f));
    }

    void Plants()
    {
        for (int i = 0; i < 220; i++)
        {
            Vector3 p = RandomSpot();
            if (!IsFree(p)) continue;
            int kind = i % 10;

            if (kind < 6)   // flower
            {
                float h = Random.Range(0.25f, 0.5f);
                Part(root, PrimitiveType.Cylinder, "Stem", p + Vector3.up * h / 2, new Vector3(0.04f, h / 2, 0.04f), leafMid);
                Material petal = glows[Random.Range(0, glows.Length)];
                for (int j = 0; j < 5; j++)
                {
                    Quaternion turn = Quaternion.Euler(0, j * 72, 0);
                    Part(root, PrimitiveType.Sphere, "Petal", p + Vector3.up * h + turn * Vector3.forward * 0.1f, new Vector3(0.1f, 0.05f, 0.17f), petal).localRotation = turn;
                }
                Part(root, PrimitiveType.Sphere, "Center", p + Vector3.up * (h + 0.03f), Vector3.one * 0.09f, white);
            }
            else if (kind < 8)   // glowing mushroom
            {
                float s = Random.Range(0.6f, 1.4f);
                Part(root, PrimitiveType.Cylinder, "MushroomStem", p + Vector3.up * 0.2f * s, new Vector3(0.15f, 0.2f, 0.15f) * s, white);
                Part(root, PrimitiveType.Sphere, "MushroomCap", p + Vector3.up * 0.4f * s, new Vector3(0.55f, 0.3f, 0.55f) * s, glows[Random.Range(0, glows.Length)]);
            }
            else if (kind == 8)
                Part(root, PrimitiveType.Sphere, "Rock", p, new Vector3(Random.Range(0.5f, 1.2f), Random.Range(0.3f, 0.7f), Random.Range(0.5f, 1f)), stone);
            else
                Canopy(root, p + Vector3.up * 0.3f, 0.7f, 6);   // bush
        }
    }

    // procedural mesh: thousands of grass blades combined into one object (fast to draw)
    void Grass()
    {
        const int blades = 4000;
        Vector3[] vertices = new Vector3[blades * 3];
        Vector3[] normals = new Vector3[blades * 3];
        int[] triangles = new int[blades * 6];

        for (int i = 0; i < blades; i++)
        {
            Vector3 p = RandomSpot();
            if (!IsFree(p)) continue;
            Vector3 side = Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.right * 0.05f;
            int v = i * 3;
            vertices[v] = p - side;
            vertices[v + 1] = p + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0.2f, 0.45f), Random.Range(-0.1f, 0.1f));
            vertices[v + 2] = p + side;
            normals[v] = normals[v + 1] = normals[v + 2] = Vector3.up;
            // two triangles with opposite order, so the blade is visible from both sides
            new[] { v, v + 1, v + 2, v + 2, v + 1, v }.CopyTo(triangles, i * 6);
        }

        Mesh mesh = new Mesh { name = "Grass", vertices = vertices, normals = normals, triangles = triangles };
        MeshObject("Grass", mesh, leafLight);
    }

    void FairyLights()
    {
        foreach (CottageBuilder house in FindObjectsByType<CottageBuilder>(FindObjectsSortMode.None))
        {
            Vector3 end = house.transform.position + new Vector3(0, 3.3f, -3.3f);
            Vector3 start = new Vector3(0, 4.8f, 0) + new Vector3(end.x, 0, end.z).normalized * 0.8f;
            Vector3 control = (start + end) / 2f + Vector3.down * 2f;   // pulls the string down

            const int samples = 24;
            Vector3[] vertices = new Vector3[(samples + 1) * 2];
            int[] triangles = new int[samples * 12];

            for (int i = 0; i <= samples; i++)
            {
                Vector3 p = Bezier(start, control, end, (float)i / samples);
                vertices[i * 2] = p;
                vertices[i * 2 + 1] = p + Vector3.up * 0.04f;
                if (i % 2 == 1)
                    Part(root, PrimitiveType.Sphere, "Bulb", p + Vector3.down * 0.12f, new Vector3(0.18f, 0.24f, 0.18f), glows[(i / 2) % glows.Length]);
                if (i == samples) continue;
                int v = i * 2;
                new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3, v + 2, v + 1, v, v + 3, v + 1, v + 2 }.CopyTo(triangles, i * 12);
            }

            Mesh mesh = new Mesh { name = "Wire", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            MeshObject("Wire", mesh, bark);
        }
    }

    // De Casteljau: repeatedly interpolate between the control points
    Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        Vector3 ab = Vector3.Lerp(a, b, t);
        Vector3 bc = Vector3.Lerp(b, c, t);
        return Vector3.Lerp(ab, bc, t);
    }

    // panoramic skybox generated from code, plus soft fog
    void Sky()
    {
        Texture2D tex = new Texture2D(1024, 512);
        for (int y = 0; y < 512; y++)
            for (int x = 0; x < 1024; x++)
            {
                float h = Mathf.Clamp01((y - 256) / 256f);   // 0 = horizon, 1 = top
                Color c = Color.Lerp(Hex("E8A9D0"), Hex("6D5BA8"), Mathf.Clamp01(h * 2.5f));
                c = Color.Lerp(c, Hex("1D1B4A"), Mathf.Clamp01((h - 0.4f) * 1.6f));
                if (h > 0.2f && Random.value < 0.0012f) c = Color.white;   // stars
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        UnityEditor.AssetDatabase.CreateAsset(tex, "Assets/Materials/DreamSkyTexture.asset");

        Material sky = new Material(Shader.Find("Skybox/Panoramic"));
        sky.mainTexture = tex;
        UnityEditor.AssetDatabase.CreateAsset(sky, "Assets/Materials/DreamSky.mat");

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Hex("8A7FB0");
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Hex("9C86C4");
        RenderSettings.fogDensity = 0.018f;
    }

    // ---------- small helpers ----------
    Color Hex(string code)
    {
        ColorUtility.TryParseHtmlString("#" + code, out Color c);
        return c;
    }

    Material Mat(string code, float glow)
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

    Transform Empty(Transform parent, string n, Vector3 pos)
    {
        Transform t = new GameObject(n).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    Transform Part(Transform parent, PrimitiveType shape, string n, Vector3 pos, Vector3 scale, Material m, bool solid = false)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = n;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!solid) DestroyImmediate(go.GetComponent<Collider>());
        return go.transform;
    }

    void MeshObject(string n, Mesh mesh, Material m)
    {
        Transform t = Empty(root, n, Vector3.zero);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
    }
#endif
}