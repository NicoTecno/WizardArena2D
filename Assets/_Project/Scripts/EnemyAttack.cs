using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [Header("Parámetros de Ataque")]
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackInterval = 1.0f; // Tiempo en segundos entre cada ataque

    private float nextAttackTime = 0f;

    private void OnCollisionStay2D(Collision2D collision)
    {
        // Si lo que estamos tocando es el Player
        if (collision.gameObject.CompareTag("Player"))
        {
            if (Time.time >= nextAttackTime)
            {
                PlayerHealth playerHealth = collision.gameObject.GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(attackDamage);
                    nextAttackTime = Time.time + attackInterval;
                }
            }
        }
    }
}