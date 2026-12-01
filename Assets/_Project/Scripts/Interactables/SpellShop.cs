using Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>El Grimorio de la aldea: con E abre la tienda de hechizos.</summary>
public class SpellShop : MonoBehaviour
{
    [SerializeField] private GameObject interactionPrompt;

    private bool playerInRange;
    private SpellShopUI window;

    private void Start()
    {
        ShowPrompt(false);
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (window != null)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }
        else if (playerInRange && !PlayerControlLock.IsLocked && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Open();
        }
    }

    private void Open()
    {
        SpellCaster caster = FindFirstObjectByType<SpellCaster>();
        if (caster == null) return;

        // Con la ventana abierta no se ataca ni se hace dash
        PlayerControlLock.Lock(this);
        Game.Core.GameAudio.Play("ui_open");
        window = SpellShopUI.Create(caster.Elements, Close);
        ShowPrompt(false);
    }

    private void Close()
    {
        if (window != null) Destroy(window.gameObject);
        window = null;
        PlayerControlLock.Unlock(this);
        ShowPrompt(playerInRange);
    }

    private void ShowPrompt(bool visible)
    {
        if (interactionPrompt != null) interactionPrompt.SetActive(visible);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;
        ShowPrompt(window == null);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
        Close(); // alejarse cierra la ventana
    }

    private void OnDisable()
    {
        Close();
    }
}
