using UnityEngine;

public class MagicFloat : MonoBehaviour
{
    public float spinSpeed = 40f;    // degrees per second
    public float bobHeight = 0f;     // up and down distance
    public float pulseAmount = 0f;   // how much the size changes

    Vector3 startPosition;
    Vector3 startScale;
    float timer;

    void Start()
    {
        // remember where we started (local = relative to the parent)
        startPosition = transform.localPosition;
        startScale = transform.localScale;
    }

    void Update()
    {
        timer += Time.deltaTime;   // same speed on any computer
        float wave = Mathf.Sin(timer * 2f);

        // rotate using a quaternion (avoids gimbal lock)
        transform.localRotation *= Quaternion.AngleAxis(spinSpeed * Time.deltaTime, Vector3.up);
        // move
        transform.localPosition = startPosition + Vector3.up * wave * bobHeight;
        // scale
        transform.localScale = startScale * (1f + wave * pulseAmount);
    }
}