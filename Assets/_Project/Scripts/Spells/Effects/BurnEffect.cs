using UnityEngine;
using Game.Interfaces;

namespace Game.Spells.Effects
{
    [CreateAssetMenu(fileName = "BurnEffect", menuName = "Spells/Effects/Burn Effect")]
    public class BurnEffect : EffectStrategy
    {
        [SerializeField] private float[] damagePerTick = { 2f, 3f, 4f };
        [SerializeField] private int ticks = 4;
        [SerializeField] private float interval = 0.5f;

        public override void ApplyEffect(GameObject target, GameObject source, float damage, int level)
        {
            if (target.TryGetComponent<IBurnable>(out var burnable))
            {
                burnable.ApplyBurn(ForLevel(damagePerTick, level), ticks, interval);
            }
        }

        public override string Describe(int level)
        {
            return $"quemadura {ForLevel(damagePerTick, level) * ticks:0} en {ticks * interval:0.#} s";
        }
    }
}
