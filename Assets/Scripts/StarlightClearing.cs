using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]   // Awake runs before the reveal script hides the cottage
[RequireComponent(typeof(StarlightCottageReveal))]
public class StarlightClearing : MonoBehaviour
{
    public Vector2 fallbackSize = new Vector2(9f, 8f);

    StarlightCottageReveal reveal;
    Transform visuals;
    Bounds footprint;   // the space taken by the cottage
    List<Renderer> blockers = new List<Renderer>();
    bool groundCleared;
    float timer;

    void Awake()
    {
        reveal = GetComponent<StarlightCottageReveal>();
        visuals = reveal.visuals != null ? reveal.visuals : transform.Find("CottageVisuals");

        // measure the cottage
        footprint = new Bounds(transform.position + Vector3.up * 2f, new Vector3(fallbackSize.x, 4f, fallbackSize.y));
        bool first = true;
        if (visuals != null)
            foreach (Renderer r in visuals.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (first) { footprint = r.bounds; first = false; }
                else footprint.Encapsulate(r.bounds);
            }
        footprint.Expand(0.6f);
    }

    void Start()
    {
        // everything that could stand in the way (not the ground, the player or the cottage itself)
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            Bounds b = r.bounds;
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (r.transform.IsChildOf(transform) || r.GetComponentInParent<TempPlayer>() != null) continue;
            if (size > 15f || b.max.y < 1f || Inside(b.center)) continue;
            blockers.Add(r);
        }
    }

    void OnEnable() { GameProgress.OnCollected += OnCollected; }
    void OnDisable() { GameProgress.OnCollected -= OnCollected; }

    void OnCollected(string id)
    {
        // as long as the whole cinematic lasts
        if (GameProgress.HasAll)
            timer = reveal.cameraTravelTime + 0.45f + reveal.revealDuration + reveal.orbitDuration + reveal.returnTime;
    }

    void LateUpdate()
    {
        if (!groundCleared && visuals != null && visuals.gameObject.activeInHierarchy) ClearGround();

        if (timer > 0f)
        {
            timer -= Time.unscaledDeltaTime;
            HideBlockers(timer > 0f);   // the last call shows them again
        }
    }

    // ray test: is an object between the camera and the cottage?
    void HideBlockers(bool hide)
    {
        Vector3 cam = Camera.main.transform.position;
        Vector3 c = footprint.center, e = footprint.extents;
        Vector3[] targets =
        {
            c, c + Vector3.up * e.y, c + Vector3.down * e.y * 0.6f,
            c + Vector3.right * e.x, c + Vector3.left * e.x
        };

        foreach (Renderer r in blockers)
        {
            bool blocking = false;
            Bounds b = r.bounds;
            b.Expand(0.5f);

            if (hide)
                foreach (Vector3 target in targets)
                {
                    Vector3 toTarget = target - cam;
                    if (b.IntersectRay(new Ray(cam, toTarget), out float distance) && distance < toTarget.magnitude - 2f)
                    {
                        blocking = true;
                        break;
                    }
                }
            r.forceRenderingOff = blocking;
        }
    }

    bool Inside(Vector3 p)
    {
        return p.x > footprint.min.x && p.x < footprint.max.x && p.z > footprint.min.z && p.z < footprint.max.z;
    }

    void ClearGround()
    {
        groundCleared = true;
        foreach (MeshFilter f in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if (f.name == "Grass")
            {
                // all grass is one mesh: flatten the blades that are under the cottage
                Mesh mesh = f.mesh;
                Vector3[] v = mesh.vertices;
                for (int i = 0; i + 2 < v.Length; i += 3)
                    if (Inside(f.transform.TransformPoint((v[i] + v[i + 2]) / 2f)))
                        v[i + 1] = v[i + 2] = v[i];
                mesh.vertices = v;
            }
            else if (f.transform.root.name == "Scenery")
            {
                // hide small flowers, mushrooms and stones under the cottage
                Renderer r = f.GetComponent<Renderer>();
                if (r.bounds.size.magnitude < 4f && r.bounds.center.y < 2f && Inside(r.bounds.center))
                    r.forceRenderingOff = true;
            }
        }
    }
}