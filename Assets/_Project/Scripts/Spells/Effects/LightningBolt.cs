using UnityEngine;

namespace Game.Spells.Effects
{
    /// <summary>Trazo breve entre dos puntos. Se dibuja por código, sin sprites.</summary>
    public static class LightningBolt
    {
        private const float Width = 0.14f;
        private const float Duration = 0.12f;

        private static Sprite pixel;

        public static void Draw(Vector2 from, Vector2 to, Color color)
        {
            if (pixel == null)
            {
                Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                // Pivote a la izquierda: al escalar en X crece desde el punto de origen
                pixel = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
            }

            Vector2 delta = to - from;
            GameObject bolt = new GameObject("LightningBolt");
            bolt.transform.position = from;
            bolt.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            bolt.transform.localScale = new Vector3(delta.magnitude, Width, 1f);

            SpriteRenderer renderer = bolt.AddComponent<SpriteRenderer>();
            renderer.sprite = pixel;
            renderer.color = color;
            renderer.sortingOrder = 10;

            Object.Destroy(bolt, Duration);
        }
    }
}
