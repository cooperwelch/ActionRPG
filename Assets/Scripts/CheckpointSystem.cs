using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Public API for checkpoint activate / restore.
// Snapshots live in GameState.Current.checkpoint; game code should use this rather than
// touching GameState directly.
public static class CheckpointSystem
{
    private static CheckpointState C => GameState.Current.checkpoint;

    // One-shot flag: set by RestoreAndGetContinueScene, consumed by SubzoneLevelManager.
    private static bool pendingRespawn;

    // After a checkpoint respawn, ignore OnTriggerEnter for this id until the player
    // leaves that trigger (or another Activate runs). Prevents re-save on spawn overlap.
    private static string suppressTriggerCheckpointId;

    public static bool HasCheckpoint => C.hasCheckpoint;

    public static string ActiveCheckpointId => C.hasCheckpoint ? C.activeCheckpointId : null;

    // Fired after a successful Activate (braziers and scripted saves).
    public static event Action CheckpointActivated;

    public static bool PendingRespawn => pendingRespawn;

    public static Vector2 RespawnPosition => C.position;

    public static OverworldSubzoneContainer.PlayerDirection RespawnFacing => C.facing;

    public static bool ShouldSuppressTrigger(string checkpointId)
    {
        return !string.IsNullOrEmpty(suppressTriggerCheckpointId)
            && suppressTriggerCheckpointId == checkpointId;
    }

    public static void ClearSuppressTrigger(string checkpointId)
    {
        if (ShouldSuppressTrigger(checkpointId))
        {
            suppressTriggerCheckpointId = null;
        }
    }

    public static void Activate(
        string checkpointId,
        string sceneName,
        Vector2 position,
        OverworldSubzoneContainer.PlayerDirection facing)
    {
        if (string.IsNullOrEmpty(checkpointId) || string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("CheckpointSystem.Activate: checkpointId and sceneName are required.");
            return;
        }

        C.hasCheckpoint = true;
        C.activeCheckpointId = checkpointId;
        C.sceneName = sceneName;
        C.position = position;
        C.facing = facing;
        C.playerSnapshot = GameState.Current.player.Clone();
        C.worldSnapshot = GameState.Current.world.Clone();
        suppressTriggerCheckpointId = null;
        CheckpointActivated?.Invoke();
    }

    public static void ActivateAtPlayer(string checkpointId, PlayerMovement player)
    {
        if (player == null)
        {
            Debug.LogWarning("CheckpointSystem.ActivateAtPlayer: player is null.");
            return;
        }

        Activate(
            checkpointId,
            SceneManager.GetActiveScene().name,
            player.transform.position,
            player.FacingDirection);
    }

    // Restores live player + world from the stored snapshots (via fresh clones) and
    // marks the next scene load as a checkpoint respawn. Returns the scene to load,
    // or null if no checkpoint exists.
    public static string RestoreAndGetContinueScene()
    {
        if (!C.hasCheckpoint || C.playerSnapshot == null || C.worldSnapshot == null)
        {
            return null;
        }

        GameState.Current.player = C.playerSnapshot.Clone();
        GameState.Current.world = C.worldSnapshot.Clone();
        pendingRespawn = true;
        return C.sceneName;
    }

    public static bool TryConsumePendingRespawn(
        out Vector2 position,
        out OverworldSubzoneContainer.PlayerDirection facing)
    {
        if (!pendingRespawn || !C.hasCheckpoint)
        {
            position = Vector2.zero;
            facing = OverworldSubzoneContainer.PlayerDirection.Right;
            return false;
        }

        pendingRespawn = false;
        position = C.position;
        facing = C.facing;
        suppressTriggerCheckpointId = C.activeCheckpointId;
        return true;
    }
}
