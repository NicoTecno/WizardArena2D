    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.InputSystem;
    using Game.Levels;

    public class Chest : MonoBehaviour
    {
        // Cada fila de la lista es un posible premio de este cofre
        [System.Serializable]
        public class LootDrop
        {
            public string name = "Premio";      // Nombre descriptivo (ej: "Monedas", "Exp")
            public GameObject prefab;           // Prefab del ítem a instanciar (con LootItem)
            [Tooltip("Total de oro o EXP que entrega este premio")]
            public int totalAmount = 10;
            [Tooltip("En cuántas piezas se reparte")]
            public int pieces = 1;
            [Range(0f, 100f)]
            public float chance = 100f;         // Probabilidad (%) de que este premio salga. 100 = siempre
        }

        [Header("Aspecto")]
        [Tooltip("Dibujo del cofre abierto. Si queda vacío, el cofre solo se oscurece")]
        [SerializeField] private Sprite openedSprite;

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

            Game.Core.GameAudio.Play("chest_open");
            Game.Core.Fx.Burst(transform.position, new Color(1f, 0.85f, 0.3f), 14, 4f, 0.16f, 0.5f);

            // Se oscurece para que se note que ya está abierto
            SpriteRenderer sprite = GetComponent<SpriteRenderer>();
            if (sprite != null)
            {
                if (openedSprite != null) sprite.sprite = openedSprite;
                else sprite.color *= new Color(0.45f, 0.45f, 0.45f, 1f);
            }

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

                LootSpawner.Spawn(drop.prefab, spawnPos, LevelContext.ScaleLoot(drop.totalAmount), drop.pieces);
            }
        }
    }