using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== vehicles (bought with emeralds)
    public const int VehicleCount = 4;
    public static Mesh Vehicle(int i) { return i == 0 ? Scooter : i == 1 ? Bike : i == 2 ? Atv : Car; }

    static void Wheel(MeshB b, Vector3 p, float R, float r, uint hub)
    {
        b.Push(p, V(0, 0, 90));
        b.C(0x2B2B38); b.Torus(V(0, 0, 0), R, r, 14, 6);
        b.C(hub); b.Cyl(V(0, -r * 0.7f, 0), R * 0.75f, R * 0.75f, r * 1.4f, 10, true, true);
        b.Pop();
    }

    public static Mesh Atv => Get("atv", b =>
    {
        b.C(0x4AA8F5); b.RBox(V(0, 0.42f, 0), V(0.46f, 0.24f, 1.0f), 0.08f, 2);
        b.RBox(V(0, 0.5f, 0.42f), V(0.62f, 0.12f, 0.36f), 0.05f, 1);
        b.RBox(V(0, 0.5f, -0.42f), V(0.62f, 0.12f, 0.36f), 0.05f, 1);
        b.C(0x2B2B38); b.RBox(V(0, 0.58f, -0.12f), V(0.3f, 0.08f, 0.44f), 0.035f, 1);
        b.C(0xC9D1DC); b.Capsule(V(0, 0.52f, 0.3f), V(0, 0.82f, 0.22f), 0.024f, 0.024f, 6, 2);
        b.C(0x2B2B38); b.Capsule(V(-0.24f, 0.83f, 0.22f), V(0.24f, 0.83f, 0.22f), 0.026f, 0.026f, 6, 2);
        b.C(0xFFE27A); b.Sphere(V(0, 0.52f, 0.6f), 0.06f, 8, 6);
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Wheel(b, V(sx * 0.4f, 0.22f, sz * 0.42f), 0.15f, 0.085f, 0xFFC928);
    });

    public static Mesh Car => Get("car", b =>
    {
        b.C(0xFF5A4A); b.RBox(V(0, 0.36f, 0), V(0.92f, 0.3f, 1.7f), 0.1f, 2);
        b.RBox(V(0, 0.52f, 0.52f), V(0.82f, 0.14f, 0.6f), 0.06f, 2);
        b.RBox(V(0, 0.5f, -0.62f), V(0.82f, 0.12f, 0.42f), 0.05f, 2);
        b.C(0x2B2B38); b.RBox(V(0, 0.5f, -0.1f), V(0.74f, 0.06f, 0.62f), 0.02f, 1);
        b.C(0xFFF6E0); b.RBox(V(0, 0.6f, -0.32f), V(0.7f, 0.3f, 0.1f), 0.04f, 1);
        b.C(0xBFE8FF); b.Push(V(0, 0.72f, 0.22f), V(-24, 0, 0)); b.RBox(V(0, 0, 0), V(0.8f, 0.3f, 0.03f), 0.012f, 1); b.Pop();
        b.C(0xC9D1DC); b.RBox(V(0, 0.3f, 0.86f), V(0.9f, 0.08f, 0.06f), 0.02f, 1); b.RBox(V(0, 0.3f, -0.86f), V(0.9f, 0.08f, 0.06f), 0.02f, 1);
        b.C(0xFFE27A); for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.3f, 0.44f, 0.84f), 0.07f, 8, 6);
        b.C(0xE8383C); for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.32f, 0.44f, -0.85f), 0.05f, 6, 5);
        b.C(0x3A3F4B); b.Push(V(-0.18f, 0.66f, 0.06f), V(-60, 0, 0)); b.Torus(V(0, 0, 0), 0.11f, 0.02f, 10, 4); b.Pop();
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Wheel(b, V(sx * 0.46f, 0.2f, sz * 0.54f), 0.17f, 0.07f, 0xF8F4EC);
    });

    public static Mesh DuckHouse => Get("duckhouse", b =>
    {
        b.C(0x8A5A34); for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) b.Cyl(V(sx * 0.45f, -0.5f, sz * 0.35f), 0.05f, 0.05f, 0.75f, 6, false);
        b.C(0xB7774A); b.RBox(V(0, 0.28f, 0), V(1.2f, 0.09f, 1.0f), 0.03f, 1);
        b.C(0x4AA8F5); b.RBox(V(0, 0.62f, 0.05f), V(1.0f, 0.62f, 0.8f), 0.04f, 1);
        b.Prism(new[] { new Vector2(-0.5f, 0.92f), new Vector2(0, 1.3f), new Vector2(0.5f, 0.92f) }, 0.8f);
        b.C(0xFFF6E0);
        for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.3f, 1.14f, 0.05f), V(0, 0, sx * -37f)); b.RBox(V(0, 0, 0), V(0.78f, 0.09f, 1.0f), 0.03f, 1); b.Pop(); }
        b.C(0x4B2420); b.Push(V(0, 0.6f, -0.36f), V(-90, 0, 0)); b.Cyl(V(0, 0, 0), 0.2f, 0.2f, 0.02f, 12, true); b.Pop();
    });

    /// <summary>Three-sided paddock, open towards the camera.</summary>
    public static Mesh Paddock(float w, float d)
    {
        return Get("paddock" + w + "_" + d, b =>
        {
            float hx = w * 0.5f, hz = d * 0.5f;
            Fence(b, V(-hx, 0, hz), V(hx, 0, hz), 0xF8F4EC, 0.6f);
            Fence(b, V(-hx, 0, -hz), V(-hx, 0, hz), 0xF8F4EC, 0.6f);
            Fence(b, V(hx, 0, -hz), V(hx, 0, hz), 0xF8F4EC, 0.6f);
            b.C(0xF0CE6E); b.Blob(V(hx - 0.6f, 0.1f, hz - 0.5f), V(0.45f, 0.2f, 0.36f), 0.1f, 2.4f, 1.4f, 2, false, -0.09f);
        });
    }

    /// <summary>Small bobbing marker above an animal that is ready (milk drop).</summary>
    public static Mesh Bubble => Get("bubble", b =>
    {
        b.C(0xFFFFFF); b.Sphere(V(0, 0, 0), 0.2f, 12, 8);
        b.Cyl(V(0, -0.34f, 0), 0f, 0.09f, 0.18f, 6, false);
        b.C(0x4AA8F5); b.Sphere(V(0, -0.03f, -0.16f), V(0.085f, 0.085f, 0.05f), 8, 6); b.Push(V(0, 0.02f, -0.17f), V(0, 0, 0)); b.Cyl(V(0, 0, 0), 0.07f, 0f, 0.13f, 8, false); b.Pop();
    });

    public static Mesh Lighthouse => Get("lighthouse", b =>
    {
        b.C(0xF2D58A); b.Blob(V(0, -0.2f, 0), V(7f, 1.2f, 5f), 0.06f, 1.2f, 3, 2, false, -0.9f);
        b.C(0x63D64D); b.Blob(V(0.5f, 0.5f, 0), V(5.2f, 0.7f, 3.6f), 0.06f, 1.3f, 5, 2, false, -0.3f);
        float y = 0.9f, r = 1.0f;
        for (int i = 0; i < 5; i++)
        {
            b.C(i % 2 == 0 ? 0xFFFFFFu : 0xF0453Au);
            b.Cyl(V(-1.6f, y, 0), r, r - 0.09f, 1.1f, 14, false);
            y += 1.1f; r -= 0.09f;
        }
        b.C(0x3A3F4B); b.Cyl(V(-1.6f, y, 0), r + 0.25f, r + 0.25f, 0.12f, 14, true, true);
        b.C(0xFFE27A); b.Cyl(V(-1.6f, y + 0.12f, 0), r - 0.1f, r - 0.1f, 0.7f, 10, true);
        b.C(0xF0453A); b.Cyl(V(-1.6f, y + 0.82f, 0), r + 0.15f, 0f, 0.7f, 14, false);
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = V(1.5f + i * 1.3f, 0.9f, -0.4f + (i % 2) * 0.9f);
            b.C(0x9B6A47); b.Cyl(p, 0.14f, 0.1f, 0.9f, 7, false);
            b.C(0x33C48B); b.Blob(p + V(0, 1.6f, 0), V(0.9f, 0.95f, 0.9f), 0.08f, 1.6f, i * 7 + 1, 2);
        }
    });
}
