using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("Salud del Jugador")]
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;

    [Header("Invulnerabilidad")]
    [Tooltip("Segundos sin recibir daño después de un golpe")]
    [SerializeField] private float invulnerabilityAfterHit = 0.6f;
    [SerializeField] private float blinkInterval = 0.08f;

    [Header("Muerte")]
    [Tooltip("Escena a la que se vuelve desde la pantalla de muerte")]
    [SerializeField] private string hubSceneName = "Scene_Hub";

    [Header("Referencias de UI")]
    [SerializeField] private Image healthBarFill;

    private SpriteRenderer spriteRenderer;
    private float invulnerableUntil;
    private float blinkUntil;
    private bool isDead;

    public bool IsDead => isDead;
    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public float CurrentHealth => currentHealth;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthUI();
    }

    private void Update()
    {
        // Parpadeo mientras dura la invulnerabilidad por golpe
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = Time.time >= blinkUntil || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0;
        }
    }

    /// <summary>Protege al jugador durante "seconds" (lo usa el dash). No acorta una protección más larga.</summary>
    public void GrantInvulnerability(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    public void TakeDamage(float amount)
    {
        if (isDead || IsInvulnerable) return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth); // Evita valores negativos

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        GrantInvulnerability(invulnerabilityAfterHit);
        blinkUntil = Time.time + invulnerabilityAfterHit;
    }

    private void UpdateHealthUI()
    {
        if (healthBarFill != null)
        {
            // Modifica la barra en una proporción de 0.0 a 1.0
            healthBarFill.fillAmount = currentHealth / maxHealth;
        }
    }

    private void Die()
    {
        isDead = true;
        blinkUntil = 0f;
        Debug.Log("¡El Player ha muerto!");
        Game.UI.DeathScreen.Show(hubSceneName);
    }
}
