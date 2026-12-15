using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(10)]   // runs after the player has moved
public class ExplorerQuest : MonoBehaviour
{
    ExplorerItem[] items;
    Transform player;
    int found;
    bool started, finished, looking;
    bool hintShown;   // true while this script is the one showing a hint

    const string Who = "Explorer Fairy";

    const string Intro = "I lost three things in the deep forest! Find my compass where old stones still stand, " +
                         "my bottle behind a sleeping tree, and my shell hiding behind the biggest rock.";

    const string Clues = "Find my compass where old stones still stand, my bottle behind a sleeping tree, " +
                         "and my shell hiding behind the biggest rock.";

    void Start()
    {
        items = FindObjectsByType<ExplorerItem>(FindObjectsSortMode.None);
        foreach (ExplorerItem item in items) item.gameObject.SetActive(false);

        player = GameObject.Find("Player").transform;
        player.gameObject.layer = 2;   // "Ignore Raycast"
    }

    void Update()
    {
        // in the deep forest: stay under the trees and inside the map
        Vector3 p = player.position;
        if (p.x > 21f)
        {
            p.x = Mathf.Min(p.x, 69f);
            p.y = Mathf.Min(p.y, 2.2f);
            p.z = Mathf.Clamp(p.z, -23f, 29f);
            player.position = p;
        }

        // ray from the middle of the camera: are we looking at the fairy?
        Transform cam = Camera.main.transform;
        looking = Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, 12f)
                  && hit.collider.gameObject == gameObject;

        if (looking && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Talk();

        UpdateHint();
    }

    // Shows the right prompt, and only hides it if we were the ones showing it
    void UpdateHint()
    {
        if (looking)
        {
            FairyUI.ShowHint("E", "Talk to the fairy");
            hintShown = true;
        }
        else if (started && !finished && SomethingNear())
        {
            FairyUI.ShowHint("!", "Something glints nearby...");
            hintShown = true;
        }
        else if (hintShown)
        {
            FairyUI.HideHint();
            hintShown = false;
        }
    }

    void Talk()
    {
        if (!started)
        {
            started = true;
            foreach (ExplorerItem item in items) item.gameObject.SetActive(true);
            FairyUI.Say(Who, Intro, 4f);
        }
        else if (found < items.Length)
        {
            FairyUI.Say(Who, Clues, 4f);
        }
        else if (!finished)
        {
            finished = true;
            FairyUI.Say(Who, "You found everything! Here is your explorer keepsake: a star charm.", 3f);
            GameProgress.Collect("explorer");
        }
        else
        {
            FairyUI.Say(Who, "Thank you, little one! Now go meet the other fairies.", 3f);
        }
    }

    public void Collect(ExplorerItem item)
    {
        found++;
        FairyAudio.Play("found");
        FairyUI.Toast("Found the " + item.itemName + "!  " + found + " / " + items.Length);
        if (found == items.Length)
            FairyUI.Say(Who, "That was the last one! Come back and talk to me.", 3f);
    }

    bool SomethingNear()
    {
        foreach (ExplorerItem item in items)
            if (item.gameObject.activeSelf && Vector3.Distance(player.position, item.transform.position) < 4f) return true;
        return false;
    }

    void OnGUI()
    {
        // little crosshair in the middle of the screen
        GUI.Label(new Rect(Screen.width / 2f - 4, Screen.height / 2f - 10, 20, 20), "+");
    }
}