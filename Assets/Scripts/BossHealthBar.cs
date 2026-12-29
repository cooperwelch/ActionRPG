using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Root-level boss health UI. Hidden until a boss fight roar, then faded out
// when that fight explicitly dismisses it.
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform frameRect;
    [SerializeField] private Image frameImage;
    [SerializeField] private RectTransform contentRect;
    [SerializeField] private TMP_Text label;
    [SerializeField] private RectTransform barsRect;
    [SerializeField] private RectTransform emptySlotsRoot;
    [SerializeField] private RectTransform filledSlotsRoot;
    [SerializeField] private GameObject emptyPipTemplate;
    [SerializeField] private GameObject filledPipTemplate;
    [SerializeField] private SubzoneAudioManager subzoneAudioManager;
    [SerializeField] private float labelSpacing = 6f;
    [SerializeField] private float fadeInDuration = 0.35f;
    [SerializeField] private float fadeOutDuration = 0.35f;
    [SerializeField] private float fillInterval = 0.15f;

    private readonly List<GameObject> emptyPips = new List<GameObject>();
    private readonly List<GameObject> filledPips = new List<GameObject>();
    private Coroutine fadeRoutine;
    private Coroutine fillRoutine;
    private int maxHealth;
    private int currentHealth;
    private bool isShown;

    private void Awake()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        HideImmediate();
    }

    public void Show(int healthCapacity)
    {
        maxHealth = Mathf.Max(0, healthCapacity);
        currentHealth = 0;
        RebuildSlots(maxHealth);
        SetHealth(0);
        ApplyLayout();

        isShown = true;
        StartFade(1f, fadeInDuration);
        StartFill();
    }

    public void Hide()
    {
        if (!isShown && (canvasGroup == null || canvasGroup.alpha <= 0f))
        {
            HideImmediate();
            return;
        }

        isShown = false;
        StopFill();
        StartFade(0f, fadeOutDuration);
    }

    // Lets a scripted sequence drive the fade-out frame by frame.
    public float BeginManualFadeOut()
    {
        isShown = false;
        StopFill();
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        return canvasGroup != null ? canvasGroup.alpha : 0f;
    }

    public void SetAlpha(float alpha)
    {
        if (canvasGroup != null) canvasGroup.alpha = alpha;
    }

    public void SetHealth(int health)
    {
        currentHealth = Mathf.Clamp(health, 0, maxHealth);
        for (int i = 0; i < filledPips.Count; i++)
        {
            if (filledPips[i] != null)
            {
                filledPips[i].SetActive(i < currentHealth);
            }
        }
    }

    public void Decrement(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        StopFill();
        SetHealth(currentHealth - amount);
    }

    private void StartFill()
    {
        StopFill();
        fillRoutine = StartCoroutine(Fill());
    }

    private void StopFill()
    {
        if (fillRoutine != null)
        {
            StopCoroutine(fillRoutine);
            fillRoutine = null;
        }
    }

    private IEnumerator Fill()
    {
        for (int i = 0; i < filledPips.Count; i++)
        {
            GameObject pip = filledPips[i];
            if (pip != null && !pip.activeSelf)
            {
                yield return new WaitForSeconds(fillInterval);
                if (pip != null && !pip.activeSelf)
                {
                    if (subzoneAudioManager != null)
                    {
                        subzoneAudioManager.PlayArcadeJump();
                    }

                    pip.SetActive(true);
                    currentHealth = i + 1;
                }
            }
        }

        fillRoutine = null;
    }

    private void RebuildSlots(int capacity)
    {
        ClearSlots(emptySlotsRoot, emptyPips, emptyPipTemplate);
        ClearSlots(filledSlotsRoot, filledPips, filledPipTemplate);

        for (int i = 0; i < capacity; i++)
        {
            emptyPips.Add(CreatePip(emptyPipTemplate, emptySlotsRoot, "Health Bar Empty " + (i + 1).ToString("D2"), true));
            filledPips.Add(CreatePip(filledPipTemplate, filledSlotsRoot, "Health Bar Filled " + (i + 1).ToString("D2"), false));
        }
    }

    private static GameObject CreatePip(GameObject template, RectTransform parent, string name, bool active)
    {
        GameObject pip = Instantiate(template, parent);
        pip.name = name;
        pip.SetActive(active);
        return pip;
    }

    private static void ClearSlots(RectTransform root, List<GameObject> slots, GameObject template)
    {
        slots.Clear();
        if (root == null)
        {
            return;
        }

        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Transform child = root.GetChild(i);
            if (template != null && child.gameObject == template)
            {
                continue;
            }

            DestroyImmediate(child.gameObject);
        }
    }

    private void ApplyLayout()
    {
        float pipWidth = 4f;
        float pipHeight = 8f;
        RectTransform templateRect = emptyPipTemplate != null ? emptyPipTemplate.transform as RectTransform : null;
        if (templateRect != null)
        {
            pipWidth = templateRect.sizeDelta.x;
            pipHeight = templateRect.sizeDelta.y;
        }

        float pipSpacing = GetPipSpacing();
        float barsWidth = maxHealth > 0
            ? (maxHealth * pipWidth) + ((maxHealth - 1) * pipSpacing)
            : 0f;

        if (barsRect != null)
        {
            barsRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barsWidth);
            barsRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, pipHeight);
        }

        if (emptySlotsRoot != null)
        {
            emptySlotsRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barsWidth);
            emptySlotsRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, pipHeight);
            LayoutRebuilder.ForceRebuildLayoutImmediate(emptySlotsRoot);
        }

        if (filledSlotsRoot != null)
        {
            filledSlotsRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barsWidth);
            filledSlotsRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, pipHeight);
            LayoutRebuilder.ForceRebuildLayoutImmediate(filledSlotsRoot);
        }

        float labelWidth = 0f;
        if (label != null)
        {
            label.ForceMeshUpdate();
            labelWidth = label.preferredWidth;
        }

        float contentWidth = labelWidth + (barsWidth > 0f ? labelSpacing + barsWidth : 0f);
        float horizontalInset = 0f;
        if (contentRect != null)
        {
            horizontalInset = contentRect.offsetMin.x - contentRect.offsetMax.x;
        }

        RectTransform root = transform as RectTransform;
        if (root != null)
        {
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Ceil(contentWidth + horizontalInset));
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect != null ? contentRect : root);
    }

    private float GetPipSpacing()
    {
        HorizontalLayoutGroup layout = null;
        if (emptySlotsRoot != null)
        {
            layout = emptySlotsRoot.GetComponent<HorizontalLayoutGroup>();
        }

        if (layout == null && filledSlotsRoot != null)
        {
            layout = filledSlotsRoot.GetComponent<HorizontalLayoutGroup>();
        }

        return layout != null ? layout.spacing : 0f;
    }

    private void StartFade(float targetAlpha, float duration)
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        fadeRoutine = StartCoroutine(FadeTo(targetAlpha, duration));
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        if (canvasGroup == null)
        {
            yield break;
        }

        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        float startAlpha = canvasGroup.alpha;
        if (duration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
            fadeRoutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        fadeRoutine = null;
    }

    private void HideImmediate()
    {
        isShown = false;
        StopFill();
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }
    }
}
