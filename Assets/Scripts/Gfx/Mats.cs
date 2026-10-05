using UnityEngine;

/// <summary>Shaders, shared materials and the few procedural textures the game needs.</summary>
public static class Mats
{
    public static Shader ToonSh, OutlineSh, GroundSh, WaterSh, SkySh, FlatSh;
    public static Material Toon, Plant, Canopy, Shiny, Gem, Ground, Water, Sky, Flat, FlatAdd, Particle, ParticleAdd, Soft;
    public static Texture2D Noise, Dot, Spark, Chip;

    static bool ready;

    public static Color Hex(uint rgb, float a = 1f)
    {
        return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
    }

    public static void Reset() { ready = false; }

    public static void Init()
    {
        if (ready) return;
        ready = true;
        ToonSh = Resources.Load<Shader>("Shaders/Toon");
        OutlineSh = Resources.Load<Shader>("Shaders/ToonOutline");
        GroundSh = Resources.Load<Shader>("Shaders/Ground");
        WaterSh = Resources.Load<Shader>("Shaders/Water");
        SkySh = Resources.Load<Shader>("Shaders/Sky");
        FlatSh = Resources.Load<Shader>("Shaders/Flat");

        Noise = MakeNoise(256, 7);
        Dot = MakeDot(64, false);
        Spark = MakeDot(64, true);
        Chip = MakeChip(32);

        Shader.SetGlobalTexture("_FarmNoise", Noise);
        Shader.SetGlobalVector("_FarmWind", new Vector4(0.8f, 0.6f, 1.7f, 0));
        Shader.SetGlobalVector("_FarmSkyAmb", new Color(1.02f, 1.02f, 1.05f).linear);
        Shader.SetGlobalVector("_FarmGroundAmb", new Color(0.86f, 0.84f, 0.80f).linear);
        Shader.SetGlobalVector("_FarmHorizon", Hex(0xB4ECF5).linear);
        Shader.SetGlobalVector("_FarmPlayer", new Vector4(0, -100, 0, 1));

        Toon = new Material(ToonSh) { name = "Toon" };
        Toon.SetColor("_RimColor", new Color(1, 1, 1, 0.16f));

        Plant = new Material(ToonSh) { name = "Plant" };
        Plant.SetFloat("_Wind", 0.045f);
        Plant.SetFloat("_Bend", 0.34f);
        Plant.SetColor("_RimColor", new Color(1, 1, 0.8f, 0.22f));

        Canopy = new Material(ToonSh) { name = "Canopy" };
        Canopy.SetFloat("_Wind", 0.035f);
        Canopy.SetColor("_RimColor", new Color(0.9f, 1, 0.8f, 0.3f));

        Shiny = new Material(ToonSh) { name = "Shiny" };
        Shiny.SetFloat("_Spec", 0.5f);
        Shiny.SetFloat("_Gloss", 60f);
        Shiny.SetColor("_RimColor", new Color(1, 1, 1, 0.45f));

        Gem = new Material(ToonSh) { name = "Gem" };
        Gem.SetFloat("_Spec", 0.35f);
        Gem.SetFloat("_Gloss", 40f);
        Gem.SetColor("_RimColor", new Color(1, 1, 1, 0.25f));
        Gem.SetColor("_ShadowTint", new Color(0.7f, 0.8f, 1f, 1));

        Ground = new Material(GroundSh) { name = "Ground" };
        Ground.SetColor("_ColA", new Color(1.05f, 1.045f, 1.05f, 1));
        Ground.SetColor("_ColB", Hex(0xC9B48C));
        Ground.SetColor("_ColC", Hex(0xEFE2C4));
        Ground.SetColor("_RimColor", new Color(1, 1, 1, 0f));
        Ground.SetColor("_ShadowTint", new Color(0.56f, 0.66f, 0.88f, 1));

        Water = new Material(WaterSh) { name = "Water" };
        Water.SetColor("_ColA", Hex(0x12B4D6));
        Water.SetColor("_ColB", Hex(0x9AF7E8));
        Water.SetColor("_ColC", new Color(0.72f, 0.94f, 1f, 1));
        Water.SetVector("_ColD", new Vector4(55f, 170f, 0, 0));
        Water.SetColor("_ShadowTint", new Color(0.66f, 0.76f, 0.93f, 1));
        Water.SetColor("_RimColor", new Color(1, 1, 1, 0f));

        Sky = new Material(SkySh) { name = "Sky" };
        Sky.SetColor("_Zenith", Hex(0x2F9BF0));
        Sky.SetColor("_Horizon", Hex(0xB4ECF5));

        Flat = NewFlat(null, false, true);
        FlatAdd = NewFlat(null, true, true);
        Particle = NewFlat(Dot, false, false);
        ParticleAdd = NewFlat(Spark, true, false);
        Soft = NewFlat(Dot, false, true);
    }

    public static Material NewFlat(Texture tex, bool additive, bool meshColors)
    {
        var m = new Material(FlatSh);
        if (tex != null) m.mainTexture = tex;
        m.SetFloat("_VCGamma", meshColors ? 1f : 0f);
        m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_Dst", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        return m;
    }

    /// <summary>Outlined toon material for characters and animals.</summary>
    public static Material Char(Color col, float outline = 0.02f)
    {
        var m = new Material(OutlineSh);
        m.SetColor("_Tint", col);
        m.SetColor("_OutlineColor", new Color(col.r * 0.28f, col.g * 0.22f, col.b * 0.34f, 1));
        m.SetFloat("_Outline", outline);
        m.SetColor("_RimColor", new Color(1, 1, 1, 0.3f));
        return m;
    }

    // ------------------------------------------------------------------ textures
    static float Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    static float ValueNoise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int xa = ((x0 % period) + period) % period, xb = (xa + 1) % period;
        int ya = ((y0 % period) + period) % period, yb = (ya + 1) % period;
        float a = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx);
        float b = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx);
        return Mathf.Lerp(a, b, fy);
    }

    static float Fbm(float u, float v, int seed)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        int period = 4;
        for (int o = 0; o < 4; o++)
        {
            sum += ValueNoise(u * period, v * period, period, seed + o * 17) * amp;
            norm += amp; amp *= 0.5f; period *= 2;
        }
        return sum / norm;
    }

    /// <summary>R = voronoi edge distance, G = cell id, B/A = two tileable fbm layers.</summary>
    static Texture2D MakeNoise(int size, int cells)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "FarmNoise" };
        var px = new Color32[size * size];
        var pts = new Vector2[cells * cells];
        for (int j = 0; j < cells; j++)
            for (int i = 0; i < cells; i++)
                pts[j * cells + i] = new Vector2(i + 0.15f + 0.7f * Hash(i, j, 11), j + 0.15f + 0.7f * Hash(i, j, 23));
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float cx = u * cells, cy = v * cells;
                int ix = Mathf.FloorToInt(cx), iy = Mathf.FloorToInt(cy);
                float f1 = 99, f2 = 99, id = 0;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        int qx = ix + di, qy = iy + dj;
                        int wx = ((qx % cells) + cells) % cells, wy = ((qy % cells) + cells) % cells;
                        Vector2 p = pts[wy * cells + wx] + new Vector2(qx - wx, qy - wy);
                        float d = Vector2.Distance(p, new Vector2(cx, cy));
                        if (d < f1) { f2 = f1; f1 = d; id = Hash(wx, wy, 5); }
                        else if (d < f2) f2 = d;
                    }
                px[y * size + x] = new Color32(
                    (byte)(Mathf.Clamp01((f2 - f1) * 1.5f) * 255f),
                    (byte)(id * 255f),
                    (byte)(Mathf.Clamp01(Fbm(u, v, 3)) * 255f),
                    (byte)(Mathf.Clamp01(Fbm(u, v, 91)) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return tex;
    }

    static Texture2D MakeDot(int size, bool star)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = star ? "Spark" : "Dot" };
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / size * 2 - 1;
                float a;
                if (star)
                {
                    float d = Mathf.Pow(Mathf.Abs(u), 0.55f) + Mathf.Pow(Mathf.Abs(v), 0.55f);
                    a = Mathf.Clamp01(1.15f - d);
                    a = a * a * 2.2f + Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v) * 2.4f);
                }
                else
                {
                    float d = Mathf.Sqrt(u * u + v * v);
                    a = Mathf.SmoothStep(1f, 0.72f, d);
                }
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return tex;
    }

    static Texture2D MakeChip(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Chip" };
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / size * 2 - 1), v = Mathf.Abs((y + 0.5f) / size * 2 - 1);
                float d = Mathf.Max(u, v);
                float cx = Mathf.Max(u - 0.55f, 0), cy = Mathf.Max(v - 0.55f, 0);
                float rd = Mathf.Sqrt(cx * cx + cy * cy) / 0.38f;
                float a = Mathf.Clamp01((1f - Mathf.Max(rd, d * 0.0f)) * 6f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return tex;
    }
}
