using System.Collections.Generic;
using UnityEngine;

public class CottageDetails : MonoBehaviour
{
#if UNITY_EDITOR
    Transform details;

    [ContextMenu("Add Details")]
    void AddDetails()
    {
        if (transform.Find("Details") != null) { Debug.Log("Already added. Run Build Cottage first."); return; }
        CottageBuilder.CottageType type = GetComponent<CottageBuilder>().type;

        details = Empty(transform, "Details", Vector3.zero).transform;
        ReplaceSimpleShapes();
        Outside(type);
    }

    // swap the plain shapes for nicer models
    void ReplaceSimpleShapes()
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform child in transform) children.Add(child);

        foreach (Transform old in children)
        {
            Vector3 p = old.localPosition;
            Renderer r = old.GetComponent<Renderer>();
            Material m = r != null ? r.sharedMaterial : null;

            switch (old.name)
            {
                case "Flower": Flower(old.name, p + Vector3.down * 0.25f, 0.3f, m); break;
                case "GardenFlower": Flower(old.name, p + Vector3.down * 0.2f, 0.4f, m); break;
                case "Moonflower": Flower(old.name, p + Vector3.down * 0.15f, 0.25f, m); break;
                case "Pot": Pot(p + Vector3.down * 0.15f, 0.4f); break;
                case "BigPot": Pot(p + Vector3.down * 0.35f, 0.95f); break;
                case "Bottle": Bottle(p + Vector3.down * 0.2f, m); break;
                case "Mushroom": Mushroom(new Vector3(p.x, p.y - 0.15f, p.z), m); break;
                case "Cauldron": Cauldron(new Vector3(p.x, 0, p.z)); break;
                case "CauldronRim": break;
                case "Crystal": Shards(p, m); continue;   // keep the original crystal
                default: continue;                        // keep everything else
            }
            UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);
        }
    }

    void Outside(CottageBuilder.CottageType type)
    {
        string trim = type == CottageBuilder.CottageType.Gardener ? "White"
                    : type == CottageBuilder.CottageType.Explorer ? "Path" : "Brown";

        // corner beams and top beam
        foreach (float x in new[] { -3.45f, 3.45f })
            foreach (float z in new[] { -2.95f, 2.95f })
                Box(x, 1.5f, z, 0.25f, 3.1f, 0.25f, trim);
        Box(0, 3f, -3.02f, 7.2f, 0.2f, 0.2f, trim);

        // door frame, open door and door knob
        Box(-0.85f, 1.15f, -3.02f, 0.15f, 2.3f, 0.15f, trim);
        Box(0.85f, 1.15f, -3.02f, 0.15f, 2.3f, 0.15f, trim);
        Box(0, 2.35f, -3.02f, 1.85f, 0.15f, 0.15f, trim);
        Part(details, PrimitiveType.Cube, "Door", new Vector3(-0.99f, 1.1f, -3.73f), new Vector3(1.5f, 2.2f, 0.1f), Mat("Brown"), Quaternion.Euler(0, 105, 0));
        Ball(-1.1f, 1.1f, -4.3f, 0.12f, "Glow");

        // window frames with cross bars
        foreach (float x in new[] { -2.2f, 2.2f })
        {
            Box(x, 2.2f, -3.08f, 1.1f, 0.1f, 0.12f, trim);
            Box(x, 1.2f, -3.08f, 1.2f, 0.12f, 0.25f, trim);
            Box(x - 0.5f, 1.7f, -3.08f, 0.1f, 1f, 0.12f, trim);
            Box(x + 0.5f, 1.7f, -3.08f, 0.1f, 1f, 0.12f, trim);
            Box(x, 1.7f, -3.1f, 0.9f, 0.05f, 0.05f, trim);
            Box(x, 1.7f, -3.1f, 0.05f, 0.9f, 0.05f, trim);
        }

        // chimney, door step and hanging lantern
        Box(2.2f, 4.4f, 1f, 0.6f, 1.6f, 0.6f, "Brown");
        Box(2.2f, 5.25f, 1f, 0.8f, 0.15f, 0.8f, "Charcoal");
        Box(0, 0.07f, -3.4f, 1.9f, 0.14f, 0.7f, "Path");
        Box(1.15f, 2.2f, -3.12f, 0.3f, 0.06f, 0.3f, "Charcoal");
        Ball(1.15f, 2.02f, -3.12f, 0.28f, "Glow");

        // stones along the bottom of the front wall
        for (float x = -3.2f; x <= 3.3f; x += 0.4f)
        {
            if (Mathf.Abs(x) < 1.1f) continue;   // leave the doorway free
            Ball(x, 0.12f, -3.05f, Random.Range(0.3f, 0.48f), "Charcoal");
        }

        // ivy climbing the right corner of the gardener's house
        if (type == CottageBuilder.CottageType.Gardener)
            for (int i = 0; i < 40; i++)
                Ball(Random.Range(2.9f, 3.5f), Random.Range(0.1f, 3f), -3.05f, Random.Range(0.12f, 0.28f), "Leaves");
    }

    // ---------- models ----------
    void Flower(string n, Vector3 basePos, float height, Material petal)
    {
        Transform flower = Empty(details, n, basePos).transform;
        Part(flower, PrimitiveType.Cylinder, "Stem", new Vector3(0, height / 2, 0), new Vector3(0.04f, height / 2, 0.04f), Mat("Leaves"), Quaternion.identity);

        Transform head = Empty(flower, "Head", new Vector3(0, height, 0)).transform;
        head.localRotation = Quaternion.Euler(-35, 0, 0);   // tilt towards the viewer
        for (int i = 0; i < 6; i++)
        {
            Vector3 dir = Quaternion.Euler(0, i * 60, 0) * Vector3.forward;
            Part(head, PrimitiveType.Sphere, "Petal", dir * 0.11f, new Vector3(0.11f, 0.05f, 0.18f), petal, Quaternion.LookRotation(dir));
        }
        Part(head, PrimitiveType.Sphere, "Center", new Vector3(0, 0.02f, 0), Vector3.one * 0.11f, Mat(petal.name == "Glow" ? "Brown" : "Glow"), Quaternion.identity);
    }

    void Bottle(Vector3 pos, Material m)
    {
        // each point is (radius, height) of the bottle's outline
        Lathe("Bottle", pos, 0.45f, m, V(0, 0), V(0.28f, 0), V(0.3f, 0.08f), V(0.3f, 0.5f), V(0.22f, 0.62f), V(0.1f, 0.7f), V(0.1f, 0.9f), V(0.14f, 0.92f), V(0.14f, 0.96f), V(0, 0.96f));
        Part(details, PrimitiveType.Cylinder, "Cork", pos + Vector3.up * 0.45f, new Vector3(0.07f, 0.035f, 0.07f), Mat("Path"), Quaternion.identity);
    }

    void Pot(Vector3 pos, float size)
    {
        Lathe("Pot", pos, size, Mat("Brown"), V(0, 0), V(0.3f, 0), V(0.45f, 0.6f), V(0.52f, 0.62f), V(0.52f, 0.75f), V(0.42f, 0.75f), V(0, 0.7f));
    }

    void Mushroom(Vector3 pos, Material m)
    {
        Part(details, PrimitiveType.Cylinder, "Stem", pos + Vector3.up * 0.07f, new Vector3(0.11f, 0.07f, 0.11f), Mat("White"), Quaternion.identity);
        Lathe("Mushroom", pos + Vector3.up * 0.12f, 0.4f, m, V(0, 0), V(0.5f, 0.02f), V(0.45f, 0.2f), V(0.28f, 0.36f), V(0, 0.42f));
    }

    void Cauldron(Vector3 pos)
    {
        Lathe("Cauldron", pos, 1.1f, Mat("Charcoal"), V(0, 0.05f), V(0.35f, 0.05f), V(0.6f, 0.25f), V(0.66f, 0.55f), V(0.52f, 0.85f), V(0.62f, 0.92f), V(0.62f, 1f), V(0.51f, 1f), V(0.49f, 0.85f));
        Ball(pos.x - 0.2f, 1.06f, pos.z, 0.18f, "Teal");
        Ball(pos.x + 0.15f, 1.05f, pos.z - 0.15f, 0.12f, "Teal");
        Ball(pos.x + 0.1f, 1.3f, pos.z + 0.1f, 0.09f, "Glow");
    }

    void Shards(Vector3 p, Material m)
    {
        Part(details, PrimitiveType.Cube, "Shard", p + new Vector3(-0.17f, -0.07f, 0), new Vector3(0.12f, 0.28f, 0.12f), m, Quaternion.Euler(0, 45, 25));
        Part(details, PrimitiveType.Cube, "Shard", p + new Vector3(0.17f, -0.09f, 0), new Vector3(0.1f, 0.22f, 0.1f), m, Quaternion.Euler(0, 45, -30));
    }

    // procedural mesh: spin a 2D outline around the Y axis (surface of revolution)
    void Lathe(string n, Vector3 pos, float size, Material m, params Vector2[] profile)
    {
        const int segments = 20;
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        for (int band = 0; band < profile.Length - 1; band++)
        {
            int start = vertices.Count;
            for (int j = 0; j <= segments; j++)
            {
                float angle = j * Mathf.PI * 2f / segments;
                for (int k = 0; k < 2; k++)
                {
                    Vector2 point = profile[band + k];
                    vertices.Add(new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x) * size);
                    uvs.Add(new Vector2((float)j / segments, point.y));
                }
            }
            for (int j = 0; j < segments; j++)
            {
                int i = start + j * 2;
                triangles.AddRange(new[] { i, i + 1, i + 2, i + 2, i + 1, i + 3 });
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = n;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();

        GameObject go = Empty(details, n, pos);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
    }

    // ---------- small helpers ----------
    Vector2 V(float radius, float height) { return new Vector2(radius, height); }

    void Box(float x, float y, float z, float sx, float sy, float sz, string mat)
    {
        Part(details, PrimitiveType.Cube, "Trim", new Vector3(x, y, z), new Vector3(sx, sy, sz), Mat(mat), Quaternion.identity);
    }

    void Ball(float x, float y, float z, float size, string mat)
    {
        Part(details, PrimitiveType.Sphere, "Decor", new Vector3(x, y, z), Vector3.one * size, Mat(mat), Quaternion.identity);
    }

    GameObject Empty(Transform parent, string n, Vector3 pos)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Add Details");
        return go;
    }

    void Part(Transform parent, PrimitiveType shape, string n, Vector3 pos, Vector3 scale, Material m, Quaternion rotation)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = n;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        DestroyImmediate(go.GetComponent<Collider>());   // decoration needs no collision
        UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Add Details");
    }

    Material Mat(string n)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + n + ".mat");
    }
#endif
}