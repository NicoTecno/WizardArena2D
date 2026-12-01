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
        if (PlayerDamage.TryDamage(collision, damage))
        {
            Destroy(gameObject);
        }
    }
}