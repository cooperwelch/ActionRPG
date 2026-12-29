using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class SpriteFlash : MonoBehaviour
{
    [SerializeField]
    [FormerlySerializedAs("_flashColor")]
    private Color _damageFlashColor = Color.red;

    [SerializeField]
    [FormerlySerializedAs("_secondFlashColor")]
    private Color _secondDamageFlashColor = new Color(1f, 0.64705884f, 0f, 1f);

    [SerializeField] private Color _healFlashColor = new Color(0x58 / 255f, 0xf8 / 255f, 0x98 / 255f, 1f);

    [SerializeField]
    [FormerlySerializedAs("_flashTime")]
    [FormerlySerializedAs("_damageFlashTime")]
    private float _damageFlashDuration;

    [SerializeField]
    [FormerlySerializedAs("_flashAlpha")]
    private float _damageFlashAlpha = 0.7f;

    [SerializeField]
    [FormerlySerializedAs("_flashCount")]
    private int _damageFlashCount;

    [SerializeField] private float _healFlashDuration = 0.2f;

    [SerializeField]
    [FormerlySerializedAs("_healFlashPeakAmount")]
    private float _healFlashAlpha = 0.75f;

    private SpriteRenderer _spriteRenderer;
    private Material _material;
    private Coroutine _flashRoutine;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _material = _spriteRenderer.material;
    }

    public void PlayDamage()
    {
        if (_flashRoutine != null)
            StopCoroutine(_flashRoutine);

        _flashRoutine = StartCoroutine(DoDamageFlash());
    }

    public void PlayHeal()
    {
        if (_flashRoutine != null)
            StopCoroutine(_flashRoutine);

        _flashRoutine = StartCoroutine(DoHealFlash());
    }

    public void StopFlash()
    {
        if (_flashRoutine != null)
        {
            StopCoroutine(_flashRoutine);
            _flashRoutine = null;
        }

        if (_material != null)
        {
            _material.SetFloat("_FlashAmount", 0f);
        }
    }

    private IEnumerator DoDamageFlash()
    {
        for (int i = 0; i < _damageFlashCount; i++)
        {
            _material.SetColor("_FlashColor", _damageFlashColor);
            _material.SetFloat("_FlashAmount", _damageFlashAlpha);
            yield return new WaitForSeconds(_damageFlashDuration);

            _material.SetColor("_FlashColor", _secondDamageFlashColor);
            _material.SetFloat("_FlashAmount", _damageFlashAlpha);
            yield return new WaitForSeconds(_damageFlashDuration);

            _material.SetFloat("_FlashAmount", 0f);
            yield return new WaitForSeconds(_damageFlashDuration);
        }

        _flashRoutine = null;
    }

    private IEnumerator DoHealFlash()
    {
        if (_material == null || _healFlashDuration <= 0f)
        {
            _flashRoutine = null;
            yield break;
        }

        _material.SetColor("_FlashColor", _healFlashColor);

        float half = _healFlashDuration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float amount = Mathf.Clamp01(elapsed / half) * _healFlashAlpha;
            _material.SetFloat("_FlashAmount", amount);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float amount = _healFlashAlpha * (1f - Mathf.Clamp01(elapsed / half));
            _material.SetFloat("_FlashAmount", amount);
            yield return null;
        }

        _material.SetFloat("_FlashAmount", 0f);
        _flashRoutine = null;
    }

    private void OnDisable()
    {
        if (_flashRoutine != null)
        {
            StopCoroutine(_flashRoutine);
            _flashRoutine = null;
        }

        if (_material != null)
        {
            _material.SetFloat("_FlashAmount", 0f);
        }
    }
}
