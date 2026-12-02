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
    private AreaAim aim;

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
        if (aim != null) aim.Hide();
    }

    private void Update()
    {
        HandleElementSelection();
        UpdateAim();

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

    // Dónde caería un hechizo de área apuntado a "target": limitado por el alcance y sin atravesar paredes
    private Vector2 AreaTarget(Vector2 target)
    {
        Vector2 origin = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
        Vector2 offset = target - origin;
        float distance = Mathf.Min(offset.magnitude, currentElement.castRange);
        Vector2 direction = offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector2.right;

        RaycastHit2D wall = Physics2D.Raycast(origin, direction, distance, 1 << LayerMask.NameToLayer("Obstacle"));
        if (wall.collider != null) distance = Mathf.Max(0f, wall.distance - 0.4f);
        return origin + direction * distance;
    }

    private void UpdateAim()
    {
        bool aiming = currentElement != null && currentElement.areaSpell && currentElement.areaVisuals != null &&
                      !PlayerControlLock.IsLocked && Mouse.current != null && mainCamera != null;
        if (!aiming)
        {
            if (aim != null) aim.Hide();
            return;
        }

        if (aim == null) aim = AreaAim.Create();
        Vector2 mouse = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        aim.Show(currentElement.areaVisuals, AreaTarget(mouse), currentElement.GetLevel(CurrentLevel).areaRadius);
    }

    /// <summary>Lanza el hechizo de área elegido apuntando a un punto del mundo.</summary>
    public void CastAt(Vector2 worldPoint)
    {
        if (currentElement == null || !currentElement.areaSpell || currentElement.areaVisuals == null) return;
        GameAudio.Play("spell_magma", 0.8f);
        MagmaZone.Spawn(currentElement, CurrentLevel, AreaTarget(worldPoint));
    }

    private Vector2 BodyCenter()
    {
        return TryGetComponent(out Collider2D body) ? (Vector2)body.bounds.center : (Vector2)transform.position;
    }

    // La punta del báculo; si quedó del otro lado de una pared, el disparo sale justo antes de la pared
    private Vector2 ProjectileOrigin()
    {
        Vector2 body = BodyCenter();
        Vector2 tip = firePoint.position;
        RaycastHit2D wall = Physics2D.Linecast(body, tip, 1 << LayerMask.NameToLayer("Obstacle"));
        if (wall.collider == null) return tip;

        Vector2 back = (body - tip).sqrMagnitude > 0.0001f ? (body - tip).normalized : Vector2.zero;
        return wall.point + back * 0.3f;
    }

    private void Shoot()
    {
        if (currentElement.areaSpell)
        {
            CastAt(mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
            return;
        }

        if (projectilePrefab == null || firePoint == null) return;

        Vector2 mouseWorldPos = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 origin = ProjectileOrigin();
        Vector2 shootDirection = mouseWorldPos - origin;

        // Si el cursor queda entre el cuerpo y el báculo, se apunta desde el cuerpo para no disparar "hacia atrás"
        Vector2 fromBody = mouseWorldPos - BodyCenter();
        if (shootDirection.sqrMagnitude < 0.04f || Vector2.Dot(shootDirection, fromBody) < 0f) shootDirection = fromBody;
        shootDirection = shootDirection.sqrMagnitude > 0.0001f ? shootDirection.normalized : Vector2.right;

        GameObject projGO = Instantiate(projectilePrefab, origin, Quaternion.identity);
        // El Fuego trae su propio sonido; los demás hechizos usan el de su elemento
        if (currentElement.spellSFX == null) GameAudio.Play("spell_" + currentElement.elementType.ToString().ToLower(), 0.7f);

        if (projGO.TryGetComponent(out SpellProjectile projectile))
        {
            projectile.Setup(currentElement, shootDirection, CurrentLevel);
        }
    }
}
