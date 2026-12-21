using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Cyclops : MonoBehaviour, IDamageable
{
    public enum AttackType
    {
        ThrowBoulder, Smash, Swipe, Charge
    }

    public AttackType[] autoAttackTypes = { AttackType.ThrowBoulder, AttackType.Smash };

    [SerializeField] private GameObject boulder;
    [SerializeField] private Transform boulderSpawn;
    [SerializeField] private GameObject cyclopsEyePrefab;
    [SerializeField] private Transform cyclopsEyeSpawn;
    [SerializeField] private SubzoneHUD subzoneHUD;
    [SerializeField] private SubzoneAudioManager audioManager;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private SandWave sandWave;
    [SerializeField] private Transform swipeAttackPoint;
    [SerializeField] private SpriteFlash damageFlash;
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private float swipeLungeDistance = 3f;
    [SerializeField] private float swipeLungeDuration = 0.375f;
    [SerializeField] private float chargeSpeed = 5f;
    [SerializeField] private float chargeOvershootDistance = 2f;
    [SerializeField] private BoxCollider2D[] fightWallColliders;
    [SerializeField] private float walkStepPauseDuration = 0.3f;
    [SerializeField] private float walkStepShakeDuration = 0.25f;
    [SerializeField] private float walkStepShakeAmplitude = 1f;
    [SerializeField] private float swipeIdleDuration = 0.5f;
    [SerializeField] private float smashIdleDuration = 2.5f;
    [SerializeField] private float chargeIdleDuration = 1.5f;
    [SerializeField] private float elevatedPlayerHeightOffset = 1f;
    [SerializeField] private float aimedBoulderFlightTime = 0.85f;
    [SerializeField] private float aimedBoulderMaxSpeed = 18f;
    [SerializeField] private GameObject walkStepSmashFxPrefab;
    [SerializeField] private Transform[] walkStepFootPoints;

    private Animator _animator;
    private Rigidbody2D _rb;
    private bool shouldWalk = true;
    [SerializeField] private int maxHealth = 14;
    public int MaxHealth => maxHealth;
    public int health { get; private set; }
    private SpriteRenderer _spriteRenderer;
    private bool isAttacking = false;
    private bool isKneeling = false;
    private bool isLunging = false;
    private bool isCharging = false;
    private bool isWalkStepPaused = false;
    private float chargeDirection = 0f;
    private float swipeLungeDirection = 0f;
    private float swipeLungeElapsed = 0f;
    private float swipeLungeBaseSpeed = 0f;
    private bool chargeRecoveryCompleted = false;
    private bool pendingWalkDirectionReverse = false;
    private float lastWalkDirection = -1f;
    private int walkStepFootIndex = 0;
    private Coroutine kneelFlash;
    private Coroutine walkStepPauseCoroutine;
    private Coroutine resumeWalkingCoroutine;
    private Collider2D _collider;
    private const int PLAYER_COLLISION_LAYER = 1;

    public bool IsBusy => isAttacking;
    public bool IsCharging => isCharging;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _collider = GetComponent<Collider2D>();
        health = maxHealth;
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (isAttacking)
        {
            return;
        }

        FacePlayer();
    }

    private void FixedUpdate()
    {
        // Lunge must update even if a walk-step pause flag was left set,
        // otherwise EndSwipeLunge can wait forever on isLunging.
        if (isLunging)
        {
            UpdateSwipeLungeMovement();
            return;
        }

        if (isWalkStepPaused)
        {
            _rb.velocity = new Vector2(0f, _rb.velocity.y);
            return;
        }

        if (isCharging)
        {
            UpdateChargeMovement();
            return;
        }
    }

    private void UpdateSwipeLungeMovement()
    {
        swipeLungeElapsed += Time.fixedDeltaTime;
        float duration = Mathf.Max(0.01f, swipeLungeDuration);
        float t = Mathf.Clamp01(swipeLungeElapsed / duration);
        // Derivative of cubic ease-out (1 - (1-t)^3) => 3(1-t)^2: fast start, ease to stop.
        float easeOutSpeedFactor = 3f * (1f - t) * (1f - t);
        float speed = swipeLungeBaseSpeed * easeOutSpeedFactor;
        _rb.velocity = new Vector2(swipeLungeDirection * speed, _rb.velocity.y);

        if (t >= 1f)
        {
            isLunging = false;
            _rb.velocity = Vector2.zero;
        }
    }

    public void Move(float direction)
    {
        if (isWalkStepPaused)
        {
            _rb.velocity = new Vector2(0f, _rb.velocity.y);
            return;
        }

        if (shouldWalk && !isLunging && !isCharging)
        {
            lastWalkDirection = Mathf.Sign(direction);
            if (lastWalkDirection == 0f)
            {
                lastWalkDirection = 1f;
            }

            _animator.SetBool("isWalking", true);

            // Only move once the walk clip is active — avoids sliding in idle.
            if (IsInWalkState())
            {
                _rb.velocity = new Vector2(lastWalkDirection * walkSpeed, _rb.velocity.y);
            }
            else
            {
                _rb.velocity = new Vector2(0f, _rb.velocity.y);
            }
        }
    }

    // Called by the boss state machine after unlock when not proximity-swiping.
    public void EnterWalkAnimation()
    {
        _animator.SetBool("isWalking", true);
        // Avoid restarting walk (and the t=0 OnWalkStep) if already in the walk state.
        if (!IsInWalkState())
        {
            _animator.Play("cyclops_walk", 0, 0f);
        }
        // Still overlapping a wall after an attack? Enter won't fire again — re-check here.
        RequestWalkReverseIfTouchingFightWall();
    }

    public bool ConsumeWalkDirectionReverseRequest()
    {
        if (!pendingWalkDirectionReverse)
        {
            return false;
        }

        pendingWalkDirectionReverse = false;
        return true;
    }

    // Animation event on cyclops_walk footfalls
    public void OnWalkStep()
    {
        if (isAttacking || isCharging || !shouldWalk)
        {
            return;
        }

        SpawnWalkStepSmashFx();

        if (walkStepPauseCoroutine != null)
        {
            StopCoroutine(walkStepPauseCoroutine);
        }

        walkStepPauseCoroutine = StartCoroutine(WalkStepPause());
    }

    private void SpawnWalkStepSmashFx()
    {
        if (walkStepSmashFxPrefab == null || walkStepFootPoints == null || walkStepFootPoints.Length == 0)
        {
            return;
        }

        Transform foot = walkStepFootPoints[walkStepFootIndex % walkStepFootPoints.Length];
        walkStepFootIndex = (walkStepFootIndex + 1) % walkStepFootPoints.Length;
        if (foot == null)
        {
            return;
        }

        GameObject fx = Instantiate(walkStepSmashFxPrefab, foot.position, Quaternion.identity);
        // Mirror with Cyclops facing (positive scale.x faces left).
        Vector3 scale = fx.transform.localScale;
        float facingSign = Mathf.Sign(transform.localScale.x);
        if (facingSign == 0f)
        {
            facingSign = 1f;
        }
        scale.x = Mathf.Abs(scale.x) * facingSign;
        fx.transform.localScale = scale;
    }

    private IEnumerator WalkStepPause()
    {
        isWalkStepPaused = true;
        _rb.velocity = new Vector2(0f, _rb.velocity.y);
        _animator.speed = 0f;
        cameraShake.ShakeCamera(walkStepShakeDuration, walkStepShakeAmplitude);

        yield return new WaitForSeconds(walkStepPauseDuration);

        isWalkStepPaused = false;
        _animator.speed = 1f;
        walkStepPauseCoroutine = null;
    }

    private void ClearWalkStepPause()
    {
        if (walkStepPauseCoroutine != null)
        {
            StopCoroutine(walkStepPauseCoroutine);
            walkStepPauseCoroutine = null;
        }

        isWalkStepPaused = false;
        if (_animator != null)
        {
            _animator.speed = 1f;
        }
    }

    public void SetFightWallColliders(BoxCollider2D[] walls)
    {
        fightWallColliders = walls;
    }

    public bool ConsumeChargeRecoveryCompleted()
    {
        if (!chargeRecoveryCompleted)
        {
            return false;
        }

        chargeRecoveryCompleted = false;
        return true;
    }

    public void FlipSprite()
    {
        transform.localScale = new Vector2(transform.localScale.x * -1, transform.localScale.y);
    }

    public void DisableCollider()
    {
        _collider.enabled = false;
    }

    public void Roar()
    {
        _animator.SetTrigger("roar");
    }

    private void FacePlayer()
    {
        if ((playerTransform.position.x > transform.position.x) && transform.localScale.x > 0)
        {
            FlipSprite();
        }
        else if ((playerTransform.position.x < transform.position.x) && transform.localScale.x < 0)
        {
            FlipSprite();
        }
    }

    private void FaceDirection(float direction)
    {
        if (direction == 0f)
        {
            return;
        }

        // Positive localScale.x faces left; negative faces right.
        if (direction > 0f && transform.localScale.x > 0f)
        {
            FlipSprite();
        }
        else if (direction < 0f && transform.localScale.x < 0f)
        {
            FlipSprite();
        }
    }

    public bool IsPlayerElevated()
    {
        return GetPlayerCenter().y >= transform.position.y + elevatedPlayerHeightOffset;
    }

    private Vector2 GetPlayerCenter()
    {
        if (playerTransform != null)
        {
            Collider2D playerCollider = playerTransform.GetComponentInChildren<Collider2D>();
            if (playerCollider != null && playerCollider.enabled)
            {
                return playerCollider.bounds.center;
            }

            return playerTransform.position;
        }

        return transform.position;
    }

    private void ThrowBoulder()
    {
        FacePlayer();
        shouldWalk = false;
        _rb.velocity = Vector2.zero;
        _animator.SetBool("isWalking", false);
        _animator.SetTrigger("throwBoulder");
    }

    public void ThrowBoulderAnimationSpawnFrame()
    {
        GameObject spawnedBoulder = Instantiate(boulder, boulderSpawn.position, Quaternion.identity);
        Boulder boulderInstance = spawnedBoulder.GetComponent<Boulder>();
        boulderInstance.audioManager = audioManager;
        boulderInstance.hud = subzoneHUD;
        boulderInstance.cameraShake = cameraShake;

        Rigidbody2D boulderRb = spawnedBoulder.GetComponent<Rigidbody2D>();
        FacePlayer();
        boulderRb.velocity = CalculateAimedBoulderVelocity(boulderSpawn.position, GetPlayerCenter(), boulderRb.gravityScale);
    }

    private Vector2 CalculateAimedBoulderVelocity(Vector2 start, Vector2 target, float gravityScale)
    {
        float flightTime = Mathf.Max(0.05f, aimedBoulderFlightTime);
        float gravityY = Physics2D.gravity.y * gravityScale;
        Vector2 delta = target - start;

        float vx = delta.x / flightTime;
        float vy = (delta.y - 0.5f * gravityY * flightTime * flightTime) / flightTime;
        Vector2 velocity = new Vector2(vx, vy);

        float maxSpeed = Mathf.Max(0.01f, aimedBoulderMaxSpeed);
        if (velocity.magnitude > maxSpeed)
        {
            velocity = velocity.normalized * maxSpeed;
        }

        return velocity;
    }

    // Animation event: end of cyclops_boulder clip.
    // Walk enter is decided by the boss state machine (swipe vs EnterWalkAnimation).
    public void BoulderThrowComplete()
    {
        shouldWalk = true;
        isAttacking = false;
    }

    private void BeginIdleRecovery(float idleDuration, bool fromCharge = false)
    {
        if (resumeWalkingCoroutine != null)
        {
            StopCoroutine(resumeWalkingCoroutine);
        }

        resumeWalkingCoroutine = StartCoroutine(ResumeWalking(idleDuration, fromCharge));
    }

    private IEnumerator ResumeWalking(float idleDuration, bool fromCharge)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, idleDuration));
        // Leave walk enter to the state machine so proximity swipe can run first.
        shouldWalk = true;
        isAttacking = false;
        if (fromCharge)
        {
            chargeRecoveryCompleted = true;
        }
        resumeWalkingCoroutine = null;
    }

    private void Smash()
    {
        shouldWalk = false;
        _rb.velocity = Vector2.zero;
        _animator.SetBool("isWalking", false);
        _animator.SetTrigger("smash");
    }

    public void SmashAnimationHitGroundFrame()
    {
        cameraShake.ShakeCamera(0.25f, 5f);
        audioManager.PlayDamage();
        SpawnSand();
        BeginIdleRecovery(smashIdleDuration);
    }

    private void SpawnSand()
    {
        sandWave.SpawnWave();
    }

    private void Swipe()
    {
        ClearWalkStepPause();
        shouldWalk = false;
        isLunging = false;
        _rb.velocity = Vector2.zero;
        _animator.SetBool("isWalking", false);
        _animator.SetTrigger("swipe");
    }

    // Animation event: first active swipe frame (after telegraph)
    public void BeginSwipeLunge()
    {
        ClearWalkStepPause();
        audioManager.PlayAttack();
        swipeLungeDirection = Mathf.Sign(playerTransform.position.x - transform.position.x);
        if (swipeLungeDirection == 0f)
        {
            swipeLungeDirection = -Mathf.Sign(transform.localScale.x);
        }

        float duration = Mathf.Max(0.01f, swipeLungeDuration);
        swipeLungeBaseSpeed = swipeLungeDistance / duration;
        swipeLungeElapsed = 0f;
        isLunging = true;
    }

    // Animation event: swipe recovery — resume walking/cleanup only.
    // Lunge motion is stopped by swipeLungeDuration + the ease-out curve.
    public void EndSwipeLunge()
    {
        StartCoroutine(ResumeWalkingAfterSwipe());
    }

    private IEnumerator ResumeWalkingAfterSwipe()
    {
        float timeout = Mathf.Max(0.01f, swipeLungeDuration) + 0.25f;
        float waited = 0f;
        while (isLunging && waited < timeout)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        isLunging = false;
        _rb.velocity = new Vector2(0f, _rb.velocity.y);
        BeginIdleRecovery(swipeIdleDuration);
    }

    // Animation event: active hit frame during swipe
    public void SwipeMeleeAttack()
    {
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(
            swipeAttackPoint.position,
            0.5f,
            LayerMask.GetMask("TransparentFX")
        );

        foreach (Collider2D c in hitEnemies)
        {
            if (c.gameObject.TryGetComponent<IDamageable>(out var enemy))
            {
                enemy.Damage(2, Utilities.DamageDirection(gameObject, c.gameObject));
            }
        }
    }

    private void Charge()
    {
        shouldWalk = false;
        isLunging = false;
        _rb.velocity = Vector2.zero;
        _animator.SetBool("isWalking", false);

        chargeDirection = Mathf.Sign(playerTransform.position.x - transform.position.x);
        if (chargeDirection == 0f)
        {
            chargeDirection = -Mathf.Sign(transform.localScale.x);
        }

        FaceDirection(chargeDirection);
        isCharging = true;
        _animator.SetTrigger("charge");
    }

    private void UpdateChargeMovement()
    {
        _rb.velocity = new Vector2(chargeDirection * chargeSpeed, _rb.velocity.y);

        if (HasChargedPastPlayer() || IsTouchingFightWall())
        {
            FinishCharge();
        }
    }

    private bool HasChargedPastPlayer()
    {
        if (chargeDirection > 0f)
        {
            return transform.position.x >= playerTransform.position.x + chargeOvershootDistance;
        }

        return transform.position.x <= playerTransform.position.x - chargeOvershootDistance;
    }

    private bool IsFightWall(Collider2D collider)
    {
        if (fightWallColliders == null || collider == null)
        {
            return false;
        }

        for (int i = 0; i < fightWallColliders.Length; i++)
        {
            if (fightWallColliders[i] == collider)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsTouchingFightWall()
    {
        if (fightWallColliders == null)
        {
            return false;
        }

        ContactFilter2D filter = new ContactFilter2D();
        filter.NoFilter();
        List<Collider2D> overlaps = new List<Collider2D>();
        _collider.OverlapCollider(filter, overlaps);

        for (int i = 0; i < overlaps.Count; i++)
        {
            if (IsFightWall(overlaps[i]))
            {
                return true;
            }
        }

        return false;
    }

    private void FinishCharge()
    {
        if (!isCharging)
        {
            return;
        }

        isCharging = false;
        _rb.velocity = Vector2.zero;
        // Charge into a wall should reverse patrol so recovery doesn't walk back into it.
        if (IsTouchingFightWall())
        {
            pendingWalkDirectionReverse = true;
        }
        FacePlayer();
        _animator.SetBool("isWalking", false);
        _animator.SetTrigger("chargeRecover");
        BeginIdleRecovery(chargeIdleDuration, fromCharge: true);
    }

    // Animation event: kept for clip compatibility; idle duration now unlocks charge.
    public void ChargeRecoveryComplete()
    {
    }

    private void OnDrawGizmosSelected()
    {
        if (swipeAttackPoint != null)
        {
            Gizmos.DrawSphere(swipeAttackPoint.position, 0.5f);
        }
    }

    public bool IsInWalkState()
    {
        if (_animator == null)
        {
            return false;
        }

        // Require fully in walk — not still transitioning from idle recovery.
        return !_animator.IsInTransition(0)
            && _animator.GetCurrentAnimatorStateInfo(0).IsName("cyclops_walk");
    }

    public bool Attack(AttackType type)
    {
        if (isAttacking)
        {
            return false;
        }

        // Boulder is only wired from walk; swipe may start from idle after recovery unlock.
        if (type == AttackType.ThrowBoulder && !IsInWalkState())
        {
            return false;
        }

        ClearWalkStepPause();
        isAttacking = true;
        switch (type)
        {
            case AttackType.ThrowBoulder:
                ThrowBoulder(); break;
            case AttackType.Smash:
                Smash(); break;
            case AttackType.Swipe:
                Swipe(); break;
            case AttackType.Charge:
                Charge(); break;
        }

        return true;
    }

    public void Die()
    {
        ClearWalkStepPause();
        if (resumeWalkingCoroutine != null)
        {
            StopCoroutine(resumeWalkingCoroutine);
            resumeWalkingCoroutine = null;
        }
        shouldWalk = false;
        isLunging = false;
        isCharging = false;
        isAttacking = false;
        _rb.velocity = Vector2.zero;
        _animator.SetTrigger("death");
        StartCoroutine(HideBossHealthWhenDeathClipStarts());
    }

    private IEnumerator HideBossHealthWhenDeathClipStarts()
    {
        yield return new WaitUntil(() =>
            _animator != null && _animator.GetCurrentAnimatorStateInfo(0).IsName("cyclops_death"));

        if (subzoneHUD != null)
        {
            subzoneHUD.HideBossHealthBar();
        }
    }

    // Animation event: cyclops_death_end clip
    public void SpawnCyclopsEye()
    {
        if (cyclopsEyePrefab == null || cyclopsEyeSpawn == null)
        {
            Debug.LogWarning("CyclopsEye prefab or spawn point is not assigned.", this);
            return;
        }

        GameObject eye = Instantiate(cyclopsEyePrefab, cyclopsEyeSpawn.position, Quaternion.identity);
        if (eye.TryGetComponent<SpriteRenderer>(out var eyeRenderer))
        {
            // Positive localScale.x faces left; negative faces right.
            eyeRenderer.flipX = transform.localScale.x < 0f;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsFightWall(collision.collider))
        {
            if (isCharging)
            {
                FinishCharge();
                return;
            }

            TryRequestWalkDirectionReverse(collision);
            return;
        }

        if (isKneeling)
        {
            return;
        }
        if (collision.gameObject.CompareTag("Player"))
        {
            if (collision.gameObject.TryGetComponent<IDamageable>(out var player))
            {
                player.Damage(1, Utilities.DamageDirection(gameObject, collision.gameObject));
            }
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!IsFightWall(collision.collider) || isCharging)
        {
            return;
        }

        // Covers the case where Enter fired during an attack and walk resumes while still overlapping.
        TryRequestWalkDirectionReverse(collision);
    }

    private void TryRequestWalkDirectionReverse(Collision2D collision)
    {
        if (isAttacking || !shouldWalk || isLunging || isWalkStepPaused)
        {
            return;
        }

        // Only reverse when walking into the wall (normal opposes walk direction).
        if (collision.contactCount == 0)
        {
            pendingWalkDirectionReverse = true;
            return;
        }

        // Prefer a horizontal contact; first contact alone can be a corner/floor-ish normal.
        float normalX = 0f;
        bool foundHorizontal = false;
        for (int i = 0; i < collision.contactCount; i++)
        {
            float nx = collision.GetContact(i).normal.x;
            if (Mathf.Abs(nx) >= 0.1f)
            {
                normalX = nx;
                foundHorizontal = true;
                break;
            }
        }

        if (!foundHorizontal)
        {
            return;
        }

        if (Mathf.Sign(lastWalkDirection) == -Mathf.Sign(normalX))
        {
            pendingWalkDirectionReverse = true;
        }
    }

    private void RequestWalkReverseIfTouchingFightWall()
    {
        if (fightWallColliders == null || fightWallColliders.Length == 0)
        {
            return;
        }

        float walkDir = lastWalkDirection != 0f ? Mathf.Sign(lastWalkDirection) : -1f;

        for (int i = 0; i < fightWallColliders.Length; i++)
        {
            BoxCollider2D wall = fightWallColliders[i];
            if (wall == null || !_collider.IsTouching(wall))
            {
                continue;
            }

            float wallX = wall.bounds.center.x;
            float myX = transform.position.x;
            // Walking toward a wall we're already touching.
            if ((wallX < myX && walkDir < 0f) || (wallX > myX && walkDir > 0f))
            {
                pendingWalkDirectionReverse = true;
                return;
            }
        }
    }

    // IDamageable
    public void Damage(int damage, float damageDirection)
    {
        audioManager.PlayAttackHit();
        subzoneHUD.ReduceBossHealthMeter(damage);
        health -= damage;
        if (health < 0)
        {
            health = 0;
        }

        if (health > 0)
        {
            damageFlash.PlayDamage();
        }
    }
}
