using UnityEngine;

// Makes a bee fly in loops around the hive and turn to face where it is going.
public class BeeFlutter : MonoBehaviour
{
    public Vector3 center = Vector3.zero;
    public float radius = 1.2f;
    public float height = 1.2f;
    public float speed = 1f;
    public float phase = 0f;

    void Update()
    {
        float t = Time.time * speed + phase;
        Vector3 next = center + new Vector3(
            Mathf.Cos(t) * radius,
            height + Mathf.Sin(t * 2.3f) * 0.15f,
            Mathf.Sin(t) * radius);

        Vector3 dir = next - transform.localPosition;
        transform.localPosition = next;

        // Quaternion.LookRotation + Slerp: smoothly turn the bee toward its flight direction
        if (dir.sqrMagnitude > 0.00001f)
        {
            Quaternion target = Quaternion.LookRotation(dir);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, target, Time.deltaTime * 8f);
        }
    }
}