using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== buildings
    public static Mesh Stall => Get("stall", b =>
    {
        b.C(0xC98A50); b.RBox(V(0, 0.4f, 0.05f), V(2.2f, 0.8f, 0.95f), 0.06f);
        b.C(0xA96F3C); for (int i = -1; i <= 1; i += 2) b.RBox(V(i * 0.55f, 0.4f, -0.44f), V(0.9f, 0.56f, 0.04f), 0.02f, 1);
        b.C(0xE6AE70); b.RBox(V(0, 0.84f, 0.0f), V(2.4f, 0.09f, 1.2f), 0.035f);
        b.Shade(0, 0, 0.5f, 0.8f);
        uint[] goods = { 0xFF8A2A, 0xF2304A, 0xF2B21C };
        for (int i = -1; i <= 1; i++)
        {
            b.Push(V(i * 0.74f, 1.0f, -0.12f), V(-20, 0, 0));
            b.C(0xF8F4EC); b.RBox(V(0, 0, 0), V(0.64f, 0.16f, 0.74f), 0.035f);
            b.C(0xD9CDBB); b.RBox(V(0, 0.05f, 0), V(0.54f, 0.08f, 0.64f), 0.02f, 1);
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                {
                    b.C(goods[i + 1]);
                    if (i == -1) b.Sphere(V(x * 0.16f, 0.12f, z * 0.2f), V(0.07f, 0.065f, 0.105f), 8, 5);
                    else b.Sphere(V(x * 0.165f, 0.12f, z * 0.2f), 0.085f, 8, 6);
                }
            b.Pop();
        }
        b.C(0xD9B46A);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.Cyl(V(sx * 1.1f, 0.85f, sz * 0.5f), 0.045f, 0.045f, sz < 0 ? 1.1f : 1.4f, 7, true);
        b.Push(V(0, 2.12f, 0), V(-13, 0, 0));
        const int n = 7; float sw = 2.66f / n;
        for (int i = 0; i < n; i++)
        {
            float x = -1.33f + (i + 0.5f) * sw;
            b.C(i % 2 == 0 ? 0xF2C94Cu : 0xE0AE3Au);
            b.RBox(V(x, 0, 0), V(sw + 0.004f, 0.08f, 1.6f), 0.03f, 1);
            b.RBox(V(x, -0.12f, -0.8f), V(sw - 0.02f, 0.26f, 0.06f), 0.028f, 1);
        }
        // second thatch tier and a string of flags
        b.C(0xE9BB45); b.RBox(V(0, 0.16f, 0.12f), V(1.9f, 0.16f, 1.0f), 0.06f, 1);
        b.C(0xD9A532); b.RBox(V(0, 0.3f, 0.2f), V(1.1f, 0.14f, 0.6f), 0.06f, 1);
        uint[] flags = { 0xFF5A6E, 0x2FB5A8, 0xFFFFFF, 0x4AA8F5, 0xFF8A2A };
        for (int i = 0; i < 9; i++) { b.C(flags[i % 5]); b.Push(V(-1.2f + i * 0.3f, -0.3f, -0.84f), V(0, 0, 180)); b.Cyl(V(0, 0, 0), 0.09f, 0f, 0.2f, 3, false, false, false); b.Pop(); }
        b.Pop();
    });

    static void Fence(MeshB b, Vector3 from, Vector3 to, uint col = 0xF8F4EC, float h = 0.52f)
    {
        float len = Vector3.Distance(from, to);
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 0.6f) + 1);
        b.C(col);
        for (int i = 0; i < posts; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, i / (float)(posts - 1));
            b.RBox(p + V(0, h * 0.5f, 0), V(0.09f, h, 0.09f), 0.03f, 1);
        }
        for (int k = 0; k < 2; k++) b.Capsule(from + V(0, h * (0.42f + k * 0.38f), 0), to + V(0, h * (0.42f + k * 0.38f), 0), 0.03f, 0.03f, 6, 2);
    }

    /// <summary>
    /// The barn grows with the storage level, like the storage shed next to it: stone footing, new roof colours,
    /// lanterns, a cupola, bunting, and finally white walls with gold timber and a golden weather vane.
    /// </summary>
    public static Mesh Barn(int lvl)
    {
        lvl = Mathf.Clamp(lvl, 0, 8);
        return Get("barn" + lvl, b => BuildBarn(b, lvl));
    }

    static void BuildBarn(MeshB b, int lvl)
    {
        const float w = 3.2f, d = 2.8f, wall = 1.95f;
        uint walls = lvl >= 6 ? 0xFFFFFFu : lvl >= 3 ? 0xFFD9A8u : 0xFBE2B8u;
        uint roof = lvl >= 7 ? 0x8E44EEu : lvl >= 4 ? 0x3B6FD9u : lvl >= 2 ? 0xE8503Fu : 0x2FB5A8u;
        uint timber = lvl >= 6 ? 0xFFC928u : 0x9A6235u;
        uint door = lvl >= 6 ? 0xF7E3A0u : lvl >= 3 ? 0xD98A3Au : 0xE8A24Au;
        b.C(walls); b.RBox(V(0, wall * 0.5f, 0), V(w, wall, d), 0.04f, 1);
        b.Prism(new[] { new Vector2(-w * 0.5f, wall - 0.02f), new Vector2(-1.18f, 2.84f), new Vector2(0, 3.38f), new Vector2(1.18f, 2.84f), new Vector2(w * 0.5f, wall - 0.02f) }, d);
        b.Shade(0, 0, 1.2f, 0.82f);
        // roof slabs
        Vector2[] prof = { new Vector2(-1.84f, 1.82f), new Vector2(-1.26f, 2.9f), new Vector2(0, 3.5f), new Vector2(1.26f, 2.9f), new Vector2(1.84f, 1.82f) };
        b.C(roof);
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = prof[i], c = prof[i + 1], mid = (a + c) * 0.5f;
            float ang = Mathf.Atan2(c.y - a.y, c.x - a.x) * Mathf.Rad2Deg;
            b.Push(V(mid.x, mid.y, 0), V(0, 0, ang));
            b.RBox(V(0, 0, 0), V(Vector2.Distance(a, c) + 0.1f, 0.14f, d + 0.36f), 0.05f, 1);
            b.Pop();
        }
        // timber trims
        b.C(timber);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.RBox(V(sx * (w * 0.5f - 0.02f), wall * 0.5f, -d * 0.5f), V(0.16f, wall, 0.12f), 0.03f, 1);
            b.Push(V(sx * 0.9f, 2.4f, -d * 0.5f - 0.02f), V(0, 0, sx * -62)); b.RBox(V(0, 0, 0), V(0.1f, 1.25f, 0.07f), 0.03f, 1); b.Pop();
            b.Push(V(sx * 0.59f, 3.1f, -d * 0.5f - 0.02f), V(0, 0, sx * -24.5f)); b.RBox(V(0, 0, 0), V(1.32f, 0.1f, 0.07f), 0.03f, 1); b.Pop();
        }
        b.RBox(V(0, wall, -d * 0.5f - 0.01f), V(w, 0.12f, 0.08f), 0.03f, 1);
        // door opening
        b.C(0x4B2420); b.Box(V(0, 0.82f, -d * 0.5f - 0.005f), V(1.3f, 1.64f, 0.03f));
        b.C(timber);
        b.RBox(V(0, 1.68f, -d * 0.5f - 0.03f), V(1.5f, 0.11f, 0.08f), 0.03f, 1);
        for (int sx = -1; sx <= 1; sx += 2) b.RBox(V(sx * 0.7f, 0.84f, -d * 0.5f - 0.03f), V(0.11f, 1.68f, 0.08f), 0.03f, 1);
        // open door leaves
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.Push(V(sx * 0.76f, 0, -d * 0.5f - 0.04f), V(0, sx * 28, 0));
            b.C(door); b.RBox(V(sx * 0.36f, 0.8f, 0), V(0.7f, 1.56f, 0.07f), 0.03f, 1);
            b.C(timber);
            b.RBox(V(sx * 0.36f, 1.54f, -0.035f), V(0.7f, 0.09f, 0.05f), 0.02f, 1);
            b.RBox(V(sx * 0.36f, 0.06f, -0.035f), V(0.7f, 0.09f, 0.05f), 0.02f, 1);
            b.RBox(V(sx * 0.04f, 0.8f, -0.035f), V(0.09f, 1.56f, 0.05f), 0.02f, 1);
            b.RBox(V(sx * 0.68f, 0.8f, -0.035f), V(0.09f, 1.56f, 0.05f), 0.02f, 1);
            for (int k = -1; k <= 1; k += 2) { b.Push(V(sx * 0.36f, 0.8f, -0.035f), V(0, 0, k * 23)); b.RBox(V(0, 0, 0), V(0.08f, 1.6f, 0.045f), 0.02f, 1); b.Pop(); }
            b.Pop();
        }
        // round window
        b.Push(V(0, 2.5f, -d * 0.5f - 0.02f), V(-90, 0, 0));
        b.C(timber); b.Cyl(V(0, 0, 0), 0.36f, 0.36f, 0.06f, 8, true, false);
        b.C(0x6E8FA8); b.Cyl(V(0, 0.03f, 0), 0.25f, 0.25f, 0.04f, 8, true, false);
        b.Pop();
        if (lvl >= 1)        // stone footing
        {
            b.C(0xB9BDC8); b.RBox(V(0, 0.13f, 0.02f), V(w + 0.16f, 0.26f, d + 0.12f), 0.05f, 1);
            b.C(0x9AA0AE); for (int sx = -1; sx <= 1; sx += 2) for (int i = 0; i < 2; i++) b.RBox(V(sx * (0.95f + i * 0.38f), 0.13f, -d * 0.5f - 0.08f), V(0.3f, 0.16f, 0.04f), 0.02f, 1);
        }
        if (lvl >= 2)        // white ridge cap and eave boards
        {
            b.C(0xF8F4EC); b.RBox(V(0, 3.6f, 0), V(0.34f, 0.1f, d + 0.44f), 0.04f, 1);
            for (int sx = -1; sx <= 1; sx += 2) b.RBox(V(sx * 1.86f, 1.8f, 0), V(0.1f, 0.12f, d + 0.44f), 0.03f, 1);
        }
        if (lvl >= 3)        // lanterns beside the door
            for (int sx = -1; sx <= 1; sx += 2)
            {
                b.C(0x3A3F4B); b.RBox(V(sx * 1.25f, 1.52f, -d * 0.5f - 0.12f), V(0.12f, 0.04f, 0.2f), 0.01f, 1);
                b.C(0xFFE27A); b.Sphere(V(sx * 1.25f, 1.4f, -d * 0.5f - 0.18f), 0.09f, 8, 6);
            }
        if (lvl >= 4)        // cupola on the ridge
        {
            b.C(walls); b.RBox(V(0, 3.86f, 0.3f), V(0.7f, 0.5f, 0.7f), 0.04f, 1);
            b.C(0x6E8FA8); b.Box(V(0, 3.88f, -0.06f), V(0.36f, 0.26f, 0.02f));
            b.C(roof); b.Push(V(0, 4.1f, 0.3f), V(0, 45, 0)); b.Cyl(V(0, 0, 0), 0.66f, 0f, 0.5f, 4, false, true, false); b.Pop();
        }
        if (lvl >= 5)        // bunting across the front
        {
            uint[] flags = { 0xFF5A6E, 0xFFFFFF, 0x4AA8F5, 0xFFC928 };
            for (int i = 0; i < 11; i++) { b.C(flags[i % 4]); b.Push(V(-1.4f + i * 0.28f, 1.86f, -d * 0.5f - 0.1f), V(0, 0, 180)); b.Cyl(V(0, 0, 0), 0.09f, 0f, 0.2f, 3, false, false, false); b.Pop(); }
        }
        if (lvl >= 7)        // golden weather vane (on the cupola)
        {
            b.C(0xFFC928); b.Cyl(V(0, 4.55f, 0.3f), 0.025f, 0.025f, 0.45f, 5, true);
            b.Sphere(V(0, 5.02f, 0.3f), 0.1f, 8, 6);
            b.RBox(V(0.16f, 4.82f, 0.3f), V(0.3f, 0.12f, 0.03f), 0.01f, 1);
        }
        if (lvl >= 8)        // golden finials on both roof ends
            for (int sz = -1; sz <= 1; sz += 2) { b.C(0xFFC928); b.Sphere(V(0, 3.75f, sz * (d * 0.5f + 0.15f)), 0.13f, 8, 6); }
        Fence(b, V(-w * 0.5f - 0.1f, 0, -d * 0.5f), V(-w * 0.5f - 0.1f, 0, 0.6f));
        Fence(b, V(w * 0.5f + 0.1f, 0, -d * 0.5f), V(w * 0.5f + 0.1f, 0, 0.6f));
        Fence(b, V(-w * 0.5f - 0.1f, 0, -d * 0.5f), V(-0.95f, 0, -d * 0.5f - 0.85f));
        Fence(b, V(w * 0.5f + 0.1f, 0, -d * 0.5f), V(0.95f, 0, -d * 0.5f - 0.85f));
    }

    /// <summary>Windmill sails for the barn gable (spun by Barn).</summary>
    public static Mesh Blades => Get("blades", b =>
    {
        b.C(0x9A6235); b.Push(V(0, 0, 0), V(90, 0, 0)); b.Cyl(V(0, -0.1f, 0), 0.14f, 0.14f, 0.2f, 10, true, true); b.Pop();
        for (int i = 0; i < 4; i++)
        {
            b.Push(V(0, 0, 0), V(0, 0, i * 90));
            b.C(0x9A6235); b.RBox(V(0, 0.8f, 0), V(0.07f, 1.6f, 0.06f), 0.02f, 1);
            b.C(0xFFF6E0); b.RBox(V(0.2f, 0.95f, 0), V(0.34f, 1.15f, 0.03f), 0.012f, 1);
            b.C(0xD9B46A); for (int k = 0; k < 4; k++) b.Box(V(0.2f, 0.5f + k * 0.3f, -0.02f), V(0.36f, 0.035f, 0.02f));
            b.Pop();
        }
    });

    public const float BridgeRise = 0.34f;
    public static float BridgeY(float t) { return Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * BridgeRise; }

    /// <summary>Arched plank bridge running along +Z from z = 0 to z = len.</summary>
    public static Mesh Bridge(float len, float wid)
    {
        return Get("bridge" + len + "_" + wid, b =>
        {
            int n = Mathf.RoundToInt(len / 0.4f);
            float step = len / n;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n, z = t * len;
                float slope = Mathf.Cos(t * Mathf.PI) * Mathf.PI * BridgeRise / len;
                b.Push(V(0, BridgeY(t) - 0.03f, z), V(-Mathf.Atan(slope) * Mathf.Rad2Deg, 0, 0));
                b.C(i % 2 == 0 ? 0xF4AB55u : 0xEA9B45u);
                b.RBox(V(0, 0, 0), V(wid - 0.12f, 0.1f, step - 0.035f), 0.03f, 1);
                b.Pop();
            }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x = sx * (wid * 0.5f - 0.1f);
                Vector3 prev = Vector3.zero;
                for (int k = 0; k < 4; k++)
                {
                    float t = 0.04f + k * 0.92f / 3f, z = t * len, y = BridgeY(t);
                    b.C(0xC97A36); b.Cyl(V(x, y - 0.5f, z), 0.075f, 0.075f, 1.0f, 7, false);
                    b.C(0xE3944A); b.Sphere(V(x, y + 0.52f, z), 0.1f, 8, 6);
                    Vector3 top = V(x, y + 0.38f, z);
                    if (k > 0)
                    {
                        b.C(0xFAEBC8);
                        Vector3 mid = (prev + top) * 0.5f + V(0, -0.08f, 0);
                        b.Capsule(prev, mid, 0.03f, 0.03f, 6, 2); b.Capsule(mid, top, 0.03f, 0.03f, 6, 2);
                    }
                    prev = top;
                }
                b.C(0xB96C2E);
                for (int k = 1; k <= 2; k++) { float t = k / 3f; b.Cyl(V(x * 0.8f, -1.0f, t * len), 0.09f, 0.09f, 1.0f + BridgeY(t) - 0.1f, 7, false); }
            }
        });
    }

    public static Mesh Coop => Get("coop", b =>
    {
        b.C(0x8A5A34);
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) b.Cyl(V(sx * 0.6f, 0, sz * 0.45f), 0.05f, 0.05f, 0.36f, 6, false);
        b.C(0xB7774A); b.RBox(V(0, 0.38f, 0), V(1.56f, 0.1f, 1.26f), 0.03f, 1);
        b.C(0xC65F50); b.RBox(V(0, 0.85f, 0), V(1.44f, 0.86f, 1.14f), 0.04f, 1);
        b.Prism(new[] { new Vector2(-0.72f, 1.26f), new Vector2(0, 1.78f), new Vector2(0.72f, 1.26f) }, 1.14f);
        b.C(0x8C90A6);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.Push(V(sx * 0.42f, 1.6f, 0), V(0, 0, sx * -35.8f));
            b.RBox(V(0, 0, 0), V(1.08f, 0.1f, 1.4f), 0.04f, 1);
            b.Pop();
        }
        b.C(0x4B2420); b.Box(V(0, 0.82f, -0.575f), V(0.5f, 0.56f, 0.02f));
        b.Push(V(0, 1.1f, -0.575f), V(-90, 0, 0)); b.Cyl(V(0, 0, 0), 0.25f, 0.25f, 0.02f, 14, true); b.Pop();
        b.C(0xF8F4EC); b.RBox(V(0, 0.52f, -0.6f), V(0.66f, 0.07f, 0.1f), 0.02f, 1);
        // ramp
        b.Push(V(0, 0.24f, -0.98f), V(-30, 0, 0));
        b.C(0xB7774A); b.RBox(V(0, 0, 0), V(0.42f, 0.05f, 0.9f), 0.02f, 1);
        b.C(0x8A5A34); for (int k = -1; k <= 1; k++) b.Box(V(0, 0.035f, k * 0.25f), V(0.42f, 0.03f, 0.05f));
        b.Pop();
    });

    public static Mesh Nest => Get("nest", b =>
    {
        b.C(0xB7774A); b.RBox(V(0, 0.07f, 0), V(1.0f, 0.14f, 0.7f), 0.04f, 1);
        b.C(0xF0CE6E); b.Blob(V(0, 0.14f, 0), V(0.44f, 0.09f, 0.29f), 0.08f, 3f, 2.2f, 2, false, -0.04f);
    });

    public static Mesh MilkStand => Get("milkstand", b =>
    {
        b.C(0xB7774A); b.RBox(V(0, 0.06f, 0), V(1.1f, 0.12f, 0.7f), 0.04f, 1);
        b.C(0x8A5A34); b.RBox(V(0, 0.01f, 0), V(1.0f, 0.06f, 0.6f), 0.02f, 1);
    });

    public static Mesh Sign(string text)
    {
        return Get("sign" + text, b =>
        {
            b.C(0x8A5A34);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push(V(s * 0.24f, 0, s * 0.0f), V(0, 0, 0));
                b.Capsule(V(0, 0, -0.12f), V(0, 0.82f, 0), 0.03f, 0.03f, 6, 2);
                b.Capsule(V(0, 0, 0.14f), V(0, 0.82f, 0), 0.03f, 0.03f, 6, 2);
                b.Pop();
            }
            b.Push(V(0, 0.44f, -0.065f), V(-9, 0, 0));
            b.C(0xA96F3C); b.RBox(V(0, 0, 0), V(0.6f, 0.7f, 0.05f), 0.02f, 1);
            b.C(0x3A3F4B); b.Box(V(0, 0, -0.028f), V(0.5f, 0.6f, 0.01f));
            b.Pop();
        });
    }

    public static Mesh PenFence(float w, float d)
    {
        return Get("pen" + w + "_" + d, b =>
        {
            float hx = w * 0.5f, hz = d * 0.5f;
            Fence(b, V(-hx, 0, hz), V(hx, 0, hz), 0xF8F4EC, 0.6f);
            Fence(b, V(-hx, 0, -hz), V(-hx, 0, hz), 0xF8F4EC, 0.6f);
            Fence(b, V(hx, 0, -hz), V(hx, 0, hz), 0xF8F4EC, 0.6f);
            Fence(b, V(-hx, 0, -hz), V(-0.55f, 0, -hz), 0xF8F4EC, 0.6f);
            Fence(b, V(0.55f, 0, -hz), V(hx, 0, -hz), 0xF8F4EC, 0.6f);
            b.C(0xF0CE6E); b.Blob(V(hx - 0.55f, 0.1f, hz - 0.5f), V(0.42f, 0.2f, 0.36f), 0.1f, 2.4f, 1.4f, 2, false, -0.09f);
        });
    }

    public static Mesh Trough => Get("trough", b =>
    {
        b.C(0x8A5A34); b.RBox(V(0, 0.14f, 0), V(0.9f, 0.2f, 0.4f), 0.04f, 1);
        b.C(0x5CC8F5); b.Box(V(0, 0.235f, 0), V(0.78f, 0.02f, 0.28f));
        b.C(0x6E4526); for (int s = -1; s <= 1; s += 2) b.RBox(V(s * 0.36f, 0.06f, 0), V(0.1f, 0.12f, 0.44f), 0.02f, 1);
    });
}
