using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class LightSwitch : MonoBehaviour
{
    List<Renderer> bulbs = new List<Renderer>();
    List<Material> onMaterials = new List<Material>();
    List<Light> lights = new List<Light>();
    Material offMaterial;
    bool isOn = false;

    void Start()
    {
        offMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        offMaterial.color = new Color(0.25f, 0.22f, 0.3f);

        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.name != "Bulb") continue;
            bulbs.Add(r);
            onMaterials.Add(r.sharedMaterial);

            if (bulbs.Count % 5 != 0) continue;   // a real light on every 5th bulb
            Light l = new GameObject("BulbLight").AddComponent<Light>();
            l.transform.position = r.transform.position;
            l.type = LightType.Point;
            l.color = r.sharedMaterial.color;
            l.range = 5f;
            l.intensity = 4f;
            lights.Add(l);
        }
        Apply();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
        {
            isOn = !isOn;
            Apply();
        }
    }

    void Apply()
    {
        for (int i = 0; i < bulbs.Count; i++)
            bulbs[i].sharedMaterial = isOn ? onMaterials[i] : offMaterial;
        foreach (Light l in lights) l.enabled = isOn;
    }
}