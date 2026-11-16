using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public GameObject playerPrefab;
    public Transform playerSpawnPoint;
    public bool isGameOver;
    public float score, scoreMultiplier = 1;
    public Transform cameraTransform;
    public Vector3 cameraOffset = new Vector3(0, 4.2f, -7);
    public float cameraSmooth = 8;
    public PlayerController Player { get; private set; }
    public bool IsRunning => started && !isGameOver && !paused;
    public int Pickups { get; private set; }
    public int Best { get; private set; }
    bool started, paused;
    GUIStyle title, body, small, button;

    void Awake()
    {
        Instance = this; Time.timeScale = 1;
        Best = PlayerPrefs.GetInt("RunnerBest", 0);
        var floor = GameObject.Find("Floor");
        if (floor != null) floor.SetActive(false);
        var actor = playerPrefab != null ? Instantiate(playerPrefab) : new GameObject("Player");
        actor.transform.position = playerSpawnPoint != null ? playerSpawnPoint.position : new Vector3(0, .05f, 0);
        Player = actor.GetComponent<PlayerController>();
        if (Player == null) Player = actor.AddComponent<PlayerController>();
        if (actor.GetComponent<RunnerVisual>() == null) actor.AddComponent<RunnerVisual>();
        if (cameraTransform == null) cameraTransform = Camera.main.transform;
        cameraOffset = new Vector3(0, 4.2f, -7);
        cameraTransform.GetComponent<Camera>().fieldOfView = 62;
        cameraTransform.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        cameraTransform.GetComponent<Camera>().backgroundColor = new Color(.055f, .065f, .13f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.08f, .09f, .17f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .009f;
        RenderSettings.ambientLight = new Color(.65f, .68f, .85f);
        gameObject.AddComponent<ForestLighting>().Initialize(cameraTransform.GetComponent<Camera>());
        UpdateCamera(true);
    }
    void Update()
    {
        if (!started && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) StartRun();
        else if (Input.GetKeyDown(KeyCode.Escape) && started && !isGameOver) TogglePause();
        if (isGameOver && Input.GetKeyDown(KeyCode.R)) RestartGame();
        if (IsRunning) score = Mathf.Max(0, Player.transform.position.z) * scoreMultiplier + Pickups * 10;
    }
    void LateUpdate() { UpdateCamera(false); }
    void UpdateCamera(bool snap)
    {
        Vector3 p = Player.transform.position;
        Vector3 target = new Vector3(p.x * .25f, Mathf.Max(0, p.y) * .2f, p.z) + cameraOffset;
        cameraTransform.position = snap ? target : Vector3.Lerp(cameraTransform.position, target, 1 - Mathf.Exp(-cameraSmooth * Time.unscaledDeltaTime));
        cameraTransform.LookAt(new Vector3(p.x * .3f, 1.3f, p.z + 7));
    }
    public void StartRun() { started = true; paused = false; Time.timeScale = 1; }
    public void TogglePause() { paused = !paused; Time.timeScale = paused ? 0 : 1; }
    public void AddPickup() { if (IsRunning) Pickups++; }
    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;
        DeathSplash.Emit(Player.transform.position);
        Best = Mathf.Max(Best, Mathf.FloorToInt(score));
        PlayerPrefs.SetInt("RunnerBest", Best); PlayerPrefs.Save();
    }
    public void RestartGame() { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    void OnGUI()
    {
        if (title == null)
        {
            title = new GUIStyle(GUI.skin.label) { fontSize = 42, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = new Color(1, .91f, .64f);
            body = new GUIStyle(GUI.skin.label) { fontSize = 21, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small = new GUIStyle(body) { fontSize = 16 };
            button = new GUIStyle(GUI.skin.button) { fontSize = 23 };
        }
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2), Quaternion.identity, Vector3.one * scale);
        GUI.backgroundColor=new Color(.18f,.25f,.15f,.95f);
        GUI.Box(new Rect(24, 20, 280, 100), GUIContent.none);
        GUI.Label(new Rect(30, 26, 268, 40), $"СЧЁТ  {Mathf.FloorToInt(score):00000}", body);
        GUI.Label(new Rect(30, 70, 268, 34), $"Кристаллы: {Pickups}   Рекорд: {Best}", small);
        if (IsRunning)
        {
            if (GUI.Button(new Rect(1130, 24, 120, 44), "Пауза", button)) TogglePause();
            GUI.Label(new Rect(280, 670, 720, 30), "A/D или ←/→ — дорожки     Space — прыжок     S/↓ — подкат", small);
        }
        else
        {
            GUI.Box(new Rect(315, 180, 650, 360), GUIContent.none);
            GUI.Label(new Rect(330, 200, 620, 65), isGameOver ? "ПОЙМАЛИ!" : paused ? "ПАУЗА" : "BOYKISSER RUN", title);
            GUI.Label(new Rect(355, 275, 570, 95), isGameOver ? $"Счёт: {Mathf.FloorToInt(score)}   •   Рекорд: {Best}" : "Лесной забег\nПерепрыгивай брёвна и провалы, скользи под ветками.\nСобирай розовые кристаллы!", body);
            if (GUI.Button(new Rect(460, 395, 360, 60), isGameOver ? "Ещё раз  [R]" : paused ? "Продолжить" : "Бежать!  [Space]", button))
            {
                if (isGameOver) RestartGame(); else if (paused) TogglePause(); else StartRun();
            }
            GUI.Label(new Rect(330, 475, 620, 40), "A/D • ←/→    Прыжок: Space/W/↑    Подкат: S/↓/Ctrl", small);
            GUI.Label(new Rect(250, 565, 780, 50), "Модель: Boykisser Furry — ХЗ / svecovarhip (Sketchfab)\nНекоммерческий прототип • Источник и условия: ATTRIBUTION.txt", small);
        }
    }
    void OnDestroy() { Time.timeScale = 1; if (Instance == this) Instance = null; }
}
