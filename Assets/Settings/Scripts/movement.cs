
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 3f;

    [Header("Aiming")]
    public float steepAimAngle = 70f;
    public float aimTurnSpeed = 360f;

    [Header("Water Spraying")]
    public WaterSprayer waterSprayer;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private float horizontalInput;
    private float aimInput;

    private int facingDirection = 1;
    private float aimAngle;

    private Vector3 hoseRightPosition;

    public int FacingDirection => facingDirection;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        rb.freezeRotation = true;

        // Remember the original HosePoint position.
        if (waterSprayer != null && waterSprayer.hosePoint != null)
        {
            hoseRightPosition = waterSprayer.hosePoint.localPosition;
        }
    }

    void Update()
    {
        bool blocked = LevelManager.InputBlocked;
        horizontalInput = blocked ? 0f : Input.GetAxisRaw("Horizontal");
        aimInput = blocked ? 0f : Input.GetAxisRaw("Vertical");

        if (horizontalInput < 0)
        {
            facingDirection = -1;
        }
        else if (horizontalInput > 0)
        {
            facingDirection = 1;
        }

        spriteRenderer.flipX = facingDirection == -1;

        if (waterSprayer != null && waterSprayer.hosePoint != null)
        {
            // Mirror the HosePoint's horizontal position.
            Vector3 hosePosition = hoseRightPosition;
            hosePosition.x *= facingDirection;

            waterSprayer.hosePoint.localPosition = hosePosition;

            // Up/Down aims 45 degrees while walking, or steeper when standing still.
            float targetAngle = 0f;
            if (aimInput != 0f)
                targetAngle = Mathf.Sign(aimInput) * (horizontalInput == 0f ? steepAimAngle : 45f);
            aimAngle = Mathf.MoveTowards(aimAngle, targetAngle, aimTurnSpeed * Time.deltaTime);

            float radians = aimAngle * Mathf.Deg2Rad;
            Vector2 aimDirection = new Vector2(
                facingDirection * Mathf.Cos(radians),
                Mathf.Sin(radians)
            );

            waterSprayer.SetAimDirection(aimDirection);

            waterSprayer.SetSpraying(
                !blocked && Input.GetKey(KeyCode.Space)
            );
        }
    }

    void FixedUpdate()
    {
        float speed = moveSpeed + Upgrades.MoveSpeedBonus;
        rb.linearVelocity = new Vector2(
            horizontalInput * speed,
            rb.linearVelocity.y
        );

        KeepOnScreen();
    }

    // Stops the firefighter from walking off the edge of the camera view.
    void KeepOnScreen()
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        float halfWidth = cam.orthographicSize * cam.aspect;
        float margin = spriteRenderer.bounds.extents.x;
        float minX = cam.transform.position.x - halfWidth + margin;
        float maxX = cam.transform.position.x + halfWidth - margin;

        Vector2 pos = rb.position;
        if (pos.x < minX || pos.x > maxX)
        {
            pos.x = Mathf.Clamp(pos.x, minX, maxX);
            rb.position = pos;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }
}
