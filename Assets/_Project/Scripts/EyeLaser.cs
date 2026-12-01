using System.Collections;
using UnityEngine;

/// <summary>
/// Láser grueso del ojo del boss (fase 4). No necesita prefab ni sprites: se dibuja solo por código.
/// Lo crea el BossController con EyeLaser.Spawn(...) y se destruye solo al terminar.
///
/// Fases: CARGA (el ojo brilla y una línea fina sigue al jugador) -> DISPARO (rayo grueso que gira hacia el jugador
/// a velocidad limitada, con daño por pulsos) -> FIN (se afina y desaparece).
/// </summary>
public class EyeLaser : MonoBehaviour
{
    private const string SortingLayerName = "Default";
    private const int BeamOrder = 9;
    private const int OrbOrder = 15;
    private const float ChargeTurnSpeed = 120f;   // grados/segundo: durante la carga apunta rápido
    private const float EndTime = 0.25f;
    private const float MaxLength = 40f;
    private const float DamageTickInterval = 0.5f;

    private static Sprite squareSprite;
    private static Sprite circleSprite;

    private Transform origin;
    private Vector2 originOffset;
    private Transform target;
    private LayerMask wallLayer;
    private float chargeTime, fireTime, width, turnSpeed;
    private int damage;

    private SpriteRenderer glow, core, inner, orb;
    private float angle;

    public float TotalTime { get { return chargeTime + fireTime + EndTime; } }

    public static EyeLaser Spawn(Transform origin, Vector2 originOffset, Transform target, LayerMask wallLayer,
                                 float chargeTime, float fireTime, float width, float turnSpeed, int damage)
    {
        GameObject go = new GameObject("EyeLaser");
        EyeLaser laser = go.AddComponent<EyeLaser>();
        laser.origin = origin;
        laser.originOffset = originOffset;
        laser.target = target;
        laser.wallLayer = wallLayer;
        laser.chargeTime = chargeTime;
        laser.fireTime = fireTime;
        laser.width = width;
        laser.turnSpeed = turnSpeed;
        laser.damage = damage;
        laser.StartCoroutine(laser.Run());
        return laser;
    }

    private void Awake()
    {
        EnsureSprites();
        glow = CreateRenderer("Glow", squareSprite, BeamOrder);
        core = CreateRenderer("Core", squareSprite, BeamOrder + 1);
        inner = CreateRenderer("Inner", squareSprite, BeamOrder + 2);
        orb = CreateRenderer("Orb", circleSprite, OrbOrder);

        glow.color = new Color(1f, 0.15f, 0.1f, 0f);
        core.color = new Color(1f, 0.2f, 0.12f, 0f);
        inner.color = new Color(1f, 0.95f, 0.85f, 0f);
        orb.color = new Color(1f, 0.35f, 0.2f, 0f);
    }

    private IEnumerator Run()
    {
        if (origin == null || target == null) { Destroy(gameObject); yield break; }

        angle = AngleToTarget();

        // ---------------- CARGA
        float t = 0f;
        while (t < chargeTime)
        {
            if (!Alive()) { Destroy(gameObject); yield break; }
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / chargeTime);

            Aim(ChargeTurnSpeed);

            float blink = 0.55f + 0.35f * p + 0.1f * Mathf.Sin(t * 40f);
            DrawBeam(Mathf.Lerp(0.05f, 0.2f, p), blink, false);
            DrawOrb(Mathf.Lerp(0.2f, 1.1f, p) * (1f + 0.1f * Mathf.Sin(t * 45f)), 0.5f + 0.5f * p);
            yield return null;
        }

        // ---------------- DISPARO
        t = 0f;
        float nextDamage = 0f;
        while (t < fireTime)
        {
            if (!Alive()) { Destroy(gameObject); yield break; }
            t += Time.deltaTime;

            Aim(turnSpeed);

            float grow = Mathf.Clamp01(t / 0.12f);
            float pulse = 1f + 0.06f * Mathf.Sin(t * 50f);
            float length = DrawBeam(width * grow * pulse, 1f, true);
            DrawOrb(1.3f * pulse, 1f);

            if (t >= nextDamage)
            {
                nextDamage = t + DamageTickInterval;
                ApplyDamage(length);
            }
            yield return null;
        }

        // ---------------- FIN
        t = 0f;
        while (t < EndTime)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / EndTime);
            if (Alive()) Aim(turnSpeed);
            DrawBeam(width * k, k, true);
            DrawOrb(1.3f * k, k);
            yield return null;
        }

        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ geometría

    private bool Alive()
    {
        return origin != null && target != null;
    }

    private Vector2 EyePosition()
    {
        return (Vector2)origin.position + originOffset;
    }

    private float AngleToTarget()
    {
        Vector2 to = (Vector2)target.position - EyePosition();
        return Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
    }

    private void Aim(float degreesPerSecond)
    {
        angle = Mathf.MoveTowardsAngle(angle, AngleToTarget(), degreesPerSecond * Time.deltaTime);
    }

    private Vector2 Direction()
    {
        float rad = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
    }

    // Dibuja el rayo hasta la primera pared y devuelve su largo
    private float DrawBeam(float beamWidth, float alpha, bool firing)
    {
        Vector2 from = EyePosition();
        Vector2 dir = Direction();

        float length = MaxLength;
        RaycastHit2D hit = Physics2D.Raycast(from, dir, MaxLength, wallLayer);
        if (hit.collider != null) length = hit.distance;

        SetBeam(glow, from, length, beamWidth * 2.2f, 0.35f * alpha);
        SetBeam(core, from, length, beamWidth, alpha);
        SetBeam(inner, from, length, firing ? beamWidth * 0.45f : 0f, firing ? alpha : 0f);
        return length;
    }

    private void SetBeam(SpriteRenderer sr, Vector2 from, float length, float beamWidth, float alpha)
    {
        sr.transform.position = from;
        sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        sr.transform.localScale = new Vector3(length, Mathf.Max(beamWidth, 0.0001f), 1f);
        Color c = sr.color;
        c.a = Mathf.Clamp01(alpha);
        sr.color = c;
    }

    private void DrawOrb(float size, float alpha)
    {
        orb.transform.position = EyePosition();
        orb.transform.localScale = Vector3.one * Mathf.Max(size, 0.0001f);
        Color c = orb.color;
        c.a = Mathf.Clamp01(alpha);
        orb.color = c;
    }

    // ------------------------------------------------------------------ dibujo

    private SpriteRenderer CreateRenderer(string childName, Sprite sprite, int order)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = SortingLayerName;
        sr.sortingOrder = order;
        return sr;
    }

    private static void EnsureSprites()
    {
        if (squareSprite == null)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            // Pivote a la izquierda: al escalar en X el rayo crece desde el ojo
            squareSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
        }

        if (circleSprite == null)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a); // suavizado
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }

    // ------------------------------------------------------------------ daño

    private void ApplyDamage(float length)
    {
        Vector2 from = EyePosition();
        Vector2 dir = Direction();
        Vector2 center = from + dir * (length * 0.5f);
        Vector2 size = new Vector2(length, width * 0.9f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, angle);
        foreach (Collider2D hit in hits)
        {
            if (!IsPlayer(hit)) continue;
            DealDamage(hit);
            break; // un golpe por pulso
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