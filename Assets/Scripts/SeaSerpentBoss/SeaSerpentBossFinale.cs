using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ends the Sea Serpent fight with a scripted lightning strike and moves on to the next scene.
public class SeaSerpentBossFinale : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SeaSerpentBossController boss;
    [SerializeField] private Attack player;
    [SerializeField] private LightningFlashIntro backgroundFlash;
    [SerializeField] private Fader fader;
    [SerializeField] private SubzoneHUD subzoneHUD;
    [Tooltip("Full-screen white sprite parented to the camera. Renders above the world and below the HUD.")]
    [SerializeField] private SpriteRenderer whiteSheet;
    [SerializeField] private SeaSerpentFinalLightning finalLightningPrefab;

    [Header("Triggers")]
    [SerializeField] private int playerHealthThreshold = 2;
    [Range(0f, 1f)]
    [SerializeField] private float bossHealthThreshold = 0.25f;

    [Header("Final Strike")]
    [Tooltip("Real seconds until time stops. The white sheet, the hero's fade to black, and the boss meter fade-out share this duration.")]
    [SerializeField] private float slowdownDuration = 1f;
    [Tooltip("Time scale over the slowdown, from 1 down to 0.")]
    [SerializeField] private AnimationCurve slowdownCurve = DefaultSlowdownCurve();
    [Tooltip("Real seconds to hold the frozen frame before fading to black.")]
    [SerializeField] private float holdDuration = 2f;

    [Header("Transition")]
    [SerializeField] private float fadeToBlackDuration = 2f;
    [Tooltip("Real seconds to stay on black after the fade finishes, before loading the next scene.")]
    [SerializeField] private float blackHoldDuration = 2f;
    [SerializeField] private string nextSceneName = "Subzone Intro Wrecked Ship";

    private PlayerMovement playerMovement;
    private bool isWatching;
    private bool sequenceStarted;
    private bool finalePlaying;
    private float baseFixedDeltaTime;
    private bool timeModified;

    private void Awake()
    {
        if (boss == null) boss = GetComponent<SeaSerpentBossController>();
        if (player == null) player = FindObjectOfType<Attack>();
        if (backgroundFlash == null) backgroundFlash = FindObjectOfType<LightningFlashIntro>();
        if (fader == null) fader = FindObjectOfType<Fader>();
        if (subzoneHUD == null)
        {
            SeaSerpentBossFightDirector director = FindObjectOfType<SeaSerpentBossFightDirector>();
            subzoneHUD = director != null && director.HUD != null ? director.HUD : FindObjectOfType<SubzoneHUD>();
        }

        if (player != null)
        {
            playerMovement = player.GetComponent<PlayerMovement>();
            player.PreventDeath = true;
        }

        if (whiteSheet != null)
        {
            SetSheetAlpha(0f);
            whiteSheet.enabled = false;
        }
    }

    private void OnDestroy()
    {
        StopWatching();
        RestoreTime();

        if (sequenceStarted && GameManager.sharedInstance != null)
        {
            GameManager.sharedInstance.PauseLocked = false;
        }
    }

    public void BeginWatching()
    {
        if (isWatching || sequenceStarted) return;

        isWatching = true;
        boss.Health.OnHealthChanged += HandleBossHealthChanged;
        if (player != null) player.OnDamaged += HandlePlayerDamaged;

        HandlePlayerDamaged();
    }

    private void StopWatching()
    {
        if (!isWatching) return;

        isWatching = false;
        if (boss != null && boss.Health != null) boss.Health.OnHealthChanged -= HandleBossHealthChanged;
        if (player != null) player.OnDamaged -= HandlePlayerDamaged;
    }

    private void HandleBossHealthChanged(int current, int max)
    {
        if (current <= max * bossHealthThreshold) BeginSequence();
    }

    private void HandlePlayerDamaged()
    {
        if (player != null && PlayerStats.Health <= playerHealthThreshold) BeginSequence();
    }

    private void BeginSequence()
    {
        if (sequenceStarted) return;
        sequenceStarted = true;
        StopWatching();

        boss.Health.DisableDamage();
        boss.Attacks.ExtinguishAcid();
        boss.RequestFinale();

        if (backgroundFlash != null) backgroundFlash.StopFlashing();
        if (GameManager.sharedInstance != null) GameManager.sharedInstance.PauseLocked = true;

        // The player keeps control until the final bolt strikes.
        if (player != null) player.DisableDamage();
    }

    // Called by the boss state machine once its current cycle has finished.
    public void PlayFinale()
    {
        if (finalePlaying) return;
        finalePlaying = true;
        StartCoroutine(FinaleRoutine());
    }

    private IEnumerator FinaleRoutine()
    {
        SeaSerpentBossMotor motor = boss.Motor;
        SeaSerpentBossAnimatorBridge bridge = boss.AnimatorBridge;

        motor.StopMove();

        if (bridge.IsSideFacing)
        {
            bridge.PlayTurnFront();
            yield return new WaitUntil(bridge.IsTurnFrontFinished);
        }

        motor.MoveTo(boss.CenterPosition);
        yield return new WaitUntil(() => motor.IsAtTarget());
        motor.StopMove();

        yield return new WaitUntil(bridge.IsInFrontIdle);

        bridge.PlayRoar();
        yield return new WaitUntil(bridge.IsRoarFinished);

        motor.StartIdle();
        bridge.PlayFinalLightning();
        yield return new WaitUntil(bridge.HasLightningTelegraphFired);

        Vector3 strikePoint = boss.Attacks.GetShipCenterPoint();
        if (finalLightningPrefab != null)
        {
            SeaSerpentFinalLightning bolt = Instantiate(finalLightningPrefab, strikePoint, Quaternion.identity);
            bolt.SetSortingOrder(boss.Attacks.LightningSortingOrder);
            // React inside the animation event so the effects start on the impact frame.
            bolt.Struck += () => StartCoroutine(FinalStrike(strikePoint));
            yield break;
        }

        yield return FinalStrike(strikePoint);
    }

    private IEnumerator FinalStrike(Vector3 strikePoint)
    {
        SpriteRenderer hero = player.SpriteRenderer;

        float offset = player.transform.position.x - strikePoint.x;
        float direction;
        if (Mathf.Abs(offset) < 0.01f) direction = playerMovement.controller.FacingRight ? -1f : 1f;
        else direction = offset < 0f ? -1f : 1f;

        // Face the bolt so the knockback carries the hero away from it.
        playerMovement.controller.SetFacingRight(direction < 0f);
        player.PlayFinishingHit(direction);
        SnapToHitPose(player.animator);

        if (whiteSheet != null)
        {
            FitSheetToCamera();
            whiteSheet.enabled = true;
            hero.sortingLayerID = whiteSheet.sortingLayerID;
            hero.sortingOrder = whiteSheet.sortingOrder + 1;
        }

        baseFixedDeltaTime = Time.fixedDeltaTime;
        timeModified = true;

        float duration = Mathf.Max(0.01f, slowdownDuration);
        float elapsed = 0f;

        float meterAlpha = subzoneHUD != null ? subzoneHUD.BeginBossHealthBarFadeOut() : 0f;

        while (elapsed < duration)
        {
            yield return null;

            elapsed = Mathf.Min(duration, elapsed + Time.unscaledDeltaTime);
            float t = elapsed / duration;

            SetTimeScale(Mathf.Clamp01(slowdownCurve.Evaluate(t)));
            hero.color = Color.Lerp(Color.white, Color.black, t);
            SetSheetAlpha(t);
            if (subzoneHUD != null) subzoneHUD.SetBossHealthBarAlpha(Mathf.Lerp(meterAlpha, 0f, t));
        }

        SetTimeScale(0f);
        hero.color = Color.black;
        SetSheetAlpha(1f);
        if (subzoneHUD != null) subzoneHUD.SetBossHealthBarAlpha(0f);

        if (holdDuration > 0f) yield return new WaitForSecondsRealtime(holdDuration);

        if (fader != null)
        {
            yield return fader.DoSmoothFadeIn(fadeToBlackDuration, true);
        }

        if (blackHoldDuration > 0f) yield return new WaitForSecondsRealtime(blackHoldDuration);

        RestoreTime();
        SceneManager.LoadScene(nextSceneName);
    }

    // Crouching has no direct transition into the hit state, so skip straight to it.
    private static void SnapToHitPose(Animator animator)
    {
        string[] hitStates = { "subzone_hero_hit_armored", "subzone_hero_hit" };
        foreach (string state in hitStates)
        {
            int hash = Animator.StringToHash(state);
            if (!animator.HasState(0, hash)) continue;
            animator.Play(hash, 0, 0f);
            animator.Update(0f);
            return;
        }
    }

    private void SetTimeScale(float scale)
    {
        Time.timeScale = scale;
        // Keep physics stepping every frame in slow motion so the knockback arc stays smooth.
        Time.fixedDeltaTime = baseFixedDeltaTime * Mathf.Max(scale, 0.01f);
    }

    private void RestoreTime()
    {
        if (!timeModified) return;

        timeModified = false;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baseFixedDeltaTime;
    }

    private void SetSheetAlpha(float alpha)
    {
        if (whiteSheet == null) return;
        whiteSheet.color = new Color(1f, 1f, 1f, alpha);
    }

    private void FitSheetToCamera()
    {
        Camera cam = Camera.main;
        if (cam == null || whiteSheet.sprite == null || !cam.orthographic) return;

        Transform sheet = whiteSheet.transform;
        if (sheet.parent != cam.transform)
        {
            sheet.SetParent(cam.transform, false);
            sheet.localPosition = new Vector3(0f, 0f, cam.nearClipPlane + 1f);
            sheet.localRotation = Quaternion.identity;
        }

        Vector2 size = whiteSheet.sprite.bounds.size;
        float height = cam.orthographicSize * 2f;
        float width = height * cam.aspect;
        float scale = Mathf.Max(width / size.x, height / size.y) * 1.1f;
        sheet.localScale = new Vector3(scale, scale, 1f);
    }

    // Sharp initial drop, then a long taper so the hero slows while still rising.
    private static AnimationCurve DefaultSlowdownCurve()
    {
        const int samples = 8;
        var keys = new Keyframe[samples + 1];
        for (int i = 0; i <= samples; i++)
        {
            float t = (float)i / samples;
            float u = 1f - t;
            float value = u * u * u * u * u;
            float slope = -5f * u * u * u * u;
            keys[i] = new Keyframe(t, value, slope, slope);
        }
        return new AnimationCurve(keys);
    }
}
