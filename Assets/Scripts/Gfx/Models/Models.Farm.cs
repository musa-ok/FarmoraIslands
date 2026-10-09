using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== wheat, tractor, bakery
    public static Mesh WheatPlant(bool ripe)
    {
        return Get(ripe ? "wheat_r" : "wheat_g", b =>
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 15, tilt = 5 + (i % 3) * 7;
                b.Push(V(0, 0, 0), V(0, a, 0)); b.Push(V(0.05f, 0, 0), V(0, 0, -tilt));
                b.C(ripe ? 0xE2B84Au : 0x6FBF58u); b.Cyl(V(0, 0, 0), 0.014f, 0.01f, 0.5f, 4, false);
                b.C(ripe ? (i % 2 == 0 ? 0xF7CE46u : 0xEDB93Cu) : 0x8BD06Au); b.Sphere(V(0, 0.58f, 0), V(0.036f, 0.11f, 0.036f), 6, 5);
                b.Pop(); b.Pop();
            }
            b.Sway(0, 0.05f, 0.8f, 1f);
        });
    }

    /// <summary>Little combine-tractor, front towards +Z.</summary>
    public static Mesh TractorBody => Get("tractor", b =>
    {
        b.C(0xE8383C); b.RBox(V(0, 0.62f, 0.45f), V(0.78f, 0.5f, 1.1f), 0.1f, 2);          // bonnet
        b.RBox(V(0, 0.55f, -0.45f), V(0.95f, 0.4f, 0.9f), 0.08f, 2);                        // rear deck
        b.C(0x2B2B38); b.RBox(V(0, 0.64f, 1.01f), V(0.6f, 0.34f, 0.04f), 0.02f, 1);         // grille
        b.C(0xFFE27A); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.26f, 0.78f, 1.02f), 0.06f, 8, 6);
        b.C(0x3A3F4B); b.Cyl(V(0.22f, 0.86f, 0.62f), 0.045f, 0.04f, 0.55f, 7, true);        // exhaust
        b.C(0x2B2B38); b.RBox(V(0, 0.82f, -0.42f), V(0.5f, 0.1f, 0.42f), 0.04f, 1);          // seat
        b.RBox(V(0, 1.0f, -0.64f), V(0.5f, 0.36f, 0.08f), 0.04f, 1);
        b.C(0x3A3F4B); b.Push(V(0, 1.0f, 0.02f), V(-55, 0, 0)); b.Torus(V(0, 0, 0), 0.15f, 0.025f, 12, 5); b.Pop();
        b.C(0xFFFFFF);                                                                         // canopy
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) b.Cyl(V(sx * 0.42f, 0.75f, -0.45f + sz * 0.4f), 0.025f, 0.025f, 1.0f, 5, false);
        b.C(0xFFC928); b.RBox(V(0, 1.78f, -0.45f), V(1.0f, 0.08f, 1.0f), 0.035f, 1);
        // wheels
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.Push(V(sx * 0.56f, 0.46f, -0.5f), V(0, 0, 90));
            b.C(0x2B2B38); b.Torus(V(0, 0, 0), 0.36f, 0.11f, 16, 7);
            b.C(0xFFC928); b.Cyl(V(0, -0.07f, 0), 0.28f, 0.28f, 0.14f, 12, true, true);
            b.Pop();
            b.Push(V(sx * 0.46f, 0.26f, 0.66f), V(0, 0, 90));
            b.C(0x2B2B38); b.Torus(V(0, 0, 0), 0.18f, 0.075f, 12, 6);
            b.C(0xFFC928); b.Cyl(V(0, -0.05f, 0), 0.13f, 0.13f, 0.1f, 10, true, true);
            b.Pop();
        }
        // header frame at the front
        b.C(0x4AA8F5); b.RBox(V(0, 0.2f, 1.42f), V(2.3f, 0.14f, 0.5f), 0.04f, 1);
        for (int sx = -1; sx <= 1; sx += 2) { b.RBox(V(sx * 1.14f, 0.34f, 1.42f), V(0.08f, 0.44f, 0.6f), 0.03f, 1); b.Capsule(V(sx * 0.3f, 0.5f, 0.95f), V(sx * 0.6f, 0.26f, 1.3f), 0.04f, 0.04f, 5, 1); }
        b.Shade(0, 0, 0.5f, 0.85f);
    });

    /// <summary>Spinning reel of the tractor header (axis along X).</summary>
    public static Mesh TractorReel => Get("reel", b =>
    {
        b.C(0xFFC928);
        b.Push(V(0, 0, 0), V(0, 0, 90)); b.Cyl(V(0, -1.05f, 0), 0.05f, 0.05f, 2.1f, 6, true, true); b.Pop();
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad;
            Vector3 o = V(0, Mathf.Cos(a) * 0.24f, Mathf.Sin(a) * 0.24f);
            b.C(0xF2554D); b.Capsule(o + V(-1.05f, 0, 0), o + V(1.05f, 0, 0), 0.03f, 0.03f, 5, 1);
            b.C(0xFFC928); for (int sx = -1; sx <= 1; sx += 2) b.Capsule(V(sx * 1.0f, 0, 0), o + V(sx * 1.0f, 0, 0), 0.02f, 0.02f, 4, 1);
        }
    });

    public static Mesh Silo => Get("silo", b =>
    {
        b.C(0xE8EEF5); b.Cyl(V(0, 0, 0), 0.8f, 0.8f, 2.3f, 16, false);
        b.C(0xC9D1DC); for (int k = 0; k < 4; k++) b.Torus(V(0, 0.35f + k * 0.55f, 0), 0.805f, 0.035f, 16, 4);
        b.C(0xE8383C); b.Cyl(V(0, 2.3f, 0), 0.88f, 0.12f, 0.7f, 16, false, true);
        b.Sphere(V(0, 3.02f, 0), 0.12f, 8, 6);
        b.C(0x8A5A34); b.RBox(V(0, 0.45f, -0.8f), V(0.5f, 0.8f, 0.1f), 0.03f, 1);
        b.C(0xF7CE46); b.Blob(V(0.9f, 0.14f, -0.55f), V(0.42f, 0.22f, 0.36f), 0.1f, 2.4f, 3.4f, 2, false, -0.1f);
        b.Shade(0, 0, 0.6f, 0.85f);
    });

    public static Mesh Bakery => Get("bakery", b =>
    {
        const float w = 2.8f, d = 2.2f, wall = 1.7f;
        b.C(0xFBE9C6); b.RBox(V(0, wall * 0.5f, 0), V(w, wall, d), 0.05f, 1);
        b.Prism(new[] { new Vector2(-w * 0.5f, wall - 0.02f), new Vector2(0, 2.7f), new Vector2(w * 0.5f, wall - 0.02f) }, d);
        b.C(0x9A5A3A);
        for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.78f, 2.22f, 0), V(0, 0, sx * -33.5f)); b.RBox(V(0, 0, 0), V(1.95f, 0.14f, d + 0.4f), 0.05f, 1); b.Pop(); }
        b.C(0xB5653F); b.RBox(V(0.85f, 2.55f, 0.3f), V(0.42f, 1.2f, 0.42f), 0.04f, 1);   // chimney
        b.C(0x8D6A55); b.RBox(V(0.85f, 3.17f, 0.3f), V(0.5f, 0.1f, 0.5f), 0.04f, 1);
        b.C(0x8A5A34); b.RBox(V(-0.75f, 0.62f, -d * 0.5f - 0.02f), V(0.6f, 1.24f, 0.07f), 0.04f, 1);   // door
        b.C(0xFFC928); b.Sphere(V(-0.56f, 0.6f, -d * 0.5f - 0.07f), 0.035f, 6, 4);
        // oven mouth with a warm glow
        b.C(0x8D6A55); b.RBox(V(0.55f, 0.72f, -d * 0.5f - 0.03f), V(1.1f, 1.0f, 0.1f), 0.06f, 1);
        b.C(0x3A2A22); b.RBox(V(0.55f, 0.62f, -d * 0.5f - 0.09f), V(0.78f, 0.62f, 0.04f), 0.2f, 2);
        b.C(0xFF8A2A); b.RBox(V(0.55f, 0.5f, -d * 0.5f - 0.11f), V(0.6f, 0.3f, 0.03f), 0.12f, 2);
        b.C(0xFFD84A); b.RBox(V(0.55f, 0.44f, -d * 0.5f - 0.125f), V(0.36f, 0.16f, 0.02f), 0.07f, 2);
        // striped awning
        b.Push(V(0, 1.55f, -d * 0.5f - 0.38f), V(-20, 0, 0));
        for (int i = 0; i < 8; i++) { b.C(i % 2 == 0 ? 0xF2554Du : 0xFFFFFFu); b.RBox(V(-1.3f + (i + 0.5f) * 0.325f, 0, 0), V(0.33f, 0.06f, 0.85f), 0.02f, 1); }
        b.Pop();
        // bread sign
        b.C(0x8A5A34); b.RBox(V(0, 2.05f, -d * 0.5f - 0.05f), V(0.9f, 0.46f, 0.06f), 0.04f, 1);
        b.C(0xC9823A); b.RBox(V(0, 2.05f, -d * 0.5f - 0.1f), V(0.56f, 0.26f, 0.08f), 0.11f, 2);
        b.Shade(0, 0, 0.5f, 0.86f);
    });

    /// <summary>Milking unit that clips under a cow: four cups, a hose and a can (cow faces +X).</summary>
    public static Mesh MilkPump => Get("milkpump", b =>
    {
        b.C(0xC9D1DC);
        for (int i = 0; i < 4; i++) { float x = -0.3f + (i % 2) * 0.14f, z = -0.1f + (i / 2) * 0.12f; b.Cyl(V(x, 0.26f, z), 0.028f, 0.034f, 0.12f, 6, true); b.C(0xFF8FB8); b.Cyl(V(x, 0.37f, z), 0.03f, 0.03f, 0.03f, 6, true); b.C(0xC9D1DC); }
        b.C(0x4AA8F5); b.Sphere(V(-0.23f, 0.22f, -0.04f), V(0.11f, 0.06f, 0.1f), 8, 5);
        b.C(0xFF8FB8); b.Capsule(V(-0.23f, 0.2f, -0.06f), V(-0.25f, 0.1f, -0.42f), 0.022f, 0.022f, 5, 2); b.Capsule(V(-0.25f, 0.1f, -0.42f), V(-0.25f, 0.34f, -0.62f), 0.022f, 0.022f, 5, 2);
        b.C(0xD6E0EC); b.Cyl(V(-0.25f, 0, -0.7f), 0.14f, 0.14f, 0.3f, 12, false, true);
        b.Cyl(V(-0.25f, 0.3f, -0.7f), 0.14f, 0.08f, 0.07f, 12, false);
        b.C(0xEEF3F8); b.Cyl(V(-0.25f, 0.37f, -0.7f), 0.09f, 0.09f, 0.04f, 12, true);
    });

    public static Mesh Igloo => Get("igloo", b =>
    {
        b.C(0xF4F8FF); b.Sphere(V(0, 0, 0), V(0.95f, 0.8f, 0.95f), 16, 10);
        b.C(0xDCE6F5); for (int k = 1; k <= 3; k++) b.Torus(V(0, k * 0.2f, 0), Mathf.Sqrt(Mathf.Max(0.01f, 1 - (k * 0.25f) * (k * 0.25f))) * 0.95f, 0.012f, 16, 3);
        b.C(0xF4F8FF); b.Push(V(0, 0, -0.85f), V(90, 0, 0)); b.Cyl(V(0, -0.25f, -0.0f), 0.4f, 0.4f, 0.5f, 12, false); b.Pop();
        b.C(0x2B3A55); b.Push(V(0, 0, -1.11f), V(90, 0, 0)); b.Cyl(V(0, 0, 0), 0.3f, 0.3f, 0.02f, 12, true); b.Pop();
    });

    public static Mesh FishHut => Get("fishhut", b =>
    {
        b.C(0x8A5A34); for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) b.Cyl(V(sx * 0.55f, 0, sz * 0.45f), 0.06f, 0.06f, 0.4f, 6, false);
        b.C(0xB7774A); b.RBox(V(0, 0.42f, 0), V(1.5f, 0.1f, 1.3f), 0.03f, 1);
        b.C(0xD9A866); b.RBox(V(0, 0.95f, 0.05f), V(1.3f, 1.0f, 1.05f), 0.04f, 1);
        b.Prism(new[] { new Vector2(-0.65f, 1.43f), new Vector2(0, 1.95f), new Vector2(0.65f, 1.43f) }, 1.05f);
        b.C(0x2F7BD6);
        for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.4f, 1.76f, 0.05f), V(0, 0, sx * -38.5f)); b.RBox(V(0, 0, 0), V(1.05f, 0.1f, 1.35f), 0.04f, 1); b.Pop(); }
        b.C(0x4B2420); b.Box(V(-0.25f, 0.82f, -0.48f), V(0.4f, 0.7f, 0.02f));
        b.C(0xFAEBC8); b.Capsule(V(0.1f, 1.3f, -0.55f), V(0.6f, 1.3f, -0.55f), 0.015f, 0.015f, 4, 1);
        for (int i = 0; i < 3; i++) { b.Push(V(0.18f + i * 0.17f, 1.12f, -0.56f), V(90, 0, 90)); b.C(i == 1 ? 0xFFB52Eu : 0x4AA8F5u); b.Sphere(V(0, 0, 0), V(0.03f, 0.045f, 0.1f), 6, 5); b.Pop(); }
    });

    public static Mesh Reeds(int seed)
    {
        return Get("reeds" + seed, b =>
        {
            for (int i = 0; i < 6; i++)
            {
                float a = seed + i * 1.3f, r = 0.05f + (i % 3) * 0.07f, h = 0.5f + (i * 0.37f % 1f) * 0.35f;
                b.Push(V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), V(Mathf.Sin(a) * 7, 0, Mathf.Cos(a) * 7));
                b.C(0x5FB56A); b.Cyl(V(0, 0, 0), 0.014f, 0.01f, h, 4, false);
                if (i % 2 == 0) { b.C(0x7A4A24); b.Capsule(V(0, h - 0.02f, 0), V(0, h + 0.12f, 0), 0.03f, 0.03f, 5, 2); }
                b.Pop();
            }
            b.Sway(0, 0, 0.9f, 0.9f);
        });
    }

    // ================================================================== fishing, animals, machines
    public static Mesh Pier => Get("pier", b =>
    {
        for (int i = 0; i < 5; i++) { b.C(i % 2 == 0 ? 0xD9A866u : 0xC9955Au); b.RBox(V(0, 0.05f, 0.2f + i * 0.36f), V(1.3f, 0.09f, 0.33f), 0.03f, 1); }
        b.C(0x8A5A34);
        for (int sx = -1; sx <= 1; sx += 2) for (int k = 0; k < 2; k++) { b.Cyl(V(sx * 0.58f, -0.9f, 0.3f + k * 1.3f), 0.07f, 0.07f, 1.25f, 7, true); }
        b.C(0xFAEBC8); for (int sx = -1; sx <= 1; sx += 2) b.Capsule(V(sx * 0.58f, 0.3f, 0.3f), V(sx * 0.58f, 0.3f, 1.6f), 0.025f, 0.025f, 5, 1);
    });

    public static Mesh Bobber => Get("bobber", b =>
    {
        b.C(0xFFFFFF); b.Sphere(V(0, 0, 0), 0.1f, 10, 8);
        b.C(0xE8383C); b.Sphere(V(0, 0.035f, 0), V(0.101f, 0.075f, 0.101f), 10, 6);
        b.Cyl(V(0, 0.08f, 0), 0.012f, 0.012f, 0.12f, 5, true);
    });

    public static Mesh Rod => Get("rod", b =>
    {
        b.C(0x8A5A34); b.Capsule(V(0, 0, 0), V(0, 0.35f, 0), 0.03f, 0.024f, 6, 2);
        b.C(0xD9B46A); b.Capsule(V(0, 0.35f, 0), V(0, 1.5f, 0), 0.022f, 0.008f, 6, 2);
        b.C(0x3A3F4B); b.Push(V(0.04f, 0.3f, 0), V(0, 0, 90)); b.Cyl(V(0, -0.02f, 0), 0.05f, 0.05f, 0.04f, 8, true, true); b.Pop();
    });

    public static Mesh Bucket => Get("bucket", b =>
    {
        b.C(0xAEB9C8); b.Cyl(V(0, 0, 0), 0.2f, 0.27f, 0.36f, 14, false, true);
        b.C(0x8D99AA); b.Cyl(V(0, 0.02f, 0), 0.185f, 0.25f, 0.34f, 14, false, false);
        b.C(0xC9D1DC); b.Torus(V(0, 0.36f, 0), 0.27f, 0.018f, 14, 4);
    });
    public static Mesh MilkDisc => Get("milkdisc", b => { b.C(0xFFFFFF); b.Cyl(V(0, 0, 0), 0.2f, 0.2f, 0.02f, 14, true); });

    public static Mesh MilkMachine => Get("milkmachine", b =>
    {
        b.C(0x8A5A34); b.RBox(V(0, 0.08f, 0), V(1.3f, 0.16f, 0.9f), 0.03f, 1);
        b.C(0xC9D1DC); b.Cyl(V(-0.25f, 0.16f, 0), 0.34f, 0.34f, 0.8f, 14, false);
        b.C(0xE8EEF5); b.Sphere(V(-0.25f, 0.96f, 0), V(0.34f, 0.16f, 0.34f), 14, 6);
        b.C(0x2FB5A8); b.Torus(V(-0.25f, 0.45f, 0), 0.345f, 0.03f, 14, 4); b.Torus(V(-0.25f, 0.8f, 0), 0.345f, 0.03f, 14, 4);
        b.C(0x4AA8F5); b.RBox(V(0.38f, 0.42f, 0), V(0.4f, 0.52f, 0.5f), 0.06f, 2);
        b.C(0xFFFFFF); b.Push(V(0.38f, 0.5f, -0.26f), V(-90, 0, 0)); b.Cyl(V(0, 0, 0), 0.11f, 0.11f, 0.02f, 12, true); b.Pop();
        b.C(0xE8383C); b.Capsule(V(0.38f, 0.5f, -0.285f), V(0.43f, 0.57f, -0.285f), 0.012f, 0.008f, 4, 1);
        b.C(0xFF8FB8); b.Capsule(V(-0.25f, 1.08f, 0), V(0.1f, 1.2f, 0), 0.035f, 0.035f, 6, 2); b.Capsule(V(0.1f, 1.2f, 0), V(0.38f, 0.7f, 0), 0.035f, 0.035f, 6, 2);
        b.C(0xFFC928); b.Sphere(V(0.38f, 0.74f, 0), 0.07f, 8, 6);
        b.Shade(0, 0, 0.4f, 0.85f);
    });

    public static Mesh Horseshoe => Get("horseshoe", b =>
    {
        b.C(0xFFC928);
        Vector3 prev = Vector3.zero;
        for (int i = 0; i <= 10; i++)
        {
            float a = (-30 + i * 24) * Mathf.Deg2Rad;
            Vector3 p = V(Mathf.Cos(a) * 0.2f, Mathf.Sin(a) * 0.2f + 0.02f, 0);
            if (i > 0) { b.Push(Matrix4x4.Scale(V(1, 1, 0.5f))); b.Capsule(prev, p, 0.055f, 0.055f, 6, 2); b.Pop(); }
            prev = p;
        }
        b.C(0xD98E12); for (int i = 1; i < 10; i += 2) { float a = (-30 + i * 24) * Mathf.Deg2Rad; b.Sphere(V(Mathf.Cos(a) * 0.2f, Mathf.Sin(a) * 0.2f + 0.02f, -0.03f), 0.018f, 5, 4); }
    });

    public static Mesh DuckBody => Get("duck", b =>
    {
        b.C(0xFFFFFF); b.Sphere(V(0, 0.16f, 0), V(0.16f, 0.13f, 0.22f), 12, 8);
        b.Sphere(V(0, 0.24f, -0.2f), V(0.07f, 0.07f, 0.08f), 8, 6);
        b.Sphere(V(0, 0.36f, 0.14f), 0.1f, 12, 8);
        b.Capsule(V(0, 0.2f, 0.12f), V(0, 0.32f, 0.14f), 0.07f, 0.06f, 8, 2);
    });
    public static Mesh DuckBits => Get("duckbits", b =>
    {
        b.C(0xFF9A1F); b.RBox(V(0, 0.34f, 0.25f), V(0.09f, 0.035f, 0.11f), 0.015f, 1);
        b.C(0x1E1A24); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.065f, 0.39f, 0.2f), 0.017f, 6, 4);
        b.C(0xF2EDE2); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.14f, 0.17f, -0.03f), V(0.04f, 0.08f, 0.14f), 8, 5);
    });

    /// <summary>Honey stall: counter, back shelf, yellow striped awning and a honeycomb sign, so the jars are easy to spot.</summary>
    /// <summary>A straw hive hanging on a rope (its origin is the top of the rope).</summary>
    public static Mesh SkepHive => Get("skephive", b =>
    {
        b.C(0x8A5A34); b.Cyl(V(0, -0.34f, 0), 0.02f, 0.02f, 0.36f, 5, false);
        float[] r = { 0.12f, 0.24f, 0.31f, 0.33f, 0.3f, 0.22f };
        for (int i = 0; i < r.Length - 1; i++)
        {
            b.C(i % 2 == 0 ? 0xF2B93Cu : 0xE0A12Bu);
            b.Cyl(V(0, -0.34f - (i + 1) * 0.12f, 0), r[i + 1], r[i], 0.12f, 14, i == 0, i == r.Length - 2);
        }
        b.C(0x4A3426); b.Sphere(V(0, -0.74f, -0.3f), V(0.07f, 0.06f, 0.04f), 8, 5);
    });

    /// <summary>A wooden frame with three bars: one column per hive, finished honeycombs hang on it.</summary>
    public static Mesh CombRack => Get("combrack", b =>
    {
        b.C(0xA8683A);
        for (int s = -1; s <= 1; s += 2) b.RBox(V(s * 0.72f, 0.66f, 0), V(0.09f, 1.32f, 0.09f), 0.02f, 1);
        for (int k = 0; k < 3; k++) b.RBox(V(0, 0.52f + k * 0.36f, 0), V(1.56f, 0.06f, 0.08f), 0.02f, 1);
        b.C(0x8A5A34); b.RBox(V(0, 0.05f, 0), V(1.5f, 0.07f, 0.3f), 0.02f, 1);
    });

    /// <summary>
    /// The tree of the bee garden at its four stages. Every hive bought is an upgrade of the tree: it gets a new
    /// branch for the hive, a thicker trunk and a wider crown; from the second hive it blossoms, with the third it
    /// is in full golden bloom.
    /// </summary>
    public static Mesh BeeOak(int lvl)
    {
        lvl = Mathf.Clamp(lvl, 0, 3);
        return Get("beeoak" + lvl, b =>
        {
            float tr = 0.84f + lvl * 0.08f, cr = 0.78f + lvl * 0.11f;       // trunk and crown size
            b.C(0x8A5A34); b.Cyl(V(0, 0, 0), 0.5f * tr, 0.32f * tr, 1.9f, 12, false);
            b.C(0x7A4A24);
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 0.3f; b.Sphere(V(Mathf.Cos(a) * 0.42f * tr, 0.1f, Mathf.Sin(a) * 0.42f * tr), V(0.26f, 0.22f, 0.2f) * tr, 8, 5); }     // roots
            b.Sphere(V(0.12f, 0.95f, -0.3f * tr), V(0.13f, 0.17f, 0.08f), 8, 5);                                                                                                    // a knot
            b.C(0x8A5A34);
            if (lvl >= 1) b.Capsule(V(0.05f, 1.5f, -0.2f), V(0.2f, 2.15f, -1.15f), 0.16f, 0.1f, 8, 2);         // the branch towards the front (first hive)
            if (lvl >= 2) b.Capsule(V(-0.15f, 1.6f, -0.1f), V(-1.2f, 2.35f, -0.35f), 0.17f, 0.1f, 8, 2);       // left (second hive)
            if (lvl >= 3) b.Capsule(V(0.15f, 1.6f, -0.1f), V(1.25f, 2.4f, -0.3f), 0.17f, 0.1f, 8, 2);          // right (third hive)
            if (lvl >= 3) { b.C(0xFFC928); b.Torus(V(0, 0.75f, 0), 0.45f * tr, 0.035f, 12, 4); }               // a golden band, like the barn's ornaments
            int f = b.Count;
            uint[] leaf = { 0x3F9A3C, 0x4FB14A, 0x5CC64E };
            Vector3[] at = { V(0, 3.35f, 0.25f), V(-1.0f, 3.0f, 0.3f), V(1.05f, 3.05f, 0.35f), V(0.1f, 3.0f, -0.55f), V(-0.55f, 3.75f, 0.3f), V(0.6f, 3.8f, 0.2f), V(0, 4.15f, 0.3f), V(-1.45f, 2.75f, -0.1f), V(1.5f, 2.8f, -0.05f) };
            float[] rad = { 1.05f, 0.85f, 0.85f, 0.8f, 0.8f, 0.8f, 0.65f, 0.55f, 0.55f };
            Vector3 mid = V(0, 3.3f, 0.2f);
            int clumps = lvl == 0 ? 6 : lvl == 1 ? 7 : at.Length;
            for (int i = 0; i < clumps; i++) { b.C(leaf[i % 3]); Vector3 p = mid + (at[i] - mid) * cr; b.Sphere(p, V(rad[i], rad[i] * 0.82f, rad[i]) * cr, 12, 8); }
            if (lvl >= 2)
            {
                // blossoms: white with the second hive, golden as well with the third
                for (int i = 0; i < (lvl >= 3 ? 26 : 14); i++)
                {
                    float a = i * 2.39996f, y = 0.25f + (i * 0.618f % 1f) * 0.7f, rr = Mathf.Sqrt(1 - (y * 2 - 1.2f) * (y * 2 - 1.2f) * 0.4f);
                    Vector3 p = mid + V(Mathf.Cos(a) * rr * 1.75f, (y - 0.45f) * 2.0f, Mathf.Sin(a) * rr * 1.2f - 0.1f) * cr;
                    b.C(lvl >= 3 && i % 2 == 0 ? 0xFFD84Au : 0xFFFFFFu); b.Sphere(p, 0.085f, 6, 4);
                }
            }
            b.Sway(f, 2.2f, 4.8f, 0.35f);
        });
    }

    public static Mesh Barrel => Get("barrel", b =>
    {
        b.C(0xA8683A); b.Cyl(V(0, 0, 0), 0.24f, 0.29f, 0.3f, 12, false, true); b.Cyl(V(0, 0.3f, 0), 0.29f, 0.24f, 0.3f, 12, true);
        b.C(0x6E7480); b.Torus(V(0, 0.1f, 0), 0.265f, 0.02f, 12, 4); b.Torus(V(0, 0.5f, 0), 0.265f, 0.02f, 12, 4);
        b.C(0x8A5A34); b.Cyl(V(0, 0.6f, 0), 0.2f, 0.2f, 0.012f, 12, true);
    });

    public static Mesh HoneyPot => Get("honeypot", b =>
    {
        b.C(0xD9A05B); b.Sphere(V(0, 0.16f, 0), V(0.17f, 0.17f, 0.17f), 12, 8);
        b.C(0xC98A4A); b.Cyl(V(0, 0.27f, 0), 0.11f, 0.12f, 0.06f, 12, false);
        b.C(0xF2B21C); b.Cyl(V(0, 0.31f, 0), 0.105f, 0.105f, 0.02f, 12, true);
        b.Sphere(V(0.1f, 0.24f, -0.1f), V(0.04f, 0.07f, 0.03f), 6, 5);          // a drip of honey
    });

    /// <summary>A low garden fence around a w by d patch, open in the middle of the east side (it is only for looks: nothing collides with it).</summary>
    public static Mesh GardenFence(float w, float d)
    {
        return Get("gardenfence" + w + "_" + d, b =>
        {
            float hw = w * 0.5f, hd = d * 0.5f;
            System.Action<Vector3, Vector3> side = (from, to) =>
            {
                float len = Vector3.Distance(from, to); int posts = Mathf.Max(2, Mathf.RoundToInt(len / 0.9f) + 1);
                Vector3 dir = (to - from) / len; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                b.C(0xA8552E);
                for (int i = 0; i < posts; i++) { Vector3 p = Vector3.Lerp(from, to, i / (float)(posts - 1)); b.RBox(p + V(0, 0.22f, 0), V(0.1f, 0.44f, 0.1f), 0.02f, 1); b.C(0xC46A3C); b.Sphere(p + V(0, 0.46f, 0), 0.06f, 6, 4); b.C(0xA8552E); }
                b.Push((from + to) * 0.5f, V(0, yaw, 0));
                b.C(0xB96036); b.RBox(V(0, 0.32f, 0), V(0.05f, 0.06f, len), 0.015f, 1); b.RBox(V(0, 0.16f, 0), V(0.05f, 0.06f, len), 0.015f, 1);
                b.Pop();
            };
            side(V(-hw, 0, -hd), V(-hw, 0, hd));            // west
            side(V(-hw, 0, hd), V(hw, 0, hd));              // north
            side(V(-hw, 0, -hd), V(hw, 0, -hd));            // south
            side(V(hw, 0, hd), V(hw, 0, hd * 0.42f));       // east, in two parts with the gate between them
            side(V(hw, 0, -hd * 0.42f), V(hw, 0, -hd));
        });
    }

    public static Mesh HoneyStand => Get("honeystand", b =>
    {
        b.C(0xB7774A); b.RBox(V(0, 0.3f, 0), V(1.5f, 0.6f, 0.8f), 0.04f, 1);
        b.C(0x8A5A34); b.RBox(V(0, 0.62f, 0), V(1.62f, 0.06f, 0.92f), 0.03f, 1);
        b.C(0xFFC928); for (int i = -2; i <= 2; i++) b.Cyl(V(i * 0.3f, 0.3f, -0.41f), 0.09f, 0.09f, 0.02f, 6, true);     // honeycomb front
        b.C(0x9A6235);
        for (int sx = -1; sx <= 1; sx += 2) { b.Cyl(V(sx * 0.74f, 0.6f, 0.38f), 0.04f, 0.04f, 1.35f, 6, true); b.Cyl(V(sx * 0.74f, 0.6f, -0.38f), 0.04f, 0.04f, 1.1f, 6, true); }
        b.C(0x8A5A34); b.RBox(V(0, 1.0f, 0.34f), V(1.5f, 0.05f, 0.3f), 0.02f, 1);
        b.Push(V(0, 1.86f, 0), V(-14, 0, 0));
        for (int i = 0; i < 6; i++) { b.C(i % 2 == 0 ? 0xFFC928u : 0xFFFFFFu); b.RBox(V(-0.7f + i * 0.28f, 0, 0), V(0.285f, 0.06f, 1.05f), 0.02f, 1); }
        b.Pop();
        b.Push(V(0, 2.3f, 0.3f), V(90, 0, 0));
        b.C(0xF2A81F); b.Cyl(V(0, 0, 0), 0.34f, 0.34f, 0.07f, 6, true, true, false);
        b.C(0xFFD24A); b.Cyl(V(0, -0.02f, 0), 0.24f, 0.24f, 0.11f, 6, true, true, false);
        b.Pop();
        b.Shade(0, 0, 0.4f, 0.86f);
    });

    public static Mesh Hive(int seed)
    {
        return Get("hive" + seed, b =>
        {
            b.C(0x8A5A34); for (int sx = -1; sx <= 1; sx += 2) b.RBox(V(sx * 0.2f, 0.07f, 0), V(0.08f, 0.14f, 0.5f), 0.02f, 1);
            uint[] cols = { 0xFFF6E0, 0xFFD24A, 0xFFF6E0 };
            for (int k = 0; k < 3; k++) { b.C(cols[(k + seed) % 3]); b.RBox(V(0, 0.27f + k * 0.25f, 0), V(0.56f, 0.24f, 0.56f), 0.03f, 1); }
            b.C(0x4B2C16); b.Box(V(0, 0.2f, -0.285f), V(0.22f, 0.04f, 0.02f));
            b.C(0x2FB5A8); b.RBox(V(0, 0.93f, 0), V(0.7f, 0.08f, 0.7f), 0.03f, 1);
            b.Shade(0, 0, 0.4f, 0.85f);
        });
    }
    public static Mesh Bee => Get("bee", b =>
    {
        b.C(0xFFD24A); b.Sphere(V(0, 0, 0), V(0.035f, 0.035f, 0.05f), 6, 5);
        b.C(0x2B2B38); b.Sphere(V(0, 0, -0.02f), V(0.036f, 0.036f, 0.015f), 6, 4);
        b.C(0xFFFFFF); for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.035f, 0.03f, 0), V(0.03f, 0.006f, 0.02f), 5, 3);
    });
    public static Mesh SignPost => Get("signpost", b => { b.C(0xB7774A); b.Cyl(V(0, 0, 0), 0.04f, 0.035f, 1f, 6, true); });

    /// <summary>The woolly part of a sheep (drawn with the animal material, like the other animals' bodies).</summary>
    public static Mesh SheepBody => Get("sheep", b =>
    {
        b.C(0xFBF7EE); b.Blob(V(0, 0.43f, -0.03f), V(0.25f, 0.21f, 0.33f), 0.11f, 3.2f, 1.3f, 2);
        b.Blob(V(0, 0.66f, 0.3f), V(0.11f, 0.08f, 0.11f), 0.1f, 4f, 2.7f, 1);           // the tuft on its head
        b.Sphere(V(0, 0.46f, -0.37f), V(0.06f, 0.06f, 0.06f), 7, 5);                     // tail
    });
    public static Mesh SheepBits => Get("sheepbits", b =>
    {
        b.C(0x4A4250); b.RBox(V(0, 0.52f, 0.36f), V(0.2f, 0.22f, 0.24f), 0.085f, 2);     // face
        for (int s = -1; s <= 1; s += 2)
        {
            b.Push(V(s * 0.13f, 0.6f, 0.3f), V(0, 0, s * -68)); b.Sphere(V(0, 0.05f, 0), V(0.035f, 0.08f, 0.045f), 6, 4); b.Pop();      // ears
            for (int sz = -1; sz <= 1; sz += 2) b.RBox(V(s * 0.12f, 0.12f, sz * 0.19f - 0.03f), V(0.075f, 0.26f, 0.075f), 0.03f, 1);     // legs
        }
        b.C(0xFFFFFF); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.065f, 0.56f, 0.475f), 0.028f, 6, 4);
        b.C(0x1E1A24); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.067f, 0.56f, 0.493f), 0.015f, 6, 4);
        b.C(0xF6B8B2); b.Sphere(V(0, 0.47f, 0.485f), V(0.035f, 0.022f, 0.015f), 6, 4);
    });

    /// <summary>A round bale of hay lying on its side.</summary>
    public static Mesh HayBale => Get("haybale", b =>
    {
        b.Push(V(0.3f, 0.4f, 0), V(0, 0, 90));
        b.C(0xF0CE6E); b.Cyl(V(0, 0, 0), 0.4f, 0.4f, 0.6f, 14, true, true);
        b.C(0xD9B24A); b.Torus(V(0, 0.15f, 0), 0.4f, 0.016f, 14, 4); b.Torus(V(0, 0.45f, 0), 0.4f, 0.016f, 14, 4);
        b.C(0xE3BE58); b.Torus(V(0, 0.602f, 0), 0.24f, 0.02f, 12, 4); b.Torus(V(0, 0.602f, 0), 0.09f, 0.02f, 8, 4);
        b.Torus(V(0, -0.002f, 0), 0.24f, 0.02f, 12, 4); b.Torus(V(0, -0.002f, 0), 0.09f, 0.02f, 8, 4);
        b.Pop();
        b.Shade(0, 0, 0.8f, 0.86f);
    });

    public static Mesh GooseBody => Get("goose", b =>
    {
        b.C(0xFFFFFF); b.Sphere(V(0, 0.2f, 0), V(0.2f, 0.17f, 0.3f), 12, 8);
        b.Sphere(V(0, 0.3f, -0.28f), V(0.08f, 0.09f, 0.1f), 8, 6);
        b.Capsule(V(0, 0.26f, 0.2f), V(0, 0.62f, 0.26f), 0.075f, 0.06f, 8, 3);
        b.Sphere(V(0, 0.66f, 0.28f), 0.095f, 12, 8);
    });
    public static Mesh GooseBits => Get("goosebits", b =>
    {
        b.C(0xFF8A1F); b.RBox(V(0, 0.64f, 0.4f), V(0.07f, 0.045f, 0.14f), 0.018f, 1);
        b.C(0x1E1A24); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.06f, 0.69f, 0.33f), 0.017f, 6, 4);
        b.C(0xC3CBD8); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.18f, 0.22f, -0.04f), V(0.045f, 0.1f, 0.2f), 8, 5);
    });
}
