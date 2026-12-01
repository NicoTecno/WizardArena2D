using UnityEngine;
using Game.Interfaces;

namespace Game.Spells.Effects
{
    [CreateAssetMenu(fileName = "KnockbackEffect", menuName = "Spells/Effects/Knockback Effect")]
    public class KnockbackEffect : EffectStrategy
    {
        [SerializeField] private float force = 8f;

        public override void ApplyEffect(GameObject target, GameObject source)
        {
            if (target.TryGetComponent<IKnockbackable>(out var knockbackable))
            {
                Vector2 direction = (target.transform.position - source.transform.position).normalized;
                knockbackable.ApplyKnockback(direction, force);
            }
        }
    }
}