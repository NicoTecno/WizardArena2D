using UnityEngine;
using UnityEngine.InputSystem;
using Game.Core;

public class Portal : MonoBehaviour
{
    [Header("Configuración de Destino")]
    [Tooltip("Nombre exacto de la escena a la que debe viajar este portal.")]
    [SerializeField] private string targetSceneName = "SampleScene";

    [Header("UI de Interacción")]
    [Tooltip("Arrastrar aquí el objeto o Canvas hijo que tiene la imagen/texto de la 'E'")]
    [SerializeField] private GameObject interactionPrompt;

    private bool isPlayerInRange = false;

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
        if (isPlayerInRange && !PlayerControlLock.IsLocked)
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                Teleport();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInRange = true;

            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            isPlayerInRange = false;

            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }
        }
    }

    private void Teleport()
    {
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }

        Debug.Log($"Viajando a la escena: {targetSceneName}");
        SceneFlow.Load(targetSceneName);
    }
}