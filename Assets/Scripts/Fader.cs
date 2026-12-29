using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Fader : MonoBehaviour
{
    public const float SteppedFadeAlphaStep = 0.2f;
    public const float SteppedFadeStepDelay = 0.08f;

    /// <summary>
    /// Total time for a full 0↔1 stepped fade using the default step values.
    /// </summary>
    public static float SteppedFadeDuration =>
        (1f / SteppedFadeAlphaStep) * SteppedFadeStepDelay;

    private const float AlphaEpsilon = 0.001f;

    private Image image;
    private Coroutine activeFade;
    private int activeFadeId;
    public bool doSteppedFade = true;

    private void Awake()
    {
        image = GetComponent<Image>();
        SetAlpha(1.0f);
    }

    private void OnDisable()
    {
        activeFadeId++;
        activeFade = null;
    }

    private void Start()
    {
        if (doSteppedFade)
        {
            SteppedFadeOut();
        } else
        {
            SmoothFadeOut();
        }
    }

    public void SmoothFadeOut()
    {
        StartFade(DoSmoothFadeOut(2.0f));
    }

    public void SmoothFadeIn()
    {
        StartFade(DoSmoothFadeIn(2.0f));
    }

    public IEnumerator DoSmoothFadeOut(float duration)
    {
        int fadeId = BeginFade();
        float startAlpha = image.color.a;
        float elapsedTime = 0f;

        while (fadeId == activeFadeId && image.color.a > AlphaEpsilon)
        {
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsedTime / duration);
            SetAlpha(Mathf.Lerp(startAlpha, 0f, t));
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        if (fadeId != activeFadeId)
        {
            yield break;
        }

        SetAlpha(0f);
        yield return null;
        ClearActiveFadeIfCurrent(fadeId);
    }

    public IEnumerator DoSmoothFadeIn(float duration, bool useUnscaledTime = false)
    {
        int fadeId = BeginFade();
        float startAlpha = image.color.a;
        float elapsedTime = 0f;

        while (fadeId == activeFadeId && image.color.a < 1.0f - AlphaEpsilon)
        {
            float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsedTime / duration);
            SetAlpha(Mathf.Lerp(startAlpha, 1.0f, t));
            elapsedTime += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            yield return null;
        }

        if (fadeId != activeFadeId)
        {
            yield break;
        }

        SetAlpha(1.0f);
        yield return null;
        ClearActiveFadeIfCurrent(fadeId);
    }

    public void SteppedFadeOut(float step = SteppedFadeAlphaStep)
    {
        StartFade(DoSteppedFadeOut(step));
    }

    public void SteppedFadeIn(float step = SteppedFadeAlphaStep)
    {
        StartFade(DoSteppedFadeIn(step));
    }

    public IEnumerator DoSteppedFadeOut(float step = SteppedFadeAlphaStep)
    {
        int fadeId = BeginFade();
        float safeStep = Mathf.Max(step, AlphaEpsilon);

        while (fadeId == activeFadeId && image.color.a > AlphaEpsilon)
        {
            float nextAlpha = Mathf.Clamp01(image.color.a - safeStep);
            if (nextAlpha <= AlphaEpsilon)
            {
                nextAlpha = 0f;
            }

            SetAlpha(nextAlpha);
            yield return new WaitForSeconds(SteppedFadeStepDelay);
        }

        if (fadeId != activeFadeId)
        {
            yield break;
        }

        SetAlpha(0f);
        yield return null;
        ClearActiveFadeIfCurrent(fadeId);
    }

    public IEnumerator DoSteppedFadeIn(float step = SteppedFadeAlphaStep)
    {
        int fadeId = BeginFade();
        float safeStep = Mathf.Max(step, AlphaEpsilon);

        while (fadeId == activeFadeId && image.color.a < 1f - AlphaEpsilon)
        {
            float nextAlpha = Mathf.Clamp01(image.color.a + safeStep);
            if (nextAlpha >= 1f - AlphaEpsilon)
            {
                nextAlpha = 1f;
            }

            SetAlpha(nextAlpha);
            yield return new WaitForSeconds(SteppedFadeStepDelay);
        }

        if (fadeId != activeFadeId)
        {
            yield break;
        }

        SetAlpha(1f);
        yield return null;
        ClearActiveFadeIfCurrent(fadeId);
    }

    private void StartFade(IEnumerator routine)
    {
        activeFade = StartCoroutine(routine);
    }

    private int BeginFade()
    {
        activeFadeId++;
        if (activeFade != null)
        {
            StopCoroutine(activeFade);
            activeFade = null;
        }

        return activeFadeId;
    }

    private void ClearActiveFadeIfCurrent(int fadeId)
    {
        if (fadeId == activeFadeId)
        {
            activeFade = null;
        }
    }

    private void SetAlpha(float alpha)
    {
        Color color = image.color;
        color.a = Mathf.Clamp01(alpha);
        image.color = color;
    }
}
