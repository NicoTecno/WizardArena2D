using UnityEngine;
using Game.Interfaces;

namespace Game.Spells.Effects
{
    [CreateAssetMenu(fileName = "SlowEffect", menuName = "Spells/Effects/Slow Effect")]
    public class SlowEffect : EffectStrategy
    {
        [Tooltip("Velocidad que le queda al enemigo en cada nivel (0.4 = 40%)")]
        [SerializeField] private float[] speedFactor = { 0.55f, 0.4f, 0.25f };
        [SerializeField] private float[] durationByLevel = { 2f, 2.5f, 3f };

        public override void ApplyEffect(GameObject target, GameObject source, float damage, int level)
        {
            if (target.TryGetComponent<ISlowable>(out var slowable))
            {
                slowable.ApplySlow(ForLevel(speedFactor, level), ForLevel(durationByLevel, level));
            }
        }

        public override string Describe(int level)
        {
            return $"ralentiza {(1f - ForLevel(speedFactor, level)) * 100f:0}% por {ForLevel(durationByLevel, level):0.#} s";
        }
    }
}
