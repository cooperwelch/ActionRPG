using System.Collections;
using System.Collections.Generic;
using PixelCrushers.DialogueSystem;
using UnityEngine;
using UnityEngine.Serialization;

public class CyclopsBossStateMachine : MonoBehaviour
{
    public enum BossState { NotStarted, Attacking, Dying, Dead }

    [SerializeField] private Cyclops cyclops;
    [SerializeField] private Rigidbody2D playerRb;
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private GhostTrail playerGhostTrail;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Transform playerDeathBlowLocation2;
    [SerializeField] private SubzoneAudioManager audioManager;
    [SerializeField] private CameraShake cameraShake;
    [FormerlySerializedAs("chargeMinDistance")]
    [SerializeField] private float chargeActivationDistance = 10f;

    public BossState bossState { get; private set; } = BossState.NotStarted;
    private float attackTimer = 2f;
    private float attackTimeCounter = 0f;
    private float moveDirection = -1f;
    private float moveTimer = 8f;
    private float moveTimeCounter = 0f;
    private float swipeDistance = 3f;
    private bool startedDeathSequence = false;

    public void Run()
    {
        bossState = BossState.Attacking;
        ResetAttackTimer();
        cyclops.Attack(Cyclops.AttackType.Charge);
    }

    // Update is called once per frame
    void Update()
    {
        switch (bossState)
        {
            case BossState.NotStarted:
                return;
            case BossState.Attacking:
                if (cyclops.health == 0)
                {
                    bossState = BossState.Dying;
                    return;
                }

                if (cyclops.ConsumeChargeRecoveryCompleted())
                {
                    ResetAttackTimer();
                }

                // Apply wall reverse even while busy so direction is correct when walking resumes.
                // Consume before Move so lastWalkDirection matches the new patrol direction.
                if (cyclops.ConsumeWalkDirectionReverseRequest())
                {
                    moveDirection *= -1;
                    moveTimeCounter = 0f;
                }

                if (cyclops.IsBusy)
                {
                    return;
                }

                // After the player dies: keep patrol + facing, but start no new attacks.
                if (PlayerStats.Health > 0)
                {
                    // Decide swipe before walk unlock so EnterWalkAnimation (and t=0 step FX) don't run first.
                    bool inSwipeRange = Mathf.Abs(cyclops.transform.position.x - playerRb.position.x) < swipeDistance;
                    if (inSwipeRange && !cyclops.IsPlayerElevated())
                    {
                        if (cyclops.Attack(Cyclops.AttackType.Swipe))
                        {
                            ResetAttackTimer();
                        }
                        else if (!cyclops.IsInWalkState())
                        {
                            cyclops.EnterWalkAnimation();
                        }
                    }
                    else
                    {
                        if (!cyclops.IsInWalkState())
                        {
                            cyclops.EnterWalkAnimation();
                        }

                        attackTimeCounter += Time.deltaTime;
                        if (attackTimeCounter >= attackTimer)
                        {
                            if (SelectAttackByDistance())
                            {
                                ResetAttackTimer();
                            }
                        }
                    }
                }
                else if (!cyclops.IsInWalkState())
                {
                    cyclops.EnterWalkAnimation();
                }

                cyclops.Move(moveDirection);

                moveTimeCounter += Time.deltaTime;
                if (moveTimeCounter >= moveTimer)
                {
                    moveTimeCounter = 0f;
                    moveDirection *= -1;
                }

                break;
            case BossState.Dying:
                if (startedDeathSequence) return;
                startedDeathSequence = true;
                audioManager.StopMusic();
                StartCoroutine(CyclopsDie());
                break;
        }
    }

    private bool SelectAttackByDistance()
    {
        // Elevated player: always prioritize boulder over charge / pool.
        // Swipe is proximity-only and never selected here.
        if (cyclops.IsPlayerElevated())
        {
            return cyclops.Attack(Cyclops.AttackType.ThrowBoulder);
        }

        float distance = Mathf.Abs(cyclops.transform.position.x - playerRb.position.x);

        if (distance > chargeActivationDistance)
        {
            return cyclops.Attack(Cyclops.AttackType.Charge);
        }

        int randAttack = Random.Range(0, cyclops.autoAttackTypes.Length);
        return cyclops.Attack(cyclops.autoAttackTypes[randAttack]);
    }

    private void ResetAttackTimer()
    {
        attackTimeCounter = 0f;
        attackTimer = Random.Range(2.0f, 3.0f);
    }

    private IEnumerator CyclopsDie()
    {
        PlayerStats.DefeatCyclops();
        DialogueLua.SetVariable("isCyclopsDefeated", true);
        playerMovement.Stop(stopInFlightAnimations: false, overrideAttackCooldown: true);
        cyclops.Die();
        yield return new WaitForSeconds(10.0f);
        Destroy(cyclops.gameObject);
        bossState = BossState.Dead;
        playerMovement.AllowMovement();
    }

    private IEnumerator MoveToPosition(Rigidbody2D rb, Vector3 target)
    {
        float t = 0;
        Vector3 start = rb.position;

        while (t <= 1)
        {
            t += Time.fixedDeltaTime * 0.2f;
            rb.MovePosition(Vector3.Lerp(start, target, t));

            yield return null;
        }
    }
}
