using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core
{
    /// <summary>Efectos visuales sencillos creados por código: chispas, números de daño y destello de pantalla.</summary>
    public static class Fx
    {
        private static Sprite pixel;
        private static ScreenFlash flash;

        public static Sprite Pixel
        {
            get
            {
                if (pixel == null)
                {
                    Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    texture.SetPixel(0, 0, Color.white);
                    texture.Apply();
                    pixel = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                }
                return pixel;
            }
        }

        /// <summary>Chispas que salen en todas direcciones (impactos, muertes).</summary>
        public static void Burst(Vector2 position, Color color, int count = 8, float speed = 4f, float size = 0.14f, float life = 0.35f)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("Chispa");
                go.transform.position = position;
                SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = Pixel;
                sprite.sortingOrder = 40;
                FxParticle particle = go.AddComponent<FxParticle>();
                particle.Setup(Random.insideUnitCircle.normalized * Random.Range(speed * 0.4f, speed), color, size * Random.Range(0.6f, 1.2f),
                               life * Random.Range(0.7f, 1.2f), 0f);
            }
        }

        /// <summary>Chispa que sube despacio (brasas del ambiente).</summary>
        public static void Ember(Vector2 position, Color color, float size, float life, Vector2 velocity)
        {
            GameObject go = new GameObject("Brasa");
            go.transform.position = position;
            SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = Pixel;
            sprite.sortingOrder = 35;
            go.AddComponent<FxParticle>().Setup(velocity, color, size, life, 0f);
        }

        public static void Number(Vector2 position, float amount, Color color)
        {
            GameObject go = new GameObject("Daño");
            go.transform.position = position + new Vector2(Random.Range(-0.25f, 0.25f), 0.3f);
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            text.text = Mathf.RoundToInt(amount).ToString();
            text.fontSize = amount >= 20f ? 5f : 3.6f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            text.sortingOrder = 50;
            go.AddComponent<FxNumber>();
        }

        /// <summary>Destello de color sobre toda la pantalla (golpe recibido).</summary>
        public static void Flash(Color color, float duration = 0.25f)
        {
            if (flash == null)
            {
                GameObject go = new GameObject("DestelloDePantalla");
                Object.DontDestroyOnLoad(go);
                flash = go.AddComponent<ScreenFlash>();
            }
            flash.Show(color, duration);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            pixel = null;
            flash = null;
        }
    }

    public class FxParticle : MonoBehaviour
    {
        private Vector2 velocity;
        private SpriteRenderer sprite;
        private Color color;
        private float life, age, size;

        public void Setup(Vector2 startVelocity, Color startColor, float startSize, float lifetime, float unused)
        {
            velocity = startVelocity;
            color = startColor;
            size = startSize;
            life = Mathf.Max(0.05f, lifetime);
            sprite = GetComponent<SpriteRenderer>();
            sprite.color = color;
            transform.localScale = Vector3.one * size;
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= life) { Destroy(gameObject); return; }

            float p = age / life;
            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity *= 1f - 2.5f * Time.deltaTime;
            transform.localScale = Vector3.one * size * (1f - p * 0.6f);
            sprite.color = new Color(color.r, color.g, color.b, color.a * (1f - p));
        }
    }

    public class FxNumber : MonoBehaviour
    {
        private const float Life = 0.7f;
        private TextMeshPro text;
        private float age;

        private void Awake()
        {
            text = GetComponent<TextMeshPro>();
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Life) { Destroy(gameObject); return; }

            transform.position += Vector3.up * (1.6f * (1f - age / Life) * Time.deltaTime);
            Color c = text.color;
            c.a = Mathf.Clamp01((Life - age) / (Life * 0.5f));
            text.color = c;
        }
    }

    public class ScreenFlash : MonoBehaviour
    {
        private Image image;
        private Color color;
        private float duration, age = 1f;

        private void Awake()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            GameObject child = new GameObject("Destello", typeof(RectTransform));
            child.transform.SetParent(transform, false);
            image = child.AddComponent<Image>();
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            image.color = Color.clear;
        }

        public void Show(Color flashColor, float flashDuration)
        {
            color = flashColor;
            duration = Mathf.Max(0.05f, flashDuration);
            age = 0f;
        }

        private void Update()
        {
            if (age >= duration) { image.color = Color.clear; return; }
            age += Time.unscaledDeltaTime;
            image.color = new Color(color.r, color.g, color.b, color.a * Mathf.Clamp01(1f - age / duration));
        }
    }
}
