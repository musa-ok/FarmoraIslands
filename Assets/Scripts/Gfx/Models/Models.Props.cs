using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== animals
    public static Mesh ChickenBody => Get("chicken", b =>
    {
        b.C(0xFFF7E8); b.Sphere(V(0, 0.2f, 0), V(0.16f, 0.15f, 0.2f), 12, 8);
        b.Sphere(V(0, 0.3f, -0.19f), V(0.07f, 0.11f, 0.07f), 8, 6);
        b.C(0xF4E6CB); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.145f, 0.2f, -0.02f), V(0.045f, 0.1f, 0.135f), 8, 6);
        b.C(0xFFF7E8); b.Sphere(V(0, 0.37f, 0.14f), 0.105f, 12, 8);
    });

    public static Mesh ChickenBits => Get("chickenbits", b =>
    {
        b.C(0xF6A21E); b.Push(V(0, 0.36f, 0.23f), V(90, 0, 0)); b.Cyl(V(0, 0, 0), 0.04f, 0f, 0.09f, 6, false); b.Pop();
        for (int s = -1; s <= 1; s += 2)
        {
            b.Cyl(V(s * 0.06f, 0, 0), 0.014f, 0.014f, 0.1f, 5, false);
            b.Sphere(V(s * 0.06f, 0.01f, 0.03f), V(0.03f, 0.012f, 0.045f), 6, 4);
        }
        b.C(0xE8382E); b.Sphere(V(0, 0.485f, 0.13f), V(0.028f, 0.05f, 0.065f), 8, 5);
        b.Sphere(V(0, 0.3f, 0.215f), V(0.022f, 0.035f, 0.022f), 6, 4);
        b.C(0x1E1A24); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.07f, 0.395f, 0.2f), 0.018f, 6, 4);
    });

    public static Mesh CowBody => Get("cow", b =>
    {
        b.C(0xFBFAF4); b.RBox(V(0, 0.66f, 0), V(0.62f, 0.56f, 1.1f), 0.24f, 3);
        b.RBox(V(0, 0.82f, 0.68f), V(0.42f, 0.42f, 0.44f), 0.17f, 3);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.RBox(V(sx * 0.19f, 0.24f, sz * 0.36f), V(0.16f, 0.5f, 0.16f), 0.06f, 2);
    });

    public static Mesh CowBits => Get("cowbits", b =>
    {
        b.C(0x2F2A36);
        b.Sphere(V(0.22f, 0.76f, 0.1f), V(0.12f, 0.2f, 0.24f), 10, 6);
        b.Sphere(V(-0.2f, 0.8f, -0.25f), V(0.14f, 0.18f, 0.22f), 10, 6);
        b.Sphere(V(0.02f, 0.92f, -0.1f), V(0.2f, 0.05f, 0.2f), 10, 5);
        b.Sphere(V(-0.14f, 0.95f, 0.72f), V(0.1f, 0.1f, 0.12f), 8, 5);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2) b.RBox(V(sx * 0.19f, 0.05f, sz * 0.36f), V(0.17f, 0.1f, 0.17f), 0.04f, 1);
            b.Sphere(V(sx * 0.1f, 0.88f, 0.9f), 0.03f, 6, 4);
            b.Push(V(sx * 0.24f, 0.95f, 0.6f), V(0, 0, sx * -70)); b.Sphere(V(0, 0.06f, 0), V(0.05f, 0.1f, 0.03f), 6, 4); b.Pop();
        }
        b.C(0xF6B8B2); b.RBox(V(0, 0.73f, 0.9f), V(0.34f, 0.2f, 0.16f), 0.08f, 2);
        b.Sphere(V(0, 0.4f, -0.2f), V(0.14f, 0.1f, 0.16f), 8, 5);
        b.C(0xD98F8A); for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.07f, 0.74f, 0.98f), V(0.025f, 0.03f, 0.015f), 6, 4);
        b.C(0xEFE4CC); for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.14f, 1.02f, 0.66f), V(0, 0, sx * -28)); b.Cyl(V(0, 0, 0), 0.035f, 0.008f, 0.14f, 6, false); b.Pop(); }
        b.C(0xFBFAF4); b.Capsule(V(0, 0.8f, -0.56f), V(0, 0.42f, -0.66f), 0.025f, 0.02f, 6, 2);
        b.C(0x2F2A36); b.Sphere(V(0, 0.38f, -0.67f), V(0.045f, 0.07f, 0.045f), 6, 4);
    });

    // ================================================================== world UI props
    public static Mesh PadFrame => Get("pad", b =>
    {
        b.C(0xFFFFFF);
        // dashed ring
        for (int i = 0; i < 12; i++)
        {
            float a0 = (i * 30f + 3f) * Mathf.Deg2Rad, a1 = (i * 30f + 22f) * Mathf.Deg2Rad;
            b.Capsule(V(Mathf.Cos(a0) * 0.98f, 0, Mathf.Sin(a0) * 0.98f), V(Mathf.Cos(a1) * 0.98f, 0, Mathf.Sin(a1) * 0.98f), 0.055f, 0.055f, 4, 1);
        }
    });
    public static Mesh PadFill => Get("padfill", b => { b.C(0xFFFFFF); b.Disc(V(0, 0, 0), 0.9f, 36); });
    public static Mesh Circle => Get("circle", b => { b.C(0xFFFFFF); b.Ring(V(0, 0, 0), 0.6f, 0.71f, 40); });
    public static Mesh CircleFill => Get("circlefill", b => { b.C(0xFFFFFF); b.Disc(V(0, 0, 0), 0.6f, 40); });

    public static Mesh Arrow => Get("arrow", b =>
    {
        b.C(0xFFC928);
        b.RBox(V(0, 0.62f, 0), V(0.26f, 0.6f, 0.26f), 0.08f, 2);
        b.Prism(new[] { new Vector2(-0.42f, 0.4f), new Vector2(0.42f, 0.4f), new Vector2(0, -0.12f) }, 0.28f);
    });

    // ================================================================== icons / props
    public static Mesh SeedBag => Get("seedbag", b =>
    {
        b.C(0xF3E2BF); b.RBox(V(0, 0.2f, 0), V(0.36f, 0.4f, 0.22f), 0.1f, 3);
        b.Cyl(V(0, 0.38f, 0), 0.07f, 0.11f, 0.1f, 10, true);
        b.C(0xC9A66B); b.Torus(V(0, 0.385f, 0), 0.075f, 0.016f, 12, 5);
        b.C(0x3E9B4F);
        for (int s = -1; s <= 1; s += 2) { b.Push(V(0, 0.15f, -0.115f), V(0, 0, s * -40)); b.Sphere(V(0, 0.07f, 0), V(0.035f, 0.08f, 0.012f), 7, 4); b.Pop(); }
        b.Cyl(V(0, 0.1f, -0.113f), 0.008f, 0.008f, 0.06f, 4, false);
    });

    public static Mesh WateringCan => Get("can", b =>
    {
        b.C(0x4AA8F5); b.Cyl(V(0, -0.12f, 0), 0.13f, 0.15f, 0.26f, 12, true, true);
        b.C(0x2F7BD6); b.Capsule(V(0, 0.0f, 0.12f), V(0, 0.2f, 0.34f), 0.035f, 0.028f, 6, 2);
        b.Push(V(0, 0.22f, 0.36f), V(60, 0, 0)); b.Cyl(V(0, 0, 0), 0.03f, 0.07f, 0.05f, 8, true); b.Pop();
        b.Push(V(0, 0.08f, -0.15f), V(0, 0, 90)); b.Torus(V(0, 0, 0), 0.1f, 0.022f, 10, 5); b.Pop();
    });

    public static Mesh Scythe => Get("scythe", b =>
    {
        b.Push(V(0, 0, 0), V(0, 0, 18));
        b.C(0xB5703A); b.Capsule(V(0, -0.4f, 0), V(0, 0.42f, 0), 0.026f, 0.022f, 7, 2);
        b.Capsule(V(0, -0.05f, 0), V(0.12f, -0.02f, 0), 0.018f, 0.018f, 6, 2);
        b.Pop();
        b.C(0xD3DCE8);
        Vector3 pivot = V(-0.13f, 0.4f, 0);
        for (int i = 0; i < 8; i++)
        {
            float a0 = Mathf.Lerp(20, 150, i / 8f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(20, 150, (i + 1) / 8f) * Mathf.Deg2Rad;
            Vector3 p0 = pivot + V(-Mathf.Cos(a0) * 0.42f + 0.38f, Mathf.Sin(a0) * 0.2f - 0.02f, 0);
            Vector3 p1 = pivot + V(-Mathf.Cos(a1) * 0.42f + 0.38f, Mathf.Sin(a1) * 0.2f - 0.02f, 0);
            float w = Mathf.Lerp(0.05f, 0.012f, i / 7f);
            b.Push(Matrix4x4.Scale(V(1, 1, 0.25f)));
            b.Capsule(p0, p1, w, Mathf.Lerp(0.05f, 0.012f, (i + 1) / 8f), 6, 2);
            b.Pop();
        }
    });

    public static Mesh Bike => Get("bike", b =>
    {
        for (int s = -1; s <= 1; s += 2)
        {
            b.Push(V(0, 0.22f, s * 0.36f), V(0, 0, 90));
            b.C(0x2B2B38); b.Torus(V(0, 0, 0), 0.2f, 0.035f, 18, 6);
            b.C(0xC9D1DC); b.Cyl(V(0, -0.012f, 0), 0.18f, 0.18f, 0.024f, 14, true, true);
            b.C(0xF2B63A); b.Cyl(V(0, -0.03f, 0), 0.04f, 0.04f, 0.06f, 8, true, true);
            b.Pop();
        }
        b.C(0xF0453A);
        Vector3 rear = V(0, 0.22f, -0.36f), front = V(0, 0.22f, 0.36f), seat = V(0, 0.56f, -0.14f), head = V(0, 0.58f, 0.24f), bb = V(0, 0.24f, 0.0f);
        b.Capsule(rear, seat, 0.03f, 0.03f, 6, 2); b.Capsule(rear, bb, 0.03f, 0.03f, 6, 2); b.Capsule(bb, seat, 0.03f, 0.03f, 6, 2);
        b.Capsule(bb, head, 0.032f, 0.032f, 6, 2); b.Capsule(seat, head, 0.03f, 0.03f, 6, 2); b.Capsule(head, front, 0.03f, 0.03f, 6, 2);
        b.C(0x2B2B38); b.RBox(seat + V(0, 0.06f, -0.02f), V(0.13f, 0.06f, 0.24f), 0.03f, 2);
        b.C(0xC9D1DC); b.Capsule(head, head + V(0, 0.14f, -0.02f), 0.022f, 0.022f, 6, 2);
        b.Capsule(head + V(-0.2f, 0.14f, -0.03f), head + V(0.2f, 0.14f, -0.03f), 0.024f, 0.024f, 6, 2);
        b.C(0xF7C948); b.RBox(head + V(0, 0.06f, 0.2f), V(0.3f, 0.2f, 0.22f), 0.04f, 2);
    });

    public static Mesh Scooter => Get("scooter", b =>
    {
        b.C(0x1FB5A8); b.RBox(V(0, 0.13f, 0), V(0.2f, 0.05f, 0.78f), 0.022f, 2);
        b.C(0x2B2B38);
        for (int s2 = -1; s2 <= 1; s2 += 2) { b.Push(V(0, 0.1f, s2 * 0.42f), V(0, 0, 90)); b.Torus(V(0, 0, 0), 0.07f, 0.032f, 12, 6); b.Pop(); }
        b.C(0xC9D1DC); b.Capsule(V(0, 0.14f, 0.36f), V(0, 0.92f, 0.28f), 0.025f, 0.025f, 6, 2);
        b.C(0x2B2B38); b.Capsule(V(-0.2f, 0.93f, 0.28f), V(0.2f, 0.93f, 0.28f), 0.028f, 0.028f, 6, 2);
        b.C(0xFF6B5A); for (int s2 = -1; s2 <= 1; s2 += 2) b.Sphere(V(s2 * 0.2f, 0.93f, 0.28f), 0.04f, 6, 5);
    });

    public static Mesh Basket => Get("basket", b =>
    {
        b.C(0xC98A50); b.Cyl(V(0, 0, 0), 0.26f, 0.34f, 0.3f, 14, false, true);
        b.C(0xA96F3C); for (int k = 0; k < 3; k++) b.Torus(V(0, 0.06f + k * 0.1f, 0), 0.275f + k * 0.027f, 0.018f, 14, 4);
        b.C(0x9A6235); b.Push(V(0, 0.3f, 0), V(90, 0, 0)); b.Torus(V(0, 0, 0), 0.3f, 0.022f, 16, 5); b.Pop();
        b.C(0xFF8A2A); b.Push(V(-0.12f, 0.36f, 0.02f), V(20, 0, 25)); b.Cyl(V(0, -0.1f, 0), 0.012f, 0.06f, 0.24f, 8, true); b.Pop();
        b.C(0x5CC64E); b.Sphere(V(-0.2f, 0.52f, 0.02f), V(0.05f, 0.08f, 0.05f), 6, 5);
        b.C(0xC9823A); b.RBox(V(0.1f, 0.36f, -0.04f), V(0.26f, 0.13f, 0.15f), 0.06f, 2);
        b.C(0xF2304A); b.Sphere(V(0.02f, 0.38f, 0.14f), 0.075f, 8, 6);
        b.C(0xFFE04A); b.Sphere(V(-0.02f, 0.4f, -0.16f), V(0.07f, 0.07f, 0.07f), 8, 6);
    });

    /// <summary>Reward chest: 0 wood, 1 silver, 2 gold.</summary>
    public static Mesh Chest(int kind) { return Get("chest" + kind, b => ChestParts(b, kind, false)); }

    /// <summary>The same chest with its lid thrown back and the treasure heaped up to the rim.</summary>
    public static Mesh ChestOpen(int kind) { return Get("chestopen" + kind, b => ChestParts(b, kind, true)); }

    static void ChestParts(MeshB b, int kind, bool open)
    {
        uint[] body = { 0xB5763A, 0xC9D1DC, 0xFFC928 }, band = { 0x7A4A24, 0x8D99AA, 0xE08A1A }, lid = { 0xC98A4A, 0xE1E7EE, 0xFFD95A };
        b.C(body[kind]); b.RBox(V(0, 0.19f, 0), V(0.62f, 0.38f, 0.44f), 0.05f, 2);
        b.C(band[kind]);
        for (int s = -1; s <= 1; s += 2) b.RBox(V(s * 0.2f, 0.19f, 0), V(0.07f, 0.4f, 0.47f), 0.02f, 1);
        b.RBox(V(0, 0.36f, 0), V(0.68f, 0.045f, 0.5f), 0.02f, 1);
        b.C(kind == 2 ? 0xFFFFFFu : 0xFFC928u); b.RBox(V(0, 0.34f, -0.25f), V(0.12f, 0.15f, 0.05f), 0.03f, 1);
        b.C(0x4A3426); b.Sphere(V(0, 0.33f, -0.28f), V(0.022f, 0.03f, 0.01f), 6, 4);
        // the lid turns on its back edge
        b.Push(V(0, 0.36f, 0.24f), V(open ? 72 : 0, 0, 0));
        b.C(lid[kind]); b.RBox(V(0, 0.1f, -0.24f), V(0.66f, 0.22f, 0.48f), 0.1f, 3);
        b.C(band[kind]);
        for (int s = -1; s <= 1; s += 2) b.RBox(V(s * 0.2f, 0.1f, -0.24f), V(0.07f, 0.24f, 0.51f), 0.03f, 1);
        b.Pop();
        if (!open) return;
        // the treasure: a heap of gold with coins lying on it and a few jewels
        b.C(0xE8A91C); b.RBox(V(0, 0.385f, 0), V(0.54f, 0.05f, 0.36f), 0.02f, 1);
        b.C(0xFFD23F); b.Sphere(V(-0.06f, 0.4f, 0.02f), V(0.2f, 0.09f, 0.14f), 12, 6); b.Sphere(V(0.13f, 0.4f, -0.02f), V(0.13f, 0.07f, 0.12f), 10, 6);
        float[] cx = { -0.18f, 0.02f, 0.19f, -0.07f, 0.11f }, cz = { -0.08f, -0.12f, -0.07f, 0.07f, 0.08f }, cy = { 0.43f, 0.47f, 0.44f, 0.485f, 0.455f }, tilt = { 18, -14, 24, 8, -22 };
        for (int i = 0; i < cx.Length; i++)
        {
            b.Push(V(cx[i], cy[i], cz[i]), V(tilt[i], i * 47, tilt[i] * 0.6f));
            b.C(0xFFE04A); b.Cyl(V(0, 0, 0), 0.062f, 0.062f, 0.018f, 12, true, true);
            b.C(0xF2A91C); b.Cyl(V(0, 0.018f, 0), 0.04f, 0.04f, 0.004f, 10, true);
            b.Pop();
        }
        b.C(0x2FD08A); b.Push(V(-0.02f, 0.5f, -0.03f), V(0, 30, 0)); b.Cyl(V(0, 0, 0), 0.045f, 0f, 0.07f, 6, false, false, false); b.Cyl(V(0, -0.04f, 0), 0f, 0.045f, 0.04f, 6, false, false, false); b.Pop();
        if (kind > 0) { b.C(0xFF5A7A); b.Push(V(0.17f, 0.48f, 0.03f), V(0, 10, 0)); b.Cyl(V(0, 0, 0), 0.036f, 0f, 0.055f, 6, false, false, false); b.Cyl(V(0, -0.03f, 0), 0f, 0.036f, 0.03f, 6, false, false, false); b.Pop(); }
        if (kind > 1) { b.C(0x5AB8FF); b.Push(V(-0.2f, 0.47f, 0.05f), V(0, 50, 0)); b.Cyl(V(0, 0, 0), 0.036f, 0f, 0.055f, 6, false, false, false); b.Cyl(V(0, -0.03f, 0), 0f, 0.036f, 0.03f, 6, false, false, false); b.Pop(); }
    }

    /// <summary>A shopping cart with a few things in it (the store button).</summary>
    public static Mesh Cart => Get("cart", b =>
    {
        // wheels and the frame under the basket
        b.C(0x2B2B38);
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) { b.Push(V(sx * 0.26f, 0.07f, sz * 0.16f), V(0, 0, 90)); b.Cyl(V(0, -0.03f, 0), 0.07f, 0.07f, 0.06f, 12, true, true); b.Pop(); }
        b.C(0x8D99AA);
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) b.Capsule(V(sx * 0.26f, 0.08f, sz * 0.16f), V(sx * 0.28f, 0.3f, sz * 0.18f), 0.018f, 0.018f, 6, 1);
        // the basket: floor, four sides, a rim, light slots on the front and the sides
        b.C(0x2F7BF0);
        b.RBox(V(0, 0.3f, 0), V(0.62f, 0.03f, 0.4f), 0.01f, 1);
        b.RBox(V(0, 0.46f, -0.21f), V(0.66f, 0.32f, 0.03f), 0.012f, 1);
        b.RBox(V(0, 0.46f, 0.21f), V(0.66f, 0.32f, 0.03f), 0.012f, 1);
        for (int sx = -1; sx <= 1; sx += 2) b.RBox(V(sx * 0.32f, 0.46f, 0), V(0.03f, 0.32f, 0.44f), 0.012f, 1);
        b.C(0x1E5BC0); b.RBox(V(0, 0.625f, -0.21f), V(0.7f, 0.035f, 0.05f), 0.015f, 1); b.RBox(V(0, 0.625f, 0.21f), V(0.7f, 0.035f, 0.05f), 0.015f, 1);
        for (int sx = -1; sx <= 1; sx += 2) b.RBox(V(sx * 0.33f, 0.625f, 0), V(0.05f, 0.035f, 0.46f), 0.015f, 1);
        b.C(0xBFE0FF);
        for (int i = -2; i <= 2; i++) b.RBox(V(i * 0.12f, 0.45f, -0.228f), V(0.03f, 0.22f, 0.01f), 0.008f, 1);
        for (int sx = -1; sx <= 1; sx += 2) for (int i = -1; i <= 1; i++) b.RBox(V(sx * 0.338f, 0.45f, i * 0.12f), V(0.01f, 0.22f, 0.03f), 0.008f, 1);
        // what is in it: a gift, an apple, a carrot, a loaf
        b.C(0xFF6B8A); b.RBox(V(-0.13f, 0.6f, 0.02f), V(0.2f, 0.2f, 0.2f), 0.03f, 1);
        b.C(0xFFE04A); b.RBox(V(-0.13f, 0.6f, 0.02f), V(0.05f, 0.21f, 0.21f), 0.01f, 1);
        b.C(0xF2304A); b.Sphere(V(0.08f, 0.6f, -0.06f), 0.085f, 10, 7);
        b.C(0x5CC64E); b.Sphere(V(0.09f, 0.69f, -0.06f), V(0.02f, 0.035f, 0.02f), 5, 4);
        b.C(0xFF8A2A); b.Push(V(0.2f, 0.62f, 0.08f), V(-20, 0, -30)); b.Cyl(V(0, -0.1f, 0), 0.012f, 0.05f, 0.22f, 8, true); b.Pop();
        b.C(0xD9A050); b.RBox(V(0.02f, 0.62f, 0.1f), V(0.16f, 0.09f, 0.1f), 0.04f, 2);
        // the handle at the back, its grip red
        b.C(0xC9D1DC);
        for (int sx = -1; sx <= 1; sx += 2) b.Capsule(V(sx * 0.3f, 0.6f, 0.22f), V(sx * 0.3f, 0.82f, 0.36f), 0.02f, 0.02f, 6, 1);
        b.C(0xF2304A); b.Capsule(V(-0.32f, 0.83f, 0.37f), V(0.32f, 0.83f, 0.37f), 0.035f, 0.035f, 8, 2);
    });

    /// <summary>A fat green arrow pointing up, on a golden coin (the upgrades button).</summary>
    public static Mesh UpArrow => Get("uparrow", b =>
    {
        b.C(0xE8A91C); b.Cyl(V(0, 0, 0), 0.34f, 0.34f, 0.06f, 18, true, true);
        b.C(0xFFD23F); b.Cyl(V(0, 0.06f, 0), 0.3f, 0.3f, 0.015f, 18, true);
        b.Push(Matrix4x4.Scale(V(1f, 1f, 0.6f)));
        b.C(0x2E9E28); b.RBox(V(0, 0.33f, 0), V(0.22f, 0.5f, 0.2f), 0.04f, 2);
        b.Push(V(0, 0.56f, 0), V(0, 45, 0)); b.Cyl(V(0, 0, 0), 0.32f, 0f, 0.36f, 4, false, true, false); b.Pop();
        b.C(0x6EE05A); b.RBox(V(-0.04f, 0.36f, -0.1f), V(0.07f, 0.4f, 0.02f), 0.02f, 1);
        b.Pop();
    });

    public static Mesh Gift => Get("gift", b =>
    {
        b.C(0xFF6B8A); b.RBox(V(0, 0.2f, 0), V(0.5f, 0.4f, 0.5f), 0.05f, 2);
        b.C(0xFF8FA6); b.RBox(V(0, 0.44f, 0), V(0.56f, 0.12f, 0.56f), 0.04f, 2);
        b.C(0xFFE04A); b.RBox(V(0, 0.25f, 0), V(0.12f, 0.52f, 0.58f), 0.03f, 1); b.RBox(V(0, 0.25f, 0), V(0.58f, 0.52f, 0.12f), 0.03f, 1);
        for (int s = -1; s <= 1; s += 2) { b.Push(V(s * 0.1f, 0.56f, 0), V(0, 0, s * -35)); b.Sphere(V(0, 0.04f, 0), V(0.12f, 0.07f, 0.07f), 8, 5); b.Pop(); }
        b.Sphere(V(0, 0.54f, 0), 0.05f, 6, 5);
    });

    public static Mesh Piggy => Get("piggy", b =>
    {
        b.C(0xFFC928); b.Sphere(V(0, 0.3f, 0), V(0.3f, 0.26f, 0.36f), 16, 10);
        b.Push(V(0, 0.3f, 0.34f), V(90, 0, 0)); b.C(0xFFD95A); b.Cyl(V(0, 0, 0), 0.1f, 0.09f, 0.08f, 12, true); b.Pop();
        b.C(0xC98A0C); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.035f, 0.3f, 0.425f), V(0.016f, 0.024f, 0.01f), 6, 4);
        b.C(0xF5B414);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2) b.Cyl(V(sx * 0.16f, 0, sz * 0.18f), 0.06f, 0.07f, 0.14f, 8, false, true);
            b.Push(V(sx * 0.15f, 0.5f, 0.16f), V(20, 0, sx * -25)); b.Cyl(V(0, 0, 0), 0.07f, 0f, 0.13f, 6, false); b.Pop();
        }
        b.C(0x2B2B38); b.Box(V(0, 0.555f, -0.04f), V(0.03f, 0.02f, 0.18f));
        for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.13f, 0.4f, 0.28f), 0.026f, 6, 4);
    });

    public static Mesh Drop => Get("drop", b =>
    {
        b.C(0x4CC4FF); b.Sphere(V(0, 0.14f, 0), 0.16f, 14, 10);
        b.Cyl(V(0, 0.22f, 0), 0.125f, 0f, 0.26f, 14, false);
    });

    public static Mesh Hat(int id)
    {
        return Get("hat" + id, b =>
        {
            switch (id)
            {
                case 0: // straw
                    b.C(0xF3D47C); b.Cyl(V(0, 0, 0), 0.36f, 0.34f, 0.035f, 18, true, true);
                    b.Cyl(V(0, 0.03f, 0), 0.19f, 0.16f, 0.16f, 14, true);
                    b.C(0xE8503F); b.Cyl(V(0, 0.035f, 0), 0.196f, 0.19f, 0.05f, 14, false);
                    break;
                case 1: // cowboy
                    b.C(0x9A6235); b.Push(Matrix4x4.Scale(V(1.1f, 1, 0.95f))); b.Torus(V(0, 0.04f, 0), 0.27f, 0.06f, 18, 6); b.Pop();
                    b.Cyl(V(0, 0.01f, 0), 0.27f, 0.27f, 0.03f, 16, true, true);
                    b.RBox(V(0, 0.14f, 0), V(0.34f, 0.26f, 0.36f), 0.11f, 3);
                    b.C(0x4B2C16); b.Cyl(V(0, 0.04f, 0), 0.19f, 0.185f, 0.05f, 14, false);
                    break;
                case 2: // cap
                    b.C(0x2F7BF0); b.Sphere(V(0, 0, 0), V(0.21f, 0.16f, 0.21f), 14, 8);
                    b.RBox(V(0, 0.0f, 0.22f), V(0.3f, 0.03f, 0.26f), 0.014f, 2);
                    b.C(0xFFFFFF); b.Sphere(V(0, 0.155f, 0), 0.03f, 8, 5);
                    break;
                case 4: // chef
                    b.C(0xFFFFFF); b.Cyl(V(0, 0, 0), 0.185f, 0.18f, 0.16f, 14, false);
                    b.Blob(V(0, 0.26f, 0), V(0.26f, 0.16f, 0.26f), 0.1f, 2.2f, 4f, 2);
                    break;
                case 5: // bandana
                    b.C(0xE8383C); b.Sphere(V(0, -0.06f, 0), V(0.225f, 0.17f, 0.225f), 14, 8);
                    b.Sphere(V(-0.1f, -0.06f, -0.24f), V(0.07f, 0.035f, 0.05f), 6, 4); b.Sphere(V(0.08f, -0.1f, -0.25f), V(0.035f, 0.08f, 0.04f), 6, 4);
                    b.C(0xFFFFFF); for (int i = 0; i < 6; i++) { float a = i * 1.047f; b.Sphere(V(Mathf.Cos(a) * 0.15f, 0.07f, Mathf.Sin(a) * 0.15f), 0.022f, 5, 4); }
                    break;
                case 6: // party cone
                    b.C(0xFF6FA3); b.Cyl(V(0, -0.02f, 0), 0.15f, 0f, 0.36f, 12, false);
                    b.C(0xFFE04A); b.Sphere(V(0, 0.35f, 0), 0.045f, 7, 5); b.Torus(V(0, 0.0f, 0), 0.145f, 0.02f, 12, 4);
                    b.C(0x35C6F7); for (int i = 0; i < 5; i++) { float a = i * 1.256f; b.Sphere(V(Mathf.Cos(a) * 0.09f, 0.13f, Mathf.Sin(a) * 0.09f), 0.02f, 5, 4); }
                    break;
                case 7: // top hat
                    b.C(0x2B2B38); b.Cyl(V(0, 0, 0), 0.3f, 0.3f, 0.03f, 16, true, true);
                    b.Cyl(V(0, 0.03f, 0), 0.18f, 0.19f, 0.28f, 14, true);
                    b.C(0xE8383C); b.Cyl(V(0, 0.035f, 0), 0.186f, 0.186f, 0.06f, 14, false);
                    break;
                case 8: // beanie
                    b.C(0x2FB5A8); b.Sphere(V(0, -0.03f, 0), V(0.225f, 0.2f, 0.225f), 14, 8);
                    b.C(0xFFFFFF); b.Torus(V(0, -0.02f, 0), 0.215f, 0.04f, 14, 5); b.Sphere(V(0, 0.2f, 0), 0.07f, 8, 6);
                    break;
                case 9: // flower crown
                    b.C(0x4FB56A); b.Torus(V(0, 0, 0), 0.2f, 0.025f, 14, 5);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 0.8976f;
                        b.C(i % 2 == 0 ? 0xFF8FB8u : 0xFFFFFFu); b.Sphere(V(Mathf.Cos(a) * 0.2f, 0.02f, Mathf.Sin(a) * 0.2f), V(0.055f, 0.035f, 0.055f), 7, 5);
                        b.C(0xFFE04A); b.Sphere(V(Mathf.Cos(a) * 0.2f, 0.05f, Mathf.Sin(a) * 0.2f), 0.02f, 5, 4);
                    }
                    break;
                case 10: // headphones
                    b.C(0x2B2B38); b.Push(V(0, -0.14f, 0), V(0, 0, 90)); b.Push(Matrix4x4.Scale(V(1, 1, 1))); b.Pop(); b.Pop();
                    b.Push(V(0, -0.12f, 0), V(90, 0, 0)); b.Torus(V(0, 0, 0), 0.23f, 0.03f, 16, 5); b.Pop();
                    for (int sx = -1; sx <= 1; sx += 2) { b.C(0xFF5A6E); b.Sphere(V(sx * 0.23f, -0.14f, 0), V(0.05f, 0.09f, 0.09f), 8, 6); }
                    break;
                case 11: // viking
                    b.C(0xB9C6D6); b.Sphere(V(0, -0.04f, 0), V(0.23f, 0.2f, 0.23f), 14, 8);
                    b.C(0xD9A532); b.Torus(V(0, -0.02f, 0), 0.225f, 0.028f, 14, 5);
                    b.C(0xFFF6E0); for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.2f, 0.04f, 0), V(0, 0, sx * -50)); b.Cyl(V(0, 0, 0), 0.055f, 0f, 0.24f, 7, false); b.Pop(); }
                    break;
                case 12: // beekeeper: a wide pale hat with a dark veil hanging at the back and the sides (open at the face)
                    b.C(0xF5EBD0); b.Cyl(V(0, 0, 0), 0.34f, 0.33f, 0.03f, 18, true, true);
                    b.Cyl(V(0, 0.03f, 0), 0.19f, 0.17f, 0.13f, 14, true);
                    b.C(0x56604F);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(150f, 390f, i / 8f);       // (degrees round the head; the face, at 90, stays open)
                        float r = a * Mathf.Deg2Rad;
                        b.Push(V(Mathf.Cos(r) * 0.3f, -0.11f, Mathf.Sin(r) * 0.3f), V(0, -(90f + a), 0)); b.Box(V(0, 0, 0), V(0.115f, 0.22f, 0.012f)); b.Pop();
                    }
                    break;
                case 13: // miner's hard hat with a lamp
                    b.C(0xFFC21C); b.Sphere(V(0, 0, 0), V(0.225f, 0.19f, 0.235f), 14, 8);
                    b.Cyl(V(0, -0.01f, 0.02f), 0.27f, 0.27f, 0.025f, 18, true, true);
                    b.RBox(V(0, 0.15f, 0), V(0.05f, 0.06f, 0.34f), 0.02f, 2);
                    b.C(0x3A3F4B); b.Push(V(0, 0.08f, 0.21f), V(90, 0, 0)); b.Cyl(V(0, 0, 0), 0.05f, 0.05f, 0.05f, 10, true, true); b.Pop();
                    b.C(0xFFF6B0); b.Sphere(V(0, 0.08f, 0.265f), V(0.04f, 0.04f, 0.015f), 8, 5);
                    break;
                case 14: // fisher's yellow rain hat, its brim longer at the back
                    b.C(0xFFD23F); b.Sphere(V(0, 0, 0), V(0.22f, 0.17f, 0.22f), 14, 8);
                    b.Push(Matrix4x4.TRS(V(0, -0.02f, -0.05f), Quaternion.Euler(-10, 0, 0), V(1, 1, 1.25f))); b.Cyl(V(0, 0, 0), 0.3f, 0.29f, 0.03f, 18, true, true); b.Pop();
                    b.C(0xE8A81C); b.Torus(V(0, 0.0f, 0), 0.215f, 0.02f, 14, 4);
                    break;
                case 15: // explorer's pith helmet
                    b.C(0xE6D3A3); b.Sphere(V(0, 0, 0), V(0.24f, 0.2f, 0.26f), 14, 8);
                    b.Push(Matrix4x4.Scale(V(1, 1, 1.12f))); b.Cyl(V(0, -0.03f, 0), 0.32f, 0.3f, 0.03f, 18, true, true); b.Pop();
                    b.C(0x8A6E45); b.Cyl(V(0, -0.005f, 0), 0.236f, 0.232f, 0.045f, 14, false);
                    b.C(0xD4BF8C); b.Sphere(V(0, 0.2f, 0), 0.035f, 7, 5);
                    break;
                default: // crown
                    b.C(0xFFC928); b.Cyl(V(0, 0, 0), 0.17f, 0.19f, 0.1f, 14, false);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        b.C(0xFFC928); b.Cyl(V(Mathf.Cos(a) * 0.18f, 0.09f, Mathf.Sin(a) * 0.18f), 0.05f, 0f, 0.12f, 6, false);
                        b.C(i % 2 == 0 ? 0xF5334Bu : 0x35C6F7u); b.Sphere(V(Mathf.Cos(a) * 0.185f, 0.05f, Mathf.Sin(a) * 0.185f), 0.026f, 6, 4);
                    }
                    break;
            }
        });
    }

    public const int HatCount = 16;

    /// <summary>Face / neck accessories. 1-2, 6-8 hang on the head, 3-5 around the neck.</summary>
    public static Mesh Acc(int id)
    {
        return Get("acc" + id, b =>
        {
            switch (id)
            {
                case 1: // glasses
                case 2: // sunglasses
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Push(V(s * 0.085f, 0.17f, 0.2f), V(90, 0, 0));
                        b.C(id == 1 ? 0x2B2B38u : 0x1E1A24u); b.Torus(V(0, 0, 0), 0.055f, 0.012f, 12, 4);
                        if (id == 2) b.Cyl(V(0, -0.005f, 0), 0.055f, 0.055f, 0.012f, 12, true, true);
                        b.Pop();
                    }
                    b.C(0x2B2B38); b.Capsule(V(-0.03f, 0.17f, 0.205f), V(0.03f, 0.17f, 0.205f), 0.01f, 0.01f, 4, 1);
                    break;
                case 3: // scarf
                    b.C(0xE8383C); b.Torus(V(0, 0.5f, 0), 0.17f, 0.065f, 14, 6);
                    b.RBox(V(0.1f, 0.38f, 0.2f), V(0.11f, 0.24f, 0.05f), 0.02f, 1);
                    b.C(0xFFFFFF); b.Box(V(0.1f, 0.3f, 0.2f), V(0.115f, 0.03f, 0.055f));
                    break;
                case 4: // bow tie
                    b.C(0xE8383C);
                    for (int s = -1; s <= 1; s += 2) { b.Push(V(0, 0.47f, 0.2f), V(0, 0, s * 90)); b.Cyl(V(0, 0.01f, 0), 0.02f, 0.065f, 0.1f, 4, true, false, false); b.Pop(); }
                    b.Sphere(V(0, 0.47f, 0.205f), 0.028f, 6, 4);
                    break;
                case 5: // gold chain
                    b.C(0xFFC928); b.Push(V(0, 0.44f, 0.05f), V(-28, 0, 0)); b.Torus(V(0, 0, 0), 0.17f, 0.018f, 16, 4); b.Pop();
                    b.Push(V(0, 0.36f, 0.215f), V(90, 0, 0)); b.Cyl(V(0, 0, 0), 0.045f, 0.045f, 0.015f, 10, true, true); b.Pop();
                    break;
                case 6: // moustache
                    b.C(0x4B2C16);
                    for (int s = -1; s <= 1; s += 2) { b.Push(V(s * 0.04f, 0.085f, 0.2f), V(0, 0, s * -18)); b.Sphere(V(s * 0.03f, 0, 0), V(0.055f, 0.022f, 0.02f), 7, 4); b.Pop(); }
                    break;
                case 7: // flower behind the ear
                    for (int i = 0; i < 5; i++) { float a = i * 1.2566f; b.C(0xFF8FB8); b.Sphere(V(0.2f + 0f, 0.26f + Mathf.Sin(a) * 0.04f, 0.06f + Mathf.Cos(a) * 0.04f), V(0.02f, 0.035f, 0.035f), 6, 4); }
                    b.C(0xFFE04A); b.Sphere(V(0.215f, 0.26f, 0.06f), 0.022f, 6, 4);
                    break;
                case 8: // eye patch
                    b.C(0x1E1A24); b.Sphere(V(0.085f, 0.17f, 0.195f), V(0.05f, 0.05f, 0.02f), 8, 5);
                    b.Push(V(0, 0.19f, 0), V(0, 0, 12)); b.Torus(V(0, 0, 0), 0.215f, 0.01f, 16, 4); b.Pop();
                    break;
            }
        });
    }
}
