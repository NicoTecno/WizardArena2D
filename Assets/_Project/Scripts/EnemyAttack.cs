using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    [Header("Parámetros de Ataque")]
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float attackInterval = 1.0f; // Tiempo en segundos entre cada ataque

    private float nextAttackTime = 0f;

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (Time.time >= nextAttackTime && PlayerDamage.TryDamage(collision.collider, attackDamage))
        {
            nextAttackTime = Time.time + attackInterval;
        }
    }
}