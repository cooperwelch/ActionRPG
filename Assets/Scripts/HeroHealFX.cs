using System.Collections;
using UnityEngine;

/// <summary>
/// Plays the heal aura child animation and triggers SpriteFlash.PlayHeal when PlayerStats.Heal is called.
/// Attach to the HeroCharacter root; assign a child HealFX GameObject (SpriteRenderer + Animator).
/// </summary>
public class HeroHealFX : MonoBehaviour
{
    [SerializeField] private GameObject healFxObject;
    [SerializeField] private SpriteFlash spriteFlash;

    private Animator healAnimator;
    private Coroutine disableFxRoutine;

    private void Awake()
    {
        if (spriteFlash == null)
        {
            spriteFlash = GetComponent<SpriteFlash>();
        }

        if (healFxObject != null)
        {
            healAnimator = healFxObject.GetComponent<Animator>();
            healFxObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        PlayerStats.OnHealed += HandleHealed;
    }

    private void OnDisable()
    {
        PlayerStats.OnHealed -= HandleHealed;
        if (disableFxRoutine != null)
        {
            StopCoroutine(disableFxRoutine);
            disableFxRoutine = null;
        }

        if (healFxObject != null)
        {
            healFxObject.SetActive(false);
        }
    }

    private void HandleHealed(int amountHealed)
    {
        Play();
    }

    public void Play()
    {
        if (healFxObject != null)
        {
            healFxObject.SetActive(true);
            if (healAnimator != null)
            {
                healAnimator.Rebind();
                healAnimator.Update(0f);
                healAnimator.Play(0, 0, 0f);
                healAnimator.Update(0f);

                if (disableFxRoutine != null)
                {
                    StopCoroutine(disableFxRoutine);
                }

                float length = GetClipLength();
                disableFxRoutine = StartCoroutine(DisableFxAfter(length));
            }
        }

        if (spriteFlash != null)
        {
            spriteFlash.PlayHeal();
        }
    }

    private float GetClipLength()
    {
        if (healAnimator == null || healAnimator.runtimeAnimatorController == null)
        {
            return 0.67f;
        }

        AnimationClip[] clips = healAnimator.runtimeAnimatorController.animationClips;
        if (clips != null && clips.Length > 0 && clips[0] != null)
        {
            return clips[0].length;
        }

        return 0.67f;
    }

    private IEnumerator DisableFxAfter(float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        if (healFxObject != null)
        {
            healFxObject.SetActive(false);
        }

        disableFxRoutine = null;
    }
}
