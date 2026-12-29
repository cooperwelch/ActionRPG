using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SeaSerpentBossAttackChoice
{
    Bite,
    Spit,
    Lightning
}

public class SeaSerpentBossController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SeaSerpentBossMotor motor;
    [SerializeField] private SeaSerpentBossAttackController attacks;
    [SerializeField] private SeaSerpentBossHealth health;
    [SerializeField] private SeaSerpentBossAnimatorBridge animatorBridge;
    [SerializeField] private SeaSerpentBossFinale finale;

    [Header("Arena Anchors")]
    [SerializeField] private Transform leftAnchor;
    [SerializeField] private Transform rightAnchor;

    [Header("Timing")]
    [SerializeField] private float idleDuration = 2.0f;

    private ISeaSerpentBossState currentState;

    private bool isRunning = false;
    private bool acidAvailable = true;
    private bool lightningAvailable = true;
    private Vector3 centerPosition;
    private bool finaleRequested;

    public SeaSerpentBossMotor Motor => motor;
    public SeaSerpentBossAttackController Attacks => attacks;
    public SeaSerpentBossHealth Health => health;
    public SeaSerpentBossAnimatorBridge AnimatorBridge => animatorBridge;

    public Transform LeftAnchor => leftAnchor;
    public Transform RightAnchor => rightAnchor;
    public float IdleDuration => idleDuration;
    public bool AcidAvailable => acidAvailable;
    public bool LightningAvailable => lightningAvailable;
    public Vector3 CenterPosition => centerPosition;
    public SeaSerpentBossFinale Finale => finale;
    public bool FinaleRequested => finaleRequested;

    private void Awake()
    {
        if (motor == null) motor = GetComponent<SeaSerpentBossMotor>();
        if (attacks == null) attacks = GetComponent<SeaSerpentBossAttackController>();
        if (health == null) health = GetComponent<SeaSerpentBossHealth>();
        if (animatorBridge == null) animatorBridge = GetComponentInChildren<SeaSerpentBossAnimatorBridge>();
        if (finale == null) finale = GetComponent<SeaSerpentBossFinale>();
    }

    private void Update()
    {
        if (!isRunning) return;

        motor.Tick();
        currentState?.Tick();
    }

    public void StartBoss()
    {
        if (isRunning) return;

        isRunning = true;
        health.IsVulnerable = true;
        acidAvailable = true;
        lightningAvailable = true;
        centerPosition = transform.position;

        ChangeState(new SeaSerpentBossIdleState(this));

        if (finale != null) finale.BeginWatching();
    }

    public void MarkAcidUsed()
    {
        acidAvailable = false;
    }

    public void MarkLightningUsed()
    {
        lightningAvailable = false;
    }

    public void MarkBiteCompleted()
    {
        acidAvailable = true;
        lightningAvailable = true;
    }

    public void MarkLightningCompleted()
    {
        acidAvailable = true;
    }

    public void MarkAcidCompleted()
    {
        lightningAvailable = true;
    }

    // Bite is always available. Spit and lightning lock out after they are used until a different attack finishes.
    // Remaining options are chosen with equal odds.
    public SeaSerpentBossAttackChoice ChooseNextAttack()
    {
        int optionCount = 1;
        if (acidAvailable) optionCount++;
        if (lightningAvailable) optionCount++;

        int pick = Random.Range(0, optionCount);
        if (pick == 0) return SeaSerpentBossAttackChoice.Bite;

        if (acidAvailable)
        {
            if (pick == 1) return SeaSerpentBossAttackChoice.Spit;
            return SeaSerpentBossAttackChoice.Lightning;
        }

        return SeaSerpentBossAttackChoice.Lightning;
    }

    public void ChangeState(ISeaSerpentBossState newState)
    {
        currentState?.Exit();
        currentState = newState;
        currentState.Enter();
    }

    // The current attack cycle plays out normally; the finale starts when that cycle ends.
    public void RequestFinale()
    {
        if (finale == null) return;
        finaleRequested = true;
    }

    // Called where an attack cycle would normally go back to idle.
    public void FinishCycle()
    {
        if (TryEnterFinale()) return;
        ChangeState(new SeaSerpentBossIdleState(this));
    }

    public bool TryEnterFinale()
    {
        if (!finaleRequested) return false;
        ChangeState(new SeaSerpentBossFinaleState(this));
        return true;
    }

    public Vector3 GetRandomSideTarget()
    {
        if (Random.value < 0.5f)
        {
            return leftAnchor.position;
        }

        return rightAnchor.position;
    }
}

public class SeaSerpentBossIdleState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;
    private float timer;
    private bool waitingForFrontTurn;

    public SeaSerpentBossIdleState(SeaSerpentBossController boss)
    {
        this.boss = boss;
    }

    public void Enter()
    {
        Debug.Log("Boss: Idle");

        if (boss.AnimatorBridge.IsSideFacing)
        {
            waitingForFrontTurn = true;
            boss.AnimatorBridge.PlayTurnFront();
            return;
        }

        BeginIdle();
    }

    public void Tick()
    {
        if (waitingForFrontTurn)
        {
            if (!boss.AnimatorBridge.IsTurnFrontFinished()) return;

            waitingForFrontTurn = false;
            BeginIdle();
        }

        timer -= Time.deltaTime;

        if (timer <= 0f)
        {
            if (boss.TryEnterFinale()) return;

            SeaSerpentBossAttackChoice choice = boss.ChooseNextAttack();
            if (choice == SeaSerpentBossAttackChoice.Spit)
            {
                boss.ChangeState(new SeaSerpentBossSpitState(boss));
                return;
            }

            if (choice == SeaSerpentBossAttackChoice.Lightning)
            {
                boss.ChangeState(new SeaSerpentBossLightningState(boss));
                return;
            }

            Vector3 target = boss.GetRandomSideTarget();
            boss.ChangeState(new SeaSerpentBossMoveState(boss, target));
        }
    }

    private void BeginIdle()
    {
        timer = boss.IdleDuration;
        boss.Motor.StartIdle();
    }

    public void Exit()
    {
        boss.Motor.StopIdle();
    }
}

public class SeaSerpentBossMoveState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;
    private readonly Vector3 target;

    private bool waitingForFrontTurn;
    private bool moveStarted;
    private bool biteInterruptPending;
    private float previousX;

    public SeaSerpentBossMoveState(SeaSerpentBossController boss, Vector3 target)
    {
        this.boss = boss;
        this.target = target;
    }

    public void Enter()
    {
        Debug.Log("Boss: Move");

        if (boss.AnimatorBridge.IsSideFacing)
        {
            waitingForFrontTurn = true;
            boss.AnimatorBridge.PlayTurnFront();
            return;
        }

        StartMove();
    }

    public void Tick()
    {
        if (waitingForFrontTurn)
        {
            if (!boss.AnimatorBridge.IsTurnFrontFinished()) return;

            waitingForFrontTurn = false;
            StartMove();
        }

        if (biteInterruptPending || HasPlayerXOverlap())
        {
            InterruptIntoBite();
            return;
        }

        if (boss.Motor.IsAtTarget())
        {
            boss.ChangeState(new SeaSerpentBossAttackState(boss));
        }
    }

    private void StartMove()
    {
        previousX = boss.transform.position.x;
        moveStarted = true;
        biteInterruptPending = boss.Attacks.HasReachedOrCrossedPlayerX(previousX, previousX);
        if (biteInterruptPending) return;

        boss.Motor.MoveToArc(target, -boss.Motor.BiteArcHeight, ArcEase.Linear);
    }

    private bool HasPlayerXOverlap()
    {
        if (!moveStarted) return false;

        float currentX = boss.transform.position.x;
        bool overlapped = boss.Attacks.HasReachedOrCrossedPlayerX(previousX, currentX);
        previousX = currentX;
        return overlapped;
    }

    private void InterruptIntoBite()
    {
        boss.Motor.StopMove();
        boss.ChangeState(new SeaSerpentBossAttackState(boss, true));
    }

    public void Exit()
    {
    }
}

public class SeaSerpentBossAttackState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;
    private readonly bool skipPositioning;
    private bool finished;

    public SeaSerpentBossAttackState(SeaSerpentBossController boss, bool skipPositioning = false)
    {
        this.boss = boss;
        this.skipPositioning = skipPositioning;
    }

    public void Enter()
    {
        finished = false;
        boss.Attacks.StartBiteAttack(OnAttackComplete, skipPositioning);
        Debug.Log("Boss: Bite Attack");
    }

    public void Tick()
    {
        if (finished)
        {
            boss.FinishCycle();
        }
    }

    public void Exit()
    {
        boss.Attacks.CancelAttack();
    }

    private void OnAttackComplete()
    {
        boss.MarkBiteCompleted();
        finished = true;
    }
}

// Moves to one end of the ship and spits a volley of acid across the deck.
public class SeaSerpentBossSpitState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;
    private bool finished;

    public SeaSerpentBossSpitState(SeaSerpentBossController boss)
    {
        this.boss = boss;
    }

    public void Enter()
    {
        finished = false;
        boss.MarkAcidUsed();
        boss.Attacks.StartSpitAttack(OnAttackComplete);
        Debug.Log("Boss: Spit Attack");
    }

    public void Tick()
    {
        if (finished)
        {
            boss.ChangeState(new SeaSerpentBossSpitRecoverState(boss));
        }
    }

    public void Exit()
    {
        boss.Attacks.CancelAttack();
    }

    private void OnAttackComplete()
    {
        boss.MarkAcidCompleted();
        finished = true;
    }
}

// Moves to the fight center, then calls down telegraphed lightning while the figure-8 idle continues.
public class SeaSerpentBossLightningState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;
    private bool finished;

    public SeaSerpentBossLightningState(SeaSerpentBossController boss)
    {
        this.boss = boss;
    }

    public void Enter()
    {
        finished = false;
        boss.MarkLightningUsed();
        boss.Attacks.StartLightningAttack(OnAttackComplete);
        Debug.Log("Boss: Lightning Attack");
    }

    public void Tick()
    {
        if (finished)
        {
            boss.FinishCycle();
        }
    }

    public void Exit()
    {
        boss.Attacks.CancelAttack();
    }

    private void OnAttackComplete()
    {
        boss.MarkLightningCompleted();
        finished = true;
    }
}

// Holds side idle after a spit, then turns front while returning to the boat center.
public class SeaSerpentBossSpitRecoverState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;
    private float holdTimer;
    private bool holding;
    private bool returning;

    public SeaSerpentBossSpitRecoverState(SeaSerpentBossController boss)
    {
        this.boss = boss;
    }

    public void Enter()
    {
        holding = false;
        returning = false;
        holdTimer = boss.IdleDuration;
        Debug.Log("Boss: Spit Recover");
    }

    public void Tick()
    {
        if (!holding && !returning)
        {
            if (!boss.AnimatorBridge.IsInSideIdle()) return;

            holding = true;
            return;
        }

        if (holding)
        {
            holdTimer -= Time.deltaTime;
            if (holdTimer > 0f) return;

            holding = false;
            returning = true;
            boss.AnimatorBridge.PlayTurnFront();
            boss.Motor.MoveToEasedArc(boss.CenterPosition, boss.Motor.SpitArcHeight);
            return;
        }

        if (!boss.Motor.IsAtTarget()) return;
        if (!boss.AnimatorBridge.IsTurnFrontFinished()) return;

        boss.FinishCycle();
    }

    public void Exit()
    {
    }
}

public class SeaSerpentBossFinaleState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;

    public SeaSerpentBossFinaleState(SeaSerpentBossController boss)
    {
        this.boss = boss;
    }

    public void Enter()
    {
        Debug.Log("Boss: Finale");
        boss.Finale.PlayFinale();
    }

    public void Tick()
    {
    }

    public void Exit()
    {
    }
}