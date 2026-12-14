using System.Collections.Generic;
using System.IO;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Starlight Cottage - the Fourth Fairy's home.
/// Right-click the component > "Build Starlight Cottage".
/// Requires your existing RoofMesh and MagicFloat components.
/// </summary>
public class StarlightCottageBuilder : MonoBehaviour
{
#if UNITY_EDITOR
    [Header("Magic dials")]
    public int seed = 2024;
    public bool roofStars = true;
    public bool wallpaperStars = true;
    public bool sparkleParticles = true;

    Transform root;
    System.Random rng;
    Dictionary<string, Mesh> meshCache;

    Material wall, roof, roofEdge, wood, darkWood, floor, blue, gold, pearl, lilac, glow, leaf, pink, teal;
    Material midnight, silver, aurora, starWhite;

    [ContextMenu("Build Starlight Cottage")]
    public void Build()
    {
        Transform old = transform.Find("CottageVisuals");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        rng = new System.Random(seed);
        meshCache = new Dictionary<string, Mesh>();

        root = new GameObject("CottageVisuals").transform;
        root.SetParent(transform, false);

        wall = Mat("Starlight_Wall", "E4D9F7");
        roof = Mat("Starlight_Roof", "2A2A5C");
        roofEdge = Mat("Starlight_RoofEdge", "8F7BD0");
        wood = Mat("Starlight_Wood", "8A6674");
        darkWood = Mat("Starlight_DarkWood", "4A3A5E");
        floor = Mat("Starlight_Floor", "C9B1D6");
        blue = Mat("Starlight_Blue", "56679F");
        gold = Mat("Starlight_Gold", "FFD98A", 3.2f);
        pearl = Mat("Starlight_Pearl", "FFF3EA", 0.45f);
        lilac = Mat("Starlight_Lilac", "D3B4FF", 1.6f);
        glow = Mat("Starlight_Glow", "A8F0FF", 3.6f);
        leaf = Mat("Starlight_Leaf", "7FA68B");
        pink = Mat("Starlight_Pink", "FFB8D8", 1.4f);
        teal = Mat("Starlight_Teal", "7FE3D8", 1.6f);
        midnight = Mat("Starlight_Midnight", "1B1B44");
        silver = Mat("Starlight_Silver", "E8ECFF", 0.9f);
        aurora = Mat("Starlight_Aurora", "8FFFD8", 2.2f);
        starWhite = Mat("Starlight_StarWhite", "FFFFFF", 3.8f);

        BuildFoundation();
        BuildShell();
        BuildRoofAndTower();
        BuildWindowsAndDoor();
        BuildExteriorMagic();
        BuildGarden();
        BuildInterior();
        BuildAtmosphere();

        // FINAL SAFETY PASS: remove any collider inside the doorway volume
        // so nothing invisible can ever stop the character.
        ClearDoorwayColliders();

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Starlight Cottage");
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
        Debug.Log("Starlight Cottage: a little piece of the night sky has landed.");
    }

    // Doorway volume (world/local to root) — x: -0.9..0.9, y: 0.1..2.85, z: -4.0..-2.6
    void ClearDoorwayColliders()
    {
        Bounds door = new Bounds(new Vector3(0f, 1.5f, -3.3f), new Vector3(1.8f, 2.8f, 1.4f));
        Collider[] all = root.GetComponentsInChildren<Collider>(true);
        foreach (Collider c in all)
        {
            if (c == null) continue;
            // world-space bounds of this collider
            Bounds cb = c.bounds;
            if (cb.Intersects(door))
            {
                DestroyImmediate(c);
            }
        }
    }

    // ------------------------------------------------------------------
    //  FOUNDATION + PATH
    // ------------------------------------------------------------------
    void BuildFoundation()
    {
        // Foundation discs: colliders stripped (decor only) so they never
        // catch the character's feet at the doorway.
        StripCollider(Cylinder("MoonstoneFoundation", 0, 0.04f, 0, 9.4f, 0.16f, 8.2f, darkWood));
        StripCollider(Cylinder("FoundationInlay", 0, 0.13f, 0, 8.9f, 0.035f, 7.7f, gold));
        StripCollider(Cylinder("FoundationPearlRing", 0, 0.15f, 0, 8.5f, 0.03f, 7.3f, pearl));

        // Floor slab keeps its collider so the character can stand inside,
        // but we shrink it so it does not poke out past the doorway lip.
        GameObject floorSlab = Box("Floor", 0, 0.19f, 0.15f, 7f, 0.08f, 5.7f, floor);
        // (no StripCollider — this one is walked on)

        // Stepping stones
        for (int i = 0; i < 6; i++)
        {
            float x = Mathf.Sin(i * 0.42f) * 0.65f;
            float z = -4.0f - i * 0.72f;

            if (i % 2 == 0)
            {
                GameObject stone = Cylinder("MoonstonePath", x, 0.12f, z, 0.85f, 0.09f, 0.65f, pearl);
                stone.transform.localRotation = Quaternion.Euler(0, i * 13f, 0);
                StripCollider(stone);
            }
            else
            {
                StripCollider(Star("PathStar", new Vector3(x, 0.13f, z), 0.5f, 0.09f, lilac,
                    Quaternion.Euler(90f, i * 17f, 0f), 5, 0.5f));
            }
        }

        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            StripCollider(Star("FoundationRune", new Vector3(Mathf.Cos(a) * 4.35f, 0.2f, Mathf.Sin(a) * 3.8f),
                0.15f, 0.03f, i % 2 == 0 ? gold : glow,
                Quaternion.Euler(90f, a * Mathf.Rad2Deg, 0f), 4, 0.3f));
        }
    }

    // ------------------------------------------------------------------
    //  WALLS
    // ------------------------------------------------------------------
    void BuildShell()
    {
        // Back wall (solid, collider kept)
        Box("BackWall", 0, 1.72f, 2.9f, 7f, 3.1f, 0.22f, wall);

        // Side walls (solid, collider kept)
        Box("LeftWall", -3.4f, 1.72f, 0, 0.22f, 3.1f, 6f, wall);
        Box("RightWall", 3.4f, 1.72f, 0, 0.22f, 3.1f, 6f, wall);

        // Front wall: two side panels + a top strip, leaving a WIDE, TALL
        // doorway in the middle. Doorway opening: x = -1.0..+1.0, y = 0.19..2.95.
        Box("FrontLeft", -2.25f, 1.72f, -2.9f, 2.5f, 3.1f, 0.22f, wall);
        Box("FrontRight", 2.25f, 1.72f, -2.9f, 2.5f, 3.1f, 0.22f, wall);
        // Top strip only ABOVE the doorway — the space below is empty.
        Box("DoorTop", 0, 3.10f, -2.9f, 2.0f, 0.6f, 0.22f, wall);

        // Decorative beams — all colliders stripped (naming matches decorOnly)
        StripCollider(Box("FrontBeamLeft", -3.1f, 1.7f, -3.04f, 0.12f, 3.0f, 0.12f, wood));
        StripCollider(Box("FrontBeamRight", 3.1f, 1.7f, -3.04f, 0.12f, 3.0f, 0.12f, wood));
        StripCollider(Box("FrontBeamTop", 0, 3.05f, -3.04f, 6.3f, 0.12f, 0.12f, wood));
        StripCollider(Box("FrontBeamLeftDiagonal", -2.55f, 2.35f, -3.06f, 0.1f, 1.45f, 0.1f, wood));
        StripCollider(Box("FrontBeamRightDiagonal", 2.55f, 2.35f, -3.06f, 0.1f, 1.45f, 0.1f, wood));

        StripCollider(Box("BackSkirting", 0, 0.42f, 2.76f, 6.8f, 0.22f, 0.12f, wood));
        StripCollider(Box("LeftSkirting", -3.27f, 0.42f, 0, 0.12f, 0.22f, 5.7f, wood));
        StripCollider(Box("RightSkirting", 3.27f, 0.42f, 0, 0.12f, 0.22f, 5.7f, wood));

        StripCollider(Box("FrontEave", 0, 3.16f, -3.35f, 8.2f, 0.2f, 0.65f, roofEdge));
        StripCollider(Box("BackEave", 0, 3.16f, 3.15f, 8.2f, 0.2f, 0.65f, roofEdge));
        StripCollider(Box("LeftEave", -3.85f, 3.16f, 0, 0.65f, 0.2f, 6.5f, roofEdge));
        StripCollider(Box("RightEave", 3.85f, 3.16f, 0, 0.65f, 0.2f, 6.5f, roofEdge));

        StripCollider(Box("FrontEaveTrim", 0, 3.04f, -3.68f, 8.2f, 0.04f, 0.03f, gold));
        StripCollider(Box("LeftEaveTrim", -4.18f, 3.04f, 0, 0.03f, 0.04f, 6.5f, gold));
        StripCollider(Box("RightEaveTrim", 4.18f, 3.04f, 0, 0.03f, 0.04f, 6.5f, gold));
    }

    // ------------------------------------------------------------------
    //  ROOF + TOWER
    // ------------------------------------------------------------------
    void BuildRoofAndTower()
    {
        GameObject mainRoof = new GameObject("Roof");
        mainRoof.transform.SetParent(root, false);
        mainRoof.transform.localPosition = new Vector3(0, 3.15f, 0);

        RoofMesh rm = mainRoof.AddComponent<RoofMesh>();
        rm.enabled = false;
        rm.width = 8.9f;
        rm.height = 3.35f;
        rm.depth = 7.1f;
        rm.enabled = true;
        SetMaterial(mainRoof, roof);

        StripCollider(Box("RoofRidge", 0, 6.53f, 0, 0.22f, 0.2f, 7.35f, gold));

        if (roofStars)
        {
            float halfW = rm.width * 0.5f;
            float h = rm.height;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 n = new Vector3(side * h, halfW, 0f).normalized;

                for (int i = 0; i < 16; i++)
                {
                    float x = side * Mathf.Lerp(halfW * 0.88f, 0.3f, Rand(0.05f, 0.95f));
                    float y = 3.15f + h * (1f - Mathf.Abs(x) / halfW);
                    float z = Rand(-3.2f, 3.2f);
                    Vector3 p = new Vector3(x, y, z) + n * 0.09f;

                    bool big = rng.NextDouble() < 0.3;
                    float size = big ? Rand(0.22f, 0.34f) : Rand(0.09f, 0.18f);
                    Quaternion rot = Quaternion.LookRotation(-n, Vector3.up) * Quaternion.Euler(0, 0, Rand(0f, 72f));

                    GameObject s = Star("RoofStar", p, size, 0.04f, big ? gold : (i % 3 == 0 ? silver : starWhite),
                        rot, big ? 5 : 4, big ? 0.45f : 0.3f);

                    if (i % 3 == 0) Twinkle(s, Rand(0.15f, 0.3f));
                }
            }
        }

        for (int i = -2; i <= 2; i++)
        {
            Star("RoofStarFront", new Vector3(i * 0.55f, 5.55f + Mathf.Abs(i) * -0.1f, -3.66f),
                0.1f + (2 - Mathf.Abs(i)) * 0.015f, 0.04f, gold, Quaternion.identity, 4, 0.3f);
            Star("RoofStarBack", new Vector3(i * 0.55f, 5.55f - Mathf.Abs(i) * 0.1f, 3.66f),
                0.1f, 0.04f, gold, Quaternion.Euler(0, 180f, 0), 4, 0.3f);
        }

        Cylinder("TowerBase", 2.45f, 3.5f, 1.0f, 1.45f, 0.42f, 1.45f, roofEdge);
        Cylinder("TowerBody", 2.45f, 4.25f, 1.0f, 1.12f, 1.25f, 1.12f, wall);
        Cylinder("TowerCollar", 2.45f, 4.92f, 1.0f, 1.3f, 0.13f, 1.3f, gold);

        Star("TowerStarWindow", new Vector3(2.45f, 4.3f, 0.43f), 0.24f, 0.05f, aurora, Quaternion.identity);
        Star("TowerStarWindowSide", new Vector3(3.02f, 4.3f, 1.0f), 0.24f, 0.05f, aurora, Quaternion.LookRotation(Vector3.left));

        GameObject turretRoof = new GameObject("TurretRoof");
        turretRoof.transform.SetParent(root, false);
        turretRoof.transform.localPosition = new Vector3(2.45f, 4.98f, 1f);

        RoofMesh tr = turretRoof.AddComponent<RoofMesh>();
        tr.enabled = false;
        tr.width = 1.9f;
        tr.height = 1.8f;
        tr.depth = 1.9f;
        tr.enabled = true;

        SetMaterial(turretRoof, roof);

        GameObject crown = CrossStar("TurretStarFinial", new Vector3(2.45f, 7.15f, 1f), 0.42f, gold);
        AddFloat(crown, 0.06f, 30f, 0.07f);
        PointLight("TurretStarGlow", new Vector3(2.45f, 7.15f, 1f), new Color(1f, 0.88f, 0.55f), 1.6f, 6f);

        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            GameObject wisp = CrossStar("TowerWisp",
                new Vector3(2.45f + Mathf.Cos(a) * 1.25f, 5.6f + Mathf.Sin(i * 1.3f) * 0.3f, 1f + Mathf.Sin(a) * 1.25f),
                0.1f, i % 2 == 0 ? pink : aurora, false);
            AddFloat(wisp, 0.16f, 40f, 0.1f);
        }

        Star("AtticStarWindow", new Vector3(0, 4.0f, -3.58f), 0.4f, 0.08f, aurora, Quaternion.identity, 5, 0.5f);
        Torus("AtticWindowFrame", new Vector3(0, 4.0f, -3.62f), 0.56f, 0.04f, gold, 40);
        PointLight("AtticGlow", new Vector3(0, 4.0f, -4.2f), new Color(0.6f, 1f, 0.95f), 1.6f, 4f);

        Crescent("GableCrescentMoon", new Vector3(0, 5.0f, -3.72f), 0.5f, 0.1f, gold, Quaternion.identity);
        Star("GableMoonStar", new Vector3(0.38f, 5.0f, -3.74f), 0.12f, 0.05f, starWhite, Quaternion.identity, 4, 0.3f);
        Star("GableMoonStarSmall", new Vector3(0.62f, 5.32f, -3.74f), 0.07f, 0.04f, pearl, Quaternion.identity, 4, 0.3f);
    }

    // ------------------------------------------------------------------
    //  WINDOWS + DOOR
    // ------------------------------------------------------------------
    void BuildWindowsAndDoor()
    {
        foreach (float x in new[] { -2.25f, 2.25f })
        {
            Box("WindowGlow", x, 1.95f, -3.06f, 1.0f, 1.2f, 0.1f, glow);
            Box("WindowFrameLeft", x - 0.58f, 1.95f, -3.13f, 0.13f, 1.42f, 0.16f, wood);
            Box("WindowFrameRight", x + 0.58f, 1.95f, -3.13f, 0.13f, 1.42f, 0.16f, wood);
            Box("WindowFrameTop", x, 2.63f, -3.13f, 1.2f, 0.13f, 0.16f, wood);
            Box("WindowFrameBottom", x, 1.27f, -3.13f, 1.2f, 0.13f, 0.16f, wood);
            Box("WindowCrossVertical", x, 1.95f, -3.2f, 0.07f, 1.25f, 0.06f, gold);
            Box("WindowCrossHorizontal", x, 1.95f, -3.2f, 1.0f, 0.07f, 0.06f, gold);

            Torus("WindowHalo", new Vector3(x, 2.0f, -3.22f), 0.76f, 0.035f, gold, 32);
            Star("WindowSparkle", new Vector3(x, 2.9f, -3.3f), 0.1f, 0.03f, starWhite, Quaternion.identity, 4, 0.3f);
            PointLight("WindowLight", new Vector3(x, 2.0f, -3.7f), new Color(0.55f, 0.82f, 1f), 2.4f, 5f);

            Box("WindowBox", x, 1.1f, -3.3f, 1.3f, 0.2f, 0.3f, wood);

            for (int j = 0; j < 5; j++)
            {
                float fx = x - 0.5f + j * 0.25f;

                Sphere("WindowBoxLeaf", fx, 1.24f, -3.3f,
                    0.2f, 0.1f, 0.18f, leaf);

                Twinkle(Star("WindowBoxBloom",
                    new Vector3(fx, 1.36f + (j % 2) * 0.05f, -3.38f),
                    0.13f, 0.04f, j % 2 == 0 ? pink : pearl,
                    Quaternion.identity), 0.15f);
            }
        }

        // --------------------------------------------------
        // OPEN FAIRY ENTRANCE — everything here is decor only.
        // The door gap itself is x = -1.0..+1.0, y = 0.19..2.95.
        // No colliders are allowed anywhere in that volume.
        // --------------------------------------------------

        // Pillars
        StripCollider(Box("DoorPostLeft", -1.0f, 1.3f, -3.23f, 0.18f, 2.55f, 0.22f, roofEdge));
        StripCollider(Box("DoorPostRight", 1.0f, 1.3f, -3.23f, 0.18f, 2.55f, 0.22f, roofEdge));

        // Arch spheres
        StripCollider(Sphere("DoorArchLeft", -0.72f, 2.55f, -3.23f, 0.42f, 0.42f, 0.18f, roofEdge));
        StripCollider(Sphere("DoorArchRight", 0.72f, 2.55f, -3.23f, 0.42f, 0.42f, 0.18f, roofEdge));

        // Lintel
        StripCollider(Box("DoorLintel", 0, 2.77f, -3.23f, 1.7f, 0.16f, 0.2f, gold));

        Twinkle(Star("EntranceCrownStar",
            new Vector3(0, 2.98f, -3.38f),
            0.22f, 0.05f, gold, Quaternion.identity, 5, 0.45f), 0.12f);

        for (int i = 0; i < 4; i++)
        {
            float y = 0.9f + i * 0.42f;

            GameObject leftStar = CrossStar(
                "EntranceFloatingStar",
                new Vector3(-1.15f, y, -3.5f),
                0.09f + i * 0.015f,
                i % 2 == 0 ? pink : gold);

            GameObject rightStar = CrossStar(
                "EntranceFloatingStar",
                new Vector3(1.15f, y + 0.15f, -3.5f),
                0.09f + i * 0.015f,
                i % 2 == 0 ? aurora : silver);

            AddFloat(leftStar, 0.07f, 20f, 0.08f);
            AddFloat(rightStar, 0.07f, -20f, 0.08f);
        }

        // Entrance steps — colliders stripped so they never block
        for (int i = 0; i < 3; i++)
        {
            StripCollider(Box("EntranceStep", 0, 0.25f - i * 0.055f,
                -3.45f - i * 0.42f,
                2.15f + i * 0.45f, 0.18f, 0.5f,
                i == 0 ? pearl : lilac));
        }

        PointLight("DoorMoonlight",
            new Vector3(0, 1.8f, -3.9f),
            new Color(0.55f, 0.76f, 1f), 2.5f, 7f);

        PointLight("EntranceWarmGlow",
            new Vector3(0, 1.5f, -2.7f),
            new Color(1f, 0.72f, 0.85f), 1.8f, 4f);
    }

    // ------------------------------------------------------------------
    //  EXTERIOR MAGIC
    // ------------------------------------------------------------------
    void BuildExteriorMagic()
    {
        for (int strand = 0; strand < 3; strand++)
        {
            float z = -3.75f - strand * 0.06f;

            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f;
                float x = -3.9f + t * 7.8f;
                float y = 3.14f - Mathf.Sin(t * Mathf.PI) * (0.35f + strand * 0.12f);
                int c = (i + strand) % 3;
                Material m = c == 0 ? pink : (c == 1 ? gold : glow);

                if (i % 3 == 1)
                    Twinkle(Star("FairyLightStar", new Vector3(x, y, z), 0.11f, 0.04f, m, Quaternion.identity, 4, 0.35f), 0.2f);
                else
                    Sphere("FairyLight", x, y, z, 0.10f, 0.10f, 0.10f, m);
            }
        }

        float[] chainX = { -3.3f, -1.2f, 1.2f, 3.3f };
        float[] chainLen = { 0.55f, 0.95f, 0.8f, 0.5f };
        for (int i = 0; i < chainX.Length; i++)
        {
            Vector3 top = new Vector3(chainX[i], 3.12f, -3.95f);
            Vector3 bottom = top + Vector3.down * chainLen[i];
            Line("StarString", top, bottom, 0.012f, silver);
            Star("ChainSparkle", Vector3.Lerp(top, bottom, 0.4f), 0.07f, 0.03f, starWhite, Quaternion.identity, 4, 0.3f);
            GameObject s = CrossStar("ChainStar", bottom + Vector3.down * 0.06f, 0.13f + (i % 2) * 0.04f, i % 2 == 0 ? gold : pink);
            AddFloat(s, 0.04f, 20f, 0.06f);
        }

        for (int i = 0; i < 5; i++)
        {
            float x = -4.4f + i * 2.2f;
            float z = i % 2 == 0 ? -4.8f : 3.8f;
            Material m = i % 4 == 0 ? teal : (i % 4 == 1 ? lilac : (i % 4 == 2 ? pink : gold));

            GameObject shard = CrossStar("FloatingStarShard", new Vector3(x, 2.4f + (i % 2) * 0.6f, z), 0.4f, m);
            AddFloat(shard, 0.24f, 22f, 0.08f);
            PointLight("StarShardGlow", shard.transform.localPosition, new Color(0.6f, 0.8f, 1f), 1.1f, 3.5f);
        }

        PointLight("CottageWarmth", new Vector3(0, 3.0f, -1.0f), new Color(1f, 0.73f, 0.82f), 4.2f, 11f);
        PointLight("DoorMoonlight", new Vector3(0, 2.7f, -4.2f), new Color(0.55f, 0.76f, 1f), 2.5f, 7f);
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
            float z = -5.6f - Mathf.Sin(i * 0.7f) * 0.6f;
            Flower(x, z, 0.8f + (i % 3) * 0.25f, i % 3, i % 3 == 0);
        }

        for (int i = 0; i < 5; i++)
        {
            float x = 4.0f + (i % 2) * 0.85f;
            float z = -5.0f - i * 0.8f;

            Cylinder("MushroomStem", x, 0.32f, z, 0.22f, 0.34f, 0.22f, pearl);
            Sphere("MushroomCap", x, 0.67f, z, 0.52f, 0.28f, 0.52f, i % 2 == 0 ? pink : lilac);

            for (int j = 0; j < 3; j++)
                Sphere("MushroomSpots", x - 0.18f + j * 0.17f, 0.84f, z - 0.04f,
                    0.07f, 0.035f, 0.07f, pearl);

            PointLight("MushroomGlow", new Vector3(x, 0.85f, z), new Color(0.65f, 0.5f, 1f), 0.7f, 2.2f);
        }

        Tree(-5.1f, -2.5f, 3.5f);
        Tree(5.0f, 1.2f, 3.8f);

        Vector3 gate = new Vector3(0, 1.55f, -6.9f);
        Torus("MoonGate", gate, 1.5f, 0.07f, leaf, 56);
        Torus("MoonGateGoldThread", gate + new Vector3(0, 0, -0.06f), 1.5f, 0.025f, gold, 56);

        for (int i = 0; i < 28; i++)
        {
            float a = i * Mathf.PI * 2f / 28f;
            Vector3 p = gate + new Vector3(Mathf.Cos(a) * 1.5f, Mathf.Sin(a) * 1.5f, -0.1f);
            if (p.y < 0.2f) continue;
            Material m = i % 3 == 0 ? pink : (i % 3 == 1 ? gold : pearl);
            Twinkle(Star("GateBlossom", p, Rand(0.09f, 0.16f), 0.04f, m,
                Quaternion.Euler(0, 0, Rand(0f, 72f)), 5, 0.45f), 0.15f);
        }

        Line("GateMoonString", new Vector3(0, 3.0f, -6.95f), new Vector3(0, 2.4f, -6.95f), 0.015f, silver);
        GameObject gateMoon = Crescent("GateCrescent", new Vector3(0, 2.1f, -6.95f), 0.3f, 0.07f, silver, Quaternion.identity);
        AddFloat(gateMoon, 0.04f, 0f, 0.03f);
        Star("GateCrescentStar", new Vector3(0.12f, 2.1f, -6.97f), 0.08f, 0.04f, gold, Quaternion.identity, 4, 0.3f);

        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1.7f : 1.7f);
            float z = i < 2 ? -4.9f : -6.0f;

            Cylinder("LanternPost", x, 0.9f, z, 0.09f, 0.85f, 0.09f, darkWood);
            GameObject lantern = CrossStar("LanternStar", new Vector3(x, 1.95f, z), 0.22f, gold);
            AddFloat(lantern, 0.05f, 25f, 0.08f);
            if (i % 2 == 0)
                PointLight("LanternLight", new Vector3(x, 1.95f, z), new Color(1f, 0.85f, 0.55f), 1.2f, 4f);
        }

        for (int i = 0; i < 9; i++)
            Twinkle(Star("PathSparkle", new Vector3(Mathf.Sin(i * 0.65f) * 0.55f, 0.28f, -4.3f - i * 0.5f),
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
        Cylinder("FairyTreeTrunk", x, height * 0.42f, z, 0.22f, height * 0.45f, 0.22f, wood);
        Sphere("FairyTreeCanopy", x, height * 0.9f, z, 1.0f, 1.1f, 0.95f, leaf);
        Sphere("CanopyHighlight", x - 0.28f, height * 1.02f, z - 0.18f, 0.48f, 0.5f, 0.45f, teal);

        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            Sphere("TreeBlossom", x + Mathf.Cos(a) * 0.72f, height * 0.95f, z + Mathf.Sin(a) * 0.68f,
                0.17f, 0.17f, 0.17f, i % 2 == 0 ? pink : gold);
        }

        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f + 0.3f;
            Vector3 top = new Vector3(x + Mathf.Cos(a) * 0.85f, height * 0.78f, z + Mathf.Sin(a) * 0.8f);
            Vector3 bottom = top + Vector3.down * Rand(0.3f, 0.6f);
            Line("OrnamentString", top, bottom, 0.012f, silver);
            GameObject s = CrossStar("TreeOrnamentStar", bottom + Vector3.down * 0.05f, 0.11f,
                i % 3 == 0 ? pink : (i % 3 == 1 ? gold : aurora));
            AddFloat(s, 0.03f, 15f, 0.08f);
        }

        GameObject topper = CrossStar("TreeTopStar", new Vector3(x, height * 1.28f, z), 0.28f, gold);
        AddFloat(topper, 0.05f, 20f, 0.08f);
    }

    // ------------------------------------------------------------------
    //  INTERIOR
    // ------------------------------------------------------------------
    void BuildInterior()
    {
        for (int i = 0; i < 14; i++)
            Box("Floorboard", -3.1f + i * 0.48f, 0.25f, 0, 0.46f, 0.025f, 5.7f, i % 2 == 0 ? wood : floor);

        Box("BackWallpaper", 0, 1.8f, 2.77f, 6.6f, 2.8f, 0.02f, blue);
        Box("LeftWallpaper", -3.28f, 1.8f, 0, 0.02f, 2.8f, 5.6f, blue);
        Box("RightWallpaper", 3.28f, 1.8f, 0, 0.02f, 2.8f, 5.6f, blue);

        BuildStarryCeiling();
        if (wallpaperStars) BuildWallStars();

        Cylinder("RugOuter", 0, 0.31f, -0.3f, 3.0f, 0.025f, 2.6f, lilac);
        Cylinder("RugInner", 0, 0.34f, -0.3f, 2.5f, 0.025f, 2.1f, blue);
        Star("RugStar", new Vector3(0, 0.365f, -0.3f), 1.05f, 0.02f, gold, Quaternion.Euler(90f, 0, 0), 8, 0.55f);
        Star("RugStarInner", new Vector3(0, 0.385f, -0.3f), 0.55f, 0.02f, silver, Quaternion.Euler(90f, 22.5f, 0), 8, 0.55f);
        Sphere("RugPearl", 0, 0.4f, -0.3f, 0.16f, 0.06f, 0.16f, pearl);

        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI / 6f;
            Star("RugConstellation", new Vector3(Mathf.Cos(a) * 1.15f, 0.355f, -0.3f + Mathf.Sin(a) * 0.95f),
                0.08f, 0.02f, i % 2 == 0 ? gold : starWhite, Quaternion.Euler(90f, 0, 0), 4, 0.3f);
        }

        Box("BedFrame", -2.45f, 0.58f, 0.45f, 1.45f, 0.45f, 2.25f, darkWood);
        Box("Mattress", -2.45f, 0.86f, 0.45f, 1.38f, 0.18f, 2.12f, pearl);
        Box("Quilt", -2.45f, 0.99f, -0.05f, 1.4f, 0.09f, 1.15f, lilac);
        Star("QuiltStar", new Vector3(-2.45f, 1.05f, -0.05f), 0.35f, 0.02f, gold, Quaternion.Euler(90f, 10f, 0), 5, 0.45f);
        Box("Pillow", -2.45f, 1.0f, 1.15f, 0.92f, 0.16f, 0.48f, pearl);

        Box("BedHeadboard", -2.45f, 1.3f, 1.6f, 1.5f, 1.1f, 0.1f, darkWood);
        Twinkle(Star("HeadboardStar", new Vector3(-2.45f, 1.4f, 1.54f), 0.3f, 0.03f, gold, Quaternion.identity, 5, 0.45f), 0.1f);

        foreach (float x in new[] { -3.1f, -1.8f })
        {
            Box("Bedpost", x, 1.55f, -0.55f, 0.09f, 1.6f, 0.09f, wood);
            Sphere("BedpostFinial", x, 2.38f, -0.55f, 0.16f, 0.16f, 0.16f, gold);
            Box("Bedpost", x, 1.55f, 1.55f, 0.09f, 1.6f, 0.09f, wood);
            Sphere("BedpostFinial", x, 2.38f, 1.55f, 0.16f, 0.16f, 0.16f, gold);
            Box("BedCanopyRail", x, 2.34f, 0.5f, 0.1f, 0.1f, 2.2f, gold);
            Box("BedDrape", x + (x < -2.45f ? 0.12f : -0.12f), 1.5f, 1.5f, 0.22f, 1.6f, 0.05f, lilac);
        }

        Box("BedCanopy", -2.45f, 2.34f, -0.55f, 1.45f, 0.1f, 0.12f, gold);
        Box("BedCanopyBack", -2.45f, 2.34f, 1.55f, 1.45f, 0.1f, 0.12f, gold);

        for (int i = 0; i < 8; i++)
            Sphere("BedCanopyLight", -3.1f + (i % 2) * 1.3f, 2.25f, -0.4f + (i / 2) * 0.62f,
                0.07f, 0.07f, 0.07f, i % 2 == 0 ? pink : glow);

        Vector3[] mobile =
        {
            new Vector3(-2.75f, 2.75f, 0.1f), new Vector3(-2.2f, 2.6f, 0.7f),
            new Vector3(-2.5f, 2.85f, 1.1f), new Vector3(-2.15f, 2.7f, -0.2f)
        };
        foreach (Vector3 m in mobile)
        {
            Line("MobileString", new Vector3(m.x, 3.06f, m.z), m + Vector3.up * 0.1f, 0.01f, silver);
            GameObject s = CrossStar("MobileStar", m, 0.13f, m.z > 0.5f ? pink : gold);
            AddFloat(s, 0.05f, 22f, 0.08f);
        }

        Box("DeskTop", 2.45f, 1.05f, 0.2f, 1.55f, 0.14f, 1.75f, wood);
        Box("DeskPedestal", 2.45f, 0.63f, 0.2f, 1.15f, 0.75f, 1.35f, darkWood);
        Box("SpellBook", 2.35f, 1.17f, 0.1f, 0.65f, 0.08f, 0.82f, pink);
        Star("SpellBookStar", new Vector3(2.35f, 1.225f, 0.1f), 0.2f, 0.02f, gold, Quaternion.Euler(90f, 15f, 0), 5, 0.45f);

        Cylinder("OrbStand", 2.7f, 1.2f, 0.5f, 0.28f, 0.06f, 0.28f, gold);
        GameObject orb = Sphere("CrystalOrb", 2.7f, 1.55f, 0.5f, 0.34f, 0.34f, 0.34f, glow);
        AddFloat(orb, 0.08f, 15f, 0.06f);
        Torus("OrbRing", new Vector3(2.7f, 1.55f, 0.5f), 0.3f, 0.015f, gold, 32, Quaternion.Euler(70f, 0, 20f));

        Vector3 scopeBase = new Vector3(2.0f, 1.0f, -2.2f);
        Line("TelescopeLeg", scopeBase, new Vector3(1.7f, 0.26f, -2.0f), 0.04f, gold);
        Line("TelescopeLeg", scopeBase, new Vector3(2.3f, 0.26f, -2.0f), 0.04f, gold);
        Line("TelescopeLeg", scopeBase, new Vector3(2.0f, 0.26f, -2.6f), 0.04f, gold);
        Line("TelescopeTube", new Vector3(1.97f, 1.1f, -2.15f), new Vector3(2.15f, 1.75f, -2.75f), 0.15f, roofEdge);
        Line("TelescopeBand", new Vector3(2.1f, 1.57f, -2.6f), new Vector3(2.13f, 1.68f, -2.7f), 0.17f, gold);
        Sphere("TelescopeEyepiece", 1.95f, 1.05f, -2.1f, 0.1f, 0.1f, 0.1f, gold);

        Box("BookshelfBack", 0, 1.55f, 2.64f, 2.2f, 2.5f, 0.14f, darkWood);
        Twinkle(Star("BookshelfStar", new Vector3(0, 2.98f, 2.5f), 0.18f, 0.03f, gold, Quaternion.identity, 5, 0.45f), 0.12f);

        for (int row = 0; row < 3; row++)
        {
            Box("BookshelfShelf", 0, 0.65f + row * 0.72f, 2.48f, 2.25f, 0.09f, 0.42f, wood);

            for (int i = 0; i < 7; i++)
            {
                float x = -0.92f + i * 0.29f;

                Box("FairyBook", x, 0.9f + row * 0.72f, 2.43f,
                    0.19f, 0.38f + (i % 2) * 0.12f, 0.25f,
                    (i + row) % 3 == 0 ? pink : ((i + row) % 3 == 1 ? gold : teal));
            }
        }

        Box("FireplaceBody", 3.0f, 0.88f, -1.85f, 0.65f, 1.5f, 1.25f, darkWood);
        Box("FireplaceOpening", 3.0f, 0.72f, -1.18f, 0.42f, 0.78f, 0.08f, roof);
        Sphere("HearthFlame", 3.0f, 0.76f, -1.25f, 0.2f, 0.38f, 0.12f, gold);
        Box("FireplaceMantle", 3.0f, 1.68f, -1.85f, 0.9f, 0.16f, 1.5f, pearl);

        for (int i = 0; i < 2; i++)
        {
            float cz = i == 0 ? -2.3f : -1.4f;
            Cylinder("MantleCandle", 3.0f, 1.82f, cz, 0.07f, 0.14f, 0.07f, pearl);
            Sphere("MantleCandleFlame", 3.0f, 2.0f, cz, 0.06f, 0.1f, 0.06f, gold);
        }
        Star("FireplaceWallStar", new Vector3(3.22f, 2.4f, -1.85f), 0.3f, 0.03f, gold, Quaternion.LookRotation(Vector3.right), 5, 0.45f);

        PointLight("HearthGlow", new Vector3(2.6f, 1.0f, -1.3f), new Color(1f, 0.5f, 0.28f), 2.2f, 4f);

        Line("ChandelierString", new Vector3(0, 3.07f, -0.3f), new Vector3(0, 2.55f, -0.3f), 0.015f, silver);
        GameObject moon = Crescent("ChandelierCrescent", new Vector3(0, 2.25f, -0.3f), 0.4f, 0.08f, gold, Quaternion.identity);
        AddFloat(moon, 0.03f, 0f, 0.03f);
        for (int i = 0; i < 3; i++)
        {
            float cx = -0.3f + i * 0.3f;
            Vector3 top = new Vector3(cx, 2.1f - Mathf.Abs(i - 1) * 0.05f, -0.3f);
            Line("ChandelierStarString", top, top + Vector3.down * (0.25f + i % 2 * 0.1f), 0.01f, silver);
            GameObject s = CrossStar("ChandelierStar", top + Vector3.down * (0.3f + i % 2 * 0.1f), 0.1f, i == 1 ? pink : starWhite);
            AddFloat(s, 0.03f, 25f, 0.08f);
        }

        for (int i = 0; i < 7; i++)
        {
            float x = -2.6f + i * 0.85f;
            Sphere("CeilingFairyLight", x, 2.85f - Mathf.Sin(i / 6f * Mathf.PI) * 0.18f, 2.55f,
                0.1f, 0.1f, 0.1f, i % 2 == 0 ? gold : glow);
        }

        for (int i = 0; i < 14; i++)
        {
            float x = Rand(-2.7f, 2.7f);
            float z = Rand(-2.3f, 2.3f);

            GameObject mote = Sphere("IndoorStardust", x, Rand(1.8f, 2.8f), z, 0.055f, 0.055f, 0.055f, i % 2 == 0 ? gold : starWhite);
            AddFloat(mote, 0.13f, 28f, 0.05f);
        }

        PointLight("InteriorMoonlight", new Vector3(0, 2.65f, 0), new Color(0.66f, 0.72f, 1f), 2.4f, 7f);
    }

    void BuildStarryCeiling()
    {
        const float y = 3.055f;
        Box("StarCeiling", 0, 3.1f, 0, 6.6f, 0.06f, 5.6f, midnight);
        Quaternion down = Quaternion.Euler(-90f, 0, 0);

        Vector2[] dipper =
        {
            new Vector2(-2.6f, 1.9f), new Vector2(-1.9f, 1.6f), new Vector2(-1.3f, 1.7f),
            new Vector2(-0.7f, 1.5f), new Vector2(-0.2f, 1.45f), new Vector2(-0.15f, 0.75f), new Vector2(-0.75f, 0.8f)
        };
        for (int i = 0; i < dipper.Length; i++)
        {
            Vector3 p = new Vector3(dipper[i].x, y, dipper[i].y);
            Star("CeilingConstellationStar", p, 0.1f + (i % 3) * 0.03f, 0.02f, i % 2 == 0 ? starWhite : gold, down, 4, 0.3f);
            if (i < dipper.Length - 1)
                Line("ConstellationLine", p, new Vector3(dipper[i + 1].x, y, dipper[i + 1].y), 0.012f, silver);
        }
        Line("ConstellationLine", new Vector3(dipper[6].x, y, dipper[6].y), new Vector3(dipper[3].x, y, dipper[3].y), 0.012f, silver);

        Vector2[] cass =
        {
            new Vector2(1.2f, -1.8f), new Vector2(1.6f, -1.2f), new Vector2(2.0f, -1.7f),
            new Vector2(2.4f, -1.1f), new Vector2(2.75f, -1.6f)
        };
        for (int i = 0; i < cass.Length; i++)
        {
            Vector3 p = new Vector3(cass[i].x, y, cass[i].y);
            Star("CeilingConstellationStar", p, 0.11f, 0.02f, i % 2 == 0 ? pink : starWhite, down, 4, 0.3f);
            if (i < cass.Length - 1)
                Line("ConstellationLine", p, new Vector3(cass[i + 1].x, y, cass[i + 1].y), 0.012f, silver);
        }

        for (int i = 0; i < 40; i++)
        {
            Twinkle(Star("CeilingDust", new Vector3(Rand(-3.0f, 3.0f), y, Rand(-2.5f, 2.5f)),
                Rand(0.03f, 0.07f), 0.015f, i % 4 == 0 ? gold : starWhite, down, 4, 0.3f), Rand(0.1f, 0.3f));
        }
    }

    void BuildWallStars()
    {
        Material[] mats = { starWhite, gold, silver, pink };

        int placed = 0;
        while (placed < 28)
        {
            float x = Rand(-3.0f, 3.0f), y = Rand(1.0f, 2.95f);
            if (Mathf.Abs(x) < 1.3f && y < 2.95f) continue;
            Twinkle(Star("WallStar", new Vector3(x, y, 2.745f), Rand(0.05f, 0.13f), 0.015f,
                mats[placed % mats.Length], Quaternion.identity, 4 + (placed % 2), 0.35f), 0.15f);
            placed++;
        }

        for (int i = 0; i < 14; i++)
        {
            float y = Rand(1.5f, 2.95f), z = Rand(-2.6f, 2.6f);
            Star("WallStar", new Vector3(-3.265f, y, z), Rand(0.05f, 0.12f), 0.015f, mats[i % mats.Length],
                Quaternion.LookRotation(Vector3.left), 4, 0.35f);
            Star("WallStar", new Vector3(3.265f, y + 0.1f, z), Rand(0.05f, 0.12f), 0.015f, mats[(i + 1) % mats.Length],
                Quaternion.LookRotation(Vector3.right), 4, 0.35f);
        }
    }

    void BuildAtmosphere()
    {
        if (!sparkleParticles) return;

        Sparkles("CottageStardust", new Vector3(0, 2.6f, -0.5f), new Vector3(10f, 4f, 9f),
            new Color(1f, 0.9f, 0.6f, 0.9f), 14f, 0.22f, 7f, 0.25f);
        Sparkles("TowerStardust", new Vector3(2.45f, 6.2f, 1f), new Vector3(1.4f, 1.5f, 1.4f),
            new Color(0.7f, 1f, 1f, 0.9f), 8f, 0.16f, 4f, 0.35f);
        Sparkles("GardenFireflies", new Vector3(0, 0.9f, -6f), new Vector3(10f, 1.6f, 4f),
            new Color(1f, 0.85f, 0.5f, 1f), 6f, 0.14f, 6f, 0.1f);
        Sparkles("InteriorStardust", new Vector3(0, 1.8f, 0), new Vector3(5.8f, 2.4f, 4.8f),
            new Color(1f, 0.95f, 0.8f, 0.8f), 5f, 0.09f, 6f, 0.05f);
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

    static readonly string[] decorOnly =
    {
        "Light", "Star", "Sparkle", "Mote", "Rune", "Dust", "Line", "String", "Blossom", "Wisp", "Drape"
    };

    GameObject Make(PrimitiveType type, string n, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = n;
        go.transform.SetParent(root, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;

        SetMaterial(go, mat);

        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            foreach (string key in decorOnly)
            {
                if (n.Contains(key)) { DestroyImmediate(col); break; }
            }
        }

        return go;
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
    //  COLLIDER HELPERS
    // ------------------------------------------------------------------
    void StripCollider(GameObject go)
    {
        if (go == null) return;
        Collider[] cols = go.GetComponentsInChildren<Collider>(true);
        foreach (Collider c in cols)
            DestroyImmediate(c);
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

        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            if (shader == null)
            {
                Debug.LogError("No compatible shader found for " + n);
                return null;
            }

            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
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