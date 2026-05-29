using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Cerebro de red neuronal exportado desde Python (23->14->3 pesos: 364)
/// Para usar en Unity.
/// </summary>
public class CaballoIA : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("El archivo debe estar ubicado en la carpeta Assets/StreamingAssets")]
    public string archivoPesos = "cerebro_carrera_fisica.json";

    // Constantes de la topología idénticas a Python
    private const int N_IN = 23;
    private const int N_HID = 14;
    private const int N_OUT = 3;
    
    // Aquí guardamos los pesos fijos una vez cargados
    private float[] pesos;

    void Start()
    {
        // IMPORTANTE: Cargamos el archivo SOLO UNA VEZ al inicio. 
        // ¡Si lo cargas en el Update, tu compu puede explotar!
        CargarCerebro();
    }

    /// <summary>
    /// Lee el archivo JSON plano y extrae el arreglo de pesos.
    /// </summary>
    private void CargarCerebro()
    {
        string path = Path.Combine(Application.streamingAssetsPath, archivoPesos);
        
        if (File.Exists(path))
        {
            try
            {
                // Leemos el texto completo
                string jsonString = File.ReadAllText(path).Trim();
                
                // Quitamos los corchetes [  ] del formato JSON puro de Python
                jsonString = jsonString.Substring(1, jsonString.Length - 2);
                
                // Separamos por coma
                string[] valoresStr = jsonString.Split(',');
                
                pesos = new float[valoresStr.Length];
                for (int i = 0; i < valoresStr.Length; i++)
                {
                    pesos[i] = float.Parse(valoresStr[i], System.Globalization.CultureInfo.InvariantCulture);
                }

                if (pesos.Length != (N_IN * N_HID + N_HID * N_OUT))
                {
                    Debug.LogError($"[CaballoIA] ¡Alerta! El cerebro cargó {pesos.Length} pesos, pero la red requiere {N_IN * N_HID + N_HID * N_OUT}.");
                }
                else
                {
                    Debug.Log("[CaballoIA] ✨ ¡Cerebro cargado con éxito y listo para ganar!");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError("[CaballoIA] Error fatal al leer el cerebro: " + ex.Message);
            }
        }
        else
        {
            Debug.LogError($"[CaballoIA] Archivo no encontrado. Asegúrate de ponerlo en: {path}");
        }
    }

    /// <summary>
    /// Recibe los 23 sensores y devuelve [Aceleración, Giro, Salto]
    /// </summary>
    public float[] Pensar(float[] sensores)
    {
        // Si el cerebro no se cargó bien, no hacemos nada y devolvemos 0
        if (pesos == null || pesos.Length == 0) return new float[3] { 0f, 0f, 0f };
        
        // Verificación de seguridad
        if (sensores.Length != N_IN)
        {
            Debug.LogWarning($"[CaballoIA] Pasaste {sensores.Length} sensores pero el cerebro requiere {N_IN}.");
            return new float[3] { 0f, 0f, 0f };
        }

        // 1. Pase Forward hacia la Capa Oculta (N_HID)
        float[] hidden = new float[N_HID];
        for (int k = 0; k < N_HID; k++)
        {
            float suma = 0f;
            for (int j = 0; j < N_IN; j++)
            {
                // Pesos de la primera capa (23 x 14 = 322)
                suma += sensores[j] * pesos[j * N_HID + k];
            }
            hidden[k] = (float)Math.Tanh(suma); // Activación tahn
        }

        // 2. Pase Forward hacia la Capa de Salida (N_OUT)
        int baseIdx = N_IN * N_HID; // 322
        float[] outputs = new float[N_OUT];
        for (int m = 0; m < N_OUT; m++)
        {
            float suma = 0f;
            for (int k = 0; k < N_HID; k++)
            {
                // Pesos de la segunda capa (14 x 3 = 42)
                suma += hidden[k] * pesos[baseIdx + k * N_OUT + m];
            }
            outputs[m] = (float)Math.Tanh(suma); // Activación tahn
        }

        // Este arreglo trae: [0]=Aceleración/Freno, [1]=Giro izq/der, [2]=Salto
        return outputs;
    }
}
