using UnityEngine;

namespace Game.Interfaces
{
    public interface IKnockbackable
    {
        void ApplyKnockback(Vector2 direction, float force);
    }
}