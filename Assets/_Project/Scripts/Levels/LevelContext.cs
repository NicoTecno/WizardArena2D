using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Va en un objeto de cada escena de nivel y dice qué nivel se está jugando.
    /// Las escenas sin este objeto (la aldea) no tienen nivel.
    /// </summary>
    public class LevelContext : MonoBehaviour
    {
        [SerializeField] private LevelData level;

        private static LevelContext current;

        /// <summary>Datos del nivel en curso, o null fuera de un nivel.</summary>
        public static LevelData Data => current != null ? current.level : null;

        private void Awake()
        {
            current = this;
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        /// <summary>Ajusta un enemigo recién creado según el nivel. El boss no se modifica.</summary>
        public static void ApplyToEnemy(GameObject enemy)
        {
            LevelData data = Data;
            if (data == null || !enemy.TryGetComponent(out EnemyAI ai)) return;

            if (enemy.TryGetComponent(out Health health)) health.ScaleMaxHealth(data.enemyHealthMultiplier);
            ai.ApplyTint(data.enemyTint);
        }

        /// <summary>Cantidad de oro o EXP después de aplicar el multiplicador del nivel.</summary>
        public static int ScaleLoot(int amount)
        {
            LevelData data = Data;
            return data == null ? amount : Mathf.RoundToInt(amount * data.lootMultiplier);
        }

        /// <summary>Ruta del nivel si la define; si no, la original.</summary>
        public static string SheetOrDefault(string levelPath, string defaultPath)
        {
            return string.IsNullOrEmpty(levelPath) ? defaultPath : levelPath;
        }
    }
}
