using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Levels;
using Unity.Cinemachine; // Namespace oficial de Cinemachine 3

namespace Game.Rooms
{
    // Clase auxiliar para definir en el Inspector qué enemigo nace en qué punto
    [System.Serializable]
    public class SpawnData
    {
        public Transform point;
        public GameObject enemyPrefab;
    }

    public class RoomController : MonoBehaviour
    {
        [Header("Configuración de la Sala")]
        [SerializeField] private List<SpawnData> spawnDataList = new List<SpawnData>();
        [SerializeField] private RoomTrigger roomTrigger;

        [Header("Bloqueo de Sala (Puertas/Paredes)")]
        [SerializeField] private List<GameObject> doorsToLock = new List<GameObject>();

        [Header("Cámara de Sala")]
        [SerializeField] private CinemachineCamera roomCamera;

        private List<GameObject> spawnedEnemies = new List<GameObject>();
        private bool isRoomActive = false;
        private bool isRoomCleared = false;

        /// <summary>Verdadero cuando se derrotó a todos los enemigos de la sala.</summary>
        public bool IsCleared => isRoomCleared;

        /// <summary>Se dispara una sola vez, al limpiar la sala.</summary>
        public event System.Action Cleared;

        [Header("Recompensa de Sala (Opcional)")]
        [SerializeField] private GameObject rewardPrefab;
        [SerializeField] private Transform rewardSpawnPoint;

        private void Awake()
        {
            if (roomTrigger != null)
            {
                roomTrigger.Initialize(this);
            }
        }

        public void OnPlayerEnter()
        {
            if (isRoomActive || isRoomCleared) return;

            isRoomActive = true;

            // Subimos prioridad para que la cámara enfoque la sala
            if (roomCamera != null)
            {
                roomCamera.Priority.Value = 20;
            }

            SetDoorsState(true);
            SpawnEnemies();
            StartCoroutine(CheckEnemiesRoutine());
        }

        private void SpawnEnemies()
        {
            foreach (SpawnData data in spawnDataList)
            {
                if (data.point != null && data.enemyPrefab != null)
                {
                    // Instancia el enemigo específico asignado a este punto exacto
                    GameObject enemy = Instantiate(data.enemyPrefab, data.point.position, Quaternion.identity);
                    LevelContext.ApplyToEnemy(enemy);
                    spawnedEnemies.Add(enemy);
                }
            }
        }

        private IEnumerator CheckEnemiesRoutine()
        {
            while (isRoomActive && !isRoomCleared)
            {
                spawnedEnemies.RemoveAll(enemy => enemy == null);

                if (spawnedEnemies.Count == 0)
                {
                    OnRoomCleared();
                }

                yield return new WaitForSeconds(0.5f);
            }
        }

        private void OnRoomCleared()
        {
            isRoomCleared = true;
            isRoomActive = false;
            Cleared?.Invoke();

            SetDoorsState(false);

            // Desactivamos la cámara fija de la sala
            if (roomCamera != null)
            {
                roomCamera.Priority.Value = 0;
            }

            if (roomTrigger != null)
            {
                roomTrigger.gameObject.SetActive(false);
            }

            // Si le asignaste un cofre en el Inspector, lo instancia. Si no, lo ignora de forma segura.
            if (rewardPrefab != null && rewardSpawnPoint != null)
            {
                Instantiate(rewardPrefab, rewardSpawnPoint.position, Quaternion.identity);
            }

            // Jefe del último nivel (sin "siguiente nivel"): se ganó el juego
            LevelData level = LevelContext.Data;
            if (rewardPrefab != null && level != null && level.nextLevel == null) StartCoroutine(ShowVictory());
        }

        private IEnumerator ShowVictory()
        {
            yield return new WaitForSeconds(2.5f); // primero se ve aparecer el cofre y el portal
            Game.UI.VictoryScreen.Show();
        }

        private void SetDoorsState(bool locked)
        {
            if (doorsToLock.Count > 0)
            {
                Game.Core.GameAudio.Play(locked ? "door_lock" : "door_unlock");
                if (locked) Game.Core.CameraShake.Shake(0.1f, 0.2f);
            }

            foreach (GameObject door in doorsToLock)
            {
                if (door != null)
                {
                    door.SetActive(locked);
                }
            }
        }
    }
}