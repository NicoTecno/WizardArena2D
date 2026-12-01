using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class BossHealthBar : MonoBehaviour
    {
        public static BossHealthBar Instance { get; private set; }

        [Header("Referencias de UI")]
        [SerializeField] private GameObject barContainer;
        [SerializeField] private Slider healthSlider;

        private Health currentBossHealth;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void RegisterBoss(Health bossHealth)
        {
            currentBossHealth = bossHealth;

            if (currentBossHealth != null)
            {
                barContainer.SetActive(true);
                healthSlider.maxValue = currentBossHealth.MaxHealth;
                healthSlider.value = currentBossHealth.CurrentHealth;
            }
        }

        private void Update()
        {
            if (currentBossHealth == null)
            {
                if (barContainer != null && barContainer.activeSelf)
                {
                    barContainer.SetActive(false);
                }
                return;
            }

            healthSlider.value = currentBossHealth.CurrentHealth;
        }
    }
}