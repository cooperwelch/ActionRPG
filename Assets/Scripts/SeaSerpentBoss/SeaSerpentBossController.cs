using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SeaSerpentBossController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SeaSerpentBossMotor motor;
    [SerializeField] private SeaSerpentBossAttackController attacks;
    [SerializeField] private SeaSerpentBossHealth health;
    [SerializeField] private SeaSerpentBossAnimatorBridge animatorBridge;

    [Header("Arena Anchors")]
    [SerializeField] private Transform leftAnchor;
    [SerializeField] private Transform rightAnchor;

    [Header("Timing")]
    [SerializeField] private float idleDuration = 2.0f;

    [Header("Attack Selection")]
    [Range(0f, 1f)]
    [SerializeField] private float spitChance = 0.5f;

    private ISeaSerpentBossState currentState;

    private bool isRunning = false;
    private bool acidAvailable = true;
    private Vector3 centerPosition;

    public SeaSerpentBossMotor Motor => motor;
    public SeaSerpentBossAttackController Attacks => attacks;
    public SeaSerpentBossHealth Health => health;
    public SeaSerpentBossAnimatorBridge AnimatorBridge => animatorBridge;

    public Transform LeftAnchor => leftAnchor;
    public Transform RightAnchor => rightAnchor;
    public float IdleDuration => idleDuration;
    public float SpitChance => spitChance;
    public bool AcidAvailable => acidAvailable;
    public Vector3 CenterPosition => centerPosition;

    private void Awake()
    {
        if (motor == null) motor = GetComponent<SeaSerpentBossMotor>();
        if (attacks == null) attacks = GetComponent<SeaSerpentBossAttackController>();
        if (health == null) health = GetComponent<SeaSerpentBossHealth>();
        if (animatorBridge == null) animatorBridge = GetComponentInChildren<SeaSerpentBossAnimatorBridge>();
    }

    private void OnEnable()
    {
        if (health != null)
        {
            health.OnDied += HandleDeath;
        }
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnDied -= HandleDeath;
        }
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
        centerPosition = transform.position;

        ChangeState(new SeaSerpentBossIdleState(this));
    }

    public void MarkAcidUsed()
    {
        acidAvailable = false;
    }

    public void MarkBiteCompleted()
    {
        acidAvailable = true;
    }

    public void ChangeState(ISeaSerpentBossState newState)
    {
        currentState?.Exit();
        currentState = newState;
        currentState.Enter();
    }

    private void HandleDeath()
    {
        ChangeState(new SeaSerpentBossDeadState(this));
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
            if (boss.AcidAvailable && Random.value < boss.SpitChance)
            {
                boss.ChangeState(new SeaSerpentBossSpitState(boss));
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

    private float delayTimer = 0.5f;
    private bool hasArrived;
    private bool waitingForFrontTurn;

    public SeaSerpentBossMoveState(SeaSerpentBossController boss, Vector3 target)
    {
        this.boss = boss;
        this.target = target;
    }

    public void Enter()
    {
        delayTimer = 0.5f;
        hasArrived = false;

        Debug.Log("Boss: Move");

        if (boss.AnimatorBridge.IsSideFacing)
        {
            waitingForFrontTurn = true;
            boss.AnimatorBridge.PlayTurnFront();
            return;
        }

        boss.Motor.MoveTo(target);
    }

    public void Tick()
    {
        if (waitingForFrontTurn)
        {
            if (!boss.AnimatorBridge.IsTurnFrontFinished()) return;

            waitingForFrontTurn = false;
            boss.Motor.MoveTo(target);
        }

        if (!hasArrived)
        {
            if (boss.Motor.IsAtTarget())
            {
                hasArrived = true;
            } else
            {
                return;
            }
        }

        delayTimer -= Time.deltaTime;
        if (delayTimer <= 0f)
        {
            boss.ChangeState(new SeaSerpentBossAttackState(boss));
        }
    }

    public void Exit()
    {
    }
}

public class SeaSerpentBossAttackState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;
    private bool finished;

    public SeaSerpentBossAttackState(SeaSerpentBossController boss)
    {
        this.boss = boss;
    }

    public void Enter()
    {
        finished = false;
        boss.Attacks.StartBiteAttack(OnAttackComplete);
        Debug.Log("Boss: Bite Attack");
    }

    public void Tick()
    {
        if (finished)
        {
            boss.ChangeState(new SeaSerpentBossIdleState(boss));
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
            boss.Motor.MoveToEased(boss.CenterPosition);
            return;
        }

        if (!boss.Motor.IsAtTarget()) return;
        if (!boss.AnimatorBridge.IsTurnFrontFinished()) return;

        boss.ChangeState(new SeaSerpentBossIdleState(boss));
    }

    public void Exit()
    {
    }
}

public class SeaSerpentBossDeadState : ISeaSerpentBossState
{
    private readonly SeaSerpentBossController boss;

    public SeaSerpentBossDeadState(SeaSerpentBossController boss)
    {
        this.boss = boss;
    }

    public void Enter()
    {
        boss.Motor.StopIdle();
        boss.AnimatorBridge.SetBiteHitboxActive(false);
        boss.AnimatorBridge.ResetBitePose();
        Debug.Log("Boss: Dead");
    }

    public void Tick()
    {
    }

    public void Exit()
    {
    }
}