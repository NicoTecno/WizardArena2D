using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Piezas de interfaz creadas por código y estilo común (colores, bordes, texto con contorno).</summary>
    public static class UIFactory
    {
        // ---- paleta común de todas las ventanas
        public static readonly Color PanelColor = new Color(0.07f, 0.06f, 0.12f, 0.96f);
        public static readonly Color BorderColor = new Color(0.62f, 0.4f, 0.16f, 1f);
        public static readonly Color ButtonColor = new Color(0.2f, 0.17f, 0.32f, 1f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.25f, 1f);
        public static readonly Color Exp = new Color(0.49f, 0.97f, 0.71f, 1f);
        public static readonly Color Muted = new Color(1f, 1f, 1f, 0.65f);

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            Image image = Rect(name, parent, new Vector2(0.5f, 0.5f), position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>Panel con borde de bronce. Devuelve el interior, que es donde van los elementos.</summary>
        public static Transform Framed(string name, Transform parent, Vector2 position, Vector2 size)
        {
            Image border = Panel(name, parent, position, size, BorderColor);
            Image inner = Panel("Interior", border.transform, Vector2.zero, size - new Vector2(8f, 8f), PanelColor);
            return inner.transform;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
                                           float fontSize, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = Rect(name, parent, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            // Contorno oscuro: se lee igual sobre cualquier fondo
            text.outlineWidth = 0.18f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            return text;
        }

        public static Button Button(string name, Transform parent, Vector2 position, Vector2 size, out TextMeshProUGUI label)
        {
            Image image = Panel(name, parent, position, size, ButtonColor);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            Outline border = image.gameObject.AddComponent<Outline>();
            border.effectColor = BorderColor;
            border.effectDistance = new Vector2(2f, -2f);

            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.5f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.9f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f);
            button.colors = colors;

            // Sin navegación por teclado: Espacio o Enter no deben volver a "apretar" el botón
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            button.onClick.AddListener(() => GameAudio.Play("ui_click", 0.8f, 0.03f));

            label = Text("Label", image.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size, 28f, TextAlignmentOptions.Center);
            return button;
        }

        /// <summary>Deslizador de 0 a 1 (volúmenes).</summary>
        public static Slider Slider(string name, Transform parent, Vector2 position, Vector2 size, float value, Action<float> onChanged)
        {
            RectTransform root = Rect(name, parent, new Vector2(0.5f, 0.5f), position, size);
            Slider slider = root.gameObject.AddComponent<Slider>();

            // Fondo y relleno ocupan la franja central; el Slider mueve solo el borde derecho del relleno y la posición del control
            RectTransform background = Panel("Fondo", root, Vector2.zero, Vector2.zero, new Color(0.15f, 0.13f, 0.2f, 1f)).rectTransform;
            Stretch(background, 0.3f, 0.7f);
            background.GetComponent<Image>().raycastTarget = true;

            RectTransform fill = Panel("Relleno", root, Vector2.zero, Vector2.zero, BorderColor).rectTransform;
            Stretch(fill, 0.3f, 0.7f);
            fill.GetComponent<Image>().raycastTarget = false;

            RectTransform handle = Panel("Control", root, Vector2.zero, new Vector2(size.y * 0.7f, 0f), Gold).rectTransform;
            handle.anchorMin = new Vector2(0f, 0f);
            handle.anchorMax = new Vector2(0f, 1f);

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            Navigation navigation = slider.navigation;
            navigation.mode = Navigation.Mode.None;
            slider.navigation = navigation;
            return slider;
        }

        private static void Stretch(RectTransform rect, float yMin, float yMax)
        {
            rect.anchorMin = new Vector2(0f, yMin);
            rect.anchorMax = new Vector2(1f, yMax);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
