using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Environmental brazier checkpoint. On player enter: save PlayerState + WorldState and
// become the sole active checkpoint. Visual states: Inactive, Activating, Active.
public class Checkpoint : MonoBehaviour
{
    private static readonly int InactiveState = Animator.StringToHash("Inactive");
    private static readonly int ActivatingState = Animator.StringToHash("Activating");
    private static readonly int ActiveState = Animator.StringToHash("Active");

    [SerializeField] private string uniqueId;
    [SerializeField] private Transform spawnMarker;
    [SerializeField] private OverworldSubzoneContainer.PlayerDirection facingDirection =
        OverworldSubzoneContainer.PlayerDirection.Right;

    private Animator animator;
    private bool isActiveVisual;
    private bool isActivating;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        if (string.IsNullOrEmpty(uniqueId))
        {
            Debug.LogWarning($"Checkpoint on '{name}' has an empty uniqueId.", this);
        }

        if (CheckpointSystem.HasCheckpoint && CheckpointSystem.ActiveCheckpointId == uniqueId)
        {
            SetActiveVisualImmediate();
        }
        else
        {
            SetInactiveVisual();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player") || isActivating)
        {
            return;
        }

        // Respawn placed the player inside this active checkpoint's trigger: keep the
        // restored snapshot and skip toast / activating anim / SFX until they leave.
        if (CheckpointSystem.ShouldSuppressTrigger(uniqueId))
        {
            return;
        }

        bool alreadyActive = CheckpointSystem.HasCheckpoint
            && CheckpointSystem.ActiveCheckpointId == uniqueId;

        Vector2 spawnPosition = spawnMarker != null
            ? (Vector2)spawnMarker.position
            : (Vector2)transform.position;

        CheckpointSystem.Activate(
            uniqueId,
            SceneManager.GetActiveScene().name,
            spawnPosition,
            facingDirection);

        DeactivateOtherCheckpointsInScene();

        // Re-walking an already-active checkpoint still saves, but does not replay
        // the lighting anim / SFX.
        if (alreadyActive)
        {
            SetActiveVisualImmediate();
            return;
        }

        StartCoroutine(PlayActivationSequence());
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player"))
        {
            return;
        }

        CheckpointSystem.ClearSuppressTrigger(uniqueId);
    }

    public void SetInactiveVisual()
    {
        isActivating = false;
        isActiveVisual = false;
        if (animator != null)
        {
            animator.Play(InactiveState, 0, 0f);
        }
    }

    private void SetActiveVisualImmediate()
    {
        isActivating = false;
        isActiveVisual = true;
        if (animator != null)
        {
            animator.Play(ActiveState, 0, 0f);
        }
    }

    private IEnumerator PlayActivationSequence()
    {
        isActivating = true;
        isActiveVisual = false;

        SubzoneAudioManager audio = FindAnyObjectByType<SubzoneAudioManager>();
        if (audio != null)
        {
            audio.PlayCheckpoint();
        }

        if (animator != null)
        {
            animator.Play(ActivatingState, 0, 0f);
            yield return null;

            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            float duration = info.length;
            if (duration <= 0f)
            {
                duration = 0.6f;
            }

            yield return new WaitForSeconds(duration);
        }

        SetActiveVisualImmediate();
    }

    private void DeactivateOtherCheckpointsInScene()
    {
        Checkpoint[] checkpoints = FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);
        foreach (Checkpoint checkpoint in checkpoints)
        {
            if (checkpoint != null && checkpoint != this)
            {
                checkpoint.SetInactiveVisual();
            }
        }
    }
}
