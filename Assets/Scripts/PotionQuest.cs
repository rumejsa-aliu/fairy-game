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
    bool started, finished, falling, keepsakeGiven;
    bool hintShown;   // true while this script is the one showing a hint
    Color startColor;

    const string Who = "Potion Fairy";

    const string Riddle = "Bring me a flower that opens for the moon, a stone that holds the sea, " +
                          "and a little red umbrella. My ingredients are inside the house.";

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
        UpdateHint();

        Keyboard key = Keyboard.current;
        if (key == null) return;
        if (key.eKey.wasPressedThisFrame) Interact();
        if (key.qKey.wasPressedThisFrame && held != null) PutBack(held);
    }

    // ray from the middle of the camera: what are we looking at?
    void FindTarget()
    {
        target = null;
        Transform cam = Camera.main.transform;
        if (!Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, 9f)) return;

        if (hit.transform == transform) { target = transform; return; }
        if (!started || finished) return;

        if (held != null)
        {
            if (Vector3.Distance(hit.point, cauldron.position) < 1.3f) target = cauldron;
        }
        else if (System.Array.IndexOf(ingredients, hit.transform) >= 0 && !falling)
        {
            target = hit.transform;
        }
    }

    // Shows the right prompt, and only hides it if we were the ones showing it
    void UpdateHint()
    {
        string key = null, label = null;

        if (target == transform)
        {
            key = "E";
            label = (finished && !keepsakeGiven) ? "Take your keepsake" : "Talk to the fairy";
        }
        else if (target == cauldron)
        {
            key = "E";
            label = "Add " + held.name + " to the cauldron";
        }
        else if (target != null)
        {
            key = "E";
            label = "Take: " + target.name;
        }
        else if (held != null)
        {
            key = "Q";
            label = "Put " + held.name + " back";
        }

        if (key != null)
        {
            FairyUI.ShowHint(key, label);
            hintShown = true;
        }
        else if (hintShown)
        {
            FairyUI.HideHint();
            hintShown = false;
        }
    }

    void Interact()
    {
        if (target == null) return;

        if (target == transform)
        {
            started = true;
            if (!finished)
            {
                FairyUI.Say(Who, Riddle, 4f);
            }
            else if (!keepsakeGiven)
            {
                keepsakeGiven = true;
                FairyUI.Say(Who, "A perfect brew! Keep this moon vial as your keepsake.", 3f);
                GameProgress.Collect("potion");
            }
            else
            {
                FairyUI.Say(Who, "Thank you, little one! Now go meet the other fairies.", 3f);
            }
        }
        else if (target == cauldron)
        {
            // drop it: gravity does the rest
            held.position = cauldron.position + Vector3.up * 2f;
            held.GetComponent<Collider>().enabled = true;
            held.gameObject.AddComponent<Rigidbody>();
            FairyAudio.Play("drop");
            held = null;
            falling = true;
        }
        else
        {
            held = target;
            FairyAudio.Play("pop");
            held.GetComponent<Collider>().enabled = false;
        }
    }

    public void AddToPotion(Transform ingredient)
    {
        if (System.Array.IndexOf(ingredients, ingredient) < 0 || !ingredient.gameObject.activeSelf) return;
        ingredient.gameObject.SetActive(false);
        falling = false;
        FairyAudio.Play("splash");


        if (System.Array.IndexOf(recipe, ingredient.name) < 0)
        {
            Puff(new Color(0.45f, 0.4f, 0.3f));
            FairyAudio.Play("fizzle");
            FairyUI.Say(Who, "Oh no, it fizzled! " + ingredient.name + " does not belong. Start again.", 3f);
            added.Clear();
            foreach (Transform item in ingredients) PutBack(item);
            SetLiquid(startColor, 0f);
            return;
        }

        added.Add(ingredient.name);
        Color colour = added.Count == 1 ? new Color(0.4f, 0.6f, 1f) : new Color(0.7f, 0.4f, 1f);
        SetLiquid(colour, 1f);
        FairyAudio.Play("bubbles");
        Puff(colour);

        if (added.Count == recipe.Length)
        {
            finished = true;
            SetLiquid(new Color(1f, 0.45f, 0.8f), 2.5f);
            puff.Emit(150);
            FairyAudio.Play("brewed");
            FairyUI.Toast("Potion 3 / 3");
            FairyUI.Say(Who, "You did it! The potion is alive! Come and talk to me.", 3f);
        }
        else
        {
            FairyUI.Toast("Potion " + added.Count + " / 3");
            FairyUI.Say(Who, "Yes! " + ingredient.name + " was right.", 2f);
        }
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
        // little crosshair in the middle of the screen
        GUI.Label(new Rect(Screen.width / 2f - 4, Screen.height / 2f - 10, 20, 20), "+");
    }
}