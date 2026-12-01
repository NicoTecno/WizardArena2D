using System.Collections.Generic;
using UnityEngine;

namespace Game.Spells.Effects
{
    /// <summary>El rayo salta del enemigo golpeado a otros cercanos.</summary>
    [CreateAssetMenu(fileName = "ChainEffect", menuName = "Spells/Effects/Chain Effect")]
    public class ChainEffect : EffectStrategy
    {
        [Tooltip("Cantidad de saltos en cada nivel")]
        [SerializeField] private int[] jumps = { 1, 2, 3 };
        [SerializeField] private float radius = 6f;
        [Tooltip("Parte del daño del hechizo que hace cada salto")]
        [SerializeField, Range(0f, 1f)] private float damageFraction = 0.6f;
        [SerializeField] private Color boltColor = new Color(1f, 0.95f, 0.35f, 1f);

        public override void ApplyEffect(GameObject target, GameObject source, float damage, int level)
        {
            if (!target.TryGetComponent<EnemyAI>(out _)) return;

            var visited = new HashSet<GameObject> { target };
            Vector2 from = target.transform.position;

            for (int i = 0; i < ForLevel(jumps, level); i++)
            {
                Health next = FindClosest(from, visited);
                if (next == null) break;

                visited.Add(next.gameObject);
                Vector2 to = next.transform.position;
                LightningBolt.Draw(from, to, boltColor);
                next.TakeDamage(damage * damageFraction);
                from = to;
            }
        }

        private Health FindClosest(Vector2 from, HashSet<GameObject> visited)
        {
            Health best = null;
            float bestDistance = float.MaxValue;

            foreach (Collider2D hit in Physics2D.OverlapCircleAll(from, radius))
            {
                if (visited.Contains(hit.gameObject) || !hit.TryGetComponent<EnemyAI>(out _)) continue;
                if (!hit.TryGetComponent(out Health health) || health.IsDead) continue;

                float distance = Vector2.Distance(from, hit.transform.position);
                if (distance < bestDistance)
                {
                    best = health;
                    bestDistance = distance;
                }
            }
            return best;
        }

        public override string Describe(int level)
        {
            return $"salta a {ForLevel(jumps, level)} cercano(s)";
        }
    }
}
