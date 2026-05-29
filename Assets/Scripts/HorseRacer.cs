using UnityEngine;
using UnityEngine.InputSystem;/// <summary>
/// HorseRacer.cs v5
/// NUEVO: giro visual del modelo, lean lateral, sin tocar lógica existente.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class HorseRacer : MonoBehaviour
{
    [Header("Velocidad")]
    public float maxSpeed          = 15f;
    public float accelerationTime  = 8f;
    public float brakeForce        = 20f;

    [Header("Giro Libre")]
    [Tooltip("Grados por segundo al girar a los lados")]
    public float turnSpeed = 120f;

    [Header("Salto")]
    public float jumpHeight = 2f;

    [Header("Giro e inclinacion del modelo")]
    [Tooltip("Grados maximos de giro horizontal al moverse a los lados")]
    public float maxTurnAngle = 35f;
    [Tooltip("Grados maximos de inclinacion lateral")]
    public float maxLeanAngle = 30f;
    [Tooltip("Velocidad de suavizado del lean (mayor = mas rapido)")]
    public float leanSmooth   = 8f;

    [Header("Animaciones")]
    public float walkStartSpeed = 0.5f;
    public float runFullSpeed   = 8f;

    [Header("Colisiones")]
    public float obstacleSpeedLoss       = 4f;
    public float horseCollisionSpeedLoss = 5f;

    [Header("Camara")]
    public RaceCamera raceCamera;



    // internos
    private CharacterController _controller;
    private Animator            _animator;
    private Transform           _model;

    private float _currentSpeed   = 0f;
    private float _verticalVelocity = 0f;
    private float _currentLateral = 0f;



    private const float Gravity = -18f;
    private static readonly int ParamVert  = Animator.StringToHash("Vert");
    private static readonly int ParamState = Animator.StringToHash("State");


    public float CurrentSpeed    => _currentSpeed;
    public float NormalizedSpeed => maxSpeed > 0 ? _currentSpeed / maxSpeed : 0f;

    void Awake()
    {
        // HorseRaceUI.Init(); // Comentado para evitar el error con el Input System
        
        _controller = GetComponent<CharacterController>();

        _animator = GetComponent<Animator>();
        if (_animator == null) _animator = GetComponentInChildren<Animator>();
        if (_animator != null) _animator.applyRootMotion = false;

        // modelo visual = primer hijo (prefab ithappy tiene el mesh como hijo)
        _model = transform.childCount > 0 ? transform.GetChild(0) : transform;

        DisableCreatureMoverComponents();

        _controller.center = new Vector3(0f, 0.8f, 0f);
        _controller.radius = 0.4f; _controller.height = 1.6f;
        _controller.skinWidth = 0.08f; _controller.minMoveDistance = 0.001f;
        _controller.slopeLimit = 45f; _controller.stepOffset = 0.3f;
    }

    void DisableCreatureMoverComponents()
    {
        foreach (var mono in GetComponentsInChildren<MonoBehaviour>(true))
        {
            string t = mono.GetType().Name;
            if (t == "CreatureMover" || t == "MovePlayerInput")
            {
                mono.enabled = false;
                Debug.Log($"[HorseRacer] Desactivado {t}");
            }
        }
    }

    void Update()
    {
        HandleAcceleration();
        HandleJump();
        HandleLateralMovement();
        ApplyMovement();
        UpdateLean();
        UpdateAnimator();
    }

    void HandleAcceleration()
    {
        bool accelerating = false;
        bool braking = false;
        if (Keyboard.current != null)
        {
            accelerating = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
            braking = Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed;
        }

        if (accelerating && !braking)
        {
            _currentSpeed += (maxSpeed / accelerationTime) * Time.deltaTime;
            _currentSpeed = Mathf.Min(_currentSpeed, maxSpeed);
        }
        else if (braking)
        {
            _currentSpeed -= brakeForce * Time.deltaTime;
            _currentSpeed = Mathf.Max(_currentSpeed, 0f);
        }
        else // Frena naturalmente al soltar las teclas
        {
            _currentSpeed -= (brakeForce / 2f) * Time.deltaTime;
            _currentSpeed = Mathf.Max(_currentSpeed, 0f);
        }
    }

    void HandleJump()
    {
        if (_controller.isGrounded)
        {
            if (_verticalVelocity < 0f) _verticalVelocity = -4f;
            
            bool jump = false;
            if (Keyboard.current != null)
                jump = Keyboard.current.spaceKey.wasPressedThisFrame;

            if (jump)
                _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(Gravity) * jumpHeight);
        }
        else
        {
            _verticalVelocity += Gravity * Time.deltaTime;
        }
    }

    void HandleLateralMovement()
    {
        float h = 0f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) h += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) h -= 1f;
        }
        
        _currentLateral = Mathf.Lerp(_currentLateral, h, leanSmooth * Time.deltaTime);

        // Rotar el caballo en 3D libremente (incluso si esta quieto)
        transform.Rotate(0f, h * turnSpeed * Time.deltaTime, 0f);
    }

    void ApplyMovement()
    {
        _controller.Move(
            transform.forward * _currentSpeed * Time.deltaTime +
            Vector3.up * _verticalVelocity * Time.deltaTime);
    }

    // giro visual: solo rota el modelo hijo, el CharacterController no cambia
    void UpdateLean()
    {
        float targetYaw  =  _currentLateral * maxTurnAngle;
        float targetRoll = -_currentLateral * maxLeanAngle;
        Quaternion target = Quaternion.Euler(0f, targetYaw, targetRoll);
        _model.localRotation = Quaternion.Slerp(
            _model.localRotation, target, leanSmooth * Time.deltaTime);
    }

    void UpdateAnimator()
    {
        if (_animator == null) return;
        float speed = _currentSpeed;
        float vert = speed <= walkStartSpeed ? 0f :
            Mathf.Clamp01((speed - walkStartSpeed) /
                Mathf.Max(runFullSpeed - walkStartSpeed, 0.1f));
        _animator.SetFloat(ParamVert,  vert);
        _animator.SetFloat(ParamState, vert > 0.05f ? 1f : 0f);
    }



    public void ResetHorse()
    {
        _currentSpeed = 0f; _verticalVelocity = 0f; _currentLateral = 0f;
        if (_model != null) _model.localRotation = Quaternion.identity;
    }
}
