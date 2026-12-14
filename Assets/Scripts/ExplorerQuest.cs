using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(10)]   // runs after the player has moved
public class ExplorerQuest : MonoBehaviour
{
    ExplorerItem[] items;
    Transform player;
    int found;
    bool started, finished, looking;
    string message = "";
    float messageUntil;

    const string Clues = "Find my compass where old stones still stand,\n" +
                         "my bottle behind a sleeping tree,\n" +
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
    }

    void Talk()
    {
        if (!started)
        {
            started = true;
            foreach (ExplorerItem item in items) item.gameObject.SetActive(true);
            Say("I lost three things in the deep forest!\n" + Clues);
        }
        else if (found < items.Length) Say(Clues);
        else
        {
            finished = true;
            Say("You found everything! Here is your explorer keepsake: a star charm.");
        }
    }

    public void Collect(ExplorerItem item)
    {
        found++;
        Say("You found the " + item.itemName + "!" + (found == items.Length ? " Go back to the explorer fairy." : ""));
    }

    void Say(string text)
    {
        message = text;
        messageUntil = Time.time + 8f;
    }

    bool SomethingNear()
    {
        foreach (ExplorerItem item in items)
            if (item.gameObject.activeSelf && Vector3.Distance(player.position, item.transform.position) < 4f) return true;
        return false;
    }

    void OnGUI()
    {
        GUI.skin.box.fontSize = 20;
        GUI.skin.box.wordWrap = true;
        float middle = Screen.width / 2f;

        GUI.Label(new Rect(middle - 4, Screen.height / 2f - 10, 20, 20), "+");
        if (started && !finished) GUI.Box(new Rect(20, 20, 220, 36), "Found: " + found + " / " + items.Length);
        if (started && SomethingNear()) GUI.Box(new Rect(middle - 160, 20, 320, 36), "Something glints nearby...");
        if (looking) GUI.Box(new Rect(middle - 110, Screen.height * 0.6f, 220, 36), "Press E to talk");
        if (Time.time < messageUntil) GUI.Box(new Rect(middle - 270, Screen.height - 150, 540, 130), message);
    }
}