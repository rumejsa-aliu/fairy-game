using System.Collections.Generic;
using System.IO;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Starlight Cottage - the Fourth Fairy's home: a giant glass JAR OF STARS.
/// (small everyday thing -> fairy house, like the other cottages)
///
/// Right-click the component > "Build Starlight Cottage".
/// Needs in the project:
///   Assets/Scripts/CottageDoor.cs, MagicFloat (yours)
///   Assets/Shaders/StarlightLambertBlinnPhong.shader      (custom shader)
///   Assets/Models/StarLantern.fbx  + Assets/Textures/StarLantern/*.png   (optional: Blender prop + PBR maps)
/// Uses URP. Add a Global Volume with Bloom for the glow.
/// </summary>
public class StarlightCottageBuilder : MonoBehaviour
{
#if UNITY_EDITOR
    [Header("Magic dials")]
    public int seed = 2024;
    public bool sparkleParticles = true;
    public bool addProbes = true;

    // ---- dimensions (local space, front of the house faces -Z) ----
    const float JarR = 3.2f;       // glass radius
    const float DoorTop = 2.5f;    // top of doorway cut-out
    const float F = 0.12f;         // floor top height
    const int JarSeg = 32;         // glass segments (2 front ones are the doorway)

    Transform root;
    System.Random rng;
    Dictionary<string, Mesh> meshCache;

    Material wall, roof, roofEdge, wood, darkWood, floor, blue, gold, pearl, lilac, glow, leaf, pink, teal;
    Material midnight, silver, aurora, starWhite, glass, cork;

    [ContextMenu("Build Starlight Cottage")]
    public void Build()
    {
        Transform old = transform.Find("CottageVisuals");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        rng = new System.Random(seed);
        meshCache = new Dictionary<string, Mesh>();

        root = new GameObject("CottageVisuals").transform;
        root.SetParent(transform, false);

        // Standard URP Lit materials
        wall = Mat("Starlight_Wall", "E4D9F7");
        roof = Mat("Starlight_Roof", "2A2A5C");
        roofEdge = Mat("Starlight_RoofEdge", "8F7BD0");
        wood = Mat("Starlight_Wood", "8A6674");
        darkWood = Mat("Starlight_DarkWood", "4A3A5E");
        floor = Mat("Starlight_Floor", "C9B1D6");
        blue = Mat("Starlight_Blue", "56679F");
        pearl = Mat("Starlight_Pearl", "FFF3EA", 0.45f);
        lilac = Mat("Starlight_Lilac", "D3B4FF", 0.9f);
        glow = Mat("Starlight_Glow", "A8F0FF", 1.6f);
        leaf = Mat("Starlight_Leaf", "7FA68B");
        pink = Mat("Starlight_Pink", "FFB8D8", 0.8f);
        teal = Mat("Starlight_Teal", "7FE3D8", 0.9f);
        midnight = Mat("Starlight_Midnight", "1B1B44");
        aurora = Mat("Starlight_Aurora", "8FFFD8", 1.2f);
        starWhite = Mat("Starlight_StarWhite", "FFFFFF", 1.8f);
        cork = Mat("Starlight_Cork", "C9A06B");

        // Custom Lambert + Blinn-Phong shader materials
        gold = PhongMat("Starlight_Gold", "FFD98A", 1.1f, 72f, 1.0f);
        silver = PhongMat("Starlight_Silver", "E8ECFF", 0.5f, 96f, 1.0f);
        glass = PhongMat("Starlight_JarGlass", "CDB8FF", 0f, 140f, 1.8f, 0.16f, 1.25f);

        BuildBase();
        BuildJar();
        BuildLid();
        BuildDoor();
        BuildJarLights();
        BuildInterior();
        BuildExteriorMagic();
        BuildGarden();
        BuildAtmosphere();
        if (addProbes) BuildProbes();
        BuildSolids();
        StripNonSolidColliders();

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Starlight Cottage");
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("Starlight Cottage: a jar full of stars is ready. (Window > Rendering > Lighting > Generate Lighting to bake the probes.)");
    }

    // ------------------------------------------------------------------
    //  BASE (the jar sits on a wooden coaster)
    // ------------------------------------------------------------------
    void BuildBase()
    {
        Cylinder("MoonstoneCoaster", 0, 0.05f, 0, 8.2f, 0.05f, 8.2f, darkWood);
        Cylinder("CoasterGoldInlay", 0, 0.1f, 0, 7.8f, 0.012f, 7.8f, gold);
        Cylinder("CoasterPearlRing", 0, 0.105f, 0, 7.3f, 0.012f, 7.3f, pearl);

        // Walkable floor of the jar (the only floor collider)
        GameObject slab = Cylinder("Solid_Floor", 0, F * 0.5f, 0, 6.2f, F * 0.5f, 6.2f, floor);
        DestroyImmediate(slab.GetComponent<Collider>());
        slab.AddComponent<MeshCollider>().sharedMesh = slab.GetComponent<MeshFilter>().sharedMesh;

        // Gentle ramp so the character glides over the doorstep
        GameObject ramp = new GameObject("Solid_Ramp");
        ramp.transform.SetParent(root, false);
        ramp.transform.localPosition = new Vector3(0f, 0.035f, -3.65f);
        ramp.transform.localRotation = Quaternion.Euler(-6.2f, 0f, 0f);
        ramp.AddComponent<BoxCollider>().size = new Vector3(1.8f, 0.05f, 1.2f);

        // Moon-rune ring on the coaster
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            Star("CoasterRune", new Vector3(Mathf.Cos(a) * 3.7f, 0.12f, Mathf.Sin(a) * 3.7f), 0.15f, 0.03f,
                i % 2 == 0 ? gold : glow, Quaternion.Euler(90f, a * Mathf.Rad2Deg, 0f), 4, 0.3f);
        }

        // Stepping stones: moonstones and star stones
        for (int i = 0; i < 6; i++)
        {
            float x = Mathf.Sin(i * 0.42f) * 0.65f;
            float z = -4.5f - i * 0.72f;

            if (i % 2 == 0)
            {
                GameObject stone = Cylinder("MoonstonePath", x, 0.04f, z, 0.85f, 0.06f, 0.65f, pearl);
                stone.transform.localRotation = Quaternion.Euler(0, i * 13f, 0);
            }
            else
            {
                Star("PathStar", new Vector3(x, 0.05f, z), 0.5f, 0.08f, lilac, Quaternion.Euler(90f, i * 17f, 0f), 5, 0.5f);
            }
        }
    }

    // ------------------------------------------------------------------
    //  THE JAR (procedural lathe mesh with a doorway gap)
    // ------------------------------------------------------------------
    void BuildJar()
    {
        MeshObject("JarGlass", JarMesh(), Vector3.zero, Quaternion.identity, Vector3.one, glass);

        // Gold bands and ribs
        Torus("JarBandMid", new Vector3(0, 2.7f, 0), JarR + 0.03f, 0.045f, gold, 64, Quaternion.identity);
        Torus("JarBandHigh", new Vector3(0, 4.05f, 0), JarR - 0.04f, 0.04f, gold, 64, Quaternion.identity);
        Torus("JarRim", new Vector3(0, 5.5f, 0), 2.5f, 0.12f, glass, 48, Quaternion.identity);

        for (int k = 1; k < 12; k++)
        {
            float a = -Mathf.PI * 0.5f + k * Mathf.PI * 2f / 12f;
            Box("JarRib", Mathf.Cos(a) * (JarR + 0.03f), 2.3f, Mathf.Sin(a) * (JarR + 0.03f),
                0.07f, 4.1f, 0.07f, gold).transform.localRotation = Quaternion.Euler(0, 90f - a * Mathf.Rad2Deg, 0);
        }

        // Glass shine streaks
        for (int i = 0; i < 3; i++)
        {
            float a = Mathf.Deg2Rad * (-35f + i * 28f);
            Box("GlassShineStreak", Mathf.Cos(a) * (JarR + 0.02f), 2.9f + i * 0.2f, Mathf.Sin(a) * (JarR + 0.02f),
                0.09f, 1.6f - i * 0.35f, 0.02f, pearl).transform.localRotation = Quaternion.Euler(0, 90f - a * Mathf.Rad2Deg, 0);
        }
    }

    Mesh JarMesh()
    {
        Vector2[] prof =
        {
            new Vector2(3.12f, 0.10f), new Vector2(3.20f, 0.30f), new Vector2(3.20f, DoorTop), new Vector2(3.20f, 3.90f),
            new Vector2(3.14f, 4.20f), new Vector2(2.98f, 4.50f), new Vector2(2.72f, 4.75f), new Vector2(2.54f, 4.95f),
            new Vector2(2.49f, 5.20f), new Vector2(2.50f, 5.50f)
        };

        float step = Mathf.PI * 2f / JarSeg;
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> t = new List<int>();

        for (int i = 0; i < prof.Length; i++)
        {
            for (int j = 0; j <= JarSeg; j++)
            {
                float a = -Mathf.PI * 0.5f + j * step; // j = 0 starts at the front (-Z)
                v.Add(new Vector3(Mathf.Cos(a) * prof[i].x, prof[i].y, Mathf.Sin(a) * prof[i].x));
                uv.Add(new Vector2(j / (float)JarSeg, i / (float)(prof.Length - 1)));
            }
        }

        int stride = JarSeg + 1;
        for (int i = 0; i < prof.Length - 1; i++)
        {
            bool lowRow = prof[i + 1].y <= DoorTop + 0.001f;
            for (int j = 0; j < JarSeg; j++)
            {
                bool doorGap = (j == 0 || j == JarSeg - 1);
                if (lowRow && doorGap) continue; // doorway cut-out

                int a = i * stride + j, b = (i + 1) * stride + j, c = (i + 1) * stride + j + 1, d = i * stride + j + 1;
                t.Add(a); t.Add(b); t.Add(c);
                t.Add(a); t.Add(c); t.Add(d);
            }
        }

        Mesh m = new Mesh();
        m.name = "JarGlassMesh";
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // ------------------------------------------------------------------
    //  LID (cork stopper with a moon + star on top)
    // ------------------------------------------------------------------
    void BuildLid()
    {
        Cylinder("CorkLid", 0, 5.95f, 0, 5.3f, 0.45f, 5.3f, cork);
        Cylinder("CorkLidTop", 0, 6.42f, 0, 4.7f, 0.03f, 4.7f, darkWood);

        Crescent("LidCrescentMoon", new Vector3(0, 7.25f, 0), 0.8f, 0.12f, gold, Quaternion.identity);
        GameObject lidStar = CrossStar("LidWishStar", new Vector3(0.3f, 7.3f, 0f), 0.26f, starWhite);
        AddFloat(lidStar, 0.06f, 25f, 0.1f);
        PointLight("LidGlow", new Vector3(0, 7.3f, -0.5f), new Color(1f, 0.9f, 0.6f), 1.6f, 6f);

        // Ribbon around the neck with a bow and a hanging star tag
        Torus("NeckRibbon", new Vector3(0, 5.22f, 0), 2.54f, 0.07f, pink, 48, Quaternion.identity);
        Sphere("BowLoopLeft", -0.24f, 5.22f, -2.58f, 0.3f, 0.2f, 0.12f, pink);
        Sphere("BowLoopRight", 0.24f, 5.22f, -2.58f, 0.3f, 0.2f, 0.12f, pink);
        Sphere("BowKnot", 0f, 5.22f, -2.6f, 0.13f, 0.13f, 0.13f, pink);

        Line("TagString", new Vector3(0, 5.15f, -2.6f), new Vector3(0, 4.65f, -2.7f), 0.015f, silver);
        GameObject tag = CrossStar("WishTagStar", new Vector3(0, 4.5f, -2.7f), 0.22f, gold);
        AddFloat(tag, 0.05f, 20f, 0.08f);
    }

    // ------------------------------------------------------------------
    //  DOOR (hinged, keyframe animated with easing)
    // ------------------------------------------------------------------
    void BuildDoor()
    {
        float zDoor = -Mathf.Sqrt(JarR * JarR - 0.625f * 0.625f); // chord of the doorway

        // Frame
        Box("DoorPostLeft", -0.68f, 1.3f, zDoor - 0.03f, 0.14f, 2.5f, 0.16f, gold);
        Box("DoorPostRight", 0.68f, 1.3f, zDoor - 0.03f, 0.14f, 2.5f, 0.16f, gold);
        Box("DoorLintel", 0, DoorTop + 0.07f, zDoor - 0.03f, 1.5f, 0.14f, 0.16f, gold);
        Twinkle(Star("DoorCrownStar", new Vector3(0, DoorTop + 0.42f, zDoor - 0.1f), 0.26f, 0.05f, gold, Quaternion.identity), 0.12f);

        // Hinged slab
        GameObject pivot = new GameObject("DoorPivot");
        pivot.transform.SetParent(root, false);
        pivot.transform.localPosition = new Vector3(-0.625f, F, zDoor);

        GameObject slab = Box("DoorSlab", 0, 0, 0, 1.18f, 2.3f, 0.09f, darkWood);
        Child(slab, pivot.transform, new Vector3(0.6f, 1.15f, 0f));
        GameObject inset = Box("DoorInset", 0, 0, 0, 0.9f, 1.95f, 0.04f, wood);
        Child(inset, pivot.transform, new Vector3(0.6f, 1.15f, -0.055f));
        GameObject plaque = Star("DoorStarPlaque", Vector3.zero, 0.26f, 0.03f, gold, Quaternion.identity, 5, 0.45f);
        Child(plaque, pivot.transform, new Vector3(0.6f, 1.45f, -0.09f));
        GameObject knob = Sphere("DoorKnob", 0, 0, 0, 0.12f, 0.12f, 0.1f, gold);
        Child(knob, pivot.transform, new Vector3(1.05f, 1.1f, -0.09f));

        BuildDoorAnimation(pivot);

        // Entrance glows
        PointLight("DoorMoonlight", new Vector3(0, 1.8f, -4.2f), new Color(0.55f, 0.76f, 1f), 2.2f, 7f);
        PointLight("EntranceWarmGlow", new Vector3(0, 1.5f, -2.6f), new Color(1f, 0.72f, 0.85f), 1.8f, 4f);
    }

    // Real keyframes with hand-set tangents: ease-in -> swing -> overshoot -> settle.
    void BuildDoorAnimation(GameObject pivot)
    {
        AnimationClip clip = new AnimationClip();
        clip.name = "Starlight_DoorOpen";
        clip.legacy = true;
        clip.wrapMode = WrapMode.ClampForever;

        AnimationCurve yaw = new AnimationCurve(
            new Keyframe(0.00f, 0f, 0f, 0f),       // starts slow (ease-in)
            new Keyframe(0.80f, 112f, 0f, 0f),     // slightly past the final angle
            new Keyframe(1.15f, 104f, 0f, 0f));    // settles back (ease-out)

        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, 1.15f, 0f));
        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.y", yaw);
        clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", AnimationCurve.Constant(0f, 1.15f, 0f));

        Directory.CreateDirectory("Assets/Animations");
        string path = "Assets/Animations/Starlight_DoorOpen.anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);

        Animation a = pivot.AddComponent<Animation>();
        a.playAutomatically = false;
        a.clip = clip;
        a.AddClip(clip, "DoorOpen");

        CottageDoor door = pivot.AddComponent<CottageDoor>();
        door.clipName = "DoorOpen";
    }

    // ------------------------------------------------------------------
    //  FAIRY LIGHTS wrapped around the glass
    // ------------------------------------------------------------------
    void BuildJarLights()
    {
        const int count = 56;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)(count - 1);
            float a = -Mathf.PI * 0.5f + t * Mathf.PI * 2f * 2.5f;
            float y = 0.8f + t * 3.5f;
            float wrapped = Mathf.Repeat(a + Mathf.PI * 0.5f + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
            if (y < DoorTop + 0.3f && Mathf.Abs(wrapped) < 0.32f) continue; // keep the doorway clear

            float rad = Mathf.Lerp(JarR + 0.07f, JarR - 0.2f, Mathf.Clamp01((y - 3.9f) / 1.0f));
            Vector3 p = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
            int c = i % 3;
            Material m = c == 0 ? pink : (c == 1 ? gold : glow);

            if (i % 4 == 1) Twinkle(Star("FairyLightStar", p, 0.1f, 0.04f, m, Quaternion.LookRotation(new Vector3(-p.x, 0, -p.z)), 4, 0.35f), 0.2f);
            else Sphere("FairyLight", p.x, p.y, p.z, 0.1f, 0.1f, 0.1f, m);
        }
    }

    // ------------------------------------------------------------------
    //  INTERIOR (everything fits inside radius ~3)
    // ------------------------------------------------------------------
    void BuildInterior()
    {
        // Rug with a big eight-pointed star
        Cylinder("RugOuter", 0, F + 0.012f, -0.4f, 3.0f, 0.012f, 3.0f, lilac);
        Cylinder("RugInner", 0, F + 0.026f, -0.4f, 2.5f, 0.012f, 2.5f, blue);
        Star("RugStar", new Vector3(0, F + 0.05f, -0.4f), 1.0f, 0.02f, gold, Quaternion.Euler(90f, 0, 0), 8, 0.55f);
        Star("RugStarInner", new Vector3(0, F + 0.07f, -0.4f), 0.52f, 0.02f, silver, Quaternion.Euler(90f, 22.5f, 0), 8, 0.55f);
        Sphere("RugPearl", 0, F + 0.09f, -0.4f, 0.16f, 0.06f, 0.16f, pearl);

        // Canopy bed (back-left)
        Box("BedFrame", -1.45f, F + 0.225f, 1.05f, 1.2f, 0.45f, 1.9f, darkWood);
        Box("Mattress", -1.45f, F + 0.54f, 1.05f, 1.14f, 0.18f, 1.8f, pearl);
        Box("Quilt", -1.45f, F + 0.675f, 0.65f, 1.16f, 0.09f, 1.0f, lilac);
        Star("QuiltStar", new Vector3(-1.45f, F + 0.73f, 0.65f), 0.3f, 0.02f, gold, Quaternion.Euler(90f, 10f, 0), 5, 0.45f);
        Box("Pillow", -1.45f, F + 0.72f, 1.75f, 0.8f, 0.16f, 0.4f, pearl);
        Box("BedHeadboard", -1.45f, F + 0.9f, 2.05f, 1.3f, 1.1f, 0.1f, darkWood);
        Twinkle(Star("HeadboardStar", new Vector3(-1.45f, F + 1.0f, 1.99f), 0.27f, 0.03f, gold, Quaternion.identity, 5, 0.45f), 0.1f);

        foreach (float px in new[] { -2.0f, -0.9f })
        {
            foreach (float pz in new[] { 0.15f, 1.95f })
            {
                Box("Bedpost", px, F + 0.8f, pz, 0.08f, 1.6f, 0.08f, wood);
                Sphere("BedpostFinial", px, F + 1.64f, pz, 0.14f, 0.14f, 0.14f, gold);
            }
            Box("BedCanopyRail", px, F + 1.6f, 1.05f, 0.08f, 0.08f, 1.9f, gold);
            Box("BedDrape", px + (px < -1.45f ? 0.1f : -0.1f), F + 0.85f, 1.92f, 0.2f, 1.5f, 0.05f, lilac);
        }
        Box("BedCanopyFoot", -1.45f, F + 1.6f, 0.15f, 1.1f, 0.08f, 0.08f, gold);
        Box("BedCanopyHead", -1.45f, F + 1.6f, 1.95f, 1.1f, 0.08f, 0.08f, gold);

        Vector3[] mobile = { new Vector3(-1.8f, 0f, 0.5f), new Vector3(-1.1f, 0f, 0.9f), new Vector3(-1.6f, 0f, 1.5f) };
        for (int i = 0; i < mobile.Length; i++)
        {
            Vector3 top = new Vector3(mobile[i].x, F + 1.56f, mobile[i].z);
            Line("MobileString", top, top + Vector3.down * (0.3f + i * 0.08f), 0.01f, silver);
            GameObject s = CrossStar("MobileStar", top + Vector3.down * (0.38f + i * 0.08f), 0.1f, i == 1 ? pink : gold);
            AddFloat(s, 0.04f, 22f, 0.08f);
        }

        // Desk (back-right) with spell book and crystal orb
        Box("DeskTop", 1.55f, 0.9f, 1.2f, 1.3f, 0.12f, 1.0f, wood);
        Box("DeskPedestal", 1.55f, F + 0.39f, 1.2f, 0.95f, 0.78f, 0.8f, darkWood);
        Box("SpellBook", 1.3f, 0.99f, 1.15f, 0.5f, 0.07f, 0.65f, pink);
        Star("SpellBookStar", new Vector3(1.3f, 1.03f, 1.15f), 0.17f, 0.02f, gold, Quaternion.Euler(90f, 15f, 0), 5, 0.45f);
        Cylinder("OrbStand", 1.9f, 1.0f, 1.5f, 0.24f, 0.05f, 0.24f, gold);
        GameObject orb = Sphere("CrystalOrb", 1.9f, 1.3f, 1.5f, 0.3f, 0.3f, 0.3f, glow);
        AddFloat(orb, 0.07f, 15f, 0.06f);
        Torus("OrbRing", new Vector3(1.9f, 1.3f, 1.5f), 0.26f, 0.013f, gold, 32, Quaternion.Euler(70f, 0, 20f));

        // Bookshelf against the back of the jar
        Box("BookshelfBack", 0, 1.3f, 2.85f, 1.7f, 2.3f, 0.12f, darkWood);
        for (int row = 0; row < 3; row++)
        {
            Box("BookshelfShelf", 0, 0.55f + row * 0.7f, 2.68f, 1.75f, 0.08f, 0.38f, wood);
            for (int i = 0; i < 6; i++)
            {
                Box("FairyBook", -0.7f + i * 0.28f, 0.8f + row * 0.7f, 2.66f, 0.19f, 0.36f + (i % 2) * 0.1f, 0.24f,
                    (i + row) % 3 == 0 ? pink : ((i + row) % 3 == 1 ? gold : teal));
            }
        }
        Twinkle(Star("BookshelfStar", new Vector3(0, 2.7f, 2.77f), 0.2f, 0.03f, gold, Quaternion.identity, 5, 0.45f), 0.12f);

        // Stargazing telescope (front-right)
        Vector3 sb = new Vector3(1.9f, 1.0f, -1.5f);
        Line("TelescopeLeg", sb, new Vector3(1.6f, F, -1.3f), 0.04f, gold);
        Line("TelescopeLeg", sb, new Vector3(2.2f, F, -1.3f), 0.04f, gold);
        Line("TelescopeLeg", sb, new Vector3(1.9f, F, -1.8f), 0.04f, gold);
        Line("TelescopeTube", new Vector3(1.87f, 1.1f, -1.45f), new Vector3(1.75f, 1.75f, -2.05f), 0.15f, roofEdge);
        Line("TelescopeBand", new Vector3(1.78f, 1.6f, -1.95f), new Vector3(1.76f, 1.7f, -2.0f), 0.17f, gold);

        // Moon chandelier hanging from the cork
        Line("ChandelierString", new Vector3(0, 5.5f, -0.4f), new Vector3(0, 4.3f, -0.4f), 0.015f, silver);
        GameObject moon = Crescent("ChandelierCrescent", new Vector3(0, 3.95f, -0.4f), 0.45f, 0.08f, gold, Quaternion.identity);
        AddFloat(moon, 0.03f, 0f, 0.03f);
        for (int i = 0; i < 3; i++)
        {
            Vector3 top = new Vector3(-0.3f + i * 0.3f, 3.65f, -0.4f);
            Line("ChandelierStarString", top, top + Vector3.down * (0.25f + (i % 2) * 0.1f), 0.01f, silver);
            GameObject s = CrossStar("ChandelierStar", top + Vector3.down * (0.3f + (i % 2) * 0.1f), 0.1f, i == 1 ? pink : starWhite);
            AddFloat(s, 0.03f, 25f, 0.08f);
        }

        // THE JAR OF STARS: floating swarm in the upper volume
        for (int i = 0; i < 26; i++)
        {
            float a = Rand(0f, Mathf.PI * 2f);
            float rr = Mathf.Sqrt(Rand(0f, 1f)) * 2.1f;
            Vector3 p = new Vector3(Mathf.Cos(a) * rr, Rand(2.9f, 5.0f), Mathf.Sin(a) * rr);
            GameObject s = CrossStar("JarStar", p, Rand(0.08f, 0.16f), i % 3 == 0 ? pink : (i % 3 == 1 ? gold : aurora), false);
            AddFloat(s, Rand(0.1f, 0.25f), Rand(15f, 45f), 0.1f);
        }
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * 2f / 5f + 0.4f;
            GameObject big = CrossStar("JarBigStar", new Vector3(Mathf.Cos(a) * 1.5f, 4.0f + (i % 2) * 0.7f, Mathf.Sin(a) * 1.4f), 0.28f,
                i % 2 == 0 ? gold : lilac);
            AddFloat(big, 0.2f, 25f, 0.1f);
        }

        for (int i = 0; i < 12; i++)
        {
            GameObject mote = Sphere("IndoorStardust", Rand(-2.4f, 2.4f), Rand(1.5f, 3.0f), Rand(-2.0f, 2.0f), 0.05f, 0.05f, 0.05f, i % 2 == 0 ? gold : starWhite);
            AddFloat(mote, 0.13f, 28f, 0.05f);
        }

        PointLight("InteriorWarmth", new Vector3(0, 2.0f, 0), new Color(1f, 0.8f, 0.9f), 2.6f, 8f);
        PointLight("JarMoonlight", new Vector3(0, 4.4f, 0), new Color(0.66f, 0.72f, 1f), 2.2f, 8f);
        PointLight("HearthGlow", new Vector3(1.4f, 1.2f, 1.0f), new Color(1f, 0.55f, 0.3f), 1.4f, 4f);
    }

    // ------------------------------------------------------------------
    //  OUTSIDE MAGIC
    // ------------------------------------------------------------------
    void BuildExteriorMagic()
    {
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.Deg2Rad * (30f + i * 55f);
            Material m = i % 4 == 0 ? teal : (i % 4 == 1 ? lilac : (i % 4 == 2 ? pink : gold));
            Vector3 p = new Vector3(Mathf.Cos(a) * 5.6f, 2.4f + (i % 2) * 0.8f, Mathf.Sin(a) * 5.6f);

            GameObject shard = CrossStar("FloatingStarShard", p, 0.4f, m);
            AddFloat(shard, 0.24f, 22f, 0.08f);
            PointLight("StarShardGlow", p, new Color(0.6f, 0.8f, 1f), 1.1f, 3.5f);
        }
    }

    // ------------------------------------------------------------------
    //  GARDEN
    // ------------------------------------------------------------------
    void BuildGarden()
    {
        for (int i = 0; i < 11; i++)
        {
            float x = -5.0f + i * 1.0f;
            if (Mathf.Abs(x) < 1.2f) continue; // keep the path clear
            float z = -5.8f - Mathf.Sin(i * 0.7f) * 0.6f;
            Flower(x, z, 0.8f + (i % 3) * 0.25f, i % 3, i % 3 == 0);
        }

        for (int i = 0; i < 9; i++)
        {
            float a = 0.15f + i * 0.58f;
            float x = Mathf.Cos(a) * 5.0f, z = Mathf.Sin(a) * 5.0f;
            if (z < -3.0f) continue;
            Flower(x, z, 0.9f + (i % 3) * 0.2f, (i + 1) % 3, i % 3 == 0);
        }

        for (int i = 0; i < 5; i++)
        {
            float x = 4.3f + (i % 2) * 0.85f;
            float z = -5.2f - i * 0.8f;

            Cylinder("MushroomStem", x, 0.32f, z, 0.22f, 0.34f, 0.22f, pearl);
            Sphere("MushroomCap", x, 0.67f, z, 0.52f, 0.28f, 0.52f, i % 2 == 0 ? pink : lilac);

            for (int j = 0; j < 3; j++)
                Sphere("MushroomSpots", x - 0.18f + j * 0.17f, 0.84f, z - 0.04f, 0.07f, 0.035f, 0.07f, pearl);

            PointLight("MushroomGlow", new Vector3(x, 0.85f, z), new Color(0.65f, 0.5f, 1f), 0.7f, 2.2f);
        }

        Tree(-6.8f, -2.0f, 5.0f);
        Tree(6.8f, 1.5f, 5.4f);

        // Moon gate over the path
        Vector3 gate = new Vector3(0, 1.55f, -7.6f);
        Torus("MoonGate", gate, 1.5f, 0.07f, leaf, 56);
        Torus("MoonGateGoldThread", gate + new Vector3(0, 0, -0.06f), 1.5f, 0.025f, gold, 56);

        for (int i = 0; i < 28; i++)
        {
            float a = i * Mathf.PI * 2f / 28f;
            Vector3 p = gate + new Vector3(Mathf.Cos(a) * 1.5f, Mathf.Sin(a) * 1.5f, -0.1f);
            if (p.y < 0.2f) continue;
            Material m = i % 3 == 0 ? pink : (i % 3 == 1 ? gold : pearl);
            Twinkle(Star("GateBlossom", p, Rand(0.09f, 0.16f), 0.04f, m, Quaternion.Euler(0, 0, Rand(0f, 72f)), 5, 0.45f), 0.15f);
        }

        Line("GateMoonString", new Vector3(0, 3.0f, -7.65f), new Vector3(0, 2.4f, -7.65f), 0.015f, silver);
        GameObject gateMoon = Crescent("GateCrescent", new Vector3(0, 2.1f, -7.65f), 0.3f, 0.07f, silver, Quaternion.identity);
        AddFloat(gateMoon, 0.04f, 0f, 0.03f);
        Star("GateCrescentStar", new Vector3(0.12f, 2.1f, -7.67f), 0.08f, 0.04f, gold, Quaternion.identity, 4, 0.3f);

        // Blender-made star lanterns along the path (falls back to a floating star if the FBX is missing)
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1.7f : 1.7f);
            float z = i < 2 ? -5.3f : -6.5f;
            Vector3 pos = new Vector3(x, 0f, z);

            GameObject lantern = LanternModel(pos, i * 40f, 0.85f);
            if (lantern == null)
            {
                Cylinder("LanternPost", x, 0.9f, z, 0.09f, 0.85f, 0.09f, darkWood);
                GameObject fallback = CrossStar("LanternStar", new Vector3(x, 1.95f, z), 0.22f, gold);
                AddFloat(fallback, 0.05f, 25f, 0.08f);
            }
            if (i % 2 == 0)
                PointLight("LanternLight", new Vector3(x, 1.9f, z), new Color(1f, 0.85f, 0.55f), 1.2f, 4f);
        }

        for (int i = 0; i < 9; i++)
            Twinkle(Star("PathSparkle", new Vector3(Mathf.Sin(i * 0.65f) * 0.55f, 0.18f, -4.8f - i * 0.5f),
                0.07f, 0.02f, glow, Quaternion.Euler(90f, i * 20f, 0), 4, 0.3f), 0.25f);
    }

    void Flower(float x, float z, float scale, int palette, bool light)
    {
        Material petal = palette == 0 ? pink : (palette == 1 ? pearl : lilac);

        Cylinder("FlowerStem", x, 0.35f * scale, z, 0.07f, 0.42f * scale, 0.07f, leaf);
        Sphere("FlowerLeafLeft", x - 0.18f * scale, 0.34f * scale, z, 0.22f * scale, 0.08f * scale, 0.12f * scale, leaf);
        Sphere("FlowerLeafRight", x + 0.18f * scale, 0.48f * scale, z, 0.22f * scale, 0.08f * scale, 0.12f * scale, leaf);

        Quaternion rot = Quaternion.Euler(35f, Rand(-25f, 25f), 0f);
        Vector3 c = new Vector3(x, 0.82f * scale, z);
        Vector3 face = rot * Vector3.back;

        GameObject bloom = Star("MoonflowerBloom", c, 0.36f * scale, 0.07f * scale, petal, rot, 5, 0.45f);
        Star("MoonflowerBloomInner", c + face * 0.04f * scale, 0.2f * scale, 0.06f * scale, silver,
            rot * Quaternion.Euler(0, 0, 36f), 5, 0.45f);
        Sphere("MoonflowerHeart", c.x + face.x * 0.09f * scale, c.y + face.y * 0.09f * scale, c.z + face.z * 0.09f * scale,
            0.13f * scale, 0.13f * scale, 0.13f * scale, gold);

        Twinkle(bloom, 0.08f);

        if (light)
            PointLight("FlowerGlow", new Vector3(x, 0.95f * scale, z), new Color(0.8f, 0.62f, 1f), 0.5f, 2.2f);
    }

    void Tree(float x, float z, float height)
    {
        Cylinder("FairyTreeTrunk", x, height * 0.42f, z, 0.26f, height * 0.45f, 0.26f, wood);
        Sphere("FairyTreeCanopy", x, height * 0.9f, z, 1.5f, 1.4f, 1.4f, leaf);
        Sphere("CanopyHighlight", x - 0.4f, height * 1.0f, z - 0.25f, 0.7f, 0.7f, 0.65f, teal);

        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            Sphere("TreeBlossom", x + Mathf.Cos(a) * 1.0f, height * 0.93f, z + Mathf.Sin(a) * 0.95f,
                0.19f, 0.19f, 0.19f, i % 2 == 0 ? pink : gold);
        }

        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f + 0.3f;
            Vector3 top = new Vector3(x + Mathf.Cos(a) * 1.1f, height * 0.78f, z + Mathf.Sin(a) * 1.05f);
            Vector3 bottom = top + Vector3.down * Rand(0.3f, 0.6f);
            Line("OrnamentString", top, bottom, 0.012f, silver);
            GameObject s = CrossStar("TreeOrnamentStar", bottom + Vector3.down * 0.05f, 0.11f,
                i % 3 == 0 ? pink : (i % 3 == 1 ? gold : aurora));
            AddFloat(s, 0.03f, 15f, 0.08f);
        }

        GameObject topper = CrossStar("TreeTopStar", new Vector3(x, height * 1.25f, z), 0.28f, gold);
        AddFloat(topper, 0.05f, 20f, 0.08f);
    }

    // ------------------------------------------------------------------
    //  BLENDER PROP + PBR MATERIAL
    // ------------------------------------------------------------------
    GameObject LanternModel(Vector3 pos, float yaw, float scale)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/StarLantern.fbx");
        if (prefab == null) return null;

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.name = "StarLantern";
        inst.transform.SetParent(root, false);
        inst.transform.localPosition = pos;
        inst.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        inst.transform.localScale = Vector3.one * scale;

        Material pbr = PbrBrassMat();
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>())
            r.sharedMaterial = pbr;

        return inst;
    }

    // Albedo + normal map + metallic/smoothness map (all generated procedurally, see BlenderSource/gen_textures.py)
    Material PbrBrassMat()
    {
        const string dir = "Assets/Textures/StarLantern/";
        string albedoP = dir + "StarLantern_Albedo.png";
        string normalP = dir + "StarLantern_Normal.png";
        string msP = dir + "StarLantern_MetallicSmoothness.png";

        SetupTexture(albedoP, false, true);
        SetupTexture(normalP, true, false);
        SetupTexture(msP, false, false);

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoP);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalP);
        Texture2D ms = AssetDatabase.LoadAssetAtPath<Texture2D>(msP);

        Material m = Mat("Starlight_LanternBrass", "FFE9B0", 0f);
        if (m == null) return null;

        if (albedo != null) { m.SetTexture("_BaseMap", albedo); m.SetTexture("_MainTex", albedo); m.color = Color.white; }
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
        }
        if (ms != null)
        {
            m.SetTexture("_MetallicGlossMap", ms);
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_GlossMapScale", 1f);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_METALLICGLOSSMAP");
        }

        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.45f) * 0.35f);
        EditorUtility.SetDirty(m);
        return m;
    }

    void SetupTexture(string path, bool isNormal, bool srgb)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;

        bool changed = false;
        if (isNormal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
        if (!isNormal && ti.sRGBTexture != srgb) { ti.sRGBTexture = srgb; changed = true; }
        if (changed) ti.SaveAndReimport();
    }

    // ------------------------------------------------------------------
    //  PARTICLES
    // ------------------------------------------------------------------
    void BuildAtmosphere()
    {
        if (!sparkleParticles) return;

        Sparkles("CottageStardust", new Vector3(0, 3.5f, -0.5f), new Vector3(11f, 7f, 10f),
            new Color(1f, 0.9f, 0.6f, 0.9f), 14f, 0.22f, 7f, 0.25f);
        Sparkles("JarStardust", new Vector3(0, 3.8f, 0), new Vector3(5.2f, 3.2f, 5.2f),
            new Color(0.8f, 0.95f, 1f, 0.9f), 10f, 0.14f, 6f, 0.12f);
        Sparkles("LidStardust", new Vector3(0, 7.6f, 0), new Vector3(2.5f, 1.5f, 2.5f),
            new Color(0.7f, 1f, 1f, 0.9f), 8f, 0.16f, 4f, 0.35f);
        Sparkles("GardenFireflies", new Vector3(0, 0.9f, -6.5f), new Vector3(11f, 1.6f, 5f),
            new Color(1f, 0.85f, 0.5f, 1f), 6f, 0.14f, 6f, 0.1f);
    }

    void Sparkles(string n, Vector3 pos, Vector3 box, Color color, float rate, float size, float life, float rise)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = life;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
        vel.y = new ParticleSystem.MinMaxCurve(rise * 0.5f, rise);
        vel.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = SparkleMat();
    }

    // ------------------------------------------------------------------
    //  LIGHT PROBES + REFLECTION PROBE (bake with Generate Lighting)
    // ------------------------------------------------------------------
    void BuildProbes()
    {
        GameObject lp = new GameObject("StarlightLightProbes");
        lp.transform.SetParent(root, false);
        LightProbeGroup group = lp.AddComponent<LightProbeGroup>();

        List<Vector3> pts = new List<Vector3>();
        foreach (float y in new[] { 0.6f, 1.8f, 3.0f, 4.4f })
            for (int x = -2; x <= 2; x += 2)
                for (int z = -2; z <= 2; z += 2)
                    pts.Add(new Vector3(x, y, z));

        pts.Add(new Vector3(0f, 1.2f, -3.8f));            // doorstep
        pts.Add(new Vector3(-1.5f, 1.0f, -5.2f));
        pts.Add(new Vector3(1.5f, 1.0f, -5.2f));
        pts.Add(new Vector3(0f, 1.2f, -6.8f));            // under the moon gate
        pts.Add(new Vector3(-4.5f, 1.2f, 0f));
        pts.Add(new Vector3(4.5f, 1.2f, 0f));
        pts.Add(new Vector3(0f, 7.0f, 0f));               // lid
        group.probePositions = pts.ToArray();

        GameObject rpGo = new GameObject("JarReflectionProbe");
        rpGo.transform.SetParent(root, false);
        rpGo.transform.localPosition = new Vector3(0f, 2.8f, 0f);
        ReflectionProbe rp = rpGo.AddComponent<ReflectionProbe>();
        rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
        rp.size = new Vector3(7.4f, 6.4f, 7.4f);
        rp.boxProjection = true;
        rp.resolution = 128;
        rp.intensity = 1f;
    }

    // ------------------------------------------------------------------
    //  COLLIDERS: only the floor, ramp and glass wall (with a doorway gap) are solid
    // ------------------------------------------------------------------
    void BuildSolids()
    {
        float step = Mathf.PI * 2f / JarSeg;
        for (int j = 1; j < JarSeg - 1; j++) // j = 0 and JarSeg-1 are the doorway
        {
            float a = -Mathf.PI * 0.5f + (j + 0.5f) * step;
            GameObject w = new GameObject("Solid_JarWall");
            w.transform.SetParent(root, false);
            w.transform.localPosition = new Vector3(Mathf.Cos(a) * (JarR + 0.1f), 2.4f, Mathf.Sin(a) * (JarR + 0.1f));
            w.transform.localRotation = Quaternion.Euler(0, 90f - a * Mathf.Rad2Deg, 0);
            w.AddComponent<BoxCollider>().size = new Vector3(0.72f, 4.6f, 0.2f);
        }
    }

    void StripNonSolidColliders()
    {
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
        {
            if (c != null && !c.gameObject.name.StartsWith("Solid_"))
                DestroyImmediate(c);
        }
    }

    // ------------------------------------------------------------------
    //  PROCEDURAL MESHES
    // ------------------------------------------------------------------
    GameObject Star(string n, Vector3 pos, float r, float thick, Material m, Quaternion rot, int points = 5, float ratio = 0.45f)
    {
        return MeshObject(n, StarMesh(points, ratio), pos, rot, new Vector3(r, r, thick), m);
    }

    GameObject CrossStar(string n, Vector3 pos, float r, Material m, bool core = true)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(root, false);
        g.transform.localPosition = pos;

        Mesh mesh = StarMesh(4, 0.32f);
        for (int i = 0; i < 2; i++)
        {
            GameObject s = new GameObject("StarBlade");
            s.transform.SetParent(g.transform, false);
            s.transform.localRotation = Quaternion.Euler(0, i * 90f, 0);
            s.transform.localScale = new Vector3(r, r, r * 0.16f);
            s.AddComponent<MeshFilter>().sharedMesh = mesh;
            s.AddComponent<MeshRenderer>().sharedMaterial = m;
        }

        if (core)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            c.name = "StarCore";
            DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(g.transform, false);
            c.transform.localScale = Vector3.one * r * 0.4f;
            SetMaterial(c, starWhite);
        }

        return g;
    }

    GameObject Crescent(string n, Vector3 pos, float r, float thick, Material m, Quaternion rot)
    {
        return MeshObject(n, CrescentMesh(), pos, rot, new Vector3(r, r, thick), m);
    }

    Mesh StarMesh(int points, float ratio)
    {
        string key = "star_" + points + "_" + ratio;
        if (meshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

        int n = points * 2;
        List<Vector2> o = new List<Vector2>();
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI * 0.5f + i * Mathf.PI / points;
            float rad = i % 2 == 0 ? 1f : ratio;
            o.Add(new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad));
        }

        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        Vector3 cf = new Vector3(0, 0, -0.5f);
        Vector3 cb = new Vector3(0, 0, 0.5f);

        for (int i = 0; i < n; i++)
        {
            Vector2 p = o[i], q = o[(i + 1) % n];
            Vector3 pf = new Vector3(p.x, p.y, -0.5f), qf = new Vector3(q.x, q.y, -0.5f);
            Vector3 pb = new Vector3(p.x, p.y, 0.5f), qb = new Vector3(q.x, q.y, 0.5f);

            AddTri(v, t, cf, qf, pf);
            AddTri(v, t, cb, pb, qb);
        }

        AddSides(v, t, o);
        return FinishMesh("StarMesh" + points, v, t, key);
    }

    Mesh CrescentMesh()
    {
        const string key = "crescent";
        if (meshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;

        const float R = 1f, r = 0.86f, d = 0.30f;
        const int N = 28;

        float x0 = (R * R - r * r + d * d) / (2f * d);
        float y0 = Mathf.Sqrt(R * R - x0 * x0);
        float a0 = Mathf.Atan2(y0, x0);
        float b0 = Mathf.Atan2(y0, x0 - d);

        Vector2[] O = new Vector2[N + 1];
        Vector2[] I = new Vector2[N + 1];
        for (int k = 0; k <= N; k++)
        {
            float u = k / (float)N;
            float a = a0 + u * (Mathf.PI * 2f - 2f * a0);
            float b = b0 + u * (Mathf.PI * 2f - 2f * b0);
            O[k] = new Vector2(Mathf.Cos(a) * R, Mathf.Sin(a) * R);
            I[k] = new Vector2(d + Mathf.Cos(b) * r, Mathf.Sin(b) * r);
        }

        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();

        for (int k = 0; k < N; k++)
        {
            Vector3 ok = new Vector3(O[k].x, O[k].y, -0.5f), ok1 = new Vector3(O[k + 1].x, O[k + 1].y, -0.5f);
            Vector3 ik = new Vector3(I[k].x, I[k].y, -0.5f), ik1 = new Vector3(I[k + 1].x, I[k + 1].y, -0.5f);
            AddTri(v, t, ok, ik, ik1);
            AddTri(v, t, ok, ik1, ok1);

            Vector3 bo = new Vector3(O[k].x, O[k].y, 0.5f), bo1 = new Vector3(O[k + 1].x, O[k + 1].y, 0.5f);
            Vector3 bi = new Vector3(I[k].x, I[k].y, 0.5f), bi1 = new Vector3(I[k + 1].x, I[k + 1].y, 0.5f);
            AddTri(v, t, bo, bi1, bi);
            AddTri(v, t, bo, bo1, bi1);
        }

        List<Vector2> outline = new List<Vector2>();
        for (int k = 0; k <= N; k++) outline.Add(O[k]);
        for (int k = N; k >= 0; k--) outline.Add(I[k]);
        AddSides(v, t, outline);

        return FinishMesh("CrescentMesh", v, t, key);
    }

    void AddSides(List<Vector3> v, List<int> t, List<Vector2> o)
    {
        for (int i = 0; i < o.Count; i++)
        {
            Vector2 p = o[i], q = o[(i + 1) % o.Count];
            if ((p - q).sqrMagnitude < 1e-8f) continue;

            Vector3 a = new Vector3(p.x, p.y, -0.5f);
            Vector3 b = new Vector3(q.x, q.y, -0.5f);
            Vector3 c = new Vector3(q.x, q.y, 0.5f);
            Vector3 d = new Vector3(p.x, p.y, 0.5f);
            AddTri(v, t, a, b, c);
            AddTri(v, t, a, c, d);
        }
    }

    void AddTri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c);
        t.Add(i); t.Add(i + 1); t.Add(i + 2);
    }

    Mesh FinishMesh(string name, List<Vector3> v, List<int> t, string key)
    {
        Mesh m = new Mesh();
        m.name = name;
        m.SetVertices(v);
        m.SetTriangles(t, 0);

        List<Vector2> uv = new List<Vector2>();
        foreach (Vector3 p in v) uv.Add(new Vector2(p.x * 0.5f + 0.5f, p.y * 0.5f + 0.5f));
        m.SetUVs(0, uv);

        m.RecalculateNormals();
        m.RecalculateBounds();
        meshCache[key] = m;
        return m;
    }

    GameObject MeshObject(string n, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Default rotation stands the ring upright (facing Z). Pass Quaternion.identity for a flat ring.
    GameObject Torus(string n, Vector3 pos, float radius, float thickness, Material mat, int segments, Quaternion? rot = null)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.Euler(90f, 0f, 0f);

        MeshFilter mf = go.AddComponent<MeshFilter>();
        MeshRenderer mr = go.AddComponent<MeshRenderer>();

        Mesh mesh = new Mesh();
        mesh.name = n;

        const int sides = 8;
        Vector3[] v = new Vector3[(segments + 1) * sides];
        Vector2[] uv = new Vector2[v.Length];
        int[] tri = new int[segments * sides * 6];
        int k = 0;

        for (int i = 0; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;

            for (int j = 0; j < sides; j++)
            {
                float b = j * Mathf.PI * 2f / sides;
                float r = radius + Mathf.Cos(b) * thickness;

                v[i * sides + j] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * thickness, Mathf.Sin(a) * r);
                uv[i * sides + j] = new Vector2(i / (float)segments, j / (float)sides);

                if (i < segments)
                {
                    int p = i * sides + j;
                    int q = i * sides + (j + 1) % sides;
                    int r0 = (i + 1) * sides + j;
                    int s = (i + 1) * sides + (j + 1) % sides;

                    tri[k] = p;
                    tri[k + 1] = r0;
                    tri[k + 2] = q;
                    tri[k + 3] = q;
                    tri[k + 4] = r0;
                    tri[k + 5] = s;
                    k += 6;
                }
            }
        }

        mesh.vertices = v;
        mesh.uv = uv;
        System.Array.Resize(ref tri, k);
        mesh.triangles = tri;
        mesh.RecalculateNormals();

        mf.sharedMesh = mesh;
        mr.sharedMaterial = mat;
        return go;
    }

    // ------------------------------------------------------------------
    //  PRIMITIVE HELPERS
    // ------------------------------------------------------------------
    void AddFloat(GameObject go, float bob, float spin, float pulse)
    {
        if (go == null) return;

        MagicFloat f = go.GetComponent<MagicFloat>();
        if (f == null) f = go.AddComponent<MagicFloat>();

        f.bobHeight = bob;
        f.spinSpeed = spin;
        f.pulseAmount = pulse;
    }

    void Twinkle(GameObject go, float amount)
    {
        AddFloat(go, 0f, 0f, amount);
    }

    float Rand(float a, float b)
    {
        return a + (float)rng.NextDouble() * (b - a);
    }

    void Child(GameObject go, Transform parent, Vector3 localPos)
    {
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
    }

    GameObject Box(string n, float x, float y, float z, float sx, float sy, float sz, Material m)
    {
        return Make(PrimitiveType.Cube, n, new Vector3(x, y, z), new Vector3(sx, sy, sz), m);
    }

    GameObject Sphere(string n, float x, float y, float z, float sx, float sy, float sz, Material m)
    {
        return Make(PrimitiveType.Sphere, n, new Vector3(x, y, z), new Vector3(sx, sy, sz), m);
    }

    GameObject Cylinder(string n, float x, float y, float z, float sx, float sy, float sz, Material m)
    {
        return Make(PrimitiveType.Cylinder, n, new Vector3(x, y, z), new Vector3(sx, sy, sz), m);
    }

    GameObject Line(string n, Vector3 a, Vector3 b, float thick, Material m)
    {
        Vector3 d = b - a;
        GameObject go = Make(PrimitiveType.Cylinder, n, (a + b) * 0.5f,
            new Vector3(thick, d.magnitude * 0.5f, thick), m);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
        return go;
    }

    GameObject Make(PrimitiveType type, string n, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = n;
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        SetMaterial(go, mat);
        return go; // colliders are stripped at the end (only "Solid_" objects keep theirs)
    }

    void PointLight(string n, Vector3 pos, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;

        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    // ------------------------------------------------------------------
    //  MATERIALS + PROCEDURAL GLOW TEXTURE
    // ------------------------------------------------------------------
    Material Mat(string n, string hex, float emission = 0f)
    {
        string folder = "Assets/Materials";
        Directory.CreateDirectory(folder);

        string path = folder + "/" + n + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        if (m == null)
        {
            if (shader == null)
            {
                Debug.LogError("No compatible shader found for " + n);
                return null;
            }

            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (shader != null && m.shader != shader)
        {
            m.shader = shader; // e.g. a material that used to be a Phong one
        }

        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        m.color = c;

        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    // Material using the custom Starlight/LambertBlinnPhong shader.
    Material PhongMat(string n, string hex, float emission, float shininess, float specStrength, float alpha = 1f, float rim = 0f)
    {
        Shader sh = Shader.Find("Starlight/LambertBlinnPhong");
        if (sh == null)
        {
            Debug.LogError("Shader 'Starlight/LambertBlinnPhong' not found - import Assets/Shaders/StarlightLambertBlinnPhong.shader first. Using a plain Lit material instead.");
            return Mat(n, hex, emission);
        }

        Directory.CreateDirectory("Assets/Materials");
        string path = "Assets/Materials/" + n + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != sh)
        {
            m.shader = sh;
        }

        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        Color baseCol = c; baseCol.a = alpha;
        m.SetColor("_BaseColor", baseCol);
        m.SetColor("_SpecColor", new Color(1f, 0.95f, 0.85f, 1f));
        m.SetFloat("_Shininess", shininess);
        m.SetFloat("_SpecStrength", specStrength);
        m.SetColor("_EmissionColor", emission > 0f ? c * emission : Color.black);
        m.SetColor("_RimColor", new Color(0.65f, 0.85f, 1f, 1f));
        m.SetFloat("_RimStrength", rim);

        if (alpha < 0.999f)
        {
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f); // double-sided glass
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
        }
        else
        {
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", 2f);
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = -1;
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    Material SparkleMat()
    {
        string folder = "Assets/Materials";
        Directory.CreateDirectory(folder);

        string path = folder + "/Starlight_Sparkle.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (m == null)
        {
            Shader s = Shader.Find("Legacy Shaders/Particles/Additive");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");

            m = new Material(s);
            AssetDatabase.CreateAsset(m, path);
        }

        m.mainTexture = GlowTexture();
        if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(1f, 1f, 1f, 0.5f));

        EditorUtility.SetDirty(m);
        return m;
    }

    // Procedural soft star-flare sprite: radial glow plus a four-point cross.
    Texture2D GlowTexture()
    {
        string path = "Assets/Textures/Starlight_Glow.png";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        Directory.CreateDirectory("Assets/Textures");

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float glowA = Mathf.Clamp01(1f - dist);
                glowA = glowA * glowA * glowA;

                float armH = Mathf.Clamp01(1f - Mathf.Abs(dy) * 10f) * Mathf.Clamp01(1f - Mathf.Abs(dx));
                float armV = Mathf.Clamp01(1f - Mathf.Abs(dx) * 10f) * Mathf.Clamp01(1f - Mathf.Abs(dy));

                float a = Mathf.Clamp01(glowA + (armH + armV) * 0.8f);
                tex.SetPixel(x, y, new Color(a, a, a, a));
            }
        }

        File.WriteAllBytes(path, tex.EncodeToPNG());
        DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    void SetMaterial(GameObject go, Material mat)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null)
            r.sharedMaterial = mat;
    }
#endif
}
