using System.Collections;
using UnityEngine;

public class LaserBeam : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform rayBody;                // El objeto hijo RayBody que escala y choca

    [Header("Detección de Paredes")]
    [SerializeField] private LayerMask wallLayer;            // Capa asignada a paredes

    [Header("Orientación")]
    // El sprite del emisor apunta hacia ABAJO sin rotar, y los puntos de spawn (P1, P2...) están rotados
    // para que el emisor mire hacia adentro de la sala. Eso significa que la dirección real del rayo es
    // "abajo" local del punto (-up), no su "right". Este offset gira el láser -90° al nacer para que su eje X
    // (el que se escala y el que usa el Raycast) coincida con la dirección del emisor.
    // Si algún día el rayo sale 90° desfasado, probá con 0 o con 90 desde el Inspector.
    [SerializeField] private float beamAngleOffset = -90f;

    [Header("Configuración de Daño")]
    [SerializeField] private int damage = 15;
    [SerializeField] private float damageInterval = 0.4f;

    [Header("Configuración de Animación y Emisor")]
    [SerializeField] private float shootDuration = 0.3f;
    [SerializeField] private float holdDuration = 1.8f;
    [SerializeField] private float targetScaleX = 50f;

    // El emisor es un objeto FIJO de la escena (hijo del punto P#). Lo asigna el BossController con SetEmitter().
    // Este láser nunca lo instancia ni lo destruye: solo le manda TurnOff al terminar (el TurnOn lo manda el BossController).
    private Animator emitterAnimator;
    private bool emitterTurnedOff = false;

    private float spriteWidth = 1f;
    private bool bodyIsRoot = false;   // true si el prefab no tiene hijo RayBody y el propio objeto hace de rayo
    private Vector3 initialBodyScale;
    private Vector3 originPosition;
    private float nextDamageTime;
    private float growthProgress = 0f;
    private bool isDestroying = false;

    public void SetEmitter(Animator emitter)
    {
        emitterAnimator = emitter;
    }

    private void Start()
    {
        // Alinear el láser con la dirección real del emisor (ver beamAngleOffset)
        transform.Rotate(0f, 0f, beamAngleOffset);

        if (rayBody == null)
        {
            rayBody = transform.Find("RayBody");
        }

        // Prefabs simples (ej. el láser de la torreta): sin hijo RayBody, el propio objeto es el rayo
        if (rayBody == null)
        {
            rayBody = transform;
            bodyIsRoot = true;
        }

        if (rayBody != null)
        {
            initialBodyScale = rayBody.localScale;
            rayBody.localScale = new Vector3(0f, initialBodyScale.y, initialBodyScale.z);

            // Ancho real del sprite en unidades (ej. 7.68). Sin esto el rayo saldría mucho más largo de lo que mide el raycast.
            SpriteRenderer bodyRenderer = rayBody.GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
            if (bodyRenderer != null && bodyRenderer.sprite != null)
            {
                spriteWidth = Mathf.Max(0.0001f, bodyRenderer.sprite.bounds.size.x);
            }
        }

        originPosition = transform.position;

        // El emisor ya se encendió (TurnOn) desde el BossController al empezar el aviso.
        // No se vuelve a mandar TurnOn acá: un trigger repetido queda "pegado" en el Animator.

        StartCoroutine(ExtendAndHoldRoutine());
    }

    private void Update()
    {
        if (isDestroying || rayBody == null) return;

        Vector3 rayOrigin = transform.parent != null ? transform.parent.position : originPosition;

        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, transform.right, targetScaleX, wallLayer);
        float currentMaxDistance = (hit.collider != null) ? hit.distance : targetScaleX;

        float currentX = currentMaxDistance * growthProgress;

        // Compensa la escala del padre para que el largo sea exacto en unidades del mundo
        float parentScaleX = 1f;
        if (rayBody.parent != null) parentScaleX = Mathf.Max(0.0001f, Mathf.Abs(rayBody.parent.lossyScale.x));

        rayBody.localScale = new Vector3(currentX / (spriteWidth * parentScaleX), initialBodyScale.y, initialBodyScale.z);

        if (bodyIsRoot && transform.parent == null)
        {
            transform.position = originPosition + transform.right * (currentX / 2f);
        }
        else
        {
            Vector3 localDir = bodyIsRoot ? transform.localRotation * Vector3.right : Vector3.right;
            rayBody.localPosition = localDir * (currentX / 2f / parentScaleX);
        }
    }

    private IEnumerator ExtendAndHoldRoutine()
    {
        float elapsed = 0f;

        while (elapsed < shootDuration)
        {
            elapsed += Time.deltaTime;
            growthProgress = Mathf.Clamp01(elapsed / shootDuration);
            yield return null;
        }

        growthProgress = 1f;

        yield return new WaitForSeconds(holdDuration);

        isDestroying = true;

        if (emitterAnimator != null)
        {
            TurnOffEmitter();
            yield return new WaitForSeconds(0.3f);
        }

        Destroy(gameObject);
    }

    private void TurnOffEmitter()
    {
        if (emitterTurnedOff) return;
        emitterTurnedOff = true;

        // El emisor es de la escena: si ya no existe (cambio de escena), Unity lo considera null
        if (emitterAnimator != null)
        {
            emitterAnimator.SetTrigger("TurnOff");
        }
    }

    private void OnDestroy()
    {
        // Seguro: si este láser se destruye por cualquier motivo, el emisor fijo no se queda encendido
        TurnOffEmitter();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (IsPlayer(collision))
        {
            TryApplyDamage(collision);
            nextDamageTime = Time.time + damageInterval;
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (Time.time >= nextDamageTime && IsPlayer(collision))
        {
            TryApplyDamage(collision);
            nextDamageTime = Time.time + damageInterval;
        }
    }

    private bool IsPlayer(Collider2D collision)
    {
        return collision.CompareTag("Player") || collision.transform.root.CompareTag("Player");
    }

    private void TryApplyDamage(Collider2D collision)
    {
        Health health = collision.GetComponent(typeof(Health)) as Health;
        if (health == null) health = collision.GetComponentInParent(typeof(Health)) as Health;
        if (health == null) health = collision.transform.root.GetComponent(typeof(Health)) as Health;

        if (health != null)
        {
            health.TakeDamage(damage);
            return;
        }

        PlayerHealth pHealth = collision.GetComponent(typeof(PlayerHealth)) as PlayerHealth;
        if (pHealth == null) pHealth = collision.GetComponentInParent(typeof(PlayerHealth)) as PlayerHealth;
        if (pHealth == null) pHealth = collision.transform.root.GetComponent(typeof(PlayerHealth)) as PlayerHealth;

        if (pHealth != null)
        {
            pHealth.TakeDamage(damage);
        }
    }
}