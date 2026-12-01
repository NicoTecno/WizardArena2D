using Game.Interfaces;
using UnityEngine;

namespace Game.Bosses
{
    public enum WurmPartRole { Head, Body, Tail }

    /// <summary>
    /// Una pieza del gusano de lava (cabeza, segmento o cola). Reenvía los golpes de los hechizos al jefe,
    /// que decide qué hacer según la pieza, y daña al jugador por contacto.
    /// </summary>
    public class WurmPart : MonoBehaviour, IDamageable
    {
        private const float ContactInterval = 0.8f;

        private LavaWurmBoss boss;
        private float contactDamage;
        private float nextContact;

        public WurmPartRole Role { get; private set; }
        public SpriteRenderer Sprite { get; private set; }
        public Rigidbody2D Body { get; private set; }
        public Vector2 Position { get; set; }

        /// <summary>Hasta cuándo se muestra el destello de golpe.</summary>
        public float FlashUntil { get; set; }

        public void Init(LavaWurmBoss owner, WurmPartRole role, float damage, SpriteRenderer sprite, Rigidbody2D body)
        {
            boss = owner;
            Role = role;
            contactDamage = damage;
            Sprite = sprite;
            Body = body;
        }

        public void TakeDamage(float amount)
        {
            boss.OnPartHit(this, amount);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (contactDamage <= 0f || Time.time < nextContact) return;

            if (PlayerDamage.TryDamage(collision.collider, contactDamage))
            {
                nextContact = Time.time + ContactInterval;
            }
        }
    }
}
