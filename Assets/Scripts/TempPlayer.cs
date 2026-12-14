using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class TempPlayer : MonoBehaviour
{
    public float speed = 5f;
    public float mouseSensitivity = 0.1f;

    CharacterController controller;
    CottageBuilder[] houses;

    float yaw;
    float pitch;
    bool firstPerson = true;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        houses = FindObjectsByType<CottageBuilder>(FindObjectsSortMode.None);

        Camera cam = Camera.main;
        if (cam != null)
            cam.nearClipPlane = 0.05f;
    }

    void Update()
    {
        Keyboard key = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (key == null || mouse == null) return;

        // Click to control the view, Esc to release the mouse.
        if (mouse.leftButton.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.Locked;

        if (key.escapeKey.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.None;

        if (key.vKey.wasPressedThisFrame)
            firstPerson = !firstPerson;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -70f, 70f);
        }

        Vector3 move = Vector3.zero;

        if (key.wKey.isPressed) move.z += 1f;
        if (key.sKey.isPressed) move.z -= 1f;
        if (key.dKey.isPressed) move.x += 1f;
        if (key.aKey.isPressed) move.x -= 1f;

        // W always moves in the direction the player is looking.
        move = Quaternion.Euler(0f, yaw, 0f) * move;

        if (key.spaceKey.isPressed) move.y += 1f;
        if (key.leftShiftKey.isPressed) move.y -= 1f;

        controller.Move(move.normalized * speed * Time.deltaTime);

        Vector3 p = transform.position;
        p.y = Mathf.Clamp(p.y, 0.6f, 6f);
        transform.position = p;
    }

    // Runs after Update so the camera follows the newest position.
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Renderer playerRenderer = GetComponent<Renderer>();

        if (playerRenderer != null)
            playerRenderer.enabled = !firstPerson;

        cam.fieldOfView = firstPerson ? 75f : 60f;

        bool insideAny = false;

        if (houses == null || houses.Length == 0)
            houses = FindObjectsByType<CottageBuilder>(FindObjectsSortMode.None);

        foreach (CottageBuilder house in houses)
        {
            if (house == null) continue;

            Vector3 d = transform.position - house.transform.position;

            bool inside =
                Mathf.Abs(d.x) < 3.4f &&
                Mathf.Abs(d.z) < 3f;

            if (inside)
                insideAny = true;

            // Find the roof, including the new nested cottage structure.
            Transform roof = house.transform.Find("Roof");

            if (roof == null)
                roof = house.transform.Find("CottageVisuals/Roof");

            if (roof != null)
            {
                Renderer roofRenderer = roof.GetComponent<Renderer>();

                if (roofRenderer != null)
                    roofRenderer.enabled = firstPerson || !inside;
            }
        }

        if (firstPerson)
        {
            cam.transform.position =
                transform.position + Vector3.up * 0.6f;

            cam.transform.rotation =
                Quaternion.Euler(pitch, yaw, 0f);
        }
        else
        {
            Vector3 offset = insideAny
                ? new Vector3(0f, 6.5f, -3f)
                : new Vector3(0f, 2.5f, -6f);

            cam.transform.position =
                transform.position +
                Quaternion.Euler(0f, yaw, 0f) * offset;

            cam.transform.LookAt(
                transform.position + Vector3.up * 0.5f
            );
        }
    }
}