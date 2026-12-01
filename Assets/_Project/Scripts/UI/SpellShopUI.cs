using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>Ventana del Grimorio: comprar hechizos con oro y activarlos o mejorarlos con EXP.</summary>
    public class SpellShopUI : MonoBehaviour
    {
        private const float RowHeight = 135f;

        private class Row
        {
            public ElementData element;
            public TextMeshProUGUI title;
            public TextMeshProUGUI info;
            public Button button;
            public TextMeshProUGUI buttonLabel;
        }

        private readonly List<Row> rows = new List<Row>();
        private TextMeshProUGUI resources;

        public static SpellShopUI Create(IReadOnlyList<ElementData> elements, Action onClose)
        {
            GameObject go = new GameObject("SpellShopUI");
            SpellShopUI shop = go.AddComponent<SpellShopUI>();
            shop.Build(elements, onClose);
            return shop;
        }

        private void Build(IReadOnlyList<ElementData> elements, Action onClose)
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            Transform panel = UIFactory.Framed("Panel", transform, Vector2.zero, new Vector2(1400f, 1000f));
            Vector2 center = new Vector2(0.5f, 0.5f);

            UIFactory.Text("Title", panel, center, new Vector2(0f, 440f), new Vector2(1300f, 70f), 56f,
                           TextAlignmentOptions.Center).text = "Grimorio";
            resources = UIFactory.Text("Resources", panel, center, new Vector2(0f, 380f), new Vector2(1300f, 50f), 34f,
                                       TextAlignmentOptions.Center);

            for (int i = 0; i < elements.Count; i++)
            {
                rows.Add(BuildRow(panel, elements[i], i, 290f - i * (RowHeight + 8f)));
            }

            Button close = UIFactory.Button("Close", panel, new Vector2(0f, -440f), new Vector2(360f, 64f),
                                            out TextMeshProUGUI closeLabel);
            closeLabel.text = "Cerrar (E / Esc)";
            close.onClick.AddListener(() => onClose?.Invoke());

            if (EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }

            GameState.Changed += Refresh;
            Refresh();
        }

        private Row BuildRow(Transform panel, ElementData element, int index, float y)
        {
            Transform box = UIFactory.Panel("Row_" + element.elementType, panel, new Vector2(0f, y),
                                            new Vector2(1320f, RowHeight), new Color(1f, 1f, 1f, 0.06f)).transform;
            Vector2 left = new Vector2(0f, 0.5f);

            Row row = new Row { element = element };
            row.title = UIFactory.Text("Title", box, left, new Vector2(24f, 38f), new Vector2(920f, 44f), 36f,
                                       TextAlignmentOptions.Left);
            row.title.color = element.elementColor;
            row.info = UIFactory.Text("Info", box, left, new Vector2(24f, -20f), new Vector2(940f, 84f), 22f,
                                      TextAlignmentOptions.Left);
            row.button = UIFactory.Button("Action", box, new Vector2(475f, 0f), new Vector2(330f, 80f), out row.buttonLabel);
            row.button.onClick.AddListener(() => Buy(row));
            row.title.name = $"Title_{index + 1}";
            return row;
        }

        private void Buy(Row row)
        {
            ElementData element = row.element;
            SpellProgress progress = GameState.GetSpell(element.elementType);

            bool done = false;
            if (!progress.owned) done = GameState.TryBuySpell(element.elementType, element.goldCost);
            else if (progress.level < GameState.MaxSpellLevel)
                done = GameState.TryUpgradeSpell(element.elementType, element.GetLevel(progress.level + 1).experienceCost);

            if (done) GameAudio.Play("buy", 1f, 0f);
        }

        private void Refresh()
        {
            resources.text = $"<color=#FFD23F>Oro: {GameState.Gold}</color>     <color=#7CF7B5>EXP: {GameState.Experience}</color>";

            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                ElementData element = row.element;
                SpellProgress progress = GameState.GetSpell(element.elementType);

                // Hechizo secreto que todavía no se encontró: solo se muestra la pista
                if (element.exclusive && !progress.owned)
                {
                    row.title.text = $"{i + 1}. ???  <size=70%><color=#FFFFFF>(hechizo secreto)</color></size>";
                    row.info.text = element.unlockHint;
                    row.buttonLabel.text = "Secreto";
                    row.button.interactable = false;
                    continue;
                }

                string state = !progress.owned ? "sin comprar" : progress.level == 0 ? "sin activar" : "nivel " + progress.level;
                row.title.text = $"{i + 1}. {element.elementName}  <size=70%><color=#FFFFFF>({state})</color></size>";

                string info = element.description + "\n" + element.Describe(Mathf.Max(progress.level, 1));
                if (progress.level > 0 && progress.level < GameState.MaxSpellLevel)
                {
                    info += $"\n<color=#7CF7B5>Nv {progress.level + 1}: {element.Describe(progress.level + 1)}</color>";
                }
                row.info.text = info;

                if (!progress.owned)
                {
                    row.buttonLabel.text = $"Comprar\n<color=#FFD23F>{element.goldCost} oro</color>";
                    row.button.interactable = GameState.Gold >= element.goldCost;
                }
                else if (progress.level < GameState.MaxSpellLevel)
                {
                    int cost = element.GetLevel(progress.level + 1).experienceCost;
                    string action = progress.level == 0 ? "Activar" : "Subir a nivel " + (progress.level + 1);
                    row.buttonLabel.text = $"{action}\n<color=#7CF7B5>{cost} EXP</color>";
                    row.button.interactable = GameState.Experience >= cost;
                }
                else
                {
                    row.buttonLabel.text = "Nivel máximo";
                    row.button.interactable = false;
                }
            }
        }

        private void OnDestroy()
        {
            GameState.Changed -= Refresh;
        }
    }
}
