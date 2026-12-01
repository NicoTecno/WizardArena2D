using System.Collections.Generic;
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

    private readonly HashSet<Collider2D> alreadyHit = new HashSet<Collider2D>();
    private ElementData currentData;
    private int level;
    private int pierceLeft;
    private bool impacted;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (anim == null) anim = GetComponent<Animator>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    public void Setup(ElementData data, Vector2 direction, int spellLevel)
    {
        currentData = data;
        level = spellLevel;
        pierceLeft = data.GetLevel(level).pierce;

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

        // Proyectiles con cuadros propios (sin Animator): se animan solos y conservan sus colores
        if (data.projectileFrames != null && data.projectileFrames.Length > 0 && data.animatorController == null)
        {
            if (anim != null) anim.enabled = false;
            spriteRenderer.sprite = data.projectileFrames[0];
            spriteRenderer.color = Color.white;
            gameObject.AddComponent<SpriteAnimator>().Setup(data.projectileFrames, data.projectileFrameRate);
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
        if (currentData == null || impacted) return;
        if (collision.CompareTag("Player")) return;
        if (collision.isTrigger) return;
        if (!alreadyHit.Add(collision)) return; // un golpe por objetivo

        float damage = currentData.GetLevel(level).damage;

        // 1. Aplicar daño
        if (collision.TryGetComponent<IDamageable>(out var damageable))
        {
            damageable.TakeDamage(damage);
        }

        // 2. Aplicar efectos
        foreach (EffectStrategy effect in currentData.effects)
        {
            if (effect != null)
            {
                effect.ApplyEffect(collision.gameObject, gameObject, damage, level);
            }
        }

        // 3. Atraviesa enemigos mientras le queden cargas
        if (pierceLeft > 0 && collision.TryGetComponent<EnemyAI>(out _))
        {
            pierceLeft--;
            return;
        }

        StartCoroutine(HandleImpact());
    }

    private System.Collections.IEnumerator HandleImpact()
    {
        // Frenar el proyectil y desactivar colisiones para que no vuelva a dañar
        impacted = true;
        Game.Core.GameAudio.Play("impact", 0.6f);
        Game.Core.Fx.Burst(transform.position, currentData.elementColor, 7, 4f, 0.13f, 0.3f);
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
