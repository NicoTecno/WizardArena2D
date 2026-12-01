using UnityEngine;

namespace Game.Levels
{
    /// <summary>
    /// Todo lo que distingue a un nivel. Para crear otro: duplicar la escena, crear un asset de este tipo,
    /// ponerlo en el objeto "Nivel" de la escena, enlazarlo como "Next Level" del anterior y sumar la escena a Build Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "SO_Level_New", menuName = "WizardArena/Nivel")]
    public class LevelData : ScriptableObject
    {
        [Header("Identidad")]
        [Min(1)] public int levelNumber = 1;
        public string displayName = "Nivel";
        [Tooltip("Nombre exacto de la escena (tiene que estar en Build Settings)")]
        public string sceneName;
        [Tooltip("Nivel al que lleva el portal. Vacío = es el último")]
        public LevelData nextLevel;

        [Header("Enemigos comunes (no afecta al boss)")]
        [Min(0.1f)] public float enemyHealthMultiplier = 1f;
        public Color enemyTint = Color.white;

        [Header("Recompensas (drops y cofre)")]
        [Min(0f)] public float lootMultiplier = 1f;

        [Header("Aspecto del boss (rutas dentro de Resources; vacío = el original)")]
        public string bossSpriteSheet;
        public string bossBatterySheet;
        public string bossSpikeSheet;
    }
}
