using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SeaSerpentBossAttackController : MonoBehaviour
{
    [SerializeField] private SeaSerpentBossController boss;
    [SerializeField] private float biteRangeOffsetX = 1.5f;
    [Tooltip("How close the serpent X must get to the player X to interrupt bite positioning.")]
    [SerializeField] private float biteOverlapThreshold = 0.15f;

    [Header("Acid Spit")]
    [SerializeField] private SeaSerpentAcidProjectile acidProjectilePrefab;
    [SerializeField] private Transform spitLeftAnchor;
    [SerializeField] private Transform spitRightAnchor;
    [Tooltip("The ship's deck collider. Projectiles land on its top edge, in the ship's local space so they follow the bob.")]
    [SerializeField] private BoxCollider2D shipFloor;
    [Tooltip("Raise the landing point above the deck (e.g. if the ship's rail hides the fire).")]
    [SerializeField] private float landingHeightOffset = 0f;
    [Tooltip("Keep landing spots this far in from each end of the deck collider.")]
    [SerializeField] private float deckEdgeMargin = 2.5f;
    [SerializeField] private int projectileCount = 3;
    [SerializeField] private float projectileFlightTime = 1.1f;
    [SerializeField] private float projectileGravity = 20f;
    [SerializeField] private float delayBetweenProjectiles = 0.15f;
    [SerializeField] private float spitWindupDelay = 0.4f;

    [Header("Lightning")]
    [SerializeField] private SeaSerpentLightningStrike lightningStrikePrefab;
    [SerializeField] private int lightningBoltCount = 4;
    [Tooltip("World width of one lightning column. 32px at 16 pixels per unit.")]
    [SerializeField] private float lightningBoltWidth = 2f;
    [Tooltip("Minimum empty space between neighboring columns. 16px at 16 pixels per unit.")]
    [SerializeField] private float lightningBoltGap = 1f;
    [Tooltip("Raise or lower the lightning columns relative to the deck. Independent of the acid landing height.")]
    [SerializeField] private float lightningHeightOffset = 0f;
    [SerializeField] private float lightningTelegraphDuration = 2f;
    [SerializeField] private float lightningStrikeDuration = 2f;
    [Tooltip("Match the player's Order in Layer in this scene.")]
    [SerializeField] private int lightningSortingOrder = 29;
    [Tooltip("Wood burst spawned where each bolt crosses the deck when the strike begins.")]
    [SerializeField] private GameObject lightningWoodChunksPrefab;

    private Coroutine activeAttackRoutine;
    private bool attackRunning;
    private bool lightningUnhittable;
    private readonly List<SeaSerpentLightningStrike> activeLightningStrikes = new List<SeaSerpentLightningStrike>();
    private readonly List<SeaSerpentAcidProjectile> activeAcid = new List<SeaSerpentAcidProjectile>();
    private bool extinguishAcid;

    public bool IsAttackRunning => attackRunning;
    public int LightningSortingOrder => lightningSortingOrder;

    // The center of the deck in world space, at the height where lightning columns land.
    public Vector3 GetShipCenterPoint()
    {
        if (shipFloor == null) return transform.position;
        return shipFloor.transform.TransformPoint(new Vector2(shipFloor.offset.x, GetLightningDeckTop()));
    }

    private void Awake()
    {
        if (boss == null) boss = GetComponent<SeaSerpentBossController>();
    }

    public void StartBiteAttack(Action onComplete, bool skipPositioning = false)
    {
        if (attackRunning) return;

        activeAttackRoutine = StartCoroutine(BiteRoutine(onComplete, skipPositioning));
    }

    public bool HasReachedOrCrossedPlayerX(float fromX, float toX)
    {
        if (!TryGetPlayerX(out float playerX)) return false;

        if (Mathf.Abs(fromX - playerX) <= biteOverlapThreshold) return true;
        if (Mathf.Abs(toX - playerX) <= biteOverlapThreshold) return true;

        return (fromX - playerX) * (toX - playerX) < 0f;
    }

    public void CancelAttack()
    {
        if (activeAttackRoutine != null)
        {
            StopCoroutine(activeAttackRoutine);
            activeAttackRoutine = null;
        }

        attackRunning = false;
        boss.AnimatorBridge.SetBiteHitboxActive(false);
        boss.AnimatorBridge.ResetBitePose();
        ClearLightningStrikes();
        RestoreLightningVulnerability();
    }

    public void StartLightningAttack(Action onComplete)
    {
        if (attackRunning) return;

        activeAttackRoutine = StartCoroutine(LightningRoutine(onComplete));
    }

    public void StartSpitAttack(Action onComplete)
    {
        if (attackRunning) return;

        activeAttackRoutine = StartCoroutine(SpitRoutine(onComplete));
    }

    private IEnumerator SpitRoutine(Action onComplete)
    {
        attackRunning = true;

        bool fromLeft = UnityEngine.Random.value < 0.5f;
        Transform anchor = fromLeft ? spitLeftAnchor : spitRightAnchor;
        // Face the ship: from the left side look right, from the right side look left.
        bool faceLeft = !fromLeft;

        boss.Motor.MoveToEasedArc(anchor.position, -boss.Motor.SpitArcHeight);

        if (!boss.AnimatorBridge.IsSideFacing)
        {
            boss.AnimatorBridge.PlayTurnSide(faceLeft);

            while (!boss.AnimatorBridge.IsTurnSideFinished())
            {
                yield return null;
            }
        }

        while (!boss.Motor.IsAtTarget())
        {
            yield return null;
        }

        // Figure-8 starts on arrival and stays on through the windup, spit, and side-idle hold.
        // The recover state's return arc turns it off.
        boss.Motor.StartIdle();

        yield return new WaitForSeconds(spitWindupDelay);

        boss.AnimatorBridge.PlaySpit(faceLeft);

        while (!boss.AnimatorBridge.HasSpitFired())
        {
            yield return null;
        }

        List<Vector2> targets = GetDeckTargets();
        // Spit the nearest spot first so the volley sweeps away from the serpent.
        if (!fromLeft) targets.Reverse();

        for (int i = 0; i < targets.Count; i++)
        {
            SpawnAcid(targets[i]);
            if (i < targets.Count - 1 && delayBetweenProjectiles > 0f)
            {
                yield return new WaitForSeconds(delayBetweenProjectiles);
            }
        }

        while (!boss.AnimatorBridge.IsSpitFinished())
        {
            yield return null;
        }

        attackRunning = false;
        activeAttackRoutine = null;
        onComplete?.Invoke();
    }

    private IEnumerator LightningRoutine(Action onComplete)
    {
        attackRunning = true;

        if (boss.AnimatorBridge.IsSideFacing)
        {
            boss.AnimatorBridge.PlayTurnFront();
            while (!boss.AnimatorBridge.IsTurnFrontFinished())
            {
                yield return null;
            }
        }

        boss.Motor.MoveTo(boss.CenterPosition);

        while (!boss.Motor.IsAtTarget())
        {
            yield return null;
        }

        // Figure-8 resumes as soon as the attack animation starts, and stays on through the strikes.
        boss.Motor.StartIdle();
        boss.Health.IsVulnerable = false;
        lightningUnhittable = true;

        boss.AnimatorBridge.PlayLightning();

        while (!boss.AnimatorBridge.HasLightningTelegraphFired())
        {
            yield return null;
        }

        SpawnLightningTelegraphs();

        yield return new WaitForSeconds(lightningTelegraphDuration);

        List<int> variants = GetShuffledStrikeVariants(activeLightningStrikes.Count);
        for (int i = 0; i < activeLightningStrikes.Count; i++)
        {
            if (activeLightningStrikes[i] == null) continue;

            activeLightningStrikes[i].Strike(variants[i]);
            SpawnLightningWoodChunks(activeLightningStrikes[i].transform.position.x);
        }

        yield return new WaitForSeconds(lightningStrikeDuration);

        // Bolts fade on their own and remove themselves when their dissipation clip finishes.
        for (int i = 0; i < activeLightningStrikes.Count; i++)
        {
            if (activeLightningStrikes[i] != null) activeLightningStrikes[i].Dissipate();
        }
        RestoreLightningVulnerability();

        while (!boss.AnimatorBridge.IsLightningFinished())
        {
            yield return null;
        }

        attackRunning = false;
        activeAttackRoutine = null;
        onComplete?.Invoke();
    }

    private void SpawnLightningTelegraphs()
    {
        ClearLightningStrikes();
        if (lightningStrikePrefab == null || shipFloor == null) return;

        List<float> localXs = GetLightningDeckXs();
        float top = GetLightningDeckTop();

        for (int i = 0; i < localXs.Count; i++)
        {
            // Sample the current deck point, then leave the column fixed in world space.
            Vector3 world = shipFloor.transform.TransformPoint(new Vector2(localXs[i], top));
            SeaSerpentLightningStrike strike = Instantiate(lightningStrikePrefab, world, Quaternion.identity);
            strike.SetSortingOrder(lightningSortingOrder);
            strike.ShowTelegraph();
            activeLightningStrikes.Add(strike);
        }
    }

    // One strike clip index per bolt, dealt evenly so a volley repeats clips as little as possible.
    private List<int> GetShuffledStrikeVariants(int count)
    {
        int variantCount = SeaSerpentLightningStrike.StrikeVariantCount;
        int start = UnityEngine.Random.Range(0, variantCount);
        var variants = new List<int>(count);

        // The random start varies which clip repeats.
        for (int i = 0; i < count; i++)
        {
            variants.Add((start + i) % variantCount);
        }

        // Shuffle which bolt gets which clip.
        for (int i = count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int temp = variants[i];
            variants[i] = variants[j];
            variants[j] = temp;
        }

        return variants;
    }

    private List<float> GetLightningDeckXs()
    {
        int count = Mathf.Max(1, lightningBoltCount);
        var xs = new List<float>(count);

        GetDeckXRange(out float left, out float right);
        float span = right - left;
        float minDistance = Mathf.Max(0.01f, lightningBoltWidth + lightningBoltGap);
        float required = minDistance * (count - 1);

        if (count == 1 || span <= required)
        {
            // Not enough room for the requested gap; spread them as far apart as the deck allows.
            for (int i = 0; i < count; i++)
            {
                float t = count > 1 ? (float)i / (count - 1) : 0.5f;
                xs.Add(Mathf.Lerp(left, right, t));
            }
            return xs;
        }

        // Random offsets in the leftover slack, then spread by the minimum separation.
        float slack = span - required;
        var offsets = new float[count];
        for (int i = 0; i < count; i++)
        {
            offsets[i] = UnityEngine.Random.Range(0f, slack);
        }
        System.Array.Sort(offsets);

        for (int i = 0; i < count; i++)
        {
            xs.Add(left + offsets[i] + i * minDistance);
        }

        return xs;
    }

    private void ClearLightningStrikes()
    {
        for (int i = 0; i < activeLightningStrikes.Count; i++)
        {
            if (activeLightningStrikes[i] != null)
            {
                Destroy(activeLightningStrikes[i].gameObject);
            }
        }

        activeLightningStrikes.Clear();
    }

    private void RestoreLightningVulnerability()
    {
        if (!lightningUnhittable) return;

        lightningUnhittable = false;
        if (boss != null && boss.Health != null)
        {
            boss.Health.IsVulnerable = true;
        }
    }

    // Evenly spaced landing points across the deck, in the ship's local space (left to right).
    private List<Vector2> GetDeckTargets()
    {
        var targets = new List<Vector2>(projectileCount);

        GetDeckXRange(out float left, out float right);
        float top = GetDeckTop();

        for (int i = 0; i < projectileCount; i++)
        {
            float t = projectileCount > 1 ? (float)i / (projectileCount - 1) : 0.5f;
            targets.Add(new Vector2(Mathf.Lerp(left, right, t), top));
        }

        return targets;
    }

    private void GetDeckXRange(out float left, out float right)
    {
        Vector2 center = shipFloor.offset;
        Vector2 half = shipFloor.size * 0.5f;
        left = center.x - half.x + deckEdgeMargin;
        right = center.x + half.x - deckEdgeMargin;
    }

    private float GetDeckTop()
    {
        Vector2 center = shipFloor.offset;
        Vector2 half = shipFloor.size * 0.5f;
        return center.y + half.y + landingHeightOffset;
    }

    private float GetLightningDeckTop()
    {
        Vector2 center = shipFloor.offset;
        Vector2 half = shipFloor.size * 0.5f;
        return center.y + half.y + lightningHeightOffset;
    }

    // One burst at the deck surface the bolt is crossing right now. Skipped if the bolt misses the deck.
    private void SpawnLightningWoodChunks(float worldX)
    {
        if (lightningWoodChunksPrefab == null || shipFloor == null) return;
        if (!TryGetDeckCrossing(worldX, out Vector3 point)) return;

        GameObject woodChunks = Instantiate(lightningWoodChunksPrefab, point, Quaternion.identity);
        ParticleSystem particles = woodChunks.GetComponent<ParticleSystem>();
        if (particles == null)
        {
            Destroy(woodChunks);
            return;
        }

        particles.Play();
        float lifetime = particles.main.startLifetime.constantMax;
        Destroy(woodChunks, particles.main.duration + lifetime);
    }

    // The ship bobs and tilts, so the deck's top edge is a slanted line. Find where bolt X crosses it.
    private bool TryGetDeckCrossing(float worldX, out Vector3 point)
    {
        point = Vector3.zero;

        Vector2 center = shipFloor.offset;
        Vector2 half = shipFloor.size * 0.5f;
        Vector3 left = shipFloor.transform.TransformPoint(new Vector2(center.x - half.x, center.y + half.y));
        Vector3 right = shipFloor.transform.TransformPoint(new Vector2(center.x + half.x, center.y + half.y));

        float span = right.x - left.x;
        if (Mathf.Abs(span) < 0.0001f) return false;

        float t = (worldX - left.x) / span;
        if (t < 0f || t > 1f) return false;

        point = Vector3.Lerp(left, right, t);
        return true;
    }

    private void SpawnAcid(Vector2 localTarget)
    {
        Vector3 origin = boss.AnimatorBridge.SpitOriginPosition;
        SeaSerpentAcidProjectile acid = Instantiate(acidProjectilePrefab, origin, Quaternion.identity);
        acid.Launch(origin, shipFloor.transform, localTarget, projectileFlightTime, projectileGravity);
        activeAcid.RemoveAll(existing => existing == null);
        activeAcid.Add(acid);
        if (extinguishAcid) acid.Extinguish();
    }

    // Burns out all current acid and any acid spawned afterward.
    public void ExtinguishAcid()
    {
        extinguishAcid = true;
        foreach (SeaSerpentAcidProjectile acid in activeAcid)
        {
            if (acid != null) acid.Extinguish();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (shipFloor == null) return;

        Gizmos.color = Color.green;
        foreach (Vector2 local in GetDeckTargets())
        {
            Gizmos.DrawWireSphere(shipFloor.transform.TransformPoint(local), 0.3f);
        }
    }

    private IEnumerator BiteRoutine(Action onComplete, bool skipPositioning)
    {
        attackRunning = true;

        if (boss.AnimatorBridge.IsSideFacing)
        {
            boss.AnimatorBridge.PlayTurnFront();
            while (!boss.AnimatorBridge.IsTurnFrontFinished())
            {
                yield return null;
            }
        }

        if (!skipPositioning)
        {
            Vector3 bitePosition = GetBitePosition();
            float previousX = boss.transform.position.x;

            if (!HasReachedOrCrossedPlayerX(previousX, previousX))
            {
                boss.Motor.MoveToArc(bitePosition, boss.Motor.BiteArcHeight, ArcEase.Linear);

                while (!boss.Motor.IsAtTarget())
                {
                    yield return null;

                    float currentX = boss.transform.position.x;
                    if (HasReachedOrCrossedPlayerX(previousX, currentX))
                    {
                        boss.Motor.StopMove();
                        break;
                    }

                    previousX = currentX;
                }
            }
        }

        boss.AnimatorBridge.PlayBite();

        while (!boss.AnimatorBridge.IsBiteFinished())
        {
            yield return null;
        }

        attackRunning = false;
        activeAttackRoutine = null;
        onComplete?.Invoke();
    }

    private bool TryGetPlayerX(out float playerX)
    {
        Transform player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (player == null)
        {
            playerX = 0f;
            return false;
        }

        playerX = player.position.x;
        return true;
    }

    private Vector3 GetBitePosition()
    {
        Transform player = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (player == null)
        {
            return boss.transform.position;
        }

        Vector3 playerPos = player.position;

        //float offset = playerPos.x < boss.transform.position.x
        //    ? -biteRangeOffsetX
        //    : biteRangeOffsetX;

        return new Vector3(
            playerPos.x,
            boss.transform.position.y,
            boss.transform.position.z
        );
    }
}
