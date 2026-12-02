using UnityEngine;

/// <summary>
/// Va en el jugador: mueve el FirePoint a la punta del báculo del cuadro que se está dibujando,
/// así los proyectiles salen del orbe en las 8 direcciones (también mientras camina).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class StaffTip : MonoBehaviour
{
    [SerializeField] private StaffTipMap map;
    [SerializeField] private Transform firePoint;

    private SpriteRenderer sprite;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (map == null || firePoint == null || !map.TryGet(sprite.sprite, out Vector2 offset)) return;

        if (sprite.flipX) offset.x = -offset.x;
        firePoint.localPosition = new Vector3(offset.x, offset.y, 0f);
    }
}
