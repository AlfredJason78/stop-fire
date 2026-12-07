using UnityEngine;

public class Fire : MonoBehaviour
{
    public float health = 1.5f;    // seconds of water it takes to put out (blue fires take longer)
    public int reward = 15;        // money you get for putting it out
    public GameObject smoke;       // smoke near this fire, gets removed when the fire is out

    public float bobHeight = 0.08f; // how far the fire moves up and down
    public float bobSpeed = 3f;

    float startHealth;
    Vector3 startSize;
    Vector3 startPosition;
    float randomOffset; // so all the fires don't move at the same time

    void Start()
    {
        startHealth = health;
        startSize = transform.localScale;
        startPosition = transform.position;
        randomOffset = Random.Range(0f, 10f);
    }

    void Update()
    {
        // move the fire up and down a little so it looks alive
        Vector3 pos = startPosition;
        pos.y += Mathf.Sin(Time.time * bobSpeed + randomOffset) * bobHeight;
        transform.position = pos;
    }

    public void HitWithWater()
    {
        // the pressure upgrade puts fires out faster
        health -= Time.deltaTime * (1 + GameManager.pressureUpgrade * 0.4f);

        // fire gets smaller the more water it gets
        float percent = Mathf.Max(0, health / startHealth);
        transform.localScale = startSize * (0.4f + 0.6f * percent);

        if (health <= 0)
        {
            PutOut();
        }
    }

    void PutOut()
    {
        GameManager.instance.FirePutOut(reward);
        if (smoke != null)
        {
            // stop making new smoke, let the old smoke float away, then delete it
            smoke.GetComponent<ParticleSystem>().Stop();
            Destroy(smoke, 5f);
        }
        Destroy(gameObject);
    }
}
