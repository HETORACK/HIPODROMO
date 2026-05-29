using UnityEngine;

/// <summary>
/// HorseRaceUI.cs v1
///
/// AUTO-INSTANCIADO — no necesitas agregar este script a ningún GameObject
/// ni modificar la escena. Al darle Play, se crea solo en memoria.
///
/// Maneja 3 pantallas:
///   1. Título      — "HORSE RACE" + click para iniciar
///   2. Apuestas    — elige caballo y cantidad
///   3. Resultados  — ganaste/perdiste + saldo actualizado
///
/// CONFIGURACIÓN (opcional):
///   Edita la región "CONFIGURACIÓN" más abajo para cambiar:
///   - Nombres de caballos
///   - Saldo inicial
///   - Multiplicador de pago
///   - Cuántas vueltas dura la carrera
/// </summary>
public class HorseRaceUI : MonoBehaviour
{
    // ════════════════════════════════════════════════════════════════════════
    // CONFIGURACIÓN — edita estos valores a tu gusto
    // ════════════════════════════════════════════════════════════════════════
    static readonly string[] HORSE_NAMES  = { "Trueno", "Relámpago", "Fantasma" };
    static readonly float[]  HORSE_ODDS   = { 3f, 2f, 5f };   // solo informativo
    const int   STARTING_BALANCE  = 1000;
    const int   PAYOUT_MULTIPLIER = 3;      // ganas 3x tu apuesta
    const int   MIN_BET           = 10;
    const int   MAX_BET           = 500;
    const float LAP_DISTANCE      = 200f;   // metros para completar una vuelta
    // ════════════════════════════════════════════════════════════════════════

    // ── Auto-instanciación ───────────────────────────────────────────────
    private static HorseRaceUI _instance;

    // [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    // static void AutoCreate() => Init();

    /// <summary>Llamado desde HorseRacer.Awake como respaldo.</summary>
    public static void Init()
    {
        if (_instance != null) return;
        var go = new GameObject("[HorseRaceUI]");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<HorseRaceUI>();
    }

    // ── Estados ──────────────────────────────────────────────────────────
    enum GameScreen { Title, Betting, Racing, Results }
    GameScreen _screen = GameScreen.Title;

    // ── Apuesta actual ───────────────────────────────────────────────────
    int    _betHorse  = 0;
    int    _betAmount = MIN_BET;
    string _betText   = MIN_BET.ToString();

    // ── Resultados ───────────────────────────────────────────────────────
    bool   _playerWon   = false;
    int    _payout      = 0;
    string _winnerName  = "";
    float  _resultTimer = 0f;

    // ── Saldo ────────────────────────────────────────────────────────────
    int _balance;
    const string BALANCE_KEY = "HRBalance";

    // ── Detección de ganador ─────────────────────────────────────────────
    bool  _racing        = false;
    float _raceTime      = 0f;
    float _playerDist    = 0f;
    float _npcDist       = 0f;   // distancia del NPC más rápido
    int   _winningHorse  = -1;

    // ── UI ───────────────────────────────────────────────────────────────
    string _errorMsg   = "";
    float  _blinkTimer = 0f;
    bool   _blinkOn    = true;
    float  _fadeAlpha  = 0f;

    // Estilos (creados una vez en OnGUI)
    GUIStyle _styleTitle, _styleSub, _styleLabel, _styleBtn,
             _styleBtnActive, _styleInput, _styleError, _styleSmall;
    Texture2D _texBlack, _texPanel, _texGold, _texGray, _texGreen, _texRed;
    bool _stylesReady;

    // ════════════════════════════════════════════════════════════════════════
    void Awake()
    {
        _balance = PlayerPrefs.GetInt(BALANCE_KEY, STARTING_BALANCE);
    }

    // ════════════════════════════════════════════════════════════════════════
    void Update()
    {
        switch (_screen)
        {
            case GameScreen.Title:
                _blinkTimer += Time.deltaTime;
                if (_blinkTimer >= 0.7f) { _blinkOn = !_blinkOn; _blinkTimer = 0f; }
                
                // --- Comentado por incompatibilidad con el nuevo Input System ---
                // if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return))
                //    GoTo(GameScreen.Betting);
                
                break;

            case GameScreen.Racing:
                UpdateRace();
                break;

            case GameScreen.Results:
                _resultTimer += Time.deltaTime;
                _fadeAlpha = Mathf.Clamp01(_fadeAlpha + Time.deltaTime * 1.5f);
                break;
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    // DETECCIÓN DE GANADOR
    // Busca HorseRacer y HorseNPC en la escena y lee su velocidad actual.
    // No requiere ninguna referencia previa.
    // ════════════════════════════════════════════════════════════════════════
    HorseRacer _cachedRacer;
    HorseNPC[] _cachedNPCs;

    void UpdateRace()
    {
        if (!_racing) return;

        // Buscar caballos la primera vez
        if (_cachedRacer == null)
            _cachedRacer = Object.FindFirstObjectByType<HorseRacer>();
        if (_cachedNPCs == null)
            _cachedNPCs = Object.FindObjectsByType<HorseNPC>(FindObjectsSortMode.None);

        _raceTime += Time.deltaTime;

        // Acumular distancia del jugador
        if (_cachedRacer != null)
            _playerDist += _cachedRacer.CurrentSpeed * Time.deltaTime;

        // Acumular distancia del NPC más adelantado
        float maxNPC = 0f;
        int   winNPC = -1;
        if (_cachedNPCs != null)
            for (int i = 0; i < _cachedNPCs.Length; i++)
            {
                float d = _cachedNPCs[i] != null
                    ? _cachedNPCs[i].CurrentSpeed * _raceTime : 0f;
                if (d > maxNPC) { maxNPC = d; winNPC = i; }
            }
        _npcDist = maxNPC;

        // ¿Alguien llegó a la meta?
        if (_playerDist >= LAP_DISTANCE)
        {
            FinishRace(0, "Jugador (Tú)");
        }
        else if (_npcDist >= LAP_DISTANCE && winNPC >= 0)
        {
            string name = winNPC < HORSE_NAMES.Length
                ? HORSE_NAMES[winNPC] : $"NPC {winNPC + 1}";
            FinishRace(winNPC + 1, name);
        }
    }

    void FinishRace(int horseIndex, string horseName)
    {
        _racing      = false;
        _winningHorse = horseIndex;
        _winnerName  = horseName;
        _playerWon   = horseIndex == _betHorse;
        _payout      = 0;

        if (_playerWon)
        {
            _payout   = _betAmount * PAYOUT_MULTIPLIER;
            _balance += _payout;
            SaveBalance();
        }

        GoTo(GameScreen.Results);
    }

    // ════════════════════════════════════════════════════════════════════════
    // NAVEGACIÓN
    // ════════════════════════════════════════════════════════════════════════
    void GoTo(GameScreen s)
    {
        _screen      = s;
        _errorMsg    = "";
        _fadeAlpha   = 0f;
        _resultTimer = 0f;

        if (s == GameScreen.Betting)
        {
            _betHorse  = 0;
            _betAmount = MIN_BET;
            _betText   = MIN_BET.ToString();
        }

        if (s == GameScreen.Racing)
        {
            _racing     = true;
            _raceTime   = 0f;
            _playerDist = 0f;
            _npcDist    = 0f;
            _cachedRacer = null;
            _cachedNPCs  = null;
        }
    }

    void SaveBalance() => PlayerPrefs.SetInt(BALANCE_KEY, _balance);

    // ════════════════════════════════════════════════════════════════════════
    // INTERFAZ
    // ════════════════════════════════════════════════════════════════════════
    void OnGUI()
    {
        EnsureStyles();
        switch (_screen)
        {
            case GameScreen.Title:   DrawTitle();   break;
            case GameScreen.Betting: DrawBetting(); break;
            case GameScreen.Results: DrawResults(); break;
            // GameScreen.Racing: no dibuja nada, el juego corre libremente
        }
    }

    // ── TÍTULO ───────────────────────────────────────────────────────────
    void DrawTitle()
    {
        float sw = UnityEngine.Screen.width, sh = UnityEngine.Screen.height;
        DrawBg(0.85f);

        _styleTitle.normal.textColor = new Color(1f, 0.85f, 0.1f);
        GUI.Label(new Rect(0, sh * 0.3f, sw, 90f), "HORSE RACE", _styleTitle);

        if (_blinkOn)
        {
            _styleSub.normal.textColor = Color.white;
            GUI.Label(new Rect(0, sh * 0.56f, sw, 50f), "Click para iniciar", _styleSub);
        }

        _styleSmall.normal.textColor = new Color(0.6f, 1f, 0.6f);
        GUI.Label(new Rect(0, sh * 0.7f, sw, 36f), $"Saldo: ${_balance}", _styleSmall);
    }

    // ── APUESTAS ─────────────────────────────────────────────────────────
    void DrawBetting()
    {
        float sw = UnityEngine.Screen.width, sh = UnityEngine.Screen.height;
        DrawBg(0.78f);

        float pw = Mathf.Min(sw * 0.82f, 500f);
        float ph = 430f;
        float px = (sw - pw) * 0.5f;
        float py = (sh - ph) * 0.5f;
        DrawPanel(px, py, pw, ph);

        float y = py + 22f;

        // Título
        _styleTitle.normal.textColor = new Color(1f, 0.85f, 0.1f);
        _styleTitle.fontSize = 28;
        GUI.Label(new Rect(px, y, pw, 40f), "REALIZAR APUESTA", _styleTitle);
        _styleTitle.fontSize = 72;
        y += 48f;

        // Saldo
        _styleSmall.normal.textColor = new Color(0.5f, 1f, 0.5f);
        GUI.Label(new Rect(px, y, pw, 26f), $"Saldo disponible: ${_balance}", _styleSmall);
        y += 34f;

        // ── Caballos ──
        _styleLabel.normal.textColor = Color.white;
        GUI.Label(new Rect(px + 14f, y, pw, 24f), "Elige tu caballo:", _styleLabel);
        y += 28f;

        float bw = (pw - 28f) / HORSE_NAMES.Length;
        for (int i = 0; i < HORSE_NAMES.Length; i++)
        {
            bool sel = i == _betHorse;
            string odds = i < HORSE_ODDS.Length ? $"\n×{HORSE_ODDS[i]}" : "";
            GUIStyle bs = sel ? _styleBtnActive : _styleBtn;
            if (GUI.Button(new Rect(px + 14f + i * bw, y, bw - 5f, 52f),
                HORSE_NAMES[i] + odds, bs))
            { _betHorse = i; _errorMsg = ""; }
        }
        y += 62f;

        // ── Cantidad ──
        GUI.Label(new Rect(px + 14f, y, pw, 24f), "Cantidad ($):", _styleLabel);
        y += 28f;

        int[] quick = { 10, 50, 100, 200, 500 };
        float qw = (pw - 28f) / quick.Length;
        for (int i = 0; i < quick.Length; i++)
        {
            GUI.enabled = quick[i] <= _balance;
            if (GUI.Button(new Rect(px + 14f + i * qw, y, qw - 4f, 30f),
                $"${quick[i]}", _styleBtn))
            { _betAmount = quick[i]; _betText = quick[i].ToString(); _errorMsg = ""; }
        }
        GUI.enabled = true;
        y += 38f;

        _betText = GUI.TextField(new Rect(px + 14f, y, pw - 28f, 34f), _betText, 6, _styleInput);
        if (int.TryParse(_betText, out int parsed)) _betAmount = parsed;
        y += 44f;

        // Error
        if (!string.IsNullOrEmpty(_errorMsg))
        {
            _styleError.normal.textColor = new Color(1f, 0.35f, 0.35f);
            GUI.Label(new Rect(px, y, pw, 26f), _errorMsg, _styleError);
        }
        y += 30f;

        // Botones
        float hw = (pw - 28f) * 0.45f;
        if (GUI.Button(new Rect(px + 14f, y, hw, 42f), "← Volver", _styleBtn))
            GoTo(GameScreen.Title);

        if (GUI.Button(new Rect(px + pw - 14f - hw, y, hw, 42f), "¡Apostar!", _styleBtnActive))
            TryBet();
    }

    void TryBet()
    {
        if (_betAmount < MIN_BET)  { _errorMsg = $"Mínimo ${MIN_BET}."; return; }
        if (_betAmount > MAX_BET)  { _errorMsg = $"Máximo ${MAX_BET}."; return; }
        if (_betAmount > _balance) { _errorMsg = "Saldo insuficiente."; return; }

        _balance -= _betAmount;
        SaveBalance();
        GoTo(GameScreen.Racing);
    }

    // ── RESULTADOS ───────────────────────────────────────────────────────
    void DrawResults()
    {
        float sw = UnityEngine.Screen.width, sh = UnityEngine.Screen.height;
        GUI.color = new Color(1, 1, 1, _fadeAlpha);
        DrawBg(0.88f);

        float pw = Mathf.Min(sw * 0.78f, 460f);
        float ph = 360f;
        float px = (sw - pw) * 0.5f;
        float py = (sh - ph) * 0.5f;

        // Panel verde o rojo según resultado
        var panelColor = _playerWon
            ? new Color(0.05f, 0.2f, 0.05f, 0.97f)
            : new Color(0.22f, 0.04f, 0.04f, 0.97f);
        GUI.color = panelColor * new Color(1,1,1,_fadeAlpha);
        GUI.DrawTexture(new Rect(px, py, pw, ph), _texBlack);
        GUI.color = new Color(1,1,1,_fadeAlpha);

        float y = py + 28f;

        // Resultado
        _styleTitle.fontSize = 44;
        _styleTitle.normal.textColor = _playerWon
            ? new Color(1f, 0.88f, 0.1f) : new Color(1f, 0.3f, 0.3f);
        GUI.Label(new Rect(px, y, pw, 60f),
            _playerWon ? "🏆  ¡GANASTE!" : "😞  PERDISTE", _styleTitle);
        _styleTitle.fontSize = 72;
        y += 68f;

        _styleSub.normal.textColor = Color.white;
        GUI.Label(new Rect(px, y, pw, 32f), $"Ganó: {_winnerName}", _styleSub);
        y += 38f;

        _styleLabel.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
        GUI.Label(new Rect(px, y, pw, 26f),
            $"Apostaste ${_betAmount} a {HORSE_NAMES[Mathf.Clamp(_betHorse,0,HORSE_NAMES.Length-1)]}",
            _styleLabel);
        y += 34f;

        _styleLabel.normal.textColor = _playerWon
            ? new Color(0.4f, 1f, 0.4f) : new Color(1f, 0.4f, 0.4f);
        GUI.Label(new Rect(px, y, pw, 26f),
            _playerWon ? $"+ ${_payout}  (×{PAYOUT_MULTIPLIER})" : $"- ${_betAmount}",
            _styleLabel);
        y += 42f;

        _styleSub.normal.textColor = _balance > 0
            ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.4f, 0.4f);
        GUI.Label(new Rect(px, y, pw, 30f), $"Saldo: ${_balance}", _styleSub);
        y += 52f;

        // Botones aparecen tras 1.5s
        if (_resultTimer < 1.5f) { GUI.color = Color.white; return; }
        float ba = Mathf.Clamp01((_resultTimer - 1.5f) / 0.4f) * _fadeAlpha;
        GUI.color = new Color(1,1,1,ba);

        if (_balance <= 0)
        {
            if (GUI.Button(new Rect(px + pw*0.1f, y, pw*0.8f, 44f),
                "Reiniciar saldo ($1000)", _styleBtn))
            { _balance = STARTING_BALANCE; SaveBalance(); GoTo(GameScreen.Title); }
        }
        else
        {
            float hw = (pw - 28f) * 0.46f;
            if (GUI.Button(new Rect(px + 14f, y, hw, 44f), "Inicio", _styleBtn))
                GoTo(GameScreen.Title);
            if (GUI.Button(new Rect(px + pw - 14f - hw, y, hw, 44f),
                "Apostar de nuevo", _styleBtnActive))
                GoTo(GameScreen.Betting);
        }

        GUI.color = Color.white;
    }

    // ════════════════════════════════════════════════════════════════════════
    // HELPERS DE DIBUJADO
    // ════════════════════════════════════════════════════════════════════════
    void DrawBg(float alpha)
    {
        GUI.color = new Color(0, 0, 0, alpha);
        GUI.DrawTexture(new Rect(0, 0, UnityEngine.Screen.width, UnityEngine.Screen.height), _texBlack);
        GUI.color = Color.white;
    }

    void DrawPanel(float x, float y, float w, float h)
    {
        GUI.color = new Color(0.1f, 0.1f, 0.16f, 0.97f);
        GUI.DrawTexture(new Rect(x, y, w, h), _texBlack);
        GUI.color = Color.white;
    }

    // ════════════════════════════════════════════════════════════════════════
    // ESTILOS
    // ════════════════════════════════════════════════════════════════════════
    void EnsureStyles()
    {
        if (_stylesReady) return;
        _stylesReady = true;

        _texBlack = MakeTex(Color.black);
        _texGold  = MakeTex(new Color(0.8f, 0.6f, 0.05f));
        _texGray  = MakeTex(new Color(0.25f, 0.25f, 0.35f));
        _texGreen = MakeTex(new Color(0.1f, 0.5f, 0.1f));
        _texRed   = MakeTex(new Color(0.5f, 0.1f, 0.1f));

        _styleTitle = new GUIStyle(GUI.skin.label)
            { fontSize = 72, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

        _styleSub = new GUIStyle(GUI.skin.label)
            { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

        _styleLabel = new GUIStyle(GUI.skin.label)
            { fontSize = 16, fontStyle = FontStyle.Bold };
        _styleLabel.normal.textColor = Color.white;

        _styleSmall = new GUIStyle(GUI.skin.label)
            { fontSize = 18, alignment = TextAnchor.MiddleCenter };

        _styleBtn = new GUIStyle(GUI.skin.button)
            { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _styleBtn.normal.background = _texGray;
        _styleBtn.hover.background  = _texGold;
        _styleBtn.normal.textColor  = Color.white;

        _styleBtnActive = new GUIStyle(_styleBtn);
        _styleBtnActive.normal.background = _texGold;
        _styleBtnActive.normal.textColor  = Color.black;

        _styleInput = new GUIStyle(GUI.skin.textField)
            { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        _styleInput.normal.textColor = Color.white;

        _styleError = new GUIStyle(GUI.skin.label)
            { fontSize = 14, alignment = TextAnchor.MiddleCenter };
    }

    Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }
}
