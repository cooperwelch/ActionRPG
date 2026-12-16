using PixelCrushers.DialogueSystem;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class ObsidianOrePickup : MonoBehaviour
{
    [SerializeField] private int obsidianAmount = 1;

    private bool collected;

    public void Launch(Vector2 velocity, Collider2D ignoreCollider)
    {
        Rigidbody2D rigidBody = GetComponent<Rigidbody2D>();
        rigidBody.velocity = velocity;

        Collider2D oreCollider = GetComponent<Collider2D>();
        if (ignoreCollider != null && oreCollider != null)
        {
            Physics2D.IgnoreCollision(oreCollider, ignoreCollider);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryCollect(collision.gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other.gameObject);
    }

    private void TryCollect(GameObject other)
    {
        if (collected || !other.CompareTag("Player"))
        {
            return;
        }

        collected = true;
        PlayerStats.AddObsidianOre(obsidianAmount);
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
