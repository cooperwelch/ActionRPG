using System.Collections;
using UnityEngine;

/// <summary>
/// Scales overworld gameplay content around the hero to fake a camera zoom.
/// UI / management objects must stay outside <see cref="worldRoot"/>.
/// Duration matches <see cref="Fader"/> stepped fades so both can run in parallel.
/// </summary>
public class OverworldZoomTransition : MonoBehaviour
{
    [SerializeField] private bool zoomWhenEnteringOverworld = true;
    [SerializeField] private bool zoomWhenExitingOverworld = true;
    [SerializeField] private Transform worldRoot;
    [SerializeField] private Transform focusTarget;
    [SerializeField] private float zoomedInScale = 1.25f;
    [SerializeField] private float normalScale = 1f;
    [SerializeField] private bool freezeHeroDuringZoomOut = true;

    private Vector3 _focusWorld;
    private bool _isTransitioning;

    public bool ZoomWhenEnteringOverworld => zoomWhenEnteringOverworld;
    public bool ZoomWhenExitingOverworld => zoomWhenExitingOverworld;
    public bool IsTransitioning => _isTransitioning;
    public float Duration => Fader.SteppedFadeDuration;

    private void Awake()
    {
        if (worldRoot == null)
        {
            Debug.LogError("OverworldZoomTransition: worldRoot is not assigned.", this);
            enabled = false;
            return;
        }

        if (focusTarget == null)
        {
            GameObject hero = GameObject.FindGameObjectWithTag("OverworldHero");
            if (hero != null)
            {
                focusTarget = hero.transform;
            }
        }

        if (!zoomWhenEnteringOverworld)
        {
            ResetToNormalScale();
            return;
        }

        // Match the hero spawn point so the first frame is already zoomed in
        // around the correct location even if TopDownMovement.Awake has not run yet.
        _focusWorld = OverworldSubzoneContainer.LastEncounterPosition;
        ApplyScale(zoomedInScale);
    }

    private void Start()
    {
        if (zoomWhenEnteringOverworld)
        {
            StartCoroutine(ZoomOut());
        }
    }

    public IEnumerator ZoomOut()
    {
        if (!zoomWhenEnteringOverworld)
        {
            yield break;
        }

        yield return AnimateZoom(zoomedInScale, normalScale, easeOut: true, freezeHero: freezeHeroDuringZoomOut);
    }

    public IEnumerator ZoomIn()
    {
        if (!zoomWhenExitingOverworld)
        {
            yield break;
        }

        CaptureFocusFromTarget();
        yield return AnimateZoom(normalScale, zoomedInScale, easeOut: false, freezeHero: false);
    }

    private IEnumerator AnimateZoom(float fromScale, float toScale, bool easeOut, bool freezeHero)
    {
        if (worldRoot == null)
        {
            yield break;
        }

        TopDownMovement heroMovement = null;
        if (freezeHero && focusTarget != null)
        {
            heroMovement = focusTarget.GetComponent<TopDownMovement>();
            heroMovement?.StopMovement();

            var body = focusTarget.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.velocity = Vector2.zero;
            }
        }

        _isTransitioning = true;
        CaptureFocusFromTarget();

        float duration = Duration;
        float elapsed = 0f;

        ApplyScale(fromScale);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
            float eased = easeOut ? CubicEaseOut(t) : CubicEaseIn(t);
            ApplyScale(Mathf.LerpUnclamped(fromScale, toScale, eased));
            yield return null;
        }

        ApplyScale(toScale);

        if (Mathf.Approximately(toScale, normalScale))
        {
            ResetToNormalScale();
        }

        _isTransitioning = false;

        if (freezeHero)
        {
            heroMovement?.AllowMovement();
        }
    }

    private void CaptureFocusFromTarget()
    {
        if (focusTarget != null)
        {
            _focusWorld = focusTarget.position;
            _focusWorld.z = 0f;
            return;
        }

        _focusWorld = OverworldSubzoneContainer.LastEncounterPosition;
        _focusWorld.z = 0f;
    }

    private void ApplyScale(float scale)
    {
        worldRoot.localScale = Vector3.one * scale;
        // Keep the focus point fixed in world space while scaling around it.
        worldRoot.position = _focusWorld * (1f - scale);
    }

    private void ResetToNormalScale()
    {
        worldRoot.position = Vector3.zero;
        worldRoot.localScale = Vector3.one * normalScale;
    }

    private static float CubicEaseOut(float t)
    {
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    private static float CubicEaseIn(float t)
    {
        return t * t * t;
    }
}
