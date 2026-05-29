using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics; 

public class GuiaRuta : MonoBehaviour
{
    [Header("Referencias")]
    public SplineContainer pistaSpline;
    public Transform caballoIA; // Quién es el caballo que persigue esto
    
    [Header("Ajustes")]
    public float distanciaAdelante = 20f; // Qué tan lejos está la zanahoria

    void Update()
    {
        if (pistaSpline == null || caballoIA == null) return;

        // 1. Vemos dónde está el caballo exactamente y lo traducimos al mundo de la pista
        Vector3 posLocalCaballo = pistaSpline.transform.InverseTransformPoint(caballoIA.position);
        float3 posMatematica = new float3(posLocalCaballo.x, posLocalCaballo.y, posLocalCaballo.z);
        
        // 2. El Spline nos dice en qué punto (porcentaje 't') está el caballo
        SplineUtility.GetNearestPoint(pistaSpline.Spline, posMatematica, out float3 puntoCercano, out float t);

        // 3. Convertimos ese porcentaje a metros y le sumamos los 20 metros de ventaja
        float distanciaCaballoMetros = pistaSpline.Spline.ConvertIndexUnit(t, PathIndexUnit.Normalized, PathIndexUnit.Distance);
        float distanciaObjetivo = distanciaCaballoMetros + distanciaAdelante;

        // 4. Si pasamos la línea de meta, reiniciamos la distancia para dar la vuelta al óvalo
        distanciaObjetivo = distanciaObjetivo % pistaSpline.CalculateLength();

        // 5. Convertimos esos nuevos metros a coordenadas reales y movemos este objeto ahí
        float tObjetivo = pistaSpline.Spline.ConvertIndexUnit(distanciaObjetivo, PathIndexUnit.Distance, PathIndexUnit.Normalized);
        
        Vector3 posicionMundo = pistaSpline.EvaluatePosition(tObjetivo);
        transform.position = posicionMundo;
    }
}