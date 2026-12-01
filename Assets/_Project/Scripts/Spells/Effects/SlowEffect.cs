using UnityEngine;
using Game.Interfaces;

namespace Game.Spells.Effects
{
    [CreateAssetMenu(fileName = "SlowEffect", menuName = "Spells/Effects/Slow Effect")]
    public class SlowEffect : EffectStrategy
    {
        [SerializeField] private float slowFactor = 0.4f; // 40% de velocidad
        [SerializeField] private float duration = 2.5f;

        public override void ApplyEffect(GameObject target, GameObject source)
        {
            if (target.TryGetComponent<ISlowable>(out var slowable))
            {
                slowable.ApplySlow(slowFactor, duration);
            }
        }
    }
}