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
    /// Pantalla de muerte. Se arma sola por código: no necesita prefab ni referencias en el Inspector.
    /// Pausa el juego, oscurece la pantalla y deja volver a la aldea con el botón, Enter o E.
    /// </summary>
    public class DeathScreen : MonoBehaviour
    {
        private const float FadeTime = 0.8f;

        private static DeathScreen current;

        private CanvasGroup group;
        private float elapsed;
        private bool leaving;

        public static void Show()
        {
            if (current != null) return;

            GameObject go = new GameObject("DeathScreen");
            current = go.AddComponent<DeathScreen>();
            current.Build();

            PlayerControlLock.Lock(current);
            Time.timeScale = 0f;
        }

        private void Build()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            RectTransform background = CreateRect("Background", transform, Vector2.zero, Vector2.zero);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.01f, 0.03f, 0.88f);

            CreateText("Title", transform, "HAS CAÍDO", 110f, new Color(0.95f, 0.25f, 0.2f), new Vector2(0f, 160f));
            CreateText("Subtitle", transform, "Volvés a la aldea para recuperarte.", 40f, Color.white, new Vector2(0f, 40f));

            RectTransform buttonRect = CreateRect("ReturnButton", transform, new Vector2(0f, -120f), new Vector2(520f, 100f));
            Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
            buttonImage.color = new Color(0.2f, 0.22f, 0.35f, 1f);
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.5f, 1.5f, 1.5f, 1f);
            button.colors = colors;
            button.onClick.AddListener(ReturnToHub);

            CreateText("Label", buttonRect, "Volver a la aldea", 44f, Color.white, Vector2.zero);
            CreateText("Hint", transform, "Enter o E", 28f, new Color(1f, 1f, 1f, 0.6f), new Vector2(0f, -210f));

            if (EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static void CreateText(string name, Transform parent, string content, float size, Color color, Vector2 position)
        {
            RectTransform rect = CreateRect(name, parent, position, new Vector2(1400f, 140f));
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 255);
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(elapsed / FadeTime);

            // Pequeña espera para no saltear la pantalla con una tecla que ya venías apretando
            if (elapsed < FadeTime || Keyboard.current == null) return;

            if (Keyboard.current.enterKey.wasPressedThisFrame ||
                Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                Keyboard.current.eKey.wasPressedThisFrame)
            {
                ReturnToHub();
            }
        }

        private void ReturnToHub()
        {
            if (leaving || elapsed < FadeTime) return;
            leaving = true;

            // SceneFlow reanuda el tiempo recién cuando la pantalla ya está cubierta
            SceneFlow.LoadHub();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            PlayerControlLock.Unlock(this);
            if (current == this) current = null;
        }
    }
}
