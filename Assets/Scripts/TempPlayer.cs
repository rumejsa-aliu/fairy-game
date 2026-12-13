using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class TempPlayer : MonoBehaviour
{
    public float speed = 5f;
    public float mouseSensitivity = 0.1f;

    CharacterController controller;
    CottageBuilder[] houses;
    float yaw;     // look left and right
    float pitch;   // look up and down
    bool firstPerson = true;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        houses = FindObjectsByType<CottageBuilder>(FindObjectsSortMode.None);
        Camera.main.nearClipPlane = 0.05f;   // so close walls are not cut away
    }

    void Update()
    {
        Keyboard key = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (key == null || mouse == null) return;

        // click to control the view, Esc to get the mouse back
        if (mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
        if (key.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
        if (key.vKey.wasPressedThisFrame) firstPerson = !firstPerson;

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

        // turn the movement so W always goes where we are looking
        move = Quaternion.Euler(0f, yaw, 0f) * move;
        if (key.spaceKey.isPressed) move.y += 1f;       // fly up
        if (key.leftShiftKey.isPressed) move.y -= 1f;   // fly down

        controller.Move(move.normalized * speed * Time.deltaTime);

        Vector3 p = transform.position;
        p.y = Mathf.Clamp(p.y, 0.6f, 6f);
        transform.position = p;
    }

    // runs after Update, so the camera follows the newest position
    void LateUpdate()
    {
        Camera cam = Camera.main;
        GetComponent<Renderer>().enabled = !firstPerson;   // don't see our own body
        cam.fieldOfView = firstPerson ? 75f : 60f;

        bool insideAny = false;
        foreach (CottageBuilder house in houses)
        {
            Vector3 d = transform.position - house.transform.position;
            bool inside = Mathf.Abs(d.x) < 3.4f && Mathf.Abs(d.z) < 3f;
            if (inside) insideAny = true;

            // the roof is only hidden in third person
            Transform roof = house.transform.Find("Roof");
            if (roof != null) roof.GetComponent<Renderer>().enabled = firstPerson || !inside;
        }

        if (firstPerson)
        {
            cam.transform.position = transform.position + Vector3.up * 0.6f;   // eye height
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
        else
        {
            Vector3 offset = insideAny ? new Vector3(0f, 6.5f, -3f) : new Vector3(0f, 2.5f, -6f);
            cam.transform.position = transform.position + Quaternion.Euler(0f, yaw, 0f) * offset;
            cam.transform.LookAt(transform.position + Vector3.up * 0.5f);
        }
    }
}