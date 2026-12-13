using UnityEngine;

public class CottageBuilder : MonoBehaviour
{
    public enum CottageType { Gardener, Explorer, Potion }
    public CottageType type;

#if UNITY_EDITOR   // this is an editor tool, it is not needed in the game build
    [ContextMenu("Build Cottage")]
    void Build()
    {
        // remove the old version of this cottage (Ctrl+Z brings it back)
        for (int i = transform.childCount - 1; i >= 0; i--)
            UnityEditor.Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);

        if (type == CottageType.Gardener) { Shell("Pink", "Brown", "Path", new Color(1f, 0.8f, 0.85f)); Gardener(); }
        if (type == CottageType.Explorer) { Shell("DarkWood", "Brown", "Leaves", new Color(1f, 0.75f, 0.45f)); Explorer(); }
        if (type == CottageType.Potion) { Shell("Charcoal", "DarkWood", "Red", new Color(0.75f, 0.65f, 1f)); Potion(); }
    }

    // the part all three cottages share: floor, walls, doorway, windows, roof, lamp
    void Shell(string wall, string floor, string roofColor, Color lampColor)
    {
        Box("Floor", 0, 0.03f, 0, 7, 0.05f, 6, floor);
        Box("BackWall", 0, 1.5f, 2.9f, 7, 3, 0.2f, wall);
        Box("LeftWall", -3.4f, 1.5f, 0, 0.2f, 3, 6, wall);
        Box("RightWall", 3.4f, 1.5f, 0, 0.2f, 3, 6, wall);
        Box("FrontLeft", -2.15f, 1.5f, -2.9f, 2.7f, 3, 0.2f, wall);
        Box("FrontRight", 2.15f, 1.5f, -2.9f, 2.7f, 3, 0.2f, wall);
        Box("DoorTop", 0, 2.65f, -2.9f, 1.6f, 0.7f, 0.2f, wall);
        Box("WindowLeft", -2.2f, 1.7f, -3.02f, 0.9f, 0.9f, 0.1f, "Glow");
        Box("WindowRight", 2.2f, 1.7f, -3.02f, 0.9f, 0.9f, 0.1f, "Glow");

        GameObject roof = new GameObject("Roof");
        roof.transform.SetParent(transform, false);
        roof.transform.localPosition = new Vector3(0, 3, 0);
        RoofMesh mesh = roof.AddComponent<RoofMesh>();
        mesh.enabled = false;
        mesh.width = 8f; mesh.height = 2.6f; mesh.depth = 6.6f;
        mesh.enabled = true;   // rebuilds the mesh with the new size
        roof.GetComponent<MeshRenderer>().sharedMaterial = Mat(roofColor);
        UnityEditor.Undo.RegisterCreatedObjectUndo(roof, "Build Cottage");

        GameObject lamp = new GameObject("Lamp");
        lamp.transform.SetParent(transform, false);
        lamp.transform.localPosition = new Vector3(0, 2.6f, 0);
        Light light = lamp.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = lampColor;
        light.intensity = 8f;
        light.range = 7f;
        UnityEditor.Undo.RegisterCreatedObjectUndo(lamp, "Build Cottage");
    }

    void Gardener()
    {
        Rug("White");
        // shelf with flower pots
        Box("Shelf", 0, 1.2f, 2.6f, 4.4f, 0.1f, 0.4f, "White");
        string[] colors = { "Pink", "White", "Glow" };
        for (int i = 0; i < 5; i++)
        {
            float x = -1.8f + i * 0.9f;
            Cylinder("Pot", x, 1.4f, 2.6f, 0.3f, 0.15f, 0.3f, "Brown");
            Ball("Flower", x, 1.7f, 2.6f, 0.35f, 0.35f, 0.35f, colors[i % 3]);
        }
        // potting corner
        Box("PottingTable", -2.6f, 0.8f, 0.6f, 1, 0.12f, 1.8f, "White");
        Box("PottingBase", -2.6f, 0.4f, 0.6f, 0.8f, 0.75f, 1.5f, "Brown");
        Cylinder("BigPot", 2.7f, 0.35f, 1.6f, 0.8f, 0.35f, 0.8f, "Brown");
        Ball("Bush", 2.7f, 1.05f, 1.6f, 1, 1, 1, "Leaves");
        // outside: flower beds and watering can
        Box("FlowerBed", -2.2f, 0.2f, -3.5f, 1.8f, 0.4f, 0.7f, "Brown");
        for (int i = 0; i < 4; i++)
            Ball("GardenFlower", -2.8f + i * 0.4f, 0.55f, -3.5f, 0.35f, 0.35f, 0.35f, colors[i % 3]);
        Cylinder("WateringCan", 1.6f, 0.35f, -3.6f, 0.6f, 0.35f, 0.6f, "Teal");
        Part(PrimitiveType.Cylinder, "Spout", new Vector3(2.05f, 0.55f, -3.6f), new Vector3(0.12f, 0.35f, 0.12f), "Teal", new Vector3(0, 0, -55));
    }

    void Explorer()
    {
        Rug("Teal");
        // treasure map with a red mark
        Box("Map", -1.4f, 1.8f, 2.77f, 2, 1.3f, 0.05f, "White");
        Box("MapMark", -1, 1.7f, 2.73f, 0.2f, 0.2f, 0.05f, "Red");
        // shells and jar from adventures
        Box("Shelf", 1.7f, 1.2f, 2.6f, 2.4f, 0.1f, 0.4f, "Brown");
        Ball("ShellPink", 0.9f, 1.35f, 2.6f, 0.4f, 0.2f, 0.3f, "Pink");
        Ball("ShellWhite", 1.5f, 1.35f, 2.6f, 0.35f, 0.2f, 0.3f, "White");
        Cylinder("Jar", 2.4f, 1.5f, 2.6f, 0.35f, 0.25f, 0.35f, "Teal");
        Box("CrateBig", -2.6f, 0.45f, 1.9f, 0.9f, 0.9f, 0.9f, "Brown");
        Box("CrateSmall", -2.6f, 1.2f, 1.9f, 0.55f, 0.55f, 0.55f, "Path");
        Ball("BeachBall", 2.6f, 0.4f, -1.6f, 0.7f, 0.7f, 0.7f, "White");
        // outside: surfboard and crate
        Part(PrimitiveType.Sphere, "Surfboard", new Vector3(3.1f, 1.3f, -3.3f), new Vector3(0.7f, 2.6f, 0.15f), "Teal", new Vector3(0, 0, 10));
        Box("OutsideCrate", -2.2f, 0.4f, -3.6f, 0.8f, 0.8f, 0.8f, "Brown");
    }

    void Potion()
    {
        // ingredient shelves (the recipe is Moonflower, Crystal, Mushroom)
        Box("ShelfLow", 0, 1, 2.6f, 4.4f, 0.1f, 0.4f, "Brown");
        Box("ShelfHigh", 0, 1.9f, 2.6f, 4.4f, 0.1f, 0.4f, "Brown");
        Ball("Moonflower", -1.6f, 1.2f, 2.6f, 0.3f, 0.3f, 0.3f, "White");
        Ball("Rock", 0, 1.15f, 2.6f, 0.35f, 0.2f, 0.3f, "Brown");
        Box("Crystal", 1.6f, 1.25f, 2.6f, 0.22f, 0.4f, 0.22f, "Teal");
        Ball("Berry", -1.6f, 2.1f, 2.6f, 0.3f, 0.3f, 0.3f, "Pink");
        Ball("Mushroom", 0, 2.1f, 2.6f, 0.4f, 0.3f, 0.4f, "Red");
        Ball("Leaf", 1.6f, 2.05f, 2.6f, 0.4f, 0.15f, 0.3f, "Leaves");
        // side shelf with bottles
        Box("BottleShelf", -3.1f, 1.4f, 0, 0.4f, 0.1f, 2.8f, "Brown");
        string[] colors = { "Red", "Teal", "Glow" };
        for (int i = 0; i < 6; i++)
            Part(PrimitiveType.Capsule, "Bottle", new Vector3(-3.1f, 1.65f, -1.1f + i * 0.44f), new Vector3(0.2f, 0.2f, 0.2f), colors[i % 3]);
        // workbench with candle
        Box("Workbench", 2.6f, 0.8f, 0.4f, 1, 0.12f, 1.8f, "DarkWood");
        Box("WorkbenchBase", 2.6f, 0.4f, 0.4f, 0.8f, 0.75f, 1.5f, "Brown");
        Cylinder("Candle", 2.6f, 1.04f, 0.4f, 0.12f, 0.18f, 0.12f, "White");
        Ball("Flame", 2.6f, 1.3f, 0.4f, 0.12f, 0.18f, 0.12f, "Glow");
        // outside: cauldron and motorcycle wheel
        Cylinder("Cauldron", -2.2f, 0.5f, -4.2f, 1.2f, 0.45f, 1.2f, "Charcoal");
        Cylinder("CauldronRim", -2.2f, 0.95f, -4.2f, 1.35f, 0.06f, 1.35f, "DarkWood");
        Cylinder("CauldronLiquid", -2.2f, 1.02f, -4.2f, 1.1f, 0.02f, 1.1f, "Teal");
        Part(PrimitiveType.Cylinder, "Wheel", new Vector3(2.4f, 0.55f, -3.15f), new Vector3(1.1f, 0.1f, 1.1f), "Charcoal", new Vector3(90, 0, 0));
        Part(PrimitiveType.Cylinder, "Hub", new Vector3(2.4f, 0.55f, -3.27f), new Vector3(0.35f, 0.05f, 0.35f), "Red", new Vector3(90, 0, 0));
    }

    // ---------- small helpers ----------
    void Box(string n, float x, float y, float z, float sx, float sy, float sz, string mat)
    {
        Part(PrimitiveType.Cube, n, new Vector3(x, y, z), new Vector3(sx, sy, sz), mat);
    }

    void Ball(string n, float x, float y, float z, float sx, float sy, float sz, string mat)
    {
        Part(PrimitiveType.Sphere, n, new Vector3(x, y, z), new Vector3(sx, sy, sz), mat);
    }

    void Cylinder(string n, float x, float y, float z, float sx, float sy, float sz, string mat)
    {
        Part(PrimitiveType.Cylinder, n, new Vector3(x, y, z), new Vector3(sx, sy, sz), mat);
    }

    void Rug(string mat)
    {
        GameObject rug = Part(PrimitiveType.Cylinder, "Rug", new Vector3(0, 0.07f, 0), new Vector3(2.4f, 0.01f, 2.4f), mat);
        DestroyImmediate(rug.GetComponent<Collider>());   // so the player can walk over it
    }

    GameObject Part(PrimitiveType shape, string n, Vector3 position, Vector3 scale, string mat, Vector3 rotation = default)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = n;
        part.transform.SetParent(transform, false);   // false = use local coordinates
        part.transform.localPosition = position;
        part.transform.localEulerAngles = rotation;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = Mat(mat);
        UnityEditor.Undo.RegisterCreatedObjectUndo(part, "Build Cottage");
        return part;
    }

    Material Mat(string n)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + n + ".mat");
    }
#endif
}