using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class NPCDialogue : MonoBehaviour
{
    [Header("UI del Diálogo")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TextMeshProUGUI dialogueText;

    [Header("Prompt de Interacción ('[E]')")]
    [Tooltip("El Canvas o GameObject con la [E] que flota sobre el NPC.")]
    [SerializeField] private GameObject interactionPrompt;
    [Tooltip("Desplazamiento local de la [E] respecto al NPC.")]
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.15f, 0f);

    [Header("Ajuste Visual Automático")]
    [Tooltip("Si el panel ocupa toda la pantalla, lo ajusta automáticamente como cuadro inferior de RPG.")]
    [SerializeField] private bool autoFormatDialogueBox = true;

    [Header("Textos del Diálogo")]
    [TextArea(2, 4)]
    [SerializeField]
    private string[] lines = new string[]
    {
        "¡Hola! Para interactuar (hablarme, entrar a la cueva, abrir un cofre o usar un portal) acercate y apretá E.",
        "Con W, A, S, D o las flechas te movés por el mapa.",
        "Con Click Izquierdo lanzás tu hechizo hacia el cursor.",
        "Con Espacio, mientras te movés, hacés un dash. Durante el dash no recibís daño.",
        "Empezás con el Fuego. Los enemigos y los cofres sueltan oro y experiencia (EXP).",
        "En el Grimorio, a la izquierda del camino, comprás hechizos con oro y los activás o mejorás con EXP.",
        "Cambiá de hechizo con las teclas 1 a 4: Fuego, Hielo, Rayo y Tierra. Se dice que hay un quinto hechizo escondido en la Forja...",
        "Con Esc abrís el menú de pausa.",
        "Cuando estés listo, andá hasta la cueva y apretá E para entrar."
    };

    private const string ContinueHint =
        "\n<size=70%><color=#9FD8FF>E / Espacio / Enter: continuar    Esc: cerrar</color></size>";

    private bool playerInRange = false;
    private bool isOpen = false;
    private int currentLine = 0;

    private void Awake()
    {
        SetupInteractionPrompt();
        SetupDialoguePanelVisuals();
    }

    private void Start()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }

    private void SetupInteractionPrompt()
    {
        // Si no está asignado manualmente, buscar el Canvas hijo de la [E]
        if (interactionPrompt == null)
        {
            Canvas childCanvas = GetComponentInChildren<Canvas>(true);
            if (childCanvas != null)
            {
                interactionPrompt = childCanvas.gameObject;
            }
        }

        // Configurar el Canvas como World Space para que flote en el juego y no en la pantalla
        if (interactionPrompt != null)
        {
            Canvas canvas = interactionPrompt.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = 5; // Asegura que se vea por encima del sprite del NPC
            }

            RectTransform rt = interactionPrompt.GetComponent<RectTransform>();
            if (rt != null)
            {
                // Compensar la escala si el NPC está escalado (ej: Y = 1.7)
                float parentScaleX = transform.localScale.x != 0 ? Mathf.Abs(transform.localScale.x) : 1f;
                float parentScaleY = transform.localScale.y != 0 ? Mathf.Abs(transform.localScale.y) : 1f;

                rt.localScale = new Vector3(0.008f / parentScaleX, 0.008f / parentScaleY, 0.01f);
                rt.localPosition = promptOffset;
                rt.sizeDelta = new Vector2(200f, 100f);
            }
        }
    }

    private void SetupDialoguePanelVisuals()
    {
        if (!autoFormatDialogueBox || dialoguePanel == null) return;

        RectTransform panelRect = dialoguePanel.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            // Si el panel abarca toda la pantalla (stretch completo por defecto en Unity)
            if (panelRect.anchorMin == Vector2.zero && panelRect.anchorMax == Vector2.one && panelRect.sizeDelta == Vector2.zero)
            {
                // Lo centramos abajo estilo RPG
                panelRect.anchorMin = new Vector2(0.5f, 0f);
                panelRect.anchorMax = new Vector2(0.5f, 0f);
                panelRect.pivot = new Vector2(0.5f, 0f);
                panelRect.anchoredPosition = new Vector2(0f, 40f); // 40px sobre la base
                panelRect.sizeDelta = new Vector2(750f, 150f);     // Tamaño estándar y cómodo
            }
        }

        // El cuadro va por encima de las barras del HUD (vida y hechizos), que ocupan el borde de abajo
        if (panelRect != null)
        {
            panelRect.anchoredPosition = new Vector2(panelRect.anchoredPosition.x, Mathf.Max(panelRect.anchoredPosition.y, 150f));
        }

        // Estilo visual del fondo oscuro elegante
        Image panelImage = dialoguePanel.GetComponent<Image>();
        if (panelImage != null && panelImage.GetComponent<Outline>() == null)
        {
            Outline border = panelImage.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.62f, 0.4f, 0.16f, 1f);
            border.effectDistance = new Vector2(3f, -3f);
        }
        if (panelImage != null)
        {
            // Solo ajustamos el color si tiene el blanco translúcido por defecto de Unity
            if (panelImage.color == new Color(1f, 1f, 1f, 0.392f) || panelImage.color == Color.white)
            {
                panelImage.color = new Color(0.08f, 0.08f, 0.12f, 0.92f);
            }
        }

        // Ajustar el texto dentro del panel con margen interno
        if (dialogueText != null)
        {
            RectTransform textRect = dialogueText.GetComponent<RectTransform>();
            if (textRect != null && textRect.sizeDelta == new Vector2(200f, 50f))
            {
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.pivot = new Vector2(0.5f, 0.5f);
                textRect.anchoredPosition = Vector2.zero;
                textRect.sizeDelta = new Vector2(-60f, -40f); // Margen interno
            }

            dialogueText.fontSize = 26f;
            dialogueText.textWrappingMode = TextWrappingModes.Normal;
            dialogueText.alignment = TextAlignmentOptions.Center;
        }
    }

    private void Update()
    {
        if (!playerInRange) return;
        if (Keyboard.current == null) return;

        bool interactPressed = Keyboard.current.eKey.wasPressedThisFrame;
        bool advancePressed = Keyboard.current.enterKey.wasPressedThisFrame ||
                              Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                              Keyboard.current.spaceKey.wasPressedThisFrame ||
                              Keyboard.current.eKey.wasPressedThisFrame;
        bool cancelPressed = Keyboard.current.escapeKey.wasPressedThisFrame;

        // Abrir diálogo con E
        if (!isOpen && interactPressed)
        {
            OpenDialogue();
            return;
        }

        // Cerrar con Escape si el jugador no quiere seguir leyendo
        if (isOpen && cancelPressed)
        {
            CloseDialogue();
            return;
        }

        // Avanzar o terminar diálogo
        if (isOpen && advancePressed)
        {
            AdvanceDialogue();
        }
    }

    private void OpenDialogue()
    {
        if (lines == null || lines.Length == 0) return;

        isOpen = true;
        currentLine = 0;

        // Mientras se habla no se puede atacar ni hacer dash
        PlayerControlLock.Lock(this);

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
            // El HUD (barra de hechizos, vida) comparte el canvas: el cuadro se mueve al final para dibujarse por encima
            dialoguePanel.transform.SetAsLastSibling();
        }

        // El contorno se pone con el panel ya activo (con el panel apagado el texto todavía no tiene material)
        if (dialogueText != null && dialogueText.outlineWidth < 0.1f)
        {
            dialogueText.outlineWidth = 0.15f;
            dialogueText.outlineColor = new Color32(0, 0, 0, 255);
        }

        ShowCurrentLine();

        // Ocultar la [E] flotante mientras se está dialogando
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }

    private void AdvanceDialogue()
    {
        Game.Core.GameAudio.Play("ui_click", 0.7f, 0.03f);
        currentLine++;
        if (lines != null && currentLine < lines.Length)
        {
            ShowCurrentLine();
        }
        else
        {
            CloseDialogue();
        }
    }

    private void ShowCurrentLine()
    {
        if (dialogueText != null)
            dialogueText.text = lines[currentLine] + ContinueHint;
    }

    private void CloseDialogue()
    {
        isOpen = false;
        currentLine = 0;
        PlayerControlLock.Unlock(this);

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        // Si el jugador sigue en rango, volvemos a mostrar la [E]
        if (playerInRange && interactionPrompt != null)
            interactionPrompt.SetActive(true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            if (!isOpen && interactionPrompt != null)
                interactionPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            CloseDialogue();
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
        }
    }

    private void OnDisable()
    {
        CloseDialogue();
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);
    }
}