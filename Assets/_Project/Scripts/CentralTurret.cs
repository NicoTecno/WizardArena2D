using System.Collections;
using UnityEngine;

public class CentralTurret : MonoBehaviour
{
    [Header("Referencias Visuales y Animaciones")]
    [SerializeField] private Animator hatchAnimator;
    [SerializeField] private Animator turretAnimator;
    [SerializeField] private GameObject turretVisualObject;
    [Tooltip("Objeto vacío que contiene los firePoints. Es lo único que rota por código.")]
    [SerializeField] private Transform rotatingWeaponsContainer;

    [Header("Nombres de estados del Animator (exactos)")]
    [SerializeField] private string hatchOpenState = "HatchOpen";
    [SerializeField] private string turretRiseState = "turret_rise_red";
    [SerializeField] private string turretSpinState = "turret_spin";

    [Header("Escotilla")]
    [Tooltip("Segundos que dura la animación de abrir / cerrar la escotilla")]
    [SerializeField] private float hatchAnimTime = 0.5f;

    [Header("Sincronía del giro dibujado")]
    [Tooltip("Duración en segundos del clip turret_spin con el Animator a velocidad 1")]
    [SerializeField] private float spinClipLength = 1f;
    [Tooltip("Grados de giro que cubre un loop del clip (4 brazos iguales = 90)")]
    [SerializeField] private float degreesPerSpinLoop = 90f;
    [Tooltip("Ajuste fino: >1 acelera el dibujo, <1 lo frena")]
    [SerializeField] private float spinSpeedFineTune = 1f;

    [Header("Referencias de Prefabs")]
    [SerializeField] private GameObject telegraphPrefab;
    [SerializeField] private GameObject laserPrefab;
    [SerializeField] private GameObject bulletPrefab;

    [Header("Puntos de Origen (4 Direcciones)")]
    [Tooltip("Tienen que ser HIJOS de rotatingWeaponsContainer")]
    [SerializeField] private Transform[] firePoints;

    [Header("Configuración de Rotación")]
    [SerializeField] private float rotationSpeed = 45f;
    [Tooltip("Marcalo para que los láseres giren en sentido contrario")]
    [SerializeField] private bool reverseLaserRotation = true;

    [Header("Configuración Disparo en Área (Onda Radial)")]
    [SerializeField] private int bulletsPerWave = 12;
    [SerializeField] private float offsetStep = 15f;
    [SerializeField] private float bulletFireInterval = 2.0f;

    private bool isRotating = false;
    private bool isShootingBullets = false;
    private bool turretShown = false;
    private bool spinAnimActive = false;
    private float currentAngleOffset = 0f;

    private GameObject[] activeLasers;
    private GameObject[] activeTelegraphs;
    private Coroutine bulletCoroutine;
    private Coroutine hatchCoroutine;

    private void Start()
    {
        if (rotatingWeaponsContainer == null)
            Debug.LogWarning("CentralTurret: falta asignar Rotating Weapons Container.", this);
        else
            ValidateFirePoints();

        // Estado inicial: torreta oculta y escotilla CERRADA (primer frame de la animación de abrir, congelado)
        if (turretVisualObject != null)
            turretVisualObject.SetActive(false);

        FreezeHatchClosed();
    }

    private void Update()
    {
        if (isRotating && rotatingWeaponsContainer != null)
        {
            float direction = reverseLaserRotation ? -1f : 1f;
            rotatingWeaponsContainer.Rotate(0f, 0f, rotationSpeed * direction * Time.deltaTime);
        }

        // Reaplica la velocidad para poder ajustarla en vivo desde el Inspector
        if (spinAnimActive)
            ApplySpinSpeed();
    }

    private void ValidateFirePoints()
    {
        if (firePoints == null) return;
        foreach (Transform p in firePoints)
        {
            if (p != null && !p.IsChildOf(rotatingWeaponsContainer))
                Debug.LogWarning($"CentralTurret: {p.name} no es hijo de {rotatingWeaponsContainer.name}, los láseres no van a girar.", this);
        }
    }

    private bool PlayState(Animator anim, string stateName)
    {
        if (anim == null) return false;

        int hash = Animator.StringToHash(stateName);
        if (!anim.HasState(0, hash))
        {
            Debug.LogWarning($"CentralTurret: el Animator '{anim.name}' no tiene un estado llamado '{stateName}'.", anim);
            return false;
        }

        anim.Play(hash, 0, 0f);
        return true;
    }

    // Deja la escotilla quieta en el primer frame de "HatchOpen" (= cerrada)
    private void FreezeHatchClosed()
    {
        if (hatchAnimator == null) return;

        int hash = Animator.StringToHash(hatchOpenState);
        if (!hatchAnimator.HasState(0, hash)) return;

        hatchAnimator.speed = 1f;
        hatchAnimator.Play(hash, 0, 0f);
        hatchAnimator.Update(0f);   // aplica la pose del frame 0 ahora mismo
        hatchAnimator.speed = 0f;   // y la congela
    }

    // Cierra la escotilla reproduciendo la animación de abrir al revés
    private IEnumerator CloseHatchRoutine()
    {
        if (hatchAnimator == null) yield break;

        int hash = Animator.StringToHash(hatchOpenState);
        if (!hatchAnimator.HasState(0, hash)) yield break;

        // El Animator no admite velocidad negativa: se recorre el clip del final al principio a mano
        hatchAnimator.speed = 0f;
        for (float t = 0f; t < hatchAnimTime; t += Time.deltaTime)
        {
            hatchAnimator.Play(hash, 0, 1f - t / hatchAnimTime);
            yield return null;
        }

        FreezeHatchClosed();
        hatchCoroutine = null;
    }

    // Sincroniza la velocidad del dibujo con la rotación real de los láseres
    private void ApplySpinSpeed()
    {
        if (turretAnimator == null) return;
        if (spinClipLength <= 0f || degreesPerSpinLoop <= 0f) return;

        float loopsPerSecond = Mathf.Abs(rotationSpeed) / degreesPerSpinLoop;
        turretAnimator.speed = loopsPerSecond * spinClipLength * spinSpeedFineTune;
    }

    private void PlaySpinAnimation()
    {
        if (turretAnimator == null) return;

        spinAnimActive = true;
        ApplySpinSpeed();
        PlayState(turretAnimator, turretSpinState);
    }

    // Muestra la torreta si nadie la mostró todavía (caso: no se usó la secuencia de subida)
    private void EnsureTurretVisible()
    {
        if (turretShown) return;
        turretShown = true;

        if (turretVisualObject != null)
            turretVisualObject.SetActive(true);

        PlaySpinAnimation();
    }

    // Abre la escotilla, sube la torreta y deja el giro dibujado andando.
    // NO activa la rotación de láseres ni las balas: eso lo decide quien la llama.
    public IEnumerator RaiseTurretRoutine()
    {
        turretShown = true; // evita que EnsureTurretVisible se adelante a la secuencia
        spinAnimActive = false;

        if (hatchCoroutine != null)
        {
            StopCoroutine(hatchCoroutine);
            hatchCoroutine = null;
        }

        if (turretVisualObject != null)
            turretVisualObject.SetActive(false);

        // 1. Abrir la escotilla
        if (hatchAnimator != null)
        {
            hatchAnimator.speed = 1f;
            if (PlayState(hatchAnimator, hatchOpenState))
                yield return new WaitForSeconds(hatchAnimTime);
        }

        // 2. Subida de la torreta
        if (turretVisualObject != null)
            turretVisualObject.SetActive(true);

        if (turretAnimator != null)
        {
            turretAnimator.speed = 1f;
            if (PlayState(turretAnimator, turretRiseState))
                yield return new WaitForSeconds(1.0f);

            // 3. Giro dibujado
            PlaySpinAnimation();
        }
    }

    public IEnumerator ActivatePhase3Sequence()
    {
        yield return StartCoroutine(RaiseTurretRoutine());

        SetRotation(true, rotationSpeed);
        StartShootingBullets();
    }

    public IEnumerator ShowTelegraphsRoutine(float duration)
    {
        ClearTelegraphs();

        if (firePoints != null && firePoints.Length > 0)
        {
            activeTelegraphs = new GameObject[firePoints.Length];
            for (int i = 0; i < firePoints.Length; i++)
            {
                Transform point = firePoints[i];
                if (point != null && telegraphPrefab != null)
                {
                    activeTelegraphs[i] = Instantiate(telegraphPrefab, point.position, point.rotation, point);
                }
            }
        }

        yield return new WaitForSeconds(duration);
        ClearTelegraphs();
    }

    public void SpawnLasers()
    {
        EnsureTurretVisible();
        ClearLasers();

        if (firePoints != null && firePoints.Length > 0)
        {
            activeLasers = new GameObject[firePoints.Length];
            for (int i = 0; i < firePoints.Length; i++)
            {
                Transform point = firePoints[i];
                if (point != null && laserPrefab != null)
                {
                    activeLasers[i] = Instantiate(laserPrefab, point.position, point.rotation, point);
                }
            }
        }
    }

    public void SetRotation(bool state, float speed = 0f)
    {
        isRotating = state;
        if (speed != 0f) rotationSpeed = speed;

        if (state) EnsureTurretVisible();
    }

    public void FireRadialWave()
    {
        if (bulletPrefab == null) return;

        float angleStep = 360f / bulletsPerWave;

        for (int i = 0; i < bulletsPerWave; i++)
        {
            float angle = (i * angleStep) + currentAngleOffset;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);

            Instantiate(bulletPrefab, transform.position, rotation);
        }

        currentAngleOffset = (currentAngleOffset + offsetStep) % 360f;
    }

    public void StartShootingBullets(float interval = 0f)
    {
        EnsureTurretVisible();

        if (interval > 0f) bulletFireInterval = interval;

        if (bulletCoroutine != null) StopCoroutine(bulletCoroutine);
        isShootingBullets = true;
        bulletCoroutine = StartCoroutine(ShootBulletsRoutine());
    }

    public void StopShootingBullets()
    {
        isShootingBullets = false;
        if (bulletCoroutine != null)
        {
            StopCoroutine(bulletCoroutine);
            bulletCoroutine = null;
        }
    }

    private IEnumerator ShootBulletsRoutine()
    {
        while (isShootingBullets)
        {
            FireRadialWave();
            yield return new WaitForSeconds(bulletFireInterval);
        }
    }

    public void ClearLasers()
    {
        if (activeLasers != null)
        {
            for (int i = 0; i < activeLasers.Length; i++)
            {
                if (activeLasers[i] != null) Destroy(activeLasers[i]);
            }
            activeLasers = null;
        }
    }

    public void ClearTelegraphs()
    {
        if (activeTelegraphs != null)
        {
            for (int i = 0; i < activeTelegraphs.Length; i++)
            {
                if (activeTelegraphs[i] != null) Destroy(activeTelegraphs[i]);
            }
            activeTelegraphs = null;
        }
    }

    public void DeactivateAll()
    {
        SetRotation(false);
        StopShootingBullets();
        ClearLasers();
        ClearTelegraphs();
        turretShown = false;
        spinAnimActive = false;
        if (turretAnimator != null) turretAnimator.speed = 1f;
        if (turretVisualObject != null)
            turretVisualObject.SetActive(false);

        // La escotilla vuelve a cerrarse
        if (gameObject.activeInHierarchy)
        {
            if (hatchCoroutine != null) StopCoroutine(hatchCoroutine);
            hatchCoroutine = StartCoroutine(CloseHatchRoutine());
        }
    }
}