using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 10f;
    public float laneDistance = 3f; // Расстояние между дорожками
    private int currentLane = 1; // 0 = left, 1 = middle, 2 = right
    private Vector3 targetPosition;

    [Header("Jump Settings")]
    public float jumpForce = 10f;
    public float gravity = -20f;
    private bool isGrounded = true;
    private float verticalVelocity = 0f;

    [Header("Slide Settings")]
    public float slideDuration = 1f;
    public float slideColliderHeight = 0.5f;
    private bool isSliding = false;
    private float slideTimer = 0f;
    private float originalHeight;
    private Vector3 originalCenter;

    private CharacterController characterController;
    private CapsuleCollider capsuleCollider;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        if (characterController == null)
        {
            characterController = gameObject.AddComponent<CharacterController>();
        }

        capsuleCollider = GetComponent<CapsuleCollider>();
        if (capsuleCollider != null)
        {
            originalHeight = capsuleCollider.height;
            originalCenter = capsuleCollider.center;
        }
        else if (characterController != null)
        {
            originalHeight = characterController.height;
            originalCenter = characterController.center;
        }

        targetPosition = transform.position;
    }

    void Update()
    {
        HandleInput();
        HandleSlide();
        HandleMovement();
        HandleGravity();
    }

    void HandleInput()
    {
        // Движение влево (A или Left Arrow)
        bool leftInput = false;
        bool rightInput = false;
        bool jumpInput = false;
        bool slideInput = false;

        // Пробуем получить инпут через старый Input Manager
        try
        {
            leftInput = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
            rightInput = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
            jumpInput = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W);
            slideInput = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C);
        }
        catch
        {
            // Если старый Input Manager не работает, логируем
            Debug.LogWarning("Input Manager not available. Enable it in Project Settings -> Player -> Active Input Handling");
        }

        // Движение влево
        if (leftInput)
        {
            if (currentLane > 0)
            {
                currentLane--;
                UpdateTargetPosition();
                Debug.Log("Moving LEFT to lane: " + currentLane);
            }
        }

        // Движение вправо
        if (rightInput)
        {
            if (currentLane < 2)
            {
                currentLane++;
                UpdateTargetPosition();
                Debug.Log("Moving RIGHT to lane: " + currentLane);
            }
        }

        // Прыжок
        if (jumpInput && isGrounded && !isSliding)
        {
            Jump();
            Debug.Log("JUMP!");
        }

        // Подкат
        if (slideInput && isGrounded && !isSliding)
        {
            StartSlide();
            Debug.Log("SLIDE!");
        }
    }

    void UpdateTargetPosition()
    {
        float xPosition = (currentLane - 1) * laneDistance; // -3, 0, 3
        targetPosition = new Vector3(xPosition, transform.position.y, transform.position.z);
    }

    void HandleMovement()
    {
        // Плавное движение к целевой позиции по X
        Vector3 currentPos = transform.position;
        float newX = Mathf.Lerp(currentPos.x, targetPosition.x, Time.deltaTime * moveSpeed);
        
        // Автоматическое движение вперед
        float moveZ = moveSpeed * Time.deltaTime;
        
        Vector3 moveVector = new Vector3(newX - currentPos.x, verticalVelocity * Time.deltaTime, moveZ);
        characterController.Move(moveVector);
    }

    void HandleGravity()
    {
        if (characterController.isGrounded)
        {
            isGrounded = true;
            verticalVelocity = -1f; // Небольшое значение чтобы держать на земле
        }
        else
        {
            isGrounded = false;
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    void Jump()
    {
        verticalVelocity = jumpForce;
        isGrounded = false;
    }

    void StartSlide()
    {
        isSliding = true;
        slideTimer = slideDuration;

        // Уменьшаем коллайдер
        if (characterController != null)
        {
            characterController.height = slideColliderHeight;
            characterController.center = new Vector3(0, slideColliderHeight / 2, 0);
        }

        if (capsuleCollider != null)
        {
            capsuleCollider.height = slideColliderHeight;
            capsuleCollider.center = new Vector3(0, slideColliderHeight / 2, 0);
        }
    }

    void HandleSlide()
    {
        if (isSliding)
        {
            slideTimer -= Time.deltaTime;
            if (slideTimer <= 0f)
            {
                EndSlide();
            }
        }
    }

    void EndSlide()
    {
        isSliding = false;

        // Восстанавливаем коллайдер
        if (characterController != null)
        {
            characterController.height = originalHeight;
            characterController.center = originalCenter;
        }

        if (capsuleCollider != null)
        {
            capsuleCollider.height = originalHeight;
            capsuleCollider.center = originalCenter;
        }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Проверка столкновения с препятствиями
        if (hit.gameObject.CompareTag("Obstacle"))
        {
            Die();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Obstacle") || other.CompareTag("FlyingObstacle"))
        {
            Die();
        }
        
        if (other.CompareTag("Gap") && isGrounded)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log("Player Died!");
        // Здесь можно добавить перезапуск игры
        gameObject.SetActive(false);
    }

    public bool IsSliding()
    {
        return isSliding;
    }
}
