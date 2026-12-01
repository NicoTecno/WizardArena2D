using UnityEngine;

public class FastLaser : MonoBehaviour
{
    [SerializeField] private float speed = 60f; // Velocidad del desplazamiento
    [SerializeField] private float lifeTime = 0.3f; // Tiempo total de vida

    private void Start()
    {
        // Se destruye automáticamente después de 0.3 segundos
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        // Mueve el rayo/proyectil hacia la derecha
        transform.Translate(Vector3.right * speed * Time.deltaTime);
    }
}