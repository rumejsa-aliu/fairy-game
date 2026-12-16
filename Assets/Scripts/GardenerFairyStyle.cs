using System.Collections.Generic;
using UnityEngine;

public class GardenerFairyStyle : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;

    [ContextMenu("Make Blossom Cottage")]
    void Make()
    {
        Transform old = transform.Find("FairyDetails");
        if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
        RemoveOldParts();
        glassMat = null;
        Random.InitState(9);
        root = new GameObject("FairyDetails").transform;
        root.SetParent(transform, false);

        BlossomRoof();
        foreach (float x in new[] { -2.2f, 2.2f }) FlowerWindow(x);
        RoseArch();
        Greenhouse();
        Fence();
        Butterflies();

        UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Blossom Cottage");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    void RemoveOldParts()
    {
        foreach (string n in new[] { "WindowLeft", "WindowRight" })
        {
            Transform w = transform.Find(n);
            if (w != null) UnityEditor.Undo.DestroyObjectImmediate(w.gameObject);
        }
        Transform details = transform.Find("Details");
        if (details == null) return;
        for (int i = details.childCount - 1; i >= 0; i--)
        {
            Transform t = details.GetChild(i);
            Vector3 p = t.localPosition;
            bool frame = Mathf.Abs(Mathf.Abs(p.x) - 2.2f) < 0.6f && p.y > 1.15f && p.y < 2.25f && p.z < -3f;
            if (t.name == "Trim" && (frame || p.y > 4f))
                UnityEditor.Undo.DestroyObjectImmediate(t.gameObject);
        }
    }

    // procedural mesh: rows of overlapping petals forming a dome
    void BlossomRoof()
    {
        Transform roof = transform.Find("Roof");
        if (roof == null) return;
        RoofMesh simple = roof.GetComponent<RoofMesh>();
        if (simple != null) UnityEditor.Undo.DestroyObjectImmediate(simple);

        List<Vector3> v = new List<Vector3>();
        List<int>[] tris = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        const int rows = 8, count = 22;

        for (int i = 0; i < rows; i++)
        {
            float low = (float)i / rows;
            float high = Mathf.Min(1f, (i + 1.3f) / rows);
            for (int k = 0; k < count; k++)
            {
                float step = Mathf.PI * 2f / count;
                float a = (k + (i % 2) * 0.5f) * step;
                Petal(v, tris[i % 2],
                    Dome(a, high, 1f), Dome(a + step, high, 1f), Dome(a + step, low, 1.06f),
                    Dome(a + step / 2f, low, 1.08f) + Vector3.down * 0.25f, Dome(a, low, 1.06f));
            }
        }
        Blossom(v, tris[2], new Vector3(0, 3.9f, 0), 1.4f, 0.7f, 0);
        Blossom(v, tris[3], new Vector3(0, 4.05f, 0), 0.6f, 0.6f, 22);

        Mesh mesh = new Mesh { name = "BlossomRoof" };
        mesh.SetVertices(v);
        mesh.subMeshCount = 4;
        for (int i = 0; i < 4; i++) mesh.SetTriangles(tris[i], i);
        mesh.RecalculateNormals();

        MeshFilter filter = roof.GetComponent<MeshFilter>();
        MeshRenderer rend = roof.GetComponent<MeshRenderer>();
        UnityEditor.Undo.RecordObject(filter, "Blossom Cottage");
        UnityEditor.Undo.RecordObject(rend, "Blossom Cottage");
        filter.sharedMesh = mesh;
        rend.sharedMaterials = new[] { NewMat("E2779F", 0), NewMat("F4A6C4", 0), NewMat("FFF1F6", 0), NewMat("FFD36B", 1.5f) };
    }

    // a point on the roof: a = angle around, t = height (0 bottom, 1 top)
    Vector3 Dome(float a, float t, float flare)
    {
        float s = Mathf.Pow(1f - t, 0.7f) * flare;
        return new Vector3(Mathf.Cos(a) * 5.1f * s, 4f * t, Mathf.Sin(a) * 4.4f * s);
    }

    void Blossom(List<Vector3> v, List<int> tris, Vector3 c, float length, float lift, float turn)
    {
        for (int k = 0; k < 8; k++)
        {
            Vector3 dir = Quaternion.Euler(0, k * 45 + turn, 0) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * length * 0.3f;
            Petal(v, tris, c - side * 0.4f, c + side * 0.4f,
                c + dir * length * 0.7f + side + Vector3.up * lift * 0.5f,
                c + dir * length + Vector3.up * lift,
                c + dir * length * 0.7f - side + Vector3.up * lift * 0.5f);
        }
    }

    // flat shape drawn from both sides
    void Petal(List<Vector3> v, List<int> tris, params Vector3[] p)
    {
        int front = v.Count;
        v.AddRange(p);
        int back = v.Count;
        v.AddRange(p);
        for (int i = 1; i < p.Length - 1; i++)
        {
            tris.AddRange(new[] { front, front + i, front + i + 1 });
            tris.AddRange(new[] { back, back + i + 1, back + i });
        }
    }

    void FlowerWindow(float x)
    {
        for (int i = 0; i < 10; i++)
        {
            Quaternion turn = Quaternion.Euler(0, 0, i * 36);
            Part(PrimitiveType.Sphere, new Vector3(x, 1.75f, -3.05f) + turn * Vector3.up * 0.55f,
                 new Vector3(0.32f, 0.45f, 0.1f), Mat("White"), new Vector3(0, 0, i * 36));
        }
        Part(PrimitiveType.Cylinder, new Vector3(x, 1.75f, -3.1f), new Vector3(0.9f, 0.04f, 0.9f), Mat("Glow"), new Vector3(90, 0, 0));
        Part(PrimitiveType.Cube, new Vector3(x, 1.75f, -3.16f), new Vector3(0.9f, 0.05f, 0.03f), Mat("White"));
        Part(PrimitiveType.Cube, new Vector3(x, 1.75f, -3.16f), new Vector3(0.05f, 0.9f, 0.03f), Mat("White"));

        // window box
        Part(PrimitiveType.Cube, new Vector3(x, 0.85f, -3.2f), new Vector3(1.3f, 0.25f, 0.3f), Mat("Brown"));
        for (int i = 0; i < 9; i++)
            Flower(new Vector3(x - 0.55f + i * 0.14f, 1.02f + (i % 2) * 0.07f, -3.22f), 0.16f);
    }

    void RoseArch()
    {
        for (int i = 0; i <= 24; i++)
        {
            float a = i * Mathf.PI / 24f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 1.15f, 1.6f + Mathf.Sin(a) * 1.3f, -3.25f);
            Part(PrimitiveType.Sphere, p, Vector3.one * 0.28f, Mat("Leaves"));
            if (i % 2 == 0) Flower(p + Vector3.back * 0.18f, 0.22f);
        }
        foreach (float x in new[] { -1.15f, 1.15f })
            for (float y = 0.2f; y < 1.6f; y += 0.22f)
                Part(PrimitiveType.Sphere, new Vector3(x, y, -3.25f), Vector3.one * 0.22f, Mat("Leaves"));
    }

    void Greenhouse()
    {
        Vector3 c = new Vector3(4.6f, 0, 0.5f);
        Part(PrimitiveType.Cube, c + new Vector3(0, 0.15f, 0), new Vector3(2f, 0.3f, 2.4f), Mat("Path"));
        Part(PrimitiveType.Cube, c + new Vector3(0, 1.05f, 0), new Vector3(1.8f, 1.5f, 2.2f), Glass());
        foreach (float x in new[] { -0.9f, 0.9f })
        {
            foreach (float z in new[] { -1.1f, 0f, 1.1f })
                Part(PrimitiveType.Cube, c + new Vector3(x, 1.05f, z), new Vector3(0.08f, 1.55f, 0.08f), Mat("White"));
            Part(PrimitiveType.Cube, c + new Vector3(x, 1.82f, 0), new Vector3(0.08f, 0.08f, 2.3f), Mat("White"));
        }
        // glass roof
        Part(PrimitiveType.Cube, c + new Vector3(-0.47f, 2.15f, 0), new Vector3(1.15f, 0.06f, 2.3f), Glass(), new Vector3(0, 0, 35));
        Part(PrimitiveType.Cube, c + new Vector3(0.47f, 2.15f, 0), new Vector3(1.15f, 0.06f, 2.3f), Glass(), new Vector3(0, 0, -35));
        Part(PrimitiveType.Cube, c + new Vector3(0, 2.5f, 0), new Vector3(0.1f, 0.1f, 2.4f), Mat("White"));

        for (int i = 0; i < 6; i++)
        {
            Vector3 p = c + new Vector3((i % 2) * 0.8f - 0.4f, 0.45f, (i / 2) * 0.7f - 0.7f);
            Part(PrimitiveType.Cylinder, p, new Vector3(0.35f, 0.15f, 0.35f), Mat("Brown"));
            Part(PrimitiveType.Sphere, p + Vector3.up * 0.3f, Vector3.one * 0.4f, Mat("Leaves"));
            Flower(p + Vector3.up * 0.55f, 0.2f);
        }
    }

    void Fence()
    {
        foreach (float side in new[] { -1f, 1f })
        {
            for (float x = 1.5f; x <= 4.4f; x += 0.35f)
            {
                Part(PrimitiveType.Cube, new Vector3(side * x, 0.35f, -4.7f), new Vector3(0.14f, 0.7f, 0.08f), Mat("White"));
                Part(PrimitiveType.Cube, new Vector3(side * x, 0.7f, -4.7f), new Vector3(0.1f, 0.1f, 0.08f), Mat("White"), new Vector3(0, 0, 45));
            }
            Part(PrimitiveType.Cube, new Vector3(side * 2.95f, 0.45f, -4.65f), new Vector3(3f, 0.08f, 0.05f), Mat("White"));
        }
    }

    // animation: each butterfly circles its own centre point
    void Butterflies()
    {
        string[] colors = { "FF8FC7", "8FD8FF", "FFD36B", "B99BFF" };
        for (int i = 0; i < 4; i++)
        {
            Transform orbit = new GameObject("ButterflyOrbit").transform;
            orbit.SetParent(root, false);
            orbit.localPosition = new Vector3(-3f + i * 2f, 1.4f + (i % 2) * 0.6f, -4.2f);
            MagicFloat spin = orbit.gameObject.AddComponent<MagicFloat>();
            spin.spinSpeed = 70f + i * 20f;
            spin.bobHeight = 0.3f;

            Material m = NewMat(colors[i], 1.2f);
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject wing = Part(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.22f, 0.03f, 0.18f), m);
                wing.transform.SetParent(orbit, false);
                wing.transform.localPosition = new Vector3(0.7f + side * 0.1f, 0, 0);
                wing.transform.localEulerAngles = new Vector3(0, 0, side * 30);
            }
        }
    }

    void Flower(Vector3 p, float size)
    {
        string[] colors = { "FF8FC7", "FFF1F6", "C77DFF", "FF6F91" };
        Material m = NewMat(colors[Random.Range(0, 4)], 0.3f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 offset = Quaternion.Euler(0, 0, i * 72) * Vector3.up * size * 0.45f;
            Part(PrimitiveType.Sphere, p + offset, new Vector3(size * 0.6f, size * 0.6f, size * 0.25f), m);
        }
        Part(PrimitiveType.Sphere, p + Vector3.back * size * 0.15f, Vector3.one * size * 0.4f, Mat("Glow"));
    }

    GameObject Part(PrimitiveType shape, Vector3 pos, Vector3 scale, Material m, Vector3 rotation = default)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rotation;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // see-through green glass for the greenhouse (creates the material the first time)
    Material glassMat;
    Material Glass()
    {
        if (glassMat != null) return glassMat;

        const string path = "Assets/Materials/GreenGlass.mat";
        Material m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            UnityEditor.AssetDatabase.CreateAsset(m, path);
        }

        // switch the URP Lit material to "Transparent"
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", 5f);   // SrcAlpha
        m.SetFloat("_DstBlend", 10f);  // OneMinusSrcAlpha
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        m.SetShaderPassEnabled("ShadowCaster", false);   // glass casts no shadow

        Color c = new Color(0.65f, 1f, 0.8f, 0.22f);     // last number = how see-through (lower = clearer)
        m.SetColor("_BaseColor", c);
        m.color = c;
        m.SetFloat("_Smoothness", 0.9f);

        UnityEditor.EditorUtility.SetDirty(m);
        UnityEditor.AssetDatabase.SaveAssets();
        glassMat = m;
        return m;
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