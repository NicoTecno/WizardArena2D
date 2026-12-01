using UnityEngine;
using UnityEngine.InputSystem;
using Game.Core;
using Game.Levels;
using Game.UI;

public class Portal : MonoBehaviour
{
    [Header("Configuración de Destino")]
    [Tooltip("Nombre exacto de la escena a la que debe viajar este portal.")]
    [SerializeField] private string targetSceneName = "SampleScene";

    [Header("UI de Interacción")]
    [Tooltip("Arrastrar aquí el objeto o Canvas hijo que tiene la imagen/texto de la 'E'")]
    [SerializeField] private GameObject interactionPrompt;

    private bool isPlayerInRange = false;
    private PortalMenuUI menu;

    private void Start()
    {
        // Se asegura de ocultar el mensaje al iniciar la escena
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (menu != null)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame) CloseMenu();
        }
        else if (isPlayerInRange && !PlayerControlLock.IsLocked && Keyboard.current.eKey.wasPressedThisFrame)
        {
            // Dentro de un nivel se pregunta el destino; en la aldea se viaja directo
            if (LevelContext.Data != null) OpenMenu(LevelContext.Data);
            else Travel(targetSceneName);
        }
    }

    private void OpenMenu(LevelData level)
    {
        ShowPrompt(false);
        GameAudio.Play("ui_open");

        // Con la ventana abierta no se ataca ni se hace dash
        PlayerControlLock.Lock(this);
        menu = PortalMenuUI.Create(level, () => Travel(SceneFlow.HubScene), next => Travel(next.sceneName), CloseMenu);
    }

    private void CloseMenu()
    {
        if (menu == null) return;

        Destroy(menu.gameObject);
        menu = null;
        PlayerControlLock.Unlock(this);
        ShowPrompt(isPlayerInRange);
    }

    private void ShowPrompt(bool visible)
    {
        if (interactionPrompt != null) interactionPrompt.SetActive(visible);
    }

    private void OnDisable()
    {
        CloseMenu();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInRange = true;
            ShowPrompt(menu == null);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInRange = false;
            CloseMenu(); // alejarse cierra la ventana
            ShowPrompt(false);
        }
    }

    private void Travel(string sceneName)
    {
        CloseMenu();
        ShowPrompt(false);

        GameAudio.Play("portal", 1f, 0f);
        SceneFlow.Load(sceneName);
    }
}