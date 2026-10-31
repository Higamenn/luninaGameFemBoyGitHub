using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public enum ObstacleType
    {
        Ground,      // Кусты - прыгать
        Flying,      // Летящие - подкат
        Gap          // Пропасть - прыгать
    }

    public ObstacleType obstacleType = ObstacleType.Ground;

    void Start()
    {
        // Устанавливаем соответствующий тег
        switch (obstacleType)
        {
            case ObstacleType.Ground:
                gameObject.tag = "Obstacle";
                break;
            case ObstacleType.Flying:
                gameObject.tag = "FlyingObstacle";
                break;
            case ObstacleType.Gap:
                gameObject.tag = "Gap";
                break;
        }
    }
}
