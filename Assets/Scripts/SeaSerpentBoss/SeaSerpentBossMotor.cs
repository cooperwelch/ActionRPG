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
    [Tooltip("Peak height of the bite positioning arcs. First bite move dips by this amount; second bite move rises by this amount.")]
    [SerializeField] private float biteArcHeight = 1f;
    [Tooltip("Peak height of the spit travel arcs. The outbound move dips by this amount; the return rises by this amount.")]
    [SerializeField] private float spitArcHeight = 1f;

    private Vector3 basePosition;
    private Vector3 moveTarget;
    private bool idleActive;
    private bool movingToTarget;
    private bool arcingToTarget;
    private Vector3 arcStart;
    private float arcHeight;
    private float arcDuration;
    private float arcElapsed;
    private ArcEase arcEase;
    private float idleTime;

    public float SpitMoveDuration => spitMoveDuration;
    public float BiteArcHeight => biteArcHeight;
    public float SpitArcHeight => spitArcHeight;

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
        arcingToTarget = false;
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
        arcingToTarget = false;
        moveTarget = target;
    }

    // Spit travel: fixed spitMoveDuration, quadratic ease-out, vertical sine arc. Negative height dips; positive height rises.
    public void MoveToEasedArc(Vector3 target, float height)
    {
        idleActive = false;
        movingToTarget = true;
        arcingToTarget = true;
        moveTarget = target;
        arcStart = transform.position;
        arcHeight = height;
        arcEase = ArcEase.QuadOut;
        arcDuration = Mathf.Max(0.01f, spitMoveDuration);
        arcElapsed = 0f;
    }

    // Same duration as a straight MoveTo, with a vertical sine arc. Negative height dips; positive height rises.
    public void MoveToArc(Vector3 target, float height, ArcEase ease = ArcEase.Linear)
    {
        idleActive = false;
        movingToTarget = true;
        arcingToTarget = true;
        moveTarget = target;
        arcStart = transform.position;
        arcHeight = height;
        arcEase = ease;
        float distance = Vector3.Distance(arcStart, moveTarget);
        arcDuration = Mathf.Max(0.01f, distance / Mathf.Max(0.01f, moveSpeed));
        arcElapsed = 0f;
    }

    public bool IsAtTarget(float threshold = 0.05f)
    {
        if (arcingToTarget) return false;
        return Vector3.Distance(transform.position, moveTarget) <= threshold;
    }

    public void StopMove()
    {
        idleActive = false;
        movingToTarget = false;
        arcingToTarget = false;
        basePosition = transform.position;
        moveTarget = transform.position;
    }

    public void Tick()
    {
        if (movingToTarget)
        {
            if (arcingToTarget)
            {
                arcElapsed += Time.deltaTime;
                float t = ApplyArcEase(Mathf.Clamp01(arcElapsed / arcDuration));
                Vector3 position = Vector3.Lerp(arcStart, moveTarget, t);
                position.y += arcHeight * Mathf.Sin(t * Mathf.PI);
                transform.position = position;

                if (t >= 1f)
                {
                    transform.position = moveTarget;
                    basePosition = moveTarget;
                    movingToTarget = false;
                    arcingToTarget = false;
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

    private float ApplyArcEase(float t)
    {
        if (arcEase == ArcEase.CubicIn) return CubicEaseIn(t);
        if (arcEase == ArcEase.CubicOut) return CubicEaseOut(t);
        if (arcEase == ArcEase.QuadOut) return QuadEaseOut(t);
        return t;
    }

    private static float CubicEaseIn(float t)
    {
        return t * t * t;
    }

    private static float CubicEaseOut(float t)
    {
        float u = 1f - t;
        return 1f - u * u * u;
    }

    private static float QuadEaseOut(float t)
    {
        float u = 1f - t;
        return 1f - u * u;
    }
}

public enum ArcEase
{
    Linear,
    CubicIn,
    CubicOut,
    QuadOut
}
