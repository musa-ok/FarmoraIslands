using System;
using UnityEngine;

/// <summary>
/// All sound effects are synthesised at start-up, so the project ships without audio files.
/// They are built from soft plucked tones and smooth-enveloped noise so that sounds which repeat
/// many times a second (planting, watering, cutting) stay pleasant; those three are also played
/// at notes of a pentatonic scale, which makes a row of them sound like a little tune.
/// </summary>
public class Sfx : MonoBehaviour
{
    public static Sfx I;
    public static bool Enabled = true;
    /// <summary>Background music, switched separately from the effects.</summary>
    public static bool MusicOn = true;

    const int SR = 32000;
    AudioSource[] pool;
    AudioSource ambient, music;
    int next;
    AudioClip pop, plant, cut, water, coin, unlock, tap, splash, error, rustle, gem, pay, hire, levelUp, chest, quest, cash;
    float coinPitch = 1f, coinPitchT;
    int noteI;

    public static void Create(Transform parent)
    {
        var go = new GameObject("Sfx");
        go.transform.SetParent(parent, false);
        I = go.AddComponent<Sfx>();
    }

    // phase of a tone that glides from f0 to f1 over len seconds and then holds f1
    static double Sweep(double t, double f0, double f1, double len)
    {
        double tt = Math.Min(t, len);
        return 2 * Math.PI * (f0 * tt + (f1 - f0) * tt * tt / (2 * len) + f1 * (t - tt));
    }

    // soft mallet note: fundamental plus two quickly fading overtones
    static double Pluck(double t, double f, double decay)
    {
        if (t < 0) return 0;
        double a = Math.Min(1, t * 700) * Math.Exp(-t / decay);
        return (Math.Sin(2 * Math.PI * f * t) + 0.35 * Math.Sin(4 * Math.PI * f * t) * Math.Exp(-t * 20) + 0.12 * Math.Sin(8 * Math.PI * f * t) * Math.Exp(-t * 45)) * a;
    }

    // one water droplet: a short upward chirp
    static double Drop(double t, double f0, double f1)
    {
        if (t < 0) return 0;
        return Math.Sin(Sweep(t, f0, f1, 0.06)) * Math.Min(1, t * 900) * Math.Exp(-t / 0.045);
    }

    void Awake()
    {
        pool = new AudioSource[12];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
            pool[i].spatialBlend = 0;
        }
        var rnd = new System.Random(7);
        Func<double> noise = () => rnd.NextDouble() * 2 - 1;

        pop = Make(0.18f, t => Math.Sin(Sweep(t, 520, 840, 0.05)) * Math.Min(1, t * 800) * Math.Exp(-t / 0.04) * 0.55);
        tap = Make(0.08f, t => Pluck(t, 880, 0.018) * 0.45);
        // planting: a low wooden "tok" with a soft thump under it
        plant = Make(0.28f, t => Pluck(t, 330, 0.07) * 0.5 + Math.Sin(2 * Math.PI * 120 * t) * Math.Exp(-t / 0.03) * 0.3);
        // watering: two little droplets
        water = Make(0.26f, t => Drop(t, 480, 1050) * 0.4 + Drop(t - 0.085, 620, 1350) * 0.28);
        // cutting: a short airy swish with a tiny "snip" on top
        double bl = 0, bh = 0;
        cut = Make(0.2f, t =>
        {
            double n = noise();
            bl += (n - bl) * 0.45; bh += (bl - bh) * 0.12;          // band of noise between the two filters
            double env = Math.Sin(Math.PI * Math.Min(1, t / 0.16)); env *= env;
            return (bl - bh) * env * 0.55 + Pluck(t - 0.02, 1320, 0.02) * 0.1;
        });
        // leaves
        double rl = 0, rh = 0;
        rustle = Make(0.2f, t =>
        {
            double n = noise();
            rl += (n - rl) * 0.6; rh += (rl - rh) * 0.2;
            double env = Math.Sin(Math.PI * Math.Min(1, t / 0.18)); env *= env;
            return (rl - rh) * env * 0.45 * (0.7 + 0.3 * Math.Sin(t * 90));
        });
        // splash (fishing, milk): soft noise burst with a falling "bloop"
        double sl = 0;
        splash = Make(0.32f, t =>
        {
            sl += (noise() - sl) * 0.25;
            return sl * Math.Min(1, t * 300) * Math.Exp(-t / 0.07) * 1.1 + Math.Sin(Sweep(t, 620, 240, 0.12)) * Math.Min(1, t * 600) * Math.Exp(-t / 0.08) * 0.3;
        });
        // coin: small bell
        coin = Make(0.4f, t => (Math.Sin(2 * Math.PI * 1318.5 * t) * Math.Exp(-t / 0.11) + 0.5 * Math.Sin(2 * Math.PI * 1975.5 * t) * Math.Exp(-t / 0.07) + 0.25 * Math.Sin(2 * Math.PI * 2637 * t) * Math.Exp(-t / 0.04)) * Math.Min(1, t * 900) * 0.3);
        pay = Make(0.08f, t => Math.Sin(Sweep(t, 900, 1300, 0.04)) * Math.Min(1, t * 900) * Math.Exp(-t / 0.02) * 0.28);
        gem = Make(0.6f, t => (Pluck(t, 1568, 0.16) + Pluck(t - 0.08, 2093, 0.16) + Pluck(t - 0.16, 2637, 0.22)) * 0.26);
        error = Make(0.4f, t => (Pluck(t, 233, 0.09) + Pluck(t - 0.11, 185, 0.14)) * 0.4);

        double[] up = { 523.25, 659.25, 783.99, 1046.5 };
        unlock = Make(1.0f, t => { double s = 0; for (int i = 0; i < up.Length; i++) s += Pluck(t - i * 0.085, up[i], 0.28); return s * 0.24; });
        double[] up2 = { 659.25, 880, 1318.5 };
        hire = Make(0.7f, t => { double s = 0; for (int i = 0; i < up2.Length; i++) s += Pluck(t - i * 0.07, up2[i], 0.2); return s * 0.28; });

        // level up: a quick run up the scale that lands on a bright chord
        double[] run = { 523.25, 659.25, 783.99, 1046.5, 1318.5 };
        levelUp = Make(1.5f, t =>
        {
            double s = 0;
            for (int i = 0; i < run.Length; i++) s += Pluck(t - i * 0.07, run[i], 0.22);
            s += (Pluck(t - 0.42, 1046.5, 0.5) + Pluck(t - 0.42, 1318.5, 0.5) + Pluck(t - 0.42, 1568, 0.5)) * 0.8;
            return s * 0.2;
        });

        // chest: a sparkling run; quest: two rising notes; cash: a little till bell
        double[] spark = { 1046.5, 1318.5, 1568, 2093, 2637 };
        chest = Make(1.0f, t => { double s = 0; for (int i = 0; i < spark.Length; i++) s += Pluck(t - i * 0.055, spark[i], 0.25); return s * 0.2; });
        quest = Make(0.6f, t => (Pluck(t, 880, 0.16) + Pluck(t - 0.12, 1318.5, 0.3)) * 0.3);
        cash = Make(0.5f, t => (Pluck(t, 1975.5, 0.09) + Pluck(t - 0.07, 2637, 0.2)) * 0.26 + Math.Sin(2 * Math.PI * 150 * t) * Math.Exp(-t / 0.03) * 0.2);

        // gentle looping sea wash
        double a1 = 0, a2 = 0;
        const float loop = 6f;
        var amb = Make(loop, t =>
        {
            double n = noise();
            a1 += (n - a1) * 0.03; a2 += (a1 - a2) * 0.18;
            double swell = 0.55 + 0.45 * Math.Sin(2 * Math.PI * t / loop * 2);
            double fade = Math.Min(1, Math.Min(t, loop - t) * 4);
            return a2 * swell * fade * 2.4;
        });
        ambient = gameObject.AddComponent<AudioSource>();
        ambient.clip = amb; ambient.loop = true; ambient.volume = 0.12f; ambient.playOnAwake = false;
        if (Enabled) ambient.Play();

        music = gameObject.AddComponent<AudioSource>();
        music.loop = true; music.volume = 0.2f; music.playOnAwake = false;
        StartCoroutine(BuildMusic());
    }

    /// <summary>
    /// The background tune is synthesised too: a soft pad over four chords, a plucked bass and a pentatonic melody,
    /// about 21 seconds, looping. It is computed a slice per frame so the game does not stall at start-up.
    /// </summary>
    System.Collections.IEnumerator BuildMusic()
    {
        while (HoldMusic) yield return null;            // (not while the opening's voice is speaking: the work would also make its frames stutter)
        const double beat = 60.0 / 92.0, bar = beat * 4, eighth = beat / 2;
        const int bars = 8;
        int n = (int)(bars * bar * SR);
        var data = new float[n];
        double[][] chords = { new[] { 261.63, 329.63, 392.00 }, new[] { 220.00, 261.63, 329.63 }, new[] { 174.61, 220.00, 261.63 }, new[] { 196.00, 246.94, 293.66 } };     // C, Am, F, G: two bars each
        double[] scale = { 523.25, 587.33, 659.25, 783.99, 880.00, 1046.5 };
        int[] tune = { 0, 2, 3, 2, 4, 3, 2, -1, 1, 2, 4, 3, 2, 1, 0, -1, 2, 3, 5, 4, 3, 2, 3, -1, 1, 3, 2, 1, 0, 1, 0, -1 };
        double seg = bar * 2;
        int done = 0;
        while (done < n)
        {
            int end = Mathf.Min(n, done + 24000);
            for (int i = done; i < end; i++)
            {
                double t = i / (double)SR;
                int ci = (int)(t / seg) % chords.Length;
                double ts = t - Math.Floor(t / seg) * seg;
                double env = Math.Min(1, ts * 3) * Math.Min(1, (seg - ts) * 3);
                double v = 0;
                double[] ch = chords[ci];
                for (int k = 0; k < 3; k++) v += Math.Sin(2 * Math.PI * ch[k] * t) * 0.045 * env * (0.85 + 0.15 * Math.Sin(2 * Math.PI * 0.25 * t + k));
                double tb = t - Math.Floor(t / (beat * 2)) * (beat * 2);                            // bass on beats one and three
                v += Pluck(tb, ch[0] * 0.5, 0.4) * 0.2;
                int slot = (int)(t / eighth);
                for (int back = 0; back < 2; back++)                                               // the note being played and the tail of the one before
                {
                    int sIdx = slot - back; if (sIdx < 0) continue;
                    int note = tune[sIdx % tune.Length];
                    if (note >= 0) v += Pluck(t - sIdx * eighth, scale[note], 0.28) * 0.12;
                }
                double edge = Math.Min(1, Math.Min(t, n / (double)SR - t) * 30);                   // no click where the loop joins
                data[i] = (float)(v * edge);
            }
            done = end;
            yield return null;
        }
        var clip = AudioClip.Create("music", n, 1, SR, false);
        clip.SetData(data, 0);
        music.clip = clip;
        if (MusicOn) music.Play();
    }

    public static void SetMusic(bool on)
    {
        MusicOn = on;
        if (I == null || I.music == null || I.music.clip == null) return;
        if (on && !I.music.isPlaying) I.music.Play();
        if (!on) I.music.Stop();
    }

    static AudioClip Make(float len, Func<double, double> f)
    {
        int n = Mathf.CeilToInt(len * SR);
        var data = new float[n];
        int tail = Mathf.Min(n, SR / 100);          // 10 ms fade so no clip ends on a click
        for (int i = 0; i < n; i++)
        {
            float v = Mathf.Clamp((float)f(i / (double)SR), -1f, 1f);
            if (i > n - tail) v *= (n - i) / (float)tail;
            data[i] = v;
        }
        var clip = AudioClip.Create("sfx", n, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Told about every effect as it is played (the trailer bot writes the sound track from this).</summary>
    public static Action<AudioClip, float, float> Heard;
    public static AudioClip MusicClip => I != null && I.music != null ? I.music.clip : null;
    public static float MusicVolume => I != null && I.music != null ? I.music.volume : 0f;

    /// <summary>While set, the music is neither made nor started (the opening sets it for its first picture).</summary>
    public static bool HoldMusic;
    /// <summary>For the opening's log: how many of the effect players are sounding right now, and how far the longest is.</summary>
    public static string Probe()
    {
        if (I == null) return "no sound object";
        int n = 0; float far = 0f; foreach (var s in I.pool) if (s.isPlaying) { n++; far = Mathf.Max(far, s.time); }
        return n + " effects playing, voice at " + SayTime.ToString("0.00") + "s, output " + AudioSettings.outputSampleRate + " Hz, sound clock " + AudioSettings.dspTime.ToString("0.00") + "s";
    }

    AudioSource voice;
    /// <summary>Plays a ready-made recording (the voice that calls the studio's name) on a player of its own, which
    /// nothing else takes over and which is not silenced when the game's sound is paused for a moment.</summary>
    public static void Say(AudioClip clip, float vol = 1f)
    {
        if (!I || !Enabled || clip == null) return;
        if (I.voice == null)
        {
            I.voice = I.gameObject.AddComponent<AudioSource>();
            I.voice.playOnAwake = false; I.voice.spatialBlend = 0; I.voice.priority = 0; I.voice.ignoreListenerPause = true; I.voice.bypassEffects = true; I.voice.bypassListenerEffects = true; I.voice.bypassReverbZones = true;
        }
        if (Heard != null) Heard(clip, vol, 1f);
        I.voice.Stop(); I.voice.clip = clip; I.voice.volume = vol; I.voice.pitch = 1f; I.voice.time = 0f;
        I.voice.Play();
    }
    /// <summary>How far the voice has got (seconds), or -1 when it is not sounding.</summary>
    public static float SayTime => I && I.voice != null && I.voice.isPlaying ? I.voice.time : -1f;

    void Play(AudioClip clip, float vol = 1f, float pitch = 1f)
    {
        if (!Enabled || clip == null) return;
        if (Heard != null) Heard(clip, vol, pitch);
        var s = pool[next];
        next = (next + 1) % pool.Length;
        s.pitch = pitch;
        s.volume = vol;
        s.clip = clip;
        s.Play();
    }

    void Update()
    {
        if (coinPitchT > 0) { coinPitchT -= Time.unscaledDeltaTime; if (coinPitchT <= 0) coinPitch = 1f; }
    }

    public static void SetEnabled(bool on)
    {
        Enabled = on;
        if (I == null) return;
        if (on && !I.ambient.isPlaying) I.ambient.Play();
        if (!on) I.ambient.Stop();
    }

    static float Vary(float amt = 0.08f) { return 1f + UnityEngine.Random.Range(-amt, amt); }

    // major pentatonic steps: whatever order they come in, they sound good together
    static readonly float[] Penta = { 1f, 1.1225f, 1.2599f, 1.4983f, 1.6818f, 2f };
    float Note() { noteI = (noteI + UnityEngine.Random.Range(1, 3)) % Penta.Length; return Penta[noteI]; }

    public static void Pop(float pitch = 1f) { if (I) I.Play(I.pop, 0.5f, pitch * Vary()); }
    public static void Plant() { if (I) I.Play(I.plant, 0.5f, I.Note()); }
    public static void Water() { if (I) I.Play(I.water, 0.5f, I.Note()); }
    public static void Cut() { if (I) I.Play(I.cut, 0.45f, 0.9f + 0.1f * I.Note()); }
    public static void Tap() { if (I) I.Play(I.tap, 0.5f, 1f); }
    public static void Error() { if (I) I.Play(I.error, 0.5f, 1f); }
    public static void Splash() { if (I) I.Play(I.splash, 0.4f, Vary(0.15f)); }
    public static void Rustle() { if (I) I.Play(I.rustle, 0.5f, Vary(0.2f)); }
    public static void Gem() { if (I) I.Play(I.gem, 0.55f, 1f); }
    public static void Pay() { if (I) I.Play(I.pay, 0.3f, Vary(0.05f)); }
    public static void Unlock() { if (I) I.Play(I.unlock, 0.8f, 1f); }
    public static void LevelUp() { if (I) I.Play(I.levelUp, 0.8f, 1f); }
    public static void Chest() { if (I) I.Play(I.chest, 0.8f, 1f); }
    public static void Quest() { if (I) I.Play(I.quest, 0.7f, 1f); }
    public static void Cash() { if (I) I.Play(I.cash, 0.6f, 1f); }
    public static void Hire() { if (I) I.Play(I.hire, 0.7f, 1f); }

    /// <summary>Coin dings climb in pitch while they come in a quick run.</summary>
    public static void Coin()
    {
        if (!I) return;
        I.Play(I.coin, 0.4f, I.coinPitch);
        I.coinPitch = Mathf.Min(I.coinPitch + 0.035f, 1.7f);
        I.coinPitchT = 0.5f;
    }
}
