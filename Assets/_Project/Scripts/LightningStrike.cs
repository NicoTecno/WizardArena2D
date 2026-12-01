using UnityEngine;

public class LightningStrike : MonoBehaviour
{
    [SerializeField] private int damage = 20;
    [SerializeField] private float duration = 0.3f;

    private void Start()
    {
        // El rayo desaparece rápidamente tras caer
        Destroy(gameObject, duration);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player") || collision.transform.root.CompareTag("Player"))
        {
            Health health = collision.GetComponent(typeof(Health)) as Health;
            if (health == null) health = collision.GetComponentInParent(typeof(Health)) as Health;
            if (health == null) health = collision.transform.root.GetComponent(typeof(Health)) as Health;

            if (health != null)
            {
                health.TakeDamage(damage);
            }
            else
            {
                PlayerHealth pHealth = collision.GetComponent(typeof(PlayerHealth)) as PlayerHealth;
                if (pHealth == null) pHealth = collision.GetComponentInParent(typeof(PlayerHealth)) as PlayerHealth;
                if (pHealth == null) pHealth = collision.transform.root.GetComponent(typeof(PlayerHealth)) as PlayerHealth;

                if (pHealth != null)
                {
                    pHealth.TakeDamage(damage);
                }
            }
        }
    }
}