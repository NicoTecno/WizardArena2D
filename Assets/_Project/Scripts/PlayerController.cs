using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem; // Namespace oficial del nuevo Input System

public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private Rigidbody2D rb;

    [Header("Animación")]
    [SerializeField] private Animator anim;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 18f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.8f;
    [Tooltip("Segundos de invulnerabilidad que se suman al terminar el dash")]
    [SerializeField] private float dashInvulnerabilityExtra = 0.1f;
    [Tooltip("Capas que se atraviesan durante el dash. Las paredes no van acá.")]
    [SerializeField] private LayerMask dashPassThrough;
    [Tooltip("Tiempo extra máximo para terminar de salir de un enemigo al final del dash")]
    [SerializeField] private float maxPassThroughExtension = 0.4f;
    private PlayerHealth health;
    private Collider2D bodyCollider;
    private LayerMask normalExcludeLayers;
    private bool isDashing;
    private bool canDash = true;

    [Header("Efectos Sonoros")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip dashSFX;

    [Header("Apuntado")]
    [Tooltip("Segundos que el mago sigue mirando hacia donde apunta después de soltar el clic")]
    [SerializeField] private float aimFacingTime = 0.35f;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Camera mainCamera;

    private Vector2 moveInput;
    private Vector2 mousePosition;
    private float aimFacingUntil;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (anim == null) anim = GetComponent<Animator>();
        if (mainCamera == null) mainCamera = Camera.main;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        health = GetComponent<PlayerHealth>();
        bodyCollider = GetComponent<Collider2D>();
        normalExcludeLayers = rb.excludeLayers;
    }

    private void OnDisable()
    {
        // Si se corta el dash a la mitad, el jugador no queda atravesando enemigos
        if (isDashing) rb.excludeLayers = normalExcludeLayers;
    }

    private void Update()
    {
        if (isDashing) return;

        // 1. Lectura moderna del teclado (WASD / Flechas)
        moveInput = Vector2.zero;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveInput.y += 1;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveInput.y -= 1;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveInput.x -= 1;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1;
            moveInput = moveInput.normalized;

            // 2. Lectura moderna de la tecla Espacio para Dash
            if (Keyboard.current.spaceKey.wasPressedThisFrame && canDash && moveInput != Vector2.zero
                && !PlayerControlLock.IsLocked)
            {
                StartCoroutine(PerformDash());
            }
        }

        // 3. Lectura moderna de la posición del Mouse
        if (Mouse.current != null)
        {
            Vector2 screenMousePos = Mouse.current.position.ReadValue();
            mousePosition = mainCamera.ScreenToWorldPoint(screenMousePos);

            // Mientras lanza hechizos mira hacia el cursor (así el báculo apunta hacia donde sale el disparo)
            if (Mouse.current.leftButton.isPressed && !PlayerControlLock.IsLocked) aimFacingUntil = Time.time + aimFacingTime;
        }

        // 4. Control de Animaciones: dirección del apuntado si está atacando; si no, la del movimiento
        if (anim != null)
        {
            Vector2 aim = mousePosition - rb.position;
            Vector2 facing = Time.time < aimFacingUntil && aim.sqrMagnitude > 0.01f ? aim.normalized : moveInput;
            if (facing != Vector2.zero)
            {
                anim.SetFloat("MoveX", facing.x);
                anim.SetFloat("MoveY", facing.y);
            }
            anim.SetBool("IsMoving", moveInput != Vector2.zero);
        }
    }

    private void FixedUpdate()
    {
        if (isDashing) return;

        // Aplicar movimiento físico
        rb.linearVelocity = moveInput * moveSpeed;

        // Rotar el punto de disparo (FirePoint) hacia el cursor
        if (firePoint != null)
        {
            Vector2 lookDir = mousePosition - rb.position;
            float angle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg;
            firePoint.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private IEnumerator PerformDash()
    {
        canDash = false;
        isDashing = true;

        // Reproducir sonido de impulso / dash
        if (audioSource != null && dashSFX != null)
        {
            audioSource.PlayOneShot(dashSFX);
        }

        // Atravesar enemigos para escapar cuando te rodean
        rb.excludeLayers = normalExcludeLayers | dashPassThrough;
        rb.linearVelocity = moveInput * dashSpeed;

        // Protección durante el dash
        if (health != null) health.GrantInvulnerability(dashDuration + dashInvulnerabilityExtra);

        yield return new WaitForSeconds(dashDuration);
        isDashing = false;

        // Si el dash termina encima de un enemigo, se sigue atravesando hasta salir
        float extension = 0f;
        while (extension < maxPassThroughExtension && IsOverlappingPassThrough())
        {
            if (health != null) health.GrantInvulnerability(dashInvulnerabilityExtra);
            extension += Time.deltaTime;
            yield return null;
        }
        rb.excludeLayers = normalExcludeLayers;

        yield return new WaitForSeconds(Mathf.Max(0f, dashCooldown - extension));
        canDash = true;
    }

    private bool IsOverlappingPassThrough()
    {
        if (bodyCollider == null) return false;
        Bounds bounds = bodyCollider.bounds;
        return Physics2D.OverlapBox(bounds.center, bounds.size, 0f, dashPassThrough) != null;
    }
}