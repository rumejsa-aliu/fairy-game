using UnityEngine;

/// <summary>
/// Plays the keyframed door-open clip (created by StarlightCottageBuilder) when the
/// player walks up, and plays it in reverse when they leave.
/// The clip uses hand-set keyframes with flat tangents (ease-in / ease-out) and a
/// small overshoot-and-settle at the end.
/// </summary>
[RequireComponent(typeof(Animation))]
public class CottageDoor : MonoBehaviour
{
    public string clipName = "DoorOpen";
    public float openDistance = 3.5f;
    public float closeDistance = 4.8f;   // bigger than openDistance so it doesn't flicker
    public Transform player;             // leave empty to auto-find the object tagged "Player"

    Animation anim;
    bool isOpen;

    void Awake()
    {
        anim = GetComponent<Animation>();
    }

    void Update()
    {
        if (player == null)
        {
            FindPlayer();
            if (player == null) return;
        }

        float d = Vector3.Distance(player.position, transform.position);
        if (!isOpen && d < openDistance) SetOpen(true);
        else if (isOpen && d > closeDistance) SetOpen(false);
    }

    public void SetOpen(bool open)
    {
        if (anim == null || anim[clipName] == null) return;

        AnimationState s = anim[clipName];
        s.wrapMode = WrapMode.ClampForever;

        bool playing = anim.IsPlaying(clipName);
        if (open) { s.speed = 1f;  if (!playing) s.time = 0f; }
        else      { s.speed = -1f; if (!playing) s.time = s.length; }

        anim.Play(clipName);
        isOpen = open;
    }

    public void Toggle() { SetOpen(!isOpen); }

    void FindPlayer()
    {
        GameObject p = null;
        try { p = GameObject.FindGameObjectWithTag("Player"); } catch { }

        if (p != null) { player = p.transform; }
        else
        {
#if UNITY_2023_1_OR_NEWER
            CharacterController cc = FindFirstObjectByType<CharacterController>();
#else
            CharacterController cc = FindObjectOfType<CharacterController>();
#endif
            if (cc != null) player = cc.transform;
            else if (Camera.main != null) player = Camera.main.transform;
        }

        if (player != null)
            Debug.Log("CottageDoor is tracking: " + player.name + " (set the Player field or tag your character if this is wrong)");
    }
}
