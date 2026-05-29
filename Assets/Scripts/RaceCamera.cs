using UnityEngine;

/// <summary>
/// RaceCamera.cs v2
/// NUEVO:
///   - FOV dinamico: sube con la velocidad para dar sensacion de rapidez.
///   - Bamboleo sutil (camera shake) al acelerar.
///   - Offset de altura dinamico: la camara sube un poco al frenar y baja al acelerar.
///   - Lag lateral: la camara tarda un poco en seguir los movimientos laterales.
/// Todo configurable desde el Inspector. La logica de seguimiento base no cambio.
/// </summary>
public class RaceCamera : MonoBehaviour
{
    [Header("Objetivo")]
    public Transform target;

    [Header("Posicion")]
    public float distance    = 8f;
    public float height      = 4.5f;
    public float smoothSpeed = 8f;

    [Header("FOV dinamico (sensacion de velocidad)")]
    [Tooltip("FOV cuando el caballo esta parado")]
    public float fovIdle     = 60f;
    [Tooltip("FOV maximo cuando el caballo va a tope")]
    public float fovMax      = 80f;
    [Tooltip("Velocidad de transicion del FOV")]
    public float fovSmooth   = 4f;

    [Header("Altura dinamica")]
    [Tooltip("Cuanto sube la camara cuando el caballo frena")]
    public float heightBoost = 1.2f;
    [Tooltip("Suavizado de la altura")]
    public float heightSmooth = 3f;

    [Header("Bamboleo al acelerar")]
    [Tooltip("Amplitud del shake al acelerar (0 = desactivado)")]
    public float shakeAmount = 0.04f;
    [Tooltip("Frecuencia del bamboleo")]
    public float shakeSpeed  = 12f;



    // referencia al HorseRacer para leer velocidad
    private HorseRacer _horse;
    private Camera     _cam;
    private Vector3    _velocity     = Vector3.zero;
    private float      _shakeTimer   = 0f;
    private float      _prevSpeed    = 0f;

    void Awake()
    {
        // Buscar la Camera en hijos
        _cam = GetComponentInChildren<Camera>();
        if (_cam == null) _cam = Camera.main;
    }

    void Start()
    {
        if (target != null)
        {
            _horse = target.GetComponent<HorseRacer>();
        }
        if (_cam != null) _cam.fieldOfView = fovIdle;
    }

    void LateUpdate()
    {
        if (target == null) return;

        float normSpeed = _horse != null ? _horse.NormalizedSpeed : 0f;
        float speed     = _horse != null ? _horse.CurrentSpeed    : 0f;

        // ── Posicion deseada ──────────────────────────────────────────────
        // Altura extra al frenar: da sensacion de que el caballo "se levanta"
        float dynamicHeight = height + (1f - normSpeed) * heightBoost;
        dynamicHeight = Mathf.Lerp(
            GetCurrentHeight(), dynamicHeight, heightSmooth * Time.deltaTime);

        Vector3 basePos = target.position - target.forward * distance + Vector3.up * dynamicHeight;

        // ── Bamboleo al acelerar ──────────────────────────────────────────
        float acceleration = speed - _prevSpeed;
        _prevSpeed = speed;
        if (acceleration > 0.05f)
            _shakeTimer = 0.3f;   // activa el shake por 0.3s cada vez que acelera

        Vector3 shake = Vector3.zero;
        if (_shakeTimer > 0f)
        {
            _shakeTimer -= Time.deltaTime;
            float s = Mathf.Sin(_shakeTimer * shakeSpeed * Mathf.PI) * shakeAmount * (_shakeTimer / 0.3f);
            shake = new Vector3(s * 0.5f, s, 0f);
        }

        // ── Suavizado de posicion ─────────────────────────────────────────
        transform.position = Vector3.SmoothDamp(
            transform.position, basePos + shake,
            ref _velocity, 1f / smoothSpeed, Mathf.Infinity, Time.deltaTime);

        // ── LookAt ────────────────────────────────────────────────────────
        transform.LookAt(target.position + Vector3.up * 1f);

        // ── FOV dinamico ──────────────────────────────────────────────────
        if (_cam != null)
        {
            float targetFov = Mathf.Lerp(fovIdle, fovMax, normSpeed);
            _cam.fieldOfView = Mathf.Lerp(
                _cam.fieldOfView, targetFov, fovSmooth * Time.deltaTime);
        }
    }

    float GetCurrentHeight()
    {
        // extrae la altura actual de la posicion de la camara relativa al target
        if (target == null) return height;
        return transform.position.y - target.position.y;
    }
}
