using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;

public class RastreadorCaballo : MonoBehaviour
{
    [Header("Configuración")]
    public SplineContainer pistaSpline; 
    
    [Header("Información en Vivo")]
    public int vueltasCompletadas = 0;
    public float progresoEnVuelta = 0f; 
    public float distanciaTotalRecorrida = 0f; 

    // Ahora guardamos la DISTANCIA inicial exacta en metros, no en porcentaje
    public float distanciaInicialMetros { get; private set; } 
    
    private float distanciaAnteriorMetros = 0f;
    private float longitudPista;
    private bool primerFrame = true;

    void Start()
    {
        if (pistaSpline != null)
            longitudPista = pistaSpline.CalculateLength();
    }

    void Update()
    {
        if (pistaSpline == null) return;

        // 1. ¡LA SOLUCIÓN! Traducimos nuestra posición global a la posición local del Spline
        Vector3 posicionLocal = pistaSpline.transform.InverseTransformPoint(transform.position);
        float3 posMatematica = new float3(posicionLocal.x, posicionLocal.y, posicionLocal.z);
        
        // Ahora el Spline sí nos dará el punto exacto
        SplineUtility.GetNearestPoint(pistaSpline.Spline, posMatematica, out float3 puntoCercano, out float t);
        progresoEnVuelta = t;

        // Convierte el porcentaje 't' matemático a metros reales en la pista
        float distanciaActualMetros = pistaSpline.Spline.ConvertIndexUnit(t, PathIndexUnit.Normalized, PathIndexUnit.Distance);

        if (primerFrame) {
            distanciaInicialMetros = distanciaActualMetros;
            distanciaAnteriorMetros = distanciaActualMetros;
            primerFrame = false;
            return;
        }

        // Calculamos cuánto avanzó físicamente en este frame
        float deltaDistancia = distanciaActualMetros - distanciaAnteriorMetros;

        // Ajuste perfecto por si cruzamos la costura de inicio/fin del óvalo
        if (deltaDistancia < -(longitudPista * 0.5f)) {
            deltaDistancia += longitudPista;
            vueltasCompletadas++;
        }
        else if (deltaDistancia > (longitudPista * 0.5f)) { 
            deltaDistancia -= longitudPista;
            vueltasCompletadas--;
        }

        distanciaTotalRecorrida += deltaDistancia;
        distanciaAnteriorMetros = distanciaActualMetros;
    }
}