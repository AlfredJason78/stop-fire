using TMPro;
using UnityEngine;

// Rises, pops in and fades out, then destroys itself.
public class FloatingText : MonoBehaviour
{
    const float Lifetime = 1.1f;
    const float RiseDistance = 1.2f;

    TMP_Text text;
    Vector3 start;
    float age;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        start = transform.position;
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = age / Lifetime;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        float ease = 1f - (1f - t) * (1f - t);
        transform.position = start + Vector3.up * RiseDistance * ease;

        float pop = t < 0.15f ? Mathf.Lerp(0.4f, 1.25f, t / 0.15f) : Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((t - 0.15f) / 0.15f));
        transform.localScale = Vector3.one * pop;

        var c = text.color;
        c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        text.color = c;
    }
}
