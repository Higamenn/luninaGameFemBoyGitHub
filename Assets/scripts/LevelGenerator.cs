using UnityEngine;
using System.Collections.Generic;

public class LevelGenerator : MonoBehaviour
{
    [Header("Road Settings")]
    public GameObject roadSegmentPrefab;
    public int initialSegments = 5;
    public float segmentLength = 20f;
    public float roadWidth = 9f; // 3 дорожки по 3 единицы
    
    [Header("Obstacle Settings")]
    public GameObject groundObstaclePrefab; // Кусты
    public GameObject flyingObstaclePrefab; // Летящие объекты
    public GameObject gapPrefab; // Пропасти
    
    [Header("Generation Settings")]
    public float spawnDistance = 100f; // Расстояние для генерации новых сегментов
    public Transform player;
    
    [Header("Obstacle Probability")]
    [Range(0f, 1f)] public float obstacleChance = 0.3f;
    [Range(0f, 1f)] public float flyingObstacleChance = 0.2f;
    [Range(0f, 1f)] public float gapChance = 0.15f;
    
    private List<GameObject> activeSegments = new List<GameObject>();
    private float nextSegmentZ = 0f;
    private int segmentCounter = 0;
    
    private float[] lanePositions = { -3f, 0f, 3f }; // Позиции трех дорожек

    void Start()
    {
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
        }
        
        // Генерируем начальные сегменты
        for (int i = 0; i < initialSegments; i++)
        {
            SpawnSegment(false); // Первые сегменты без препятствий
        }
        
        // Начинаем генерировать с препятствиями
        for (int i = 0; i < 3; i++)
        {
            SpawnSegment(true);
        }
    }

    void Update()
    {
        if (player == null) return;
        
        // Генерируем новые сегменты по мере продвижения
        if (nextSegmentZ - player.position.z < spawnDistance)
        {
            SpawnSegment(true);
        }
        
        // Удаляем старые сегменты
        CleanupOldSegments();
    }

    void SpawnSegment(bool withObstacles)
    {
        Vector3 spawnPosition = new Vector3(0, 0, nextSegmentZ);
        
        // Создаем сегмент дороги
        GameObject segment = null;
        if (roadSegmentPrefab != null)
        {
            segment = Instantiate(roadSegmentPrefab, spawnPosition, Quaternion.identity);
            segment.transform.parent = transform;
        }
        else
        {
            // Если префаб не назначен, создаем простой пол
            segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.transform.position = spawnPosition;
            segment.transform.localScale = new Vector3(roadWidth, 0.2f, segmentLength);
            segment.name = "RoadSegment_" + segmentCounter;
            segment.transform.parent = transform;
        }
        
        activeSegments.Add(segment);
        
        // Добавляем препятствия
        if (withObstacles && segmentCounter > 2)
        {
            GenerateObstacles(spawnPosition);
        }
        
        nextSegmentZ += segmentLength;
        segmentCounter++;
    }

    void GenerateObstacles(Vector3 segmentPosition)
    {
        // Случайный выбор типа препятствия
        float rand = Random.value;
        
        if (rand < gapChance)
        {
            // Создаем пропасть
            SpawnGap(segmentPosition);
        }
        else if (rand < gapChance + flyingObstacleChance)
        {
            // Создаем летящий объект
            SpawnFlyingObstacle(segmentPosition);
        }
        else if (rand < gapChance + flyingObstacleChance + obstacleChance)
        {
            // Создаем наземное препятствие
            SpawnGroundObstacle(segmentPosition);
        }
    }

    void SpawnGroundObstacle(Vector3 segmentPosition)
    {
        // Выбираем случайную дорожку
        int laneIndex = Random.Range(0, 3);
        float xPosition = lanePositions[laneIndex];
        
        // Случайная позиция вдоль сегмента
        float zOffset = Random.Range(5f, segmentLength - 5f);
        Vector3 obstaclePos = new Vector3(xPosition, 0.5f, segmentPosition.z + zOffset);
        
        GameObject obstacle = null;
        if (groundObstaclePrefab != null)
        {
            obstacle = Instantiate(groundObstaclePrefab, obstaclePos, Quaternion.identity);
        }
        else
        {
            // Создаем простой куб-препятствие
            obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.transform.position = obstaclePos;
            obstacle.transform.localScale = new Vector3(1f, 1f, 1f);
            obstacle.GetComponent<Renderer>().material.color = Color.red;
        }
        
        obstacle.tag = "Obstacle";
        obstacle.AddComponent<BoxCollider>().isTrigger = true;
        
        if (obstacle.GetComponent<Obstacle>() == null)
        {
            Obstacle obstacleScript = obstacle.AddComponent<Obstacle>();
            obstacleScript.obstacleType = Obstacle.ObstacleType.Ground;
        }
        
        obstacle.transform.parent = transform;
    }

    void SpawnFlyingObstacle(Vector3 segmentPosition)
    {
        // Выбираем случайную дорожку
        int laneIndex = Random.Range(0, 3);
        float xPosition = lanePositions[laneIndex];
        
        // Случайная позиция вдоль сегмента
        float zOffset = Random.Range(5f, segmentLength - 5f);
        Vector3 obstaclePos = new Vector3(xPosition, 1.5f, segmentPosition.z + zOffset);
        
        GameObject obstacle = null;
        if (flyingObstaclePrefab != null)
        {
            obstacle = Instantiate(flyingObstaclePrefab, obstaclePos, Quaternion.identity);
        }
        else
        {
            // Создаем простой куб
            obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.transform.position = obstaclePos;
            obstacle.transform.localScale = new Vector3(1.5f, 0.5f, 1f);
            obstacle.GetComponent<Renderer>().material.color = Color.yellow;
        }
        
        obstacle.tag = "FlyingObstacle";
        obstacle.AddComponent<BoxCollider>().isTrigger = true;
        
        if (obstacle.GetComponent<FlyingObstacle>() == null)
        {
            obstacle.AddComponent<FlyingObstacle>();
        }
        
        obstacle.transform.parent = transform;
    }

    void SpawnGap(Vector3 segmentPosition)
    {
        // Выбираем случайную дорожку
        int laneIndex = Random.Range(0, 3);
        float xPosition = lanePositions[laneIndex];
        
        // Пропасть занимает часть сегмента
        float gapLength = Random.Range(3f, 6f);
        float zOffset = Random.Range(5f, segmentLength - 10f);
        Vector3 gapPos = new Vector3(xPosition, -0.5f, segmentPosition.z + zOffset);
        
        GameObject gap = null;
        if (gapPrefab != null)
        {
            gap = Instantiate(gapPrefab, gapPos, Quaternion.identity);
        }
        else
        {
            // Создаем триггер-зону для пропасти
            gap = new GameObject("Gap");
            gap.transform.position = gapPos;
            BoxCollider col = gap.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(2.5f, 2f, gapLength);
            
            // Визуализация (можно убрать)
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.parent = gap.transform;
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(2.5f, 0.1f, gapLength);
            visual.GetComponent<Renderer>().material.color = Color.black;
            Destroy(visual.GetComponent<Collider>());
        }
        
        gap.tag = "Gap";
        
        if (gap.GetComponent<Obstacle>() == null)
        {
            Obstacle obstacleScript = gap.AddComponent<Obstacle>();
            obstacleScript.obstacleType = Obstacle.ObstacleType.Gap;
        }
        
        gap.transform.parent = transform;
    }

    void CleanupOldSegments()
    {
        if (player == null) return;
        
        // Удаляем сегменты, которые далеко позади игрока
        for (int i = activeSegments.Count - 1; i >= 0; i--)
        {
            if (activeSegments[i] != null && 
                activeSegments[i].transform.position.z < player.position.z - 50f)
            {
                Destroy(activeSegments[i]);
                activeSegments.RemoveAt(i);
            }
        }
    }
}
