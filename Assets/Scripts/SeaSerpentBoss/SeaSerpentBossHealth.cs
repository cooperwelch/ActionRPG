using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Lives on the boss root. Player melee / projectiles hit the Head collider (Enemy layer)
// and find this via GetComponentInParent<IDamageable>().
// The serpent cannot be defeated; the fight ends in a scripted finale instead.
public class SeaSerpentBossHealth : MonoBehaviour, IDamageable
{
    // Matches the 14-slot boss HUD meter (same as the Cyclops).
    [SerializeField] private int maxHealth = 14;
    [SerializeField] private SubzoneAudioManager audioManager;
    [SerializeField] private SpriteFlash[] damageFlashes;
    [Tooltip("Colliders the player hits to damage the serpent. Disabled when the finale begins.")]
    [SerializeField] private Collider2D[] hurtboxes;

    private bool isVulnerable;
    private bool damageDisabled;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;

    // Off until the fight actually starts (intro can't be cheesed).
    public bool IsVulnerable
    {
        get => isVulnerable;
        set => isVulnerable = value && !damageDisabled;
    }

    public event Action<int, int> OnHealthChanged;

    private void Awake()
    {
        CurrentHealth = maxHealth;

        if (hurtboxes == null || hurtboxes.Length == 0)
        {
            var found = new List<Collider2D>();
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            foreach (Collider2D candidate in GetComponentsInChildren<Collider2D>(true))
            {
                if (candidate.gameObject.layer == enemyLayer) found.Add(candidate);
            }
            hurtboxes = found.ToArray();
        }
    }

    // Permanently makes the serpent immune for the rest of the scene.
    public void DisableDamage()
    {
        damageDisabled = true;
        isVulnerable = false;

        if (hurtboxes == null) return;
        foreach (Collider2D hurtbox in hurtboxes)
        {
            if (hurtbox != null) hurtbox.enabled = false;
        }
    }

    // IDamageable
    public void Damage(int damage, float damageDirection)
    {
        if (!IsVulnerable) return;

        if (audioManager != null)
        {
            audioManager.PlayAttackHit();
        }

        TakeDamage(damage);

        foreach (SpriteFlash flash in damageFlashes)
        {
            if (flash != null) flash.PlayDamage();
        }
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;
        if (damageDisabled) return;

        CurrentHealth = Mathf.Max(1, CurrentHealth - amount);
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }
}
