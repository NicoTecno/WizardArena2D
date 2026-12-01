using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Game.Interfaces;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private Slider healthSlider;

    private float currentHealth;
    private bool isInvulnerable = false;
    private Animator animator; // 1. Guardamos la referencia al Animator
    private bool isDead = false;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public bool IsInvulnerable => isInvulnerable;

    private void Awake()
    {
        currentHealth = maxHealth;
        animator = GetComponent<Animator>(); // 2. Obtenemos el Animator del objeto
        UpdateUI();
    }

    public void SetInvulnerable(bool state)
    {
        isInvulnerable = state;
    }

    public void TakeDamage(float damageAmount)
    {
        // Si está invulnerable o ya murió, ignoramos el daño
        if (isInvulnerable || isDead) return;

        currentHealth -= damageAmount;
        currentHealth = Mathf.Max(currentHealth, 0f);

        UpdateUI();

        if (currentHealth <= 0f)
        {
            Die();
        }
        else
        {
            // 3. Disparamos la animación de daño si sigue vivo
            if (animator != null)
            {
                animator.SetTrigger("Hurt");
            }
        }
    }

    private void UpdateUI()
    {
        if (healthSlider != null)
        {
            healthSlider.value = currentHealth / maxHealth;
        }
    }

    private void Die()
    {
        isDead = true;

        if (animator != null)
        {
            // 4. Activamos el estado de muerte en el Animator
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

    private void Start()
    {
        if (CompareTag("Boss") && Game.UI.BossHealthBar.Instance != null)
        {
            Game.UI.BossHealthBar.Instance.RegisterBoss(this);
        }
    }
}