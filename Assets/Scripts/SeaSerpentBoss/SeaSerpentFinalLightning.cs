using UnityEngine;

// Cosmetic bolt for the Sea Serpent's finale. One clip holds the telegraph and then the strike.
// An animation event on that clip marks the moment the bolt hits.
[RequireComponent(typeof(Animator))]
public class SeaSerpentFinalLightning : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;

    public event System.Action Struck;
    public bool HasStruck { get; private set; }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (animator == null) animator = GetComponent<Animator>();
    }

    public void SetSortingOrder(int sortingOrder)
    {
        if (spriteRenderer != null) spriteRenderer.sortingOrder = sortingOrder;
    }

    private void Update()
    {
        if (HasStruck || animator == null) return;

        // Fallback in case a replacement clip is missing its OnStrikeImpact event.
        if (animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f)
        {
            Debug.LogWarning("SeaSerpentFinalLightning: clip finished without an OnStrikeImpact event.", this);
            OnStrikeImpact();
        }
    }

    // Animation event (lightning_final): the bolt hits the ship.
    public void OnStrikeImpact()
    {
        if (HasStruck) return;

        HasStruck = true;
        Struck?.Invoke();
    }
}
