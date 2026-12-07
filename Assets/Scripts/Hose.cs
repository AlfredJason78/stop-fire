using UnityEngine;

// Put this on the Fire Truck. Draws the hose from the truck to the player.
public class Hose : MonoBehaviour
{
    public Transform player;
    public Vector3 truckOffset = new Vector3(1f, -0.5f, 0f); // where the hose comes out of the truck

    LineRenderer line;

    void Start()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 3;
    }

    void Update()
    {
        Vector3 start = transform.position + truckOffset;
        Vector3 end = player.position;
        Vector3 middle = (start + end) / 2 + Vector3.down * 0.4f; // hose hangs down a bit

        line.SetPosition(0, start);
        line.SetPosition(1, middle);
        line.SetPosition(2, end);
    }
}
