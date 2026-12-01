using UnityEngine;
using UnityEngine.InputSystem;
using TMPro; // Necesario para TextMeshPro

public class SpellCaster : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private TMP_Text elementText; // Referencia al texto del HUD

    [Header("Elementos Disponibles (1, 2, 3, 4)")]
    [SerializeField] private ElementData[] elements;

    [Header("Cadencia de Disparo")]
    [SerializeField] private float fireRate = 0.25f;
    private float nextFireTime;

    private ElementData currentElement;
    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;

        if (elements != null && elements.Length > 0)
        {
            SelectElement(0); // Selecciona e inicializa el primer elemento en la UI
        }
    }

    private void Update()
    {
        HandleElementSelection();

        if (PlayerControlLock.IsLocked) return;

        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            if (Time.time >= nextFireTime)
            {
                Shoot();
                nextFireTime = Time.time + fireRate;
            }
        }
    }

    private void HandleElementSelection()
    {
        if (Keyboard.current == null || elements == null || elements.Length == 0) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectElement(0);
        if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectElement(1);
        if (Keyboard.current.digit3Key.wasPressedThisFrame) SelectElement(2);
        if (Keyboard.current.digit4Key.wasPressedThisFrame) SelectElement(3);
    }

    private void SelectElement(int index)
    {
        if (index >= 0 && index < elements.Length && elements[index] != null)
        {
            currentElement = elements[index];
            UpdateUI();
            Debug.Log($"Elemento cambiado a: <color=#{ColorUtility.ToHtmlStringRGB(currentElement.elementColor)}>{currentElement.elementName}</color>");
        }
    }

    private void UpdateUI()
    {
        if (elementText != null && currentElement != null)
        {
            elementText.text = "Elemento: " + currentElement.elementName;
            elementText.color = currentElement.elementColor;
        }
    }

    private void Shoot()
    {
        if (currentElement == null || projectilePrefab == null || firePoint == null) return;

        Vector2 mouseWorldPos = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 shootDirection = (mouseWorldPos - (Vector2)firePoint.position).normalized;

        GameObject projGO = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);

        if (projGO.TryGetComponent(out SpellProjectile projectile))
        {
            projectile.Setup(currentElement, shootDirection);
        }
    }
}