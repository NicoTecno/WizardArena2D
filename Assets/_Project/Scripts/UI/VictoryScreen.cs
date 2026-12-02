using Game.Core;
using Game.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Pantalla de victoria: aparece al derrotar al jefe del último nivel (el que no tiene "siguiente nivel").
    /// Deja seguir explorando (juntar el botín y usar el portal) o volver al menú principal.
    /// </summary>
    public class VictoryScreen : MonoBehaviour
    {
        private static VictoryScreen current;

        public static void Show()
        {
            if (current != null) return;

            GameObject go = new GameObject("PantallaDeVictoria");
            current = go.AddComponent<VictoryScreen>();
            current.Build();
            PlayerControlLock.Lock(current);
            GameState.Save();
            GameAudio.Play("level_complete", 1f, 0f);
        }

        private void Build()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            Image dim = UIFactory.Rect("Fondo", transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.color = new Color(0.05f, 0.02f, 0.02f, 0.75f);

            Transform panel = UIFactory.Framed("Panel", transform, Vector2.zero, new Vector2(1000f, 640f));
            Vector2 center = new Vector2(0.5f, 0.5f);

            TextMeshProUGUI title = UIFactory.Text("Titulo", panel, center, new Vector2(0f, 220f), new Vector2(900f, 120f), 96f, TextAlignmentOptions.Center);
            title.text = "¡VICTORIA!";
            title.color = UIFactory.Gold;
            title.fontStyle = FontStyles.Bold;

            string levelName = LevelContext.Data != null ? LevelContext.Data.displayName : "la mazmorra";
            UIFactory.Text("Mensaje", panel, center, new Vector2(0f, 110f), new Vector2(900f, 90f), 32f, TextAlignmentOptions.Center).text =
                $"Derrotaste al jefe de {levelName} y completaste la aventura.";

            UIFactory.Text("Datos", panel, center, new Vector2(0f, 10f), new Vector2(900f, 90f), 30f, TextAlignmentOptions.Center).text =
                $"<color=#FFD23F>Oro {GameState.Gold}</color>     <color=#7CF7B5>EXP {GameState.Experience}</color>     Derrotas: {GameState.Deaths}";

            Button explore = UIFactory.Button("Seguir", panel, new Vector2(0f, -110f), new Vector2(520f, 80f), out TextMeshProUGUI exploreLabel);
            exploreLabel.text = "Seguir explorando";
            explore.onClick.AddListener(Close);

            Button menu = UIFactory.Button("Menu", panel, new Vector2(0f, -210f), new Vector2(520f, 80f), out TextMeshProUGUI menuLabel);
            menuLabel.text = "Menú principal";
            menu.onClick.AddListener(() =>
            {
                Close();
                SceneFlow.LoadMenu();
            });

            if (EventSystem.current == null) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private void Close()
        {
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            PlayerControlLock.Unlock(this);
            if (current == this) current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            current = null;
        }
    }
}
