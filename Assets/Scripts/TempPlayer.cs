using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class TempPlayer : MonoBehaviour
{
    public float speed = 5f;
    public float mouseSensitivity = 0.1f;

    CharacterController controller;
    CottageBuilder[] houses;

    public float gravity = 20f;

    // read by the fairy animation (FairyWalk)
    [HideInInspector] public bool flying;   // in the air using her wings
    [HideInInspector] public float rise;    // -1 going down, 0 level, +1 going up

    float yaw;
    float pitch;
    float verticalVelocity;
    Vector3 spawn;
    bool firstPerson = true;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        spawn = transform.position;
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

        // the fairy body turns with the view
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Vector3 move = Vector3.zero;

        if (key.wKey.isPressed) move.z += 1f;
        if (key.sKey.isPressed) move.z -= 1f;
        if (key.dKey.isPressed) move.x += 1f;
        if (key.aKey.isPressed) move.x -= 1f;

        // W always moves in the direction the player is looking.
        move = Quaternion.Euler(0f, yaw, 0f) * move;
        move = move.normalized * speed;

        // Flying is only possible once she has her wings.
        bool canFly = FairyStyler.PlayerHasWings;

        rise = 0f;
        if (canFly)
        {
            if (key.spaceKey.isPressed) rise += 1f;
            if (key.leftShiftKey.isPressed) rise -= 1f;
        }

        if (!canFly)
            flying = false;
        else if (rise > 0f)
            flying = true;                                     // taking off
        else if (flying && controller.isGrounded)
            flying = false;                                    // touched down

        if (flying)
        {
            move.y = rise * speed;                             // up, down, or hover
            verticalVelocity = 0f;
        }
        else
        {
            // walking: gravity keeps her on the ground
            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            verticalVelocity -= gravity * Time.deltaTime;
            move.y = verticalVelocity;
        }

        controller.Move(move * Time.deltaTime);

        Vector3 p = transform.position;

        if (p.y > 6f)
        {
            p.y = 6f;
            transform.position = p;
        }

        // safety net: if she ever falls out of the world, bring her back
        if (p.y < -20f)
        {
            controller.enabled = false;
            transform.position = spawn;
            controller.enabled = true;
            verticalVelocity = 0f;
        }
    }

    // Runs after Update so the camera follows the newest position.
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // the styled fairy body (FairyLook) is hidden in first person, shown in third person
        Transform fairyLook = transform.Find("FairyLook");

        if (fairyLook != null)
        {
            fairyLook.gameObject.SetActive(!firstPerson);
        }
        else
        {
            Renderer playerRenderer = GetComponent<Renderer>();

            if (playerRenderer != null)
                playerRenderer.enabled = !firstPerson;
        }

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