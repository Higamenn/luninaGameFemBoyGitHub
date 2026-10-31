using UnityEngine;

public class FlyingObstacle : MonoBehaviour
{
    public float moveSpeed = 15f; // Скорость движения к игроку
    public float height = 2f; // Высота полета

    void Start()
    {
        gameObject.tag = "FlyingObstacle";
        
        // Устанавливаем высоту
        Vector3 pos = transform.position;
        pos.y = height;
        transform.position = pos;
    }

    void Update()
    {
        // Движение к игроку (назад по Z)
        transform.Translate(Vector3.back * moveSpeed * Time.deltaTime, Space.World);
        
        // Удаляем если улетел за игрока
        if (transform.position.z < -10f)
        {
            Destroy(gameObject);
        }
    }
}
