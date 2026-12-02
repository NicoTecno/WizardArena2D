using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Menú de inicio: continuar, partida nueva, cargar o borrar partidas guardadas (3 ranuras) y opciones de volumen.
    /// Se arma sola por código; la escena solo necesita una cámara y este componente.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        private enum Screen { Main, NewGame, LoadGame, Options }

        private readonly GameObject[] screens = new GameObject[4];
        private Button continueButton;
        private TextMeshProUGUI continueLabel;
        private Screen current;
        private int pendingOverwrite;   // 0 = nada pendiente; +ranura = sobrescribir; -ranura = borrar

        private readonly TextMeshProUGUI[] slotTexts = new TextMeshProUGUI[GameState.SlotCount];
        private readonly Button[] slotPrimary = new Button[GameState.SlotCount];
        private readonly TextMeshProUGUI[] slotPrimaryLabels = new TextMeshProUGUI[GameState.SlotCount];
        private readonly Button[] slotDelete = new Button[GameState.SlotCount];
        private readonly TextMeshProUGUI[] slotDeleteLabels = new TextMeshProUGUI[GameState.SlotCount];
        private TextMeshProUGUI slotsTitle;
        private GameObject titleObject, subtitleObject;

        private void Start()
        {
            Time.timeScale = 1f;
            Build();
            Show(Screen.Main);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && current != Screen.Main) Show(Screen.Main);
        }

        // ------------------------------------------------------------ armado

        private void Build()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            if (EventSystem.current == null) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            Vector2 center = new Vector2(0.5f, 0.5f);

            // Título (siempre visible)
            TextMeshProUGUI title = UIFactory.Text("Titulo", transform, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1400f, 160f),
                                                   140f, TextAlignmentOptions.Center);
            title.text = "WIZARD ARENA";
            title.color = new Color(1f, 0.72f, 0.25f);
            title.fontStyle = FontStyles.Bold;
            title.outlineWidth = 0.3f;
            title.outlineColor = new Color32(80, 20, 0, 255);
            titleObject = title.gameObject;

            TextMeshProUGUI subtitle = UIFactory.Text("Subtitulo", transform, new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(1200f, 50f),
                                                      34f, TextAlignmentOptions.Center);
            subtitle.text = "Hechizos, mazmorras y un gusano de lava";
            subtitle.color = UIFactory.Muted;
            subtitleObject = subtitle.gameObject;

            BuildMain();
            BuildSlots(NewScreenRoot(Screen.NewGame), true);
            BuildSlots(NewScreenRoot(Screen.LoadGame), false);
            BuildOptions();
        }

        private Transform NewScreenRoot(Screen screen)
        {
            GameObject go = new GameObject(screen.ToString(), typeof(RectTransform));
            go.transform.SetParent(transform, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            screens[(int)screen] = go;
            return go.transform;
        }

        private static Button MakeButton(Transform parent, string text, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action,
                                         out TextMeshProUGUI label)
        {
            Button button = UIFactory.Button(text, parent, position, size, out label);
            label.text = text;
            button.onClick.AddListener(action);
            return button;
        }

        private void BuildMain()
        {
            Transform main = NewScreenRoot(Screen.Main);
            Vector2 size = new Vector2(620f, 84f);

            continueButton = MakeButton(main, "Continuar", new Vector2(0f, 90f), size, Continue, out continueLabel);
            MakeButton(main, "Partida nueva", new Vector2(0f, -10f), size, () => Show(Screen.NewGame), out _);
            MakeButton(main, "Cargar partida", new Vector2(0f, -110f), size, () => Show(Screen.LoadGame), out _);
            MakeButton(main, "Opciones", new Vector2(0f, -210f), size, () => Show(Screen.Options), out _);
            MakeButton(main, "Salir", new Vector2(0f, -310f), size, Quit, out _);
        }

        private void BuildSlots(Transform root, bool newGame)
        {
            Transform panel = UIFactory.Framed("Panel", root, new Vector2(0f, -60f), new Vector2(1300f, 700f));
            Vector2 center = new Vector2(0.5f, 0.5f);
            TextMeshProUGUI heading = UIFactory.Text("Titulo", panel, center, new Vector2(0f, 290f), new Vector2(1100f, 60f), 44f, TextAlignmentOptions.Center);
            heading.text = newGame ? "Partida nueva: elegí una ranura" : "Cargar partida";
            if (newGame) slotsTitle = heading;

            for (int i = 0; i < GameState.SlotCount; i++)
            {
                int slot = i + 1;
                float y = 160f - i * 150f;
                Transform row = UIFactory.Panel("Ranura" + slot, panel, new Vector2(0f, y), new Vector2(1200f, 130f), new Color(1f, 1f, 1f, 0.06f)).transform;

                TextMeshProUGUI info = UIFactory.Text("Info", row, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(720f, 120f), 26f, TextAlignmentOptions.Left);
                info.textWrappingMode = TextWrappingModes.Normal;

                Button primary = MakeButton(row, "Principal", new Vector2(310f, 0f), new Vector2(240f, 70f),
                                            () => OnSlotPrimary(slot, newGame), out TextMeshProUGUI primaryLabel);
                Button delete = null;
                TextMeshProUGUI deleteLabel = null;
                if (!newGame)
                {
                    delete = MakeButton(row, "Borrar", new Vector2(490f, 0f), new Vector2(150f, 70f), () => OnSlotDelete(slot), out deleteLabel);
                }

                // Los controles de las dos pantallas se guardan juntos: se refrescan al mostrarlas
                if (newGame) { slotTexts[i] = info; slotPrimary[i] = primary; slotPrimaryLabels[i] = primaryLabel; }
                else loadWidgets.Add(new LoadRow { slot = slot, info = info, primary = primary, primaryLabel = primaryLabel, delete = delete, deleteLabel = deleteLabel });
            }

            MakeButton(panel, "Volver", new Vector2(0f, -310f), new Vector2(300f, 64f), () => Show(Screen.Main), out _);
        }

        private struct LoadRow
        {
            public int slot;
            public TextMeshProUGUI info, primaryLabel, deleteLabel;
            public Button primary, delete;
        }

        private readonly System.Collections.Generic.List<LoadRow> loadWidgets = new System.Collections.Generic.List<LoadRow>();

        private void BuildOptions()
        {
            Transform root = NewScreenRoot(Screen.Options);
            Transform panel = UIFactory.Framed("Panel", root, new Vector2(0f, -60f), new Vector2(900f, 560f));
            Vector2 center = new Vector2(0.5f, 0.5f);
            UIFactory.Text("Titulo", panel, center, new Vector2(0f, 210f), new Vector2(800f, 60f), 48f, TextAlignmentOptions.Center).text = "Opciones";

            UIFactory.Text("MusicaTexto", panel, center, new Vector2(0f, 120f), new Vector2(700f, 40f), 30f, TextAlignmentOptions.Center).text = "Música";
            UIFactory.Slider("Musica", panel, new Vector2(0f, 70f), new Vector2(600f, 44f), GameAudio.MusicVolume, v => GameAudio.MusicVolume = v);
            UIFactory.Text("EfectosTexto", panel, center, new Vector2(0f, -10f), new Vector2(700f, 40f), 30f, TextAlignmentOptions.Center).text = "Efectos de sonido";
            UIFactory.Slider("Efectos", panel, new Vector2(0f, -60f), new Vector2(600f, 44f), GameAudio.SfxVolume, v =>
            {
                GameAudio.SfxVolume = v;
                GameAudio.Play("ui_click");
            });

            MakeButton(panel, "Volver", new Vector2(0f, -200f), new Vector2(300f, 64f), () => Show(Screen.Main), out _);
        }

        // ------------------------------------------------------------ pantallas

        private void Show(Screen screen)
        {
            current = screen;
            pendingOverwrite = 0;
            for (int i = 0; i < screens.Length; i++) screens[i].SetActive(i == (int)screen);
            // El título solo se ve en la pantalla principal: las demás ventanas necesitan el espacio
            titleObject.SetActive(screen == Screen.Main);
            subtitleObject.SetActive(screen == Screen.Main);
            Refresh();
        }

        private static string Describe(int slot, GameState.SlotSummary s)
        {
            if (!s.exists) return $"<b>Ranura {slot}</b>\n<color=#AAAAAA>Vacía</color>";

            string levels = s.highestLevelCompleted >= 2 ? "<color=#FFD23F>Juego completado</color>"
                          : s.highestLevelCompleted > 0 ? $"Nivel {s.highestLevelCompleted} completado" : "Sin niveles completados";
            return $"<b>Ranura {slot}</b>   <color=#AAAAAA>{s.lastWrite:dd/MM/yyyy HH:mm}</color>\n" +
                   $"<color=#FFD23F>Oro {s.gold}</color>   <color=#7CF7B5>EXP {s.experience}</color>   Hechizos: {s.spellsOwned}\n" +
                   $"{levels}   ·   Derrotas: {s.deaths}";
        }

        private void Refresh()
        {
            // Continuar: la última ranura usada, si existe
            GameState.SlotSummary last = GameState.Peek(GameState.Slot);
            bool any = GameState.AnySave();
            continueButton.interactable = any;
            continueLabel.text = last.exists
                ? $"Continuar\n<size=55%><color=#CCCCCC>Ranura {GameState.Slot} · Oro {last.gold} · Nivel {last.highestLevelCompleted}</color></size>"
                : "Continuar";
            if (any && !last.exists) continueLabel.text = "Continuar\n<size=55%><color=#CCCCCC>Elegí una ranura en Cargar partida</color></size>";

            for (int i = 0; i < GameState.SlotCount; i++)
            {
                int slot = i + 1;
                GameState.SlotSummary s = GameState.Peek(slot);
                slotTexts[i].text = Describe(slot, s);
                slotPrimaryLabels[i].text = pendingOverwrite == slot ? "¿Borrar y empezar?" : s.exists ? "Sobrescribir" : "Empezar";
                slotPrimaryLabels[i].fontSize = pendingOverwrite == slot ? 22f : 28f;
            }

            foreach (LoadRow row in loadWidgets)
            {
                GameState.SlotSummary s = GameState.Peek(row.slot);
                row.info.text = Describe(row.slot, s);
                row.primaryLabel.text = "Cargar";
                row.primary.interactable = s.exists;
                row.deleteLabel.text = pendingOverwrite == -row.slot ? "¿Seguro?" : "Borrar";
                row.delete.interactable = s.exists;
            }
        }

        // ------------------------------------------------------------ acciones

        private void Continue()
        {
            if (!GameState.Peek(GameState.Slot).exists)
            {
                Show(Screen.LoadGame);
                return;
            }
            GameState.SelectSlot(GameState.Slot);
            SceneFlow.LoadHub();
        }

        private void OnSlotPrimary(int slot, bool newGame)
        {
            if (!newGame) return;

            // Pisar una ranura con datos pide confirmar con un segundo clic
            if (GameState.Peek(slot).exists && pendingOverwrite != slot)
            {
                pendingOverwrite = slot;
                Refresh();
                return;
            }

            GameState.NewGame(slot);
            SceneFlow.LoadHub();
        }

        private void OnSlotDelete(int slot)
        {
            if (pendingOverwrite != -slot)
            {
                pendingOverwrite = -slot;
                Refresh();
                return;
            }

            GameState.DeleteSlot(slot);
            pendingOverwrite = 0;
            Refresh();
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
