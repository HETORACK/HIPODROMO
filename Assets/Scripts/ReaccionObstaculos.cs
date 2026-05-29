using UnityEngine;
using System.Reflection;
using System.Collections;

public class ReaccionObstaculos : MonoBehaviour
{
    [Header("Configuración de Lodo")]
    public float velocidadLodo = 1.5f; 
    
    [Header("Configuración de Choque Fuerte")]
    public float tiempoDesmayo = 1.0f; 
    public float metrosHaciaAtras = 3.0f;

    private float velocidadGuardadaIA;
    private float velocidadGuardadaJugador;
    private bool estaTropezado = false; 

    private CuerpoCaballo cuerpoIA;
    private MonoBehaviour controlJugador; 
    private CharacterController cc; 

    // --- NUEVAS VARIABLES PARA EL RAGDOLL ---
    private Animator anim;
    private Rigidbody[] huesosRigidbodies;

    void Start()
    {
        cuerpoIA = GetComponent<CuerpoCaballo>();
        controlJugador = GetComponent<HorseRacer>();
        cc = GetComponent<CharacterController>();

        anim = GetComponentInChildren<Animator>();
        huesosRigidbodies = GetComponentsInChildren<Rigidbody>();

        ActivarRagdoll(false);
    }

    private void ActivarRagdoll(bool encendido)
    {
        foreach (Rigidbody hueso in huesosRigidbodies)
        {
            if (hueso.gameObject == this.gameObject) continue; // Ignorar si pusiste un Rigidbody principal por error
            hueso.isKinematic = !encendido; 
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Lodo comentado u omitido por brevedad si no se pide, pero lo dejamos igual:
        if (other.CompareTag("Lodo") && !estaTropezado)
        {
            if (cuerpoIA != null) { velocidadGuardadaIA = cuerpoIA.velocidadMax; cuerpoIA.velocidadMax = velocidadLodo; }
            if (controlJugador != null && controlJugador is HorseRacer racer)
            {
                velocidadGuardadaJugador = racer.maxSpeed; racer.maxSpeed = velocidadLodo;
            }
        }
        else if (other.CompareTag("Obstaculo") && !estaTropezado)
        {
            Debug.Log("<color=red>💥 ¡CHOQUE DETECTADO (vía Trigger)! Activando rutina de Ragdoll para " + gameObject.name + "</color>");
            if (anim == null) Debug.LogWarning("⚠️ ERROR: No se encontró ningún Animator para desactivar.");
            if (huesosRigidbodies == null || huesosRigidbodies.Length <= 1) Debug.LogWarning("⚠️ ERROR: No se encontraron huesos suficientes.");
            else Debug.Log("✅ Se encontraron " + huesosRigidbodies.Length + " huesos listos para caer.");

            StartCoroutine(RutinaCaidaYReaparicion());
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Lodo") && !estaTropezado) RestaurarVelocidad();
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Debug.Log("Chocando con: " + hit.gameObject.name + " | Tag: " + hit.gameObject.tag); // Útil para depurar
        
        if (hit.gameObject.CompareTag("Obstaculo") && !estaTropezado)
        {
            Debug.Log("<color=red>💥 ¡CHOQUE DETECTADO! Activando rutina de Ragdoll para " + gameObject.name + "</color>");
            if (anim == null) Debug.LogWarning("⚠️ ERROR: No se encontró ningún Animator para desactivar.");
            if (huesosRigidbodies == null || huesosRigidbodies.Length <= 1) Debug.LogWarning("⚠️ ERROR: No se encontraron huesos (Rigidbodies) suficientes para hacer el ragdoll.");
            else Debug.Log("✅ Se encontraron " + huesosRigidbodies.Length + " huesos listos para caer.");

            StartCoroutine(RutinaCaidaYReaparicion());
        }
    }

    private IEnumerator RutinaCaidaYReaparicion()
    {
        estaTropezado = true;
        Vector3 mirarHaciaAdelanteOriginal = transform.forward; 

        // 1. APAGAR FÍSICAS GENERALES Y CONTROLES
        if (cuerpoIA != null) { velocidadGuardadaIA = cuerpoIA.velocidadMax; cuerpoIA.velocidadMax = 0f; cuerpoIA.enabled = false; }
        if (controlJugador != null && controlJugador is HorseRacer racer)
        {
            velocidadGuardadaJugador = racer.maxSpeed;
            racer.ResetHorse();
            racer.enabled = false; 
        }
        if (cc != null) cc.enabled = false;

        // --- 2. ACTIVAR LA GELATINA (RAGDOLL) ---
        if (anim != null) anim.enabled = false;
        ActivarRagdoll(true);

        if (huesosRigidbodies.Length > 1)
        {
            // Aplicar fuerza a la pelvis o al hueso principal
            huesosRigidbodies[1].AddForce(-mirarHaciaAdelanteOriginal * 10f, ForceMode.Impulse);
        }

        // 3. ESPERAR
        yield return new WaitForSeconds(tiempoDesmayo);

        // --- 4. LEVANTARSE Y REAPARECER ---
        ActivarRagdoll(false);
        if (anim != null) anim.enabled = true;

        Vector3 posicionCastigo = transform.position - (mirarHaciaAdelanteOriginal * metrosHaciaAtras);
        posicionCastigo.y += 0.5f; 

        transform.position = posicionCastigo;

        // 5. ENCENDER CONTROLES
        if (cc != null) cc.enabled = true;
        if (controlJugador != null) controlJugador.enabled = true;
        if (cuerpoIA != null) cuerpoIA.enabled = true;

        RestaurarVelocidad();
        
        yield return new WaitForSeconds(0.1f);
        estaTropezado = false;
    }

    private void RestaurarVelocidad()
    {
        if (cuerpoIA != null) cuerpoIA.velocidadMax = velocidadGuardadaIA;
        if (controlJugador != null && controlJugador is HorseRacer racer)
        {
            racer.maxSpeed = velocidadGuardadaJugador;
        }
    }
}