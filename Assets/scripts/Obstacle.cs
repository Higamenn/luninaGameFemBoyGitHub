using UnityEngine;
public class Obstacle : MonoBehaviour
{
    public enum ObstacleType { Ground, Flying, Gap }
    public ObstacleType obstacleType;
}
