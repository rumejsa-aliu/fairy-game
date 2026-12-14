using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Builds a fairy pond: glowing water disc, stone rim, lily pads with glowing flowers, and a soft light.
// Use: add to an empty GameObject, then right-click the component header -> "Build Pond".
public class PondBuilder : MonoBehaviour
{
    public float radius = 3f;
    public int stoneCount = 28;
    public int lilyCount = 7;
    public int seed = 7;

    Material LoadMat(string matName)
    {
#if UNITY_EDITOR
        Material m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + matName + ".mat");
        if (m == null) Debug.LogWarning("Missing material: " + matName);
        return m;
#else
        return null;
#endif
    }

    GameObject Make(PrimitiveType type, string objName, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = objName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // Flat round mesh. UVs go from 0 to 1 across the disc so the shader can find the center.
    Mesh MakeDisc(float r, int segments)
    {
        Vector3[] verts = new Vector3[segments + 1];
        Vector2[] uvs = new Vector2[segments + 1];
        Vector3[] normals = new Vector3[segments + 1];
        verts[0] = Vector3.zero;
        uvs[0] = new Vector2(0.5f, 0.5f);
        normals[0] = Vector3.up;
        for (int i = 0; i < segments; i++)
        {
            float a = (float)i / segments * Mathf.PI * 2f;
            float x = Mathf.Cos(a);
            float z = Mathf.Sin(a);
            verts[i + 1] = new Vector3(x * r, 0f, z * r);
            uvs[i + 1] = new Vector2(0.5f + 0.5f * x, 0.5f + 0.5f * z);
            normals[i + 1] = Vector3.up;
        }

        int[] tris = new int[segments * 3];
        for (int i = 0; i < segments; i++)
        {
            int next = (i + 1) % segments;
            tris[i * 3] = 0;
            tris[i * 3 + 1] = next + 1;
            tris[i * 3 + 2] = i + 1;
        }

        Mesh mesh = new Mesh();
        mesh.name = "PondDisc";
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.normals = normals;
        mesh.triangles = tris;
        return mesh;
    }

    [ContextMenu("Build Pond")]
    public void Build()
    {
        // Remove an old pond so we can rebuild safely
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        Random.InitState(seed);

        Material water = LoadMat("Water");
        Material stoneMat = LoadMat("Path");
        Material leafMat = LoadMat("Leaves");
        Material pinkMat = LoadMat("Pink");
        Material glowMat = LoadMat("Glow");

        // 1. Water surface
        GameObject w = new GameObject("Water");
        w.transform.SetParent(transform, false);
        w.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        w.AddComponent<MeshFilter>().sharedMesh = MakeDisc(radius, 48);
        MeshRenderer mr = w.AddComponent<MeshRenderer>();
        mr.sharedMaterial = water;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // 2. Stone rim
        GameObject rim = new GameObject("StoneRim");
        rim.transform.SetParent(transform, false);
        for (int i = 0; i < stoneCount; i++)
        {
            float a = (float)i / stoneCount * Mathf.PI * 2f + Random.Range(-0.05f, 0.05f);
            float r = radius * Random.Range(0.97f, 1.08f);
            Vector3 pos = new Vector3(Mathf.Cos(a) * r, 0.1f, Mathf.Sin(a) * r);
            float s = Random.Range(0.45f, 0.75f);
            GameObject st = Make(PrimitiveType.Sphere, "Stone", rim.transform, pos, new Vector3(s, s * 0.55f, s), stoneMat);
            st.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        // 3. Lily pads with glowing flowers
        GameObject lilies = new GameObject("LilyPads");
        lilies.transform.SetParent(transform, false);
        for (int i = 0; i < lilyCount; i++)
        {
            Vector2 p = Random.insideUnitCircle * radius * 0.7f;
            float s = Random.Range(0.4f, 0.7f);
            Vector3 padPos = new Vector3(p.x, 0.09f, p.y);
            Make(PrimitiveType.Cylinder, "LilyPad", lilies.transform, padPos, new Vector3(s, 0.015f, s), leafMat);

            if (i % 2 == 0)
            {
                Make(PrimitiveType.Sphere, "LilyFlower", lilies.transform, padPos + new Vector3(0f, 0.08f, 0f), new Vector3(0.22f, 0.14f, 0.22f), pinkMat);
                Make(PrimitiveType.Sphere, "LilyGlow", lilies.transform, padPos + new Vector3(0f, 0.16f, 0f), new Vector3(0.09f, 0.09f, 0.09f), glowMat);
            }
        }

        // 4. Soft teal light above the water
        GameObject lightObj = new GameObject("PondLight");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(0.5f, 0.9f, 1f);
        l.intensity = 1.5f;
        l.range = 6f;
        l.shadows = LightShadows.None;

        Debug.Log("Pond built!");
    }
}