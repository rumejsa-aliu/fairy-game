
using UnityEngine;

[ExecuteAlways]
public class StarlightEntranceClearance : MonoBehaviour
{
    [Header("Entrance clearance")]
    public float halfWidth = 1.35f;
    public float minHeight = 0f;
    public float maxHeight = 2.55f;
    public float frontZ = -2.65f;
    public float backZ = -4.1f;

    [ContextMenu("Clear Starlight Entrance Colliders")]
    public void ClearEntrance()
    {
        Transform cottage = transform.Find("CottageVisuals");

        if (cottage == null)
        {
            Debug.LogError("CottageVisuals not found. Build the cottage first.");
            return;
        }

        int removed = 0;

        Collider[] colliders = cottage.GetComponentsInChildren<Collider>(true);

        foreach (Collider col in colliders)
        {
            Vector3 localPosition =
                cottage.InverseTransformPoint(col.transform.position);

            bool insideEntrance =
                Mathf.Abs(localPosition.x) < halfWidth &&
                localPosition.y >= minHeight &&
                localPosition.y <= maxHeight &&
                localPosition.z <= frontZ &&
                localPosition.z >= backZ;

            if (!insideEntrance)
                continue;

            if (Application.isPlaying)
                Destroy(col);
            else
                DestroyImmediate(col);

            removed++;
        }

        Debug.Log("Starlight entrance cleared. Removed " + removed + " colliders.");
    }

    private void Start()
    {
        if (Application.isPlaying)
            ClearEntrance();
    }
}
