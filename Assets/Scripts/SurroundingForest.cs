using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]   // builds in the editor and in the game, without saving the forest in the scene
public class SurroundingForest : MonoBehaviour
{
    public float spacing = 4.5f;   // smaller = denser forest
    const float CellSize = 40f;

    // areas without decoration trees: x, z, width, depth
    static readonly Rect village = new Rect(-21, -32, 42, 53);
    static readonly Rect explore = new Rect(19, -27, 53, 59);
    static readonly Rect world = new Rect(-75, -80, 200, 165);

    // outline of the place where the player is allowed to be (x, z)
    static readonly Vector2[] border =
    {
        new Vector2(-19, -19), new Vector2(19, -19), new Vector2(19, -24), new Vector2(70, -24),
        new Vector2(70, 30), new Vector2(19, 30), new Vector2(19, 19), new Vector2(-19, 19)
    };

    class Chunk
    {
        public List<Vector3> vertices = new List<Vector3>();
        public List<Vector3> normals = new List<Vector3>();
        public List<int>[] triangles = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
    }

    List<Object> created = new List<Object>();
    System.Random random;

    void OnEnable() { Build(); }

    void OnDestroy()
    {
        foreach (Object o in created)
            if (o is Mesh || o is Material) Remove(o);
    }

    void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--) Remove(transform.GetChild(i).gameObject);
        BuildWalls();

        // bark, dark leaves, middle leaves, light leaves
        Material[] materials = { NewMaterial("4A3326"), NewMaterial("234D3A"), NewMaterial("37704C"), NewMaterial("5C9158") };
        random = new System.Random(8);   // same forest every time
        var chunks = new Dictionary<Vector2Int, Chunk>();

        for (float x = world.xMin; x < world.xMax; x += spacing)
            for (float z = world.yMin; z < world.yMax; z += spacing)
            {
                Vector3 p = new Vector3(x + Range(-1.6f, 1.6f), 0, z + Range(-1.6f, 1.6f));
                Vector2 flat = new Vector2(p.x, p.z);
                if (village.Contains(flat) || explore.Contains(flat)) continue;

                // trees are grouped into squares, so Unity can skip the ones off screen (frustum culling)
                Vector2Int cell = new Vector2Int(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));
                if (!chunks.ContainsKey(cell)) chunks[cell] = new Chunk();

                // level of detail: only trees close to the player get many small leaves
                bool near = Distance(flat, village) < 14f || Distance(flat, explore) < 14f;
                if (random.Next(3) == 0) Pine(chunks[cell], p, near);
                else BroadTree(chunks[cell], p, near);
            }

        foreach (Chunk chunk in chunks.Values)
        {
            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(chunk.vertices);
            mesh.SetNormals(chunk.normals);
            mesh.subMeshCount = 4;
            for (int i = 0; i < 4; i++) mesh.SetTriangles(chunk.triangles[i], i);
            Show(mesh, materials);
        }

        // one big floor under everything, so there is no edge of the world
        Mesh floor = new Mesh();
        float x0 = world.xMin - 100, x1 = world.xMax + 100, z0 = world.yMin - 100, z1 = world.yMax + 100;
        floor.vertices = new[] { new Vector3(x0, -0.06f, z0), new Vector3(x0, -0.06f, z1), new Vector3(x1, -0.06f, z1), new Vector3(x1, -0.06f, z0) };
        floor.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        floor.RecalculateNormals();
        Show(floor, new[] { NewMaterial("4F6B35") });
    }

    void BroadTree(Chunk c, Vector3 p, bool near)
    {
        float h = Range(5f, 9f);
        Vector3 top = p + Vector3.up * h * 0.6f;
        Branch(c, p, top, 0.5f, 0.25f);

        int clumps = near ? 7 : 5;
        for (int i = 0; i < clumps; i++)
        {
            float angle = i * 2.4f;   // spreads the branches around the trunk
            float out_ = i == 0 ? 0f : Range(1f, 2.2f);
            Vector3 centre = top + new Vector3(Mathf.Cos(angle) * out_, Range(0f, h * 0.35f), Mathf.Sin(angle) * out_);
            if (near && i > 0) Branch(c, p + Vector3.up * h * Range(0.35f, 0.55f), centre, 0.16f, 0.05f);

            int shade = centre.y > top.y + h * 0.22f ? 3 : centre.y > top.y + h * 0.08f ? 2 : 1;
            Clump(c, centre, Range(1.2f, 1.7f), near ? 40 : 12, near ? 0.38f : 0.8f, shade);
        }
    }

    void Pine(Chunk c, Vector3 p, bool near)
    {
        float h = Range(6f, 11f);
        Branch(c, p, p + Vector3.up * h, 0.4f, 0.05f);

        int tiers = near ? 7 : 4;
        for (int t = 0; t < tiers; t++)
        {
            float up = (float)t / tiers;
            float radius = Mathf.Lerp(2.3f, 0.4f, up);
            float y = h * (0.25f + 0.72f * up);
            int around = near ? 5 : 3;
            for (int i = 0; i < around; i++)
            {
                float angle = i * Mathf.PI * 2f / around + t * 1.3f;
                Vector3 centre = p + new Vector3(Mathf.Cos(angle) * radius * 0.6f, y, Mathf.Sin(angle) * radius * 0.6f);
                Clump(c, centre, radius * 0.6f, near ? 10 : 5, near ? 0.36f : 0.75f, t > tiers / 2 ? 2 : 1);
            }
        }
    }

    // a bunch of separate leaves around one point
    void Clump(Chunk c, Vector3 centre, float radius, int count, float size, int part)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = RandomDirection();
            Vector3 p = centre + dir * radius * Range(0.5f, 1f);
            Vector3 along = Vector3.Cross(dir, RandomDirection()).normalized;
            Vector3 across = Vector3.Cross(dir, along).normalized * size * 0.55f;
            along *= size;
            Vector3 normal = (dir + Vector3.up * 0.4f).normalized;   // soft lighting

            int n = c.vertices.Count;
            c.vertices.Add(p - along); c.vertices.Add(p + across); c.vertices.Add(p + along); c.vertices.Add(p - across);
            for (int k = 0; k < 4; k++) c.normals.Add(normal);

            // both directions, so a leaf is visible from both sides
            c.triangles[part].AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n + 2, n + 1, n, n + 3, n + 2, n });
        }
    }

    // a tapered tube from point a to point b (trunks and branches)
    void Branch(Chunk c, Vector3 a, Vector3 b, float r0, float r1)
    {
        const int sides = 6;
        Vector3 d = (b - a).normalized;
        Vector3 u = Vector3.Cross(d, Vector3.forward).normalized;
        Vector3 w = Vector3.Cross(u, d);

        int start = c.vertices.Count;
        for (int i = 0; i <= sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            Vector3 radial = u * Mathf.Cos(angle) + w * Mathf.Sin(angle);
            c.vertices.Add(a + radial * r0); c.normals.Add(radial);
            c.vertices.Add(b + radial * r1); c.normals.Add(radial);
        }
        for (int i = 0; i < sides; i++)
        {
            int n = start + i * 2;
            c.triangles[0].AddRange(new[] { n, n + 1, n + 2, n + 2, n + 1, n + 3 });
        }
    }

    // invisible walls: only colliders, nothing is drawn
    void BuildWalls()
    {
        Transform walls = NewObject("InvisibleWalls");
        for (int i = 0; i < border.Length; i++)
        {
            Vector2 from = border[i], to = border[(i + 1) % border.Length];
            Vector3 a = new Vector3(from.x, 0, from.y), b = new Vector3(to.x, 0, to.y);

            GameObject wall = new GameObject("Wall");
            wall.hideFlags = HideFlags.DontSave;
            wall.layer = 2;   // "Ignore Raycast"
            wall.transform.SetParent(walls, false);
            wall.transform.localPosition = (a + b) / 2f;
            wall.transform.localRotation = Quaternion.LookRotation(b - a);
            wall.AddComponent<BoxCollider>().size = new Vector3(1f, 30f, Vector3.Distance(a, b) + 1f);
        }
    }

    // ---------- helpers ----------
    float Range(float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }

    Vector3 RandomDirection()
    {
        return new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)).normalized;
    }

    float Distance(Vector2 p, Rect r)
    {
        float x = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
        float z = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
        return new Vector2(x, z).magnitude;
    }

    Transform NewObject(string n)
    {
        GameObject go = new GameObject(n);
        go.hideFlags = HideFlags.DontSave;
        go.transform.SetParent(transform, false);
        return go.transform;
    }

    void Show(Mesh mesh, Material[] materials)
    {
        mesh.hideFlags = HideFlags.DontSave;
        created.Add(mesh);
        GameObject go = NewObject("Chunk").gameObject;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // faster
    }

    Material NewMaterial(string code)
    {
        ColorUtility.TryParseHtmlString("#" + code, out Color color);
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = color;
        m.SetFloat("_Smoothness", 0.05f);
        m.hideFlags = HideFlags.DontSave;
        created.Add(m);
        return m;
    }

    void Remove(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}