using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class WaterSprayer : MonoBehaviour
{
    const int Segments = 24;

    [Header("Water Settings")]
    public Transform hosePoint;
    [Tooltip("Base range before upgrades.")]
    public float waterRange = 5f;
    [Tooltip("How much the stream droops over distance.")]
    public float gravitySag = 0.012f;
    [Tooltip("How fast the stream shoots out / flies away, in units per second.")]
    public float streamSpeed = 30f;

    [Header("Water Appearance")]
    [Tooltip("Base width before upgrades.")]
    public float waterWidth = 0.12f;

    public Color waterStartColor = new Color(0.2f, 0.75f, 1f, 1f);
    public Color waterEndColor = new Color(0.2f, 0.75f, 1f, 0.9f);

    private LineRenderer waterLine;
    private Rigidbody2D playerBody;
    private ParticleSystem splash;
    private ParticleSystem nozzleMist;

    private Vector2 aimDirection = Vector2.right;
    private bool isSpraying;

    // The stream is drawn between tail and head distances along the arc.
    private float headDistance;
    private float tailDistance;
    private Vector2 releaseOrigin;
    private Vector2 releaseDirection;

    private readonly Vector3[] points = new Vector3[Segments + 1];
    private readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[8];

    public bool HittingFire { get; private set; }

    public float EffectiveRange => waterRange + Upgrades.RangeBonus;

    void Awake()
    {
        waterLine = GetComponent<LineRenderer>();
        playerBody = GetComponent<Rigidbody2D>();

        if (waterLine.sharedMaterial == null) waterLine.sharedMaterial = Fx.Material;
        waterLine.useWorldSpace = true;
        waterLine.positionCount = Segments + 1;
        waterLine.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.1f, 0.85f),
            new Keyframe(0.7f, 0.65f),
            new Keyframe(1f, 0.15f)
        );
        waterLine.startColor = waterStartColor;
        waterLine.endColor = waterEndColor;
        waterLine.numCapVertices = 4;
        waterLine.numCornerVertices = 2;
        waterLine.alignment = LineAlignment.View;
        if (waterLine.sortingOrder == 0) waterLine.sortingOrder = 7;
        waterLine.enabled = false;

        splash = Fx.CreateParticles("Water Splash", null, transform.position, waterLine.sortingOrder + 1);
        ConfigureSplash(splash);
        nozzleMist = Fx.CreateParticles("Nozzle Mist", null, transform.position, waterLine.sortingOrder + 1);
        ConfigureMist(nozzleMist);
    }

    void OnDestroy()
    {
        if (splash != null) Destroy(splash.gameObject);
        if (nozzleMist != null) Destroy(nozzleMist.gameObject);
    }

    void LateUpdate()
    {
        HittingFire = false;
        float range = EffectiveRange;
        Vector2 origin = hosePoint != null ? (Vector2)hosePoint.position : (Vector2)transform.position;

        if (isSpraying && hosePoint != null)
        {
            // Spraying: the stream grows out from the nozzle.
            tailDistance = 0f;
            headDistance = Mathf.Min(range, headDistance + streamSpeed * Time.deltaTime);
            releaseOrigin = origin;
            releaseDirection = aimDirection;
        }
        else if (headDistance > 0f)
        {
            // Released: the last bit of water keeps flying and detaches from the nozzle.
            tailDistance += streamSpeed * Time.deltaTime;
            headDistance = Mathf.Min(range, headDistance + streamSpeed * 0.5f * Time.deltaTime);
            if (tailDistance >= headDistance) headDistance = tailDistance = 0f;
        }

        bool visible = headDistance > 0f;
        waterLine.enabled = visible;
        var splashEmission = splash.emission;
        var mistEmission = nozzleMist.emission;

        if (!visible)
        {
            splashEmission.rateOverTime = 0f;
            mistEmission.rateOverTime = 0f;
            Sfx.SetSpraying(false, false);
            return;
        }

        Vector2 start = isSpraying ? origin : releaseOrigin;
        Vector2 dir = isSpraying ? aimDirection : releaseDirection;

        float head = TraceStream(start, dir, headDistance, out RaycastHit2D blockingHit);
        if (head < headDistance) headDistance = head;

        float width = waterWidth * Upgrades.WidthMultiplier;
        waterLine.widthMultiplier = width * (1f + 0.08f * Mathf.Sin(Time.time * 40f));

        float tail = Mathf.Min(tailDistance, head);
        for (int i = 0; i <= Segments; i++)
        {
            float t = (float)i / Segments;
            float d = Mathf.Lerp(tail, head, t);
            Vector2 p = PointAt(start, dir, d);
            // Small wobble that grows with distance so the stream feels alive.
            Vector2 normal = new Vector2(-dir.y, dir.x);
            p += normal * Mathf.Sin(Time.time * 28f - d * 3f) * 0.025f * t;
            points[i] = new Vector3(p.x, p.y, transform.position.z);
        }
        waterLine.SetPositions(points);

        // Splash where the stream ends.
        Vector2 end = PointAt(start, dir, head);
        splash.transform.position = end;
        bool reachedEnd = blockingHit.collider != null || head >= EffectiveRange - 0.01f;
        splashEmission.rateOverTime = reachedEnd ? (blockingHit.collider != null ? 70f : 25f) : 0f;

        nozzleMist.transform.position = start;
        mistEmission.rateOverTime = isSpraying ? 20f : 0f;

        Sfx.SetSpraying(isSpraying, HittingFire);
    }

    // Walks the arc segment by segment; stops at the first collider that is not the player.
    float TraceStream(Vector2 start, Vector2 dir, float length, out RaycastHit2D blockingHit)
    {
        blockingHit = default;
        float radius = Upgrades.SprayRadius;
        float step = length / Segments;
        Vector2 prev = PointAt(start, dir, 0f);

        for (int i = 1; i <= Segments; i++)
        {
            float d = step * i;
            Vector2 next = PointAt(start, dir, d);
            Vector2 delta = next - prev;
            int count = Physics2D.CircleCast(prev, radius, delta.normalized, new ContactFilter2D().NoFilter(), hitBuffer, delta.magnitude);

            RaycastHit2D nearest = default;
            float nearestDist = float.MaxValue;
            for (int h = 0; h < count; h++)
            {
                var hit = hitBuffer[h];
                if (IsOwnCollider(hit.collider)) continue;
                if (hit.distance < nearestDist)
                {
                    nearestDist = hit.distance;
                    nearest = hit;
                }
            }

            if (nearest.collider != null)
            {
                blockingHit = nearest;
                if (isSpraying)
                {
                    var fire = nearest.collider.GetComponentInParent<Fire>();
                    if (fire != null && !fire.IsOut)
                    {
                        fire.ApplyWater(Time.deltaTime, Upgrades.ExtinguishPower);
                        HittingFire = true;
                    }
                }
                return d - step + nearestDist;
            }
            prev = next;
        }
        return length;
    }

    bool IsOwnCollider(Collider2D col)
    {
        if (col == null) return true;
        return col.transform == transform || col.transform.IsChildOf(transform) ||
               (playerBody != null && col.attachedRigidbody == playerBody);
    }

    Vector2 PointAt(Vector2 start, Vector2 dir, float distance) =>
        start + dir * distance + Vector2.down * (gravitySag * distance * distance);

    void ConfigureSplash(ParticleSystem ps)
    {
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new ParticleSystem.MinMaxGradient(waterStartColor, Color.white);
        main.gravityModifier = 1.2f;

        var shape = ps.shape;
        shape.enabled = true;
        // Droplets burst upward in a fan and fall back down.
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.05f;
        shape.arc = 140f;
        shape.rotation = new Vector3(0f, 0f, 20f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Fx.FadeOut(Color.white);

        ps.Play();
    }

    void ConfigureMist(ParticleSystem ps)
    {
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startColor = new Color(0.8f, 0.95f, 1f, 0.7f);
        main.gravityModifier = 0.5f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.05f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Fx.FadeOut(Color.white);

        ps.Play();
    }

    public void SetAimDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.001f)
            aimDirection = direction.normalized;
    }

    public void SetSpraying(bool spraying)
    {
        isSpraying = spraying;
    }

    void OnDisable()
    {
        if (waterLine != null) waterLine.enabled = false;
        headDistance = tailDistance = 0f;
        Sfx.StopSpray();
    }
}
