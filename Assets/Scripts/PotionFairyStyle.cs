using System.Collections.Generic;
using UnityEngine;

public class PotionFairyStyle : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;

    [ContextMenu("Make Fairy Cottage")]
    void Make()
    {
        Transform old = transform.Find("FairyDetails");
        if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
        RemoveOldParts();
        Random.InitState(5);
        root = Empty(transform, "FairyDetails", Vector3.zero);

        WitchRoof();
        Chimney();
        WindowsAndDoor();
        Vines();
        Toadstool(new Vector3(-4.6f, 0, -2.6f), 1.6f);
        Toadstool(new Vector3(-4.2f, 0, -3.8f), 0.8f);
        Toadstool(new Vector3(4.5f, 0, -2.4f), 1.2f);
        Crystals(new Vector3(3.9f, 0, -3.6f));
        Crystals(new Vector3(-3.6f, 0, -4.9f));
        CauldronMagic();
        Inside();

        UnityEditor.Undo.RegisterCreatedObjectUndo(root.gameObject, "Fairy Cottage");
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

    // procedural mesh: a curved, bent roof made of overlapping shingle rows
    void WitchRoof()
    {
        Transform roof = transform.Find("Roof");
        if (roof == null) return;
        RoofMesh simple = roof.GetComponent<RoofMesh>();
        if (simple != null) UnityEditor.Undo.DestroyObjectImmediate(simple);

        List<Vector3> v = new List<Vector3>();
        List<int> dark = new List<int>();
        List<int> light = new List<int>();
        const int rows = 12;

        for (int i = 0; i < rows; i++)
        {
            Vector3[] bottom = Ring((float)i / rows, 1.1f);
            Vector3[] top = Ring((float)(i + 1) / rows, 1f);
            List<int> tris = i % 2 == 0 ? dark : light;
            Vector3[] next = Ring((float)(i + 1) / rows, 1.1f);

            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4;
                Quad(v, tris, bottom[k], top[k], top[n], bottom[n]);
                Quad(v, tris, top[k], next[k], next[n], top[n]);    // shingle edge
                Quad(v, tris, top[n], next[n], next[k], top[k]);
            }
        }
        Vector3[] eaves = Ring(0, 1.1f);   // ceiling, visible from inside
        Quad(v, dark, eaves[0], eaves[1], eaves[2], eaves[3]);
        Quad(v, dark, eaves[3], eaves[2], eaves[1], eaves[0]);

        Mesh mesh = new Mesh { name = "WitchRoof" };
        mesh.SetVertices(v);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(dark, 0);
        mesh.SetTriangles(light, 1);
        mesh.RecalculateNormals();

        MeshFilter filter = roof.GetComponent<MeshFilter>();
        MeshRenderer rend = roof.GetComponent<MeshRenderer>();
        UnityEditor.Undo.RecordObject(filter, "Fairy Cottage");
        UnityEditor.Undo.RecordObject(rend, "Fairy Cottage");
        filter.sharedMesh = mesh;
        rend.sharedMaterials = new[] { NewMat("5E1015", 0), NewMat("8C1C24", 0) };
    }

    // the 4 corners of the roof at height t (0 = bottom, 1 = tip)
    Vector3[] Ring(float t, float flare)
    {
        float s = Mathf.Pow(1f - t, 1.5f) * flare;
        float w = 4.1f * s, d = 3.5f * s;
        float y = 4.8f * t;
        float bend = 1.6f * t * t * t;   // makes the tip lean sideways
        return new[] { new Vector3(bend - w, y, -d), new Vector3(bend + w, y, -d),
                       new Vector3(bend + w, y, d), new Vector3(bend - w, y, d) };
    }

    void Chimney()
    {
        for (int i = 0; i < 5; i++)
        {
            float x = 2.3f + Mathf.Sin(i * 1.4f) * 0.15f;
            Part("Brick", PrimitiveType.Cube, new Vector3(x, 4f + i * 0.5f, 1f), new Vector3(0.65f, 0.55f, 0.65f),
                 Mat(i % 2 == 0 ? "Charcoal" : "DarkWood"), new Vector3(0, i * 20, Mathf.Sin(i) * 8));
        }
        Part("ChimneyCap", PrimitiveType.Cylinder, new Vector3(2.1f, 6.4f, 1f), new Vector3(0.95f, 0.08f, 0.95f), Mat("Red"));
        Particles(new Vector3(2.1f, 6.6f, 1f), Hex("B99BFF"), 0.55f, 0.5f, 5f, 8f);
    }

    void WindowsAndDoor()
    {
        foreach (float x in new[] { -2.2f, 2.2f })
        {
            Part("RoundWindow", PrimitiveType.Cylinder, new Vector3(x, 1.7f, -3.02f), new Vector3(1f, 0.04f, 1f), Mat("Glow"), new Vector3(90, 0, 0));
            Arc(new Vector3(x, 1.7f, -3.08f), 0.55f, 0.09f, 360, Mat("DarkWood"));
            Part("Bar", PrimitiveType.Cube, new Vector3(x, 1.7f, -3.09f), new Vector3(1.05f, 0.06f, 0.05f), Mat("DarkWood"));
            Part("Bar", PrimitiveType.Cube, new Vector3(x, 1.7f, -3.09f), new Vector3(0.06f, 1.05f, 0.05f), Mat("DarkWood"));
        }
        Arc(new Vector3(0, 2.2f, -3.1f), 0.88f, 0.12f, 180, Mat("Red"));
        Part("Moon", PrimitiveType.Sphere, new Vector3(0, 3.1f, -3.2f), new Vector3(0.3f, 0.3f, 0.1f), Mat("Glow"));
    }

    void Vines()
    {
        Material flower = NewMat("C77DFF", 1.5f);
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 60; i++)
            {
                float y = i * 0.052f;
                float x = side * (3.35f + Mathf.Sin(y * 4f) * 0.25f);
                Vector3 p = new Vector3(x + Random.Range(-0.15f, 0.15f), y, -3.12f);
                Part("Ivy", PrimitiveType.Sphere, p, new Vector3(0.22f, 0.14f, 0.06f), Mat("Leaves"), new Vector3(0, 0, Random.Range(0f, 180f)));
                if (i % 8 == 0)
                    Part("Blossom", PrimitiveType.Sphere, p + Vector3.back * 0.06f, Vector3.one * 0.11f, flower);
            }
    }

    void Toadstool(Vector3 pos, float s)
    {
        Lathe("ToadStem", pos, s, Mat("White"), V(0, 0), V(0.32f, 0), V(0.18f, 0.5f), V(0.22f, 1f), V(0, 1.05f));
        Lathe("ToadCap", pos + Vector3.up * 0.9f * s, s, Mat("Red"), V(0, 0), V(0.85f, 0), V(0.8f, 0.22f), V(0.5f, 0.55f), V(0, 0.7f));
        for (int i = 0; i < 8; i++)
        {
            Quaternion turn = Quaternion.Euler(0, i * 45, 0);
            float r = i % 2 == 0 ? 0.66f : 0.4f;
            float h = i % 2 == 0 ? 0.4f : 0.6f;
            Vector3 p = pos + Vector3.up * (0.9f + h) * s + turn * Vector3.forward * r * s;
            Part("Dot", PrimitiveType.Sphere, p, new Vector3(0.18f, 0.1f, 0.18f) * s, Mat("White"));
        }
    }

    void Crystals(Vector3 pos)
    {
        Material glow = NewMat("C77DFF", 1.2f);
        for (int i = 0; i < 6; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-0.4f, 0.4f), 0, Random.Range(-0.3f, 0.3f));
            float h = Random.Range(0.3f, 0.8f);
            Part("Crystal", PrimitiveType.Cube, pos + offset + Vector3.up * h / 2, new Vector3(0.18f, h, 0.18f), glow,
                 new Vector3(offset.z * 50, 45, -offset.x * 50));
        }
    }

    void CauldronMagic()
    {
        Vector3 c = new Vector3(-2.2f, 0, -4.2f);
        Particles(c + Vector3.up * 1.1f, Hex("7DFFCF"), 0.14f, 0.5f, 2f, 18f);

        Light glow = Empty(root, "CauldronGlow", c + Vector3.up * 1.6f).gameObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = Hex("7DFFCF");
        glow.range = 4f;
        glow.intensity = 3f;

        for (int i = 0; i < 6; i++)   // logs and flames under the pot
        {
            Quaternion turn = Quaternion.Euler(0, i * 60, 0);
            Part("Log", PrimitiveType.Cylinder, c + turn * Vector3.forward * 0.65f + Vector3.up * 0.1f,
                 new Vector3(0.18f, 0.35f, 0.18f), Mat("Brown"), new Vector3(90, i * 60, 0));
            Part("Fire", PrimitiveType.Sphere, c + turn * Vector3.forward * 0.55f + Vector3.up * 0.2f,
                 new Vector3(0.18f, 0.32f, 0.18f), NewMat("FF7A2F", 2));
        }
    }

    void Inside()
    {
        for (int i = 0; i < 7; i++)   // drying herbs
        {
            float x = -2.4f + i * 0.8f;
            Part("Thread", PrimitiveType.Cylinder, new Vector3(x, 2.75f, 1.6f), new Vector3(0.02f, 0.25f, 0.02f), Mat("Brown"));
            Part("Herb", PrimitiveType.Capsule, new Vector3(x, 2.35f, 1.6f), new Vector3(0.18f, 0.2f, 0.18f), Mat(i % 2 == 0 ? "Leaves" : "Red"));
        }
        // open spell book
        Part("PageLeft", PrimitiveType.Cube, new Vector3(2.6f, 0.91f, -0.1f), new Vector3(0.45f, 0.04f, 0.3f), Mat("White"), new Vector3(8, 0, 0));
        Part("PageRight", PrimitiveType.Cube, new Vector3(2.6f, 0.91f, 0.22f), new Vector3(0.45f, 0.04f, 0.3f), Mat("White"), new Vector3(-8, 0, 0));
        // broom in the corner
        Part("BroomStick", PrimitiveType.Cylinder, new Vector3(-2.9f, 0.95f, -2.4f), new Vector3(0.08f, 0.8f, 0.08f), Mat("Brown"), new Vector3(0, 0, 12));
        Part("BroomHead", PrimitiveType.Capsule, new Vector3(-2.74f, 0.25f, -2.4f), new Vector3(0.35f, 0.25f, 0.25f), Mat("Path"), new Vector3(0, 0, 12));
    }

    // ---------- helpers ----------
    void Particles(Vector3 pos, Color color, float size, float speed, float life, float rate)
    {
        Transform t = Empty(root, "MagicParticles", pos);
        t.localRotation = Quaternion.Euler(-90, 0, 0);   // point upwards
        ParticleSystem ps = t.gameObject.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.startSize = size; main.startSpeed = speed; main.startLifetime = life; main.startColor = color;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f; shape.radius = 0.3f;

        Gradient fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.8f, 0.3f), new GradientAlphaKey(0, 1) });
        var colors = ps.colorOverLifetime;
        colors.enabled = true;
        colors.color = fade;

        GameObject flies = GameObject.Find("Fireflies");
        if (flies != null)
            t.GetComponent<ParticleSystemRenderer>().sharedMaterial = flies.GetComponent<ParticleSystemRenderer>().sharedMaterial;
    }

    // a bent tube: used for round window frames and the door arch
    void Arc(Vector3 pos, float radius, float tube, float degrees, Material m)
    {
        const int segments = 32, sides = 8;
        List<Vector3> v = new List<Vector3>();
        List<int> tris = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            float a = degrees * Mathf.Deg2Rad * i / segments;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
            for (int j = 0; j <= sides; j++)
            {
                float b = j * Mathf.PI * 2f / sides;
                v.Add(dir * (radius + tube * Mathf.Cos(b)) + Vector3.forward * tube * Mathf.Sin(b));
            }
        }
        for (int i = 0; i < segments; i++)
            for (int j = 0; j < sides; j++)
            {
                int n = i * (sides + 1) + j, next = n + sides + 1;
                tris.AddRange(new[] { n, next, n + 1, n + 1, next, next + 1 });
            }
        MeshObject("Arc", pos, v, tris, m);
    }

    // spins a 2D outline around the Y axis
    void Lathe(string n, Vector3 pos, float size, Material m, params Vector2[] outline)
    {
        const int segments = 20;
        List<Vector3> v = new List<Vector3>();
        List<int> tris = new List<int>();
        for (int band = 0; band < outline.Length - 1; band++)
        {
            int start = v.Count;
            for (int j = 0; j <= segments; j++)
            {
                float a = j * Mathf.PI * 2f / segments;
                for (int k = 0; k < 2; k++)
                {
                    Vector2 p = outline[band + k];
                    v.Add(new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x) * size);
                }
            }
            for (int j = 0; j < segments; j++)
            {
                int i = start + j * 2;
                tris.AddRange(new[] { i, i + 1, i + 2, i + 2, i + 1, i + 3 });
            }
        }
        MeshObject(n, pos, v, tris, m);
    }

    void MeshObject(string n, Vector3 pos, List<Vector3> v, List<int> tris, Material m)
    {
        Mesh mesh = new Mesh { name = n };
        mesh.SetVertices(v);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        Transform t = Empty(root, n, pos);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    void Quad(List<Vector3> v, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int n = v.Count;
        v.AddRange(new[] { a, b, c, d });
        tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
    }

    Vector2 V(float radius, float height) { return new Vector2(radius, height); }

    Transform Empty(Transform parent, string n, Vector3 pos)
    {
        Transform t = new GameObject(n).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    void Part(string n, PrimitiveType shape, Vector3 pos, Vector3 scale, Material m, Vector3 rotation = default)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = n;
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rotation;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        DestroyImmediate(go.GetComponent<Collider>());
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
        m.SetFloat("_Smoothness", 0.2f);
        if (glow > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Hex(code) * glow);
        }
        return m;
    }
#endif
}