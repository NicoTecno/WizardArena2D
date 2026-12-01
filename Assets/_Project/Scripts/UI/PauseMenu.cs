using Game.Core;
using Game.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Menú de pausa (Esc). Pausa el juego, deja ajustar el volumen y volver a la aldea o al menú principal.</summary>
    public class PauseMenu : MonoBehaviour
    {
        private static PauseMenu instance;

        private GameObject root;
        private Button villageButton;
        private bool open;

        public static void Ensure()
        {
            if (instance != null) return;

            GameObject go = new GameObject("MenuDePausa");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PauseMenu>(); // la ventana se arma al abrirla por primera vez: acá las fuentes de TMP todavía no están listas
        }

        private void Build()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 800;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            root = new GameObject("Pausa", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            RectTransform rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;

            Image dim = root.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f);

            Transform panel = UIFactory.Framed("Panel", root.transform, Vector2.zero, new Vector2(700f, 780f));
            Vector2 center = new Vector2(0.5f, 0.5f);
            UIFactory.Text("Titulo", panel, center, new Vector2(0f, 320f), new Vector2(600f, 80f), 64f, TextAlignmentOptions.Center).text = "Pausa";

            UIFactory.Text("MusicaTexto", panel, center, new Vector2(0f, 235f), new Vector2(560f, 40f), 28f, TextAlignmentOptions.Center).text = "Música";
            UIFactory.Slider("Musica", panel, new Vector2(0f, 195f), new Vector2(520f, 40f), GameAudio.MusicVolume, v => GameAudio.MusicVolume = v);
            UIFactory.Text("EfectosTexto", panel, center, new Vector2(0f, 135f), new Vector2(560f, 40f), 28f, TextAlignmentOptions.Center).text = "Efectos";
            UIFactory.Slider("Efectos", panel, new Vector2(0f, 95f), new Vector2(520f, 40f), GameAudio.SfxVolume, v =>
            {
                GameAudio.SfxVolume = v;
                GameAudio.Play("ui_click");
            });

            Vector2 size = new Vector2(480f, 76f);
            MakeButton(panel, "Continuar", new Vector2(0f, 10f), size, Close);
            villageButton = MakeButton(panel, "Volver a la aldea", new Vector2(0f, -85f), size, () => Leave(SceneFlow.HubScene));
            MakeButton(panel, "Menú principal", new Vector2(0f, -180f), size, () => Leave(SceneFlow.MenuScene));
            MakeButton(panel, "Salir del juego", new Vector2(0f, -275f), size, Quit);

            UIFactory.Text("Ayuda", panel, center, new Vector2(0f, -340f), new Vector2(560f, 36f), 22f, TextAlignmentOptions.Center).text = "Esc: continuar";
            root.SetActive(false);
        }

        private static Button MakeButton(Transform parent, string text, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            Button button = UIFactory.Button(text, parent, position, size, out TextMeshProUGUI label);
            label.text = text;
            button.onClick.AddListener(action);
            return button;
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

            if (open) { Close(); return; }

            if (SceneManager.GetActiveScene().name == SceneFlow.MenuScene || SceneFlow.IsLoading || PlayerControlLock.IsLocked) return;
            Open();
        }

        private void Open()
        {
            if (root == null) Build();
            open = true;
            // "Volver a la aldea" solo tiene sentido dentro de un nivel
            villageButton.gameObject.SetActive(LevelContext.Data != null);

            if (EventSystem.current == null) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            PlayerControlLock.Lock(this);
            Time.timeScale = 0f;
            root.SetActive(true);
            GameAudio.Play("ui_open");
        }

        private void Close()
        {
            if (!open) return;
            open = false;
            root.SetActive(false);
            Time.timeScale = 1f;
            PlayerControlLock.Unlock(this);
        }

        private void Leave(string scene)
        {
            Close();
            SceneFlow.Load(scene);
        }

        private void Quit()
        {
            GameState.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }
    }
}
