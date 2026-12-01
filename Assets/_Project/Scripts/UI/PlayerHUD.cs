using Game.Core;
using Game.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Va en el prefab PlayerUI. Busca al jugador de la escena y muestra vida, hechizo, oro y EXP,
    /// así no hay que enlazar nada a mano en cada escena.
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        private const float NoticeDuration = 2f;

        [SerializeField] private Image healthBarFill;
        [SerializeField] private TMP_Text elementText;

        private static PlayerHUD instance;

        private PlayerHealth health;
        private SpellCaster caster;
        private TMP_Text resourcesText;
        private TMP_Text noticeText;
        private float noticeUntil;

        /// <summary>Muestra un aviso breve sobre el nombre del hechizo (pergaminos, pasadizos secretos...).</summary>
        public static void Notify(string message)
        {
            if (instance != null) instance.ShowNotice(message);
        }

        private void Start()
        {
            instance = this;
            // Oro y EXP arriba a la izquierda; avisos encima del nombre del hechizo
            resourcesText = UIFactory.Text("Resources", transform, new Vector2(0f, 1f), new Vector2(30f, -25f),
                                           new Vector2(600f, 60f), 38f, TextAlignmentOptions.TopLeft);
            noticeText = UIFactory.Text("Notice", transform, new Vector2(0.5f, 0f), new Vector2(0f, 150f),
                                        new Vector2(1000f, 50f), 30f, TextAlignmentOptions.Center);
            noticeText.text = string.Empty;

            // Nombre del nivel arriba a la derecha (en la aldea no hay)
            LevelData level = LevelContext.Data;
            if (level != null)
            {
                UIFactory.Text("Level", transform, new Vector2(1f, 1f), new Vector2(-30f, -25f), new Vector2(700f, 60f),
                               34f, TextAlignmentOptions.TopRight).text = $"Nivel {level.levelNumber}: {level.displayName}";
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
                caster.ElementChanged += ShowElement;
                caster.SelectionRejected += ShowNotice;
                ShowElement(caster.CurrentElement);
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
                caster.ElementChanged -= ShowElement;
                caster.SelectionRejected -= ShowNotice;
            }
            GameState.Changed -= RefreshResources;
        }

        private void Update()
        {
            if (noticeText != null && noticeText.text.Length > 0 && Time.unscaledTime >= noticeUntil)
            {
                noticeText.text = string.Empty;
            }
        }

        private void RefreshHealth()
        {
            if (healthBarFill != null)
            {
                healthBarFill.fillAmount = health.CurrentHealth / health.MaxHealth;
            }
        }

        private void RefreshResources()
        {
            resourcesText.text = $"<color=#FFD23F>Oro: {GameState.Gold}</color>     <color=#7CF7B5>EXP: {GameState.Experience}</color>";
        }

        private void ShowElement(ElementData element)
        {
            if (elementText != null && element != null)
            {
                elementText.text = $"Elemento: {element.elementName} (Nv {GameState.GetSpell(element.elementType).level})";
                elementText.color = element.elementColor;
            }
        }

        private void ShowNotice(string message)
        {
            noticeText.text = message;
            noticeUntil = Time.unscaledTime + NoticeDuration;
        }
    }
}
