using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Makes the wings flap gently and the sparkles float around a fairy.
public class FairyFlutter : MonoBehaviour
{
    public Transform left, right, orbit;
    float phase;

    void Start()
    {
        phase = Random.value * 10f;   // so the three fairies do not flap in sync
    }

    void Update()
    {
        float t = Time.time + phase;
        float a = 24f + Mathf.Sin(t * 5f) * 9f;   // wing angle in degrees
        if (left != null) left.localRotation = Quaternion.Euler(0f, a, 0f);
        if (right != null) right.localRotation = Quaternion.Euler(0f, -a, 0f);
        if (orbit != null)
        {
            orbit.Rotate(0f, 25f * Time.deltaTime, 0f, Space.Self);
            orbit.localPosition = new Vector3(0f, Mathf.Sin(t * 1.5f) * 0.03f, 0f);
        }
    }
}

// Gives the three fairies an anime look when the game starts.
// It starts itself, so nothing has to be added to the scene.
// The face points to -Z, so the quest scripts still turn the fairies toward the player.
public class FairyStyler : MonoBehaviour
{
    // everything one fairy needs
    class Look
    {
        public Material skin, hair, hair2, torso, leg, shoe;
        public Color eye, hairC, wingC, lipC;
    }

    // A tiny mesh builder: we collect vertices and triangles, then turn them into one Mesh.
    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> t = new List<int>();

        public int Add(Vector3 p, Vector3 nr, Vector2 u)
        {
            v.Add(p); n.Add(nr); uv.Add(u);
            return v.Count - 1;
        }

        // adds a triangle and flips it if it would face the wrong way (so we never fight with winding order)
        public void Tri(int a, int b, int c)
        {
            Vector3 fn = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(fn, n[a] + n[b] + n[c]) < 0f) { int x = b; b = c; c = x; }
            t.Add(a); t.Add(b); t.Add(c);
        }

        // a grid of points (rows x cols) becomes a smooth surface. wrap = the columns go around in a circle
        public void Grid(Vector3[,] p, Vector3[,] nr, bool wrap, Vector2[,] uvs = null)
        {
            int rows = p.GetLength(0), cols = p.GetLength(1);
            int[,] id = new int[rows, cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    id[i, j] = Add(p[i, j], nr[i, j], uvs != null ? uvs[i, j] : Vector2.zero);
            int jm = wrap ? cols : cols - 1;
            for (int i = 0; i < rows - 1; i++)
                for (int j = 0; j < jm; j++)
                {
                    int j2 = (j + 1) % cols;
                    int a = id[i, j], b = id[i, j2], c = id[i + 1, j], d = id[i + 1, j2];
                    Tri(a, b, c);
                    Tri(b, d, c);
                }
        }
    }

    // The head and the hair are ellipsoids. We use their size to place the face and hair on the surface.
    static readonly Vector3 HeadC = new Vector3(0f, 0.38f, 0f);
    static readonly Vector3 HeadR = new Vector3(0.18f, 0.175f, 0.17f);
    static readonly Vector3 HairC = new Vector3(0f, 0.4f, 0.03f);
    static readonly Vector3 HairR = new Vector3(0.2f, 0.2f, 0.195f);

    Material baseMat;
    Dictionary<string, Material> cache = new Dictionary<string, Material>();

    // ---------- startup ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindFirstObjectByType<FairyStyler>() != null) return;
        GameObject go = new GameObject("FairyStyler");
        DontDestroyOnLoad(go);
        go.AddComponent<FairyStyler>();
    }

    void Awake()
    {
        // borrow the default material so it also works in builds
        GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        baseMat = tmp.GetComponent<Renderer>().sharedMaterial;
        tmp.SetActive(false);
        Destroy(tmp);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        StartCoroutine(StyleWhenReady());
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        StartCoroutine(StyleWhenReady());
    }

    // waits a few frames (the gardener fairy is created when the game starts), then restyles each fairy once
    IEnumerator StyleWhenReady()
    {
        bool potion = false, explorer = false, gardener = false;
        for (int frame = 0; frame < 600 && !(potion && explorer && gardener); frame++)
        {
            yield return null;
            if (frame < 3) continue;
            if (!potion) potion = Restyle("PotionFairy", Potion);
            if (!explorer) explorer = Restyle("ExplorerFairy", Explorer);
            if (!gardener) gardener = Restyle("GardenerFairy", Gardener);
        }
    }

    bool Restyle(string objName, System.Action<Transform> build)
    {
        GameObject go = GameObject.Find(objName);
        if (go == null) return false;

        Transform fairy = go.transform;
        if (fairy.Find("FairyLook") != null) return true;   // already done

        // remove the old look, keep the root (collider + quest script) and the gardener's glow light
        for (int i = fairy.childCount - 1; i >= 0; i--)
        {
            Transform c = fairy.GetChild(i);
            if (c.name == "Glow") continue;
            Destroy(c.gameObject);
        }

        Transform look = new GameObject("FairyLook").transform;
        look.SetParent(fairy, false);
        build(look);
        return true;
    }

    // =====================================================
    //  GARDENER: pink, flower crown, chestnut wavy hair
    // =====================================================

    void Gardener(Transform r)
    {
        Look L = MakeLook("#F8E4DA", "#8A5330", "#6FB36A", "#F4B3C7", "#DDF7E6");
        Material cream = Mat(Hex("#FFF4EC"));
        Material petalPink = Mat(Hex("#F7C6D5"));
        Material rose = Mat(Hex("#E8779F"));
        Material pinkFlower = Mat(Hex("#FF9EC4"));
        Material white = Mat(Hex("#FFFFFF"));
        Material peach = Mat(Hex("#FFC9A8"));
        Material green = Mat(Hex("#5FA56A"));
        Material leaf = Mat(Hex("#7CC686"));
        Material gold = Glow(Hex("#FFD36B"), 0.8f);
        L.leg = cream;
        L.shoe = rose;

        Base(r, L);
        Hair(r, L, -0.3f, 0.03f, 9, false);

        // collar, puff sleeves, cuffs
        Band(r, cream, 0.172f, 0.068f, 0.03f, 0.85f);
        foreach (float s in new[] { -1f, 1f })
        {
            Part("PuffSleeve", PrimitiveType.Sphere, r, new Vector3(s * 0.115f, 0.125f, 0f), new Vector3(0.085f, 0.075f, 0.085f), cream);
            Part("Cuff", PrimitiveType.Sphere, r, new Vector3(s * 0.14f, -0.055f, -0.04f), new Vector3(0.05f, 0.025f, 0.05f), cream);
        }

        // green lacing on the bodice
        for (int k = 0; k < 3; k++)
        {
            float y = 0.09f - k * 0.04f;
            Cord(r, green, new Vector3(-0.03f, y, -0.078f), new Vector3(0.03f, y - 0.025f, -0.078f), 0.008f);
            Cord(r, green, new Vector3(0.03f, y, -0.078f), new Vector3(-0.03f, y - 0.025f, -0.078f), 0.008f);
        }

        // sash with a bow at the back
        Band(r, rose, -0.045f, 0.088f, 0.04f, 0.8f);
        Part("BowL", PrimitiveType.Sphere, r, new Vector3(-0.04f, -0.045f, 0.088f), new Vector3(0.07f, 0.045f, 0.02f), rose, new Vector3(0f, 0f, 20f));
        Part("BowR", PrimitiveType.Sphere, r, new Vector3(0.04f, -0.045f, 0.088f), new Vector3(0.07f, 0.045f, 0.02f), rose, new Vector3(0f, 0f, -20f));

        // layered petal skirt
        Skirt(r, cream, -0.05f, 0.082f, 0.3f, 0.17f, 14, 0f, 0.035f);
        Skirt(r, petalPink, -0.045f, 0.086f, 0.24f, 0.17f, 12, 15f, 0.035f);
        Skirt(r, leaf, -0.04f, 0.09f, 0.16f, 0.15f, 7, 30f, 0.03f);

        // flower crown over the hair
        Material[] flowers = { pinkFlower, white, peach };
        for (int k = 0; k < 9; k++)
        {
            float lon = -120f + k * 30f;
            Vector3 pos = Hr(lon, 64f, 0.15f);
            Flower(r, pos, pos - HairC, 0.07f, 5, flowers[k % 3], gold);
            Part("CrownLeaf", PrimitiveType.Sphere, r, Hr(lon + 15f, 62f, 0.13f), new Vector3(0.05f, 0.02f, 0.03f), leaf, new Vector3(0f, -(lon + 15f), 0f));
        }

        // shoe bows
        foreach (float s in new[] { -1f, 1f })
            Part("ShoeBow", PrimitiveType.Sphere, r, new Vector3(s * 0.05f, -0.65f, -0.09f), new Vector3(0.045f, 0.03f, 0.02f), rose);
    }

    // =====================================================
    //  EXPLORER: cosy and mysterious, long dark hair
    // =====================================================

    void Explorer(Transform r)
    {
        Look L = MakeLook("#F4E0D4", "#2A1A14", "#3FA7A0", "#2D4A3E", "#BFEFF0");
        Material cream = Mat(Hex("#F3E7D3"));
        Material teal = Mat(Hex("#1F5A56"));
        Material moss = Mat(Hex("#3C6B4A"));
        Material tulle = Mat(Hex("#E7DCC4"));
        Material leather = Mat(Hex("#6B4423"));
        Material tan = Mat(Hex("#C9A66B"));
        Material bag = Mat(Hex("#8A5A33"));
        Material brass = Glow(Hex("#E0B040"), 0.5f);
        Material glass = Glow(Hex("#8FE8E4"), 0.8f);
        Material pearl = Mat(Hex("#F5E6DC"));
        Material shellPink = Mat(Hex("#F5C9C0"));
        Material map = Mat(Hex("#EFE2BE"));
        Material ribbon = Mat(Hex("#B84A5A"));
        //Material feather = Mat(Hex("#C9B79C"));
        L.leg = Mat(Hex("#3A2A22"));
        L.shoe = Mat(Hex("#4B2F20"));

        Base(r, L);
        Hair(r, L, -0.48f, 0.012f, 9, true);

        // braid on her left side (a lock with bumps), tie and shell
        Vector3[] bc = { H(-66f, 48f, 0.12f), new Vector3(-0.2f, 0.33f, -0.07f), new Vector3(-0.205f, 0.17f, -0.075f), new Vector3(-0.2f, 0.0f, -0.06f), new Vector3(-0.195f, -0.1f, -0.05f) };
        MB braid = new MB();
        Tube(braid, bc, 40, 8,
             t => 0.03f * (1f + 0.3f * Mathf.Sin(t * 60f)) * Mathf.Pow(1f - t, 0.35f),
             t => 0.027f * (1f + 0.3f * Mathf.Sin(t * 60f)) * Mathf.Pow(1f - t, 0.35f),
             new Vector3(-0.8f, 0f, -0.6f));
        MeshObj("Braid", r, braid, L.hair);
        Part("BraidTie", PrimitiveType.Sphere, r, new Vector3(-0.197f, -0.075f, -0.052f), Vector3.one * 0.032f, ribbon);
        Shell(r, new Vector3(-0.2f, -0.12f, -0.05f), 0.06f, pearl, shellPink);

        // shell and feather clip on the right
        Vector3 clip = Hr(72f, 40f, 0.1f);
        Shell(r, clip, 0.08f, pearl, shellPink);
       // Cord(r, feather, clip + new Vector3(0.01f, 0.03f, 0f), clip + new Vector3(0.05f, 0.14f, 0.02f), 0.02f);

        // blouse collar, puff sleeves, bracers
        Band(r, cream, 0.172f, 0.07f, 0.032f, 0.85f);
        foreach (float s in new[] { -1f, 1f })
        {
            Part("PuffSleeve", PrimitiveType.Sphere, r, new Vector3(s * 0.115f, 0.125f, 0f), new Vector3(0.08f, 0.075f, 0.08f), cream);
            TubeObj(r, cream, new[] { new Vector3(s * 0.12f, 0.1f, -0.005f), new Vector3(s * 0.13f, 0.04f, -0.015f) }, 0.04f, 0.036f);
            TubeObj(r, leather, new[] { new Vector3(s * 0.134f, -0.025f, -0.03f), new Vector3(s * 0.14f, -0.07f, -0.045f) }, 0.032f, 0.03f);
        }

        // corset cords
        for (int k = 0; k < 3; k++)
        {
            float y = 0.09f - k * 0.04f;
            Cord(r, tan, new Vector3(-0.03f, y, -0.078f), new Vector3(0.03f, y - 0.025f, -0.078f), 0.007f);
            Cord(r, tan, new Vector3(0.03f, y, -0.078f), new Vector3(-0.03f, y - 0.025f, -0.078f), 0.007f);
        }

        // belt, buckle, layered skirt
        Band(r, leather, -0.045f, 0.088f, 0.04f, 0.8f);
        Part("Buckle", PrimitiveType.Cube, r, new Vector3(0f, -0.045f, -0.074f), new Vector3(0.035f, 0.035f, 0.01f), brass);
        Skirt(r, tulle, -0.05f, 0.082f, 0.3f, 0.17f, 12, 0f, 0.035f);
        Skirt(r, teal, -0.045f, 0.086f, 0.25f, 0.17f, 10, 18f, 0.035f);
        Skirt(r, moss, -0.04f, 0.09f, 0.17f, 0.15f, 8, 9f, 0.03f);

        // satchel strap, satchel, rolled map
        Cord(r, leather, new Vector3(0.07f, 0.16f, -0.05f), new Vector3(-0.07f, -0.03f, -0.07f), 0.016f);
        Cord(r, leather, new Vector3(-0.07f, -0.03f, -0.07f), new Vector3(-0.2f, -0.17f, -0.03f), 0.016f);
        Part("Satchel", PrimitiveType.Cube, r, new Vector3(-0.21f, -0.19f, -0.01f), new Vector3(0.085f, 0.1f, 0.055f), bag);
        Part("SatchelFlap", PrimitiveType.Cube, r, new Vector3(-0.21f, -0.16f, -0.04f), new Vector3(0.085f, 0.045f, 0.012f), leather);
        Part("Clasp", PrimitiveType.Sphere, r, new Vector3(-0.21f, -0.17f, -0.048f), Vector3.one * 0.018f, brass);
        Part("MapRoll", PrimitiveType.Cylinder, r, new Vector3(-0.25f, -0.13f, -0.03f), new Vector3(0.035f, 0.065f, 0.035f), map, new Vector3(0f, 0f, 25f));
        Part("MapTie", PrimitiveType.Cylinder, r, new Vector3(-0.25f, -0.13f, -0.03f), new Vector3(0.04f, 0.01f, 0.04f), ribbon, new Vector3(0f, 0f, 25f));

        // pearl choker and compass pendant
        Band(r, pearl, 0.2f, 0.036f, 0.016f, 1f);
        Cord(r, brass, new Vector3(-0.045f, 0.19f, -0.04f), new Vector3(0f, 0.1f, -0.082f), 0.006f);
        Cord(r, brass, new Vector3(0.045f, 0.19f, -0.04f), new Vector3(0f, 0.1f, -0.082f), 0.006f);
        Part("Compass", PrimitiveType.Cylinder, r, new Vector3(0f, 0.095f, -0.084f), new Vector3(0.045f, 0.008f, 0.045f), brass, new Vector3(90f, 0f, 0f));
        Part("CompassGlass", PrimitiveType.Cylinder, r, new Vector3(0f, 0.095f, -0.092f), new Vector3(0.034f, 0.004f, 0.034f), glass, new Vector3(90f, 0f, 0f));

        // knee-high boots with fold-over cuffs
        foreach (float s in new[] { -1f, 1f })
        {
            TubeObj(r, L.shoe, new[] { new Vector3(s * 0.05f, -0.64f, 0f), new Vector3(s * 0.05f, -0.46f, -0.005f) }, 0.04f, 0.036f);
            Part("BootCuff", PrimitiveType.Sphere, r, new Vector3(s * 0.05f, -0.46f, -0.005f), new Vector3(0.09f, 0.03f, 0.09f), cream);
        }
    }

    // =====================================================
    //  POTION KEEPER: charcoal and blood red, dark red hair
    // =====================================================

    void Potion(Transform r)
    {
        Look L = MakeLook("#F7E3DA", "#7A1224", "#C23A55", "#B0152B", "#F0B8C8");
        Material charcoal = Mat(Hex("#34343C"));
        Material charcoalLight = Mat(Hex("#46464F"));
        Material red = Mat(Hex("#B0152B"));
        Material darkRed = Mat(Hex("#8E1224"));
        Material silver = Glow(Hex("#C8CCD6"), 0.35f);
        Material black = Mat(Hex("#141216"));
        Material gem = Glow(Hex("#FF3B5C"), 1.3f);
        Material vialTeal = Glow(Hex("#5DE0D6"), 1.2f);
        Material vialViolet = Glow(Hex("#B77CFF"), 1.2f);
        Material cork = Mat(Hex("#8A5A33"));
        Material leaf = Mat(Hex("#3F5E3A"));
        L.leg = Mat(Hex("#1E1B22"));
        L.shoe = Mat(Hex("#17151B"));

        Base(r, L);
        Hair(r, L, -0.34f, 0.045f, 9, false);

        // red rose clip on the left side
        Vector3 rosePos = Hr(-78f, 36f, 0.12f);
        Part("RoseLeaf", PrimitiveType.Sphere, r, rosePos + new Vector3(0f, -0.055f, -0.01f), new Vector3(0.065f, 0.022f, 0.02f), leaf, new Vector3(0f, 0f, -35f));
        Flower(r, rosePos, rosePos - HairC, 0.085f, 6, red, darkRed);

        // charcoal collar, sleeves and shoulder pads, red lacing
        Band(r, charcoal, 0.172f, 0.07f, 0.034f, 0.85f);
        foreach (float s in new[] { -1f, 1f })
        {
            TubeObj(r, charcoal, new[] { new Vector3(s * 0.1f, 0.14f, 0f), new Vector3(s * 0.13f, 0.04f, -0.015f), new Vector3(s * 0.138f, -0.04f, -0.035f) }, 0.04f, 0.032f);
            Part("Shoulder", PrimitiveType.Sphere, r, new Vector3(s * 0.108f, 0.15f, 0f), new Vector3(0.085f, 0.06f, 0.085f), charcoal);
            for (int k = 0; k < 3; k++)
                Part("Stud", PrimitiveType.Sphere, r, new Vector3(s * (0.09f + k * 0.015f), 0.18f - k * 0.006f, -0.005f), Vector3.one * 0.011f, silver);
            Part("RedCuff", PrimitiveType.Sphere, r, new Vector3(s * 0.14f, -0.055f, -0.04f), new Vector3(0.05f, 0.022f, 0.05f), red);
            Part("Lapel", PrimitiveType.Cube, r, new Vector3(s * 0.065f, 0.12f, -0.07f), new Vector3(0.035f, 0.1f, 0.01f), charcoalLight, new Vector3(0f, -s * 18f, -s * 12f));
        }
        for (int k = 0; k < 3; k++)
        {
            float y = 0.08f - k * 0.04f;
            Cord(r, black, new Vector3(-0.03f, y, -0.078f), new Vector3(0.03f, y - 0.025f, -0.078f), 0.007f);
            Cord(r, black, new Vector3(0.03f, y, -0.078f), new Vector3(-0.03f, y - 0.025f, -0.078f), 0.007f);
        }

        // layered skirt: blood red underneath, charcoal on top
        Skirt(r, darkRed, -0.05f, 0.082f, 0.32f, 0.17f, 12, 15f, 0.035f);
        Skirt(r, charcoal, -0.045f, 0.086f, 0.25f, 0.17f, 12, 0f, 0.035f);

        // chain belt and three potion vials
        Band(r, silver, -0.05f, 0.088f, 0.014f, 0.8f);
        Vector3[] vialSpots = { new Vector3(-0.045f, -0.1f, -0.1f), new Vector3(-0.1f, -0.105f, -0.08f), new Vector3(-0.14f, -0.11f, -0.045f) };
        Material[] vials = { gem, vialTeal, vialViolet };
        for (int k = 0; k < 3; k++)
        {
            Part("Vial", PrimitiveType.Capsule, r, vialSpots[k], new Vector3(0.03f, 0.04f, 0.03f), vials[k]);
            Part("VialCork", PrimitiveType.Sphere, r, vialSpots[k] + Vector3.up * 0.045f, Vector3.one * 0.016f, cork);
        }

        // black choker with a gem, gear pendant
        Band(r, black, 0.2f, 0.036f, 0.016f, 1f);
        Part("ChokerGem", PrimitiveType.Sphere, r, new Vector3(0f, 0.2f, -0.04f), Vector3.one * 0.02f, gem);
        Cord(r, silver, new Vector3(-0.045f, 0.19f, -0.04f), new Vector3(0f, 0.1f, -0.082f), 0.006f);
        Cord(r, silver, new Vector3(0.045f, 0.19f, -0.04f), new Vector3(0f, 0.1f, -0.082f), 0.006f);
        Gear(r, new Vector3(0f, 0.095f, -0.086f), 0.05f, silver);
        Part("GearGem", PrimitiveType.Sphere, r, new Vector3(0f, 0.095f, -0.094f), Vector3.one * 0.014f, gem);

        // ankle boots with red laces
        foreach (float s in new[] { -1f, 1f })
        {
            TubeObj(r, L.shoe, new[] { new Vector3(s * 0.05f, -0.64f, 0f), new Vector3(s * 0.05f, -0.52f, -0.005f) }, 0.042f, 0.038f);
            for (int k = 0; k < 3; k++)
                Part("BootLace", PrimitiveType.Sphere, r, new Vector3(s * 0.05f, -0.55f - k * 0.03f, -0.036f), Vector3.one * 0.014f, red);
        }
    }

    // =====================================================
    //  SHARED BODY AND FACE
    // =====================================================

    void Base(Transform r, Look L)
    {
        // head: an egg shape with a softer chin
        HeadMesh(r, L.skin);

        // the painted anime face (eyes, brows, blush, smile)
        Color brow = Color.Lerp(L.hairC, Color.black, 0.25f);
        FacePatch(r, FaceTexture(L.eye, brow, L.lipC));

        // neck
        TubeObj(r, L.skin, new[] { new Vector3(0f, 0.26f, 0f), new Vector3(0f, 0.14f, 0f) }, 0.03f, 0.034f);

        // bodice (a smooth shape that is spun around the middle)
        LatheObj(r, L.torso, new[] { new Vector2(0.05f, 0.18f), new Vector2(0.085f, 0.15f), new Vector2(0.092f, 0.1f), new Vector2(0.078f, 0.02f), new Vector2(0.07f, -0.04f), new Vector2(0.082f, -0.075f) }, 28, 0.8f, 0, 0f, 0f);

        foreach (float s in new[] { -1f, 1f })
        {
            // pointed elf ears (flat leaf shapes)
            Vector3 eb = H(s * 88f, -2f, -0.05f);
            MB ear = new MB();
            Tube(ear, new[] { eb, eb + new Vector3(s * 0.05f, 0.035f, 0.005f), eb + new Vector3(s * 0.088f, 0.108f, 0.01f) }, 8, 6,
                 t => 0.03f * Mathf.Pow(1f - t, 0.7f), t => 0.008f, new Vector3(0f, 0f, -1f));
            MeshObj("Ear", r, ear, L.skin);

            // arms and hands
            TubeObj(r, L.skin, new[] { new Vector3(s * 0.1f, 0.14f, 0f), new Vector3(s * 0.13f, 0.04f, -0.015f), new Vector3(s * 0.14f, -0.07f, -0.045f) }, 0.026f, 0.019f);
            Part("Hand", PrimitiveType.Sphere, r, new Vector3(s * 0.142f, -0.1f, -0.05f), new Vector3(0.045f, 0.055f, 0.04f), L.skin);

            // legs and shoes
            TubeObj(r, L.leg, new[] { new Vector3(s * 0.045f, -0.15f, 0f), new Vector3(s * 0.05f, -0.4f, -0.005f), new Vector3(s * 0.05f, -0.64f, 0f) }, 0.032f, 0.022f);
            Part("Shoe", PrimitiveType.Sphere, r, new Vector3(s * 0.05f, -0.665f, -0.025f), new Vector3(0.075f, 0.05f, 0.13f), L.shoe);
        }

        Wings(r, L);
    }

    // ---------- head and face ----------

    void HeadMesh(Transform r, Material skin)
    {
        MB mb = new MB();
        int rows = 25, cols = 36;
        Vector3[,] P = new Vector3[rows, cols];
        Vector3[,] N = new Vector3[rows, cols];
        for (int i = 0; i < rows; i++)
        {
            float lat = Mathf.Lerp(-90f, 90f, i / (rows - 1f));
            for (int j = 0; j < cols; j++)
            {
                float lon = j * 360f / cols;
                P[i, j] = H(lon, lat, 0f);
                N[i, j] = EllNormal(P[i, j], HeadC, HeadR);
            }
        }
        mb.Grid(P, N, true);
        MeshObj("Head", r, mb, skin);
    }

    // a curved patch lying on the face. The texture is painted by FaceTexture()
    void FacePatch(Transform r, Texture2D tex)
    {
        MB mb = new MB();
        int rows = 16, cols = 28;
        Vector3[,] P = new Vector3[rows, cols];
        Vector3[,] N = new Vector3[rows, cols];
        Vector2[,] U = new Vector2[rows, cols];
        for (int i = 0; i < rows; i++)
        {
            float fv = i / (rows - 1f);
            float lat = Mathf.Lerp(-40f, 34f, fv);
            for (int j = 0; j < cols; j++)
            {
                float fu = j / (cols - 1f);
                float lon = Mathf.Lerp(-50f, 50f, fu);
                P[i, j] = H(lon, lat, 0.025f);
                N[i, j] = EllNormal(P[i, j], HeadC, HeadR);
                U[i, j] = new Vector2(fu, fv);
            }
        }
        mb.Grid(P, N, false, U);
        MeshObj("Face", r, mb, SpriteMat(tex));
    }

    // Paints the face into a texture, pixel by pixel. x = angle around the head, y = angle up/down.
    static Texture2D FaceTexture(Color eye, Color brow, Color lip)
    {
        const int W = 512, Ht = 384;
        Color[] px = new Color[W * Ht];

        Color eyeDark = new Color(eye.r * 0.3f, eye.g * 0.3f, eye.b * 0.35f, 1f);
        Color eyeLight = Color.Lerp(eye, Color.white, 0.55f); eyeLight.a = 1f;
        eye.a = 1f; brow.a = 1f; lip.a = 1f;
        Color lash = new Color(0.13f, 0.07f, 0.1f, 1f);
        Color pupil = new Color(0.07f, 0.03f, 0.08f, 1f);
        Color blush = new Color(1f, 0.55f, 0.6f, 1f);
        Color noseC = new Color(0.8f, 0.5f, 0.5f, 1f);
        Color lowLash = new Color(0.3f, 0.15f, 0.18f, 1f);

        float cx = 21.5f, cy = -1.5f, ex = 11.5f, ey = 17.5f;   // eye centre and size in degrees

        for (int y = 0; y < Ht; y++)
        {
            float lat = Mathf.Lerp(-40f, 34f, (y + 0.5f) / Ht);
            for (int x = 0; x < W; x++)
            {
                float lon = Mathf.Lerp(-50f, 50f, (x + 0.5f) / W);
                float ax = Mathf.Abs(lon);   // both sides are mirrored
                Color c = new Color(0.97f, 0.7f, 0.72f, 0f);

                // blush
                float bx = (ax - 33f) / 9f, by = (lat + 13f) / 4.5f;
                float bd = bx * bx + by * by;
                if (bd < 1f) Over(ref c, blush, 0.4f * (1f - bd));

                // tiny nose
                float nx = lon / 2f, ny = (lat + 12.5f) / 1.1f;
                float nd = nx * nx + ny * ny;
                if (nd < 1f) Over(ref c, noseC, 0.5f * (1f - nd));

                // little smile
                if (ax < 8f)
                {
                    float y0 = -29f + 0.045f * lon * lon;
                    float th = 0.6f * (1f - ax * ax / 64f) + 0.1f;
                    Over(ref c, lip, Sm(th, th * 0.4f, Mathf.Abs(lat - y0)));
                }

                // arched eyebrow
                float bt = (ax - cx) / 12f;
                if (Mathf.Abs(bt) < 1f)
                {
                    float yb = 27.5f + 1.3f * (1f - bt * bt) - 1.2f * bt;
                    float th = 0.9f * Mathf.Sqrt(1f - bt * bt) + 0.15f;
                    Over(ref c, brow, Sm(th, th * 0.5f, Mathf.Abs(lat - yb)));
                }

                // the big anime eye
                float dx = ax - cx, dy = lat - cy;
                float ry = dy > 0f ? ey : ey * 0.82f;
                float nxx = dx / ex, nyy = dy / ry;
                float r = Mathf.Sqrt(nxx * nxx + nyy * nyy);
                if (r < 1.4f)
                {
                    if (r < 1.02f)
                    {
                        // iris: dark on top, bright at the bottom
                        float g = (nyy + 1f) * 0.5f;
                        Color ic = g > 0.5f ? Color.Lerp(eye, eyeDark, (g - 0.5f) * 2f * 0.9f)
                                            : Color.Lerp(eye, eyeLight, (0.5f - g) * 2f * 0.85f);
                        ic.a = 1f;
                        if (r > 0.8f) ic = Color.Lerp(ic, eyeDark, (r - 0.8f) / 0.2f * 0.5f);
                        float inside = Sm(1f, 0.93f, r);
                        Over(ref c, ic, inside);

                        // tall oval pupil
                        float pxn = dx / (0.36f * ex), pyn = (dy + 1f) / (0.5f * ey);
                        float pr = Mathf.Sqrt(pxn * pxn + pyn * pyn);
                        Over(ref c, pupil, Sm(1f, 0.8f, pr) * inside);

                        // two shiny highlights
                        float h1 = Mathf.Sqrt((dx + 3.6f) * (dx + 3.6f) + (dy - 6.5f) * (dy - 6.5f));
                        Over(ref c, Color.white, Sm(3.4f, 2.4f, h1));
                        float h2 = Mathf.Sqrt((dx - 3.8f) * (dx - 3.8f) + (dy + 7f) * (dy + 7f));
                        Over(ref c, Color.white, 0.9f * Sm(1.8f, 1.1f, h2));
                    }

                    // thick upper lash
                    if (r > 0.9f && nyy > -0.3f)
                    {
                        float outer = 1.07f + 0.1f * Mathf.Max(0f, nyy);
                        float a = Sm(0.93f, 1f, r) * Sm(outer + 0.05f, outer, r) * Sm(-0.3f, 0f, nyy);
                        Over(ref c, lash, a);
                    }

                    // thin lower lash line
                    if (nyy < 0f && r > 0.97f && r < 1.05f)
                        Over(ref c, lowLash, 0.5f * Sm(0.97f, 1f, r) * Sm(1.05f, 1.02f, r));

                    // flick at the outer corner
                    float tt;
                    float sd = SegDist(dx, dy, 10.5f, 3f, 15.5f, 8.5f, out tt);
                    float fth = 1.1f * (1f - tt) + 0.1f;
                    Over(ref c, lash, Sm(fth, fth * 0.5f, sd));
                }

                px[y * W + x] = c;
            }
        }

        Texture2D tex = new Texture2D(W, Ht, TextureFormat.RGBA32, true);
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 4;
        tex.Apply(true);
        return tex;
    }

    static float Sm(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    // paints colour "s" on top of "d" with strength "a"
    static void Over(ref Color d, Color s, float a)
    {
        a = Mathf.Clamp01(a) * s.a;
        if (a <= 0.001f) return;
        float oa = a + d.a * (1f - a);
        d = new Color((s.r * a + d.r * d.a * (1f - a)) / oa,
                      (s.g * a + d.g * d.a * (1f - a)) / oa,
                      (s.b * a + d.b * d.a * (1f - a)) / oa, oa);
    }

    // distance from a point to a line segment (used for the lash flick)
    static float SegDist(float px, float py, float ax, float ay, float bx, float by, out float t)
    {
        float dx = bx - ax, dy = by - ay;
        t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
        float cx = ax + dx * t - px, cy = ay + dy * t - py;
        return Mathf.Sqrt(cx * cx + cy * cy);
    }

    // ---------- hair ----------

    void Hair(Transform r, Look L, float bottom, float wave, int count, bool skipLeftSideLock)
    {
        MB h1 = new MB();   // main colour
        MB h2 = new MB();   // lighter locks for depth
        HairCap(h1);
        Bangs(h1, h2);
        SideLocks(h1, h2, skipLeftSideLock);
        BackHair(h1, h2, bottom, wave, count);
        MeshObj("Hair", r, h1, L.hair);
        MeshObj("HairLight", r, h2, L.hair2);
    }

    // the hair "helmet": covers the top and back of the head, leaves the face and ears free
    void HairCap(MB mb)
    {
        int rows = 14, cols = 36;
        Vector3[,] P = new Vector3[rows, cols];
        Vector3[,] N = new Vector3[rows, cols];
        for (int j = 0; j < cols; j++)
        {
            float lon = j * 360f / cols;
            float d = Mathf.Abs(Mathf.DeltaAngle(lon, 180f));   // 0 = back of the head, 180 = front
            float lower = Mathf.Lerp(-50f, 42f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 125f, d)));
            for (int i = 0; i < rows; i++)
            {
                float lat = Mathf.Lerp(lower, 90f, i / (rows - 1f));
                P[i, j] = Hr(lon, lat, 0f);
                N[i, j] = EllNormal(P[i, j], HairC, HairR);
            }
        }
        mb.Grid(P, N, true);
    }

    // swoopy fringe with pointed tips
    void Bangs(MB h1, MB h2)
    {
        for (int k = 0; k < 7; k++)
        {
            float lonEnd = -46f + k * (92f / 6f);
            float lonStart = lonEnd * 0.3f;
            float tip = 34f + ((k % 2 == 0) ? 0f : -5f);
            Vector3[] c =
            {
                H(lonStart, 82f, 0.13f),
                H(Mathf.Lerp(lonStart, lonEnd, 0.5f), 62f, 0.13f),
                H(Mathf.Lerp(lonStart, lonEnd, 0.85f), 48f, 0.11f),
                H(lonEnd, tip, 0.09f)
            };
            Vector3 facing = (c[1] - HeadC).normalized;
            HairLock(k % 3 == 1 ? h2 : h1, c, 0.042f, 0.012f, facing, 10);
        }
    }

    // locks that frame the face and fall over the shoulders (they stay beside the ears)
    void SideLocks(MB h1, MB h2, bool skipLeft)
    {
        foreach (float s in new[] { -1f, 1f })
        {
            if (skipLeft && s < 0f) continue;
            Vector3[] c =
            {
                H(s * 72f, 52f, 0.12f),
                new Vector3(s * 0.2f, 0.4f, -0.065f),
                new Vector3(s * 0.215f, 0.27f, -0.085f),
                new Vector3(s * 0.205f, 0.14f, -0.08f),
                new Vector3(s * 0.19f, 0.04f, -0.06f)
            };
            HairLock(h1, c, 0.05f, 0.016f, new Vector3(s * 0.5f, 0f, -0.85f), 14);
        }
    }

    // long locks flowing down the back, in two shades
    void BackHair(MB h1, MB h2, float bottom, float wave, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float u = i / (count - 1f) * 2f - 1f;
            float lon = 180f + u * 70f;
            float low = bottom + ((i % 2 == 0) ? 0f : 0.06f);
            float w1 = Mathf.Sin(i * 1.7f) * wave;
            float w2 = Mathf.Sin(i * 1.3f + 1f) * wave;
            Vector3[] c =
            {
                Hr(lon, 64f, -0.02f),
                new Vector3(u * 0.19f, 0.36f, 0.2f),
                new Vector3(u * 0.21f + w1, 0.15f, 0.15f),
                new Vector3(u * 0.22f - w2, low * 0.45f, 0.13f),
                new Vector3(u * 0.2f + w1, low, 0.12f)
            };
            HairLock(i % 3 == 1 ? h2 : h1, c, 0.075f, 0.02f, new Vector3(0f, 0f, 1f), 16);
        }
    }

    // a flat, curved lock that ends in a point
    void HairLock(MB mb, Vector3[] ctrl, float w, float th, Vector3 facing, int samples)
    {
        Tube(mb, ctrl, samples, 8, t => w * LockShape(t), t => th * Mathf.Max(0.25f, LockShape(t)), facing);
    }

    static float LockShape(float t)
    {
        return Mathf.Pow(1f - t, 0.6f) * (0.6f + 0.4f * Mathf.Clamp01(t * 6f));
    }

    // ---------- wings and sparkles ----------

    void Wings(Transform r, Look L)
    {
        FairyFlutter fl = r.gameObject.AddComponent<FairyFlutter>();
        Material wm = SpriteMat(WingTexture(L.wingC));

        foreach (float s in new[] { -1f, 1f })
        {
            // the pivot sits at the wing root, so the wing swings around it
            Transform piv = new GameObject("WingPivot").transform;
            piv.SetParent(r, false);
            piv.localPosition = new Vector3(s * 0.05f, 0.13f, 0.2f);
            piv.localRotation = Quaternion.Euler(0f, -s * 24f, 0f);
            if (s < 0f) fl.left = piv; else fl.right = piv;

            const float WW = 0.56f, HH = 0.66f, rx = 0.03f, ry = 0.22f;
            MB mb = new MB();
            Vector3 nn = new Vector3(0f, 0f, -1f);
            int a = mb.Add(new Vector3(s * (0f - rx), 0f - ry, 0f), nn, new Vector2(0f, 0f));
            int b = mb.Add(new Vector3(s * (WW - rx), 0f - ry, 0f), nn, new Vector2(1f, 0f));
            int c = mb.Add(new Vector3(s * (WW - rx), HH - ry, 0f), nn, new Vector2(1f, 1f));
            int d = mb.Add(new Vector3(s * (0f - rx), HH - ry, 0f), nn, new Vector2(0f, 1f));
            mb.Tri(a, b, c);
            mb.Tri(a, c, d);
            MeshObj("Wing", piv, mb, wm);
        }

        // sparkles that slowly circle the fairy
        Transform orbit = new GameObject("Sparkles").transform;
        orbit.SetParent(r, false);
        fl.orbit = orbit;
        Material sp = Glow(Color.Lerp(L.wingC, Color.white, 0.8f), 1.6f);
        for (int k = 0; k < 9; k++)
        {
            float a = k * 40f * Mathf.Deg2Rad;
            float rad = 0.4f + (k % 3) * 0.06f;
            Part("Twinkle", PrimitiveType.Sphere, orbit, new Vector3(Mathf.Sin(a) * rad, -0.3f + k * 0.11f, Mathf.Cos(a) * rad),
                 Vector3.one * (0.012f + (k % 2) * 0.01f), sp);
        }
    }

    // Paints one translucent wing: two lobes, radiating veins and a glowing edge
    static Texture2D WingTexture(Color wing)
    {
        const int S = 256;
        const float WW = 0.56f, HH = 0.66f, rx = 0.03f, ry = 0.22f;
        Color[] px = new Color[S * S];
        Color pale = Color.Lerp(wing, Color.white, 0.65f);
        Color tint = Color.Lerp(wing, new Color(1f, 0.7f, 0.95f), 0.5f);

        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float wx = (x + 0.5f) / S * WW - rx;
                float wy = (y + 0.5f) / S * HH - ry;
                float d = Mathf.Sqrt(wx * wx + wy * wy);
                float phi = Mathf.Atan2(wy, wx) * Mathf.Rad2Deg;

                // how far the wing reaches in this direction (upper lobe + lower lobe)
                float up = 0.5f * Mathf.Exp(-Mathf.Pow((phi - 58f) / 24f, 2f));
                float lo = 0.33f * Mathf.Exp(-Mathf.Pow((phi + 38f) / 24f, 2f));
                float reach = Mathf.Max(Mathf.Max(up, lo), 0.045f);

                Color c = new Color(wing.r, wing.g, wing.b, 0f);
                if (d < reach)
                {
                    float q = d / reach;
                    float a = 0.22f + 0.4f * q * q;
                    Color col = Color.Lerp(pale, tint, q);

                    float v = Mathf.Abs(Mathf.Sin(phi * Mathf.Deg2Rad * 9f));
                    float line = Sm(0.12f, 0f, v) * Sm(0.05f, 0.15f, d);
                    float edge = Sm(0.88f, 0.95f, q);

                    a = Mathf.Clamp01(a + line * 0.35f + edge * 0.5f);
                    col = Color.Lerp(col, Color.white, Mathf.Clamp01(line * 0.5f + edge * 0.7f));
                    a *= Sm(1f, 0.97f, q);
                    c = new Color(col.r, col.g, col.b, a);
                }
                px[y * S + x] = c;
            }
        }

        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply(true);
        return tex;
    }

    // ---------- clothing and accessory helpers ----------

    // a flared skirt layer with a scalloped petal hem (a profile that is spun around)
    void Skirt(Transform r, Material m, float yTop, float rTop, float len, float flareR, int petals, float phase, float depth)
    {
        Vector2[] prof =
        {
            new Vector2(rTop, yTop),
            new Vector2(rTop + flareR * 0.25f, yTop - len * 0.3f),
            new Vector2(rTop + flareR * 0.65f, yTop - len * 0.7f),
            new Vector2(rTop + flareR, yTop - len)
        };
        LatheObj(r, m, prof, 40, 1f, petals, depth, phase);
    }

    // a ring around the body (collar, belt, sash, choker)
    void Band(Transform r, Material m, float y, float rad, float h, float zs)
    {
        Vector2[] prof = { new Vector2(rad, y + h * 0.5f), new Vector2(rad * 1.03f, y), new Vector2(rad, y - h * 0.5f) };
        LatheObj(r, m, prof, 24, zs, 0, 0f, 0f);
    }

    // a thin straight tube (laces, chains, straps)
    void Cord(Transform r, Material m, Vector3 a, Vector3 b, float thick)
    {
        TubeObj(r, m, new[] { a, b }, thick, thick, 6, 2);
    }

    // a small flower: petals in a ring around a centre, facing along "normal"
    void Flower(Transform r, Vector3 pos, Vector3 normal, float size, int petals, Material petal, Material center)
    {
        Quaternion q = Quaternion.LookRotation(normal.normalized);
        for (int k = 0; k < petals; k++)
        {
            float ang = k * 2f * Mathf.PI / petals;
            Vector3 off = q * new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * size * 0.5f;
            Part("Petal", PrimitiveType.Sphere, r, pos + off, Vector3.one * size * 0.55f, petal);
        }
        Part("FlowerCenter", PrimitiveType.Sphere, r, pos + normal.normalized * size * 0.15f, Vector3.one * size * 0.45f, center);
    }

    // a little fan-shaped seashell
    void Shell(Transform r, Vector3 c, float size, Material a, Material b)
    {
        for (int k = 0; k < 5; k++)
        {
            float ang = -40f + k * 20f;
            float rad = ang * Mathf.Deg2Rad;
            Part("Shell", PrimitiveType.Sphere, r, c + new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f) * size * 0.5f,
                 new Vector3(size * 0.35f, size * 0.7f, size * 0.2f), k % 2 == 0 ? a : b, new Vector3(0f, 0f, -ang));
        }
    }

    // a small silver gear: a disc with six teeth
    void Gear(Transform r, Vector3 c, float size, Material silver)
    {
        Part("Gear", PrimitiveType.Cylinder, r, c, new Vector3(size, 0.006f, size), silver, new Vector3(90f, 0f, 0f));
        for (int k = 0; k < 6; k++)
        {
            float a = k * 60f * Mathf.Deg2Rad;
            Part("GearTooth", PrimitiveType.Cube, r, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * size * 0.55f,
                 new Vector3(size * 0.28f, size * 0.28f, 0.01f), silver, new Vector3(0f, 0f, k * 60f));
        }
    }

    // ---------- mesh building ----------

    // a point on an ellipsoid: lon turns around (0 = front), lat goes up and down, push moves it outward
    // taper makes the lower half narrower (a softer chin)
    static Vector3 Ell(Vector3 c, Vector3 rad, float lon, float lat, float push, float taper)
    {
        float lo = lon * Mathf.Deg2Rad;
        float la = lat * Mathf.Deg2Rad;
        float tp = (lat < 0f && taper > 0f) ? 1f - taper * Mathf.Pow(-lat / 90f, 1.4f) : 1f;
        Vector3 o = new Vector3(rad.x * Mathf.Cos(la) * Mathf.Sin(lo) * tp,
                                rad.y * Mathf.Sin(la),
                                -rad.z * Mathf.Cos(la) * Mathf.Cos(lo) * tp);
        return c + o * (1f + push);
    }

    static Vector3 H(float lon, float lat, float push) { return Ell(HeadC, HeadR, lon, lat, push, 0.3f); }
    static Vector3 Hr(float lon, float lat, float push) { return Ell(HairC, HairR, lon, lat, push, 0f); }

    static Vector3 EllNormal(Vector3 p, Vector3 c, Vector3 rad)
    {
        Vector3 d = p - c;
        return new Vector3(d.x / (rad.x * rad.x), d.y / (rad.y * rad.y), d.z / (rad.z * rad.z)).normalized;
    }

    // a smooth curve through the control points (Catmull-Rom)
    static Vector3[] Spline(Vector3[] c, int samples)
    {
        Vector3[] o = new Vector3[samples];
        int segs = c.Length - 1;
        for (int i = 0; i < samples; i++)
        {
            float f = (float)i / (samples - 1) * segs;
            int s = Mathf.Min((int)f, segs - 1);
            float u = f - s;
            Vector3 p0 = c[Mathf.Max(s - 1, 0)], p1 = c[s], p2 = c[s + 1], p3 = c[Mathf.Min(s + 2, c.Length - 1)];
            o[i] = 0.5f * ((2f * p1) + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u * u + (-p0 + 3f * p1 - 3f * p2 + p3) * u * u * u);
        }
        return o;
    }

    // a tube along a curve. wf = half width, tf = half thickness along the curve (0..1).
    // "facing" is the direction the flat side of the tube looks to.
    void Tube(MB mb, Vector3[] ctrl, int samples, int sides, System.Func<float, float> wf, System.Func<float, float> tf, Vector3 facing)
    {
        Vector3[] pts = Spline(ctrl, samples);
        Vector3[,] P = new Vector3[samples, sides];
        Vector3[,] N = new Vector3[samples, sides];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (samples - 1f);
            Vector3 T = (pts[Mathf.Min(i + 1, samples - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 B = Vector3.Cross(T, facing);
            if (B.sqrMagnitude < 1e-4f) B = Vector3.Cross(T, Vector3.right);
            if (B.sqrMagnitude < 1e-4f) B = Vector3.Cross(T, Vector3.forward);
            B.Normalize();
            Vector3 Nn = Vector3.Cross(B, T).normalized;
            float w = Mathf.Max(wf(t), 0.0006f);
            float th = Mathf.Max(tf(t), 0.0006f);
            for (int k = 0; k < sides; k++)
            {
                float a = k * 2f * Mathf.PI / sides;
                float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                P[i, k] = pts[i] + B * (cs * w) + Nn * (sn * th);
                N[i, k] = (B * (cs / w) + Nn * (sn / th)).normalized;
            }
        }
        mb.Grid(P, N, true);
    }

    // a round tube that goes from radius r0 to r1 (arms, legs, boots)
    void TubeObj(Transform parent, Material m, Vector3[] ctrl, float r0, float r1, int sides = 10, int samples = 10)
    {
        MB mb = new MB();
        Tube(mb, ctrl, samples, sides, t => Mathf.Lerp(r0, r1, t), t => Mathf.Lerp(r0, r1, t), Vector3.right);
        MeshObj("Tube", parent, mb, m);
    }

    // spins a profile (radius, height; top to bottom) around the middle. zs squashes front-to-back.
    // petals + depth make a scalloped hem.
    void LatheObj(Transform parent, Material m, Vector2[] prof, int segs, float zs, int petals, float depth, float phaseDeg)
    {
        Vector3[] c = new Vector3[prof.Length];
        for (int i = 0; i < prof.Length; i++) c[i] = new Vector3(prof[i].x, prof[i].y, 0f);
        int rows = (prof.Length - 1) * 4 + 1;
        Vector3[] sp = Spline(c, rows);

        Vector3[,] P = new Vector3[rows, segs];
        Vector3[,] N = new Vector3[rows, segs];
        for (int i = 0; i < rows; i++)
        {
            Vector3 a0 = sp[Mathf.Max(i - 1, 0)], a1 = sp[Mathf.Min(i + 1, rows - 1)];
            Vector2 n2 = new Vector2(-(a1.y - a0.y), a1.x - a0.x).normalized;
            float hw = Mathf.Pow(i / (rows - 1f), 3f);
            for (int j = 0; j < segs; j++)
            {
                float a = j * 2f * Mathf.PI / segs;
                float sa = Mathf.Sin(a), ca = Mathf.Cos(a);
                float pet = petals > 0 ? Mathf.Abs(Mathf.Cos(petals * (a + phaseDeg * Mathf.Deg2Rad) * 0.5f)) : 0f;
                P[i, j] = new Vector3(sp[i].x * sa, sp[i].y - depth * hw * pet, sp[i].x * ca * zs);
                N[i, j] = new Vector3(n2.x * sa, n2.y, n2.x * ca / zs).normalized;
            }
        }
        MB mb = new MB();
        mb.Grid(P, N, true);
        MeshObj("Lathe", parent, mb, m);
    }

    // turns the collected vertices into a real object (no collider, no shadows = faster)
    Transform MeshObj(string n, Transform parent, MB mb, Material mat)
    {
        GameObject go = new GameObject(n);
        go.transform.SetParent(parent, false);
        Mesh mesh = new Mesh();
        mesh.SetVertices(mb.v);
        mesh.SetNormals(mb.n);
        mesh.SetUVs(0, mb.uv);
        mesh.SetTriangles(mb.t, 0);
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer rend = go.AddComponent<MeshRenderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    // ---------- colours and materials ----------

    Look MakeLook(string skin, string hair, string eye, string torso, string wing)
    {
        Look L = new Look();
        Color h = Hex(hair);
        L.skin = Mat(Hex(skin), 0.35f, 0.3f);                                                    // soft warm skin
        L.hair = Mat(h, 0.55f, 0.28f);                                                           // glossy hair
        L.hair2 = Mat(Color.Lerp(h, new Color(1f, 0.95f, 0.9f), 0.28f), 0.6f, 0.32f);            // lighter locks
        L.torso = Mat(Hex(torso));
        L.leg = L.skin;
        L.shoe = Mat(new Color(0.3f, 0.2f, 0.2f));
        L.eye = Hex(eye);
        L.hairC = h;
        L.wingC = Hex(wing);
        L.lipC = new Color(0.85f, 0.4f, 0.5f, 1f);
        return L;
    }

    static Color Hex(string code)
    {
        Color c;
        ColorUtility.TryParseHtmlString(code, out c);
        return c;
    }

    // one material per colour, shared by everything. "lift" adds a little self-glow so the twilight is not too dark
    Material Mat(Color c, float smooth = 0.25f, float lift = 0.22f)
    {
        string key = "m" + ColorUtility.ToHtmlStringRGB(c) + smooth + "_" + lift;
        Material m;
        if (cache.TryGetValue(key, out m)) return m;
        m = new Material(baseMat);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * lift);
        cache[key] = m;
        return m;
    }

    Material Glow(Color c, float glow)
    {
        return Mat(c, 0.3f, glow);
    }

    // a see-through material for the face and the wings (it ignores lights, so it glows)
    Material SpriteMat(Texture2D tex)
    {
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        Material m = new Material(sh);
        m.mainTexture = tex;
        return m;
    }

    // a primitive with a material and NO collider (the fairy's root keeps the collider for the quests)
    Transform Part(string n, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default(Vector3))
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = n;
        Collider col = go.GetComponent<Collider>();
        if (col != null) { col.enabled = false; Destroy(col); }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler);
        Renderer rend = go.GetComponent<Renderer>();
        rend.sharedMaterial = mat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // faster
        return go.transform;
    }
}