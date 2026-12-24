using UnityEngine;

// Lightning column for the Sea Serpent's lightning attack.
// The Telegraph clip loops as a harmless warning; a Strike clip loops while the column damages the player on contact.
// When the strike phase ends, the matching Dissipation clip plays once and the column removes itself.
// Telegraph and strike lengths are controlled by SeaSerpentBossAttackController. Dissipation length comes from its clip.
// The root position is the bottom of the column.
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Animator))]
public class SeaSerpentLightningStrike : MonoBehaviour
{
    private static readonly int TelegraphState = Animator.StringToHash("Telegraph");
    private static readonly int[] StrikeStates =
    {
        Animator.StringToHash("Strike1"),
        Animator.StringToHash("Strike2"),
        Animator.StringToHash("Strike3")
    };
    private static readonly int[] DissipationStates =
    {
        Animator.StringToHash("Dissipation1"),
        Animator.StringToHash("Dissipation2"),
        Animator.StringToHash("Dissipation3")
    };
    private static readonly string[] DissipationStateNames = { "Dissipation1", "Dissipation2", "Dissipation3" };

    public static int StrikeVariantCount => StrikeStates.Length;

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField] private BoxCollider2D hitbox;
    [SerializeField] private int damage = 1;

    private bool damaging;
    private int strikeVariant;
    private bool dissipating;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (animator == null) animator = GetComponent<Animator>();
        if (hitbox == null) hitbox = GetComponent<BoxCollider2D>();

        hitbox.isTrigger = true;
        ShowTelegraph();
    }

    public void ShowTelegraph()
    {
        damaging = false;
        if (hitbox != null) hitbox.enabled = false;
        if (animator != null) animator.Play(TelegraphState, 0, 0f);
    }

    // variant is a zero-based index into StrikeStates.
    public void Strike(int variant)
    {
        damaging = true;
        strikeVariant = Mathf.Clamp(variant, 0, StrikeStates.Length - 1);

        if (animator != null) animator.Play(StrikeStates[strikeVariant], 0, 0f);
        if (hitbox != null) hitbox.enabled = true;
    }

    // Plays the dissipation clip that matches this bolt's strike clip, then the bolt removes itself.
    public void Dissipate()
    {
        damaging = false;
        dissipating = true;
        if (hitbox != null) hitbox.enabled = false;
        if (animator != null) animator.Play(DissipationStates[strikeVariant], 0, 0f);
    }

    private void Update()
    {
        if (!dissipating || animator == null) return;

        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
        if (!info.IsName(DissipationStateNames[strikeVariant])) return;

        if (info.normalizedTime >= 1f)
        {
            Destroy(gameObject);
        }
    }

    public void SetSortingOrder(int sortingOrder)
    {
        if (spriteRenderer != null) spriteRenderer.sortingOrder = sortingOrder;
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!damaging) return;
        if (hitbox != null && !hitbox.enabled) return;
        if (!collision.CompareTag("Player")) return;
        if (!collision.TryGetComponent<IDamageable>(out var player)) return;

        player.Damage(damage, Utilities.DamageDirection(gameObject, collision.gameObject));
    }
}
