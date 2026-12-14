using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(10)]   // runs after the player and camera have moved
public class PotionQuest : MonoBehaviour
{
    public Transform[] ingredients;
    public Transform cauldron;
    public Renderer liquid;
    public ParticleSystem puff;

    string[] recipe = { "Moonflower", "Crystal", "Red mushroom" };
    Vector3[] homes;
    Quaternion[] turns;
    List<string> added = new List<string>();
    Transform player, held, target;
    bool started, finished, falling;
    string prompt = "", message = "";
    float messageUntil;
    Color startColor;

    const string Riddle = "Bring me: a flower that opens for the moon,\n" +
                          "a stone that holds the sea,\n" +
                          "and a little red umbrella.";

    void Start()
    {
        player = GameObject.Find("Player").transform;
        player.gameObject.layer = 2;   // "Ignore Raycast"
        startColor = liquid.material.color;

        homes = new Vector3[ingredients.Length];
        turns = new Quaternion[ingredients.Length];
        for (int i = 0; i < ingredients.Length; i++)
        {
            homes[i] = ingredients[i].position;
            turns[i] = ingredients[i].rotation;
        }
    }

    void Update()
    {
        // turn smoothly towards the player
        Vector3 away = transform.position - player.position;
        away.y = 0f;
        if (away.sqrMagnitude > 0.1f)
        {
            Quaternion look = Quaternion.LookRotation(away);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 4f * Time.deltaTime);
        }

        FindTarget();

        Keyboard key = Keyboard.current;
        if (key == null) return;
        if (key.eKey.wasPressedThisFrame) Interact();
        if (key.qKey.wasPressedThisFrame && held != null) PutBack(held);
    }

    // ray from the middle of the camera: what are we looking at?
    void FindTarget()
    {
        target = null;
        prompt = "";
        Transform cam = Camera.main.transform;
        if (!Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, 9f)) return;

        if (hit.transform == transform) { target = transform; prompt = "Press E to talk"; return; }
        if (!started || finished) return;

        if (held != null)
        {
            if (Vector3.Distance(hit.point, cauldron.position) < 1.3f) { target = cauldron; prompt = "Press E to add " + held.name; }
        }
        else if (System.Array.IndexOf(ingredients, hit.transform) >= 0 && !falling)
        {
            target = hit.transform;
            prompt = "Press E to take: " + target.name;
        }
    }

    void Interact()
    {
        if (target == null) return;

        if (target == transform)
        {
            started = true;
            if (finished) Say("A perfect brew! Keep this moon vial as your keepsake.");
            else Say(Riddle + "\nMy ingredients are inside the house.");
        }
        else if (target == cauldron)
        {
            // drop it: gravity does the rest
            held.position = cauldron.position + Vector3.up * 2f;
            held.GetComponent<Collider>().enabled = true;
            held.gameObject.AddComponent<Rigidbody>();
            held = null;
            falling = true;
        }
        else
        {
            held = target;
            held.GetComponent<Collider>().enabled = false;
        }
    }

    public void AddToPotion(Transform ingredient)
    {
        if (System.Array.IndexOf(ingredients, ingredient) < 0 || !ingredient.gameObject.activeSelf) return;
        ingredient.gameObject.SetActive(false);
        falling = false;

        if (System.Array.IndexOf(recipe, ingredient.name) < 0)
        {
            Puff(new Color(0.45f, 0.4f, 0.3f));
            Say("Oh no, it fizzled! " + ingredient.name + " does not belong. Start again.");
            added.Clear();
            foreach (Transform item in ingredients) PutBack(item);
            SetLiquid(startColor, 0f);
            return;
        }

        added.Add(ingredient.name);
        Color colour = added.Count == 1 ? new Color(0.4f, 0.6f, 1f) : new Color(0.7f, 0.4f, 1f);
        SetLiquid(colour, 1f);
        Puff(colour);

        if (added.Count == recipe.Length)
        {
            finished = true;
            SetLiquid(new Color(1f, 0.45f, 0.8f), 2.5f);
            puff.Emit(150);
            Say("You did it! The potion is alive! Come and talk to me.");
        }
        else Say("Yes! " + ingredient.name + " was right.");
    }

    void PutBack(Transform item)
    {
        Rigidbody body = item.GetComponent<Rigidbody>();
        if (body != null) Destroy(body);
        int i = System.Array.IndexOf(ingredients, item);
        item.gameObject.SetActive(true);
        item.SetPositionAndRotation(homes[i], turns[i]);
        item.GetComponent<Collider>().enabled = true;
        if (held == item) held = null;
    }

    void SetLiquid(Color colour, float glow)
    {
        liquid.material.color = colour;
        liquid.material.EnableKeyword("_EMISSION");
        liquid.material.SetColor("_EmissionColor", colour * glow);
    }

    void Puff(Color colour)
    {
        var main = puff.main;
        main.startColor = colour;
        puff.Emit(60);
    }

    void Say(string text)
    {
        message = text;
        messageUntil = Time.time + 8f;
    }

    // keep the held ingredient in front of us
    void LateUpdate()
    {
        if (held == null) return;
        bool thirdPerson = player.GetComponent<Renderer>().enabled;
        held.position = thirdPerson ? player.position + Vector3.up * 0.9f
                                    : Camera.main.transform.TransformPoint(0.35f, -0.3f, 1f);
    }

    void OnGUI()
    {
        GUI.skin.box.fontSize = 20;
        GUI.skin.box.wordWrap = true;
        float middle = Screen.width / 2f;

        GUI.Label(new Rect(middle - 4, Screen.height / 2f - 10, 20, 20), "+");
        if (started && !finished) GUI.Box(new Rect(20, 66, 220, 36), "Potion: " + added.Count + " / 3");
        if (held != null) GUI.Box(new Rect(20, 112, 220, 36), "Q = put it back");
        if (prompt != "") GUI.Box(new Rect(middle - 180, Screen.height * 0.6f, 360, 36), prompt);
        if (Time.time < messageUntil) GUI.Box(new Rect(middle - 270, Screen.height - 150, 540, 130), message);
    }
}