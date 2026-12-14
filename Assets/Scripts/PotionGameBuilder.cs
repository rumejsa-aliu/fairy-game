using UnityEngine;

public class PotionGameBuilder : MonoBehaviour
{
#if UNITY_EDITOR
    Transform game;

    [ContextMenu("Build Potion Game")]
    void Build()
    {
        RemoveOld();
        game = new GameObject("PotionGame").transform;
        game.SetParent(transform, false);

        Transform[] items = new Transform[10];
        // lower shelf
        items[0] = Stone("Rock", -1.8f, 1.2f, "7F7A8C");
        items[1] = Flower("Moonflower", -0.9f, 1.2f, "EAF0FF", "8FD8FF");
        items[2] = Gem("Amethyst", 0f, 1.25f, "B06FD0");
        items[3] = Mushroom("Brown mushroom", 0.9f, 1.15f, "8A5A3A");
        items[4] = Berry("Berry", 1.8f, 1.2f);
        // upper shelf
        items[5] = Mushroom("Red mushroom", -1.8f, 2.05f, "C0252B");
        items[6] = Leaf("Leaf", -0.9f, 2.05f, "4F8A45");
        items[7] = Gem("Crystal", 0f, 2.15f, "35C4C0");
        items[8] = Flower("Sunflower", 0.9f, 2.1f, "FFC83D", "6B4A2F");
        items[9] = Leaf("Feather", 1.8f, 2.05f, "E8E4F0");

        ParticleSystem puff = Puff();
        PotionQuest quest = Fairy(new Vector3(-0.9f, 1.3f, -4.6f));
        quest.ingredients = items;
        quest.puff = puff;
        quest.liquid = transform.Find("CauldronLiquid").GetComponent<Renderer>();

        Transform pot = Empty("CauldronZone", new Vector3(-2.2f, 1.2f, -4.2f));
        SphereCollider zone = pot.gameObject.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 0.9f;
        pot.gameObject.AddComponent<CauldronTrigger>().quest = quest;
        quest.cauldron = pot;

        UnityEditor.Undo.RegisterCreatedObjectUndo(game.gameObject, "Potion Game");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    // remove the old decoration ingredients from the shelves
    void RemoveOld()
    {
        foreach (string n in new[] { "PotionGame", "Moonflower", "Rock", "Crystal", "Berry", "Mushroom", "Leaf" })
        {
            Transform t = transform.Find(n);
            if (t != null) UnityEditor.Undo.DestroyObjectImmediate(t.gameObject);
        }
        Transform details = transform.Find("Details");
        if (details == null) return;
        for (int i = details.childCount - 1; i >= 0; i--)
        {
            Vector3 p = details.GetChild(i).localPosition;
            if (p.z > 2.2f && Mathf.Abs(p.x) < 2.5f && p.y > 0.8f && p.y < 2.5f)
                UnityEditor.Undo.DestroyObjectImmediate(details.GetChild(i).gameObject);
        }
    }

    // ---------- ingredients ----------
    Transform Ingredient(string n, float x, float y)
    {
        Transform t = Empty(n, new Vector3(x, y, 2.55f));
        t.gameObject.AddComponent<SphereCollider>().radius = 0.25f;
        return t;
    }

    Transform Stone(string n, float x, float y, string color)
    {
        Transform t = Ingredient(n, x, y);
        Part(t, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.38f, 0.24f, 0.3f), color, 0);
        return t;
    }

    Transform Flower(string n, float x, float y, string petal, string middle)
    {
        Transform t = Ingredient(n, x, y);
        for (int i = 0; i < 6; i++)
        {
            Quaternion turn = Quaternion.Euler(0, 0, i * 60);
            Part(t, PrimitiveType.Sphere, turn * Vector3.up * 0.13f, new Vector3(0.12f, 0.2f, 0.06f), petal, 0.5f).localRotation = turn;
        }
        Part(t, PrimitiveType.Sphere, Vector3.back * 0.04f, Vector3.one * 0.13f, middle, 0.8f);
        return t;
    }

    Transform Gem(string n, float x, float y, string color)
    {
        Transform t = Ingredient(n, x, y);
        Part(t, PrimitiveType.Cube, Vector3.zero, new Vector3(0.18f, 0.4f, 0.18f), color, 0.8f).localRotation = Quaternion.Euler(0, 45, 0);
        Part(t, PrimitiveType.Cube, new Vector3(0.15f, -0.08f, 0), new Vector3(0.1f, 0.24f, 0.1f), color, 0.8f).localRotation = Quaternion.Euler(0, 45, -30);
        return t;
    }

    Transform Mushroom(string n, float x, float y, string color)
    {
        Transform t = Ingredient(n, x, y);
        Part(t, PrimitiveType.Cylinder, Vector3.down * 0.03f, new Vector3(0.11f, 0.09f, 0.11f), "F2EBDD", 0);
        Part(t, PrimitiveType.Sphere, Vector3.up * 0.1f, new Vector3(0.38f, 0.2f, 0.38f), color, 0);
        for (int i = 0; i < 4; i++)
            Part(t, PrimitiveType.Sphere, Quaternion.Euler(0, i * 90 + 30, 0) * new Vector3(0, 0.16f, 0.11f), Vector3.one * 0.06f, "F2EBDD", 0);
        return t;
    }

    Transform Berry(string n, float x, float y)
    {
        Transform t = Ingredient(n, x, y);
        foreach (Vector3 p in new[] { new Vector3(-0.08f, -0.03f, 0), new Vector3(0.08f, -0.03f, 0), new Vector3(0, 0.08f, 0) })
            Part(t, PrimitiveType.Sphere, p, Vector3.one * 0.16f, "7A2D7D", 0.2f);
        return t;
    }

    Transform Leaf(string n, float x, float y, string color)
    {
        Transform t = Ingredient(n, x, y);
        Part(t, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.18f, 0.44f, 0.05f), color, 0).localRotation = Quaternion.Euler(0, 0, 35);
        Part(t, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.025f, 0.25f, 0.025f), "6B4A2F", 0).localRotation = Quaternion.Euler(0, 0, 35);
        return t;
    }

    // ---------- fairy and magic ----------
    PotionQuest Fairy(Vector3 pos)
    {
        Transform f = Empty("PotionFairy", pos);
        f.gameObject.AddComponent<SphereCollider>().radius = 0.6f;
        MagicFloat hover = f.gameObject.AddComponent<MagicFloat>();
        hover.spinSpeed = 0;
        hover.bobHeight = 0.15f;

        Part(f, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.4f, 0.35f, 0.4f), "7A1518", 0.2f);
        Part(f, PrimitiveType.Sphere, new Vector3(0, 0.52f, 0), Vector3.one * 0.38f, "E8B894", 0);
        Part(f, PrimitiveType.Sphere, new Vector3(0, 0.57f, 0.07f), Vector3.one * 0.43f, "1B1418", 0);
        Part(f, PrimitiveType.Cylinder, new Vector3(0, 0.74f, 0), new Vector3(0.55f, 0.015f, 0.55f), "17151C", 0);
        Part(f, PrimitiveType.Capsule, new Vector3(0, 0.9f, 0), new Vector3(0.2f, 0.18f, 0.2f), "17151C", 0);
        foreach (float side in new[] { -1f, 1f })
        {
            Part(f, PrimitiveType.Sphere, new Vector3(side * 0.08f, 0.53f, -0.18f), Vector3.one * 0.05f, "17151C", 0);
            Part(f, PrimitiveType.Sphere, new Vector3(side * 0.42f, 0.2f, 0.18f), new Vector3(0.55f, 0.8f, 0.04f), "C9A8FF", 1.2f).localRotation = Quaternion.Euler(0, 0, -side * 35);
        }
        return f.gameObject.AddComponent<PotionQuest>();
    }

    ParticleSystem Puff()
    {
        Transform t = Empty("PotionPuff", new Vector3(-2.2f, 1.2f, -4.2f));
        t.localRotation = Quaternion.Euler(-90, 0, 0);   // upwards
        ParticleSystem ps = t.gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.startLifetime = 2.5f;
        main.startSpeed = 1.5f;
        main.startSize = 0.2f;
        var emission = ps.emission;
        emission.rateOverTime = 0;
        var shape = ps.shape;
        shape.angle = 30f;
        shape.radius = 0.4f;

        GameObject flies = GameObject.Find("Fireflies");
        if (flies != null)
            t.GetComponent<ParticleSystemRenderer>().sharedMaterial = flies.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        return ps;
    }

    // ---------- helpers ----------
    Transform Empty(string n, Vector3 pos)
    {
        Transform t = new GameObject(n).transform;
        t.SetParent(game, false);
        t.localPosition = pos;
        return t;
    }

    Transform Part(Transform parent, PrimitiveType shape, Vector3 pos, Vector3 scale, string code, float glow)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;

        ColorUtility.TryParseHtmlString("#" + code, out Color c);
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c;
        if (glow > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
        }
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go.transform;
    }
#endif
}