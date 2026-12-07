using UnityEngine;

// Put this on the Fire Truck. Draws the hose from the truck to the player's back hand.
public class Hose : MonoBehaviour
{
    public Transform player;
    public Vector3 truckOffset = new Vector3(1f, -0.5f, 0f); // where the hose comes out of the truck
    public Vector3 handOffset = new Vector3(-0.7f, 0f, 0f);  // the player's back hand (where he holds the hose)
    public int points = 20;

    LineRenderer line;
    SpriteRenderer playerSprite;

    void Start()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = points;
        playerSprite = player.GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        Vector3 start = transform.position + truckOffset;

        // the hand is on the other side when the player faces left
        Vector3 hand = handOffset;
        if (playerSprite.flipX) hand.x = -hand.x;
        Vector3 end = player.position + hand;

        // the hose hangs down more when it's longer, but never goes under the ground
        float sag = Vector3.Distance(start, end) * 0.3f;
        float ground = playerSprite.bounds.min.y + 0.05f;

        for (int i = 0; i < points; i++)
        {
            float t = (float)i / (points - 1);
            Vector3 p = Vector3.Lerp(start, end, t);
            p.y -= sag * 4 * t * (1 - t); // curve shape, lowest in the middle
            if (p.y < ground) p.y = ground;
            p.z = 0;
            line.SetPosition(i, p);
        }
    }
}
