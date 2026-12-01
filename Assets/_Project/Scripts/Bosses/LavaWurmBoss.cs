using System.Collections;
using System.Collections.Generic;
using Game.Core;
using Game.Interfaces;
using Game.Levels;
using Game.UI;
using UnityEngine;

namespace Game.Bosses
{
    /// <summary>
    /// Gusano de lava del nivel 2. Es una cadena de piezas: la cabeza guía y cada segmento sigue al anterior.
    ///
    /// Regla central: el cuerpo y la cabeza son inmunes. Cada golpe a la punta de la cola le arranca segmentos;
    /// al llegar a su largo mínimo queda agotado con la cabeza expuesta y ahí recibe daño de verdad.
    /// Si sobrevive, vuelve a crecer y repite el ciclo.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class LavaWurmBoss : MonoBehaviour, IHandlesOwnDeath
    {
        private enum Mode { Intro, Roam, Hold, Charge, Exposed, Dead }

        [Header("Dibujos (3 cuadros por vista: cerrada, abierta, muy abierta)")]
        [SerializeField] private Sprite[] headSide = new Sprite[3];
        [SerializeField] private Sprite[] headFront = new Sprite[3];
        [SerializeField] private Sprite[] headBack = new Sprite[3];
        [SerializeField] private Sprite bodySprite;
        [SerializeField] private Sprite tailSprite;

        [Header("Largo")]
        [Tooltip("Segmentos de cuerpo del gusano entero (sin contar cabeza ni cola)")]
        [SerializeField, Min(2)] private int fullBodyLength = 10;
        [Tooltip("Con este largo queda agotado y la cabeza se puede dañar")]
        [SerializeField, Min(1)] private int minBodyLength = 2;
        [SerializeField] private float segmentSpacing = 1.05f;
        [SerializeField] private float tailSpacing = 1.4f;

        [Header("Cola (punto débil)")]
        [Tooltip("Segundos de protección de la cola después de un golpe, para que un solo ráfaga no la deshaga")]
        [SerializeField] private float tailHitCooldown = 0.4f;
        [SerializeField] private int segmentsLostPerHit = 1;

        [Header("Cabeza expuesta")]
        [SerializeField] private float exposedDuration = 7f;
        [SerializeField] private float regrowInterval = 0.15f;

        [Header("Movimiento")]
        [SerializeField] private float moveSpeed = 3.4f;
        [SerializeField] private float turnSpeed = 110f;
        [SerializeField] private float weaveAmplitude = 3f;
        [SerializeField] private float weaveFrequency = 0.8f;
        [Tooltip("Cuánto más rápido va cuando le queda poca vida (0,5 = hasta 50 % más)")]
        [SerializeField] private float lowHealthSpeedBonus = 0.5f;
        [SerializeField] private LayerMask wallMask;

        [Header("Ataques")]
        [SerializeField] private Vector2 roamTimeRange = new Vector2(2.2f, 3.6f);
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private int projectilesPerVolley = 3;
        [SerializeField] private float volleySpread = 24f;
        [SerializeField] private int volleys = 2;
        [SerializeField] private float chargeSpeed = 11f;
        [SerializeField] private float chargeTelegraph = 0.9f;
        [SerializeField] private float chargeMaxTime = 1.3f;
        [SerializeField] private float minChargeDistance = 3f;

        [Header("Colisiones y daño por contacto")]
        [SerializeField] private float headRadius = 0.95f;
        [SerializeField] private float bodyRadius = 0.85f;
        [SerializeField] private float tailRadius = 0.9f;
        [SerializeField] private float headContactDamage = 20f;
        [SerializeField] private float bodyContactDamage = 10f;

        [Header("Progreso")]
        [Tooltip("Nivel que se marca como completado si la escena no tiene un LevelContext")]
        [SerializeField] private int levelNumber = 2;

        private static Sprite whiteSprite;

        private Health health;
        private Transform player;
        private Mode mode = Mode.Intro;
        private WurmPart head, tail;
        private readonly List<WurmPart> body = new List<WurmPart>();
        private int activeBody;
        private Vector2 headPosition;
        private float heading = -90f;
        private int mouth;                 // 0 cerrada, 1 abierta, 2 muy abierta
        private float nextTailHit;
        private float boostUntil;
        private bool chargeBlocked;
        private int attackCount;

        public int ActiveBodyLength => activeBody;
        public int MinBodyLength => minBodyLength;
        public bool IsExposed => mode == Mode.Exposed;

        private void Awake()
        {
            health = GetComponent<Health>();
            if (wallMask.value == 0) wallMask = 1 << LayerMask.NameToLayer("Obstacle");
        }

        private void Start()
        {
            health.Died += OnDied;
            if (BossHealthBar.Instance != null) BossHealthBar.Instance.RegisterBoss(health);

            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;

            BuildParts();
            StartCoroutine(MainLoop());
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnDied;
        }

        // ------------------------------------------------------------------ armado

        private void BuildParts()
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            headPosition = transform.position;
            if (player != null) heading = Mathf.Atan2(player.position.y - headPosition.y, player.position.x - headPosition.x) * Mathf.Rad2Deg;

            head = CreatePart("Cabeza", WurmPartRole.Head, headSide[0], headRadius, Vector2.zero, headContactDamage, 6, enemyLayer);
            health.SetFeedbackAnchor(head.transform); // chispas y números salen de la cabeza
            for (int i = 0; i < fullBodyLength; i++)
            {
                body.Add(CreatePart("Cuerpo_" + i, WurmPartRole.Body, bodySprite, bodyRadius, Vector2.zero, bodyContactDamage, 5, enemyLayer));
            }
            tail = CreatePart("Cola", WurmPartRole.Tail, tailSprite, tailRadius, new Vector2(0f, -0.35f), bodyContactDamage, 5, enemyLayer);
            activeBody = fullBodyLength;

            // Se estira hacia atrás de la cabeza
            Vector2 back = -Direction(heading);
            for (int i = 0; i < body.Count; i++) body[i].Position = headPosition + back * segmentSpacing * (i + 1);
            tail.Position = headPosition + back * (segmentSpacing * (fullBodyLength) + tailSpacing);
            ApplyPositions(true);
        }

        private WurmPart CreatePart(string partName, WurmPartRole role, Sprite sprite, float radius, Vector2 offset,
                                    float damage, int order, int layer)
        {
            GameObject go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            go.layer = layer;

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;

            Rigidbody2D rigidbody = go.AddComponent<Rigidbody2D>();
            rigidbody.bodyType = RigidbodyType2D.Kinematic;
            rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
            circle.radius = radius;
            circle.offset = offset;

            WurmPart part = go.AddComponent<WurmPart>();
            part.Init(this, role, damage, renderer, rigidbody);
            return part;
        }

        // ------------------------------------------------------------------ ciclo principal

        private IEnumerator MainLoop()
        {
            // Sale de la lava: crece desde cero con la boca abierta
            mode = Mode.Intro;
            mouth = 2;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                SetScale(Mathf.SmoothStep(0.05f, 1f, t / 1.2f));
                yield return null;
            }
            SetScale(1f);
            PlayerHUD.Notify("¡La cola es su punto débil!");
            yield return new WaitForSeconds(0.6f);

            while (mode != Mode.Dead)
            {
                if (activeBody <= minBodyLength)
                {
                    yield return ExposedPhase();
                    continue;
                }

                mode = Mode.Roam;
                mouth = 0;
                float wait = Random.Range(roamTimeRange.x, roamTimeRange.y);
                for (float t = 0f; t < wait && activeBody > minBodyLength; t += Time.deltaTime) yield return null;
                if (activeBody <= minBodyLength) continue;

                attackCount++;
                bool canCharge = player != null && Vector2.Distance(player.position, headPosition) >= minChargeDistance;
                if (attackCount % 2 == 0 && canCharge) yield return ChargeAttack();
                else yield return SpitAttack();
            }
        }

        private IEnumerator SpitAttack()
        {
            mode = Mode.Hold;
            mouth = 1;
            yield return new WaitForSeconds(0.35f);

            mouth = 2;
            for (int v = 0; v < volleys && mode != Mode.Dead && activeBody > minBodyLength; v++)
            {
                FireVolley();
                yield return new WaitForSeconds(0.45f);
            }

            mouth = 0;
            if (mode == Mode.Hold) mode = Mode.Roam;
        }

        private void FireVolley()
        {
            if (projectilePrefab == null || player == null) return;

            float baseAngle = Mathf.Atan2(player.position.y - headPosition.y, player.position.x - headPosition.x) * Mathf.Rad2Deg;
            GameAudio.Play("worm_spit");
            int count = Mathf.Max(1, projectilesPerVolley);
            for (int i = 0; i < count; i++)
            {
                float offset = count == 1 ? 0f : (i / (count - 1f) - 0.5f) * volleySpread;
                Instantiate(projectilePrefab, headPosition, Quaternion.Euler(0f, 0f, baseAngle + offset));
            }
        }

        private IEnumerator ChargeAttack()
        {
            mode = Mode.Hold;
            mouth = 1;

            GameAudio.Play("worm_charge");
            // Aviso: una franja roja hacia donde va a embestir. Sigue al jugador hasta el último momento
            Transform line = CreateLine();
            float lockTime = chargeTelegraph * 0.7f;
            for (float t = 0f; t < chargeTelegraph && activeBody > minBodyLength; t += Time.deltaTime)
            {
                if (t < lockTime && player != null)
                {
                    float aim = Mathf.Atan2(player.position.y - headPosition.y, player.position.x - headPosition.x) * Mathf.Rad2Deg;
                    heading = Mathf.MoveTowardsAngle(heading, aim, 240f * Time.deltaTime);
                }
                line.position = headPosition;
                line.rotation = Quaternion.Euler(0f, 0f, heading);
                yield return null;
            }
            Destroy(line.gameObject);
            if (activeBody <= minBodyLength) yield break;

            mouth = 2;
            chargeBlocked = false;
            mode = Mode.Charge;
            for (float t = 0f; t < chargeMaxTime && !chargeBlocked && activeBody > minBodyLength; t += Time.deltaTime) yield return null;

            if (mode == Mode.Charge)
            {
                mode = Mode.Hold;
                mouth = 0;
                yield return new WaitForSeconds(0.6f);
                if (mode == Mode.Hold) mode = Mode.Roam;
            }
        }

        private Transform CreateLine()
        {
            GameObject go = new GameObject("AvisoEmbestida");
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = WhiteSprite();
            renderer.color = new Color(1f, 0.25f, 0.1f, 0.35f);
            renderer.sortingOrder = 3;
            go.transform.localScale = new Vector3(14f, 1.6f, 1f);
            return go.transform;
        }

        private IEnumerator ExposedPhase()
        {
            mode = Mode.Exposed;
            mouth = 2;
            boostUntil = 0f;
            PlayerHUD.Notify("¡Cabeza expuesta! ¡Atacala!");
            GameAudio.Play("worm_exposed", 1f, 0f);

            for (float t = 0f; t < exposedDuration && mode == Mode.Exposed; t += Time.deltaTime) yield return null;
            if (mode == Mode.Dead) yield break;

            // Vuelve a crecer (la vida que perdió no se recupera)
            mode = Mode.Hold;
            mouth = 1;
            while (activeBody < fullBodyLength && mode != Mode.Dead)
            {
                WurmPart part = body[activeBody];
                Vector2 from = activeBody == 0 ? headPosition : body[activeBody - 1].Position;
                part.Position = from;
                part.gameObject.SetActive(true);
                activeBody++;
                yield return new WaitForSeconds(regrowInterval);
            }
            mouth = 0;
            if (mode == Mode.Hold) mode = Mode.Roam;
        }

        // ------------------------------------------------------------------ golpes

        /// <summary>Lo llaman las piezas cuando un hechizo las toca.</summary>
        public void OnPartHit(WurmPart part, float amount)
        {
            if (mode == Mode.Dead || mode == Mode.Intro) return;

            switch (part.Role)
            {
                case WurmPartRole.Tail:
                    if (activeBody <= minBodyLength || Time.time < nextTailHit)
                    {
                        part.FlashUntil = Time.time + 0.06f;
                        return;
                    }
                    nextTailHit = Time.time + tailHitCooldown;
                    part.FlashUntil = Time.time + 0.12f;
                    ShedSegments(segmentsLostPerHit);
                    break;

                case WurmPartRole.Head:
                    if (mode == Mode.Exposed)
                    {
                        health.TakeDamage(amount);
                        part.FlashUntil = Time.time + 0.1f;
                    }
                    break; // fuera de la ventana la cabeza es inmune

                default:
                    break; // el cuerpo frena los hechizos pero no se daña
            }
        }

        private void ShedSegments(int count)
        {
            for (int i = 0; i < count && activeBody > minBodyLength; i++)
            {
                activeBody--;
                WurmPart lost = body[activeBody];
                StartCoroutine(Burst(lost.Sprite.sprite, lost.Position, lost.transform.rotation, 1.45f));
                lost.gameObject.SetActive(false);
            }

            boostUntil = Time.time + 1.5f; // se enfurece un momento
            GameAudio.Play("worm_shed");
            CameraShake.Shake(0.2f, 0.25f);
        }

        private IEnumerator Burst(Sprite sprite, Vector2 position, Quaternion rotation, float grow)
        {
            GameObject go = new GameObject("RestosGusano");
            go.transform.SetPositionAndRotation(position, rotation);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 7;

            const float duration = 0.4f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float p = t / duration;
                go.transform.localScale = Vector3.one * Mathf.Lerp(1f, grow, p);
                renderer.color = new Color(1f, Mathf.Lerp(0.9f, 0.45f, p), Mathf.Lerp(0.6f, 0.2f, p), 1f - p);
                yield return null;
            }
            Destroy(go);
        }

        // ------------------------------------------------------------------ muerte

        private void OnDied()
        {
            if (mode == Mode.Dead) return;
            mode = Mode.Dead;
            mouth = 2;
            StopAllCoroutines();

            GameState.RegisterLevelCompleted(LevelContext.Data != null ? LevelContext.Data.levelNumber : levelNumber);

            foreach (BossProjectile bullet in FindObjectsByType<BossProjectile>(FindObjectsSortMode.None)) Destroy(bullet.gameObject);
            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>()) collider.enabled = false;

            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            // Se desarma de la cola hacia la cabeza
            StartCoroutine(Burst(tail.Sprite.sprite, tail.Position, tail.transform.rotation, 1.6f));
            tail.gameObject.SetActive(false);
            for (int i = activeBody - 1; i >= 0; i--)
            {
                yield return new WaitForSeconds(0.12f);
                StartCoroutine(Burst(body[i].Sprite.sprite, body[i].Position, body[i].transform.rotation, 1.6f));
                body[i].gameObject.SetActive(false);
            }

            yield return new WaitForSeconds(0.4f);
            StartCoroutine(Burst(head.Sprite.sprite, headPosition, Quaternion.identity, 2.2f));
            head.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.6f);

            // El cofre y el portal los crea el RoomController de la sala al ver que el jefe ya no existe
            Destroy(gameObject);
        }

        // ------------------------------------------------------------------ movimiento

        private void FixedUpdate()
        {
            if (mode == Mode.Dead || head == null) return;

            float dt = Time.fixedDeltaTime;
            switch (mode)
            {
                case Mode.Roam:
                    SteerToward(dt, RoamTarget());
                    Advance(dt, CurrentSpeed(), false);
                    break;
                case Mode.Charge:
                    Advance(dt, chargeSpeed, true);
                    break;
            }

            FollowChain();
            ApplyPositions(false);
        }

        private float CurrentSpeed()
        {
            float missing = 1f - health.CurrentHealth / health.MaxHealth;
            float speed = moveSpeed * (1f + lowHealthSpeedBonus * missing);
            return Time.time < boostUntil ? speed * 1.5f : speed;
        }

        private Vector2 RoamTarget()
        {
            if (player == null) return headPosition + Direction(heading);

            // Serpentea alrededor del jugador en vez de ir en línea recta
            Vector2 toPlayer = (Vector2)player.position - headPosition;
            Vector2 side = new Vector2(-toPlayer.y, toPlayer.x).normalized;
            return (Vector2)player.position + side * Mathf.Sin(Time.time * weaveFrequency) * weaveAmplitude;
        }

        private void SteerToward(float dt, Vector2 target)
        {
            float desired = Mathf.Atan2(target.y - headPosition.y, target.x - headPosition.x) * Mathf.Rad2Deg;
            heading = Mathf.MoveTowardsAngle(heading, desired, turnSpeed * dt);
        }

        private void Advance(float dt, float speed, bool stopAtWall)
        {
            Vector2 direction = Direction(heading);
            float step = speed * dt;

            RaycastHit2D hit = Physics2D.CircleCast(headPosition, headRadius * 0.8f, direction, step + 0.4f, wallMask);
            if (hit.collider != null)
            {
                if (stopAtWall)
                {
                    chargeBlocked = true;
                    step = Mathf.Max(0f, hit.distance - 0.1f);
                }
                else
                {
                    // Dobla siguiendo la pared
                    Vector2 slide = (direction + hit.normal * 1.6f).normalized;
                    heading = Mathf.Atan2(slide.y, slide.x) * Mathf.Rad2Deg;
                    step = Mathf.Min(step, Mathf.Max(0f, hit.distance - 0.1f));
                }
            }

            headPosition += Direction(heading) * step;
        }

        // Cada pieza se queda a una distancia fija de la anterior
        private void FollowChain()
        {
            Vector2 previous = headPosition;
            for (int i = 0; i < activeBody; i++)
            {
                body[i].Position = Constrain(previous, body[i].Position, segmentSpacing);
                previous = body[i].Position;
            }
            tail.Position = Constrain(previous, tail.Position, tailSpacing);
        }

        private Vector2 Constrain(Vector2 anchor, Vector2 current, float distance)
        {
            Vector2 away = current - anchor;
            if (away.sqrMagnitude < 0.0001f) away = -Direction(heading);
            return anchor + away.normalized * distance;
        }

        private void ApplyPositions(bool instant)
        {
            Move(head, headPosition, 0f, 0f, instant);

            Vector2 previous = headPosition;
            for (int i = 0; i < activeBody; i++)
            {
                Move(body[i], body[i].Position, AngleToward(body[i].Position, previous), 0.01f * (i + 1), instant);
                previous = body[i].Position;
            }
            Move(tail, tail.Position, AngleToward(tail.Position, previous), 0.01f * (activeBody + 1), instant);
        }

        private static void Move(WurmPart part, Vector2 position, float angle, float depth, bool instant)
        {
            if (instant)
            {
                part.transform.SetPositionAndRotation(new Vector3(position.x, position.y, depth), Quaternion.Euler(0f, 0f, angle));
                return;
            }
            part.Body.MovePosition(position);
            part.Body.MoveRotation(angle);
        }

        // El dibujo de cuerpo y cola tiene "arriba" hacia la cabeza
        private static float AngleToward(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
        }

        private static Vector2 Direction(float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private void SetScale(float scale)
        {
            foreach (Transform child in transform) child.localScale = Vector3.one * scale;
        }

        // ------------------------------------------------------------------ aspecto

        private void Update()
        {
            if (head == null || mode == Mode.Dead && head == null) return;

            UpdateHeadSprite();
            UpdateColors();
        }

        private void UpdateHeadSprite()
        {
            float angle = Mathf.Repeat(heading + 360f, 360f);
            Sprite[] view = headSide;
            bool flip = false;

            if (angle > 50f && angle < 130f) view = headBack;        // va hacia arriba
            else if (angle > 230f && angle < 310f) view = headFront; // va hacia abajo
            else flip = angle > 130f && angle < 230f;                // la vista lateral mira a la derecha

            Sprite sprite = view[Mathf.Clamp(mouth, 0, view.Length - 1)];
            if (sprite != null) head.Sprite.sprite = sprite;
            head.Sprite.flipX = flip;
        }

        private void UpdateColors()
        {
            Color normal = Color.white;
            Color hot = new Color(1f, 0.92f, 0.45f, 1f);
            Color hit = new Color(1f, 0.55f, 0.45f, 1f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);

            head.Sprite.color = Time.time < head.FlashUntil ? hit : (mode == Mode.Exposed ? Color.Lerp(normal, hot, pulse) : normal);
            for (int i = 0; i < activeBody; i++) body[i].Sprite.color = Time.time < body[i].FlashUntil ? hit : normal;

            // La cola brilla mientras se la puede lastimar
            bool weak = mode != Mode.Exposed && mode != Mode.Intro && activeBody > minBodyLength;
            tail.Sprite.color = Time.time < tail.FlashUntil ? hit : (weak ? Color.Lerp(normal, hot, pulse * 0.7f) : normal);
        }

        private static Sprite WhiteSprite()
        {
            if (whiteSprite != null) return whiteSprite;

            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            // Pivote a la izquierda: la franja sale de la cabeza hacia delante
            whiteSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
            return whiteSprite;
        }
    }
}
