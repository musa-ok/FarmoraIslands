using UnityEngine;

/// <summary>
/// Day and night, as a change of light only: a long day, a warm dusk, a blue night that is never too dark to play
/// in, and a dawn. It moves the sun's colour and strength, the sky and the ambient light that the toon shaders read.
/// Nothing in the game depends on the hour.
/// </summary>
public class DayNight : MonoBehaviour
{
    /// <summary>The test bot holds the light still (at the hour it sets) so its pictures compare.</summary>
    public static bool Frozen;
    /// <summary>Where the day is, 0..1: 0 morning, 0.62 dusk begins, 0.72 night, 0.9 dawn begins.</summary>
    public static float Hour;
    /// <summary>How much of the night is in the light right now, 0..1 (for the test bot).</summary>
    public static float Night;

    Light sun;
    static readonly Color SunDay = new Color(1f, 0.975f, 0.92f), SunDusk = new Color(1f, 0.74f, 0.52f), SunNight = new Color(0.62f, 0.72f, 1f);
    static readonly Color AmbDay = new Color(1.02f, 1.02f, 1.05f), AmbDusk = new Color(1.0f, 0.86f, 0.8f), AmbNight = new Color(0.5f, 0.58f, 0.9f);
    static readonly Color GroundDay = new Color(0.86f, 0.84f, 0.80f), GroundNight = new Color(0.4f, 0.44f, 0.62f);
    static readonly Color ZenithDay = Mats.Hex(0x2F9BF0), ZenithDusk = Mats.Hex(0x5A6FD6), ZenithNight = Mats.Hex(0x0E1838);
    static readonly Color HorizonDay = Mats.Hex(0xB4ECF5), HorizonDusk = Mats.Hex(0xFFB489), HorizonNight = Mats.Hex(0x2C3F7A);

    public static DayNight Create(Game g)
    {
        var d = g.gameObject.AddComponent<DayNight>();
        d.sun = g.sun;
        Hour = 0f;
        d.Apply();
        return d;
    }

    static float Step(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

    void Update()
    {
        if (!Frozen) Hour = Mathf.Repeat(Hour + Time.deltaTime / Balance.DayLength, 1f);
        Apply();
    }

    void Apply()
    {
        // night comes in over the dusk and leaves over the dawn; the warm light peaks in the middle of each
        float night = Step(0.62f, 0.72f, Hour) * (1f - Step(0.9f, 1f, Hour));
        float warm = Mathf.Max(1f - Mathf.Abs(Hour - 0.665f) / 0.055f, 1f - Mathf.Abs(Hour - 0.95f) / 0.05f);
        warm = Mathf.Clamp01(warm);
        Night = night;
        Color sunCol = Color.Lerp(Color.Lerp(SunDay, SunNight, night), SunDusk, warm * 0.8f);
        Color amb = Color.Lerp(Color.Lerp(AmbDay, AmbNight, night), AmbDusk, warm * 0.6f);
        if (sun != null) { sun.color = sunCol; sun.intensity = Mathf.Lerp(1.08f, 0.62f, night); }
        Shader.SetGlobalVector("_FarmSkyAmb", amb.linear);
        Shader.SetGlobalVector("_FarmGroundAmb", Color.Lerp(GroundDay, GroundNight, night).linear);
        Color horizon = Color.Lerp(Color.Lerp(HorizonDay, HorizonNight, night), HorizonDusk, warm * 0.7f);
        Shader.SetGlobalVector("_FarmHorizon", horizon.linear);
        if (Mats.Sky != null)
        {
            Mats.Sky.SetColor("_Zenith", Color.Lerp(Color.Lerp(ZenithDay, ZenithNight, night), ZenithDusk, warm * 0.5f));
            Mats.Sky.SetColor("_Horizon", horizon);
        }
    }
}
