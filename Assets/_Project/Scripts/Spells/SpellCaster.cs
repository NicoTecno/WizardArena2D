using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

public class SpellCaster : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject projectilePrefab;

    [Header("Elementos Disponibles (1, 2, 3, 4)")]
    [SerializeField] private ElementData[] elements;

    private float nextFireTime;
    private ElementData currentElement;
    private Camera mainCamera;

    /// <summary>Se dispara al cambiar de hechizo o de nivel (lo escucha el HUD).</summary>
    public event Action<ElementData> ElementChanged;

    /// <summary>Se dispara al elegir un hechizo que todavía no se puede usar, con el motivo.</summary>
    public event Action<string> SelectionRejected;

    public ElementData CurrentElement => currentElement;
    public int CurrentLevel => currentElement != null ? GameState.GetSpell(currentElement.elementType).level : 0;
    public IReadOnlyList<ElementData> Elements => elements;

    private void Awake()
    {
        mainCamera = Camera.main;

        // Arranca con el último hechizo usado; si no se puede, con el primero (Fuego)
        currentElement = Array.Find(elements, e => e != null && e.elementType == GameState.SelectedSpell && IsUsable(e));
        if (currentElement == null && elements.Length > 0) currentElement = elements[0];
    }

    private void OnEnable()
    {
        GameState.Changed += OnProgressChanged;
    }

    private void OnDisable()
    {
        GameState.Changed -= OnProgressChanged;
    }

    private void Update()
    {
        HandleElementSelection();

        if (PlayerControlLock.IsLocked) return;

        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            if (Time.time >= nextFireTime && currentElement != null)
            {
                Shoot();
                nextFireTime = Time.time + currentElement.GetLevel(CurrentLevel).fireInterval;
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
        if (Keyboard.current.digit5Key.wasPressedThisFrame) SelectElement(4);
    }

    private static bool IsUsable(ElementData element)
    {
        SpellProgress progress = GameState.GetSpell(element.elementType);
        return progress.owned && progress.level > 0;
    }

    private void SelectElement(int index)
    {
        if (index < 0 || index >= elements.Length || elements[index] == null) return;

        ElementData element = elements[index];
        if (!IsUsable(element))
        {
            bool owned = GameState.GetSpell(element.elementType).owned;
            SelectionRejected?.Invoke(owned
                ? $"{element.elementName}: activalo con EXP en el Grimorio"
                : element.exclusive
                    ? "Hechizo secreto: todavía no lo encontraste"
                    : $"{element.elementName}: compralo en el Grimorio");
            return;
        }

        currentElement = element;
        GameState.SelectedSpell = element.elementType;
        ElementChanged?.Invoke(currentElement);
    }

    private void OnProgressChanged()
    {
        // Si se borró la partida, vuelve al hechizo inicial
        if (currentElement != null && !IsUsable(currentElement)) currentElement = elements[0];
        ElementChanged?.Invoke(currentElement);
    }

    private void Shoot()
    {
        if (projectilePrefab == null || firePoint == null) return;

        Vector2 mouseWorldPos = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 shootDirection = (mouseWorldPos - (Vector2)firePoint.position).normalized;

        GameObject projGO = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);

        if (projGO.TryGetComponent(out SpellProjectile projectile))
        {
            projectile.Setup(currentElement, shootDirection, CurrentLevel);
        }
    }
}
