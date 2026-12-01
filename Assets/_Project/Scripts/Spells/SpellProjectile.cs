using UnityEngine;
using Game.Interfaces;
using Game.Spells.Effects;

public class SpellProjectile : MonoBehaviour
{
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator anim;
    [SerializeField] private AudioSource audioSource;

    [Header("Impacto")]
    [Tooltip("Duración del destello para hechizos sin animación de impacto")]
    [SerializeField] private float flashDuration = 0.15f;

    private static readonly int HitTrigger = Animator.StringToHash("Hit");
    private ElementData currentData;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (anim == null) anim = GetComponent<Animator>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    public void Setup(ElementData data, Vector2 direction)
    {
        currentData = data;

        // 1. Escala Visual (Agranda o achica el dibujo en pantalla)
        float scale = data.visualScale > 0 ? data.visualScale : 1f;
        transform.localScale = Vector3.one * scale;

        // 2. Ajuste del Collider (Compensa la escala para que el hitbox sea exacto)
        if (TryGetComponent<CircleCollider2D>(out var circleCol))
        {
            // Dividimos por 'scale' para que el radio en el mundo sea exactamente 'realColliderRadius'
            float targetRadius = data.realColliderRadius > 0 ? data.realColliderRadius : 0.2f;
            circleCol.radius = targetRadius / scale;
            circleCol.offset = data.colliderOffset / scale;
        }

        // 3. Visuales y Animación
        if (anim != null)
        {
            if (data.animatorController != null)
            {
                anim.enabled = true;
                anim.runtimeAnimatorController = data.animatorController;
                spriteRenderer.color = Color.white;
            }
            else
            {
                anim.enabled = false;
                spriteRenderer.color = data.elementColor;
            }
        }

        // 4. Sonido
        if (audioSource != null && data.spellSFX != null)
        {
            audioSource.clip = data.spellSFX;
            audioSource.Play();
        }

        // 5. Física y Rotación
        rb.linearVelocity = direction * data.projectileSpeed;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Destroy(gameObject, data.lifetime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (currentData == null) return;
        if (collision.CompareTag("Player")) return;
        if (collision.isTrigger) return;

        Debug.Log($"[Proyectil] Chocó con: {collision.gameObject.name} (Tag: {collision.tag})");
        // 1. Aplicar daño
        if (collision.TryGetComponent<IDamageable>(out var damageable))
        {
            damageable.TakeDamage(currentData.damage);
        }

        // 2. Aplicar efectos
        if (currentData.effects != null)
        {
            foreach (var effect in currentData.effects)
            {
                if (effect != null)
                {
                    effect.ApplyEffect(collision.gameObject, gameObject);
                }
            }
        }

        // 3. Manejo de Impacto y Destrucción
        StartCoroutine(HandleImpact());
    }

    private System.Collections.IEnumerator HandleImpact()
    {
        // Frenar el proyectil y desactivar colisiones para que no vuelva a dañar
        rb.linearVelocity = Vector2.zero;
        if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;

        if (HasHitAnimation())
        {
            anim.SetTrigger(HitTrigger);
            yield return new WaitForSeconds(0.25f);
        }
        else
        {
            // Sin animación de impacto (fuego, rayo, tierra): destello corto que crece y se apaga
            Vector3 startScale = transform.localScale;
            Color startColor = spriteRenderer != null ? spriteRenderer.color : Color.white;

            for (float t = 0f; t < flashDuration; t += Time.deltaTime)
            {
                float p = t / flashDuration;
                transform.localScale = startScale * (1f + 0.6f * p);
                if (spriteRenderer != null)
                {
                    Color c = startColor;
                    c.a = startColor.a * (1f - p);
                    spriteRenderer.color = c;
                }
                yield return null;
            }
        }

        Destroy(gameObject);
    }

    private bool HasHitAnimation()
    {
        if (anim == null || !anim.enabled || anim.runtimeAnimatorController == null) return false;

        foreach (AnimatorControllerParameter parameter in anim.parameters)
        {
            if (parameter.nameHash == HitTrigger) return true;
        }
        return false;
    }
}