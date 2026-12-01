using Game.Core;
using Game.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Va en el prefab PlayerUI. Arma el HUD por código con los bordes de la pantalla libres para jugar:
    /// oro y EXP arriba a la izquierda, vida abajo a la izquierda, barra de hechizos abajo al centro,
    /// nombre del nivel arriba a la derecha y los avisos arriba al centro.
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        private const float NoticeDuration = 2.5f;
        private const float SlotSize = 84f;
        private const float SlotGap = 10f;

        [Header("Objetos viejos del prefab (se ocultan: el HUD nuevo los reemplaza)")]
        [SerializeField] private Image healthBarFill;
        [SerializeField] private TMP_Text elementText;

        [Header("Iconos")]
        [SerializeField] private Sprite coinIcon;
        [SerializeField] private Sprite expIcon;
        [SerializeField] private Sprite lockedIcon;

        private class Slot
        {
            public ElementData element;
            public Image frame, icon, dim;
            public TextMeshProUGUI level;
        }

        private static PlayerHUD instance;

        private PlayerHealth health;
        private SpellCaster caster;
        private RectTransform healthFill;
        private TextMeshProUGUI healthText;
        private TextMeshProUGUI goldText, expText;
        private TextMeshProUGUI noticeText;
        private readonly System.Collections.Generic.List<Slot> slots = new System.Collections.Generic.List<Slot>();
        private float noticeUntil;

        /// <summary>Muestra un aviso breve arriba al centro (pergaminos, pasadizos secretos, hechizos bloqueados...).</summary>
        public static void Notify(string message)
        {
            if (instance != null) instance.ShowNotice(message);
        }

        private void Start()
        {
            instance = this;

            // El HUD viejo del prefab queda oculto
            if (healthBarFill != null && healthBarFill.transform.parent != null) healthBarFill.transform.parent.gameObject.SetActive(false);
            if (elementText != null) elementText.gameObject.SetActive(false);

            BuildResources();
            BuildHealth();
            BuildNotice();

            LevelData level = LevelContext.Data;
            if (level != null)
            {
                TextMeshProUGUI label = UIFactory.Text("Nivel", transform, new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(700f, 50f),
                                                       28f, TextAlignmentOptions.TopRight);
                label.text = $"Nivel {level.levelNumber}: {level.displayName}";
                label.color = UIFactory.Muted;
            }

            health = FindFirstObjectByType<PlayerHealth>();
            if (health != null)
            {
                health.Changed += RefreshHealth;
                RefreshHealth();
            }

            caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null)
            {
                BuildSpellBar();
                caster.ElementChanged += RefreshSpells;
                caster.SelectionRejected += ShowNotice;
                RefreshSpells(caster.CurrentElement);
            }

            GameState.Changed += RefreshResources;
            RefreshResources();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (health != null) health.Changed -= RefreshHealth;
            if (caster != null)
            {
                caster.ElementChanged -= RefreshSpells;
                caster.SelectionRejected -= ShowNotice;
            }
            GameState.Changed -= RefreshResources;
        }

        private void Update()
        {
            if (noticeText != null && noticeText.text.Length > 0 && Time.unscaledTime >= noticeUntil) noticeText.text = string.Empty;
        }

        // ------------------------------------------------------------ armado

        private Image Box(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            Image image = UIFactory.Rect(name, parent, anchor, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void BuildResources()
        {
            Image panel = Box("Recursos", transform, new Vector2(0f, 1f), Vector2.zero, new Vector2(300f, 96f), new Color(0.04f, 0.03f, 0.08f, 0.6f));
            panel.rectTransform.pivot = new Vector2(0f, 1f);
            panel.rectTransform.anchoredPosition = new Vector2(24f, -24f);
            Outline border = panel.gameObject.AddComponent<Outline>();
            border.effectColor = UIFactory.BorderColor;
            border.effectDistance = new Vector2(2f, -2f);

            goldText = ResourceRow(panel.transform, 24f, coinIcon, UIFactory.Gold);
            expText = ResourceRow(panel.transform, -24f, expIcon, UIFactory.Exp);
        }

        private TextMeshProUGUI ResourceRow(Transform parent, float y, Sprite icon, Color color)
        {
            Image image = Box("Icono", parent, new Vector2(0f, 0.5f), new Vector2(34f, y), new Vector2(34f, 34f), Color.white);
            image.sprite = icon;
            image.preserveAspect = true;

            TextMeshProUGUI text = UIFactory.Text("Valor", parent, new Vector2(0f, 0.5f), new Vector2(190f, y), new Vector2(220f, 40f), 32f,
                                                  TextAlignmentOptions.MidlineLeft);
            text.color = color;
            return text;
        }

        private void BuildHealth()
        {
            Image frame = Box("Vida", transform, new Vector2(0f, 0f), Vector2.zero, new Vector2(420f, 40f), UIFactory.BorderColor);
            frame.rectTransform.pivot = new Vector2(0f, 0f);
            frame.rectTransform.anchoredPosition = new Vector2(24f, 24f);

            Image back = Box("Fondo", frame.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(412f, 32f), new Color(0.12f, 0.06f, 0.08f, 1f));
            Image fill = Box("Relleno", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(412f, 32f), new Color(0.3f, 0.82f, 0.35f, 1f));
            healthFill = fill.rectTransform;
            healthFill.anchorMin = Vector2.zero;
            healthFill.anchorMax = Vector2.one;
            healthFill.offsetMin = healthFill.offsetMax = Vector2.zero;
            fill.type = Image.Type.Simple;

            healthText = UIFactory.Text("Texto", frame.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(412f, 32f), 22f,
                                        TextAlignmentOptions.Center);
        }

        private void BuildNotice()
        {
            noticeText = UIFactory.Text("Aviso", transform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1300f, 60f), 36f,
                                        TextAlignmentOptions.Center);
            noticeText.color = new Color(1f, 0.95f, 0.75f);
            noticeText.text = string.Empty;
        }

        private void BuildSpellBar()
        {
            int count = caster.Elements.Count;
            float total = count * SlotSize + (count - 1) * SlotGap;

            for (int i = 0; i < count; i++)
            {
                ElementData element = caster.Elements[i];
                Slot slot = new Slot { element = element };
                float x = -total / 2f + SlotSize / 2f + i * (SlotSize + SlotGap);

                slot.frame = Box("Hechizo_" + (i + 1), transform, new Vector2(0.5f, 0f), new Vector2(x, 24f + SlotSize / 2f),
                                 new Vector2(SlotSize, SlotSize), UIFactory.BorderColor);
                Image back = Box("Fondo", slot.frame.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotSize - 8f, SlotSize - 8f),
                                 new Color(0.08f, 0.06f, 0.14f, 0.92f));
                slot.icon = Box("Icono", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotSize - 24f, SlotSize - 24f), Color.white);
                slot.icon.sprite = element.icon;
                slot.icon.preserveAspect = true;
                slot.dim = Box("Atenuado", back.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotSize - 8f, SlotSize - 8f),
                               new Color(0f, 0f, 0f, 0.65f));

                TextMeshProUGUI key = UIFactory.Text("Tecla", slot.frame.transform, new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(28f, 28f), 22f,
                                                     TextAlignmentOptions.Center);
                key.text = (i + 1).ToString();
                key.color = UIFactory.Gold;

                slot.level = UIFactory.Text("Nivel", slot.frame.transform, new Vector2(1f, 0f), new Vector2(-6f, 14f), new Vector2(60f, 26f), 20f,
                                            TextAlignmentOptions.BottomRight);
                slots.Add(slot);
            }
        }

        // ------------------------------------------------------------ refrescos

        private void RefreshHealth()
        {
            float ratio = Mathf.Clamp01(health.CurrentHealth / health.MaxHealth);
            healthFill.anchorMax = new Vector2(ratio, 1f);
            healthFill.GetComponent<Image>().color = Color.Lerp(new Color(0.9f, 0.2f, 0.15f), new Color(0.3f, 0.82f, 0.35f), ratio);
            healthText.text = $"{Mathf.CeilToInt(health.CurrentHealth)} / {Mathf.CeilToInt(health.MaxHealth)}";
        }

        private void RefreshResources()
        {
            goldText.text = GameState.Gold.ToString();
            expText.text = GameState.Experience.ToString();
        }

        private void RefreshSpells(ElementData selected)
        {
            foreach (Slot slot in slots)
            {
                SpellProgress progress = GameState.GetSpell(slot.element.elementType);
                bool usable = progress.owned && progress.level > 0;
                bool isSelected = selected != null && slot.element == selected;
                bool secret = slot.element.exclusive && !progress.owned;

                slot.icon.sprite = secret ? lockedIcon : slot.element.icon;
                slot.dim.enabled = !usable;
                slot.level.text = usable ? $"Nv {progress.level}" : string.Empty;
                slot.frame.color = isSelected ? UIFactory.Gold : UIFactory.BorderColor;
                slot.frame.rectTransform.localScale = Vector3.one * (isSelected ? 1.14f : 1f);
            }
        }

        private void ShowNotice(string message)
        {
            noticeText.text = message;
            noticeUntil = Time.unscaledTime + NoticeDuration;
        }
    }
}
