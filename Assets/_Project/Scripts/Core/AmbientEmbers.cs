using UnityEngine;

namespace Game.Core
{
    /// <summary>Brasas que suben por el aire alrededor de la cámara (ambiente de la forja y del menú).</summary>
    public class AmbientEmbers : MonoBehaviour
    {
        [SerializeField] private float perSecond = 7f;
        [SerializeField] private Vector2 area = new Vector2(26f, 15f);
        [SerializeField] private Color color = new Color(1f, 0.55f, 0.15f, 0.9f);

        private float carry;

        private void Update()
        {
            carry += perSecond * Time.deltaTime;
            while (carry >= 1f)
            {
                carry -= 1f;
                Vector2 origin = transform.position;
                Vector2 spot = origin + new Vector2(Random.Range(-area.x, area.x) * 0.5f, Random.Range(-area.y, area.y) * 0.5f);
                Fx.Ember(spot, color, Random.Range(0.07f, 0.14f), Random.Range(3f, 5f),
                         new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.5f, 1.2f)));
            }
        }
    }
}
