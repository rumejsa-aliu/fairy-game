using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]   // also builds the roof in the editor, not only in Play
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RoofMesh : MonoBehaviour
{
    public float width = 4.8f;
    public float height = 2.2f;
    public float depth = 4.6f;

    List<Vector3> vertices = new List<Vector3>();
    List<Vector2> uvs = new List<Vector2>();
    List<int> triangles = new List<int>();

    void OnEnable() { Build(); }

    void Build()
    {
        vertices.Clear(); uvs.Clear(); triangles.Clear();
        float w = width / 2f, d = depth / 2f;

        // the 6 corners of a triangular prism
        Vector3 a = new Vector3(-w, 0, -d), b = new Vector3(w, 0, -d), c = new Vector3(0, height, -d);
        Vector3 e = new Vector3(-w, 0, d), f = new Vector3(w, 0, d), g = new Vector3(0, height, d);

        // corners go clockwise (seen from outside) so the face is visible
        AddTriangle(a, c, b);     // front
        AddTriangle(f, g, e);     // back
        AddQuad(e, g, c, a);      // left slope
        AddQuad(b, c, g, f);      // right slope
        AddQuad(e, a, b, f);      // bottom

        Mesh mesh = new Mesh();
        mesh.name = "Roof";
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();   // vertices are not shared, so edges stay sharp
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void AddTriangle(Vector3 p0, Vector3 p1, Vector3 p2)
    {
        int i = vertices.Count;
        vertices.AddRange(new[] { p0, p1, p2 });
        uvs.AddRange(new[] { new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(1, 0) });
        triangles.AddRange(new[] { i, i + 1, i + 2 });
    }

    void AddQuad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        int i = vertices.Count;
        vertices.AddRange(new[] { p0, p1, p2, p3 });
        uvs.AddRange(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
        triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }
}