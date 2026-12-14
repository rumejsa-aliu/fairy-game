using System.Collections.Generic;
using UnityEngine;

public class SceneUpgrade : MonoBehaviour
{
#if UNITY_EDITOR
    Transform root;
    Mesh petal;

    [ContextMenu("Upgrade Scene")]
    void Upgrade()
    {
        root = transform.Find("Generated");
        if (root == null) { Debug.LogError("Build Scenery first."); return; }
        if (root.Find("Upgraded") != null) { Debug.Log("Already upgraded."); return; }
        new GameObject("Upgraded").transform.SetParent(root, false);   // marker

        Random.InitState(11);
        petal = PetalMesh();
        Mesh cap = CapMesh();
        Mesh[] leaves = { LeafCluster(), LeafCluster(), LeafCluster(), LeafCluster() };
        Mesh[] rocks = { RockMesh(1), RockMesh(5), RockMesh(9), RockMesh(13) };

        Material white = null, green = null;
        foreach (Transform t in root)
        {
            if (t.name == "MushroomStem") white = t.GetComponent<Renderer>().sharedMaterial;
            if (t.name == "Stem") green = t.GetComponent<Renderer>().sharedMaterial;
        }

        // swap plain shapes for custom meshes
        foreach (MeshFilter f in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (f.name == "Leaves") f.sharedMesh = leaves[Random.Range(0, 4)];
            if (f.name == "Petal") f.sharedMesh = petal;
            if (f.name == "MushroomCap") f.sharedMesh = cap;
            if (f.name == "Rock" || f.name == "SteppingStone")
            {
                f.sharedMesh = rocks[Random.Range(0, 4)];
                f.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                if (f.name == "SteppingStone")
                {
                    Vector3 s = f.transform.localScale;
                    f.transform.localScale = new Vector3(s.x, 0.1f, s.z);
                }
            }
        }

        // extra details
        List<Transform> parts = new List<Transform>();
        foreach (Transform t in root) parts.Add(t);

        foreach (Transform t in parts)
        {
            Vector3 p = t.localPosition;
            if (t.name == "Center")
            {
                for (int i = 0; i < 5; i++)   // inner ring of petals
                {
                    Quaternion turn = Quaternion.Euler(0, 36 + i * 72, 0);
                    Add(petal, p + turn * Vector3.forward * 0.06f, new Vector3(0.07f, 0.05f, 0.11f), turn, white);
                }
                for (int i = 0; i < 2; i++)   // leaves on the stem
                {
                    Quaternion turn = Quaternion.Euler(0, i * 180 + 40, 0);
                    Vector3 low = new Vector3(p.x, p.y * 0.35f, p.z);
                    Add(petal, low + turn * Vector3.forward * 0.1f, new Vector3(0.1f, 0.06f, 0.2f), turn, green);
                }
            }
            if (t.name == "MushroomCap")
            {
                Vector3 s = t.localScale;
                for (int i = 0; i < 6; i++)   // white spots
                {
                    float a = i * Mathf.PI / 3f;
                    Vector3 onCap = i % 2 == 0
                        ? new Vector3(Mathf.Cos(a) * 0.4f, 0.31f, Mathf.Sin(a) * 0.4f)
                        : new Vector3(Mathf.Cos(a) * 0.22f, 0.47f, Mathf.Sin(a) * 0.22f);
                    Transform spot = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
                    DestroyImmediate(spot.GetComponent<Collider>());
                    spot.name = "Spot";
                    spot.SetParent(root, false);
                    spot.localPosition = p + Vector3.Scale(onCap, s);
                    spot.localScale = new Vector3(0.14f, 0.1f, 0.14f) * s.x;
                    spot.GetComponent<Renderer>().sharedMaterial = white;
                }
            }
        }

        MoonSky();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    void Add(Mesh mesh, Vector3 pos, Vector3 scale, Quaternion rotation, Material m)
    {
        GameObject go = new GameObject("Detail");
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = rotation;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    // builds a mesh from a grid of points (used for stones, petals and mushroom caps)
    Mesh Surface(int rows, int cols, System.Func<int, int, Vector3> point, bool doubleSided)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> tris = new List<int>();
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
            {
                Vector3 a = point(i, j), b = point(i + 1, j), c = point(i + 1, j + 1), d = point(i, j + 1);
                Quad(v, tris, a, b, c, d);
                if (doubleSided) Quad(v, tris, d, c, b, a);
            }
        Mesh mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    void Quad(List<Vector3> v, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int n = v.Count;
        v.AddRange(new[] { a, b, c, d });
        tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
    }

    // a sphere pushed in and out with Perlin noise
    Mesh RockMesh(int seed)
    {
        return Surface(6, 9, (i, j) =>
        {
            float lat = -Mathf.PI / 2f + i * Mathf.PI / 6f;
            float a = (j % 9) * Mathf.PI * 2f / 9f;
            Vector3 d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(a), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(a));
            float noise = Mathf.PerlinNoise(d.x * 2.3f + seed, d.y * 2.3f + d.z * 1.7f + seed);
            return d * 0.5f * (0.65f + 0.7f * noise);
        }, false);
    }

    Mesh PetalMesh()
    {
        return Surface(6, 4, (i, j) =>
        {
            float t = i / 6f;                 // base to tip
            float side = j / 2f - 1f;         // -1 to 1
            float halfWidth = 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.4f));
            float curl = t * t * 1.2f + side * side * 0.6f;
            return new Vector3(side * halfWidth, curl, t - 0.5f);
        }, true);
    }

    Mesh CapMesh()
    {
        Vector2[] outline = { new Vector2(0, -0.1f), new Vector2(0.5f, -0.25f), new Vector2(0.54f, -0.08f),
                              new Vector2(0.4f, 0.3f), new Vector2(0.22f, 0.47f), new Vector2(0, 0.52f) };
        return Surface(outline.Length - 1, 16, (i, j) =>
        {
            float a = j * Mathf.PI * 2f / 16f;
            return new Vector3(Mathf.Cos(a) * outline[i].x, outline[i].y, Mathf.Sin(a) * outline[i].x);
        }, false);
    }

    // one clump made of many small leaves
    Mesh LeafCluster()
    {
        List<Vector3> v = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<int> tris = new List<int>();
        for (int i = 0; i < 110; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            Vector3 p = dir * Random.Range(0.3f, 0.55f);
            Vector3 along = Vector3.Cross(dir, Random.onUnitSphere).normalized;
            Vector3 across = Vector3.Cross(dir, along);

            int n = v.Count;
            v.AddRange(new[] { p - along * 0.16f, p + across * 0.09f, p + along * 0.16f + dir * 0.07f, p - across * 0.09f });
            normals.AddRange(new[] { dir, dir, dir, dir });   // soft lighting
            tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n + 2, n + 1, n, n + 3, n + 2, n });
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetNormals(normals);
        mesh.SetTriangles(tris, 0);
        return mesh;
    }

    // procedural sky with stars and a moon
    void MoonSky()
    {
        Vector3 moon = new Vector3(-0.35f, 0.6f, 1f).normalized;
        Texture2D tex = new Texture2D(2048, 1024);
        for (int y = 0; y < 1024; y++)
            for (int x = 0; x < 2048; x++)
            {
                // which direction in the sky this pixel shows
                float lon = (0.5f - x / 2048f) * Mathf.PI * 2f;
                float lat = (y / 1024f - 0.5f) * Mathf.PI;
                Vector3 dir = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));

                float h = Mathf.Clamp01(dir.y);
                Color c = Color.Lerp(Hex("D996C8"), Hex("4F458F"), h * 2.5f);
                c = Color.Lerp(c, Hex("151438"), (h - 0.35f) * 1.6f);
                if (h > 0.15f && Random.value < 0.0006f) c = Color.white;

                float angle = Vector3.Angle(dir, moon);
                c = Color.Lerp(c, Hex("C9D2FF"), Mathf.Clamp01(1f - angle / 14f) * 0.5f);   // halo
                if (angle < 4.5f)
                {
                    float crater = Mathf.PerlinNoise(dir.x * 35f + 50f, dir.y * 35f + 50f);
                    c = Color.Lerp(Hex("C8C6D8"), Hex("FFF8E1"), crater * 1.6f - 0.3f);
                }
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        UnityEditor.AssetDatabase.CreateAsset(tex, "Assets/Materials/MoonSkyTexture.asset");
        if (RenderSettings.skybox != null)
        {
            RenderSettings.skybox.mainTexture = tex;
            UnityEditor.EditorUtility.SetDirty(RenderSettings.skybox);
        }
        RenderSettings.fogColor = Hex("8F7BBB");
    }

    Color Hex(string code)
    {
        ColorUtility.TryParseHtmlString("#" + code, out Color c);
        return c;
    }
#endif
}