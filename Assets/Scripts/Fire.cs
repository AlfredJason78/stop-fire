using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class Fire : MonoBehaviour
{
    public static readonly List<Fire> Active = new List<Fire>();
    public static event System.Action<Fire> Extinguished;

    [Header("Extinguishing")]
    [Tooltip("Seconds of continuous water needed to put this fire out (before upgrades).")]
    public float extinguishTime = 1.5f;
    [Tooltip("How fast the fire grows back per second after the water stops (fraction of full health).")]
    public float regrowRate = 0.12f;
    public float regrowDelay = 0.6f;
    public int reward = GameData.FireReward;

    public bool IsBlue { get; private set; }
    public bool IsOut { get; private set; }
    public float Health { get; private set; } = 1f;

    SpriteRenderer sprite;
    BoxCollider2D box;
    Vector3 baseScale;
    Vector2 spriteSize;
    Color baseColor;
    float lastHitTime = -10f;
    float seed;
    float outTimer;

    ParticleSystem steam;
    Transform barRoot;
    Transform barFill;

    public bool BeingHit => Time.time - lastHitTime < 0.1f;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        baseColor = sprite.color;
        seed = Random.value * 10f;

        IsBlue = name.Contains("Blue");
        if (IsBlue)
        {
            extinguishTime = 4f;
            reward = GameData.BlueFireReward;
        }

        spriteSize = sprite.sprite != null ? (Vector2)sprite.sprite.bounds.size : Vector2.one;
        box = GetComponent<BoxCollider2D>();
        if (box == null) box = gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        if (sprite.sprite != null) box.offset = sprite.sprite.bounds.center;

        CreateSteam();
        CreateBar();
    }

    void OnEnable() { if (!IsOut) Active.Add(this); }
    void OnDisable() => Active.Remove(this);

    void OnDestroy()
    {
        if (barRoot != null) Destroy(barRoot.gameObject);
    }

    public void ApplyWater(float deltaTime, float power)
    {
        if (IsOut) return;
        lastHitTime = Time.time;
        Health -= deltaTime * power / Mathf.Max(0.05f, extinguishTime);
        if (Health <= 0f) PutOut();
    }

    void Update()
    {
        if (IsOut)
        {
            outTimer += Time.deltaTime;
            float t = Mathf.Clamp01(outTimer / 0.35f);
            transform.localScale = baseScale * Mathf.Lerp(0.35f, 0f, t);
            if (t >= 1f) gameObject.SetActive(false);
            return;
        }

        bool hit = BeingHit;
        if (!hit && Time.time - lastHitTime > regrowDelay)
            Health = Mathf.Min(1f, Health + regrowRate * Time.deltaTime);

        // Flicker, shrink with health, shake and whiten while being hit.
        float flicker = 1f + 0.06f * Mathf.Sin(Time.time * 11f + seed) + 0.03f * Mathf.Sin(Time.time * 23f + seed * 2f);
        float size = Mathf.Lerp(0.35f, 1f, Health) * flicker;
        transform.localScale = new Vector3(baseScale.x * size, baseScale.y * size, baseScale.z);

        // Keep the hit area the same size as the full fire so a shrinking fire stays easy to hit.
        box.size = spriteSize / Mathf.Max(0.2f, size);

        Color c = Color.Lerp(baseColor, Color.white, hit ? 0.35f : 0f);
        c.a = baseColor.a * Mathf.Lerp(0.55f, 1f, Health);
        sprite.color = c;

        var emission = steam.emission;
        emission.rateOverTime = hit ? 30f : 0f;

        UpdateBar();
    }

    void PutOut()
    {
        IsOut = true;
        Health = 0f;
        Active.Remove(this);
        box.enabled = false;

        steam.transform.SetParent(null, true);
        var emission = steam.emission;
        emission.rateOverTime = 0f;
        var main = steam.main;
        main.stopAction = ParticleSystemStopAction.Destroy;
        steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        if (barRoot != null) barRoot.gameObject.SetActive(false);

        Vector3 top = sprite.bounds.center + Vector3.up * sprite.bounds.extents.y;
        Fx.Puff(sprite.bounds.center, new Color(0.85f, 0.85f, 0.9f, 0.8f), 18, 0.6f);
        Fx.SpawnFloatingText(top + Vector3.up * 0.2f, "+$" + reward, UIKit.Money);
        Sfx.Hiss();
        Sfx.Coin();

        GameData.AddMoney(reward);
        StopNearbySmoke();
        Extinguished?.Invoke(this);
    }

    // Smoke particle systems placed near this fire stop once it is out.
    void StopNearbySmoke()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var ps in root.GetComponentsInChildren<ParticleSystem>())
        {
            if (!ps.name.StartsWith("Smoke")) continue;
            if (Vector2.Distance(ps.transform.position, transform.position) > 3.5f) continue;

            bool otherFireNearby = false;
            foreach (var other in Active)
                if (Vector2.Distance(ps.transform.position, other.transform.position) <= 3.5f) otherFireNearby = true;

            if (!otherFireNearby) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void CreateSteam()
    {
        steam = Fx.CreateParticles("Steam", transform, sprite.bounds.center, sprite.sortingOrder + 1);
        var main = steam.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        main.startColor = new Color(0.9f, 0.92f, 0.95f, 0.6f);
        main.gravityModifier = -0.2f;

        var shape = steam.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = 0.25f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var col = steam.colorOverLifetime;
        col.enabled = true;
        col.color = Fx.FadeOut(Color.white);

        steam.Play();
    }

    void CreateBar()
    {
        barRoot = new GameObject(name + " Bar").transform;
        var bg = new GameObject("Background").AddComponent<SpriteRenderer>();
        bg.sprite = Fx.WhiteSprite;
        bg.color = new Color(0f, 0f, 0f, 0.65f);
        bg.sortingOrder = 20;
        bg.transform.SetParent(barRoot, false);
        bg.transform.localScale = new Vector3(1.04f, 0.16f, 1f);

        var fillPivot = new GameObject("FillPivot").transform;
        fillPivot.SetParent(barRoot, false);
        fillPivot.localPosition = new Vector3(-0.5f, 0f, 0f);

        var fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
        fill.sprite = Fx.WhiteSprite;
        fill.color = IsBlue ? UIKit.Hex("7FD8FF") : UIKit.Water;
        fill.sortingOrder = 21;
        fill.transform.SetParent(fillPivot, false);
        fill.transform.localPosition = new Vector3(0.5f, 0f, 0f);
        fill.transform.localScale = new Vector3(1f, 0.1f, 1f);

        barFill = fillPivot;
        barRoot.gameObject.SetActive(false);
    }

    void UpdateBar()
    {
        bool show = Health < 0.999f;
        if (barRoot.gameObject.activeSelf != show) barRoot.gameObject.SetActive(show);
        if (!show) return;

        // Bar shows extinguish progress: empty when burning, full when out.
        barRoot.position = new Vector3(transform.position.x, sprite.bounds.max.y + 0.25f, 0f);
        barFill.localScale = new Vector3(1f - Health, 1f, 1f);
    }
}
