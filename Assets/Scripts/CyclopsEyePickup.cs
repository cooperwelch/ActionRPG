using PixelCrushers.DialogueSystem;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CyclopsEyePickup : MonoBehaviour
{
    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryCollect(collision.gameObject);
    }

    private void TryCollect(GameObject other)
    {
        if (collected || !other.CompareTag("Player"))
        {
            return;
        }

        collected = true;
        // Key-item functionality will be wired later.
        RunPickupDialogueIfPresent(other.transform);
        Destroy(gameObject);
    }

    private void RunPickupDialogueIfPresent(Transform player)
    {
        DialogueSystemTrigger dialogueTrigger = GetComponent<DialogueSystemTrigger>();
        if (dialogueTrigger == null)
        {
            dialogueTrigger = GetComponentInParent<DialogueSystemTrigger>();
        }

        if (dialogueTrigger == null)
        {
            return;
        }

        dialogueTrigger.conversationConversant = dialogueTrigger.transform;
        dialogueTrigger.OnUse(player);
    }
}
