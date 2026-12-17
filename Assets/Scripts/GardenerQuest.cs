
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Put this on the GardenerCottage object.
// Quest: talk to the fairy, get a watering can, fill it at the pond,
// water three drooping flowers, then get the Blossom Seed.

[DefaultExecutionOrder(10)]
public class GardenerQuest : MonoBehaviour
{
    [Header("Optional: drag things here (the script finds or builds them if empty)")]
    public Transform pond;
    public Transform fairy;
    public Transform[] oldFlowers;

    [Header("Where things are (x, z in the GardenerCottage's local space)")]
    public Vector2 fairySpot = new Vector2(1.4f, 0.8f);

    public Vector2[] flowerSpots =
    {
        new Vector2(-1.5f, 1.5f),
        new Vector2(1.5f, 1.6f),
        new Vector2(-0.2f, -1.6f)
    };

    public float floorOffset = 0f;

    [Header("Look")]
    [Range(0f, 3f)] public float fairyGlow = 0.6f;
    [Range(0f, 3f)] public float flowerGlow = 0.8f;

    [Header("Used only if the pond object is not found")]
    public Vector3 pondCenter = new Vector3(-8f, 0f, -7f);
    public float pondRadius = 4f;

    const string Who = "Gardener Fairy";

    static readonly Color Wilt = new Color(0.58f, 0.5f, 0.58f);

    static readonly Color[] Bloom =
    {
        new Color(0.93f, 0.55f, 0.70f),
        new Color(0.78f, 0.65f, 1f),
        new Color(1f, 0.82f, 0.35f)
    };

    class Flower
    {
        public Transform root, stem, head;
        public Material petal;
        public Light glow;
        public Quaternion droopStem, droopHead;
        public bool watered, animating;
        public Vector3 pos;
    }

    enum Target
    {
        None,
        Fairy,
        Pond,
        Flower
    }

    Target target = Target.None;
    Flower targetFlower;

    List<Flower> flowers = new List<Flower>();

    Transform player, props, can, canWater;
    Material baseMat;

    Dictionary<Color, Material> mats = new Dictionary<Color, Material>();

    Bounds pondBounds;

    bool pondReady, fairyIsOurs;
    Vector3 fairyHome;

    bool started, hasCan, canFull, finished, keepsakeGiven, hintShown;
    bool canEquipped = true;

    int watered;
    float tilt, pourTimer;

    // ---------- startup ----------

    void Start()
    {
        GameObject p = GameObject.Find("Player");

        if (p != null)
            player = p.transform;

        GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        baseMat = tmp.GetComponent<Renderer>().sharedMaterial;
        Destroy(tmp);

        props = new GameObject("GardenerQuestProps").transform;

        if (oldFlowers != null)
        {
            foreach (Transform t in oldFlowers)
            {
                if (t != null)
                    t.gameObject.SetActive(false);
            }
        }

        for (int i = 0; i < flowerSpots.Length; i++)
        {
            Vector3 w = SpotToWorld(flowerSpots[i]);

            if (!IsFree(w))
            {
                Debug.LogWarning(
                    "GardenerQuest: flower spot " + i +
                    " is inside furniture. Select GardenerCottage and move it."
                );
            }

            flowers.Add(MakeFlower(w, i));
        }

        BuildCan();

        if (fairy == null)
        {
            fairyHome = SpotToWorld(fairySpot) + Vector3.up * 0.9f;
            fairy = MakeFairy(fairyHome);
            fairyIsOurs = true;
        }
        else
        {
            fairyHome = fairy.position;
        }

        StartCoroutine(FindPond());
    }

    void OnDestroy()
    {
        if (props != null)
            Destroy(props.gameObject);
    }

    Vector3 SpotToWorld(Vector2 s)
    {
        Vector3 w = transform.TransformPoint(
            new Vector3(s.x, 0f, s.y)
        );

        w.y = transform.position.y + floorOffset;

        return w;
    }

    bool IsFree(Vector3 w)
    {
        return !Physics.CheckSphere(
            w + Vector3.up * 0.35f,
            0.18f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    // ---------- finding pond ----------

    IEnumerator FindPond()
    {
        yield return null;
        yield return null;

        Transform best = pond;
        Bounds bestB = new Bounds();

        if (best != null)
        {
            bestB = BoundsOf(best);
        }
        else
        {
            float bestArea = 0f;

            foreach (
                Transform t in FindObjectsByType<Transform>(
                    FindObjectsSortMode.None
                )
            )
            {
                if (!t.name.ToLower().Contains("pond"))
                    continue;

                Bounds b = BoundsOf(t);

                if (b.size.x < 1f || b.size.x > 25f || b.size.z > 25f)
                    continue;

                if (Vector3.Distance(b.center, pondCenter) > 12f)
                    continue;

                float area = b.size.x * b.size.z;

                if (area > bestArea)
                {
                    bestArea = area;
                    best = t;
                    bestB = b;
                }
            }
        }

        if (best != null)
        {
            pondBounds = bestB;

            Debug.Log(
                "GardenerQuest: using pond object '" + best.name + "'"
            );
        }
        else
        {
            pondBounds = new Bounds(
                pondCenter,
                new Vector3(
                    pondRadius * 2f,
                    1f,
                    pondRadius * 2f
                )
            );

            Debug.Log(
                "GardenerQuest: pond object not found, using the fallback position"
            );
        }

        pondReady = true;
    }

    static Bounds BoundsOf(Transform t)
    {
        Renderer[] rs = t.GetComponentsInChildren<Renderer>();

        if (rs.Length == 0)
            return new Bounds(t.position, Vector3.zero);

        Bounds b = rs[0].bounds;

        for (int i = 1; i < rs.Length; i++)
            b.Encapsulate(rs[i].bounds);

        return b;
    }

    // ---------- every frame ----------

    void Update()
    {
        if (player == null || Camera.main == null)
            return;

        float t = Time.time;

        // Flowers sway unless they are playing the bloom animation.
        for (int i = 0; i < flowers.Count; i++)
        {
            Flower f = flowers[i];

            if (f.animating)
                continue;

            float amt = f.watered ? 3f : 1f;

            Quaternion sway = Quaternion.Euler(
                Mathf.Sin(t * 1.5f + i) * amt,
                0f,
                Mathf.Sin(t * 1.1f + i * 2f) * amt
            );

            f.stem.localRotation =
                (f.watered ? Quaternion.identity : f.droopStem) * sway;
        }

        // Fairy floating animation.
        if (fairy != null)
        {
            Vector3 p = fairyHome +
                Vector3.up * Mathf.Sin(t * 1.6f) * 0.12f;

            fairy.position = p;

            if (fairyIsOurs)
            {
                Vector3 away = fairy.position - player.position;
                away.y = 0f;

                if (away.sqrMagnitude > 0.1f)
                {
                    fairy.rotation = Quaternion.Slerp(
                        fairy.rotation,
                        Quaternion.LookRotation(away),
                        4f * Time.deltaTime
                    );
                }
            }
        }

        FindTarget();
        UpdateHint();

        Keyboard key = Keyboard.current;

        if (key != null)
        {
            if (key.eKey.wasPressedThisFrame)
                Interact();

            if (key.qKey.wasPressedThisFrame && hasCan)
            {
                canEquipped = !canEquipped;

                FairyUI.Toast(
                    canEquipped
                        ? "Watering can equipped"
                        : "Watering can put away"
                );
            }
        }
    }

    // ---------- finding interaction targets ----------

    void FindTarget()
    {
        target = Target.None;
        targetFlower = null;

        // Fairy interaction.
        if (fairy != null)
        {
            Transform cam = Camera.main.transform;

            Vector3 toFairy =
                fairy.position + Vector3.up * 0.2f - cam.position;

            if (
                toFairy.magnitude < 4f &&
                Vector3.Dot(cam.forward, toFairy.normalized) > 0.8f
            )
            {
                target = Target.Fairy;
                return;
            }
        }

        if (!hasCan || !canEquipped)
            return;

        // Find pond when the can is empty.
        if (!canFull)
        {
            if (NearPond())
                target = Target.Pond;

            return;
        }

        // Find nearest unwatered flower.
        float best = 2.2f;

        foreach (Flower f in flowers)
        {
            if (f.watered || f.animating)
                continue;

            Vector3 d = f.pos - player.position;
            d.y = 0f;

            if (d.magnitude < best)
            {
                best = d.magnitude;
                targetFlower = f;
                target = Target.Flower;
            }
        }
    }

    bool NearPond()
    {
        if (!pondReady)
            return false;

        Vector3 p = player.position;

        Vector3 c = pondBounds.ClosestPoint(
            new Vector3(
                p.x,
                pondBounds.center.y,
                p.z
            )
        );

        Vector3 d = new Vector3(
            p.x - c.x,
            0f,
            p.z - c.z
        );

        return d.magnitude < 2.2f;
    }

    // ---------- interaction hints ----------

    void UpdateHint()
    {
        string label = null;

        switch (target)
        {
            case Target.Fairy:

                label = (finished && !keepsakeGiven)
                    ? "Take your keepsake"
                    : "Talk to the fairy";

                break;

            case Target.Pond:

                label = "Fill the can at the pond";

                break;

            case Target.Flower:

                label = "Water the flower";

                break;
        }

        if (label != null)
        {
            FairyUI.ShowHint("E", label);
            hintShown = true;
        }
        else if (hintShown)
        {
            FairyUI.HideHint();
            hintShown = false;
        }
    }

    // ---------- interactions ----------

    void Interact()
    {
        switch (target)
        {
            case Target.Fairy:

                Talk();

                break;

            case Target.Pond:

                canFull = true;
                FairyAudio.Play("fill");
                pourTimer = 0f;

                FairyUI.Toast("The can is full!");

                break;

            case Target.Flower:

                if (targetFlower != null)
                    StartCoroutine(Water(targetFlower));

                break;
        }
    }

    // ---------- talking to fairy ----------

    void Talk()
    {
        if (!started)
        {
            started = true;
            hasCan = true;
            canEquipped = true;

            FairyUI.Say(
                Who,
                "My flowers are so thirsty! Take my watering can, fill it at the pond, " +
                "and water all three flowers in my house.",
                4f
            );
        }
        else if (!finished)
        {
            if (!canFull)
            {
                FairyUI.Say(
                    Who,
                    "The pond is outside, near the stepping stones. Fill the can there!",
                    3f
                );
            }
            else
            {
                FairyUI.Say(
                    Who,
                    "The can is full! Hurry, the flowers are waiting inside.",
                    3f
                );
            }
        }
        else if (!keepsakeGiven)
        {
            keepsakeGiven = true;

            FairyUI.Say(
                Who,
                "My garden is blooming again! Keep this blossom seed as your keepsake.",
                3f
            );

            GameProgress.Collect("gardener");
        }
        else
        {
            FairyUI.Say(
                Who,
                "Thank you, little one! Now go meet the other fairies.",
                3f
            );
        }
    }

    // ---------- watering flowers ----------

    IEnumerator Water(Flower f)
    {
        // Prevent watering the same flower twice.
        if (f == null || f.watered || f.animating)
            yield break;

        // Mark it watered immediately.
        f.watered = true;
        f.animating = true;

        // Consume the water immediately.
        canFull = false;

        // Start pouring animation.
        pourTimer = 1.2f;

        FairyAudio.Play("pour");

        watered++;

        FairyUI.Toast(
            "Flower " + watered + " / " + flowers.Count
        );

        Color to = Bloom[flowers.IndexOf(f) % Bloom.Length];

        // Bloom animation starts immediately.
        float duration = 1.4f;

        for (
            float t = 0f;
            t < 1f;
            t += Time.deltaTime / duration
        )
        {
            float e = EaseOutBack(t);

            // Straighten stem.
            f.stem.localRotation = Quaternion.SlerpUnclamped(
                f.droopStem,
                Quaternion.identity,
                e
            );

            // Straighten flower head.
            f.head.localRotation = Quaternion.SlerpUnclamped(
                f.droopHead,
                Quaternion.identity,
                e
            );

            // Restore flower colour.
            f.petal.color = Color.Lerp(
                Wilt,
                to,
                Mathf.Clamp01(t * 1.3f)
            );

            // Bring glow back.
            f.glow.intensity = Mathf.Lerp(
                0f,
                flowerGlow,
                Mathf.Clamp01(t * 2f)
            );

            yield return null;
        }

        // Force the exact final blooming state.
        f.stem.localRotation = Quaternion.identity;
        f.head.localRotation = Quaternion.identity;

        f.petal.color = to;
        f.glow.intensity = flowerGlow;

        f.animating = false;

        FairyAudio.Play("bloom");

        // All flowers have been watered.
        if (watered >= flowers.Count)
        {
            finished = true;

            FairyUI.Say(
                Who,
                "All three flowers are blooming! Come and talk to me.",
                3f
            );
        }
    }

    // Bloom easing.
    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        float u = t - 1f;

        return 1f + c3 * u * u * u + c1 * u * u;
    }

    // ---------- watering can positioning ----------

    void LateUpdate()
    {
        if (can == null || player == null || Camera.main == null)
            return;

        bool showCan = hasCan && canEquipped;

        if (can.gameObject.activeSelf != showCan)
            can.gameObject.SetActive(showCan);

        if (!showCan)
            return;

        canWater.gameObject.SetActive(canFull);

        Renderer pr = player.GetComponent<Renderer>();

        bool thirdPerson = pr != null && pr.enabled;

        Transform cam = Camera.main.transform;

        can.position = thirdPerson
            ? player.position + Vector3.up * 0.9f + player.forward * 0.3f
            : cam.TransformPoint(0.35f, -0.3f, 0.9f);

        // Tilt forward while pouring.
        pourTimer -= Time.deltaTime;

        tilt = Mathf.Lerp(
            tilt,
            pourTimer > 0f ? 45f : 0f,
            1f - Mathf.Exp(-10f * Time.deltaTime)
        );

        can.rotation =
            Quaternion.Euler(0f, cam.eulerAngles.y, 0f) *
            Quaternion.Euler(tilt, 0f, 0f);
    }

    // ---------- building flowers ----------

    Flower MakeFlower(Vector3 pos, int i)
    {
        Flower f = new Flower();

        f.pos = pos;

        f.root = new GameObject("DroopyFlower" + i).transform;
        f.root.SetParent(props, false);
        f.root.position = pos;

        Material pot = Mat(new Color(0.72f, 0.42f, 0.30f));
        Material soil = Mat(new Color(0.23f, 0.16f, 0.12f));
        Material green = Mat(new Color(0.31f, 0.55f, 0.28f));
        Material gold = Mat(new Color(1f, 0.83f, 0.42f));

        Part(
            "Pot",
            PrimitiveType.Cylinder,
            f.root,
            new Vector3(0, 0.13f, 0),
            new Vector3(0.30f, 0.13f, 0.30f),
            pot
        );

        Part(
            "Rim",
            PrimitiveType.Cylinder,
            f.root,
            new Vector3(0, 0.25f, 0),
            new Vector3(0.34f, 0.02f, 0.34f),
            pot
        );

        Part(
            "Soil",
            PrimitiveType.Cylinder,
            f.root,
            new Vector3(0, 0.255f, 0),
            new Vector3(0.28f, 0.015f, 0.28f),
            soil
        );

        // Stem pivot.
        f.stem = new GameObject("Stem").transform;
        f.stem.SetParent(f.root, false);
        f.stem.localPosition = new Vector3(0, 0.26f, 0);

        Part(
            "StemMesh",
            PrimitiveType.Cylinder,
            f.stem,
            new Vector3(0, 0.25f, 0),
            new Vector3(0.04f, 0.25f, 0.04f),
            green
        );

        Part(
            "Leaf",
            PrimitiveType.Sphere,
            f.stem,
            new Vector3(0.07f, 0.15f, 0),
            new Vector3(0.14f, 0.03f, 0.07f),
            green
        );

        // Flower head pivot.
        f.head = new GameObject("Head").transform;
        f.head.SetParent(f.stem, false);
        f.head.localPosition = new Vector3(0, 0.5f, 0);

        f.petal = new Material(baseMat);
        f.petal.color = Wilt;

        if (f.petal.HasProperty("_Smoothness"))
            f.petal.SetFloat("_Smoothness", 0.1f);

        for (int k = 0; k < 6; k++)
        {
            float a = k * 60f;

            Transform pe = Part(
                "Petal",
                PrimitiveType.Sphere,
                f.head,
                new Vector3(
                    Mathf.Cos(a * Mathf.Deg2Rad) * 0.085f,
                    0f,
                    Mathf.Sin(a * Mathf.Deg2Rad) * 0.085f
                ),
                new Vector3(0.11f, 0.025f, 0.06f),
                f.petal
            );

            pe.localRotation = Quaternion.Euler(0f, -a, 0f);
        }

        Part(
            "Center",
            PrimitiveType.Sphere,
            f.head,
            new Vector3(0, 0.012f, 0),
            new Vector3(0.07f, 0.04f, 0.07f),
            gold
        );

        // Flower glow.
        GameObject lgo = new GameObject("Glow");
        lgo.transform.SetParent(f.head, false);
        lgo.transform.localPosition = new Vector3(0, 0.1f, 0);

        f.glow = lgo.AddComponent<Light>();
        f.glow.type = LightType.Point;
        f.glow.color = Bloom[i % Bloom.Length];
        f.glow.range = 1.5f;
        f.glow.intensity = 0f;

        // Drooping position.
        float side = i % 2 == 0 ? 1f : -1f;

        f.droopStem = Quaternion.Euler(
            30f,
            0f,
            50f * side
        );

        f.droopHead = Quaternion.Euler(
            65f,
            0f,
            0f
        );

        f.stem.localRotation = f.droopStem;
        f.head.localRotation = f.droopHead;

        return f;
    }

    // ---------- building watering can ----------

    void BuildCan()
    {
        Material teal = Mat(new Color(0.24f, 0.55f, 0.54f));
        Material water = Mat(new Color(0.45f, 0.78f, 1f));

        can = new GameObject("WateringCan").transform;
        can.SetParent(props, false);

        Part(
            "Body",
            PrimitiveType.Cylinder,
            can,
            Vector3.zero,
            new Vector3(0.14f, 0.08f, 0.14f),
            teal
        );

        Transform spout = Part(
            "Spout",
            PrimitiveType.Cylinder,
            can,
            new Vector3(0, 0.04f, 0.12f),
            new Vector3(0.03f, 0.07f, 0.03f),
            teal
        );

        spout.localRotation = Quaternion.Euler(60f, 0f, 0f);

        Part(
            "Handle",
            PrimitiveType.Sphere,
            can,
            new Vector3(0, 0.05f, -0.13f),
            new Vector3(0.02f, 0.10f, 0.06f),
            teal
        );

        canWater = Part(
            "Water",
            PrimitiveType.Cylinder,
            can,
            new Vector3(0, 0.075f, 0),
            new Vector3(0.12f, 0.004f, 0.12f),
            water
        );

        can.gameObject.SetActive(false);
    }

    // ---------- gardener fairy ----------

    Transform MakeFairy(Vector3 pos)
    {
        Material dress = Mat(new Color(0.93f, 0.55f, 0.70f));
        Material skin = Mat(new Color(0.91f, 0.72f, 0.58f));
        Material hair = Mat(new Color(0.96f, 0.74f, 0.38f));
        Material eye = Mat(new Color(0.17f, 0.11f, 0.09f));
        Material cheek = Mat(new Color(0.97f, 0.55f, 0.58f));
        Material mouth = Mat(new Color(0.78f, 0.27f, 0.35f));
        Material petal = Mat(new Color(1f, 0.78f, 0.88f));

        Material gold = GlowMat(
            new Color(1f, 0.83f, 0.42f),
            0.8f
        );

        Material wing = GlowMat(
            new Color(0.80f, 1f, 0.82f),
            1.2f
        );

        Transform root = new GameObject("GardenerFairy").transform;
        root.SetParent(props, false);
        root.position = pos;

        // Body.
        Part(
            "Body",
            PrimitiveType.Capsule,
            root,
            Vector3.zero,
            new Vector3(0.4f, 0.35f, 0.4f),
            dress
        );

        // Head.
        Part(
            "Head",
            PrimitiveType.Sphere,
            root,
            new Vector3(0, 0.52f, 0),
            Vector3.one * 0.38f,
            skin
        );

        // Hair.
        Part(
            "Hair",
            PrimitiveType.Sphere,
            root,
            new Vector3(0, 0.57f, 0.07f),
            Vector3.one * 0.43f,
            hair
        );

        // Face (front is -Z).
        Part(
            "Mouth",
            PrimitiveType.Sphere,
            root,
            new Vector3(0, 0.44f, -0.18f),
            new Vector3(0.07f, 0.02f, 0.02f),
            mouth
        );

        foreach (float side in new[] { -1f, 1f })
        {
            Part(
                "Eye",
                PrimitiveType.Sphere,
                root,
                new Vector3(side * 0.08f, 0.53f, -0.18f),
                Vector3.one * 0.05f,
                eye
            );

            Part(
                "Cheek",
                PrimitiveType.Sphere,
                root,
                new Vector3(side * 0.13f, 0.47f, -0.16f),
                new Vector3(0.06f, 0.04f, 0.03f),
                cheek
            );

            Part(
                "Wing",
                PrimitiveType.Sphere,
                root,
                new Vector3(side * 0.42f, 0.2f, 0.18f),
                new Vector3(0.55f, 0.8f, 0.04f),
                wing
            ).localRotation = Quaternion.Euler(
                0,
                0,
                -side * 35
            );
        }

        // Blossom crown.
        for (int k = 0; k < 6; k++)
        {
            float a = k * 60f * Mathf.Deg2Rad;

            Part(
                "CrownPetal",
                PrimitiveType.Sphere,
                root,
                new Vector3(
                    Mathf.Cos(a) * 0.13f,
                    0.77f,
                    Mathf.Sin(a) * 0.13f + 0.04f
                ),
                new Vector3(0.12f, 0.06f, 0.12f),
                petal
            );
        }

        Part(
            "CrownCenter",
            PrimitiveType.Sphere,
            root,
            new Vector3(0, 0.79f, 0.04f),
            new Vector3(0.1f, 0.07f, 0.1f),
            gold
        );

        // Fairy glow.
        GameObject lgo = new GameObject("Glow");
        lgo.transform.SetParent(root, false);
        lgo.transform.localPosition = new Vector3(0, 0.15f, 0.4f);

        Light l = lgo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.75f, 0.85f);
        l.intensity = fairyGlow;
        l.range = 2.5f;

        return root;
    }

    // ---------- materials ----------

    Material Mat(Color c)
    {
        if (mats.TryGetValue(c, out Material m))
            return m;

        m = new Material(baseMat);
        m.color = c;

        if (m.HasProperty("_Smoothness"))
            m.SetFloat("_Smoothness", 0.1f);

        mats[c] = m;

        return m;
    }

    Material GlowMat(Color c, float glow)
    {
        Material m = new Material(baseMat);
        m.color = c;

        if (m.HasProperty("_Smoothness"))
            m.SetFloat("_Smoothness", 0.1f);

        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * glow);

        return m;
    }

    // ---------- primitive builder ----------

    Transform Part(
        string name,
        PrimitiveType type,
        Transform parent,
        Vector3 pos,
        Vector3 scale,
        Material mat
    )
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;

        Collider col = go.GetComponent<Collider>();

        if (col != null)
        {
            col.enabled = false;
            Destroy(col);
        }

        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;

        go.GetComponent<Renderer>().sharedMaterial = mat;

        return go.transform;
    }

    // ---------- gizmos ----------

    void OnDrawGizmosSelected()
    {
        foreach (Vector2 s in flowerSpots)
        {
            Vector3 w = SpotToWorld(s);

            Gizmos.color = IsFree(w)
                ? Color.green
                : Color.red;

            Gizmos.DrawSphere(
                w + Vector3.up * 0.1f,
                0.15f
            );
        }

        Gizmos.color = new Color(1f, 0.6f, 0.8f);

        Gizmos.DrawSphere(
            SpotToWorld(fairySpot) + Vector3.up * 0.9f,
            0.18f
        );
    }
}
