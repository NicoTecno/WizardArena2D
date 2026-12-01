using System;
using Game.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Ventana del portal de un nivel: volver a la aldea, seguir al siguiente nivel o quedarse.</summary>
    public class PortalMenuUI : MonoBehaviour
    {
        public static PortalMenuUI Create(LevelData level, Action onHub, Action<LevelData> onNext, Action onClose)
        {
            GameObject go = new GameObject("PortalMenuUI");
            PortalMenuUI menu = go.AddComponent<PortalMenuUI>();
            menu.Build(level, onHub, onNext, onClose);
            return menu;
        }

        private void Build(LevelData level, Action onHub, Action<LevelData> onNext, Action onClose)
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            Transform panel = UIFactory.Panel("Panel", transform, Vector2.zero, new Vector2(900f, 640f),
                                              new Color(0.07f, 0.06f, 0.12f, 0.97f)).transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            UIFactory.Text("Title", panel, center, new Vector2(0f, 245f), new Vector2(860f, 70f), 56f,
                           TextAlignmentOptions.Center).text = "Portal";
            UIFactory.Text("Subtitle", panel, center, new Vector2(0f, 170f), new Vector2(860f, 80f), 30f,
                           TextAlignmentOptions.Center).text =
                $"Estás en el nivel {level.levelNumber}: {level.displayName}\n¿A dónde querés ir?";

            Button hub = UIFactory.Button("Hub", panel, new Vector2(0f, 45f), new Vector2(700f, 100f),
                                          out TextMeshProUGUI hubLabel);
            hubLabel.text = "Volver a la aldea";
            hub.onClick.AddListener(() => onHub?.Invoke());

            LevelData nextLevel = level.nextLevel;
            Button next = UIFactory.Button("Next", panel, new Vector2(0f, -80f), new Vector2(700f, 100f),
                                           out TextMeshProUGUI nextLabel);
            if (nextLevel != null)
            {
                nextLabel.text = $"Siguiente nivel\n<size=75%>{nextLevel.levelNumber}. {nextLevel.displayName}</size>";
                next.onClick.AddListener(() => onNext?.Invoke(nextLevel));
            }
            else
            {
                nextLabel.text = "Siguiente nivel\n<size=75%>Próximamente</size>";
                next.interactable = false;
            }

            Button stay = UIFactory.Button("Stay", panel, new Vector2(0f, -215f), new Vector2(420f, 70f),
                                           out TextMeshProUGUI stayLabel);
            stayLabel.text = "Quedarse (E / Esc)";
            stay.onClick.AddListener(() => onClose?.Invoke());

            if (EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
        }
    }
}
