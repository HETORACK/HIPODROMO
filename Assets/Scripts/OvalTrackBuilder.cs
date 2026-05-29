using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
/// <summary>
/// StraightTrackBuilder.cs — Genera una pista recta larga, plana y sin obstáculos.
///
/// INSTRUCCIONES:
///   1. El GameObject "TrackBuilder" ya existe en la escena (creado por RaceSetup).
///   2. Ajusta trackLength y trackWidth en el Inspector si lo deseas.
///   3. Pulsa "Construir Pista Recta" en el Inspector.
///   4. Presiona Play — los caballos aceleran sin interrupciones.
/// </summary>
public class OvalTrackBuilder : MonoBehaviour
{
    [Header("Dimensiones")]
    [Tooltip("Longitud total de la pista en metros")]
    public float straightLength = 300f;

    [Tooltip("Ancho de la pista en metros")]
    public float trackWidth = 12f;

    [Header("Apariencia")]
    public Material trackMaterial;

    [Header("Info (solo lectura)")]
    public float totalPerimeter = 0f;

    // ── Stubs para compatibilidad con OvalLocomotive / RaceSetup ──────────
    public int  curveSegments = 16;
    public bool buildBorders  = false;

    // ════════════════════════════════════════════════════════════════════════
    public void BuildTrack()
    {
        // Limpiar hijos anteriores
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
#if UNITY_EDITOR
            DestroyImmediate(transform.GetChild(i).gameObject);
#else
            Destroy(transform.GetChild(i).gameObject);
#endif
        }

        BuildFloor();
        totalPerimeter = straightLength;

        Debug.Log($"[TrackBuilder] Pista recta construida: {straightLength} m × {trackWidth} m. " +
                  "Sin bordes ni triggers — los caballos corren libremente.");
    }

    void BuildFloor()
    {
        // Dividimos en segmentos de 20 m para que el MeshCollider no sea enorme
        int   segments  = Mathf.Max(1, Mathf.CeilToInt(straightLength / 20f));
        float segLen    = straightLength / segments;
        float halfWidth = trackWidth * 0.5f;

        for (int i = 0; i < segments; i++)
        {
            float zCenter = -straightLength * 0.5f + segLen * (i + 0.5f);

            GameObject seg = new GameObject($"Floor_Seg{i}");
            seg.transform.SetParent(transform, false);
            seg.transform.localPosition = new Vector3(0f, 0f, zCenter);

            var mf = seg.AddComponent<MeshFilter>();
            var mr = seg.AddComponent<MeshRenderer>();
            var mc = seg.AddComponent<MeshCollider>();

            Mesh mesh = new Mesh();
            mesh.vertices = new Vector3[]
            {
                new(-halfWidth, 0f, -segLen * 0.5f),
                new(-halfWidth, 0f,  segLen * 0.5f),
                new( halfWidth, 0f,  segLen * 0.5f),
                new( halfWidth, 0f, -segLen * 0.5f),
            };
            mesh.triangles = new[] { 0, 1, 2,  0, 2, 3 };
            mesh.uv = new Vector2[] { new(0,0), new(0,1), new(1,1), new(1,0) };
            mesh.RecalculateNormals();

            mf.sharedMesh = mesh;
            mc.sharedMesh = mesh;

            // Material
            if (trackMaterial != null)
            {
                mr.sharedMaterial = trackMaterial;
            }
            else
            {
                var mat = new Material(
                    Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = new Color(0.28f, 0.55f, 0.22f);
                mr.sharedMaterial = mat;
            }

            // Línea de referencia cada 50 m (solo visual)
            float worldZ = zCenter;
            if (Mathf.Abs(worldZ % 50f) < segLen)
            {
                GameObject line = new GameObject("Marker");
                line.transform.SetParent(seg.transform, false);
                line.transform.localPosition = new Vector3(0f, 0.002f, 0f);

                var lmf = line.AddComponent<MeshFilter>();
                var lmr = line.AddComponent<MeshRenderer>();

                Mesh lm = new Mesh();
                lm.vertices = new Vector3[]
                {
                    new(-halfWidth, 0f, -0.3f),
                    new(-halfWidth, 0f,  0.3f),
                    new( halfWidth, 0f,  0.3f),
                    new( halfWidth, 0f, -0.3f),
                };
                lm.triangles = new[] { 0,1,2, 0,2,3 };
                lm.RecalculateNormals();
                lmf.sharedMesh = lm;

                var lmat = new Material(
                    Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                lmat.color = new Color(1f, 1f, 1f, 0.6f);
                lmr.sharedMaterial = lmat;
            }
        }

        // Línea de salida al inicio
        CreateFinishLine();
    }

    void CreateFinishLine()
    {
        GameObject fl = new GameObject("StartLine");
        fl.transform.SetParent(transform, false);
        fl.transform.localPosition = new Vector3(0f, 0.003f, -straightLength * 0.5f + 2f);

        float hw = trackWidth * 0.5f;
        var mf = fl.AddComponent<MeshFilter>();
        var mr = fl.AddComponent<MeshRenderer>();

        Mesh m = new Mesh();
        m.vertices = new Vector3[]
        {
            new(-hw, 0f, -0.5f), new(-hw, 0f, 0.5f),
            new( hw, 0f, 0.5f),  new( hw, 0f,-0.5f)
        };
        m.triangles = new[] { 0,1,2, 0,2,3 };
        m.RecalculateNormals();
        mf.sharedMesh = m;

        var mat = new Material(
            Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = Color.white;
        mr.sharedMaterial = mat;
    }

    // ── Stub de GetOvalPosition — mantiene compatibilidad con OvalLocomotive ─
    public void GetOvalPosition(float t, out Vector3 position, out Quaternion rotation)
    {
        float z = Mathf.Lerp(-straightLength * 0.5f, straightLength * 0.5f,
                             t - Mathf.Floor(t));
        position = transform.position + new Vector3(0f, 0f, z);
        rotation = Quaternion.identity;
    }

    // ════════════════════════════════════════════════════════════════════════
    // GIZMOS
    // ════════════════════════════════════════════════════════════════════════
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 0.2f, 0.35f);
        Gizmos.DrawWireCube(
            transform.position + new Vector3(0f, 0f, 0f),
            new Vector3(trackWidth, 0.1f, straightLength));

        // Marca cada 50 m
        Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
        for (float z = -straightLength * 0.5f; z <= straightLength * 0.5f; z += 50f)
            Gizmos.DrawLine(
                transform.position + new Vector3(-trackWidth * 0.5f, 0f, z),
                transform.position + new Vector3( trackWidth * 0.5f, 0f, z));
    }
}

// ════════════════════════════════════════════════════════════════════════════
// OvalLocomotive — mantiene compatibilidad, avanza en línea recta en loop
// ════════════════════════════════════════════════════════════════════════════
public class OvalLocomotive : MonoBehaviour
{
    public OvalTrackBuilder trackBuilder;
    [Range(0f,1f)] public float startOffset = 0f;
    [Range(-1f,1f)] public float laneOffset  = 0f;

    private HorseNPC _npc;
    private float    _t;

    void Awake()
    {
        _npc = GetComponent<HorseNPC>();
        _t   = startOffset;
    }

    void Update()
    {
        if (trackBuilder == null || _npc == null) return;

        float perimeter = trackBuilder.totalPerimeter;
        if (perimeter > 0f)
            _t += _npc.CurrentSpeed * Time.deltaTime / perimeter;

        _t -= Mathf.Floor(_t);

        trackBuilder.GetOvalPosition(_t, out Vector3 pos, out Quaternion rot);
        pos += rot * Vector3.right * (laneOffset * (trackBuilder.trackWidth * 0.4f));
        transform.SetPositionAndRotation(
            new Vector3(pos.x, transform.position.y, pos.z), rot);
    }
}

// ════════════════════════════════════════════════════════════════════════════
// BOTÓN INSPECTOR
// ════════════════════════════════════════════════════════════════════════════
#if UNITY_EDITOR
[CustomEditor(typeof(OvalTrackBuilder))]
public class OvalTrackBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(8);
        if (GUILayout.Button("🏇  Construir Pista Recta", GUILayout.Height(40)))
        {
            var b = (OvalTrackBuilder)target;
            Undo.RecordObject(b.gameObject, "Build Straight Track");
            b.BuildTrack();

            // (Comentado porque el caballo ahora es de mundo libre)
            // var racer = FindFirstObjectByType<HorseRacer>();
            // if (racer != null) racer.trackPerimeter = b.totalPerimeter;

            EditorUtility.SetDirty(b);
        }
        GUILayout.Space(4);
        EditorGUILayout.HelpBox(
            $"Pista recta sin bordes ni triggers.\n" +
            $"Longitud: {((OvalTrackBuilder)target).straightLength:F0} m  |  " +
            $"Ancho: {((OvalTrackBuilder)target).trackWidth:F0} m\n" +
            "Los caballos aceleran libremente hasta runFullSpeed.",
            MessageType.Info);
    }
}
#endif
