using UnityEngine;

/// <summary>Mira animada que marca dónde caerá un hechizo de área. La mueve el SpellCaster.</summary>
public class AreaAim : MonoBehaviour
{
    private const float Fps = 10f;
    private const float SpriteDiameter = 2.5f;

    private SpriteRenderer sprite;
    private Sprite[] frames;

    public static AreaAim Create()
    {
        GameObject go = new GameObject("MiraDeArea");
        return go.AddComponent<AreaAim>();
    }

    private void Awake()
    {
        sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sortingOrder = 8;
        sprite.color = new Color(1f, 1f, 1f, 0.8f);
        gameObject.SetActive(false);
    }

    /// <summary>Muestra la mira en esa posición, con el tamaño del radio de daño.</summary>
    public void Show(AreaSpellVisuals visuals, Vector2 position, float radius)
    {
        if (visuals == null || visuals.aim == null || visuals.aim.Length == 0) return;

        frames = visuals.aim;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        transform.position = position;
        transform.localScale = Vector3.one * (radius * 2f / SpriteDiameter);
        sprite.sprite = frames[(int)(Time.time * Fps) % frames.Length];
    }

    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }
}
