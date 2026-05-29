using UnityEngine;

[RequireComponent(typeof(CaballoIA))]
public class CuerpoCaballo : MonoBehaviour

{
    [Header("Referencias")]
    private CaballoIA cerebro;
    
    [Header("Configuración de Visión")]
    public LayerMask capaParedes;
    public LayerMask capaObstaculos;
    public LayerMask capaRivales;
    public LayerMask capaZanahorias;
    private float[] angulosRayos = { -60f, -30f, 0f, 30f, 60f };
    public float distanciaVisionMax = 20f;
    public float alturaOjos = 0.8f; 
    public float inclinacionOjosAbajo = 5f;

    [Header("Estado Interno")]
    public float energiaMaxima = 100f;
    public float energiaActual = 100f;

    [Header("Navegación")]
    public Transform siguienteWaypoint; // El punto al que debe dirigirse

    [Header("Movimiento (Salidas)")]
    public float velocidadMax = 10f;
    public float tiempoAceleracion = 5f; // Tiempo que tarda en llegar a la velocidad máxima
    public float velocidadGiro = 100f;
    public float fuerzaSalto = 5f;
    private CharacterController cc; // O el componente que uses para moverlo
    private float velocidadActual = 0f;
    private float velocidadVertical = 0f;
    private float gravedad = -15f; // Un poco pesada para que el caballo caiga rápido

    [Header("Inclinación visual (Lean)")]
    public float maxTurnAngle = 15f; // Reducido para que la IA no se voltee exageradamente
    public float maxLeanAngle = 15f; // Reducido por la misma razón
    public float leanSmooth = 8f;

    [Header("Animaciones")]
    public float walkStartSpeed = 0.5f;
    public float runFullSpeed = 8f;

    private Animator _animator;
    private Transform _model;
    private float _currentLateral = 0f;
    private static readonly int ParamVert = Animator.StringToHash("Vert");
    private static readonly int ParamState = Animator.StringToHash("State");

    void Start()
    {
        cerebro = GetComponent<CaballoIA>();
        cc = GetComponent<CharacterController>();

        _animator = GetComponent<Animator>();
        if (_animator == null) _animator = GetComponentInChildren<Animator>();
        if (_animator != null) _animator.applyRootMotion = false;

        _model = transform.childCount > 0 ? transform.GetChild(0) : transform;

        DisableCreatureMoverComponents();
    }

    void DisableCreatureMoverComponents()
    {
        foreach (var mono in GetComponentsInChildren<MonoBehaviour>(true))
        {
            string t = mono.GetType().Name;
            if (t == "CreatureMover" || t == "MovePlayerInput")
            {
                mono.enabled = false;
                Debug.Log($"[CuerpoCaballo] Desactivado {t}");
            }
        }
    }

    void Update()
    {
        // 1. Recolectar los 23 sensores
        float[] sensores = RecolectarSensores();

        // 2. Pensar (Llamamos a tu script de la Red Neuronal)
        float[] decision = cerebro.Pensar(sensores);

        // 3. Actuar (decision[0]=Acelerar, decision[1]=Girar, decision[2]=Saltar)
        Actuar(decision);

        // 4. Actualizar visuales (Lean y Animaciones)
        UpdateLean();
        UpdateAnimator();
    }

    private float[] RecolectarSensores()
    {
        float[] s = new float[23];
        int indice = 0;

        // Usamos la nueva variable 'alturaOjos'
        Vector3 posicionOjos = transform.position + new Vector3(0, alturaOjos, 0);

        // --- 1. VISIÓN (15 Sensores: 5 rayos x 3 datos) ---
        for (int i = 0; i < 5; i++)
        {
            // Le añadimos la inclinación en el eje X para que mire un poquito hacia el suelo
            Vector3 direccionRayo = Quaternion.Euler(inclinacionOjosAbajo, angulosRayos[i], 0) * transform.forward;
            RaycastHit hit;

            // DIBUJAMOS EL LÁSER PARA DEPURAR
            Debug.DrawRay(posicionOjos, direccionRayo * distanciaVisionMax, Color.red);

            // --- DETECTOR DE FANTASMAS ---
            if (i == 2) // Solo revisamos el rayo central (el de enfrente) para no saturar la consola
            {
                if (Physics.Raycast(posicionOjos, direccionRayo, out hit, distanciaVisionMax, capaObstaculos))
                {
                    Debug.Log("🐎 El caballo quiere saltar porque vio: " + hit.collider.gameObject.name);
                }
            }
            // -----------------------------
            // --- DETECTOR DE FANTASMAS ---
            if (i == 2) 
            {
                if (Physics.Raycast(posicionOjos, direccionRayo, out hit, distanciaVisionMax, capaObstaculos))
                {
                    float numeroParaCerebro = hit.distance / distanciaVisionMax;
                    Debug.Log($"🐎 Vio: {hit.collider.name} | Distancia real: {hit.distance}m | Número mandado al cerebro: {numeroParaCerebro}");
                }
            }
            // -----------------------------

            // Sensor A: Pared
            if (Physics.Raycast(posicionOjos, direccionRayo, out hit, distanciaVisionMax, capaParedes))
                s[indice++] = hit.distance / distanciaVisionMax;
            else s[indice++] = 1f; 

            // Sensor B y C: Obstáculos
            if (Physics.Raycast(posicionOjos, direccionRayo, out hit, distanciaVisionMax, capaObstaculos))
            {
                s[indice++] = hit.distance / distanciaVisionMax;
                s[indice++] = hit.collider.bounds.size.y; 
            }
            else
            {
                s[indice++] = 1f; 
                s[indice++] = 0f; 
            }
        }

        // --- 2. ESTADO INTERNO (1 Sensor) ---
        s[indice++] = energiaActual / energiaMaxima;

        // --- 3. NAVEGACIÓN (2 Sensores) ---
        if (siguienteWaypoint != null)
        {
            Vector3 dirAlWaypoint = siguienteWaypoint.position - transform.position;
            s[indice++] = Vector3.SignedAngle(transform.forward, dirAlWaypoint, Vector3.up) / 180f; 
            s[indice++] = dirAlWaypoint.magnitude / distanciaVisionMax; 
        }
        else { s[indice++] = 0f; s[indice++] = 1f; }

        // --- 4. OBJETIVOS / ZANAHORIAS (2 Sensores) ---
        Transform zanahoriaMasCercana = BuscarMasCercano(capaZanahorias);
        if (zanahoriaMasCercana != null)
        {
            Vector3 dirZanahoria = zanahoriaMasCercana.position - transform.position;
            s[indice++] = Vector3.SignedAngle(transform.forward, dirZanahoria, Vector3.up) / 180f;
            s[indice++] = dirZanahoria.magnitude / distanciaVisionMax;
        }
        else { s[indice++] = 0f; s[indice++] = 1f; }

        // --- 5. SOCIAL / RIVALES (3 Sensores: Izq, Centro, Der) ---
        s[indice++] = DistanciaRivalEnZona(-60f, -20f); // Izquierda
        s[indice++] = DistanciaRivalEnZona(-20f, 20f);  // Centro
        s[indice++] = DistanciaRivalEnZona(20f, 60f);   // Derecha

        return s;
    }

    private void Actuar(float[] decision)
    {
        if (cc == null) return;

        // --- MOVIMIENTO HORIZONTAL ---
        // decision[0]: Acelerar o Frenar (-1 a 1)
        float aceleracion = decision[0];
        velocidadActual += aceleracion * Time.deltaTime * (velocidadMax / Mathf.Max(0.1f, tiempoAceleracion));
        velocidadActual = Mathf.Clamp(velocidadActual, 0, velocidadMax);

        // decision[1]: Girar (-1 a 1)
        float giro = decision[1];
        transform.Rotate(0, giro * velocidadGiro * Time.deltaTime, 0);

        _currentLateral = Mathf.Lerp(_currentLateral, giro, leanSmooth * Time.deltaTime);

        // --- LÓGICA VERTICAL Y GRAVEDAD ---
        if (cc.isGrounded)
        {
            // Si toca el suelo, reiniciamos la velocidad vertical suavemente hacia abajo
            if (velocidadVertical < 0.0f)
            {
                velocidadVertical = -2f; 
            }

            // decision[2]: Saltar
            // Verificamos si realmente hay un obstáculo cerca frente al caballo antes de permitirle saltar.
            // ZONA ESTRICTA: Reducimos el área para que no salte mágicamente a 7 metros de distancia.
            Vector3 centroDeteccion = transform.position + transform.forward * 2f;
            bool hayObstaculoCerca = Physics.OverlapSphere(centroDeteccion, 1.5f, capaObstaculos).Length > 0;

            // Pedimos que la decisión sea mayor a 0.5 y que el obstáculo esté en sus narices
            if (decision[2] > 0.5f && hayObstaculoCerca)
            {
                // Fórmula física real del salto: Velocidad = Raíz cuadrada de (Altura * -2 * Gravedad)
                velocidadVertical = Mathf.Sqrt(fuerzaSalto * -2f * gravedad);
                
                // PENALIZACIÓN: Al saltar, el caballo pierde impulso horizontal (lentitud)
                // Esto evita que la IA abuse del salto para ganar velocidad o moverse innecesariamente
                velocidadActual *= 0.4f;
                
                // (Opcional) Si le pusiste el Animator al caballo, aquí lo disparamos:
                Animator anim = GetComponentInChildren<Animator>();
                if (anim != null) 
                {
                    foreach (AnimatorControllerParameter p in anim.parameters)
                    {
                        if (p.name == "Jump") { anim.SetTrigger("Jump"); break; }
                    }
                }
            }
        }

        // Aplicamos la gravedad constantemente con el paso del tiempo
        velocidadVertical += gravedad * Time.deltaTime;

        // --- APLICAR TODO AL CHARACTER CONTROLLER ---
        Vector3 movimiento = transform.forward * velocidadActual;
        movimiento.y = velocidadVertical; // Le inyectamos la fuerza de salto/caída
        
        cc.Move(movimiento * Time.deltaTime);
    }

    void UpdateLean()
    {
        if (_model == null || _model == transform) return;
        float targetYaw  =  _currentLateral * maxTurnAngle;
        float targetRoll = -_currentLateral * maxLeanAngle;
        Quaternion target = Quaternion.Euler(0f, targetYaw, targetRoll);
        _model.localRotation = Quaternion.Slerp(_model.localRotation, target, leanSmooth * Time.deltaTime);
    }

    void UpdateAnimator()
    {
        if (_animator == null) return;
        float vert = velocidadActual <= walkStartSpeed ? 0f :
            Mathf.Clamp01((velocidadActual - walkStartSpeed) /
                Mathf.Max(runFullSpeed - walkStartSpeed, 0.1f));
        _animator.SetFloat(ParamVert,  vert);
        _animator.SetFloat(ParamState, vert > 0.05f ? 1f : 0f);
    }

    // Funciones auxiliares para buscar objetos cercanos
    private float DistanciaRivalEnZona(float anguloMin, float anguloMax)
    {
        // Dispara un radar en forma de esfera para detectar rivales
        Collider[] rivales = Physics.OverlapSphere(transform.position, distanciaVisionMax, capaRivales);
        float distanciaMinima = distanciaVisionMax;

        foreach (var rival in rivales)
        {
            if (rival.gameObject == this.gameObject) continue; // Ignorarse a sí mismo
            
            Vector3 dirRival = rival.transform.position - transform.position;
            float angulo = Vector3.SignedAngle(transform.forward, dirRival, Vector3.up);

            if (angulo >= anguloMin && angulo <= anguloMax)
            {
                float dist = dirRival.magnitude;
                if (dist < distanciaMinima) distanciaMinima = dist;
            }
        }
        return distanciaMinima / distanciaVisionMax; // Normalizado 0 a 1
    }

    private Transform BuscarMasCercano(LayerMask capa)
    {
        Collider[] objetos = Physics.OverlapSphere(transform.position, distanciaVisionMax, capa);
        Transform masCercano = null;
        float distMinima = Mathf.Infinity;

        foreach (var obj in objetos)
        {
            float dist = Vector3.Distance(transform.position, obj.transform.position);
            if (dist < distMinima)
            {
                distMinima = dist;
                masCercano = obj.transform;
            }
        }
        return masCercano;
    }
}