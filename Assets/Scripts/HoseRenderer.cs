using UnityEngine;

// Draws a hose from the fire truck to the firefighter. Put it on the Fire Truck.
[RequireComponent(typeof(LineRenderer))]
public class HoseRenderer : MonoBehaviour
{
    const int Points = 32;
    // Where the nozzle sits relative to the firefighter when the Player has no HosePoint child.
    public static readonly Vector3 DefaultNozzleOffset = new Vector3(0.74f, -0.03f, 0f);

    public Transform player;
    public Transform hosePoint;
    public Color hoseColor = new Color(0.55f, 0.1f, 0.1f, 1f);
    public float width = 0.08f;
    [Tooltip("How far the hose hangs below a straight line, as a fraction of its length.")]
    public float slack = 0.35f;

    LineRenderer line;
    SpriteRenderer truckSprite;
    SpriteRenderer playerSprite;
    Transform coupling;
    readonly Vector3[] positions = new Vector3[Points];

    void Awake() => Init(GetComponent<SpriteRenderer>());

    // Also used by the edit-mode preview, where Awake does not run and the truck is a separate object.
    public void Init(SpriteRenderer truck)
    {
        line = GetComponent<LineRenderer>();
        truckSprite = truck;

        line.sharedMaterial = Fx.Material;
        line.useWorldSpace = true;
        line.positionCount = Points;
        line.widthMultiplier = width;
        line.startColor = hoseColor;
        line.endColor = Color.Lerp(hoseColor, Color.white, 0.12f);
        line.numCapVertices = 3;
        line.numCornerVertices = 3;
        line.alignment = LineAlignment.View;

        var c = new GameObject("Hose Coupling").AddComponent<SpriteRenderer>();
        c.sprite = Fx.WhiteSprite;
        c.color = new Color(0.25f, 0.25f, 0.28f, 1f);
        c.transform.localScale = new Vector3(0.16f, 0.16f, 1f);
        coupling = c.transform;
    }

    public Transform Coupling => coupling;

    public void Bind(Transform playerTransform, Transform nozzle)
    {
        player = playerTransform;
        hosePoint = nozzle;
        playerSprite = player != null ? player.GetComponent<SpriteRenderer>() : null;

        int order = playerSprite != null ? playerSprite.sortingOrder - 1 : 3;
        line.sortingOrder = order;
        coupling.GetComponent<SpriteRenderer>().sortingOrder = order + 1;
    }

    void OnDestroy()
    {
        if (coupling != null) Destroy(coupling.gameObject);
    }

    void LateUpdate() => Redraw();

    public void Redraw()
    {
        if (player == null)
        {
            line.enabled = false;
            return;
        }
        line.enabled = true;

        Vector3 start = TruckOutlet();
        Vector3 end = HandPosition();
        coupling.position = start;

        float ground = GroundY();
        float length = Vector2.Distance(start, end);
        Vector3 control = (start + end) * 0.5f + Vector3.down * (length * slack + 0.5f);

        for (int i = 0; i < Points; i++)
        {
            float t = (float)i / (Points - 1);
            float u = 1f - t;
            Vector3 p = u * u * start + 2f * u * t * control + t * t * end;
            // The hose lies on the ground instead of passing through it.
            p.y = Mathf.Max(p.y, ground);
            p.z = 0f;
            positions[i] = p;
        }
        line.SetPositions(positions);
    }

    // Outlet on the side of the truck that faces the firefighter.
    Vector3 TruckOutlet()
    {
        if (truckSprite == null) return transform.position;
        Bounds b = truckSprite.bounds;
        float side = Mathf.Sign(player.position.x - b.center.x);
        return new Vector3(b.center.x + side * b.extents.x * 0.55f, b.min.y + b.size.y * 0.35f, 0f);
    }

    // The hose enters the firefighter just behind the nozzle.
    Vector3 HandPosition()
    {
        Vector3 nozzle = hosePoint != null ? hosePoint.position : player.TransformPoint(DefaultNozzleOffset);
        float facing = Mathf.Sign(nozzle.x - player.position.x);
        if (facing == 0f) facing = 1f;
        return new Vector3(nozzle.x - facing * 0.45f, nozzle.y - 0.05f, 0f);
    }

    float GroundY()
    {
        float y = float.MaxValue;
        if (truckSprite != null) y = Mathf.Min(y, truckSprite.bounds.min.y);
        if (playerSprite != null) y = Mathf.Min(y, playerSprite.bounds.min.y);
        return (y == float.MaxValue ? player.position.y : y) + 0.05f;
    }
}
