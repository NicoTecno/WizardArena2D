using System.Collections;
using UnityEngine;
using Game.Levels;

/// <summary>
/// Animación de los lanzamisiles del boss (hoja "boss_cyan_battery"), para la fase 1.
/// Va en el MISMO GameObject que el BossSpriteAnimator (el BossController lo agrega solo si falta).
///
/// Mientras dura la animación, este script toma el control del dibujo y pausa al BossSpriteAnimator;
/// al terminar de cerrar los lanzadores se lo devuelve.
///
/// Hoja: dentro de una carpeta Resources (por defecto Assets/Resources/Boss/boss_cyan_battery.png),
/// cortada en celdas en el Sprite Editor. Los cuadros se ordenan solos (fila de arriba, izquierda a derecha).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class BossMissileBattery : MonoBehaviour
{
    [Header("Hoja (dentro de Resources, sin extensión)")]
    [SerializeField] private string sheetPath = "Boss/boss_cyan_battery";
    [SerializeField] private float fps = 12f;

    [Header("Rangos de cuadros (el primero es el 0)")]
    [Tooltip("Del 0 a este: se abren los lanzadores. Termina con los misiles cargados.")]
    [SerializeField] private int openEnd = 11;
    [Tooltip("Cuadros del disparo (las luces se apagan y salen chispas)")]
    [SerializeField] private int fireStart = 12;
    [SerializeField] private int fireEnd = 19;
    [Tooltip("Cuadros del cierre de los lanzadores")]
    [SerializeField] private int closeStart = 20;
    [SerializeField] private int closeEnd = 26;

    private SpriteRenderer sr;
    private BossSpriteAnimator bossAnimator;
    private Sprite[] frames;
    private bool controlling;

    public bool IsReady { get { return frames != null && frames.Length > 0; } }

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        bossAnimator = GetComponent(typeof(BossSpriteAnimator)) as BossSpriteAnimator;
        LoadFrames();
    }

    private void LoadFrames()
    {
        string path = LevelContext.SheetOrDefault(LevelContext.Data?.bossBatterySheet, sheetPath);
        Sprite[] all = Resources.LoadAll<Sprite>(path);
        if (all == null || all.Length == 0)
        {
            Debug.LogWarning("BossMissileBattery: no encontré sprites en Resources/" + path +
                             ". Movela a Assets/Resources/Boss/ (dentro de Unity) y revisá que esté cortada.");
            return;
        }

        System.Array.Sort(all, (a, b) =>
        {
            int rowA = Mathf.RoundToInt(a.rect.y / a.rect.height);
            int rowB = Mathf.RoundToInt(b.rect.y / b.rect.height);
            if (rowA != rowB) return rowB.CompareTo(rowA);
            return a.rect.x.CompareTo(b.rect.x);
        });
        frames = all;
    }

    // ------------------------------------------------------------------ API (se usa con "yield return StartCoroutine(...)")

    /// <summary>Se abren los lanzadores y quedan cargados.</summary>
    public IEnumerator OpenAndWait()
    {
        if (!IsReady) yield break;
        TakeControl();
        yield return StartCoroutine(PlayRange(0, openEnd));
    }

    /// <summary>
    /// Disparo de una tanda. reload = true: al terminar vuelven a quedar cargados (para la tanda siguiente).
    /// reload = false: quedan vacíos (es la última tanda).
    /// </summary>
    public IEnumerator FireRoutine(bool reload)
    {
        if (!IsReady || !controlling) yield break;
        yield return StartCoroutine(PlayRange(fireStart, fireEnd));
        if (reload) Show(openEnd);
    }

    /// <summary>Se cierran los lanzadores y el control vuelve al BossSpriteAnimator.</summary>
    public IEnumerator CloseAndWait()
    {
        if (!IsReady || !controlling) yield break;
        yield return StartCoroutine(PlayRange(closeStart, closeEnd));
        ReleaseControl();
    }

    /// <summary>Corta todo y devuelve el control (por ejemplo cuando el boss muere).</summary>
    public void Abort()
    {
        StopAllCoroutines();
        ReleaseControl();
    }

    // ------------------------------------------------------------------ interno

    private void TakeControl()
    {
        controlling = true;
        if (bossAnimator != null) bossAnimator.enabled = false;
    }

    private void ReleaseControl()
    {
        controlling = false;
        if (bossAnimator != null) bossAnimator.enabled = true;
    }

    private IEnumerator PlayRange(int from, int to)
    {
        int max = frames.Length - 1;
        from = Mathf.Clamp(from, 0, max);
        to = Mathf.Clamp(to, 0, max);

        int step = (to >= from) ? 1 : -1;
        float frameTime = 1f / Mathf.Max(fps, 0.01f);

        int i = from;
        while (true)
        {
            Show(i);
            yield return new WaitForSeconds(frameTime);
            if (i == to) yield break;
            i += step;
        }
    }

    private void Show(int index)
    {
        if (!IsReady) return;
        sr.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
    }
}
