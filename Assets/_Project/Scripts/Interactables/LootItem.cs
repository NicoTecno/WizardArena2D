using UnityEngine;

public class LootItem : MonoBehaviour
{
    [Header("Configuración del Loot")]
    [SerializeField] private string itemName = "Oro";
    [SerializeField] private int amount = 10;

    [Header("Físicas de Expulsión")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private float dropForce = 3f;

    private bool canBePickedUp = false;

    private void Start()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();

        // Disparar un impulso en una dirección aleatoria hacia abajo/costados
        ApplyDropImpulse();

        // Pequeño retardo (0.3s) para que el jugador no lo recolecte al instante en que se abre
        Invoke(nameof(EnablePickup), 0.3f);
    }

    private void ApplyDropImpulse()
    {
        if (rb != null)
        {
            // Genera un ángulo aleatorio en 360 grados y lo convierte en dirección 2D
            float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector2 randomDirection = new Vector2(Mathf.Cos(randomAngle), Mathf.Sin(randomAngle));

            rb.AddForce(randomDirection * dropForce, ForceMode2D.Impulse);
        }
    }

    private void EnablePickup()
    {
        canBePickedUp = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!canBePickedUp) return;

        if (collision.CompareTag("Player"))
        {
            Debug.Log($"¡Recolectado {amount}x {itemName}!");

            // Acá en el futuro sumaremos oro o exp a las stats del Mago

            Destroy(gameObject);
        }
    }
}