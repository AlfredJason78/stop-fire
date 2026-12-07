using UnityEngine;

// Procedurally generated placeholder sounds. Swap the clips for real audio files later if you like.
public static class Sfx
{
    const int Rate = 44100;

    static AudioSource oneShot;
    static AudioSource sprayLoop;
    static AudioClip coin, hiss, win, lose, click, buy, spray;

    static void Ensure()
    {
        if (oneShot != null) return;

        var go = new GameObject("Sfx");
        Object.DontDestroyOnLoad(go);
        oneShot = go.AddComponent<AudioSource>();
        oneShot.playOnAwake = false;

        sprayLoop = go.AddComponent<AudioSource>();
        sprayLoop.playOnAwake = false;
        sprayLoop.loop = true;
        sprayLoop.volume = 0f;

        coin = Tones("Coin", new[] { 988f, 1319f }, 0.09f, 0.35f);
        buy = Tones("Buy", new[] { 784f, 988f, 1319f }, 0.07f, 0.3f);
        win = Tones("Win", new[] { 523f, 659f, 784f, 1047f }, 0.14f, 0.3f);
        lose = Tones("Lose", new[] { 392f, 330f, 262f }, 0.22f, 0.3f);
        click = Tones("Click", new[] { 660f }, 0.04f, 0.2f);
        hiss = Noise("Hiss", 0.6f, 0.5f, 0.35f, true);
        spray = Noise("Spray", 1f, 0.18f, 0.25f, false);
        sprayLoop.clip = spray;
    }

    public static void Coin() => Play(coin);
    public static void Buy() => Play(buy);
    public static void Win() => Play(win);
    public static void Lose() => Play(lose);
    public static void Click() => Play(click);
    public static void Hiss() => Play(hiss, 0.8f);

    static void Play(AudioClip clip, float volume = 1f)
    {
        Ensure();
        oneShot.PlayOneShot(clip, volume);
    }

    // Call every frame from the sprayer; fades the loop in and out.
    public static void SetSpraying(bool spraying, bool hittingFire)
    {
        Ensure();
        if (spraying && !sprayLoop.isPlaying) sprayLoop.Play();

        float target = spraying ? 0.5f : 0f;
        sprayLoop.volume = Mathf.MoveTowards(sprayLoop.volume, target, Time.unscaledDeltaTime * 4f);
        sprayLoop.pitch = Mathf.MoveTowards(sprayLoop.pitch, hittingFire ? 1.25f : 1f, Time.unscaledDeltaTime * 2f);

        if (!spraying && sprayLoop.volume <= 0f && sprayLoop.isPlaying) sprayLoop.Stop();
    }

    // Safe to call during scene teardown: never creates the audio object.
    public static void StopSpray()
    {
        if (sprayLoop != null) sprayLoop.Stop();
    }

    static AudioClip Tones(string name, float[] freqs, float noteLength, float volume)
    {
        int perNote = (int)(Rate * noteLength);
        var data = new float[perNote * freqs.Length];
        for (int n = 0; n < freqs.Length; n++)
        {
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, i / 200f) * (1f - (float)i / perNote);
                float square = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freqs[n] * t));
                data[n * perNote + i] = square * env * volume * 0.5f;
            }
        }
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Noise(string name, float length, float smoothing, float volume, bool decay)
    {
        int count = (int)(Rate * length);
        var data = new float[count];
        var rng = new System.Random(name.GetHashCode());
        float last = 0f;
        for (int i = 0; i < count; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            last = Mathf.Lerp(last, white, smoothing);
            float env = decay ? Mathf.Pow(1f - (float)i / count, 2f) : 1f;
            // Short fade at both ends so the loop does not click.
            float edge = Mathf.Min(1f, Mathf.Min(i, count - i) / 400f);
            data[i] = last * env * edge * volume;
        }
        var clip = AudioClip.Create(name, count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
