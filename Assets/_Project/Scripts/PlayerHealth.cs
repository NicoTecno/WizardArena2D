using Game.Core;
using UnityEngine;

/// <summary>
/// Vida del jugador. El cálculo de daño está en Health; acá solo va lo propio del jugador:
/// parpadeo al ser golpeado y qué pasa al morir.
/// </summary>
public class PlayerHealth : Health
{
    [Header("Feedback de daño")]
    [SerializeField] private float blinkInterval = 0.08f;

    private SpriteRenderer spriteRenderer;
    private float blinkUntil;

    protected override void Awake()
    {
        base.Awake();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        // Parpadeo mientras dura la invulnerabilidad por golpe
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = Time.time >= blinkUntil || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0;
        }
    }

    protected override void OnDamaged()
    {
        blinkUntil = Time.time + InvulnerabilityAfterHit;
    }

    protected override void OnDeath()
    {
        blinkUntil = 0f;
        Debug.Log("¡El Player ha muerto!");

        // El oro y la EXP se conservan: la partida solo anota la muerte y se guarda
        GameState.RegisterDeath();
        Game.UI.DeathScreen.Show();
    }
}
