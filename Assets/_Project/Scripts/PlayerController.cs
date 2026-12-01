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
    private PlayerHealth health;
    private bool isDashing;
    private bool canDash = true;

    [Header("Efectos Sonoros")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip dashSFX;

    [Header("Apuntado")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private Camera mainCamera;

    private Vector2 moveInput;
    private Vector2 mousePosition;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (anim == null) anim = GetComponent<Animator>();
        if (mainCamera == null) mainCamera = Camera.main;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        health = GetComponent<PlayerHealth>();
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

        // 3. Control de Animaciones
        if (anim != null)
        {
            if (moveInput != Vector2.zero)
            {
                anim.SetFloat("MoveX", moveInput.x);
                anim.SetFloat("MoveY", moveInput.y);
                anim.SetBool("IsMoving", true);
            }
            else
            {
                anim.SetBool("IsMoving", false);
            }
        }

        // 4. Lectura moderna de la posición del Mouse
        if (Mouse.current != null)
        {
            Vector2 screenMousePos = Mouse.current.position.ReadValue();
            mousePosition = mainCamera.ScreenToWorldPoint(screenMousePos);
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

        rb.linearVelocity = moveInput * dashSpeed;

        // Protección durante el dash
        if (health != null) health.GrantInvulnerability(dashDuration + dashInvulnerabilityExtra);

        yield return new WaitForSeconds(dashDuration);
        isDashing = false;

        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }
}