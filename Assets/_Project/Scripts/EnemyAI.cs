using System.Collections;
using UnityEngine;
using Game.Interfaces;

public class EnemyAI : MonoBehaviour, ISlowable, IKnockbackable, IBurnable
{
    [Header("Parámetros de Persecución")]
    [SerializeField] private float baseMoveSpeed = 3.5f;
    [SerializeField] private float stopDistance = 0.5f;

    [Header("Parámetros de Knockback")]
    [SerializeField] private float knockbackDuration = 0.2f;

    private float currentMoveSpeed;
    private Transform playerTransform;
    private Rigidbody2D rb;
    private Animator animator; // 1. Referencia al Animator
    private Coroutine slowCoroutine;

    private bool isBeingKnockbacked = false;
    private bool isSlowed;
    private bool isBurning;
    private Coroutine burnCoroutine;
    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private Health health;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>(); // 2. Obtenemos el componente Animator
        currentMoveSpeed = baseMoveSpeed;
        health = GetComponent<Health>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;
    }

    private void FixedUpdate()
    {
        if (isBeingKnockbacked || playerTransform == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        if (distanceToPlayer > stopDistance)
        {
            Vector2 direction = ((Vector2)playerTransform.position - rb.position).normalized;
            rb.MovePosition(rb.position + direction * currentMoveSpeed * Time.fixedDeltaTime);

            // 3. Enviamos la dirección actual al Blend Tree
            UpdateAnimator(direction);
        }
        else
        {
            // Si está frenado, enviamos 0 para que no camine
            UpdateAnimator(Vector2.zero);
        }
    }

    // 4. Método para actualizar MoveX, MoveY e IsMoving
    private void UpdateAnimator(Vector2 dir)
    {
        if (animator == null) return;

        bool isMoving = dir.sqrMagnitude > 0.01f;
        animator.SetBool("IsMoving", isMoving);

        if (isMoving)
        {
            animator.SetFloat("MoveX", dir.x);
            animator.SetFloat("MoveY", dir.y);
        }
    }

    // --- Contrato ISlowable (Hielo) ---
    public void ApplySlow(float slowFactor, float duration)
    {
        if (slowCoroutine != null) StopCoroutine(slowCoroutine);
        slowCoroutine = StartCoroutine(SlowRoutine(slowFactor, duration));
    }

    private IEnumerator SlowRoutine(float slowFactor, float duration)
    {
        currentMoveSpeed = baseMoveSpeed * slowFactor;
        isSlowed = true;
        UpdateTint();
        yield return new WaitForSeconds(duration);
        currentMoveSpeed = baseMoveSpeed;
        isSlowed = false;
        UpdateTint();
    }

    // --- Contrato IBurnable (Fuego) ---
    public void ApplyBurn(float damagePerTick, int ticks, float interval)
    {
        if (burnCoroutine != null) StopCoroutine(burnCoroutine);
        burnCoroutine = StartCoroutine(BurnRoutine(damagePerTick, ticks, interval));
    }

    private IEnumerator BurnRoutine(float damagePerTick, int ticks, float interval)
    {
        isBurning = true;
        UpdateTint();
        for (int i = 0; i < ticks && health != null && !health.IsDead; i++)
        {
            yield return new WaitForSeconds(interval);
            health.TakeDamage(damagePerTick);
        }
        isBurning = false;
        UpdateTint();
    }

    /// <summary>Tiñe al enemigo sin perder el color propio de su prefab (cada nivel usa el suyo).</summary>
    public void ApplyTint(Color tint)
    {
        baseColor *= tint;
        UpdateTint();
    }

    // El color base se multiplica por el del estado activo
    private void UpdateTint()
    {
        if (spriteRenderer == null) return;

        Color tint = Color.white;
        if (isBurning) tint *= new Color(1f, 0.55f, 0.3f);
        if (isSlowed) tint *= new Color(0.45f, 0.75f, 1f);
        spriteRenderer.color = baseColor * tint;
    }

    // --- Contrato IKnockbackable (Tierra) ---
    public void ApplyKnockback(Vector2 direction, float force)
    {
        if (isBeingKnockbacked) return;

        StartCoroutine(KnockbackRoutine(direction, force));
    }

    private IEnumerator KnockbackRoutine(Vector2 direction, float force)
    {
        isBeingKnockbacked = true;

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(direction * force, ForceMode2D.Impulse);

        yield return new WaitForSeconds(knockbackDuration);

        rb.linearVelocity = Vector2.zero;
        isBeingKnockbacked = false;
    }
}