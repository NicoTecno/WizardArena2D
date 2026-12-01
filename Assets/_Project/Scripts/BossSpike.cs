using System.Collections;
using UnityEngine;

/// <summary>
/// Pincho de la fase 4. No necesita prefab: lo crea el BossController con BossSpike.Spawn(...).
/// Vuela en línea recta, daña si toca al jugador, y si llega a su alcance (o a una pared) queda clavado
/// unos segundos haciendo daño por contacto, y después desaparece.
///
/// Hoja: "boss_spike" dentro de una carpeta Resources, cortada en 4 celdas en fila:
///   0 y 1 = volando | 2 = clavado | 3 = clavado apagándose
/// </summary>
public class BossSpike : MonoBehaviour
{
    private const string SheetPath = "boss_spike";
    private const string SortingLayerName = "Default";
    private const int SortingOrder = 4;
    private const float FlyFps = 14f;
    private const float FlyHitRadius = 0.25f;
    private const float StuckHitRadius = 0.3f;
    private const float StuckTickInterval = 0.5f;
    private const float FadeTime = 0.5f;

    private static Sprite[] cachedFrames;

    private SpriteRenderer sr;
    private Sprite[] frames;

    private float speed, range, stuckTime;
    private int damage;
    private LayerMask wallLayer;

    public static BossSpike Spawn(Vector3 position, float angleDegrees, float speed, float range,
                                  float stuckTime, int damage, float scale, LayerMask wallLayer)
    {
        GameObject go = new GameObject("BossSpike");
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angleDegrees);
        go.transform.localScale = Vector3.one * scale;

        BossSpike spike = go.AddComponent<BossSpike>();
        spike.speed = speed;
        spike.range = range;
        spike.stuckTime = stuckTime;
        spike.damage = damage;
        spike.wallLayer = wallLayer;
        spike.StartCoroutine(spike.Run());
        return spike;
    }

    private void Awake()
    {
        frames = LoadFrames();

        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = SortingLayerName;
        sr.sortingOrder = SortingOrder;
        if (frames.Length > 0) sr.sprite = frames[0];
    }

    private static Sprite[] LoadFrames()
    {
        if (cachedFrames != null && cachedFrames.Length > 0) return cachedFrames;

        Sprite[] all = Resources.LoadAll<Sprite>(SheetPath);
        if (all == null || all.Length == 0)
        {
            Debug.LogWarning("BossSpike: no encontré sprites en Resources/" + SheetPath +
                             ". Poné boss_spike.png dentro de una carpeta Resources y cortalo en 4 celdas.");
            return new Sprite[0];
        }

        System.Array.Sort(all, (a, b) =>
        {
            int rowA = Mathf.RoundToInt(a.rect.y / a.rect.height);
            int rowB = Mathf.RoundToInt(b.rect.y / b.rect.height);
            if (rowA != rowB) return rowB.CompareTo(rowA);
            return a.rect.x.CompareTo(b.rect.x);
        });
        cachedFrames = all;
        return all;
    }

    private IEnumerator Run()
    {
        Vector2 dir = transform.right;
        float traveled = 0f;
        float t = 0f;

        // ---- vuelo
        while (traveled < range)
        {
            float step = speed * Time.deltaTime;
            Vector2 pos = transform.position;

            RaycastHit2D wall = Physics2D.Raycast(pos, dir, step + 0.1f, wallLayer);
            if (wall.collider != null)
            {
                transform.position = wall.point - dir * 0.1f;
                break;
            }

            transform.position = pos + dir * step;
            traveled += step;

            if (HitPlayer(transform.position, FlyHitRadius))
            {
                Destroy(gameObject);
                yield break;
            }

            t += Time.deltaTime;
            if (frames.Length > 1) sr.sprite = frames[Mathf.FloorToInt(t * FlyFps) % 2];

            yield return null;
        }

        // ---- clavado
        transform.rotation = Quaternion.identity;
        if (frames.Length > 2) sr.sprite = frames[2];

        float elapsed = 0f;
        float nextTick = 0f;
        while (elapsed < stuckTime)
        {
            elapsed += Time.deltaTime;

            if (elapsed >= nextTick)
            {
                nextTick = elapsed + StuckTickInterval;
                HitPlayer(transform.position, StuckHitRadius);
            }

            // Últimos instantes: se apaga
            if (frames.Length > 3 && elapsed > stuckTime - FadeTime) sr.sprite = frames[3];

            yield return null;
        }

        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ daño

    private bool HitPlayer(Vector2 center, float radius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        foreach (Collider2D hit in hits)
        {
            if (!IsPlayer(hit)) continue;
            DealDamage(hit);
            return true;
        }
        return false;
    }

    private bool IsPlayer(Collider2D collision)
    {
        return collision.CompareTag("Player") || collision.transform.root.CompareTag("Player");
    }

    private void DealDamage(Collider2D collision)
    {
        Health health = collision.GetComponent(typeof(Health)) as Health;
        if (health == null) health = collision.GetComponentInParent(typeof(Health)) as Health;
        if (health == null) health = collision.transform.root.GetComponent(typeof(Health)) as Health;

        if (health != null)
        {
            health.TakeDamage(damage);
            return;
        }

        PlayerHealth pHealth = collision.GetComponent(typeof(PlayerHealth)) as PlayerHealth;
        if (pHealth == null) pHealth = collision.GetComponentInParent(typeof(PlayerHealth)) as PlayerHealth;
        if (pHealth == null) pHealth = collision.transform.root.GetComponent(typeof(PlayerHealth)) as PlayerHealth;

        if (pHealth != null)
        {
            pHealth.TakeDamage(damage);
        }
    }
}
