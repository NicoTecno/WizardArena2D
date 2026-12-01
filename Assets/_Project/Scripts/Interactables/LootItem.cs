using Game.Core;
using UnityEngine;

public enum LootType { Gold, Experience }

/// <summary>
/// Moneda u orbe de experiencia. Sale despedido, y cuando el jugador está cerca vuela hacia él y se suma a la partida.
/// </summary>
public class LootItem : MonoBehaviour
{
    [Header("Configuración del Loot")]
    [SerializeField] private LootType type = LootType.Gold;
    [SerializeField] private int amount = 10;

    [Header("Físicas de Expulsión")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private float dropForce = 3f;

    [Header("Recolección")]
    [Tooltip("Segundos antes de poder recogerlo, para que se vea cómo cae")]
    [SerializeField] private float pickupDelay = 0.4f;
    [SerializeField] private float magnetRadius = 5f;
    [SerializeField] private float magnetAcceleration = 40f;
    [SerializeField] private float collectDistance = 0.6f;

    private PlayerHealth player;
    private Collider2D playerCollider;
    private float readyTime;
    private float magnetSpeed;
    private bool collected;

    /// <summary>Lo usa quien lo genera para repartir un total entre varias piezas.</summary>
    public void SetAmount(int value)
    {
        amount = value;
    }

    private void Start()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();

        player = FindFirstObjectByType<PlayerHealth>();
        if (player != null) playerCollider = player.GetComponent<Collider2D>();
        readyTime = Time.time + pickupDelay;

        // Impulso en una dirección aleatoria
        if (rb != null)
        {
            rb.AddForce(Random.insideUnitCircle.normalized * dropForce, ForceMode2D.Impulse);
        }
    }

    private void FixedUpdate()
    {
        if (collected || Time.time < readyTime || playerCollider == null || player.IsDead) return;

        Vector2 toPlayer = (Vector2)playerCollider.bounds.center - rb.position;
        float distance = toPlayer.magnitude;

        if (distance <= collectDistance)
        {
            Collect();
        }
        else if (distance <= magnetRadius)
        {
            magnetSpeed += magnetAcceleration * Time.fixedDeltaTime;
            rb.linearVelocity = toPlayer / distance * magnetSpeed;
        }
        else
        {
            magnetSpeed = 0f;
        }
    }

    private void Collect()
    {
        collected = true;

        if (type == LootType.Gold) GameState.AddGold(amount);
        else GameState.AddExperience(amount);
        GameAudio.Play(type == LootType.Gold ? "loot_gold" : "loot_exp", 0.7f, 0.12f);
        Fx.Burst(transform.position, type == LootType.Gold ? new Color(1f, 0.85f, 0.25f) : new Color(0.5f, 1f, 0.75f), 4, 2.5f, 0.1f, 0.25f);
        GameState.Save(); // lo recogido no se pierde aunque se cierre el juego

        Destroy(gameObject);
    }
}
