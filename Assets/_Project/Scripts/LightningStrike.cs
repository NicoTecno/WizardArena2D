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
        PlayerDamage.TryDamage(collision, damage);
    }
}