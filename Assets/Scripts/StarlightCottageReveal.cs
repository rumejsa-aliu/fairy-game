
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(10000)]
public class StarlightCottageReveal : MonoBehaviour
{
    [Header("Scene references")]
    public Transform visuals;
    public TempPlayer player;
    public Camera revealCamera;

    [Header("Cinematic")]
    public float cameraTravelTime = 1.8f;
    public float revealDuration = 3.2f;
    public float orbitDuration = 2.0f;
    public float returnTime = 1.3f;
    public float cameraHeight = 6.5f;
    public float cameraDistance = 14f;

    [Header("Magic")]
    public Color magicColor = new Color(0.63f, 0.78f, 1f);
    public float burstRadius = 7f;
    public int particleCount = 150;

    bool started;
    bool completed;
    Coroutine revealRoutine;
    Vector3 originalVisualPosition;
    Vector3 originalVisualScale;

    void Awake()
    {
        if (visuals == null)
        {
            Transform found = transform.Find("CottageVisuals");
            if (found != null)
                visuals = found;
        }

        if (player == null)
            player = FindFirstObjectByType<TempPlayer>();

        if (revealCamera == null)
            revealCamera = Camera.main;

        if (visuals != null)
        {
            originalVisualPosition = visuals.localPosition;
            originalVisualScale = visuals.localScale;

            if (GameProgress.HasAll)
            {
                visuals.gameObject.SetActive(true);
                completed = true;
            }
            else
            {
                visuals.gameObject.SetActive(false);
            }
        }
    }

    void OnEnable()
    {
        GameProgress.OnCollected += OnCollected;
    }

    void OnDisable()
    {
        GameProgress.OnCollected -= OnCollected;
    }

    void Start()
    {
        if (GameProgress.HasAll && !completed)
            BeginReveal();
    }

    void OnCollected(string id)
    {
        if (GameProgress.HasAll)
            BeginReveal();
    }

    void BeginReveal()
    {
        if (started || completed || visuals == null)
            return;

        started = true;
        revealRoutine = StartCoroutine(CinematicReveal());
    }

    IEnumerator CinematicReveal()
    {
        if (player == null)
            player = FindFirstObjectByType<TempPlayer>();

        if (revealCamera == null)
            revealCamera = Camera.main;

        bool playerWasEnabled = player != null && player.enabled;

        if (player != null)
            player.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Transform cam = revealCamera != null ? revealCamera.transform : null;

        Vector3 startPosition = cam != null
            ? cam.position
            : transform.position + Vector3.up * 2f;

        Quaternion startRotation = cam != null
            ? cam.rotation
            : Quaternion.identity;

        Vector3 target = transform.position + transform.forward * -1.0f + Vector3.up * 2.2f;

        Vector3 shotPosition =
            transform.position -
            transform.forward * cameraDistance +
            Vector3.up * cameraHeight;

        Quaternion shotRotation = Quaternion.LookRotation(
            target - shotPosition,
            Vector3.up
        );

        if (cam != null)
        {
            yield return MoveCamera(
                cam,
                startPosition,
                startRotation,
                shotPosition,
                shotRotation,
                cameraTravelTime
            );
        }

        GameObject magic = CreateMagicBurst();

        yield return new WaitForSecondsRealtime(0.45f);

        visuals.gameObject.SetActive(true);

        visuals.localPosition =
            originalVisualPosition + Vector3.down * 2.8f;

        visuals.localScale = originalVisualScale * 0.05f;

        Light revealLight = CreateRevealLight();

        float elapsed = 0f;

        while (elapsed < revealDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / revealDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            visuals.localPosition = Vector3.Lerp(
                originalVisualPosition + Vector3.down * 2.8f,
                originalVisualPosition,
                eased
            );

            float scale = Mathf.Lerp(0.05f, 1f, eased);
            visuals.localScale = originalVisualScale * scale;

            if (revealLight != null)
                revealLight.intensity = Mathf.Lerp(
                    0f,
                    7f,
                    Mathf.Sin(t * Mathf.PI)
                );

            yield return null;
        }

        visuals.localPosition = originalVisualPosition;
        visuals.localScale = originalVisualScale;

        if (revealLight != null)
            Destroy(revealLight.gameObject);

        if (cam != null)
        {
            float orbitElapsed = 0f;
            Vector3 focus = transform.position + Vector3.up * 2.2f;

            while (orbitElapsed < orbitDuration)
            {
                orbitElapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(orbitElapsed / orbitDuration);
                float angle = Mathf.Lerp(-18f, 24f, t) * Mathf.Deg2Rad;

                Vector3 offset = new Vector3(
                    Mathf.Sin(angle) * cameraDistance,
                    cameraHeight,
                    -Mathf.Cos(angle) * cameraDistance
                );

                Vector3 p = transform.position + offset;

                cam.position = p;
                cam.rotation = Quaternion.LookRotation(
                    focus - p,
                    Vector3.up
                );

                yield return null;
            }

            yield return MoveCamera(
                cam,
                cam.position,
                cam.rotation,
                startPosition,
                startRotation,
                returnTime
            );
        }

        if (magic != null)
            Destroy(magic);

        if (player != null)
            player.enabled = playerWasEnabled;

        completed = true;
        started = false;
        revealRoutine = null;
    }

    IEnumerator MoveCamera(
        Transform cam,
        Vector3 fromPos,
        Quaternion fromRot,
        Vector3 toPos,
        Quaternion toRot,
        float duration
    )
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, duration)
            );

            float smooth = t * t * (3f - 2f * t);

            cam.position = Vector3.Lerp(fromPos, toPos, smooth);
            cam.rotation = Quaternion.Slerp(fromRot, toRot, smooth);

            yield return null;
        }

        cam.position = toPos;
        cam.rotation = toRot;
    }

    GameObject CreateMagicBurst()
    {
        GameObject fx = new GameObject("StarlightRevealMagic");

        fx.transform.position =
            transform.position + Vector3.up * 0.35f;

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 2.6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            magicColor,
            new Color(1f, 0.82f, 0.98f)
        );
        main.gravityModifier = -0.25f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)particleCount)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.2f;
        shape.arc = 360f;
        shape.radiusThickness = 0.15f;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.radial = new ParticleSystem.MinMaxCurve(1.0f, 3.2f);

        var color = ps.colorOverLifetime;
        color.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(magicColor, 0.35f),
                new GradientColorKey(new Color(1f, 0.65f, 0.9f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.12f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = gradient;

        ps.Play();

        for (int i = 0; i < 3; i++)
        {
            GameObject ring = GameObject.CreatePrimitive(
                PrimitiveType.Cylinder
            );

            ring.name = "RevealMagicRing";

            ring.transform.position =
                transform.position + Vector3.up * (0.18f + i * 0.08f);

            ring.transform.localScale = new Vector3(1f, 0.025f, 1f);

            Collider c = ring.GetComponent<Collider>();
            if (c != null)
                Destroy(c);

            Renderer r = ring.GetComponent<Renderer>();

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null)
                sh = Shader.Find("Standard");

            if (sh != null)
            {
                Material m = new Material(sh);
                m.color = magicColor;

                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", magicColor * 2.5f);
                }

                r.material = m;
            }

            StartCoroutine(
                ExpandRing(
                    ring,
                    2.8f + i * 1.2f,
                    2.2f + i * 0.25f
                )
            );
        }

        return fx;
    }

    IEnumerator ExpandRing(
        GameObject ring,
        float maxRadius,
        float duration
    )
    {
        float t = 0f;

        while (ring != null && t < duration)
        {
            t += Time.unscaledDeltaTime;

            float p = Mathf.Clamp01(t / duration);
            float size = Mathf.Lerp(1f, maxRadius, p);

            ring.transform.localScale =
                new Vector3(size, 0.025f, size);

            yield return null;
        }

        if (ring != null)
            Destroy(ring);
    }

    Light CreateRevealLight()
    {
        GameObject go = new GameObject("StarlightRevealLight");

        go.transform.position =
            transform.position + Vector3.up * 4f;

        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = magicColor;
        l.range = 18f;
        l.intensity = 0f;
        l.shadows = LightShadows.None;

        return l;
    }
}
