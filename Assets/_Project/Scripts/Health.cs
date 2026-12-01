using System;
using UnityEngine;
using UnityEngine.UI;
using Game.Interfaces;

/// <summary>
/// Única fuente de verdad de vida y daño: la usan enemigos, boss y jugador (PlayerHealth hereda de acá).
/// </summary>
public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;
    [Tooltip("Opcional: barra de vida que se actualiza sola")]
    [SerializeField] private Slider healthSlider;
    [Tooltip("Segundos sin recibir daño después de un golpe. 0 = sin protección (enemigos y boss)")]
    [SerializeField] private float invulnerabilityAfterHit = 0f;
    [Tooltip("Daño máximo que puede recibir de un solo golpe. 0 = sin límite. El boss lo usa para no saltarse fases")]
    [SerializeField] private float maxDamagePerHit = 0f;

    [Tooltip("Opcional: de dónde salen las chispas y los números de daño (por defecto, el centro del objeto)")]
    [SerializeField] private Transform feedbackAnchor;

    private float currentHealth;
    private bool isInvulnerableByState;
    private float invulnerableUntil;
    private bool isDead;
    private Animator animator;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public bool IsDead => isDead;

    /// <summary>Punto donde se muestran chispas y números de daño.</summary>
    public Vector2 FeedbackPoint => feedbackAnchor != null ? feedbackAnchor.position : transform.position;

    public void SetFeedbackAnchor(Transform anchor)
    {
        feedbackAnchor = anchor;
    }
    public bool IsInvulnerable => isInvulnerableByState || Time.time < invulnerableUntil;
    protected float InvulnerabilityAfterHit => invulnerabilityAfterHit;

    /// <summary>Se dispara cada vez que cambia la vida.</summary>
    public event Action Changed;

    /// <summary>Se dispara una sola vez, al llegar a cero.</summary>
    public event Action Died;

    protected virtual void Awake()
    {
        currentHealth = maxHealth;
        animator = GetComponent<Animator>();
        UpdateSlider();
    }

    /// <summary>Multiplica la vida máxima de un enemigo recién creado (dificultad del nivel).</summary>
    public void ScaleMaxHealth(float multiplier)
    {
        if (multiplier <= 0f) return;

        maxHealth *= multiplier;
        currentHealth = maxHealth;
        UpdateSlider();
        Changed?.Invoke();
    }

    /// <summary>Invulnerabilidad sin tiempo límite (el boss la usa mientras ataca).</summary>
    public void SetInvulnerable(bool state)
    {
        isInvulnerableByState = state;
    }

    /// <summary>Protege durante "seconds" (dash, golpe recibido). No acorta una protección más larga.</summary>
    public void GrantInvulnerability(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    public void TakeDamage(float damageAmount)
    {
        if (isDead || IsInvulnerable || damageAmount <= 0f) return;

        if (maxDamagePerHit > 0f) damageAmount = Mathf.Min(damageAmount, maxDamagePerHit);

        currentHealth = Mathf.Max(currentHealth - damageAmount, 0f);
        UpdateSlider();
        Changed?.Invoke();

        if (currentHealth <= 0f)
        {
            isDead = true;
            Game.Core.CombatFeedback.Died(this);
            OnDeath();
            Died?.Invoke();
            return;
        }

        Game.Core.CombatFeedback.Damaged(this, damageAmount);
        if (invulnerabilityAfterHit > 0f) GrantInvulnerability(invulnerabilityAfterHit);
        OnDamaged();
    }

    /// <summary>Reacción a un golpe que no mata.</summary>
    protected virtual void OnDamaged()
    {
        if (animator != null)
        {
            animator.SetTrigger("Hurt");
        }
    }

    /// <summary>Muerte por defecto (enemigos y boss).</summary>
    protected virtual void OnDeath()
    {
        if (animator != null)
        {
            animator.SetBool("IsDead", true);
        }

        // Apagamos los colliders y la IA para que no siga persiguiendo ni haciendo daño mientras muere
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        EnemyAI ai = GetComponent<EnemyAI>();
        if (ai != null) ai.enabled = false;

        // Quien maneja su propia muerte (el boss) se destruye solo cuando termina su secuencia
        if (TryGetComponent<IHandlesOwnDeath>(out _)) return;

        // Esperamos 1 segundo (duración de la animación de muerte) antes de destruir el GameObject
        Destroy(gameObject, 1.0f);
    }

    private void UpdateSlider()
    {
        if (healthSlider != null)
        {
            healthSlider.value = currentHealth / maxHealth;
        }
    }
}
