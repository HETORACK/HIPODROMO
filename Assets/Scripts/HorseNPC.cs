using UnityEngine;

/// <summary>
/// HorseNPC.cs v3 — Caballo NPC.
///
/// CAMBIOS vs v2:
///   - DisableCreatureMoverComponents(): igual que HorseRacer, desactiva CreatureMover
///     y MovePlayerInput del prefab ithappy para que no interfieran.
///   - Animator buscado en hijos si no está en el mismo GameObject.
///   - applyRootMotion = false forzado igual que HorseRacer.
///   - Pista oval: no tiene lógica de fin de pista.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class HorseNPC : MonoBehaviour
{
    [Header("Velocidad")]
    public float maxSpeed         = 15f;
    public float accelerationTime = 8f;

    [Header("Carril")]
    public float laneLeft  = -4f;
    public float laneRight =  4f;
    public float lateralSmoothSpeed = 3f;

    [Header("Animaciones")]
    [Tooltip("Velocidad (m/s) donde empieza walk. Por debajo = idle.")]
    public float walkStartSpeed = 0.5f;
    [Tooltip("Velocidad (m/s) donde se ve run completo.")]
    public float runFullSpeed   = 8f;

    [Header("Colisiones")]
    public float obstacleSpeedLoss       = 4f;
    public float horseCollisionSpeedLoss = 5f;

    // ── Internos ─────────────────────────────────────────────────────────────
    private CharacterController _controller;
    private Animator            _animator;

    private float _currentSpeed     = 0f;
    private float _targetSpeed      = -1f;   // -1 = modo autónomo
    private float _verticalVelocity = 0f;
    private float _targetX;
    private bool  _serverControlled = false;

    private const float FallenRecoveryTime = 2f;
    private const float Gravity            = -18f;

    private static readonly int ParamVert  = Animator.StringToHash("Vert");
    private static readonly int ParamState = Animator.StringToHash("State");

    public float CurrentSpeed    => _currentSpeed;
    public float NormalizedSpeed => maxSpeed > 0 ? _currentSpeed / maxSpeed : 0f;

    // ════════════════════════════════════════════════════════════════════════
    void Awake()
    {
        _controller = GetComponent<CharacterController>();

        // ── FIX ANIMACIONES ──────────────────────────────────────────────
        // El prefab ithappy tiene el Animator en el hijo "Horse_001",
        // no en el raíz. Lo buscamos en hijos si no está aquí.
        _animator = GetComponent<Animator>();
        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();

        if (_animator != null)
        {
            // CRÍTICO: root motion = false para que no pelee con CharacterController.
            _animator.applyRootMotion = false;
        }

        // Desactivar scripts del paquete ithappy que interferirían.
        DisableCreatureMoverComponents();

        _targetX = transform.position.x;

        _controller.center          = new Vector3(0f, 1f, 0f);
        _controller.radius          = 0.5f;
        _controller.height          = 2f;
        _controller.skinWidth       = 0.08f;
        _controller.minMoveDistance = 0.001f;
        _controller.slopeLimit      = 45f;
        _controller.stepOffset      = 0.3f;
    }

    void DisableCreatureMoverComponents()
    {
        foreach (var mono in GetComponentsInChildren<MonoBehaviour>(true))
        {
            string typeName = mono.GetType().Name;
            if (typeName == "CreatureMover" || typeName == "MovePlayerInput")
            {
                mono.enabled = false;
                Debug.Log($"[HorseNPC] Desactivado {typeName} en {mono.gameObject.name}");
            }
        }
    }

    void Update()
    {
        HandleSpeed();
        HandleGravity();
        HandleLateral();
        ApplyMovement();
        UpdateAnimator();
    }

    // ════════════════════════════════════════════════════════════════════════
    // VELOCIDAD
    // ════════════════════════════════════════════════════════════════════════
    void HandleSpeed()
    {
        float target = _serverControlled ? _targetSpeed : maxSpeed;

        if (_currentSpeed < target)
        {
            _currentSpeed += (maxSpeed / accelerationTime) * Time.deltaTime;
            _currentSpeed  = Mathf.Min(_currentSpeed, target);
        }
        else if (_currentSpeed > target)
        {
            _currentSpeed -= 10f * Time.deltaTime;
            _currentSpeed  = Mathf.Max(_currentSpeed, target);
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // GRAVEDAD
    // ════════════════════════════════════════════════════════════════════════
    void HandleGravity()
    {
        if (_controller.isGrounded)
        {
            if (_verticalVelocity < 0f) _verticalVelocity = -4f;
        }
        else
        {
            _verticalVelocity += Gravity * Time.deltaTime;
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // MOVIMIENTO LATERAL
    // ════════════════════════════════════════════════════════════════════════
    void HandleLateral()
    {
        float newX = Mathf.MoveTowards(transform.position.x, _targetX, lateralSmoothSpeed * Time.deltaTime);
        newX = Mathf.Clamp(newX, laneLeft, laneRight);
        _controller.Move(new Vector3(newX - transform.position.x, 0f, 0f));
    }

    void ApplyMovement()
    {
        _controller.Move(
            transform.forward * _currentSpeed * Time.deltaTime +
            Vector3.up        * _verticalVelocity * Time.deltaTime
        );
    }

    // ════════════════════════════════════════════════════════════════════════
    // ANIMACIONES
    // ════════════════════════════════════════════════════════════════════════
    void UpdateAnimator()
    {
        if (_animator == null) return;

        float speed = _currentSpeed;
        float vert;
        if (speed <= walkStartSpeed)
            vert = 0f;
        else
            vert = Mathf.Clamp01((speed - walkStartSpeed) / Mathf.Max(runFullSpeed - walkStartSpeed, 0.1f));

        _animator.SetFloat(ParamVert,  vert);
        _animator.SetFloat(ParamState, vert > 0.05f ? 1f : 0f);
    }



    // ════════════════════════════════════════════════════════════════════════
    // COLISIONES
    // ════════════════════════════════════════════════════════════════════════
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.gameObject.CompareTag("Obstacle"))
            _currentSpeed = Mathf.Max(_currentSpeed - obstacleSpeedLoss, 0f);
        else if (hit.gameObject.CompareTag("Horse"))
            _currentSpeed = Mathf.Max(_currentSpeed - horseCollisionSpeedLoss, 0f);
    }

    // ════════════════════════════════════════════════════════════════════════
    // API PÚBLICA (para ConexionServidor)
    // ════════════════════════════════════════════════════════════════════════
    public void SetTargetSpeed(float speed)
    {
        _serverControlled = true;
        _targetSpeed = Mathf.Clamp(speed, 0f, maxSpeed);
    }

    public void SetLateralPosition(float x)
    {
        _targetX = Mathf.Clamp(x, laneLeft, laneRight);
    }

    public void ResetHorse()
    {
        _currentSpeed = 0f; _targetSpeed = -1f; _serverControlled = false;
        _verticalVelocity = 0f;
        _targetX = transform.position.x;
    }
}
