using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 10f, laneDistance = 3f, jumpForce = 10f, gravity = -26f;
    public float slideDuration = .8f, slideColliderHeight = .65f;
    public bool Alive { get; private set; } = true;
    public bool Grounded => controller.isGrounded;
    public float Speed => Mathf.Min(22f, moveSpeed + transform.position.z * .006f);
    public int Lane { get; private set; } = 1;
    CharacterController controller;
    float velocityY, slideTimer;
    Vector2 touchStart;
    bool trackingTouch;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.height = 1.85f; controller.radius = .3f;
        controller.center = Vector3.up * .925f;
        controller.stepOffset = .1f; controller.skinWidth = .025f;
    }
    void Update()
    {
        if (!Alive || !GameManager.Instance.IsRunning) return;
        bool left = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
        bool right = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
        bool jump = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        bool slide = Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C);
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began) { touchStart = touch.position; trackingTouch = true; }
            if (trackingTouch && (touch.position - touchStart).magnitude > 50f)
            {
                Vector2 delta = touch.position - touchStart;
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) { left |= delta.x < 0; right |= delta.x > 0; }
                else { jump |= delta.y > 0; slide |= delta.y < 0; }
                trackingTouch = false;
            }
        }
        if (left) SetLane(Lane - 1);
        if (right) SetLane(Lane + 1);
        if (Grounded && velocityY < 0) velocityY = -2f;
        if (jump) Jump();
        if (slide) Slide();
        slideTimer = Mathf.Max(0, slideTimer - Time.deltaTime);
        float height = IsSliding() ? slideColliderHeight : 1.85f;
        controller.height = height; controller.center = Vector3.up * (height * .5f);
        velocityY += gravity * Time.deltaTime;
        float x = Mathf.MoveTowards(transform.position.x, (Lane - 1) * laneDistance, 18f * RunnerProfile.Sensitivity * Time.deltaTime);
        controller.Move(new Vector3(x - transform.position.x, velocityY * Time.deltaTime, Speed * Time.deltaTime));
        if (transform.position.y < -4) Die();
    }
    public bool IsSliding() => slideTimer > 0;
    public void RespawnAfterObstacle()
    {
        controller.enabled=false;
        transform.position=new Vector3(transform.position.x,.05f,transform.position.z+3);
        controller.enabled=true;
        Alive=true;
        slideTimer=0;
        velocityY=0;
    }
    public void SetLane(int lane) { Lane = Mathf.Clamp(lane, 0, 2); }
    public void Jump() { if (Alive && Grounded) { slideTimer = 0; velocityY = jumpForce; GameManager.Instance.Audio.Jump(); } }
    public void Slide() { if (Alive && Grounded && !IsSliding()) slideTimer = slideDuration; }
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.GetComponentInParent<Obstacle>() != null) Die();
    }
    void OnTriggerEnter(Collider other)
    {
        if (!Alive) return;
        if (other.TryGetComponent<RunnerPickup>(out var pickup)) pickup.Collect();
        else if (other.GetComponentInParent<Obstacle>() != null) Die();
    }
    public void Die()
    {
        if (!Alive) return;
        Alive = false; GameManager.Instance.GameOver();
    }
}
