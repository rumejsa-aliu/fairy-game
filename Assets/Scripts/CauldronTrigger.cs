using UnityEngine;

public class CauldronTrigger : MonoBehaviour
{
    public PotionQuest quest;

    // a falling ingredient (it has a Rigidbody) entered the cauldron
    void OnTriggerEnter(Collider other)
    {
        if (other.attachedRigidbody != null) quest.AddToPotion(other.transform);
    }
}