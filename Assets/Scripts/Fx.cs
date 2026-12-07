using TMPro;
using UnityEngine;

// Runtime-built effects shared by water, fire and hose.
public static class Fx
{
    static Material material;
    static Sprite whiteSprite;

    public static Material Material
    {
        get
        {
            if (material == null)
            {
                material = Resources.Load<Material>("FXMaterial");
                if (material == null) material = new Material(Shader.Find("Sprites/Default"));
            }
            return material;
        }
    }

    public static Sprite WhiteSprite
    {
        get
        {
            if (whiteSprite == null)
            {
                var tex = Texture2D.whiteTexture;
                whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            }
            return whiteSprite;
        }
    }

    public static ParticleSystem CreateParticles(string name, Transform parent, Vector3 position, int sortingOrder)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = position;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = false;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Material;
        renderer.sortingOrder = sortingOrder;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        return ps;
    }

    public static void SpawnFloatingText(Vector3 position, string text, Color color)
    {
        var go = new GameObject("FloatingText", typeof(RectTransform));
        go.transform.position = position;

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 6f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(4f, 1f);
        tmp.sortingOrder = 30;

        go.AddComponent<FloatingText>();
    }

    // One-shot burst of puffs, e.g. when a fire goes out.
    public static void Puff(Vector3 position, Color color, int count, float size)
    {
        var ps = CreateParticles("Puff", null, position, 9);
        var main = ps.main;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = color;
        main.gravityModifier = -0.15f;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.3f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = FadeOut(color);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));

        ps.Emit(count);
        ps.Play();
    }

    public static Gradient FadeOut(Color color)
    {
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        return g;
    }
}
