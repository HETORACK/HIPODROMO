using UnityEngine;
using UnityEngine.Splines;
using System.Collections;

public class GestorCarrera : MonoBehaviour
{
    [Header("Estado de la Carrera (Para las IAs)")]
    public bool carreraIniciada = false; 
    
    [Header("Ajustes de la Carrera")]
    public float distanciaMeta = 1500f; 
    public int segundosDeEspera = 3; 
    
    [Header("Referencias")]
    public Transform[] puntosDeSalida; 
    public RastreadorCaballo caballoJugador; 
    
    [Tooltip("Arrastra aquí a tu caballo H_Player. Unity seleccionará automáticamente el script HorseRacer")]
    public HorseRacer controlesJugador;

    [Header("Referencias de las IAs")]
    [Tooltip("Arrastra aquí a todos los caballos rivales")]
    public GameObject[] rivalesIA; // <--- ¡NUEVA LISTA PARA LAS IAs!

    public SplineContainer pistaSpline;
    public GameObject arcoMetaPrefab; 

    private bool carreraTerminada = false;

    void Start()
    {
        // 0. ¡BLOQUEAMOS LOS CONTROLES DEL JUGADOR Y APAGAMOS LAS IAs!
        if (controlesJugador != null)
        {
            controlesJugador.enabled = false;
        }

        foreach (GameObject ia in rivalesIA)
        {
            if (ia != null)
            {
                CuerpoCaballo cuerpo = ia.GetComponent<CuerpoCaballo>();
                if (cuerpo != null) cuerpo.enabled = false; // Duerme a la IA
            }
        }

        // 1. Teletransportamos al jugador a la primera gatera (Índice 0)
        if (puntosDeSalida.Length > 0 && caballoJugador != null && puntosDeSalida[0] != null)
        {
            TeletransportarCaballo(caballoJugador.gameObject, puntosDeSalida[0]);
        }

        // 2. Teletransportamos a las IAs a las siguientes gateras (Índice 1, 2, 3...)
        for (int i = 0; i < rivalesIA.Length; i++)
        {
            if (rivalesIA[i] != null && (i + 1) < puntosDeSalida.Length && puntosDeSalida[i + 1] != null)
            {
                TeletransportarCaballo(rivalesIA[i], puntosDeSalida[i + 1]);
            }
        }

        // 3. Iniciamos la rutina de preparación y semáforo
        StartCoroutine(RutinaDeSalida());
    }

    // --- NUEVA FUNCIÓN PARA TELETRANSPORTAR LIMPIAMENTE ---
    void TeletransportarCaballo(GameObject caballo, Transform destino)
    {
        CharacterController cc = caballo.GetComponent<CharacterController>();
        UnityEngine.AI.NavMeshAgent agente = caballo.GetComponent<UnityEngine.AI.NavMeshAgent>();

        if (cc != null) cc.enabled = false;
        if (agente != null) agente.enabled = false;

        caballo.transform.position = destino.position;
        caballo.transform.rotation = destino.rotation;

        if (cc != null) cc.enabled = true;
        if (agente != null) agente.enabled = true;
    }

    IEnumerator RutinaDeSalida()
    {
        yield return new WaitForSeconds(0.5f); 
        ColocarMetaVisual();

        // 4. El Semáforo
        for (int i = segundosDeEspera; i > 0; i--)
        {
            Debug.Log("<color=orange>Preparados... " + i + "</color>");
            yield return new WaitForSeconds(1f); 
        }

        // 5. ¡Banderazo de salida!
        Debug.Log("<color=green>¡YAAAAA! ¡ARRANCA LA CARRERA!</color>");
        carreraIniciada = true; 

        // 6. ¡DEVOLVEMOS LOS CONTROLES AL JUGADOR Y DESPERTAMOS A LAS IAs!
        if (controlesJugador != null)
        {
            controlesJugador.enabled = true;
        }

        if (rivalesIA == null || rivalesIA.Length == 0)
        {
            Debug.LogWarning("⚠️ No hay caballos IA asignados en el GestorCarrera (rivalesIA está vacío). ¡Asegúrate de arrastrar a H_IA a esta lista en el Inspector!");
        }
        else
        {
            foreach (GameObject ia in rivalesIA)
            {
                if (ia != null)
                {
                    CuerpoCaballo cuerpo = ia.GetComponent<CuerpoCaballo>();
                    if (cuerpo != null) 
                    {
                        cuerpo.enabled = true; // La IA empieza a pensar y moverse
                        Debug.Log("✅ Caballo IA activado: " + ia.name);
                    }
                    else
                    {
                        Debug.LogWarning("⚠️ El GameObject '" + ia.name + "' está en la lista de rivalesIA, pero NO tiene el script CuerpoCaballo.");
                    }
                }
            }
        }
    }

    void Update()
    {
        // Si no estamos corriendo, el juez no revisa nada
        if (!carreraIniciada || carreraTerminada) return;

        // 1. Revisamos si el JUGADOR cruzó la meta
        if (caballoJugador != null && caballoJugador.distanciaTotalRecorrida >= distanciaMeta)
        {
            DeclararGanador("¡TÚ (El Jugador)!");
            return; // Terminamos aquí para que no siga revisando
        }

        // 2. Revisamos si alguna IA cruzó la meta
        for (int i = 0; i < rivalesIA.Length; i++)
        {
            if (rivalesIA[i] != null)
            {
                // Buscamos el GPS de esta IA en específico
                RastreadorCaballo rastreadorIA = rivalesIA[i].GetComponent<RastreadorCaballo>();
                
                if (rastreadorIA != null && rastreadorIA.distanciaTotalRecorrida >= distanciaMeta)
                {
                    DeclararGanador("Caballo IA " + (i + 1));
                    return;
                }
            }
        }
    }

    // --- NUEVA FUNCIÓN: DECLARAR AL GANADOR ---
    void DeclararGanador(string nombreGanador)
    {
        carreraTerminada = true;
        Debug.Log("<color=yellow>🏆 ¡CARRERA TERMINADA! El ganador es: " + nombreGanador + " 🏆</color>");

        // ¡Congelamos a todos para que no sigan corriendo después de la meta!
        if (controlesJugador != null) controlesJugador.enabled = false;

        foreach (GameObject ia in rivalesIA)
        {
            if (ia != null)
            {
                CuerpoCaballo cuerpo = ia.GetComponent<CuerpoCaballo>();
                if (cuerpo != null) cuerpo.enabled = false;
            }
        }
    }

    void ColocarMetaVisual()
    {
        if (arcoMetaPrefab == null || pistaSpline == null || caballoJugador == null) return;

        float longitudPista = pistaSpline.CalculateLength();
        float distanciaRealEnSpline = caballoJugador.distanciaInicialMetros + distanciaMeta;
        float distanciaFinalModulo = distanciaRealEnSpline % longitudPista;
        
        float tFinal = pistaSpline.Spline.ConvertIndexUnit(distanciaFinalModulo, PathIndexUnit.Distance, PathIndexUnit.Normalized);

        Vector3 posicionMetaMundo = pistaSpline.EvaluatePosition(tFinal);
        Vector3 direccionMetaMundo = pistaSpline.EvaluateTangent(tFinal);
        Quaternion rotacionMeta = Quaternion.LookRotation(direccionMetaMundo);

        Instantiate(arcoMetaPrefab, posicionMetaMundo, rotacionMeta);
    }

}