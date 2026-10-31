using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    
    [Header("Player")]
    public GameObject playerPrefab;
    public Transform playerSpawnPoint;
    private GameObject currentPlayer;
    
    [Header("Game State")]
    public bool isGameOver = false;
    public float score = 0f;
    public float scoreMultiplier = 1f;
    
    [Header("Camera")]
    public Transform cameraTransform;
    public Vector3 cameraOffset = new Vector3(0, 5, -10);
    public float cameraSmooth = 5f;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (cameraTransform == null)
        {
            cameraTransform = Camera.main?.transform;
        }
        
        StartGame();
    }

    void Update()
    {
        if (!isGameOver && currentPlayer != null)
        {
            // Увеличиваем счет
            score += Time.deltaTime * scoreMultiplier;
            
            // Камера следует за игроком
            UpdateCamera();
        }
        
        // Перезапуск по R
        if (isGameOver && Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }
    }

    void StartGame()
    {
        isGameOver = false;
        score = 0f;
        
        // Спавним игрока
        Vector3 spawnPos = playerSpawnPoint != null ? playerSpawnPoint.position : new Vector3(0, 1, 0);
        
        if (playerPrefab != null)
        {
            currentPlayer = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            // Создаем капсулу игрока если префаб не назначен
            currentPlayer = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            currentPlayer.name = "Player";
            currentPlayer.tag = "Player";
            currentPlayer.transform.position = spawnPos;
            currentPlayer.transform.localScale = new Vector3(1, 1, 1);
            
            // Добавляем компоненты
            Destroy(currentPlayer.GetComponent<Collider>());
            CharacterController cc = currentPlayer.AddComponent<CharacterController>();
            cc.radius = 0.5f;
            cc.height = 2f;
            cc.center = new Vector3(0, 1, 0);
            
            currentPlayer.AddComponent<PlayerController>();
            
            // Добавляем триггер для детекции препятствий
            CapsuleCollider trigger = currentPlayer.AddComponent<CapsuleCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.5f;
            trigger.height = 2f;
            trigger.center = new Vector3(0, 1, 0);
        }
    }

    void UpdateCamera()
    {
        if (cameraTransform != null && currentPlayer != null)
        {
            Vector3 targetPos = currentPlayer.transform.position + cameraOffset;
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, targetPos, Time.deltaTime * cameraSmooth);
            cameraTransform.LookAt(currentPlayer.transform.position + Vector3.up);
        }
    }

    public void GameOver()
    {
        isGameOver = true;
        Debug.Log("Game Over! Score: " + Mathf.FloorToInt(score));
        Debug.Log("Press R to restart");
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void OnGUI()
    {
        // Простой UI для отображения счета
        GUI.Label(new Rect(10, 10, 200, 30), "Score: " + Mathf.FloorToInt(score));
        
        if (isGameOver)
        {
            GUI.Label(new Rect(Screen.width / 2 - 100, Screen.height / 2 - 50, 200, 50), "GAME OVER!");
            GUI.Label(new Rect(Screen.width / 2 - 100, Screen.height / 2, 200, 50), "Press R to Restart");
        }
    }
}
