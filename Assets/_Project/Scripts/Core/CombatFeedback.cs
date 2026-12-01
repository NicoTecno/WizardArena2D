using Game.Interfaces;
using UnityEngine;

namespace Game.Core
{
    /// <summary>Sonido, chispas, números y sacudida cuando algo recibe daño o muere. Lo llama Health.</summary>
    public static class CombatFeedback
    {
        private static readonly Color Spark = new Color(1f, 0.78f, 0.3f, 1f);
        private static readonly Color Blood = new Color(1f, 0.25f, 0.2f, 1f);

        public static void Damaged(Health health, float amount)
        {
            Vector2 point = health.FeedbackPoint;

            if (health is PlayerHealth)
            {
                GameAudio.Play("player_hurt");
                CameraShake.Shake(0.3f, 0.25f);
                Fx.Flash(new Color(0.9f, 0.1f, 0.05f, 0.28f), 0.3f);
                Fx.Burst(point, Blood, 8, 4f);
                return;
            }

            GameAudio.Play("enemy_hurt", 0.8f);
            Fx.Burst(point, Spark, 5, 3.5f);
            if (amount >= 3f) Fx.Number(point, amount, amount >= 20f ? new Color(1f, 0.9f, 0.3f) : Color.white);
            if (amount >= 15f) CameraShake.Shake(0.07f, 0.12f);
        }

        public static void Died(Health health)
        {
            Vector2 point = health.FeedbackPoint;

            if (health is PlayerHealth)
            {
                GameAudio.Play("player_die");
                CameraShake.Shake(0.5f, 0.5f);
                return;
            }

            bool boss = health.TryGetComponent<IHandlesOwnDeath>(out _);
            GameAudio.Play(boss ? "boss_die" : "enemy_die");
            Fx.Burst(point, Spark, boss ? 30 : 14, boss ? 7f : 5f, boss ? 0.25f : 0.16f, boss ? 0.8f : 0.45f);
            if (boss)
            {
                CameraShake.Shake(0.6f, 1.2f);
                Fx.Flash(new Color(1f, 0.9f, 0.6f, 0.4f), 0.5f);
            }
        }
    }
}
