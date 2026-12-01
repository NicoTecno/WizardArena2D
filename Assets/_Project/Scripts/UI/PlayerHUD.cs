using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Va en el prefab PlayerUI. Busca al jugador de la escena y muestra su vida y su hechizo,
    /// así no hay que enlazar nada a mano en cada escena.
    /// </summary>
    public class PlayerHUD : MonoBehaviour
    {
        [SerializeField] private Image healthBarFill;
        [SerializeField] private TMP_Text elementText;

        private PlayerHealth health;
        private SpellCaster caster;

        private void Start()
        {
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
                ShowElement(caster.CurrentElement);
            }
        }

        private void OnDestroy()
        {
            if (health != null) health.Changed -= RefreshHealth;
            if (caster != null) caster.ElementChanged -= ShowElement;
        }

        private void RefreshHealth()
        {
            if (healthBarFill != null)
            {
                healthBarFill.fillAmount = health.CurrentHealth / health.MaxHealth;
            }
        }

        private void ShowElement(ElementData element)
        {
            if (elementText != null && element != null)
            {
                elementText.text = "Elemento: " + element.elementName;
                elementText.color = element.elementColor;
            }
        }
    }
}
