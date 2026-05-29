using UnityEngine;
using UnityEngine.Splines;

public class GeneradorObstaculos : MonoBehaviour
{
    [Header("Configuración Principal")]
    public SplineContainer pistaSpline;
    public int semilla = 12345; 
    public float espacioEntreObstaculos = 40f; 
    
    [Header("Los Obstáculos (Prefabs)")]
    public GameObject prefabValla;
    public GameObject prefabLodo;
    public GameObject prefabPiedra; // <-- ¡NUEVO PREFAB!

    [Header("Ajustes de Piedras")]
    public float escalaPiedraMinima = 0.5f; // Piedra pequeña (se podría saltar)
    public float escalaPiedraMaxima = 2.5f; // Piedra gigante (hay que esquivar obligatoriamente)

    void Start()
    {
        GenerarPista();
    }

    void GenerarPista()
    {
        if (pistaSpline == null) return;

        Random.InitState(semilla);
        float longitudPista = pistaSpline.CalculateLength();

        for (float distanciaActual = 50f; distanciaActual < longitudPista - 50f; distanciaActual += espacioEntreObstaculos)
        {
            float t = pistaSpline.Spline.ConvertIndexUnit(distanciaActual, PathIndexUnit.Distance, PathIndexUnit.Normalized);

            Vector3 posicion = pistaSpline.EvaluatePosition(t);
            Vector3 direccion = pistaSpline.EvaluateTangent(t);
            Quaternion rotacion = Quaternion.LookRotation(direccion);

            float suerte = Random.value;

            // 25% Probabilidad de Valla
            if (suerte < 0.25f && prefabValla != null) 
            {
                Instantiate(prefabValla, posicion, rotacion, transform);
            }
            // 25% Probabilidad de Lodo
            else if (suerte >= 0.25f && suerte < 0.5f && prefabLodo != null) 
            {
                Instantiate(prefabLodo, posicion, rotacion, transform);
            }
            // 25% Probabilidad de Piedra
            else if (suerte >= 0.5f && suerte < 0.75f && prefabPiedra != null)
            {
                // Instanciamos la piedra
                GameObject nuevaPiedra = Instantiate(prefabPiedra, posicion, rotacion, transform);
                
                // --- ¡MAGIA DE VARIACIÓN PARA LA PIEDRA! ---
                // 1. Tamaño aleatorio
                float tamañoAleatorio = Random.Range(escalaPiedraMinima, escalaPiedraMaxima);
                nuevaPiedra.transform.localScale = new Vector3(tamañoAleatorio, tamañoAleatorio, tamañoAleatorio);
                
                // 2. Rotación aleatoria (para que no se vean idénticas)
                float giroExtra = Random.Range(0f, 360f);
                nuevaPiedra.transform.Rotate(0, giroExtra, 0);

                // 3. Posición aleatoria a lo ancho (para que no estén siempre en el centro exacto)
                // Movemos la piedra un poco hacia la izquierda o derecha relativa a la pista
                float desplazamientoLateral = Random.Range(-4f, 4f); // Ajusta estos números según el ancho de tu pista
                nuevaPiedra.transform.position += nuevaPiedra.transform.right * desplazamientoLateral;
            }
            // 25% de que quede el camino libre (suerte >= 0.75f)
        }
    }
}