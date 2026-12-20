using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SeaSerpentBossMotor : MonoBehaviour
{
    [Header("Idle Figure 8")]
    [SerializeField] private float idleWidth = 0.5f;
    [SerializeField] private float idleHeight = 0.25f;
    [SerializeField] private float idleSpeed = 1.5f;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float spitMoveDuration = 2.0f;

    private Vector3 basePosition;
    private Vector3 moveTarget;
    private bool idleActive;
    private bool movingToTarget;
    private bool easingToTarget;
    private Vector3 easeStart;
    private float easeDuration;
    private float easeElapsed;
    private float idleTime;

    public float SpitMoveDuration => spitMoveDuration;

    private void Awake()
    {
        basePosition = transform.position;
        moveTarget = transform.position;
    }

    public void SetBasePosition(Vector3 position)
    {
        basePosition = position;
        moveTarget = position;
    }

    public Vector3 GetBasePosition()
    {
        return basePosition;
    }

    public void StartIdle()
    {
        idleActive = true;
        movingToTarget = false;
        easingToTarget = false;
        idleTime = 0f;
        basePosition = transform.position;
    }

    public void StopIdle()
    {
        idleActive = false;
    }

    public void MoveTo(Vector3 target)
    {
        idleActive = false;
        movingToTarget = true;
        easingToTarget = false;
        moveTarget = target;
    }

    public void MoveToEased(Vector3 target)
    {
        idleActive = false;
        movingToTarget = true;
        easingToTarget = true;
        moveTarget = target;
        easeStart = transform.position;
        easeDuration = Mathf.Max(0.01f, spitMoveDuration);
        easeElapsed = 0f;
    }

    public bool IsAtTarget(float threshold = 0.05f)
    {
        if (easingToTarget) return false;
        return Vector3.Distance(transform.position, moveTarget) <= threshold;
    }

    public void Tick()
    {
        if (movingToTarget)
        {
            if (easingToTarget)
            {
                easeElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(easeElapsed / easeDuration);
                transform.position = Vector3.Lerp(easeStart, moveTarget, CubicEaseOut(t));

                if (t >= 1f)
                {
                    transform.position = moveTarget;
                    basePosition = moveTarget;
                    movingToTarget = false;
                    easingToTarget = false;
                }

                return;
            }

            transform.position = Vector3.MoveTowards(
                transform.position,
                moveTarget,
                moveSpeed * Time.deltaTime
            );

            if (IsAtTarget())
            {
                transform.position = moveTarget;
                basePosition = moveTarget;
                movingToTarget = false;
            }

            return;
        }

        if (idleActive)
        {
            idleTime += Time.deltaTime * idleSpeed;

            float x = Mathf.Sin(idleTime) * idleWidth;
            float y = Mathf.Sin(idleTime * 2f) * idleHeight;

            transform.position = basePosition + new Vector3(x, y, 0f);
        }
    }

    private static float CubicEaseOut(float t)
    {
        float u = 1f - t;
        return 1f - u * u * u;
    }
}
