using UnityEngine;

/// <summary>Anima un SpriteRenderer con una lista de cuadros (monedas, portal, proyectiles...) sin necesitar un Animator.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 8f;
    [Tooltip("Cada copia arranca en un cuadro distinto, para que un grupo de monedas no parpadee al unísono")]
    [SerializeField] private bool randomStart = true;

    private SpriteRenderer sprite;
    private float offset;

    public void Setup(Sprite[] newFrames, float fps)
    {
        frames = newFrames;
        framesPerSecond = fps;
    }

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        if (randomStart) offset = Random.value * 10f;
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        sprite.sprite = frames[(int)((Time.time + offset) * framesPerSecond) % frames.Length];
    }
}
