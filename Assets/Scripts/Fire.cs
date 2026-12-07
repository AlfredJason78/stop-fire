using UnityEngine;

public class Fire : MonoBehaviour
{
    public float health = 1.5f;    // seconds of water it takes to put out (blue fires take longer)
    public int reward = 15;        // money you get for putting it out
    public GameObject smoke;       // smoke near this fire, gets removed when the fire is out

    float startHealth;
    Vector3 startSize;

    void Start()
    {
        startHealth = health;
        startSize = transform.localScale;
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
            Destroy(smoke);
        }
        Destroy(gameObject);
    }
}
