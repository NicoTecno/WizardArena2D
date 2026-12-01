using UnityEngine;

namespace Game.Spells.Effects
{
    public abstract class EffectStrategy : ScriptableObject
    {
        /// <param name="damage">Daño del hechizo en su nivel actual.</param>
        /// <param name="level">Nivel del hechizo (1 a 3).</param>
        public abstract void ApplyEffect(GameObject target, GameObject source, float damage, int level);

        /// <summary>Texto corto para el Grimorio.</summary>
        public abstract string Describe(int level);

        // Valor que corresponde al nivel dentro de una lista "un dato por nivel"
        protected static T ForLevel<T>(T[] values, int level)
        {
            // Si la lista quedó vacía en el Inspector, devuelve el valor neutro en vez de fallar
            if (values == null || values.Length == 0) return default;
            return values[Mathf.Clamp(level - 1, 0, values.Length - 1)];
        }
    }
}
