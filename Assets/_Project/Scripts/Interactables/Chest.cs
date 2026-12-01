    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.InputSystem;

    public class Chest : MonoBehaviour
    {
        // Cada fila de la lista es un posible premio de este cofre
        [System.Serializable]
        public class LootDrop
        {
            public string name = "Premio";      // Nombre descriptivo (ej: "Monedas", "Exp")
            public GameObject prefab;           // Prefab del ítem a instanciar
            public int minAmount = 1;           // Cantidad mínima si sale
            public int maxAmount = 1;           // Cantidad máxima si sale
            [Range(0f, 100f)]
            public float chance = 100f;         // Probabilidad (%) de que este premio salga. 100 = siempre
        }

        [Header("Configuración del Cofre")]
        [SerializeField] private GameObject interactionPrompt;
        [SerializeField] private Transform lootSpawnPoint;

        [Header("Posibles premios (de este cofre / este boss)")]
        [SerializeField] private List<LootDrop> lootTable = new List<LootDrop>();

        [Header("Rangos de Interacción")]
        [Tooltip("Distancia exacta en metros entre los bordes físicos para permitir la apertura.")]
        [SerializeField] private float interactionDistance = 0.5f;

        [Header("Referencias de Colliders")]
        [SerializeField] private Collider2D solidCollider;

        private Collider2D playerCollider;
        private bool isPlayerInTrigger = false;
        private bool isOpened = false;

        private void Start()
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.SetActive(false);
            }

            if (solidCollider == null)
            {
                Collider2D[] colliders = GetComponents<Collider2D>();
                foreach (Collider2D col in colliders)
                {
                    if (!col.isTrigger)
                    {
                        solidCollider = col;
                        break;
                    }
                }
            }
        }

        private void Update()
        {
            if (isOpened || !isPlayerInTrigger || playerCollider == null || solidCollider == null) return;
            if (PlayerControlLock.IsLocked) return;

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                ColliderDistance2D distanceInfo = solidCollider.Distance(playerCollider);

                if (distanceInfo.distance <= interactionDistance)
                {
                    OpenChest();
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (isOpened) return;

            if (collision.CompareTag("Player"))
            {
                isPlayerInTrigger = true;
                playerCollider = collision;

                if (interactionPrompt != null) interactionPrompt.SetActive(true);
            }
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                isPlayerInTrigger = false;
                playerCollider = null;

                if (interactionPrompt != null) interactionPrompt.SetActive(false);
            }
        }

        private void OpenChest()
        {
            isOpened = true;
            isPlayerInTrigger = false;

            if (interactionPrompt != null) interactionPrompt.SetActive(false);

            Debug.Log("¡Cofre Abierto!");

            SpawnLoot();
        }

        private void SpawnLoot()
        {
            Vector3 spawnPos = lootSpawnPoint != null ? lootSpawnPoint.position : transform.position + Vector3.down * 0.5f;

            foreach (LootDrop drop in lootTable)
            {
                if (drop == null || drop.prefab == null) continue;

                // ¿Sale este premio? (tirada de probabilidad)
                if (Random.Range(0f, 100f) > drop.chance) continue;

                int min = Mathf.Max(0, drop.minAmount);
                int max = Mathf.Max(min, drop.maxAmount);
                int count = Random.Range(min, max + 1);

                for (int i = 0; i < count; i++)
                {
                    Instantiate(drop.prefab, spawnPos, Quaternion.identity);
                }
            }
        }
    }