using System.Collections;
using PixelCrushers.DialogueSystem;
using UnityEngine;

public class TempleFoodTable : MonoBehaviour
{
    private const string EatConfirmMessage = "A table of fresh food. Eat?";
    private const string HealthRestoredMessage = "Health restored";
    private const float PostConfirmDelay = 0.5f;

    [SerializeField] private GameObject toolTipIcon;

    private SpriteRenderer tooltipSpriteRenderer;
    private Transform playerInRange;
    private bool interactionInProgress;

    private void Awake()
    {
        if (toolTipIcon != null)
        {
            tooltipSpriteRenderer = toolTipIcon.GetComponent<SpriteRenderer>();
        }
    }

    private void Update()
    {
        if (playerInRange == null || interactionInProgress || GameplayUI.IsBlocking)
        {
            return;
        }

        if (UpPressed() && !DialogueManager.IsConversationActive)
        {
            TryInteract();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerInRange = other.transform;
        if (!isActiveAndEnabled)
        {
            return;
        }

        StopAllCoroutines();
        StartCoroutine(ShowTooltip());
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerInRange = null;
        if (!isActiveAndEnabled)
        {
            HideTooltipImmediate();
            return;
        }

        StopAllCoroutines();
        StartCoroutine(HideTooltip());
    }

    private void TryInteract()
    {
        if (interactionInProgress || DialogueManager.IsConversationActive || GameplayUI.IsBlocking)
        {
            return;
        }

        SharedDialogUI dialog = SharedDialogUI.Instance;
        if (dialog == null)
        {
            return;
        }

        interactionInProgress = true;
        HideTooltipImmediate();
        GameplayUI.FreezePlayer();

        dialog.ShowConfirm(EatConfirmMessage, confirmed =>
        {
            if (!confirmed)
            {
                interactionInProgress = false;
                GameplayUI.UnfreezePlayer();
                return;
            }

            StartCoroutine(RestoreHealthSequence());
        }, managePlayerFreeze: false);
    }

    private IEnumerator RestoreHealthSequence()
    {
        // Keep gameplay blocked while healing between dialogs.
        GameplayUI.IsConfirmDialogOpen = true;

        PlayerStats.Heal(PlayerStats.HealthCapacity);

        SubzoneHUD hud = FindObjectOfType<SubzoneHUD>();
        if (hud != null)
        {
            hud.RefreshPlayerHealthMeter();
        }

        yield return new WaitForSeconds(PostConfirmDelay);

        SharedDialogUI dialog = SharedDialogUI.Instance;
        if (dialog == null)
        {
            interactionInProgress = false;
            GameplayUI.UnfreezePlayer();
            yield break;
        }

        dialog.ShowMessage(HealthRestoredMessage, () =>
        {
            interactionInProgress = false;
            GameplayUI.UnfreezePlayer();
        }, managePlayerFreeze: false);
    }

    private void HideTooltipImmediate()
    {
        StopAllCoroutines();
        if (tooltipSpriteRenderer == null)
        {
            return;
        }

        tooltipSpriteRenderer.color = new Color(
            tooltipSpriteRenderer.color.r,
            tooltipSpriteRenderer.color.g,
            tooltipSpriteRenderer.color.b,
            0f
        );
    }

    private static bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player");
    }

    private static bool UpPressed()
    {
        return Input.GetKeyDown(KeyCode.UpArrow)
            || Input.GetAxisRaw("DPadY") == 1
            || Input.GetAxisRaw("Vertical") == 1;
    }

    private IEnumerator ShowTooltip()
    {
        if (tooltipSpriteRenderer == null)
        {
            yield break;
        }

        float duration = 0.2f;
        float elapsedTime = 0f;
        float colorAlphaStartingValue = tooltipSpriteRenderer.color.a;

        while (tooltipSpriteRenderer.color.a < 1f)
        {
            float colorAlpha = Mathf.Lerp(colorAlphaStartingValue, 1f, elapsedTime / duration);
            tooltipSpriteRenderer.color = new Color(
                tooltipSpriteRenderer.color.r,
                tooltipSpriteRenderer.color.g,
                tooltipSpriteRenderer.color.b,
                colorAlpha
            );
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        tooltipSpriteRenderer.color = new Color(
            tooltipSpriteRenderer.color.r,
            tooltipSpriteRenderer.color.g,
            tooltipSpriteRenderer.color.b,
            1f
        );
    }

    private IEnumerator HideTooltip()
    {
        if (tooltipSpriteRenderer == null)
        {
            yield break;
        }

        float duration = 0.2f;
        float elapsedTime = 0f;
        float colorAlphaStartingValue = tooltipSpriteRenderer.color.a;

        while (tooltipSpriteRenderer.color.a > 0f)
        {
            float colorAlpha = Mathf.Lerp(colorAlphaStartingValue, 0f, elapsedTime / duration);
            tooltipSpriteRenderer.color = new Color(
                tooltipSpriteRenderer.color.r,
                tooltipSpriteRenderer.color.g,
                tooltipSpriteRenderer.color.b,
                colorAlpha
            );
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        tooltipSpriteRenderer.color = new Color(
            tooltipSpriteRenderer.color.r,
            tooltipSpriteRenderer.color.g,
            tooltipSpriteRenderer.color.b,
            0f
        );
    }
}
