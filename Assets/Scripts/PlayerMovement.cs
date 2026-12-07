using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 3f;
    public WaterSprayer waterSprayer;

    Rigidbody2D rb;
    SpriteRenderer spriteRenderer;
    float horizontalInput;
    int facing = 1; // 1 = right, -1 = left
    Vector3 hoseStartPosition;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb.freezeRotation = true;
        hoseStartPosition = waterSprayer.hosePoint.localPosition;
    }

    void Update()
    {
        // can't move when the game is over or the shop is open
        if (GameManager.gameOver || GameManager.shopOpen)
        {
            horizontalInput = 0;
            waterSprayer.isSpraying = false;
            return;
        }

        horizontalInput = Input.GetAxisRaw("Horizontal");
        float upDown = Input.GetAxisRaw("Vertical");

        if (horizontalInput < 0) facing = -1;
        if (horizontalInput > 0) facing = 1;
        spriteRenderer.flipX = facing == -1;

        // move the hose to the other side when facing left
        Vector3 hosePos = hoseStartPosition;
        hosePos.x = hosePos.x * facing;
        waterSprayer.hosePoint.localPosition = hosePos;

        // aim straight, up or down (steeper when standing still)
        float angle = 0;
        if (upDown != 0)
        {
            if (horizontalInput == 0) angle = 70 * upDown;
            else angle = 45 * upDown;
        }
        float radians = angle * Mathf.Deg2Rad;
        waterSprayer.aimDirection = new Vector2(facing * Mathf.Cos(radians), Mathf.Sin(radians));

        waterSprayer.isSpraying = Input.GetKey(KeyCode.Space);
    }

    void FixedUpdate()
    {
        float speed = moveSpeed + GameManager.bootsUpgrade * 0.7f;
        rb.linearVelocity = new Vector2(horizontalInput * speed, rb.linearVelocity.y);

        // stop the player from walking off the screen
        float screenEdge = Camera.main.orthographicSize * Camera.main.aspect - 0.5f;
        Vector2 pos = rb.position;
        pos.x = Mathf.Clamp(pos.x, -screenEdge, screenEdge);
        rb.position = pos;
    }
}
