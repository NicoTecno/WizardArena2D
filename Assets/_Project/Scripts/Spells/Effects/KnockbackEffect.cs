using UnityEngine;
using Game.Interfaces;

namespace Game.Spells.Effects
{
    [CreateAssetMenu(fileName = "KnockbackEffect", menuName = "Spells/Effects/Knockback Effect")]
    public class KnockbackEffect : EffectStrategy
    {
        [Tooltip("Fuerza del empujón en cada nivel")]
        [SerializeField] private float[] forceByLevel = { 9f, 12f, 15f };

        public override void ApplyEffect(GameObject target, GameObject source, float damage, int level)
        {
            if (target.TryGetComponent<IKnockbackable>(out var knockbackable))
            {
                Vector2 direction = (target.transform.position - source.transform.position).normalized;
                knockbackable.ApplyKnockback(direction, ForLevel(forceByLevel, level));
            }
        }

        public override string Describe(int level)
        {
            return $"empuje {ForLevel(forceByLevel, level):0}";
        }
    }
}
