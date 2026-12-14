using UnityEngine;

public class ExplorerItem : MonoBehaviour
{
    public string itemName;

    // runs when the player enters the item's trigger collider
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<TempPlayer>() == null) return;

        ExplorerQuest quest = FindFirstObjectByType<ExplorerQuest>();
        if (quest != null) quest.Collect(this);
        gameObject.SetActive(false);
    }
}