using UnityEngine;

public class BossProjectile : MonoBehaviour
{
    [Header("Configuración de Movimiento y Daño")]
    [SerializeField] private float speed = 7f;         // Velocidad con la que se desplaza la bala
    [SerializeField] private int damage = 10;
    [SerializeField] private float lifetime = 4f;

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        // Avanza continuamente hacia el frente (derecha local) de la bala
        transform.Translate(Vector3.right * speed * Time.deltaTime, Space.Self);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 1. Comprobar si el impacto fue contra el Jugador
        if (collision.CompareTag("Player") || collision.transform.root.CompareTag("Player"))
        {
            // 2. Buscar componente 'Health' usando paréntesis normales ()
            Health health = collision.GetComponent(typeof(Health)) as Health;
            if (health == null) health = collision.GetComponentInParent(typeof(Health)) as Health;
            if (health == null) health = collision.transform.root.GetComponent(typeof(Health)) as Health;

            if (health != null)
            {
                health.TakeDamage(damage);
            }
            else
            {
                // 3. Buscar componente 'PlayerHealth' usando paréntesis normales ()
                PlayerHealth pHealth = collision.GetComponent(typeof(PlayerHealth)) as PlayerHealth;
                if (pHealth == null) pHealth = collision.GetComponentInParent(typeof(PlayerHealth)) as PlayerHealth;
                if (pHealth == null) pHealth = collision.transform.root.GetComponent(typeof(PlayerHealth)) as PlayerHealth;

                if (pHealth != null)
                {
                    pHealth.TakeDamage(damage);
                }
            }

            // Destruir el proyectil
            Destroy(gameObject);
        }
    }
}