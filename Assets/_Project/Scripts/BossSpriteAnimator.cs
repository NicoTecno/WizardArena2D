using System.Collections;
using UnityEngine;
using Game.Levels;

/// <summary>
/// Reproduce las animaciones del Boss final directamente desde la hoja de sprites,
/// sin Animator Controller ni clips. Va en el MISMO GameObject que el SpriteRenderer del boss.
///
/// Requisitos:
///  - La hoja "boss_spritesheet.png" dentro de una carpeta Resources (por defecto Assets/Resources/Boss/),
///    importada como Sprite (Multiple) y cortada en celdas de 160x160.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BossSpriteAnimator : MonoBehaviour
{
    public enum Anim { Idle, CloseEye, Attack, Fall, Land, Recharge, Rise, HitAir, HitGround, SpikeSprout, SpikeHold, SpikeRetract, EyeOpen }

    [Header("Hoja de sprites")]
    [Tooltip("Ruta dentro de una carpeta Resources, SIN extension. Ej: Assets/Resources/Boss/boss_spritesheet.png -> Boss/boss_spritesheet")]
    [SerializeField] private string spriteSheetPath = "Boss/boss_spritesheet";

    [Header("Collider del cuerpo")]
    [Tooltip("Si esta activo, el CircleCollider2D sigue al cuerpo del boss en cada frame (baja con el cuando cae al suelo) y toma su radio solo.")]
    [SerializeField] private bool colliderFollowsBody = true;
    [SerializeField] private CircleCollider2D bodyCollider;

    [Header("Reproduccion")]
    [SerializeField] private float playbackSpeed = 1f;

    // ------------------------------------------------------------------ datos de la hoja (no tocar)
    private const int Columns = 12;
    private const int Rows = 20;
    private const int CellPx = 160;
    private const float BodyRadiusPx = 28f;
    private const int PhaseCount = 4;            // 0 = cian, 1 = magenta, 2 = amarilla, 3 = roja
    private const int FramesPerPhase = 48;       // cada fase ocupa 4 filas de la hoja
    private const int TransformStart = 192;      // transform_magenta, transform_yellow, transform_red
    private const int TransformFrames = 12;
    private const float TransformFps = 12f;
    private const int DeathStart = 228;
    private const int DeathFrames = 10;
    private const float DeathFps = 10f;

    private struct ClipDef
    {
        public int offset, count;
        public float fps;
        public bool loop;
        public bool reverse;   // true = se reproduce de atras para adelante
        public ClipDef(int offset, int count, float fps, bool loop, bool reverse = false)
        {
            this.offset = offset; this.count = count; this.fps = fps; this.loop = loop; this.reverse = reverse;
        }
    }

    // Mismo orden que el enum Anim
    private static readonly ClipDef[] Defs =
    {
        new ClipDef(0, 6, 8f, true),      // Idle: flota con el ojo abierto
        new ClipDef(6, 5, 12f, false),    // CloseEye: cierra el ojo
        new ClipDef(11, 8, 12f, true),    // Attack: ojo cerrado + efectos del ataque
        new ClipDef(19, 4, 10f, false),   // Fall: se apaga y cae
        new ClipDef(23, 4, 10f, false),   // Land: impacto, entreabre el ojo
        new ClipDef(27, 6, 6f, true),     // Recharge: recarga en el suelo
        new ClipDef(33, 6, 10f, false),   // Rise: recupera el color y se levanta
        new ClipDef(39, 3, 15f, false),   // HitAir: golpe flotando
        new ClipDef(42, 3, 15f, false),   // HitGround: golpe en el suelo
        // Fase 4 (roja): pinchos. Usan los mismos cuadros que Attack, pero separados
        new ClipDef(11, 4, 12f, false),        // SpikeSprout: le salen los pinchos (una sola vez)
        new ClipDef(14, 5, 12f, true),         // SpikeHold: pinchos afuera mientras gira
        new ClipDef(11, 8, 14f, false, true),  // SpikeRetract: guarda los pinchos (Attack al revés)
        new ClipDef(6, 5, 12f, false, true),   // EyeOpen: abre el ojo (CloseEye al revés)
    };

    // Centro del cuerpo de cada frame, en pixeles de la celda de 160x160 (X desde la izquierda, Y desde ARRIBA).
    // Una fila de la tabla = una fila de la hoja (12 frames).
    private static readonly float[] BodyX =
    {
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.6f, 79.2f, 80.6f, 80.0f, 79.4f, 80.8f, 79.4f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 81.2f, 80.0f, 80.0f, 81.2f, 80.0f, 80.0f, 0.0f, 0.0f, 0.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 81.2f, 80.0f, 80.0f, 81.2f, 80.0f, 80.0f, 0.0f, 0.0f, 0.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 81.2f, 80.0f, 80.0f, 81.2f, 80.0f, 80.0f, 0.0f, 0.0f, 0.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        80.0f, 80.0f, 80.0f, 81.2f, 80.0f, 80.0f, 81.2f, 80.0f, 80.0f, 0.0f, 0.0f, 0.0f,
        81.7f, 78.3f, 81.7f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        81.7f, 78.3f, 81.7f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        81.7f, 78.3f, 81.7f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f,
        82.0f, 78.0f, 80.8f, 79.2f, 80.8f, 80.0f, 80.0f, 80.0f, 80.0f, 80.0f, 0.0f, 0.0f,
    };

    private static readonly float[] BodyY =
    {
        69.0f, 66.5f, 66.5f, 69.0f, 71.4f, 71.4f, 66.4f, 63.6f, 61.0f, 59.0f, 58.0f, 59.0f,
        57.7f, 59.0f, 60.3f, 59.0f, 57.7f, 59.0f, 60.3f, 59.5f, 69.7f, 81.7f, 90.7f, 98.5f,
        83.2f, 94.9f, 93.3f, 93.3f, 92.8f, 92.8f, 93.3f, 93.7f, 93.7f, 93.3f, 88.7f, 80.5f,
        69.7f, 65.1f, 67.2f, 69.4f, 67.7f, 69.0f, 95.9f, 91.0f, 93.3f, 0.0f, 0.0f, 0.0f,
        69.0f, 66.5f, 66.5f, 69.0f, 71.4f, 71.4f, 66.4f, 63.6f, 61.0f, 59.0f, 58.0f, 62.6f,
        61.3f, 62.6f, 63.8f, 62.6f, 61.3f, 62.6f, 63.8f, 59.5f, 69.7f, 81.7f, 90.7f, 98.5f,
        83.2f, 94.9f, 93.3f, 93.3f, 92.8f, 92.8f, 93.3f, 93.7f, 93.7f, 93.3f, 88.7f, 80.5f,
        69.7f, 65.1f, 67.2f, 69.4f, 67.7f, 69.0f, 95.9f, 91.0f, 93.3f, 0.0f, 0.0f, 0.0f,
        69.0f, 66.5f, 66.5f, 69.0f, 71.4f, 71.4f, 66.4f, 63.6f, 61.0f, 59.0f, 58.0f, 61.0f,
        59.7f, 61.0f, 62.3f, 61.0f, 59.7f, 61.0f, 62.3f, 59.5f, 69.7f, 81.7f, 90.7f, 98.5f,
        83.2f, 94.9f, 93.3f, 93.3f, 92.8f, 92.8f, 93.3f, 93.7f, 93.7f, 93.3f, 88.7f, 80.5f,
        69.7f, 65.1f, 67.2f, 69.4f, 67.7f, 69.0f, 95.9f, 91.0f, 93.3f, 0.0f, 0.0f, 0.0f,
        69.0f, 66.5f, 66.5f, 69.0f, 71.4f, 71.4f, 66.4f, 63.6f, 61.0f, 59.0f, 58.0f, 61.3f,
        60.0f, 61.3f, 62.6f, 61.3f, 60.0f, 61.3f, 62.6f, 59.5f, 69.7f, 81.7f, 90.7f, 98.5f,
        83.2f, 94.9f, 93.3f, 93.3f, 92.8f, 92.8f, 93.3f, 93.7f, 93.7f, 93.3f, 88.7f, 80.5f,
        69.7f, 65.1f, 67.2f, 69.4f, 67.7f, 69.0f, 95.9f, 91.0f, 93.3f, 0.0f, 0.0f, 0.0f,
        93.3f, 93.3f, 92.2f, 88.7f, 82.5f, 72.3f, 64.6f, 63.1f, 65.1f, 66.7f, 67.7f, 69.0f,
        93.3f, 93.3f, 92.2f, 88.7f, 82.5f, 72.3f, 64.6f, 63.1f, 65.1f, 66.7f, 67.7f, 69.0f,
        93.3f, 93.3f, 92.2f, 88.7f, 82.5f, 72.3f, 64.6f, 63.1f, 65.1f, 66.7f, 67.7f, 69.0f,
        93.3f, 93.3f, 93.3f, 93.3f, 93.3f, 93.3f, 93.3f, 94.6f, 97.5f, 97.5f, 0.0f, 0.0f,
    };

    // ------------------------------------------------------------------ estado
    public int Phase { get; private set; }
    public Anim Current { get; private set; }
    public bool IsReady { get { return cells != null; } }

    private SpriteRenderer sr;
    private Sprite[] cells;                 // indice = fila * 12 + columna
    private int clipStart, clipCount;
    private float clipFps;
    private bool clipLoop;
    private bool clipReverse;
    private float elapsed;
    private int lastShown = -1;
    private bool special;                   // transformacion o muerte en curso
    private bool hasResume;
    private Anim resumeAfter;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (bodyCollider == null) bodyCollider = GetComponent<CircleCollider2D>();
        LoadSprites();

        if (cells != null && colliderFollowsBody && bodyCollider != null && cells[0] != null)
        {
            bodyCollider.radius = BodyRadiusPx / cells[0].pixelsPerUnit;
        }
    }

    private void LoadSprites()
    {
        // El nivel puede pedir otra hoja (mismo corte, otros colores)
        string path = LevelContext.SheetOrDefault(LevelContext.Data?.bossSpriteSheet, spriteSheetPath);
        Sprite[] all = Resources.LoadAll<Sprite>(path);
        if (all == null || all.Length == 0)
        {
            Debug.LogError("BossSpriteAnimator: no encontre sprites en Resources/" + path +
                           ". Revisa que la hoja este en Assets/Resources/Boss/ y que este cortada (Sprite Editor > Slice).");
            enabled = false;
            return;
        }

        cells = new Sprite[Columns * Rows];
        int placed = 0;
        foreach (Sprite s in all)
        {
            // Ubicamos cada sprite por su posicion en la hoja, asi no importan los nombres ni el orden.
            int col = Mathf.RoundToInt(s.rect.x / CellPx);
            int rowFromBottom = Mathf.RoundToInt(s.rect.y / CellPx);
            int row = Rows - 1 - rowFromBottom;
            int idx = row * Columns + col;
            if (col >= 0 && col < Columns && row >= 0 && row < Rows)
            {
                cells[idx] = s;
                placed++;
            }
        }

        if (placed < 226)
        {
            Debug.LogWarning("BossSpriteAnimator: solo encontre " + placed + " de 226 sprites. " +
                             "Revisa el corte en celdas de 160x160 y que Max Size de la textura sea 4096.");
        }
    }

    // ------------------------------------------------------------------ API publica

    /// <summary>Cambia el color/fase (0 = cian, 1 = magenta, 2 = amarilla, 3 = roja) sin cortar la animacion actual.</summary>
    public void SetPhase(int phase)
    {
        Phase = Mathf.Clamp(phase, 0, PhaseCount - 1);
        if (cells != null && !special && clipCount > 0)
        {
            clipStart = Phase * FramesPerPhase + Defs[(int)Current].offset;
            lastShown = -1;
            ShowFrame(CurrentFrame());
        }
    }

    /// <summary>Reproduce una animacion de la fase actual (las que tienen loop se repiten solas).</summary>
    public void Play(Anim anim)
    {
        if (cells == null) return;
        special = false;
        hasResume = false;
        Current = anim;
        ClipDef d = Defs[(int)anim];
        StartClip(Phase * FramesPerPhase + d.offset, d.count, d.fps, d.loop, d.reverse);
    }

    /// <summary>Duracion en segundos de una animacion (una pasada).</summary>
    public float GetDuration(Anim anim)
    {
        ClipDef d = Defs[(int)anim];
        return d.count / (d.fps * Mathf.Max(playbackSpeed, 0.01f));
    }

    /// <summary>Para usar con "yield return": reproduce y espera a que termine (una pasada).</summary>
    public IEnumerator PlayAndWait(Anim anim)
    {
        Play(anim);
        yield return new WaitForSeconds(GetDuration(anim));
    }

    /// <summary>Cambio de fase: desde el suelo, sin energia, hasta flotar con el color nuevo (toPhase = 1, 2 o 3).</summary>
    public IEnumerator PlayTransformAndWait(int toPhase)
    {
        if (cells == null) yield break;
        toPhase = Mathf.Clamp(toPhase, 1, PhaseCount - 1);
        special = true;
        hasResume = false;
        StartClip(TransformStart + (toPhase - 1) * TransformFrames, TransformFrames, TransformFps, false);
        yield return new WaitForSeconds(TransformFrames / (TransformFps * Mathf.Max(playbackSpeed, 0.01f)));
        Phase = toPhase;
        Play(Anim.Idle);
    }

    /// <summary>Derrota final: explosion y casco apagado. Deja el ultimo frame en pantalla.</summary>
    public IEnumerator PlayDeathAndWait()
    {
        if (cells == null) yield break;
        special = true;
        hasResume = false;
        StartClip(DeathStart, DeathFrames, DeathFps, false);
        yield return new WaitForSeconds(DeathFrames / (DeathFps * Mathf.Max(playbackSpeed, 0.01f)));
    }

    /// <summary>Reaccion al golpe (solo si esta flotando o recargando); despues vuelve a lo que estaba haciendo.</summary>
    public void PlayHit()
    {
        if (cells == null || special) return;
        if (Current == Anim.Recharge) PlayOverlay(Anim.HitGround, Anim.Recharge);
        else if (Current == Anim.Idle) PlayOverlay(Anim.HitAir, Anim.Idle);
    }

    // ------------------------------------------------------------------ interno
    private void PlayOverlay(Anim hit, Anim back)
    {
        Play(hit);
        hasResume = true;
        resumeAfter = back;
    }

    private void StartClip(int start, int count, float fps, bool loop, bool reverse = false)
    {
        clipReverse = reverse;
        clipStart = start;
        clipCount = count;
        clipFps = fps;
        clipLoop = loop;
        elapsed = 0f;
        lastShown = -1;
        ShowFrame(0);
    }

    private int CurrentFrame()
    {
        int f = Mathf.FloorToInt(elapsed * clipFps);
        if (clipLoop) return f % clipCount;
        return Mathf.Min(f, clipCount - 1);
    }

    private void Update()
    {
        if (cells == null || clipCount == 0) return;

        elapsed += Time.deltaTime * playbackSpeed;

        if (!clipLoop && hasResume && elapsed * clipFps >= clipCount)
        {
            hasResume = false;
            Play(resumeAfter);
            return;
        }

        int f = CurrentFrame();
        if (f != lastShown) ShowFrame(f);
    }

    private void ShowFrame(int k)
    {
        lastShown = k;
        int idx = clipStart + (clipReverse ? clipCount - 1 - k : k);
        if (idx < 0 || idx >= cells.Length) return;

        Sprite s = cells[idx];
        if (s == null) return;
        sr.sprite = s;

        if (colliderFollowsBody && bodyCollider != null)
        {
            // Offset del collider = centro del cuerpo de este frame respecto del pivote del sprite.
            float dx = BodyX[idx] - s.pivot.x;
            float dy = (CellPx - BodyY[idx]) - s.pivot.y;
            bodyCollider.offset = new Vector2(dx / s.pixelsPerUnit, dy / s.pixelsPerUnit);
        }
    }
}