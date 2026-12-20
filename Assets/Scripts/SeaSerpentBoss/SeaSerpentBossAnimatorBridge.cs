using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SeaSerpentBossAnimatorBridge : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Animator bodyAnimator;
    [SerializeField] private SpriteRenderer head;
    [SerializeField] private SpriteRenderer headSprite;
    [SerializeField] private SpriteRenderer headFinsSprite;
    [SerializeField] private SpriteRenderer[] bodySegmentSprites;
    [SerializeField] private SeaSerpentBossBiteHitbox biteHitbox;
    [SerializeField] private CameraShake cameraShake;
    [Tooltip("Mouth position for the side-facing spit sprites, placed for facing RIGHT. Mirrored when facing left.")]
    [SerializeField] private Transform spitOrigin;

    private bool biteFinished;
    private bool spitFired;
    private bool spitFinished;
    private bool roarFinished;
    private bool turnSideFinished;
    private bool turnFrontFinished;
    private bool pendingTurnFront;
    private bool sideFacing;
    private bool facingLeft;
    private int sortingOrder;
    private Vector3 spitOriginLocal;

    public Vector3 SpitOriginPosition => spitOrigin != null ? spitOrigin.position : transform.position;
    public bool IsSideFacing => sideFacing;
    public bool FacingLeft => facingLeft;

    public bool IsInSideIdle()
    {
        return IsHeadInState("seaserpent_side_idle") && IsBodyInState("seaserpent_body_side_idle");
    }

    private void Awake()
    {
        sortingOrder = head.sortingOrder;
        if (biteHitbox == null) biteHitbox = GetComponentInChildren<SeaSerpentBossBiteHitbox>(true);
        if (headSprite == null)
        {
            Transform headSpriteTransform = transform.Find("HeadSprite");
            if (headSpriteTransform != null) headSprite = headSpriteTransform.GetComponent<SpriteRenderer>();
        }
        if (headFinsSprite == null)
        {
            Transform headFinsTransform = transform.Find("HeadfinsSprite");
            if (headFinsTransform != null) headFinsSprite = headFinsTransform.GetComponent<SpriteRenderer>();
        }
        if (spitOrigin != null) spitOriginLocal = spitOrigin.localPosition;

        ResolveBodyReferences();
    }

    public void PlayTurnSide(bool faceLeft)
    {
        turnSideFinished = false;
        turnFrontFinished = false;
        pendingTurnFront = false;
        sideFacing = true;
        ApplyFacing(faceLeft);

        if (animator != null) animator.SetTrigger("TurnSide");
        if (bodyAnimator != null) bodyAnimator.SetTrigger("TurnSide");
    }

    public bool IsTurnSideFinished()
    {
        if (!turnSideFinished) return false;
        if (!IsHeadInState("seaserpent_side_idle")) return false;
        return IsBodyInState("seaserpent_body_side_idle");
    }

    // Animation event (seaserpent_turn_side): last frame, about to enter side idle.
    public void OnTurnSideEnd()
    {
        turnSideFinished = true;
    }

    public void PlayTurnFront()
    {
        turnFrontFinished = false;
        turnSideFinished = false;
        pendingTurnFront = true;
        TryStartTurnFront();
    }

    public bool IsTurnFrontFinished()
    {
        TryStartTurnFront();
        TryCompleteTurnFront();
        return !pendingTurnFront && turnFrontFinished && !sideFacing;
    }

    // Animation event (seaserpent_turn_front): last frame, about to enter front idle.
    public void OnTurnFrontEnd()
    {
        turnFrontFinished = true;
        TryCompleteTurnFront();
    }

    private void Update()
    {
        TryStartTurnFront();
        TryCompleteTurnFront();
    }

    private void TryStartTurnFront()
    {
        if (!pendingTurnFront) return;
        if (!IsHeadInState("seaserpent_side_idle")) return;
        if (!IsBodyInState("seaserpent_body_side_idle")) return;

        pendingTurnFront = false;
        if (animator != null) animator.SetTrigger("TurnFront");
        if (bodyAnimator != null) bodyAnimator.SetTrigger("TurnFront");
    }

    private void TryCompleteTurnFront()
    {
        if (!turnFrontFinished || !sideFacing) return;
        if (!IsBodyInState("seaserpent_body_front_idle")) return;

        ApplyFacing(false);
        sideFacing = false;
    }

    public void PlaySpit(bool faceLeft)
    {
        spitFired = false;
        spitFinished = false;
        sideFacing = true;
        ApplyFacing(faceLeft);

        animator.SetTrigger("Spit");
    }

    public bool HasSpitFired()
    {
        return spitFired;
    }

    public bool IsSpitFinished()
    {
        return spitFinished;
    }

    // Animation event (seaserpent_spit): mouth fully open.
    public void OnSpitFire()
    {
        spitFired = true;
    }

    // Animation event (seaserpent_spit): last frame, about to return to the side idle.
    public void OnSpitEnd()
    {
        spitFinished = true;
    }

    public void PlayRoar()
    {
        roarFinished = false;
        animator.SetTrigger("Roar");
    }

    public bool IsRoarFinished()
    {
        return roarFinished;
    }

    // Animation event (seaserpent_roar): mouth fully open.
    public void OnRoarCameraShake()
    {
        if (cameraShake != null)
        {
            // Duration is a fallback; OnRoarCameraShakeEnd stops the shake when the mouth starts to close.
            cameraShake.ShakeCamera(10f, 2f);
        }
    }

    // Animation event (seaserpent_roar): mouth starts closing.
    public void OnRoarCameraShakeEnd()
    {
        if (cameraShake != null)
        {
            cameraShake.StopShake();
        }
    }

    // Animation event (seaserpent_roar): last frame, about to return to the front idle.
    public void OnRoarEnd()
    {
        if (cameraShake != null)
        {
            cameraShake.StopShake();
        }

        roarFinished = true;
    }

    public void PlayBite()
    {
        biteFinished = false;
        head.sortingOrder = 12;
        animator.SetTrigger("Bite");
    }

    public bool IsBiteFinished()
    {
        return biteFinished;
    }

    // Animation event (seaserpent_bite): head starts lunging down.
    public void BiteHitboxOn()
    {
        SetBiteHitboxActive(true);
    }

    // Animation event (seaserpent_bite): head starts pulling back up.
    public void BiteHitboxOff()
    {
        SetBiteHitboxActive(false);
    }

    public void SetBiteHitboxActive(bool active)
    {
        if (biteHitbox != null) biteHitbox.SetActive(active);
    }

    public void OnBiteEnd()
    {
        SetBiteHitboxActive(false);
        StartCoroutine(Complete());
    }

    private IEnumerator Complete()
    {
        yield return new WaitForSeconds(0.5f);
        head.sortingOrder = sortingOrder;
        biteFinished = true;
    }

    private void ApplyFacing(bool faceLeft)
    {
        facingLeft = faceLeft;
        SetFlipX(headSprite, faceLeft);
        SetFlipX(headFinsSprite, faceLeft);

        if (bodySegmentSprites != null)
        {
            for (int i = 0; i < bodySegmentSprites.Length; i++)
            {
                SetFlipX(bodySegmentSprites[i], faceLeft);
            }
        }

        if (spitOrigin != null)
        {
            float x = Mathf.Abs(spitOriginLocal.x);
            spitOrigin.localPosition = new Vector3(faceLeft ? -x : x, spitOriginLocal.y, spitOriginLocal.z);
        }
    }

    private static void SetFlipX(SpriteRenderer renderer, bool flipX)
    {
        if (renderer != null) renderer.flipX = flipX;
    }

    private bool IsHeadInState(string stateName)
    {
        if (animator == null) return true;
        if (animator.IsInTransition(0)) return false;
        return animator.GetCurrentAnimatorStateInfo(0).IsName(stateName);
    }

    private bool IsBodyInState(string stateName)
    {
        if (bodyAnimator == null) return true;
        if (bodyAnimator.IsInTransition(0)) return false;
        return bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName(stateName);
    }

    private void ResolveBodyReferences()
    {
        Transform bossRoot = transform.parent != null ? transform.parent : transform;

        if (bodyAnimator == null)
        {
            Transform bodySegments = bossRoot.Find("Body/BodySegments");
            if (bodySegments != null) bodyAnimator = bodySegments.GetComponent<Animator>();
        }

        if (bodySegmentSprites != null && bodySegmentSprites.Length > 0) return;

        SerpentProcAnim procAnim = bossRoot.GetComponent<SerpentProcAnim>();
        if (procAnim == null || procAnim.bodySegments == null) return;

        bodySegmentSprites = new SpriteRenderer[procAnim.bodySegments.Length];
        for (int i = 0; i < procAnim.bodySegments.Length; i++)
        {
            if (procAnim.bodySegments[i] != null)
            {
                bodySegmentSprites[i] = procAnim.bodySegments[i].GetComponent<SpriteRenderer>();
            }
        }
    }
}
