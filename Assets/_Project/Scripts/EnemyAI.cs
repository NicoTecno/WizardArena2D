using System.Collections;
using UnityEngine;
using Game.Interfaces;

public class EnemyAI : MonoBehaviour, ISlowable, IKnockbackable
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

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>(); // 2. Obtenemos el componente Animator
        currentMoveSpeed = baseMoveSpeed;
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
        yield return new WaitForSeconds(duration);
        currentMoveSpeed = baseMoveSpeed;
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