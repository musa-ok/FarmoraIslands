using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== nature
    public static Mesh Tree(int seed, bool big, uint leaf = 0x4FBF5B)
    {
        return Get("tree" + seed + big + leaf, b =>
        {
            float s = big ? 1f : 0.72f;
            b.C(0x9B6A47); b.Cyl(V(0, 0, 0), 0.3f * s, 0.17f * s, 0.3f * s, 9, false);
            b.Cyl(V(0, 0.3f * s, 0), 0.17f * s, 0.13f * s, 0.9f * s, 9, false);
            b.Shade(0, 0, 0.5f * s, 0.75f);
            int f = b.Count;
            b.C(leaf);
            b.Blob(V(0, 1.9f * s, 0), V(1.05f, 0.98f, 1.05f) * s, 0.085f, 1.55f, seed * 3.7f, big ? 3 : 2);
            b.Shade(f, 0.9f * s, 2.0f * s, 0.74f);
            b.Sway(f, 0.9f * s, 3.0f * s, 0.8f);
        });
    }

    public static readonly Vector3 BushCentre = new Vector3(0, 0.62f, 0), BushRadii = new Vector3(1.0f, 0.62f, 0.95f);

    /// <summary>A big, low berry bush (blueberries, blackberries): a mound of leaves on a few short stems. Its fruit sits
    /// on the surface BushCentre + direction * BushRadii.</summary>
    public static Mesh BerryBush(int seed, uint leaf)
    {
        return Get("berrybush" + seed + "_" + leaf, b =>
        {
            b.C(0x8A5A34); for (int i = 0; i < 3; i++) { float a = i * 2.1f + seed; b.Cyl(V(Mathf.Cos(a) * 0.2f, 0, Mathf.Sin(a) * 0.2f), 0.07f, 0.05f, 0.4f, 6, false); }
            int f = b.Count;
            b.C(leaf); b.Blob(BushCentre, BushRadii, 0.07f, 1.7f, seed * 3.1f, 3, false, -0.5f);
            Color32 k = MeshB.H(leaf); uint lighter = (uint)(Mathf.Min(255, k.r + 26) << 16 | Mathf.Min(255, k.g + 26) << 8 | Mathf.Min(255, k.b + 14));
            b.C(lighter); b.Blob(V(-0.42f, 0.95f, 0.1f), V(0.5f, 0.4f, 0.5f), 0.08f, 1.9f, seed * 1.7f, 2); b.Blob(V(0.5f, 0.88f, -0.05f), V(0.46f, 0.36f, 0.46f), 0.08f, 1.9f, seed * 2.3f, 2);
            b.Shade(f, 0.15f, 1.1f, 0.72f);
            b.Sway(f, 0.3f, 1.6f, 0.5f);
        });
    }

    public const float PalmTop = 2.55f;

    /// <summary>Coconut palm with a gently leaning trunk; the crown sits at (PalmLean, PalmTop).</summary>
    public static Mesh Palm(int seed)
    {
        return Get("palm" + seed, b =>
        {
            const int n = 7;
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                Vector3 p0 = V(0.45f * t0 * t0, PalmTop * t0, 0), p1 = V(0.45f * t1 * t1, PalmTop * t1, 0);
                b.C(i % 2 == 0 ? 0xB98552u : 0xA8743Fu);
                b.Capsule(p0, p1, Mathf.Lerp(0.2f, 0.12f, t0), Mathf.Lerp(0.2f, 0.12f, t1), 8, 2);
            }
            int f = b.Count;
            Vector3 top = V(0.45f, PalmTop, 0);
            for (int i = 0; i < 8; i++)
            {
                b.Push(top, V(0, i * 45f + seed * 13, 0));
                for (int k = 0; k < 3; k++)
                {
                    float a0 = 18 - k * 34f, a1 = 18 - (k + 1) * 34f;
                    Vector3 q0 = V(Mathf.Cos(a0 * Mathf.Deg2Rad) * 0.45f * k, Mathf.Sin(18 * Mathf.Deg2Rad) * 0.45f * k - k * k * 0.07f, 0);
                    Vector3 q1 = V(Mathf.Cos(a1 * Mathf.Deg2Rad) * 0.45f * (k + 1), Mathf.Sin(18 * Mathf.Deg2Rad) * 0.45f * (k + 1) - (k + 1) * (k + 1) * 0.07f, 0);
                    b.C(i % 2 == 0 ? 0x3DBB6Bu : 0x57CF7Fu);
                    b.Push(Matrix4x4.Scale(V(1, 0.35f, 1)));
                    b.Capsule(q0, q1, 0.2f - k * 0.045f, 0.16f - k * 0.05f, 6, 2);
                    b.Pop();
                }
                b.Pop();
            }
            b.Sway(f, PalmTop - 0.8f, PalmTop + 0.6f, 0.9f);
        });
    }

    public static Mesh Maple(int seed)
    {
        return Get("maple" + seed, b =>
        {
            b.C(0x7A5236); b.Cyl(V(0, 0, 0), 0.2f, 0.11f, 1.0f, 8, false);
            int f = b.Count;
            uint[] cols = { 0xF2852B, 0xE8552B, 0xF7B733 };
            for (int i = 0; i < 4; i++)
            {
                float a = seed + i * 1.9f;
                b.C(cols[(seed + i) % 3]);
                b.Blob(V(Mathf.Cos(a) * 0.38f, 1.25f + (i % 2) * 0.42f, Mathf.Sin(a) * 0.38f), V(0.62f, 0.52f, 0.62f), 0.1f, 1.8f, seed * 2 + i, 2);
            }
            b.Shade(f, 0.8f, 1.5f, 0.78f);
            b.Sway(f, 0.8f, 2.6f, 0.8f);
        });
    }

    public static Mesh SnowPine => Get("snowpine", b =>
    {
        b.C(0x7A5236); b.Cyl(V(0, 0, 0), 0.13f, 0.1f, 0.4f, 7, false);
        int f = b.Count;
        for (int i = 0; i < 3; i++)
        {
            float y = 0.35f + i * 0.5f, r = 0.62f - i * 0.15f;
            b.C(0x2F9A78); b.Cyl(V(0, y, 0), r, 0.02f, 0.75f, 9, false, true);
            b.C(0xFFFFFF); b.Cyl(V(0, y + 0.3f, 0), r * 0.62f, 0.0f, 0.46f, 9, false);
        }
        b.Sway(f, 0.4f, 2.6f, 0.5f);
    });

    public static Mesh Cactus(int seed)
    {
        return Get("cactus" + seed, b =>
        {
            b.C(0x4FB56A); b.Capsule(V(0, 0.1f, 0), V(0, 0.95f, 0), 0.17f, 0.15f, 9, 3);
            for (int s = -1; s <= 1; s += 2)
            {
                float y = 0.42f + (s > 0 ? 0.16f : 0f);
                b.Capsule(V(0, y, 0), V(s * 0.3f, y + 0.02f, 0), 0.09f, 0.09f, 7, 2);
                b.Capsule(V(s * 0.3f, y + 0.02f, 0), V(s * 0.3f, y + 0.36f, 0), 0.09f, 0.08f, 7, 2);
            }
            b.C(0xFF6FA3); b.Sphere(V(0, 1.1f, 0), V(0.07f, 0.045f, 0.07f), 7, 5);
            b.Shade(0, 0, 0.5f, 0.82f);
        });
    }

    public static Mesh LilyPad => Get("lily", b =>
    {
        b.C(0x4CC46A); b.Cyl(V(0, 0, 0), 0.26f, 0.26f, 0.025f, 12, true);
        b.C(0xFF8FB8); for (int i = 0; i < 6; i++) { b.Push(V(0.05f, 0.03f, 0.03f), V(0, i * 60, 0)); b.Sphere(V(0.05f, 0.02f, 0), V(0.06f, 0.02f, 0.03f), 6, 4); b.Pop(); }
        b.C(0xFFE04A); b.Sphere(V(0.05f, 0.05f, 0.03f), 0.025f, 6, 4);
    });

    public static Mesh Snowman => Get("snowman", b =>
    {
        b.C(0xFFFFFF); b.Sphere(V(0, 0.26f, 0), 0.3f, 12, 9); b.Sphere(V(0, 0.68f, 0), 0.21f, 12, 9);
        b.C(0xFF8A2A); b.Push(V(0, 0.68f, -0.2f), V(-90, 0, 0)); b.Cyl(V(0, 0, 0), 0.035f, 0f, 0.14f, 6, false); b.Pop();
        b.C(0x1E1A24); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.07f, 0.75f, -0.18f), 0.02f, 5, 4);
        b.C(0xE8383C); b.Torus(V(0, 0.52f, 0), 0.19f, 0.045f, 12, 5);
    });

    /// <summary>Point on the canopy surface of Tree(seed, big) for a unit direction (used to hang fruit).</summary>
    public static Vector3 TreeSurface(int seed, bool big, Vector3 dir)
    {
        float s = big ? 1f : 0.72f;
        float k = 1f + 0.085f * (MeshB.N3(dir * 1.55f, seed * 3.7f) * 2f - 1f) * 2f;
        return new Vector3(0, 1.9f * s, 0) + Vector3.Scale(dir, new Vector3(1.05f, 0.98f, 1.05f) * s) * k;
    }

    public static Mesh Pine => Get("pine", b =>
    {
        b.C(0x9B6A47); b.Cyl(V(0, 0, 0), 0.11f, 0.09f, 0.4f, 7, false);
        int f = b.Count;
        b.C(0x2FAE7E); b.Blob(V(0, 1.35f, 0), V(0.42f, 1.05f, 0.42f), 0.05f, 2.2f, 4.2f, 2);
        b.Shade(f, 0.3f, 1.3f, 0.75f);
        b.Sway(f, 0.3f, 2.6f, 0.8f);
    });

    public static Mesh Bush(int seed)
    {
        return Get("bush" + seed, b =>
        {
            b.C(0x7ADDB2); b.Blob(V(0, 0.26f, 0), V(0.62f, 0.42f, 0.5f), 0.07f, 1.8f, seed * 5.3f, 2, false, -0.24f);
            b.Shade(0, 0, 0.4f, 0.78f);
            for (int i = 0; i < 4; i++)
            {
                float a = seed + i * 1.9f;
                Vector3 p = V(Mathf.Cos(a) * 0.3f, 0.55f + 0.06f * Mathf.Sin(a * 3), Mathf.Sin(a) * 0.2f - 0.12f);
                b.C(0xFFFFFF);
                for (int k = 0; k < 5; k++) { float pa = k * 1.2566f; b.Sphere(p + V(Mathf.Cos(pa) * 0.045f, 0, Mathf.Sin(pa) * 0.045f), V(0.04f, 0.018f, 0.04f), 6, 4); }
                b.C(0x9BB8F2); b.Sphere(p + V(0, 0.012f, 0), V(0.028f, 0.022f, 0.028f), 6, 4);
            }
            b.Sway(0, 0.2f, 1.0f, 0.3f);
        });
    }

    public static Mesh Rock(int seed)
    {
        return Get("rock" + seed, b =>
        {
            b.C(0xD8B79B); b.Blob(V(0, 0.11f, 0), V(0.3f, 0.2f, 0.24f), 0.12f, 1.4f, seed * 2.1f, 1, true, -0.1f);
            b.C(0xD77C5B); b.Blob(V(-0.3f, 0.06f, -0.1f), V(0.14f, 0.11f, 0.13f), 0.12f, 1.4f, seed * 4.3f, 1, true, -0.06f);
            b.C(0xC9A387); b.Blob(V(-0.16f, 0.04f, -0.26f), V(0.09f, 0.07f, 0.09f), 0.12f, 1.4f, seed * 1.3f, 1, true, -0.04f);
        });
    }

    public static Mesh Flowers(int seed)
    {
        return Get("flowers" + seed, b =>
        {
            uint[] heads = { 0xFFF3C2, 0xFFFFFF, 0xFFB7D0, 0xFFD84A };
            for (int i = 0; i < 5; i++)
            {
                float a = seed * 1.3f + i * 2.4f, r = 0.07f + (i % 3) * 0.07f, h = 0.2f + (i * 0.37f % 1f) * 0.16f;
                Vector3 p = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                b.Push(p, V(Mathf.Sin(a) * 9, 0, Mathf.Cos(a) * 9));
                b.C(0x4CAC43); b.Cyl(V(0, 0, 0), 0.012f, 0.009f, h, 5, false);
                b.C(0x5CC64E); b.Sphere(V(0.03f, h * 0.4f, 0), V(0.04f, 0.012f, 0.018f), 6, 4);
                b.C(heads[(seed + i / 2) % heads.Length]); b.Sphere(V(0, h + 0.035f, 0), V(0.045f, 0.058f, 0.045f), 8, 6);
                b.Pop();
            }
            b.Sway(0, 0, 0.5f, 0.7f);
        });
    }

    /// <summary>A few tulips in one colour.</summary>
    public static Mesh Tulips(int seed)
    {
        return Get("tulips" + seed, b =>
        {
            uint[] cols = { 0xFF5A6E, 0xFFB52E, 0xFF8FD0, 0xB98CF5, 0xFFFFFF, 0xFFE04A };
            uint col = cols[seed % cols.Length];
            for (int i = 0; i < 4; i++)
            {
                float a = seed * 0.9f + i * 1.7f, r = 0.05f + (i % 2) * 0.09f, h = 0.2f + (i * 0.41f % 1f) * 0.12f;
                b.Push(V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), V(Mathf.Sin(a) * 7, 0, Mathf.Cos(a) * 7));
                b.C(0x4CAC43); b.Cyl(V(0, 0, 0), 0.013f, 0.01f, h, 5, false);
                b.C(0x5CC64E); b.Sphere(V(0.035f, h * 0.35f, 0), V(0.05f, 0.014f, 0.02f), 6, 4);
                b.C(col); b.Sphere(V(0, h + 0.045f, 0), V(0.042f, 0.062f, 0.042f), 8, 6);
                b.Pop();
            }
            b.Sway(0, 0, 0.5f, 0.6f);
        });
    }

    /// <summary>Two or three little mushrooms.</summary>
    public static Mesh Mushrooms(int seed)
    {
        return Get("mushrooms" + seed, b =>
        {
            uint cap = seed % 2 == 0 ? 0xE8383Cu : 0xD9A05Bu;
            for (int i = 0; i < 3; i++)
            {
                float a = seed * 1.1f + i * 2.2f, r = i == 0 ? 0f : 0.11f, sc = i == 0 ? 1f : 0.65f;
                Vector3 p = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                b.C(0xFFF3DC); b.Cyl(p, 0.028f * sc, 0.022f * sc, 0.1f * sc, 7, false);
                b.C(cap); b.Sphere(p + V(0, 0.1f * sc, 0), V(0.075f, 0.05f, 0.075f) * sc, 9, 6);
                if (seed % 2 == 0) { b.C(0xFFFFFF); b.Sphere(p + V(0.03f * sc, 0.135f * sc, 0.02f * sc), V(0.015f, 0.008f, 0.015f) * sc, 5, 3); b.Sphere(p + V(-0.035f * sc, 0.125f * sc, -0.02f * sc), V(0.012f, 0.007f, 0.012f) * sc, 5, 3); }
            }
        });
    }

    /// <summary>A handful of small stones.</summary>
    public static Mesh Pebbles(int seed)
    {
        return Get("pebbles" + seed, b =>
        {
            uint[] cols = { 0xC9C2B6, 0xB0A898, 0xD9D2C6 };
            for (int i = 0; i < 4; i++)
            {
                float a = seed * 1.7f + i * 1.9f, r = 0.04f + i * 0.045f, sc = 0.6f + (i * 0.37f % 1f) * 0.7f;
                b.C(cols[(seed + i) % cols.Length]); b.Sphere(V(Mathf.Cos(a) * r, 0.02f * sc, Mathf.Sin(a) * r), V(0.06f, 0.035f, 0.05f) * sc, 7, 5);
            }
        });
    }

    /// <summary>Sea shells and a starfish for the beaches.</summary>
    public static Mesh Shells(int seed)
    {
        return Get("shells" + seed, b =>
        {
            b.C(0xFFE3D0); b.Sphere(V(0, 0.025f, 0), V(0.07f, 0.03f, 0.06f), 8, 5);
            b.C(0xF7B8A0); for (int i = -1; i <= 1; i++) b.Sphere(V(i * 0.03f, 0.04f, 0), V(0.008f, 0.02f, 0.055f), 4, 4);
            b.C(seed % 2 == 0 ? 0xFF8A6Bu : 0xFFC56Bu);
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + seed; b.Sphere(V(0.2f + Mathf.Cos(a) * 0.05f, 0.015f, 0.08f + Mathf.Sin(a) * 0.05f), V(0.03f + Mathf.Abs(Mathf.Cos(a)) * 0.03f, 0.012f, 0.03f + Mathf.Abs(Mathf.Sin(a)) * 0.03f), 5, 3); }
            b.C(0xFFFFFF); b.Sphere(V(-0.16f, 0.02f, 0.12f), V(0.04f, 0.03f, 0.04f), 7, 5);
        });
    }

    /// <summary>Little ice crystals for the snow.</summary>
    public static Mesh IceShards(int seed)
    {
        return Get("ice" + seed, b =>
        {
            for (int i = 0; i < 4; i++)
            {
                float a = seed * 1.3f + i * 1.6f, r = i == 0 ? 0 : 0.1f, h = 0.12f + (i * 0.43f % 1f) * 0.14f;
                b.Push(V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), V(Mathf.Sin(a) * 14, i * 40, Mathf.Cos(a) * 14));
                b.C(i % 2 == 0 ? 0xBFE6FFu : 0xE6F6FFu); b.Cyl(V(0, 0, 0), 0.04f, 0f, h, 5, false, false, false);
                b.Pop();
            }
        });
    }

    /// <summary>Tall yellow flowers for the bee garden.</summary>
    public static Mesh Sunflowers(int seed)
    {
        return Get("sunflowers" + seed, b =>
        {
            for (int i = 0; i < 5; i++)
            {
                float a = seed * 1.1f + i * 1.5f, r = 0.06f + (i % 3) * 0.1f, h = 0.34f + (i * 0.29f % 1f) * 0.2f;
                b.Push(V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), V(Mathf.Sin(a) * 6, 0, Mathf.Cos(a) * 6));
                b.C(0x3F9A3C); b.Cyl(V(0, 0, 0), 0.016f, 0.012f, h, 5, false);
                b.C(0x52BA5A); b.Sphere(V(0.045f, h * 0.45f, 0), V(0.06f, 0.016f, 0.03f), 6, 4); b.Sphere(V(-0.04f, h * 0.65f, 0.01f), V(0.05f, 0.014f, 0.026f), 6, 4);
                b.Push(V(0, h + 0.03f, 0), V(-55, 0, 0));
                b.C(0xFFD21F); b.Sphere(V(0, 0, 0), V(0.085f, 0.022f, 0.085f), 10, 4);
                b.C(0xFFE65A); b.Torus(V(0, 0.004f, 0), 0.075f, 0.022f, 10, 4);
                b.C(0x8A5A24); b.Sphere(V(0, 0.012f, 0), V(0.04f, 0.02f, 0.04f), 8, 4);
                b.Pop(); b.Pop();
            }
            b.Sway(0, 0, 0.6f, 0.5f);
        });
    }

    public static Mesh Tuft(int seed)
    {
        return Get("tuft" + seed, b =>
        {
            for (int i = 0; i < 5; i++)
            {
                float a = seed + i * 1.37f;
                b.Push(V(Mathf.Cos(a) * 0.05f, 0, Mathf.Sin(a) * 0.05f), V(Mathf.Sin(a) * 22, 0, Mathf.Cos(a) * 22));
                b.C(i % 2 == 0 ? 0x49C23Cu : 0x7BE366u); b.Cyl(V(0, 0, 0), 0.022f, 0f, 0.13f + (i % 3) * 0.04f, 4, false);
                b.Pop();
            }
            b.Sway(0, 0, 0.25f, 0.8f);
        });
    }

    public static Mesh Cloud(int seed)
    {
        return Get("cloud" + seed, b =>
        {
            b.C(0xFFFFFF);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 1.5f;
                float r = 1.2f + 0.5f * Mathf.Sin(seed * 2.1f + i * 1.7f);
                b.Blob(V(x, r * 0.45f, 0.3f * Mathf.Sin(i * 3.1f + seed)), V(r * 1.15f, r * 0.85f, r), 0.05f, 1.2f, seed + i, 2, false, -r * 0.3f);
            }
        });
    }

    // ================================================================== field
    public static Mesh FieldBase(float w, float h, int nx, int nz, float cell)
    {
        var b = new MeshB();
        b.C(0xE9B340); b.RRectSlab(V(0, 0.002f, 0), w + 0.36f, h + 0.36f, 0.34f, 0.03f, 6);
        b.C(0xF8D468); b.RRectSlab(V(0, 0.012f, 0), w + 0.16f, h + 0.16f, 0.26f, 0.03f, 6);
        float x0 = -(nx - 1) * cell * 0.5f, z0 = -(nz - 1) * cell * 0.5f;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                Vector3 c = V(x0 + i * cell, 0.045f, z0 + j * cell);
                bool horiz = (i + j) % 2 == 0;
                b.C(0xEFBE4A);
                for (int k = -1; k <= 1; k++)
                {
                    float o = k * cell * 0.3f;
                    if (horiz) b.Box(c + V(0, 0, o), V(cell * 0.86f, 0.012f, cell * 0.13f));
                    else b.Box(c + V(o, 0, 0), V(cell * 0.13f, 0.012f, cell * 0.86f));
                }
            }
        return b.ToMesh("field");
    }

    /// <summary>Planted soil patch: pale while it waits for water, dark once watered.</summary>
    public static Mesh Soil(bool wet)
    {
        return Get(wet ? "soilwet" : "soildry", b =>
        {
            b.C(wet ? 0xB9571Fu : 0xE2A968u); b.RBox(V(0, 0.05f, 0), V(0.74f, 0.08f, 0.74f), 0.035f, 1);
            b.C(wet ? 0x9E4615u : 0xCF9450u);
            for (int k = -1; k <= 1; k++) b.RBox(V(k * 0.22f, 0.092f, 0), V(0.1f, 0.03f, 0.62f), 0.014f, 1);
        });
    }

    /// <summary>
    /// Storage beside the barn where workers drop the harvest. It is rebuilt at every upgrade level:
    /// stone base, taller walls, a bigger roof, lanterns, flags and finally gold trim.
    /// </summary>
    public static Mesh Storage(int lvl)
    {
        lvl = Mathf.Clamp(lvl, 0, 8);
        return Get("storage" + lvl, b =>
        {
            float wallH = 0.5f + (lvl >= 2 ? 0.22f : 0f) + (lvl >= 5 ? 0.2f : 0f);       // front wall
            float backH = wallH + 0.3f;
            float postH = backH + 0.82f;
            uint wood = lvl >= 6 ? 0xE0B870u : 0xC98A50u, trim = lvl >= 6 ? 0xFFC928u : 0xA96F3Cu;
            float y0 = 0;
            if (lvl >= 1)
            {
                // stone footing
                b.C(0xB9BDC8); b.RBox(V(0, 0.1f, 0), V(2.1f, 0.2f, 1.5f), 0.05f, 1);
                b.C(0x9AA0AE); for (int i = -2; i <= 2; i++) b.RBox(V(i * 0.4f, 0.1f, -0.76f), V(0.3f, 0.14f, 0.04f), 0.02f, 1);
                y0 = 0.14f;
            }
            b.C(0x8A5A34); b.RBox(V(0, y0 + 0.06f, 0), V(1.9f, 0.12f, 1.3f), 0.03f, 1);
            b.C(wood);
            b.RBox(V(0, y0 + 0.11f + wallH * 0.5f, -0.6f), V(1.8f, wallH, 0.09f), 0.03f, 1);
            b.RBox(V(0, y0 + 0.1f + backH * 0.5f, 0.6f), V(1.8f, backH, 0.09f), 0.03f, 1);
            for (int s2 = -1; s2 <= 1; s2 += 2) b.RBox(V(s2 * 0.88f, y0 + 0.11f + (wallH + 0.16f) * 0.5f, 0), V(0.09f, wallH + 0.16f, 1.22f), 0.03f, 1);
            b.C(trim);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                b.RBox(V(sx * 0.88f, y0 + (wallH + 0.4f) * 0.5f, -0.6f), V(0.14f, wallH + 0.4f, 0.14f), 0.03f, 1);
                b.RBox(V(sx * 0.88f, y0 + postH * 0.5f, 0.6f), V(0.14f, postH, 0.14f), 0.03f, 1);
                b.RBox(V(sx * 0.45f, y0 + 0.11f + wallH * 0.5f, -0.655f), V(0.08f, wallH, 0.03f), 0.01f, 1);
            }
            b.RBox(V(0, y0 + 0.11f + wallH * 0.5f, -0.655f), V(0.08f, wallH, 0.03f), 0.01f, 1);
            if (lvl >= 2) b.RBox(V(0, y0 + 0.11f + wallH, -0.6f), V(1.84f, 0.07f, 0.12f), 0.02f, 1);
            // roof: a small lean-to at first, a full tiled roof on four posts from level 3
            float ry = y0 + postH + 0.02f;
            if (lvl < 3)
            {
                b.Push(V(0, ry, 0.28f), V(-16, 0, 0));
                b.C(0xE8503F); b.RBox(V(0, 0, 0), V(2.1f, 0.09f, 1.0f), 0.03f, 1);
                b.C(0xF8F4EC); for (int k = -2; k <= 2; k += 2) b.RBox(V(k * 0.42f, 0.012f, 0), V(0.36f, 0.09f, 1.01f), 0.03f, 1);
                b.Pop();
            }
            else
            {
                b.C(trim); for (int sx = -1; sx <= 1; sx += 2) b.RBox(V(sx * 0.88f, y0 + postH * 0.5f, -0.6f), V(0.12f, postH, 0.12f), 0.03f, 1);
                uint roof = lvl >= 7 ? 0x8E44EEu : lvl >= 4 ? 0x2FB5A8u : 0xE8503Fu;
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    b.Push(V(0, ry + 0.2f, sz * 0.4f), V(sz * 26, 0, 0));
                    b.C(roof); b.RBox(V(0, 0, 0), V(2.25f, 0.1f, 1.0f), 0.035f, 1);
                    b.C(0xF8F4EC); for (int k = -2; k <= 2; k += 2) b.RBox(V(k * 0.45f, 0.012f, 0), V(0.3f, 0.1f, 1.01f), 0.035f, 1);
                    b.Pop();
                }
                b.C(trim); b.RBox(V(0, ry + 0.4f, 0), V(2.3f, 0.09f, 0.12f), 0.03f, 1);
            }
            if (lvl >= 4)        // lanterns on the front posts
                for (int sx = -1; sx <= 1; sx += 2) { b.C(0x3A3F4B); b.RBox(V(sx * 0.88f, y0 + wallH + 0.5f, -0.72f), V(0.1f, 0.03f, 0.1f), 0.01f, 1); b.C(0xFFE27A); b.Sphere(V(sx * 0.88f, y0 + wallH + 0.4f, -0.72f), 0.07f, 7, 5); }
            if (lvl >= 5)        // bunting along the front
            {
                uint[] flags = { 0xFF5A6E, 0xFFFFFF, 0x4AA8F5, 0xFFC928 };
                for (int i = 0; i < 7; i++) { b.C(flags[i % 4]); b.Push(V(-0.75f + i * 0.25f, y0 + wallH + 0.34f, -0.68f), V(0, 0, 180)); b.Cyl(V(0, 0, 0), 0.075f, 0f, 0.17f, 3, false, false, false); b.Pop(); }
            }
            if (lvl >= 7) { b.C(0xFFC928); b.Sphere(V(0, ry + 0.56f, 0), 0.12f, 8, 6); b.Cyl(V(0, ry + 0.62f, 0), 0.05f, 0f, 0.22f, 6, false); }
            if (lvl >= 8) for (int sx = -1; sx <= 1; sx += 2) { b.C(0xFFC928); b.Sphere(V(sx * 1.05f, ry + 0.45f, 0), 0.08f, 7, 5); }
            b.C(0xF0CE6E); b.RBox(V(0, y0 + 0.15f, 0), V(1.66f, 0.08f, 1.08f), 0.03f, 1);
            b.Shade(0, 0, 0.5f, 0.85f);
        });
    }
}
