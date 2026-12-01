using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Interfaces;
using Game.Levels;

public class BossController : MonoBehaviour, IHandlesOwnDeath
{
    [Header("Referencias Principales")]
    [SerializeField] private Health bossHealth;
    [SerializeField] private Collider2D bossCollider;
    [SerializeField] private SpriteRenderer bossSprite;
    [SerializeField] private Rigidbody2D rb;

    [Header("Animación (hoja de sprites)")]
    [SerializeField] private BossSpriteAnimator visual;                 // Se busca solo en este GameObject si lo dejás vacío
    [SerializeField] private float introIdleTime = 1.0f;                // Segundos flotando con el ojo abierto antes del primer ataque
    [SerializeField] private float deathLingerTime = 1.0f;            // Segundos que queda el casco apagado antes de desaparecer

    [Header("Comportamiento y Pánico de Velocidad")]
    [SerializeField] private float bossMoveSpeed = 2.5f;               // Velocidad normal de movimiento
    [SerializeField] private float panicDistance = 4.0f;               // Distancia a la que acelera si el jugador se acerca
    [SerializeField] private float panicSpeedMultiplier = 1.8f;      // Multiplicador de velocidad al huir
    [SerializeField] private float directShootInterval = 3.0f;        // Tiempo entre disparos al jugador
    [SerializeField] private GameObject directBulletPrefab;           // Prefab del proyectil directo

    [Header("IA de Evitación de Paredes")]
    [SerializeField] private float wallCheckDistance = 2.0f;          // Distancia del raycast para paredes
    [SerializeField] private LayerMask wallLayer;                      // Capa (Layer) de paredes
    [SerializeField] private float strafeChangeInterval = 3.0f;        // Frecuencia para alternar dirección de flanqueo
    [SerializeField] private float roomCornerOffset = 6.0f;           // Distancia del centro a las esquinas de la sala

    [Header("Fase 3 - Torreta Central")]
    [SerializeField] private CentralTurret centralTurretPrefab;
    [SerializeField] private Transform turretSpawnPoint;
    [SerializeField] private float delayBeforeBullets = 2.0f;
    [Tooltip("Dispara las balas en área (ondas radiales) desde la torreta. Apagado = solo láseres.")]
    [SerializeField] private bool phase3RadialBullets = false;
    [Tooltip("Velocidad de giro de los láseres de la torreta en grados por segundo. El dibujo de la torreta se sincroniza solo.")]
    [SerializeField] private float turretRotationSpeed = 40f;
    [Tooltip("Opcional: torreta ya puesta en la escena (con la escotilla cerrada desde el inicio). Si queda vacío, se busca sola en la escena.")]
    [SerializeField] private CentralTurret sceneTurret;

    [Header("Fase 4 - Centro de la sala")]
    [SerializeField] private float centerMoveSpeed = 5f;              // Velocidad con la que vuela al centro
    [SerializeField] private float moveToCenterTimeout = 4f;          // Tiempo máximo para llegar al centro

    [Header("Fase 4 - Giro con pinchos")]
    [SerializeField] private float spikeSpinDuration = 5f;            // Segundos girando y disparando pinchos
    [SerializeField] private float spikeBurstInterval = 0.3f;         // Segundos entre ráfagas
    [SerializeField] private int spikesPerBurst = 6;                  // Pinchos por ráfaga (repartidos en círculo)
    [SerializeField] private float spikePatternSpin = 70f;            // Cuánto gira el patrón de disparo (grados/seg)
    [SerializeField] private float spikeSpeed = 9f;
    [SerializeField] private float spikeRangeMin = 4f;                // Hasta dónde vuelan antes de clavarse
    [SerializeField] private float spikeRangeMax = 9f;
    [SerializeField] private float spikeStuckTime = 2.5f;             // Segundos que quedan clavados haciendo daño
    [SerializeField] private int spikeDamage = 15;
    [SerializeField] private float spikeScale = 1f;

    [Header("Fase 4 - Láser del ojo")]
    [SerializeField] private int eyeLaserShots = 3;                   // Láseres seguidos
    [SerializeField] private float eyeLaserCharge = 1.0f;             // Carga (el ojo brilla y la línea fina apunta)
    [SerializeField] private float eyeLaserDuration = 2.0f;           // Segundos que dispara
    [SerializeField] private float eyeLaserCooldown = 1.5f;           // Recarga entre láseres
    [SerializeField] private float eyeLaserFollowSpeed = 18f;          // Qué tan rápido sigue al jugador (grados/seg). 18 = lento. Más bajo = más fácil
    [SerializeField] private float eyeLaserWidth = 1.2f;
    [SerializeField] private int eyeLaserDamage = 30;                 // Daño por pulso (cada 0.5 s)
    [SerializeField] private Vector2 eyeOffset = new Vector2(0f, 0.1f); // Posición del ojo respecto al centro del boss

    [Header("Misiles (Fase 1 y Fase 4)")]
    [SerializeField] private MissileStrike missileStrikePrefab;
    [Tooltip("Pausa después del impacto (tiempo de la explosión) antes de la siguiente tanda")]
    [SerializeField] private float missileAftermath = 0.7f;

    [Header("Prefabs Horizontales / Direccionales (Fase 2)")]
    [SerializeField] private GameObject hTelegraphPrefab;
    [SerializeField] private GameObject hLightningPrefab;

    [Header("Nombres Carpetas Verticales (Fase 1)")]
    [SerializeField] private string wave1Name = "Wave_1";
    [SerializeField] private string wave2Name = "Wave_2";
    [SerializeField] private string wave3Name = "Wave_3";

    [Header("Nombres Carpetas Horizontales (Fase 2)")]
    [SerializeField] private string hWave1Name = "H_Wave_1";
    [SerializeField] private string hWave2Name = "H_Wave_2";
    [SerializeField] private string hWave3Name = "H_Wave_3";

    [Header("Duración del Rayo Visible")]
    [SerializeField] private float laserDuration = 1.8f;

    [Header("Configuración Wave 1")]
    [SerializeField] private float startDelayWave1 = 0.0f;
    [SerializeField] private float telegraphDelayWave1 = 2.0f;
    [SerializeField] private float pauseAfterWave1 = 0.4f;

    [Header("Configuración Wave 2")]
    [SerializeField] private float startDelayWave2 = 0.2f;
    [SerializeField] private float telegraphDelayWave2 = 1.0f;
    [SerializeField] private float pauseAfterWave2 = 0.4f;

    [Header("Configuración Wave 3 (Fuego Cruzado)")]
    [SerializeField] private float startDelayWave3 = 0.2f;
    [SerializeField] private float telegraphDelayWave3 = 0.5f;
    [SerializeField] private float pauseAfterWave3 = 0.6f;
    [SerializeField] private float crossfireOffset = 0.15f;

    [Header("Progreso")]
    [Tooltip("Nivel que se marca como completado si la escena no tiene un LevelContext")]
    [SerializeField] private int levelNumber = 1;

    [Header("Agotamiento (Vulnerable)")]
    [SerializeField] private float exhaustionDuration = 5.0f;

    // Modos de Movimiento Internos
    private enum MovementMode { HorizontalOnly, VerticalOnly, GoToCorner, Orbital, GoToCenter, Stay }
    private MovementMode currentMoveMode = MovementMode.HorizontalOnly;

    // Contenedores
    private Transform wave1Container, wave2Container, wave3Container;
    private Transform hWave1Container, hWave2Container, hWave3Container;

    private int currentPhase = 1;
    private bool isInvulnerable = false;
    private bool isDead = false;

    // true solo mientras el boss está en su etapa de ataque (ojo cerrado, flotando, moviéndose y disparando)
    private bool isAttackActive = false;
    private bool suppressDirectShots = false;   // true durante el ataque de la fase 4 (pinchos + láser)
    private float lastHealth;

    private BossMissileBattery battery;       // animación de los lanzamisiles (fase 1)
    private CentralTurret activeTurretInstance;
    private bool turretIsPersistent = false;   // true = la torreta es la de la escena, no se instancia ni se destruye
    private Transform playerTransform;

    private float strafeDirection = 1f;
    private float strafeTimer = 0f;
    private Vector2 targetCornerPos;

    private void Start()
    {
        // Sintaxis segura de asignación de componentes
        if (bossHealth == null) bossHealth = GetComponent(typeof(Health)) as Health;
        if (bossCollider == null) bossCollider = GetComponent(typeof(Collider2D)) as Collider2D;
        if (bossSprite == null) bossSprite = GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        if (rb == null) rb = GetComponent(typeof(Rigidbody2D)) as Rigidbody2D;
        if (visual == null) visual = GetComponent(typeof(BossSpriteAnimator)) as BossSpriteAnimator;

        if (visual == null)
        {
            Debug.LogWarning("BossController: no hay BossSpriteAnimator en el boss. Agregalo con Add Component para ver las animaciones.");
        }

        // Lanzamisiles: se agrega solo si no está
        battery = GetComponent(typeof(BossMissileBattery)) as BossMissileBattery;
        if (battery == null) battery = gameObject.AddComponent(typeof(BossMissileBattery)) as BossMissileBattery;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;

        // Contenedores Fase 1
        GameObject w1 = GameObject.Find(wave1Name);
        if (w1 != null) wave1Container = w1.transform;
        GameObject w2 = GameObject.Find(wave2Name);
        if (w2 != null) wave2Container = w2.transform;
        GameObject w3 = GameObject.Find(wave3Name);
        if (w3 != null) wave3Container = w3.transform;

        // Contenedores Fase 2
        GameObject hw1 = GameObject.Find(hWave1Name);
        if (hw1 != null) hWave1Container = hw1.transform;
        GameObject hw2 = GameObject.Find(hWave2Name);
        if (hw2 != null) hWave2Container = hw2.transform;
        GameObject hw3 = GameObject.Find(hWave3Name);
        if (hw3 != null) hWave3Container = hw3.transform;

        // OJO: hTelegraphPrefab puede quedar vacío a propósito. En la fase 2 el aviso lo da el emisor fijo
        // de cada punto (se enciende durante el delay).

        if (turretSpawnPoint == null)
        {
            GameObject centerObj = GameObject.Find("BossRoomCenter");
            if (centerObj != null) turretSpawnPoint = centerObj.transform;
        }

        // Torreta fija de la escena (escotilla cerrada desde el inicio). Si no hay ninguna, se instancia el prefab en la fase 3 como antes.
        if (sceneTurret == null) sceneTurret = FindFirstObjectByType<CentralTurret>();
        if (sceneTurret != null)
        {
            activeTurretInstance = sceneTurret;
            turretIsPersistent = true;
        }

        if (bossHealth != null)
        {
            lastHealth = bossHealth.CurrentHealth;
            if (Game.UI.BossHealthBar.Instance != null) Game.UI.BossHealthBar.Instance.RegisterBoss(bossHealth);
        }

        StartCoroutine(MainBossLoop());
        StartCoroutine(DirectShootRoutine());
    }

    private void Update()
    {
        if (isDead) return;

        if (bossHealth != null && bossHealth.CurrentHealth <= 0)
        {
            HandleDeath();
            return;
        }

        UpdatePhaseFromHealth();

        // Reacción visual al recibir daño (solo se nota si está flotando o recargando)
        if (bossHealth != null)
        {
            float hp = bossHealth.CurrentHealth;
            if (hp < lastHealth && visual != null) visual.PlayHit();
            lastHealth = hp;
        }

        // Timer para alternar movimiento lateral aleatorio
        strafeTimer += Time.deltaTime;
        if (strafeTimer >= strafeChangeInterval)
        {
            strafeTimer = 0f;
            strafeDirection = Random.value > 0.5f ? 1f : -1f;
        }
    }

    private void FixedUpdate()
    {
        if (isDead || rb == null) return;

        // Solo se mueve mientras ataca; al caer, recargar, levantarse o transformarse se queda quieto
        if (isAttackActive)
        {
            ExecuteMovementPattern();
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void UpdatePhaseFromHealth()
    {
        if (bossHealth == null) return;

        float hpRatio = (float)bossHealth.CurrentHealth / bossHealth.MaxHealth;

        if (hpRatio > 0.75f) currentPhase = 1;
        else if (hpRatio > 0.50f) currentPhase = 2;
        else if (hpRatio > 0.25f) currentPhase = 3;
        else currentPhase = 4;
    }

    private void ExecuteMovementPattern()
    {
        // Fase 4: quedarse quieto o volar al centro (no depende del jugador)
        if (currentMoveMode == MovementMode.Stay)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (currentMoveMode == MovementMode.GoToCenter)
        {
            Vector2 toCenter = GetRoomCenter() - (Vector2)transform.position;
            rb.linearVelocity = (toCenter.magnitude > 0.15f) ? toCenter.normalized * centerMoveSpeed : Vector2.zero;
            return;
        }

        if (playerTransform == null) return;

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
        float speed = (distanceToPlayer < panicDistance) ? bossMoveSpeed * panicSpeedMultiplier : bossMoveSpeed;

        Vector2 moveDir = Vector2.zero;

        switch (currentMoveMode)
        {
            case MovementMode.HorizontalOnly:
                float xDir = (transform.position.x >= playerTransform.position.x) ? 1f : -1f;
                moveDir = new Vector2(xDir * strafeDirection, 0f).normalized;
                moveDir = AvoidWalls(moveDir);
                break;

            case MovementMode.VerticalOnly:
                float yDir = (transform.position.y >= playerTransform.position.y) ? 1f : -1f;
                moveDir = new Vector2(0f, yDir * strafeDirection).normalized;
                moveDir = AvoidWalls(moveDir);
                break;

            case MovementMode.GoToCorner:
                Vector2 dirToCorner = (targetCornerPos - (Vector2)transform.position);
                if (dirToCorner.magnitude > 0.6f)
                {
                    moveDir = dirToCorner.normalized;
                }
                else
                {
                    moveDir = AvoidWalls(((Vector2)transform.position - (Vector2)playerTransform.position).normalized);
                }
                break;

            case MovementMode.Orbital:
                Vector2 awayFromPlayer = ((Vector2)transform.position - (Vector2)playerTransform.position).normalized;
                Vector2 strafeVector = new Vector2(-awayFromPlayer.y, awayFromPlayer.x) * strafeDirection;

                moveDir = (awayFromPlayer + strafeVector * 0.8f).normalized;
                moveDir = AvoidWalls(moveDir);
                break;
        }

        rb.linearVelocity = moveDir * speed;
    }

    private Vector2 GetRoomCenter()
    {
        return (turretSpawnPoint != null) ? (Vector2)turretSpawnPoint.position : (Vector2)transform.position;
    }

    private Vector2 GetClosestCorner()
    {
        Vector2 roomCenter = (turretSpawnPoint != null) ? (Vector2)turretSpawnPoint.position : (Vector2)transform.position;

        Vector2[] corners = new Vector2[]
        {
            roomCenter + new Vector2(roomCornerOffset, roomCornerOffset),
            roomCenter + new Vector2(-roomCornerOffset, roomCornerOffset),
            roomCenter + new Vector2(roomCornerOffset, -roomCornerOffset),
            roomCenter + new Vector2(-roomCornerOffset, -roomCornerOffset)
        };

        Vector2 closest = corners[0];
        float minDist = float.MaxValue;

        foreach (Vector2 corner in corners)
        {
            float dist = Vector2.Distance(transform.position, corner);
            if (dist < minDist)
            {
                minDist = dist;
                closest = corner;
            }
        }
        return closest;
    }

    private Vector2 AvoidWalls(Vector2 currentDir)
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, currentDir, wallCheckDistance, wallLayer);
        if (hit.collider != null)
        {
            strafeDirection *= -1f;
            strafeTimer = 0f;
            return (currentDir + hit.normal * 1.5f).normalized;
        }
        return currentDir;
    }

    private IEnumerator PlayVisual(BossSpriteAnimator.Anim anim)
    {
        if (visual != null) yield return StartCoroutine(visual.PlayAndWait(anim));
    }

    private IEnumerator MainBossLoop()
    {
        UpdatePhaseFromHealth();
        if (visual != null)
        {
            visual.SetPhase(currentPhase - 1);
            visual.Play(BossSpriteAnimator.Anim.Idle);
        }
        SetInvulnerable(true);
        isAttackActive = false;
        if (introIdleTime > 0f) yield return new WaitForSeconds(introIdleTime);

        while (!isDead)
        {
            SetInvulnerable(true);
            isAttackActive = true;
            yield return StartCoroutine(PlayVisual(BossSpriteAnimator.Anim.CloseEye));

            // En la fase 4 el ataque arranca con la animación de pinchos (la maneja ExecutePhase4Routine)
            if (visual != null && currentPhase != 4) visual.Play(BossSpriteAnimator.Anim.Attack);

            if (currentPhase == 1)
            {
                currentMoveMode = MovementMode.HorizontalOnly;
                yield return StartCoroutine(ExecuteMissileSequence());
            }
            else if (currentPhase == 2)
            {
                currentMoveMode = MovementMode.HorizontalOnly;
                yield return StartCoroutine(ExecuteWaveStep(hWave1Container, startDelayWave1, telegraphDelayWave1, pauseAfterWave1, hTelegraphPrefab, hLightningPrefab));

                targetCornerPos = GetClosestCorner();
                currentMoveMode = MovementMode.GoToCorner;
                yield return new WaitForSeconds(1.0f);

                currentMoveMode = MovementMode.VerticalOnly;
                yield return StartCoroutine(ExecuteWaveStep(hWave2Container, startDelayWave2, telegraphDelayWave2, pauseAfterWave2, hTelegraphPrefab, hLightningPrefab));

                targetCornerPos = GetClosestCorner();
                currentMoveMode = MovementMode.GoToCorner;

                if (startDelayWave3 > 0f) yield return new WaitForSeconds(startDelayWave3);

                StartCoroutine(ExecuteSingleWave(hWave1Container, telegraphDelayWave3, hTelegraphPrefab, hLightningPrefab));
                yield return new WaitForSeconds(crossfireOffset);
                yield return StartCoroutine(ExecuteSingleWave(hWave2Container, telegraphDelayWave3, hTelegraphPrefab, hLightningPrefab));

                yield return new WaitForSeconds(laserDuration + pauseAfterWave3);
            }
            else if (currentPhase == 3)
            {
                currentMoveMode = MovementMode.Orbital;
                yield return StartCoroutine(ExecutePhase3Routine());
            }
            else if (currentPhase == 4)
            {
                currentMoveMode = MovementMode.Orbital;
                yield return StartCoroutine(ExecutePhase4Routine());
            }

            isAttackActive = false;
            yield return StartCoroutine(PlayVisual(BossSpriteAnimator.Anim.Fall));
            yield return StartCoroutine(PlayVisual(BossSpriteAnimator.Anim.Land));

            SetInvulnerable(false);
            if (visual != null) visual.Play(BossSpriteAnimator.Anim.Recharge);
            yield return StartCoroutine(ExhaustionWindow(exhaustionDuration));
            if (isDead) yield break;

            UpdatePhaseFromHealth();
            SetInvulnerable(true);
            if (visual != null && currentPhase - 1 > visual.Phase)
            {
                yield return StartCoroutine(visual.PlayTransformAndWait(currentPhase - 1));
            }
            else
            {
                yield return StartCoroutine(PlayVisual(BossSpriteAnimator.Anim.Rise));
            }
        }
    }

    private IEnumerator DirectShootRoutine()
    {
        while (!isDead)
        {
            float interval = (currentPhase == 4) ? directShootInterval * 0.5f : directShootInterval;
            yield return new WaitForSeconds(interval);

            if (isAttackActive && !suppressDirectShots && playerTransform != null && directBulletPrefab != null)
            {
                Vector2 dirToPlayer = (playerTransform.position - transform.position).normalized;
                float angle = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x) * Mathf.Rad2Deg;
                Instantiate(directBulletPrefab, transform.position, Quaternion.Euler(0f, 0f, angle));
            }
        }
    }

    private IEnumerator ExecutePhase3Routine()
    {
        if (activeTurretInstance == null && centralTurretPrefab != null)
        {
            Vector3 spawnPos = turretSpawnPoint != null ? turretSpawnPoint.position : transform.position;
            activeTurretInstance = Instantiate(centralTurretPrefab, spawnPos, Quaternion.identity);
            yield return new WaitForSeconds(0.5f);
        }

        if (activeTurretInstance == null) yield break;

        // Abre la escotilla y sube la torreta antes del aviso y los láseres
        yield return StartCoroutine(activeTurretInstance.RaiseTurretRoutine());

        yield return StartCoroutine(activeTurretInstance.ShowTelegraphsRoutine(1.5f));

        activeTurretInstance.SpawnLasers();
        activeTurretInstance.SetRotation(true, turretRotationSpeed);

        yield return new WaitForSeconds(delayBeforeBullets);

        if (phase3RadialBullets) activeTurretInstance.StartShootingBullets(2.0f);

        yield return new WaitForSeconds(6.0f);

        activeTurretInstance.DeactivateAll();

        yield return new WaitForSeconds(1.0f);

        // La torreta de la escena se queda (con la escotilla cerrándose); solo la instanciada se destruye
        if (!turretIsPersistent && activeTurretInstance != null)
        {
            Destroy(activeTurretInstance.gameObject);
            activeTurretInstance = null;
        }
    }

    // ------------------------------------------------------------------ FASE 4: PINCHOS + LÁSER DEL OJO

    private IEnumerator ExecutePhase4Routine()
    {
        suppressDirectShots = true;

        // 1) Le salen los pinchos mientras vuela al centro de la sala
        if (visual != null) visual.Play(BossSpriteAnimator.Anim.SpikeSprout);
        currentMoveMode = MovementMode.GoToCenter;
        yield return new WaitForSeconds(visual != null ? visual.GetDuration(BossSpriteAnimator.Anim.SpikeSprout) : 0f);
        if (visual != null) visual.Play(BossSpriteAnimator.Anim.SpikeHold);
        float t = 0f;
        while (t < moveToCenterTimeout && Vector2.Distance(transform.position, GetRoomCenter()) > 0.2f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        currentMoveMode = MovementMode.Stay;
        yield return new WaitForSeconds(0.3f);

        // 2) Gira disparando pinchos en área
        yield return StartCoroutine(SpikeSpinRoutine());

        // 3) Guarda los pinchos, abre el ojo y dispara el láser grueso varias veces, con recarga entre cada uno
        if (visual != null)
        {
            yield return StartCoroutine(PlayVisual(BossSpriteAnimator.Anim.SpikeRetract));
            yield return StartCoroutine(PlayVisual(BossSpriteAnimator.Anim.EyeOpen));
            visual.Play(BossSpriteAnimator.Anim.Idle);
        }
        yield return new WaitForSeconds(0.3f);

        for (int i = 0; i < eyeLaserShots && !isDead; i++)
        {
            if (playerTransform == null) break;

            EyeLaser laser = EyeLaser.Spawn(transform, eyeOffset, playerTransform, wallLayer,
                                            eyeLaserCharge, eyeLaserDuration, eyeLaserWidth,
                                            eyeLaserFollowSpeed, eyeLaserDamage);
            yield return new WaitForSeconds(laser.TotalTime);

            if (i < eyeLaserShots - 1) yield return new WaitForSeconds(eyeLaserCooldown);
        }

        yield return new WaitForSeconds(0.3f);
        suppressDirectShots = false;
    }

    private IEnumerator SpikeSpinRoutine()
    {
        float t = 0f;
        float nextBurst = 0f;
        float patternAngle = Random.Range(0f, 360f);

        while (t < spikeSpinDuration && !isDead)
        {
            t += Time.deltaTime;

            // El patrón de disparo gira para un lado y en la segunda mitad para el otro
            float dir = (t < spikeSpinDuration * 0.5f) ? 1f : -1f;
            patternAngle += spikePatternSpin * dir * Time.deltaTime;

            if (t >= nextBurst)
            {
                nextBurst = t + spikeBurstInterval;
                FireSpikeBurst(patternAngle);
            }

            yield return null;
        }
    }

    private void FireSpikeBurst(float baseAngle)
    {
        int count = Mathf.Max(1, spikesPerBurst);
        for (int i = 0; i < count; i++)
        {
            float angle = baseAngle + i * (360f / count);
            float rad = angle * Mathf.Deg2Rad;
            Vector3 startPos = transform.position + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * 0.6f;
            float range = Random.Range(spikeRangeMin, spikeRangeMax);

            BossSpike.Spawn(startPos, angle, spikeSpeed, range, spikeStuckTime, spikeDamage, spikeScale, wallLayer);
        }
    }

    // ------------------------------------------------------------------ FASE 1: MISILES

    // Se abren los lanzadores, salen 3 tandas de misiles y recién al terminar la última se cierran
    private IEnumerator ExecuteMissileSequence()
    {
        if (battery != null) yield return StartCoroutine(battery.OpenAndWait());

        // Tanda 1 y 2
        yield return StartCoroutine(MissileWaveStep(wave1Container, null, startDelayWave1, telegraphDelayWave1, pauseAfterWave1, false));
        yield return StartCoroutine(MissileWaveStep(wave2Container, null, startDelayWave2, telegraphDelayWave2, pauseAfterWave2, false));

        // Tanda 3 (la última: los lanzadores quedan vacíos)
        if (startDelayWave3 > 0f) yield return new WaitForSeconds(startDelayWave3);

        if (wave3Container != null && wave3Container.childCount > 0)
        {
            yield return StartCoroutine(MissileWaveStep(wave3Container, null, 0f, telegraphDelayWave3, pauseAfterWave3, true));
        }
        else
        {
            // Fuego cruzado: las dos primeras zonas casi a la vez
            yield return StartCoroutine(MissileWaveStep(wave1Container, wave2Container, 0f, telegraphDelayWave3, pauseAfterWave3, true));
        }

        if (battery != null) yield return StartCoroutine(battery.CloseAndWait());
    }

    // Una tanda: disparan los lanzadores, aparecen los círculos, caen los misiles y explotan
    private IEnumerator MissileWaveStep(Transform containerA, Transform containerB, float startDelay, float telegraphDelay, float pauseAfter, bool isLastSalvo)
    {
        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);

        if (battery != null) StartCoroutine(battery.FireRoutine(!isLastSalvo));

        SpawnMissileWave(containerA, telegraphDelay, true);

        if (containerB != null)
        {
            yield return new WaitForSeconds(crossfireOffset);
            SpawnMissileWave(containerB, telegraphDelay, true);
        }

        // Espera hasta el impacto de la última zona + la explosión
        yield return new WaitForSeconds(telegraphDelay);
        yield return new WaitForSeconds(missileAftermath + pauseAfter);
    }

    // Crea un misil en cada punto de la carpeta (cada uno pega "delay" segundos después)
    private void SpawnMissileWave(Transform container, float delay, bool launchFromBoss)
    {
        if (container == null) return;

        if (missileStrikePrefab == null)
        {
            Debug.LogWarning("BossController: falta asignar 'Missile Strike Prefab' en el Boss.");
            return;
        }

        for (int i = 0; i < container.childCount; i++)
        {
            Transform point = container.GetChild(i);
            if (point == null) continue;

            MissileStrike missile = Instantiate(missileStrikePrefab, point.position, Quaternion.identity);
            missile.Begin(delay, transform, launchFromBoss);
        }
    }

    private IEnumerator ExecuteWaveStep(Transform container, float startDelay, float telegraphDelay, float pauseAfter, GameObject tPrefab, GameObject lPrefab)
    {
        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);
        yield return StartCoroutine(ExecuteSingleWave(container, telegraphDelay, tPrefab, lPrefab));
        yield return new WaitForSeconds(laserDuration + pauseAfter);
    }

    private IEnumerator ExecuteSingleWave(Transform container, float delay, GameObject tPrefab, GameObject lPrefab)
    {
        if (container == null || container.childCount == 0) yield break;

        int childCount = container.childCount;
        GameObject[] indicators = new GameObject[childCount];
        Animator[] emitters = new Animator[childCount];

        for (int i = 0; i < childCount; i++)
        {
            Transform child = container.GetChild(i);
            if (child == null) continue;

            // Los emisores (H_Emitter) son objetos FIJOS de la escena, hijos de cada punto P#.
            // Nunca se instancian ni se destruyen: acá solo se encienden como aviso previo al láser.
            // Si el punto no tiene emisor (ej. los puntos verticales de la fase 1), simplemente se ignora.
            emitters[i] = child.GetComponentInChildren(typeof(Animator)) as Animator;
            if (emitters[i] != null) emitters[i].SetTrigger("TurnOn");

            // Telegraph opcional (por ejemplo el indicador rojo de la fase 1)
            if (tPrefab != null)
            {
                indicators[i] = Instantiate(tPrefab, child.position, child.rotation);
            }
        }

        yield return new WaitForSeconds(delay);

        for (int i = 0; i < indicators.Length; i++)
        {
            if (indicators[i] != null) Destroy(indicators[i]);
        }

        for (int i = 0; i < childCount; i++)
        {
            Transform child = container.GetChild(i);
            if (child != null && lPrefab != null)
            {
                GameObject laser = Instantiate(lPrefab, child.position, child.rotation);

                // Al láser se le entrega el Animator del emisor SOLO para que lo apague (TurnOff) al terminar.
                LaserBeam beam = laser.GetComponent(typeof(LaserBeam)) as LaserBeam;
                if (beam != null) beam.SetEmitter(emitters[i]);
            }
        }
    }

    private IEnumerator ExhaustionWindow(float duration)
    {
        int phaseAtStart = currentPhase;
        float timer = 0f;

        while (timer < duration && !isDead)
        {
            if (currentPhase != phaseAtStart) break;
            timer += Time.deltaTime;
            yield return null;
        }
    }

    private void SetInvulnerable(bool state)
    {
        isInvulnerable = state;
        if (bossHealth != null)
        {
            bossHealth.SetInvulnerable(state);
        }
    }

    private void HandleDeath()
    {
        isDead = true;
        isAttackActive = false;
        StopAllCoroutines();
        GameState.RegisterLevelCompleted(LevelContext.Data != null ? LevelContext.Data.levelNumber : levelNumber);

        // Cortar la animación de lanzadores (devuelve el control al animador del boss) y borrar misiles en vuelo
        if (battery != null) battery.Abort();
        MissileStrike[] flying = FindObjectsByType<MissileStrike>(FindObjectsSortMode.None);
        for (int i = 0; i < flying.Length; i++) Destroy(flying[i].gameObject);

        // Fase 4: borrar pinchos y láser del ojo, y enderezar el dibujo
        BossSpike[] spikes = FindObjectsByType<BossSpike>(FindObjectsSortMode.None);
        for (int i = 0; i < spikes.Length; i++) Destroy(spikes[i].gameObject);
        EyeLaser[] eyeLasers = FindObjectsByType<EyeLaser>(FindObjectsSortMode.None);
        for (int i = 0; i < eyeLasers.Length; i++) Destroy(eyeLasers[i].gameObject);
        if (bossSprite != null) bossSprite.transform.rotation = Quaternion.identity;

        // Balas y láseres que quedaron en pantalla: no deben dañar durante la muerte
        BossProjectile[] bullets = FindObjectsByType<BossProjectile>(FindObjectsSortMode.None);
        for (int i = 0; i < bullets.Length; i++) Destroy(bullets[i].gameObject);
        LaserBeam[] beams = FindObjectsByType<LaserBeam>(FindObjectsSortMode.None);
        for (int i = 0; i < beams.Length; i++) Destroy(beams[i].gameObject);

        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (bossCollider != null) bossCollider.enabled = false;

        if (activeTurretInstance != null)
        {
            if (turretIsPersistent) activeTurretInstance.DeactivateAll();
            else Destroy(activeTurretInstance.gameObject);
        }

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        if (visual != null) yield return StartCoroutine(visual.PlayDeathAndWait());
        yield return new WaitForSeconds(deathLingerTime);

        // El cofre y el portal los crea el RoomController de la sala al detectar que el boss ya no existe
        Destroy(gameObject);
    }
}