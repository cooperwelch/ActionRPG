using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class ObsidianOreCache : MonoBehaviour, IBreakable
{
    private const float DropLaunchSpeedY = 6f;
    private const float DropMinHorizontalSpeed = 0.5f;
    private const float DropMaxHorizontalSpeed = 2f;

    [Header("Persistence")]
    [SerializeField] private string uniqueId;

    [Header("Hits")]
    [SerializeField] private int hitsToBreak = 3;
    [SerializeField] private Sprite[] stageSprites;
    [SerializeField] private float hitInvulnerabilityDuration = 0.35f;

    [Header("Drop")]
    [SerializeField] private ObsidianOrePickup obsidianOrePrefab;
    [SerializeField] private float spawnOffsetY = 0.25f;

    [Header("FX")]
    [SerializeField] private GameObject hitFXObject;
    [SerializeField] private GameObject destroyedFXObject;

    [Header("Collision")]
    [SerializeField] private bool blocksPlayer = true;
    [SerializeField] private Collider2D bodyCollider;

    private SpriteRenderer spriteRenderer;
    private int hitsTaken;
    private float invulnerableUntil;
    private bool isDestroyed;

    public BreakableKind Kind => BreakableKind.Standard;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(uniqueId))
        {
            Debug.LogWarning($"ObsidianOreCache '{name}' needs a uniqueId for persistence.", this);
        }
        else if (PlayerStats.IsObsidianOreCacheDestroyed(uniqueId))
        {
            gameObject.SetActive(false);
            return;
        }

        spriteRenderer = GetComponent<SpriteRenderer>();
        hitsToBreak = Mathf.Max(1, hitsToBreak);
        if (bodyCollider != null)
        {
            bodyCollider.enabled = blocksPlayer;
        }

        ApplyStageSprite();
    }

    public void Hit(float damageDirection)
    {
        if (isDestroyed || Time.time < invulnerableUntil)
        {
            return;
        }

        hitsTaken++;
        invulnerableUntil = Time.time + hitInvulnerabilityDuration;

        if (hitFXObject != null)
        {
            Instantiate(hitFXObject, transform.position, Quaternion.identity);
        }

        if (hitsTaken >= hitsToBreak)
        {
            DestroyCache(damageDirection);
            return;
        }

        ApplyStageSprite();
    }

    private void ApplyStageSprite()
    {
        if (stageSprites == null || stageSprites.Length == 0)
        {
            return;
        }

        // Ore-cache style: [0] pristine, [1] after first hit, [2] after second, etc.
        int spriteIndex = Mathf.Clamp(hitsTaken, 0, stageSprites.Length - 1);
        if (stageSprites[spriteIndex] != null)
        {
            spriteRenderer.sprite = stageSprites[spriteIndex];
        }
    }

    private void DestroyCache(float damageDirection)
    {
        isDestroyed = true;
        PlayerStats.MarkObsidianOreCacheDestroyed(uniqueId);
        SpawnObsidianDrop(damageDirection);

        if (destroyedFXObject != null)
        {
            Instantiate(destroyedFXObject, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }

    private void SpawnObsidianDrop(float damageDirection)
    {
        if (obsidianOrePrefab == null)
        {
            Debug.LogWarning($"ObsidianOreCache '{name}' is missing obsidianOrePrefab.", this);
            return;
        }

        Vector3 spawnPosition = transform.position + new Vector3(0f, spawnOffsetY, 0f);
        ObsidianOrePickup drop = Instantiate(obsidianOrePrefab, spawnPosition, Quaternion.identity);

        float horizontalSign = damageDirection < 0f ? -1f : 1f;
        float horizontal = Random.Range(DropMinHorizontalSpeed, DropMaxHorizontalSpeed) * horizontalSign;
        Vector2 velocity = new Vector2(horizontal, DropLaunchSpeedY);

        Collider2D cacheCollider = bodyCollider != null ? bodyCollider : GetComponent<Collider2D>();
        drop.Launch(velocity, cacheCollider);
    }
}
