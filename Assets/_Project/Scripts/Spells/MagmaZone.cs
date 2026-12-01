using System.Collections;
using System.Collections.Generic;
using Game.Interfaces;
using Game.Spells.Effects;
using UnityEngine;

/// <summary>
/// Hechizo de área: aviso en el suelo, erupción que daña a todo lo que esté dentro y un charco de lava que sigue
/// quemando a los enemigos que se queden adentro. El tamaño y la duración dependen del nivel del hechizo.
/// </summary>
public class MagmaZone : MonoBehaviour
{
    private const float TelegraphTime = 0.55f;
    private const float TickInterval = 0.5f;
    private const float TickDamageFraction = 0.2f;   // del daño del hechizo, por tic
    private const float EruptionFps = 24f;
    private const float PoolFps = 12f;
    private const float EruptionDamageFrame = 3f;    // segundos hasta el daño = este cuadro / EruptionFps

    // Tamaños de los dibujos (en unidades, con 32 píxeles por unidad): círculo de aviso y mancha del charco
    private const float TelegraphDiameter = 2.2f;
    private const float EruptionDiameter = 2.6f;
    private const float PoolDiameter = 2.5f;

    private ElementData data;
    private int level;
    private float radius;
    private SpriteRenderer zoneRenderer;

    public static MagmaZone Spawn(ElementData data, int level, Vector2 position)
    {
        GameObject go = new GameObject("MagmaZone");
        go.transform.position = position;
        MagmaZone zone = go.AddComponent<MagmaZone>();
        zone.data = data;
        zone.level = level;
        zone.radius = data.GetLevel(level).areaRadius;
        zone.zoneRenderer = go.AddComponent<SpriteRenderer>();
        return zone;
    }

    private void Start()
    {
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        AreaSpellVisuals visuals = data.areaVisuals;
        SpellLevel stats = data.GetLevel(level);

        // 1) Aviso: el círculo marca exactamente el radio del daño
        Game.Core.GameAudio.Play("magma_warn", 0.6f);
        zoneRenderer.sortingOrder = 2;
        SetSize(visuals.telegraph, TelegraphDiameter);
        for (float t = 0f; t < TelegraphTime; t += Time.deltaTime)
        {
            zoneRenderer.sprite = Frame(visuals.telegraph, t, 12f, true);
            yield return null;
        }

        // 2) Erupción: el daño cae en uno de los primeros cuadros
        zoneRenderer.sortingOrder = 6;
        SetSize(visuals.eruption, EruptionDiameter);
        bool damaged = false;
        float eruptionTime = visuals.eruption.Length / EruptionFps;
        for (float t = 0f; t < eruptionTime; t += Time.deltaTime)
        {
            if (!damaged && t >= EruptionDamageFrame / EruptionFps)
            {
                damaged = true;
                Game.Core.GameAudio.Play("magma_erupt");
                Game.Core.CameraShake.Shake(0.18f, 0.25f);
                Burst(stats.damage);
            }
            zoneRenderer.sprite = Frame(visuals.eruption, t, EruptionFps, false);
            yield return null;
        }

        // 3) Charco: aparece, quema mientras dura y se enfría
        zoneRenderer.sortingOrder = 2;
        SetSize(visuals.poolLoop, PoolDiameter);
        float nextTick = 0f;
        float start = Time.time;
        float poolStartTime = visuals.poolStart.Length / PoolFps;
        float nextEmber = 0f;

        for (float t = 0f; t < poolStartTime; t += Time.deltaTime)
        {
            zoneRenderer.sprite = Frame(visuals.poolStart, t, PoolFps, false);
            yield return null;
        }

        while (Time.time - start < stats.poolDuration)
        {
            float t = Time.time - start;
            zoneRenderer.sprite = Frame(visuals.poolLoop, t, PoolFps, true);

            if (Time.time >= nextTick)
            {
                nextTick = Time.time + TickInterval;
                PoolTick(stats.damage * TickDamageFraction);
            }
            if (Time.time >= nextEmber)
            {
                nextEmber = Time.time + 0.12f;
                StartCoroutine(Ember(visuals.ember));
            }
            yield return null;
        }

        float coolingTime = visuals.poolCooling.Length / PoolFps;
        for (float t = 0f; t < coolingTime; t += Time.deltaTime)
        {
            zoneRenderer.sprite = Frame(visuals.poolCooling, t, PoolFps, false);
            yield return null;
        }

        Destroy(gameObject);
    }

    private void SetSize(Sprite[] frames, float spriteDiameter)
    {
        if (frames == null || frames.Length == 0) return;
        transform.localScale = Vector3.one * (radius * 2f / spriteDiameter);
    }

    private static Sprite Frame(Sprite[] frames, float time, float fps, bool loop)
    {
        int index = (int)(time * fps);
        index = loop ? index % frames.Length : Mathf.Min(index, frames.Length - 1);
        return frames[index];
    }

    // Todo lo que se pueda dañar (enemigos, jefes, paredes secretas) recibe el golpe una sola vez
    private void Burst(float damage)
    {
        HashSet<GameObject> done = new HashSet<GameObject>();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, radius))
        {
            if (hit.isTrigger || hit.CompareTag("Player") || !done.Add(hit.gameObject)) continue;

            if (hit.TryGetComponent<IDamageable>(out IDamageable target)) target.TakeDamage(damage);
            ApplyEffects(hit.gameObject, damage);
        }
    }

    // El charco solo afecta a quien tiene vida propia: así no le arranca segmentos al gusano ni abre paredes
    private void PoolTick(float damage)
    {
        HashSet<GameObject> done = new HashSet<GameObject>();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(transform.position, radius))
        {
            if (hit.isTrigger || hit.CompareTag("Player") || !done.Add(hit.gameObject)) continue;
            if (!hit.TryGetComponent(out Health health) || health.IsDead) continue;

            health.TakeDamage(damage);
            ApplyEffects(hit.gameObject, damage);
        }
    }

    private void ApplyEffects(GameObject target, float damage)
    {
        foreach (EffectStrategy effect in data.effects)
        {
            if (effect != null) effect.ApplyEffect(target, gameObject, damage, level);
        }
    }

    private IEnumerator Ember(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0) yield break;

        GameObject go = new GameObject("Chispa");
        SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
        sprite.sortingOrder = 7;
        sprite.sprite = frames[Random.Range(0, frames.Length)];
        go.transform.localScale = Vector3.one * 2f;
        Vector2 start = (Vector2)transform.position + Random.insideUnitCircle * radius * 0.7f;
        go.transform.position = start;

        const float life = 0.7f;
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            go.transform.position = start + Vector2.up * (t * 1.4f);
            sprite.color = new Color(1f, 1f, 1f, 1f - t / life);
            yield return null;
        }
        Destroy(go);
    }
}
