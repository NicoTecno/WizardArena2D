using System.Collections;
using UnityEngine;

/// <summary>
/// Un misil de la fase 1 / 4. Va en un GameObject vacío (prefab "MissileStrike") y arma solo sus dibujos:
///  1) círculo de aviso en el piso (se va cerrando hasta el impacto)
///  2) un misil que sale del boss hacia arriba (nariz arriba) y desaparece por arriba
///  3) el misil cae desde arriba (nariz abajo) justo para pegar cuando termina el aviso
///  4) explosión + daño al jugador si está dentro del círculo
///
/// Los sprites se cargan desde una carpeta Resources (las hojas ya cortadas en el Sprite Editor).
/// </summary>
public class MissileStrike : MonoBehaviour
{
    [Header("Hojas de sprites (dentro de Resources, sin extensión)")]
    [SerializeField] private string targetSheet = "Missiles/missile_target";
    [SerializeField] private string missileUpSheet = "Missiles/missile_up";
    [SerializeField] private string missileDownSheet = "Missiles/missile_down";
    [SerializeField] private string explosionSheet = "Missiles/missile_explosion";

    [Header("Dibujo")]
    [Tooltip("Escala de todos los dibujos (aviso, misil y explosión)")]
    [SerializeField] private float visualScale = 1f;
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int targetOrder = 3;
    [SerializeField] private int explosionOrder = 8;
    [SerializeField] private int missileOrder = 12;
    [Tooltip("Velocidad de la animación del misil (aletas y fuego)")]
    [SerializeField] private float missileFps = 14f;

    [Header("Tiempos (segundos)")]
    [Tooltip("Desde que empieza el aviso hasta que el misil sale del boss (coincide con el disparo de los lanzadores)")]
    [SerializeField] private float launchLag = 0.3f;
    [SerializeField] private float riseTime = 0.7f;
    [SerializeField] private float fallTime = 0.45f;
    [SerializeField] private float explosionDuration = 0.6f;

    [Header("Recorrido (unidades)")]
    [Tooltip("Cuánto sube el misil desde el boss (tiene que salir de la pantalla)")]
    [SerializeField] private float riseDistance = 16f;
    [Tooltip("Desde qué altura sobre el objetivo empieza a caer (tiene que estar fuera de la pantalla)")]
    [SerializeField] private float fallHeight = 16f;
    [Tooltip("Dispersión horizontal de la salida alrededor del boss")]
    [SerializeField] private float launchSpread = 0.8f;

    [Header("Daño")]
    [SerializeField] private int damage = 20;
    [Tooltip("Radio de daño = mitad del ancho del círculo de aviso x este número")]
    [SerializeField] private float damageRadiusFactor = 0.9f;

    private Sprite[] targetFrames;
    private Sprite[] upFrames;
    private Sprite[] downFrames;
    private Sprite[] explosionFrames;

    private SpriteRenderer targetRenderer;
    private SpriteRenderer missileRenderer;
    private SpriteRenderer explosionRenderer;

    private void Awake()
    {
        targetFrames = LoadFrames(targetSheet);
        upFrames = LoadFrames(missileUpSheet);
        downFrames = LoadFrames(missileDownSheet);
        explosionFrames = LoadFrames(explosionSheet);

        targetRenderer = CreateRenderer("Target", targetOrder);
        missileRenderer = CreateRenderer("Missile", missileOrder);
        explosionRenderer = CreateRenderer("Explosion", explosionOrder);
    }

    /// <summary>
    /// Arranca el misil. La posición de este objeto es el centro del objetivo.
    /// delay = segundos hasta el impacto. launcher = de dónde sale el misil que sube (el boss).
    /// launchFromBoss = false para que el misil solo caiga (ataques rápidos de la fase 4).
    /// </summary>
    public void Begin(float delay, Transform launcher, bool launchFromBoss)
    {
        StartCoroutine(Run(Mathf.Max(0.1f, delay), launcher, launchFromBoss));
    }

    private IEnumerator Run(float delay, Transform launcher, bool launchFromBoss)
    {
        Vector3 target = transform.position;

        float fall = Mathf.Min(fallTime, delay * 0.6f);
        float fallStart = delay - fall;
        float rise = riseTime;

        // ¿Alcanza el tiempo para que el misil suba y vuelva a caer? Si no, solo cae.
        bool launches = launchFromBoss && launcher != null && upFrames.Length > 0;
        if (launches)
        {
            float room = fallStart - launchLag;
            if (room < 0.25f) launches = false;
            else rise = Mathf.Min(rise, room);
        }

        // Círculo de aviso
        targetRenderer.enabled = true;
        if (targetFrames.Length > 0) targetRenderer.sprite = targetFrames[0];

        float radius = targetRenderer.bounds.extents.x * damageRadiusFactor;
        if (radius < 0.1f) radius = 1.5f;

        float spreadX = Random.Range(-launchSpread, launchSpread);
        Vector3 launchPoint = target;
        bool launched = false;

        float elapsed = 0f;
        while (elapsed < delay)
        {
            elapsed += Time.deltaTime;
            float e = Mathf.Min(elapsed, delay);

            ShowByProgress(targetRenderer, targetFrames, e / delay);

            if (launches && e >= launchLag && e < launchLag + rise)
            {
                // Misil subiendo (nariz arriba)
                if (!launched)
                {
                    launched = true;
                    launchPoint = launcher.position + new Vector3(spreadX, 0.3f, 0f);
                }

                float p = (e - launchLag) / rise;
                missileRenderer.enabled = true;
                ShowByTime(missileRenderer, upFrames, e);
                missileRenderer.transform.position = Vector3.Lerp(launchPoint, launchPoint + Vector3.up * riseDistance, p * p);
            }
            else if (e >= fallStart && downFrames.Length > 0)
            {
                // Misil cayendo (nariz abajo)
                float p = (e - fallStart) / fall;
                missileRenderer.enabled = true;
                ShowByTime(missileRenderer, downFrames, e);
                missileRenderer.transform.position = Vector3.Lerp(target + Vector3.up * fallHeight, target, p * p);
            }
            else
            {
                missileRenderer.enabled = false;
            }

            yield return null;
        }

        // Impacto
        missileRenderer.enabled = false;
        targetRenderer.enabled = false;

        ApplyDamage(target, radius);

        explosionRenderer.transform.position = target;
        explosionRenderer.enabled = true;

        float x = 0f;
        while (x < explosionDuration)
        {
            x += Time.deltaTime;
            ShowByProgress(explosionRenderer, explosionFrames, x / explosionDuration);
            yield return null;
        }

        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ dibujo

    private SpriteRenderer CreateRenderer(string childName, int order)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * visualScale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = order;
        sr.enabled = false;
        return sr;
    }

    // Carga todos los cuadros de una hoja y los ordena: fila de arriba primero, de izquierda a derecha
    private static Sprite[] LoadFrames(string path)
    {
        Sprite[] all = Resources.LoadAll<Sprite>(path);
        if (all == null || all.Length == 0)
        {
            Debug.LogWarning("MissileStrike: no encontré sprites en Resources/" + path +
                             ". Revisá que la hoja esté dentro de una carpeta Resources y cortada en el Sprite Editor.");
            return new Sprite[0];
        }

        System.Array.Sort(all, (a, b) =>
        {
            int rowA = Mathf.RoundToInt(a.rect.y / a.rect.height);
            int rowB = Mathf.RoundToInt(b.rect.y / b.rect.height);
            if (rowA != rowB) return rowB.CompareTo(rowA);
            return a.rect.x.CompareTo(b.rect.x);
        });
        return all;
    }

    // progress 0..1 reparte todos los cuadros a lo largo de ese tiempo (una sola pasada)
    private static void ShowByProgress(SpriteRenderer sr, Sprite[] frames, float progress)
    {
        if (frames.Length == 0) return;
        int i = Mathf.Clamp(Mathf.FloorToInt(progress * frames.Length), 0, frames.Length - 1);
        sr.sprite = frames[i];
    }

    // animación en bucle a missileFps
    private void ShowByTime(SpriteRenderer sr, Sprite[] frames, float time)
    {
        if (frames.Length == 0) return;
        int i = Mathf.FloorToInt(time * missileFps) % frames.Length;
        sr.sprite = frames[i];
    }

    // ------------------------------------------------------------------ daño

    private void ApplyDamage(Vector3 center, float radius)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        foreach (Collider2D hit in hits)
        {
            if (!IsPlayer(hit)) continue;
            DealDamage(hit);
            break; // una sola vez por explosión
        }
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
