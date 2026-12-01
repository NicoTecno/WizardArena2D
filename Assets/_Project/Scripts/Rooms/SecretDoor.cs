using System.Collections;
using Game.Interfaces;
using Game.UI;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// Pared agrietada que esconde la entrada a una sala secreta. Se abre a hechizos: después de unos golpes se derrumba.
    /// Va en un objeto con collider sólido (en la capa Obstacle, así los proyectiles chocan con ella).
    /// </summary>
    public class SecretDoor : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private int hitsToOpen = 4;
        [SerializeField] private string openMessage = "¡Un pasadizo secreto!";

        private SpriteRenderer[] renderers;
        private Collider2D solid;
        private int hits;
        private bool opened;
        private Vector3 basePosition;

        private void Awake()
        {
            renderers = GetComponentsInChildren<SpriteRenderer>();
            solid = GetComponent<Collider2D>();
            basePosition = transform.position;
        }

        public void TakeDamage(float amount)
        {
            if (opened || amount <= 0f) return;

            hits++;
            if (hits >= hitsToOpen) StartCoroutine(Open());
            else StartCoroutine(Shake());
        }

        private IEnumerator Shake()
        {
            for (float t = 0f; t < 0.15f; t += Time.deltaTime)
            {
                transform.position = basePosition + (Vector3)(Random.insideUnitCircle * 0.06f);
                yield return null;
            }
            transform.position = basePosition;
        }

        private IEnumerator Open()
        {
            opened = true;
            if (solid != null) solid.enabled = false;
            PlayerHUD.Notify(openMessage);

            const float duration = 0.6f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float p = t / duration;
                transform.position = basePosition + (Vector3)(Random.insideUnitCircle * 0.08f * (1f - p));
                foreach (SpriteRenderer renderer in renderers)
                {
                    Color c = renderer.color;
                    c.a = 1f - p;
                    renderer.color = c;
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
