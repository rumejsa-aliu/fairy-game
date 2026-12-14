using System.Collections.Generic;
using UnityEngine;

public class ExplorerFairyStyle : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;
    Material wood, darkWood, rope, moss;

    [ContextMenu("Make Explorer Cottage")]
    void Make()
    {
        Transform old = transform.Find("FairyDetails");
        if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
        RemoveOldParts();
        root = new GameObject("FairyDetails").transform;
        root.SetParent(transform, false);
        Random.InitState(21);

        wood = NewMat("7A5236", 0);
        darkWood = NewMat("3E2A1E", 0);
        rope = NewMat("D8B98A", 0);
        moss = NewMat("3F6B45", 0);

        BoatRoof();
        Mast();
        foreach (float x in new[] { -2.2f, 2.2f }) Porthole(x);
        Lifebuoy();
        Surfboards();
        Campfire(P(3.3f, 0, -5f));
        Signpost(P(-4.5f, 0, -3.8f));
        ShoreThings();
        Moss();

        UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Explorer Cottage");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    void RemoveOldParts()
    {
        foreach (string n in new[] { "WindowLeft", "WindowRight", "Surfboard", "OutsideCrate" })
        {
            Transform t = transform.Find(n);
            if (t != null) UnityEditor.Undo.DestroyObjectImmediate(t.gameObject);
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

    // a point on the upturned boat: u = along the boat, v = over the top
    Vector3 Hull(float u, float v)
    {
        float x = Mathf.Lerp(-4.6f, 4.6f, u);
        float e = x / 4.6f;
        float s = Mathf.Sqrt(Mathf.Max(0f, 1f - e * e * e * e));
        float a = v * Mathf.PI;
        float y = Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 0.8f) * 2.4f * s + 0.6f * Mathf.Pow(e, 8);
        return new Vector3(x, y, -Mathf.Cos(a) * 3.8f * s);
    }

    // procedural mesh: the roof is a boat hull made of planks
    void BoatRoof()
    {
        Transform roof = transform.Find("Roof");
        if (roof == null) return;
        RoofMesh simple = roof.GetComponent<RoofMesh>();
        if (simple != null) UnityEditor.Undo.DestroyObjectImmediate(simple);

        MeshFilter filter = roof.GetComponent<MeshFilter>();
        MeshRenderer rend = roof.GetComponent<MeshRenderer>();
        UnityEditor.Undo.RecordObject(filter, "Explorer Cottage");
        UnityEditor.Undo.RecordObject(rend, "Explorer Cottage");
        filter.sharedMesh = Surface(24, 12, Hull);
        rend.sharedMaterials = new[] { wood, NewMat("5F3F2A", 0) };

        // wooden beams along the top and both edges
        Vector3 up = P(0, 3, 0);
        foreach (float v in new[] { 0f, 0.5f, 1f })
            for (int i = 0; i < 24; i++)
                Beam(up + Hull(i / 24f, v), up + Hull((i + 1) / 24f, v), 0.18f, darkWood);
    }

    void Mast()
    {
        Beam(P(2, 4.8f, 0), P(2, 8, 0), 0.16f, darkWood);
        Beam(P(1.2f, 7, 0), P(2.8f, 7, 0), 0.09f, darkWood);
        Part(PrimitiveType.Cylinder, P(2, 6.2f, 0), P(0.9f, 0.15f, 0.9f), wood);   // lookout
        Part(PrimitiveType.Cube, P(2.5f, 7.7f, 0), P(0.9f, 0.5f, 0.03f), NewMat("B23A48", 0));
        Beam(P(2, 7, 0), P(3.6f, 4.9f, 0), 0.03f, rope);
        Beam(P(2, 7, 0), P(0.4f, 5.3f, 0), 0.03f, rope);
        Part(PrimitiveType.Sphere, P(2, 8.1f, 0), P(0.25f, 0.25f, 0.25f), Mat("Glow"));
    }

    void Porthole(float x)
    {
        Vector3 c = P(x, 1.7f, -3.03f);
        Part(PrimitiveType.Cylinder, c, P(1f, 0.04f, 1f), Mat("Glow"), P(90, 0, 0));
        Torus(c + P(0, 0, -0.05f), 0.56f, 0.11f, darkWood);
        Torus(c + P(0, 0, -0.07f), 0.7f, 0.04f, rope);
        Part(PrimitiveType.Cube, c + P(0, 0, -0.06f), P(1f, 0.06f, 0.04f), darkWood);
        Part(PrimitiveType.Cube, c + P(0, 0, -0.06f), P(0.06f, 1f, 0.04f), darkWood);
        for (int i = 0; i < 8; i++)   // bolts
            Part(PrimitiveType.Sphere, c + Quaternion.Euler(0, 0, i * 45) * P(0, 0.56f, -0.16f), P(0.09f, 0.09f, 0.09f), Mat("Path"));
    }

    void Lifebuoy()
    {
        Vector3 c = P(-1.3f, 1.5f, -3.12f);
        Torus(c, 0.24f, 0.09f, NewMat("D9483B", 0));
        for (int i = 0; i < 4; i++)
            Part(PrimitiveType.Cube, c + Quaternion.Euler(0, 0, 45 + i * 90) * P(0, 0.24f, 0), P(0.12f, 0.2f, 0.2f), Mat("White"), P(0, 0, 45 + i * 90));
    }

    void Surfboards()
    {
        string[] colors = { "2FA3A0", "F2B35D" };
        for (int i = 0; i < 2; i++)
        {
            float x = 3.75f + i * 0.55f;
            Part(PrimitiveType.Sphere, P(x, 1.3f, -2.9f - i * 0.25f), P(0.65f, 2.6f, 0.14f), NewMat(colors[i], 0), P(0, 0, 8 + i * 6));
            Part(PrimitiveType.Sphere, P(x, 1.3f, -2.98f - i * 0.25f), P(0.1f, 2.3f, 0.05f), Mat("White"), P(0, 0, 8 + i * 6));
        }
    }

    void Campfire(Vector3 c)
    {
        for (int i = 0; i < 8; i++)
            Part(PrimitiveType.Sphere, c + Quaternion.Euler(0, i * 45, 0) * P(0, 0.1f, 0.55f), P(0.3f, 0.22f, 0.3f), Mat("Path"));
        for (int i = 0; i < 4; i++)
            Part(PrimitiveType.Cylinder, c + P(0, 0.15f, 0), P(0.14f, 0.4f, 0.14f), darkWood, P(75, i * 45, 0));
        for (int i = 0; i < 4; i++)
        {
            GameObject flame = Part(PrimitiveType.Sphere, c + Quaternion.Euler(0, i * 90, 0) * P(0, 0.35f, 0.1f), P(0.22f, 0.45f, 0.22f), NewMat(i % 2 == 0 ? "FF7A2F" : "FFC14D", 2.5f));
            MagicFloat flicker = flame.AddComponent<MagicFloat>();
            flicker.pulseAmount = 0.3f;
            flicker.bobHeight = 0.07f;
        }
        Beam(c + P(-1.5f, 0.2f, -0.5f), c + P(-0.9f, 0.2f, 0.7f), 0.4f, wood);   // log seat
        Beam(c + P(1.5f, 0.2f, -0.5f), c + P(0.9f, 0.2f, 0.7f), 0.4f, wood);
    }

    void Signpost(Vector3 c)
    {
        Beam(c, c + P(0, 1.8f, 0), 0.14f, darkWood);
        float[] turns = { 15, -30, 40 };
        for (int i = 0; i < 3; i++)
            Part(PrimitiveType.Cube, c + P(i % 2 == 0 ? 0.3f : -0.3f, 1.65f - i * 0.35f, -0.08f), P(0.9f, 0.24f, 0.07f), wood, P(0, turns[i], i * 4 - 4));
    }

    void ShoreThings()
    {
        Material shell = NewMat("F4C9B8", 0), star = NewMat("F28C5B", 0), glow = NewMat("6FE8FF", 1.5f);
        for (int i = 0; i < 14; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            Vector3 p = P(side * Random.Range(1.3f, 4.2f), 0.07f, Random.Range(-4.4f, -3.3f));
            if (i % 3 == 0)
                for (int a = 0; a < 5; a++)   // starfish
                {
                    Quaternion turn = Quaternion.Euler(0, a * 72, 0);
                    Part(PrimitiveType.Capsule, p + turn * P(0, 0, 0.12f), P(0.09f, 0.13f, 0.09f), star, P(90, a * 72, 0));
                }
            else
                Part(PrimitiveType.Sphere, p, P(0.28f, 0.16f, 0.22f), shell, P(0, Random.Range(0, 360), 0));
        }
        for (int i = 0; i < 9; i++)   // mysterious glowing mushrooms
        {
            Vector3 p = P(-4.2f - Random.value * 0.6f, 0, -2f + i * 0.45f);
            float h = Random.Range(0.2f, 0.6f);
            Beam(p, p + P(0, h, 0), 0.08f, Mat("White"));
            Part(PrimitiveType.Sphere, p + P(0, h, 0), P(0.3f, 0.16f, 0.3f), glow);
        }
        foreach (Vector3 p in new[] { P(-2.4f, 0.45f, -3.5f), P(-3.1f, 0.45f, -3.45f) })   // barrels
        {
            Part(PrimitiveType.Cylinder, p, P(0.65f, 0.45f, 0.65f), wood);
            Part(PrimitiveType.Cylinder, p + P(0, 0.25f, 0), P(0.69f, 0.03f, 0.69f), darkWood);
            Part(PrimitiveType.Cylinder, p + P(0, -0.25f, 0), P(0.69f, 0.03f, 0.69f), darkWood);
        }
    }

    void Moss()
    {
        foreach (float side in new[] { -3.45f, 3.45f })
            for (int i = 0; i < 45; i++)
                Part(PrimitiveType.Sphere, P(side + Random.Range(-0.2f, 0.2f), Random.Range(0f, 3f), -3.05f), P(0.22f, 0.15f, 0.1f), moss, P(0, 0, Random.Range(0, 180)));
    }

    // ---------- helpers ----------
    static Vector3 P(float x, float y, float z) { return new Vector3(x, y, z); }

    Mesh Surface(int rows, int cols, System.Func<float, float, Vector3> f)
    {
        List<Vector3> v = new List<Vector3>();
        List<int>[] tris = { new List<int>(), new List<int>() };
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
            {
                Vector3 a = f((float)i / rows, (float)j / cols), b = f((float)(i + 1) / rows, (float)j / cols);
                Vector3 c = f((float)(i + 1) / rows, (float)(j + 1) / cols), d = f((float)i / rows, (float)(j + 1) / cols);
                for (int side = 0; side < 2; side++)   // visible from both sides
                {
                    int n = v.Count;
                    v.AddRange(side == 0 ? new[] { a, b, c, d } : new[] { d, c, b, a });
                    tris[j % 2].AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }
            }
        Mesh mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(tris[0], 0);
        mesh.SetTriangles(tris[1], 1);
        mesh.RecalculateNormals();
        return mesh;
    }

    void Torus(Vector3 pos, float radius, float tube, Material m)
    {
        GameObject go = new GameObject("Ring");
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = Surface(32, 8, (u, v) =>
        {
            float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            return dir * (radius + tube * Mathf.Cos(b)) + Vector3.forward * tube * Mathf.Sin(b);
        });
        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { m, m };
    }

    // a cylinder stretched from point a to point b
    void Beam(Vector3 a, Vector3 b, float thickness, Material m)
    {
        GameObject go = Part(PrimitiveType.Cylinder, (a + b) / 2f, P(thickness, Vector3.Distance(a, b) / 2f, thickness), m);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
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