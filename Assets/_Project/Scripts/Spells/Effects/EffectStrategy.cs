using UnityEngine;

namespace Game.Spells.Effects
{
    public abstract class EffectStrategy : ScriptableObject
    {
        public abstract void ApplyEffect(GameObject target, GameObject source);
    }
}