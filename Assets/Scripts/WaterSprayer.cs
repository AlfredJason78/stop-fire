using UnityEngine;

// Draws the water stream with a LineRenderer and puts out fires it touches.
public class WaterSprayer : MonoBehaviour
{
    public Transform hosePoint;
    public float waterRange = 5f;
    public float waterWidth = 0.12f;
    public float gravitySag = 0.012f;   // how much the water droops
    public float streamSpeed = 30f;     // how fast the water shoots out
    public AudioSource sprayAudio;      // looping spray sound

    [HideInInspector] public bool isSpraying;
    [HideInInspector] public Vector2 aimDirection = Vector2.right;

    LineRenderer waterLine;
    int segments = 24;
    float headDistance;   // how far the front of the water has travelled
    float tailDistance;   // the back of the water (moves forward after you let go)
    Vector2 releaseStart;
    Vector2 releaseDirection;

    void Start()
    {
        waterLine = GetComponent<LineRenderer>();
        waterLine.positionCount = segments + 1;
        waterLine.useWorldSpace = true;
        // thin at the nozzle, thick in the middle, thin at the end
        waterLine.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f), new Keyframe(0.1f, 0.85f),
            new Keyframe(0.7f, 0.65f), new Keyframe(1f, 0.15f));
        waterLine.enabled = false;
    }

    void Update()
    {
        float range = waterRange + GameManager.rangeUpgrade * 1.5f;

        if (isSpraying)
        {
            // water grows out of the nozzle
            tailDistance = 0;
            headDistance = Mathf.Min(range, headDistance + streamSpeed * Time.deltaTime);
            releaseStart = hosePoint.position;
            releaseDirection = aimDirection;
        }
        else if (headDistance > 0)
        {
            // let go of space: the last bit of water keeps flying
            tailDistance += streamSpeed * Time.deltaTime;
            if (tailDistance >= headDistance)
            {
                headDistance = 0;
                tailDistance = 0;
            }
        }

        // spray sound
        if (isSpraying && !sprayAudio.isPlaying) sprayAudio.Play();
        if (!isSpraying && sprayAudio.isPlaying) sprayAudio.Stop();

        if (headDistance <= 0)
        {
            waterLine.enabled = false;
            return;
        }
        waterLine.enabled = true;

        Vector2 start = isSpraying ? (Vector2)hosePoint.position : releaseStart;
        Vector2 dir = isSpraying ? aimDirection : releaseDirection;

        // stop the water where it hits something
        headDistance = CheckHits(start, dir, headDistance);

        float width = waterWidth * (1 + GameManager.spreadUpgrade * 0.45f);
        waterLine.widthMultiplier = width;

        for (int i = 0; i <= segments; i++)
        {
            float d = Mathf.Lerp(tailDistance, headDistance, (float)i / segments);
            Vector2 p = PointOnStream(start, dir, d);
            // small wobble so the water looks like it's moving
            p.y += Mathf.Sin(Time.time * 28f - d * 3f) * 0.02f;
            waterLine.SetPosition(i, p);
        }
    }

    // walks along the stream and returns how far the water gets
    float CheckHits(Vector2 start, Vector2 dir, float length)
    {
        float radius = 0.08f + GameManager.spreadUpgrade * 0.1f;
        float step = length / segments;

        for (int i = 1; i <= segments; i++)
        {
            Vector2 a = PointOnStream(start, dir, step * (i - 1));
            Vector2 b = PointOnStream(start, dir, step * i);
            RaycastHit2D hit = Physics2D.CircleCast(a, radius, (b - a).normalized, (b - a).magnitude);

            if (hit.collider != null && hit.collider.gameObject != gameObject)
            {
                Fire fire = hit.collider.GetComponent<Fire>();
                if (fire != null && isSpraying)
                {
                    fire.HitWithWater();
                }
                return step * (i - 1) + hit.distance;
            }
        }
        return length;
    }

    // the water falls a bit the further it goes
    Vector2 PointOnStream(Vector2 start, Vector2 dir, float distance)
    {
        return start + dir * distance + Vector2.down * gravitySag * distance * distance;
    }
}
