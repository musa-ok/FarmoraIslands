using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== crops

    public static Mesh Sprout => Get("sprout", b =>
    {
        b.C(0x5FCB4A); b.Cyl(V(0, 0, 0), 0.016f, 0.01f, 0.11f, 6, false);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Push(V(0, 0.1f, 0), V(0, 0, s * -38));
            b.C(s < 0 ? 0x6BD653u : 0x57C245u); b.Sphere(V(s * 0.065f, 0.01f, 0), V(0.075f, 0.016f, 0.042f), 8, 5);
            b.Pop();
        }
        b.Sway(0, 0, 0.2f, 0.6f);
    });

    static void Leaf(MeshB b, float y, float az, float tilt, float len, float wid, uint col)
    {
        b.Push(V(0, y, 0), V(0, az, 0));
        b.Push(V(0.02f, 0, 0), V(0, 0, -tilt));
        b.C(col); b.Sphere(V(0, len, 0), V(0.012f, len, wid), 5, 6);
        b.Pop(); b.Pop();
    }

    static void Berry(MeshB b, Vector3 p, float sc)
    {
        b.C(0xF2304A); b.Sphere(p, V(0.062f, 0.075f, 0.062f) * sc, 8, 6);
        b.C(0x3F9A3C); b.Sphere(p + V(0, 0.062f * sc, 0), V(0.045f, 0.014f, 0.045f) * sc, 6, 4);
    }

    static void PineBody(MeshB b, Vector3 p, float sc)
    {
        int f = b.Count;
        b.C(0xF2B21C); b.Sphere(p, V(0.125f, 0.18f, 0.125f) * sc, 10, 8);
        b.Grad(f, p.y - 0.2f * sc, p.y + 0.2f * sc, MeshB.H(0xFFD84A));
        b.C(0xC9820F);
        for (int i = 0; i < 12; i++)
        {
            float a = i * 2.39996f, y = -0.11f + (i % 4) * 0.075f;
            float r = Mathf.Sqrt(Mathf.Max(0.01f, 1f - (y / 0.18f) * (y / 0.18f))) * 0.122f;
            b.Sphere(p + V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r) * sc, 0.022f * sc, 5, 4);
        }
        for (int i = 0; i < 7; i++)
        {
            b.Push(p + V(0, 0.15f * sc, 0), V(0, i * 51.4f, 0));
            b.Push(V(0, 0, 0), V(0, 0, -18 - (i % 2) * 22));
            b.C(i % 2 == 0 ? 0x3FA86Au : 0x58C07Au); b.Sphere(V(0, 0.1f * sc, 0), V(0.012f, 0.11f, 0.035f) * sc, 5, 5);
            b.Pop(); b.Pop();
        }
    }

    public static Mesh Crop(Item crop, bool ripe)
    {
        return Get("crop" + (int)crop + (ripe ? "r" : "g"), b =>
        {
            switch (crop)
            {
                case Item.Carrot:
                    for (int i = 0; i < 7; i++) Leaf(b, 0.03f, i * 51.4f, 14 + (i % 3) * 16, ripe ? 0.2f : 0.14f, 0.045f, i % 2 == 0 ? 0x5CC64Eu : 0x7BD957u);
                    if (ripe) { b.C(0xFF8A2A); b.Cyl(V(0, 0, 0), 0.085f, 0.095f, 0.09f, 9, true); b.C(0xE8721A); b.Torus(V(0, 0.05f, 0), 0.088f, 0.012f, 9, 4); }
                    b.Sway(0, 0.05f, 0.5f, 0.9f);
                    break;
                case Item.Strawberry:
                    b.C(0x3BA24B); b.Blob(V(0, 0.15f, 0), V(0.27f, 0.17f, 0.27f), 0.1f, 2.6f, 3.1f, 2, false, -0.1f);
                    for (int i = 0; i < 6; i++) Leaf(b, 0.1f, i * 60 + 15, 62, 0.13f, 0.085f, i % 2 == 0 ? 0x52BA5Au : 0x45A84Fu);
                    if (ripe)
                        for (int i = 0; i < 7; i++) { float a = i * 2.39996f, rr = 0.2f + (i % 3) * 0.04f; Berry(b, V(Mathf.Cos(a) * rr, 0.1f + (i % 2) * 0.1f, Mathf.Sin(a) * rr), 1f); }
                    else
                        for (int i = 0; i < 4; i++) { float a = i * 1.7f; b.C(0xFFFFFF); b.Sphere(V(Mathf.Cos(a) * 0.17f, 0.3f, Mathf.Sin(a) * 0.17f), V(0.04f, 0.015f, 0.04f), 6, 4); }
                    b.Sway(0, 0.1f, 0.6f, 0.4f);
                    break;
                case Item.Cotton:
                    b.C(0x8B6A3F); b.Cyl(V(0, 0, 0), 0.03f, 0.02f, 0.5f, 6, false);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f + 20, y = 0.2f + i * 0.09f;
                        b.Push(V(0, y, 0), V(0, a, 0));
                        b.C(0x8B6A3F); b.Capsule(V(0, 0, 0), V(0.17f, 0.12f, 0), 0.016f, 0.012f, 5, 2);
                        if (ripe) { b.C(0xFFFFFF); b.Blob(V(0.2f, 0.17f, 0), V(0.1f, 0.095f, 0.1f), 0.12f, 3f, i * 1.7f, 1); }
                        else { b.C(0x7BD957); b.Sphere(V(0.19f, 0.15f, 0), 0.05f, 7, 5); }
                        b.Pop();
                    }
                    Leaf(b, 0.12f, 40, 60, 0.12f, 0.07f, 0x5CC64E); Leaf(b, 0.3f, 200, 60, 0.11f, 0.07f, 0x48AE41);
                    if (ripe) { b.C(0xFFFFFF); b.Blob(V(0, 0.68f, 0), V(0.11f, 0.1f, 0.11f), 0.12f, 3f, 9f, 1); }
                    b.Sway(0, 0.1f, 0.9f, 0.6f);
                    break;
                case Item.Lavender:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f + 10, tilt = 6 + (i % 3) * 9;
                        b.Push(V(0, 0, 0), V(0, a, 0)); b.Push(V(0.03f, 0, 0), V(0, 0, -tilt));
                        float h = ripe ? 0.5f + (i % 2) * 0.08f : 0.3f;
                        b.C(0x6FAE6A); b.Cyl(V(0, 0, 0), 0.014f, 0.01f, h, 4, false);
                        if (ripe) { b.C(i % 2 == 0 ? 0x9B6BF2u : 0xB48CFFu); b.Sphere(V(0, h + 0.1f, 0), V(0.04f, 0.14f, 0.04f), 6, 6); }
                        b.Pop(); b.Pop();
                    }
                    b.C(0x7FBF78); b.Blob(V(0, 0.1f, 0), V(0.2f, 0.13f, 0.2f), 0.1f, 3f, 5f, 1, false, -0.06f);
                    b.Sway(0, 0.05f, 0.8f, 1f);
                    break;
                case Item.Cocoa:
                    b.C(0x7A5236); b.Cyl(V(0, 0, 0), 0.05f, 0.035f, 0.5f, 7, false);
                    b.C(0x3E9C56); b.Blob(V(0, 0.52f, 0), V(0.2f, 0.16f, 0.2f), 0.1f, 2.4f, 6.1f, 2);
                    for (int i = 0; i < 5; i++) Leaf(b, 0.36f, i * 72f, 74, 0.15f, 0.085f, i % 2 == 0 ? 0x4FB86Au : 0x3E9C56u);
                    // the pods hang around the outside so they read from above
                    for (int i = 0; i < (ripe ? 6 : 3); i++)
                    {
                        float a = i * 1.047f + 0.5f, rr = 0.25f + (i % 2) * 0.04f;
                        b.Push(V(Mathf.Cos(a) * rr, 0.36f + (i % 3) * 0.09f, Mathf.Sin(a) * rr), V(Mathf.Sin(a) * 28, 0, -Mathf.Cos(a) * 28));
                        b.C(ripe ? (i % 2 == 0 ? 0xD9812Au : 0xF0A53Au) : 0x8BBF4Au);
                        b.Sphere(V(0, 0, 0), V(0.075f, ripe ? 0.135f : 0.08f, 0.075f), 8, 6);
                        b.Pop();
                    }
                    b.Sway(0, 0.3f, 1.0f, 0.4f);
                    break;
                case Item.Watermelon:
                    for (int i = 0; i < 5; i++)
                    {
                        b.Push(V(0, 0.04f, 0), V(0, i * 72 + 20, 0));
                        b.C(i % 2 == 0 ? 0x4CAC43u : 0x5CC64Eu); b.Sphere(V(0.24f, 0.03f, 0), V(0.14f, 0.014f, 0.11f), 8, 4);
                        b.C(0x3F9A3C); b.Capsule(V(0, 0, 0), V(0.14f, 0.03f, 0), 0.013f, 0.01f, 5, 2);
                        b.Pop();
                    }
                    {
                        float sc = ripe ? 1f : 0.42f;
                        int f = b.Count;
                        b.C(0x2F9A4A); b.Sphere(V(0, 0.15f * sc, 0), V(0.2f, 0.15f, 0.16f) * sc, 12, 8);
                        b.C(0x1F6F38); for (int i = 0; i < 6; i++) { b.Push(V(0, 0.15f * sc, 0), V(0, 0, 0)); b.Sphere(V((i - 2.5f) * 0.066f * sc, 0, 0), V(0.016f, 0.152f, 0.158f) * sc, 6, 6); b.Pop(); }
                    }
                    b.Sway(0, 0.2f, 0.8f, 0.2f);
                    break;
                case Item.Grape:
                    b.C(0x9A6235); b.Cyl(V(0, 0, 0), 0.03f, 0.025f, 0.75f, 6, true);
                    b.Capsule(V(-0.3f, 0.6f, 0), V(0.3f, 0.6f, 0), 0.022f, 0.022f, 5, 1);
                    for (int i = 0; i < 6; i++) Leaf(b, 0.52f + (i % 2) * 0.1f, i * 60f, 72, 0.13f, 0.1f, i % 2 == 0 ? 0x5CC64Eu : 0x48AE41u);
                    for (int c = -1; c <= 1; c += 2)
                    {
                        if (!ripe) { b.C(0x8BD06A); b.Sphere(V(c * 0.2f, 0.45f, 0), V(0.05f, 0.07f, 0.05f), 6, 5); continue; }
                        for (int i = 0; i < 9; i++)
                        {
                            int row = i < 4 ? 0 : i < 7 ? 1 : 2;
                            float off = row == 0 ? (i - 1.5f) : row == 1 ? (i - 5f) : (i - 7.5f);
                            b.C(i % 2 == 0 ? 0x7B3FD6u : 0x9457E8u);
                            b.Sphere(V(c * 0.2f + off * 0.045f, 0.5f - row * 0.07f, (i % 2) * 0.04f - 0.02f), 0.042f, 6, 5);
                        }
                    }
                    b.Sway(0, 0.3f, 1.0f, 0.3f);
                    break;
                case Item.Chili:
                    b.C(0x4CAC43); b.Cyl(V(0, 0, 0), 0.03f, 0.02f, 0.42f, 6, false);
                    b.C(0x3BA24B); b.Blob(V(0, 0.34f, 0), V(0.2f, 0.15f, 0.2f), 0.1f, 2.6f, 8.3f, 2);
                    for (int i = 0; i < 5; i++) Leaf(b, 0.24f, i * 72f + 10, 70, 0.13f, 0.07f, i % 2 == 0 ? 0x52BA5Au : 0x45A84Fu);
                    // peppers point up and out of the bush
                    for (int i = 0; i < (ripe ? 7 : 3); i++)
                    {
                        float a = i * 0.8976f + 0.3f, rr = i == 0 ? 0f : 0.16f;
                        b.Push(V(Mathf.Cos(a) * rr, 0.42f + (i % 2) * 0.04f, Mathf.Sin(a) * rr), V(Mathf.Sin(a) * 34 * (i == 0 ? 0 : 1), 0, -Mathf.Cos(a) * 34 * (i == 0 ? 0 : 1)));
                        b.C(ripe ? (i % 3 == 0 ? 0xFF4A2Eu : 0xE8281Eu) : 0x7BD957u);
                        b.Cyl(V(0, 0, 0), 0.05f, 0.008f, ripe ? 0.28f : 0.14f, 7, false, false, true);
                        b.Pop();
                    }
                    b.Sway(0, 0.2f, 0.9f, 0.5f);
                    break;
                case Item.Potato:
                    b.C(0x3BA24B); b.Blob(V(0, 0.2f, 0), V(0.24f, 0.17f, 0.24f), 0.1f, 2.6f, 4.4f, 2, false, -0.1f);
                    for (int i = 0; i < 6; i++) Leaf(b, 0.12f, i * 60f + 10, 62, 0.13f, 0.08f, i % 2 == 0 ? 0x52BA5Au : 0x45A84Fu);
                    if (ripe)
                        for (int i = 0; i < 5; i++)
                        {
                            float a = i * 1.2566f + 0.4f;
                            b.C(i % 2 == 0 ? 0xDDB878u : 0xC9A05Bu);
                            b.Sphere(V(Mathf.Cos(a) * 0.29f, 0.05f, Mathf.Sin(a) * 0.29f), V(0.095f, 0.065f, 0.075f), 8, 6);
                        }
                    else
                        for (int i = 0; i < 3; i++) { float a = i * 2.1f; b.C(0xF2E6FF); b.Sphere(V(Mathf.Cos(a) * 0.1f, 0.38f, Mathf.Sin(a) * 0.1f), V(0.04f, 0.018f, 0.04f), 6, 4); }
                    b.Sway(0, 0.1f, 0.6f, 0.4f);
                    break;
                default: // Pineapple
                    for (int i = 0; i < 9; i++) Leaf(b, 0.02f, i * 40f, 42 + (i % 3) * 14, 0.2f, 0.05f, i % 2 == 0 ? 0x3FA86Au : 0x58C07Au);
                    if (ripe) PineBody(b, V(0, 0.3f, 0), 1.15f);
                    else { b.C(0x7BD957); b.Sphere(V(0, 0.2f, 0), V(0.07f, 0.09f, 0.07f), 8, 6); }
                    b.Sway(0, 0.2f, 0.9f, 0.25f);
                    break;
            }
        });
    }

    static void Bottle(MeshB b, uint juice, uint cap)
    {
        b.C(juice); b.Cyl(V(0, -0.14f, 0), 0.085f, 0.085f, 0.2f, 12, false, true);
        b.Cyl(V(0, 0.06f, 0), 0.085f, 0.035f, 0.07f, 12, false);
        b.Cyl(V(0, 0.13f, 0), 0.035f, 0.035f, 0.05f, 8, false);
        b.C(0xFFFFFF); b.Cyl(V(0, -0.09f, 0), 0.088f, 0.088f, 0.09f, 12, false);
        b.C(cap); b.Cyl(V(0, 0.18f, 0), 0.045f, 0.045f, 0.03f, 8, true);
    }

    /// <summary>Drink factory (front towards -Z). idx picks the drink colour, lvl adds a second tank and gold trim.</summary>
    public static Mesh Factory(int idx, int lvl)
    {
        uint[] tints = { 0x8E4FE0, 0xFF6B7F, 0xE8281E };
        uint[] caps = { 0xFFC928, 0x2F9A4A, 0x3F9A3C };
        uint tint = tints[idx % 3];
        return Get("factory" + idx + "_" + lvl, b =>
        {
            const float w = 2.6f, d = 2.0f, h = 1.5f;
            b.C(lvl >= 2 ? 0xFFFFFFu : 0xFBE9C6u); b.RBox(V(0, h * 0.5f, 0), V(w, h, d), 0.05f, 1);
            for (int i = 0; i < 3; i++)       // saw-tooth roof
            {
                b.Push(V(-0.86f + i * 0.86f, h + 0.18f, 0), V(0, 0, 22));
                b.C(tint); b.RBox(V(0, 0, 0), V(0.95f, 0.1f, d + 0.2f), 0.03f, 1);
                b.Pop();
            }
            b.C(0x8A5A34); b.RBox(V(-0.7f, 0.55f, -d * 0.5f - 0.02f), V(0.6f, 1.1f, 0.06f), 0.04f, 1);
            b.C(0x6E8FA8); b.RBox(V(0.45f, 0.85f, -d * 0.5f - 0.02f), V(0.9f, 0.5f, 0.05f), 0.04f, 1);
            b.C(0xC9D1DC); b.Cyl(V(-1.75f, 0, 0.2f), 0.5f, 0.5f, 1.7f, 14, false);
            b.C(0xE8EEF5); b.Sphere(V(-1.75f, 1.7f, 0.2f), V(0.5f, 0.22f, 0.5f), 14, 6);
            b.C(tint); b.Torus(V(-1.75f, 0.6f, 0.2f), 0.505f, 0.05f, 14, 4); b.Torus(V(-1.75f, 1.2f, 0.2f), 0.505f, 0.05f, 14, 4);
            b.C(0x8D99AA); b.Capsule(V(-1.75f, 1.85f, 0.2f), V(-1.0f, 2.05f, 0.2f), 0.06f, 0.06f, 6, 2); b.Capsule(V(-1.0f, 2.05f, 0.2f), V(-0.9f, 1.6f, 0.2f), 0.06f, 0.06f, 6, 2);
            b.C(0xB5653F); b.RBox(V(0.95f, h + 0.65f, 0.45f), V(0.36f, 1.1f, 0.36f), 0.04f, 1);
            b.Push(V(0.1f, h + 0.85f, -d * 0.5f + 0.15f), Vector3.zero, V(2.6f, 2.6f, 2.6f)); Bottle(b, tint, caps[idx % 3]); b.Pop();
            if (lvl >= 1)
            {
                b.C(0xC9D1DC); b.Cyl(V(-1.7f, 0, -0.6f), 0.34f, 0.34f, 1.2f, 12, false);
                b.C(0xE8EEF5); b.Sphere(V(-1.7f, 1.2f, -0.6f), V(0.34f, 0.16f, 0.34f), 12, 6);
                b.C(tint); b.Torus(V(-1.7f, 0.6f, -0.6f), 0.345f, 0.04f, 12, 4);
                b.C(0xB5653F); b.RBox(V(0.45f, h + 0.5f, 0.45f), V(0.3f, 0.8f, 0.3f), 0.04f, 1);
            }
            if (lvl >= 2)
            {
                b.C(0xFFC928); b.RBox(V(0, h - 0.02f, -d * 0.5f - 0.02f), V(w + 0.04f, 0.1f, 0.06f), 0.02f, 1);
                b.RBox(V(0, 0.08f, -d * 0.5f - 0.02f), V(w + 0.04f, 0.1f, 0.06f), 0.02f, 1);
                uint[] flags = { 0xFF5A6E, 0xFFFFFF, 0x4AA8F5, 0xFFC928 };
                for (int i = 0; i < 9; i++) { b.C(flags[i % 4]); b.Push(V(-1.1f + i * 0.28f, h - 0.14f, -d * 0.5f - 0.08f), V(0, 0, 180)); b.Cyl(V(0, 0, 0), 0.08f, 0f, 0.18f, 3, false, false, false); b.Pop(); }
            }
            b.Shade(0, 0, 0.5f, 0.86f);
        });
    }

    /// <summary>Simple round fruit with a blush, stem and leaf.</summary>
    static void Round(MeshB b, uint body, uint blush, Vector3 radii, bool leaf = true)
    {
        int f = b.Count;
        b.C(body); b.Sphere(V(0, 0, 0), radii, 12, 8);
        b.Grad(f, 0.0f, radii.y * 1.9f, MeshB.H(blush));
        b.C(0x7A4A24); b.Cyl(V(0, radii.y * 0.75f, 0), 0.012f, 0.01f, 0.07f, 5, true);
        if (leaf) { b.Push(V(0.01f, radii.y + 0.03f, 0), V(0, 0, -50)); b.C(0x4CAC43); b.Sphere(V(0, 0.04f, 0), V(0.022f, 0.05f, 0.008f), 6, 4); b.Pop(); }
    }

    static void FishMesh(MeshB b, uint body, uint fin)
    {
        int f = b.Count;
        b.C(body); b.Sphere(V(0, 0, 0), V(0.075f, 0.1f, 0.2f), 10, 8);
        b.Grad(f, -0.1f, 0.02f, MeshB.H(0xFFFFFF));
        b.C(fin);
        b.Push(V(0, 0, -0.2f), V(0, 0, 0)); b.Sphere(V(0, 0.05f, -0.05f), V(0.02f, 0.08f, 0.07f), 6, 5); b.Sphere(V(0, -0.05f, -0.05f), V(0.02f, 0.08f, 0.07f), 6, 5); b.Pop();
        b.Sphere(V(0, 0.1f, 0), V(0.015f, 0.05f, 0.09f), 6, 5);
        b.C(0x1E1A24); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.06f, 0.025f, 0.12f), 0.02f, 6, 4);
    }

    /// <summary>Carry-size mesh of an item: used in the back stack, when flying and for HUD icons.</summary>
    public static Mesh ItemMesh(Item item)
    {
        return Get("item" + (int)item, b =>
        {
            switch (item)
            {
                case Item.Carrot:
                    b.Push(V(0, 0, 0), V(0, 0, 90));
                    b.C(0xFF8A2A); b.Cyl(V(0, -0.17f, 0), 0.012f, 0.075f, 0.3f, 9, true);
                    b.C(0xE8721A); for (int k = 0; k < 3; k++) b.Torus(V(0, -0.08f + k * 0.07f, 0), 0.04f + k * 0.012f, 0.008f, 8, 4);
                    for (int i = 0; i < 4; i++) { b.Push(V(0, 0.13f, 0), V(0, i * 90, 0)); b.Push(V(0, 0, 0), V(0, 0, -20)); b.C(0x5CC64E); b.Sphere(V(0, 0.07f, 0), V(0.012f, 0.08f, 0.03f), 5, 5); b.Pop(); b.Pop(); }
                    b.Pop();
                    break;
                case Item.Strawberry: Berry(b, V(0, 0, 0), 1.75f); break;
                case Item.Cotton:
                    b.C(0xFFFFFF); b.Blob(V(0, 0.02f, 0), V(0.13f, 0.12f, 0.13f), 0.14f, 3f, 2.2f, 2);
                    b.C(0x8B6A3F); for (int i = 0; i < 4; i++) { b.Push(V(0, -0.06f, 0), V(0, i * 90, 0)); b.Sphere(V(0.07f, -0.02f, 0), V(0.06f, 0.02f, 0.035f), 6, 4); b.Pop(); }
                    break;
                case Item.Lavender:
                    b.Push(V(0, 0, 0), V(0, 0, 70));
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f;
                        b.Push(V(0, 0, 0), V(0, a, 0)); b.Push(V(0.02f, 0, 0), V(0, 0, -9));
                        b.C(0x6FAE6A); b.Cyl(V(0, -0.14f, 0), 0.01f, 0.01f, 0.2f, 4, false);
                        b.C(i % 2 == 0 ? 0x9B6BF2u : 0xB48CFFu); b.Sphere(V(0, 0.13f, 0), V(0.03f, 0.09f, 0.03f), 6, 5);
                        b.Pop(); b.Pop();
                    }
                    b.C(0xF2D27A); b.Torus(V(0, -0.03f, 0), 0.035f, 0.012f, 8, 4);
                    b.Pop();
                    break;
                case Item.Pineapple: PineBody(b, V(0, -0.03f, 0), 0.82f); break;
                case Item.Orange:
                    b.C(0xFF9A1F); b.Sphere(V(0, 0, 0), 0.115f, 12, 8);
                    b.C(0x3F9A3C); b.Sphere(V(0, 0.11f, 0), V(0.02f, 0.012f, 0.02f), 5, 4);
                    b.Push(V(0.02f, 0.11f, 0), V(0, 0, -62)); b.C(0x4CAC43); b.Sphere(V(0, 0.045f, 0), V(0.008f, 0.055f, 0.03f), 5, 5); b.Pop();
                    break;
                case Item.Coconut:
                    b.C(0x8B5A2B); b.Sphere(V(0, 0, 0), V(0.12f, 0.13f, 0.12f), 12, 8);
                    b.C(0x4B2C16); for (int i = 0; i < 3; i++) { float a = i * 2.094f; b.Sphere(V(Mathf.Cos(a) * 0.035f, 0.118f, Mathf.Sin(a) * 0.035f), 0.018f, 5, 4); }
                    break;
                case Item.Egg:
                case Item.DuckEgg:
                    b.C(item == Item.Egg ? 0xFFF3DCu : 0xBFE8DDu); b.Sphere(V(0, 0, 0), V(0.09f, 0.115f, 0.09f), 12, 8);
                    b.Grad(0, -0.3f, 0.14f, MeshB.H(0xFFFDF6));
                    break;
                case Item.Milk:
                    b.C(0xD6E0EC); b.Cyl(V(0, -0.11f, 0), 0.09f, 0.09f, 0.15f, 12, false, true);
                    b.Cyl(V(0, 0.04f, 0), 0.09f, 0.052f, 0.05f, 12, false);
                    b.C(0xEEF3F8); b.Cyl(V(0, 0.09f, 0), 0.06f, 0.06f, 0.03f, 12, true);
                    b.C(0xB9C6D6);
                    for (int s = -1; s <= 1; s += 2) { b.Push(V(s * 0.09f, 0.0f, 0), V(90, 0, 0)); b.Torus(V(0, 0, 0), 0.03f, 0.009f, 8, 5); b.Pop(); }
                    break;
                case Item.Fish: FishMesh(b, 0x4AA8F5, 0x2F7BD6); break;
                case Item.GoldFish: FishMesh(b, 0xFFB52E, 0xF07A1A); break;
                case Item.Wheat:
                    b.Push(V(0, 0, 0), V(0, 0, 80));
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 51.4f;
                        b.Push(V(0, 0, 0), V(0, a, 0)); b.Push(V(0.025f, 0, 0), V(0, 0, -7));
                        b.C(0xE9BB45); b.Cyl(V(0, -0.16f, 0), 0.011f, 0.011f, 0.24f, 4, false);
                        b.C(i % 2 == 0 ? 0xF7CE46u : 0xEDB93Cu); b.Sphere(V(0, 0.14f, 0), V(0.032f, 0.085f, 0.032f), 6, 5);
                        b.Pop(); b.Pop();
                    }
                    b.C(0xD14A3C); b.Torus(V(0, -0.04f, 0), 0.045f, 0.014f, 8, 4);
                    b.Pop();
                    break;
                case Item.Bread:
                    b.C(0xC9823A); b.RBox(V(0, 0, 0), V(0.34f, 0.17f, 0.2f), 0.085f, 3);
                    b.C(0xF2C67A); for (int i = -1; i <= 1; i++) { b.Push(V(i * 0.085f, 0.075f, 0), V(0, 25, 0)); b.RBox(V(0, 0, 0), V(0.03f, 0.03f, 0.16f), 0.012f, 1); b.Pop(); }
                    break;
                case Item.Peach:
                {
                    int f = b.Count;
                    b.C(0xFF8FA0); b.Sphere(V(0, 0, 0), V(0.118f, 0.112f, 0.118f), 12, 8);
                    b.Grad(f, -0.05f, 0.16f, MeshB.H(0xFFC56B));
                    b.C(0x7A4A24); b.Cyl(V(0, 0.09f, 0), 0.011f, 0.009f, 0.05f, 5, true);
                    b.Push(V(0.01f, 0.12f, 0), V(0, 0, -55)); b.C(0x4CAC43); b.Sphere(V(0, 0.045f, 0), V(0.008f, 0.055f, 0.03f), 5, 5); b.Pop();
                    break;
                }
                case Item.Cookie:
                    b.C(0xD9A05B); b.Cyl(V(0, -0.02f, 0), 0.15f, 0.14f, 0.045f, 14, true, true);
                    b.C(0x5A3A22); for (int i = 0; i < 6; i++) { float a = i * 1.047f + 0.4f, r = i % 2 == 0 ? 0.085f : 0.04f; b.Sphere(V(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r), V(0.024f, 0.016f, 0.024f), 6, 4); }
                    break;
                case Item.Cake:
                    b.C(0xF7E3C0); b.Cyl(V(0, -0.1f, 0), 0.16f, 0.16f, 0.13f, 14, true, true);
                    b.C(0x7A4A2A); b.Cyl(V(0, 0.03f, 0), 0.165f, 0.165f, 0.035f, 14, true);
                    b.C(0xFFFFFF); for (int i = 0; i < 6; i++) { float a = i * 1.047f; b.Sphere(V(Mathf.Cos(a) * 0.115f, 0.075f, Mathf.Sin(a) * 0.115f), 0.03f, 6, 4); }
                    b.C(0xF2304A); b.Sphere(V(0, 0.095f, 0), 0.04f, 7, 5);
                    break;
                case Item.Cocoa:
                {
                    b.Push(V(0, 0, 0), V(0, 0, 65));
                    int f = b.Count;
                    b.C(0xB5652A); b.Sphere(V(0, 0, 0), V(0.085f, 0.17f, 0.085f), 10, 8);
                    b.Grad(f, -0.1f, 0.2f, MeshB.H(0xE0962E));
                    b.C(0x8A4A1C); for (int i = 0; i < 5; i++) { float a = i * 1.2566f; b.Sphere(V(Mathf.Cos(a) * 0.075f, 0, Mathf.Sin(a) * 0.075f), V(0.016f, 0.16f, 0.016f), 5, 6); }
                    b.Pop();
                    break;
                }
                case Item.Watermelon:
                    b.C(0x2F9A4A); b.Sphere(V(0, 0, 0), V(0.17f, 0.125f, 0.135f), 12, 8);
                    b.C(0x1F6F38); for (int i = 0; i < 6; i++) b.Sphere(V((i - 2.5f) * 0.056f, 0, 0), V(0.014f, 0.127f, 0.133f), 6, 6);
                    break;
                case Item.Grape:
                    for (int i = 0; i < 10; i++)
                    {
                        int row = i < 4 ? 0 : i < 7 ? 1 : i < 9 ? 2 : 3;
                        float off = row == 0 ? (i - 1.5f) : row == 1 ? (i - 5f) : row == 2 ? (i - 7.5f) : 0;
                        b.C(i % 2 == 0 ? 0x7B3FD6u : 0x9457E8u);
                        b.Sphere(V(off * 0.075f, 0.08f - row * 0.075f, (i % 2) * 0.05f - 0.025f), 0.055f, 7, 5);
                    }
                    b.C(0x7A4A24); b.Cyl(V(0, 0.11f, 0), 0.012f, 0.01f, 0.07f, 5, true);
                    b.Push(V(0.02f, 0.15f, 0), V(0, 0, -60)); b.C(0x4CAC43); b.Sphere(V(0, 0.05f, 0), V(0.008f, 0.06f, 0.04f), 5, 5); b.Pop();
                    break;
                case Item.Chili:
                    b.Push(V(0, 0, 0), V(0, 0, 70));
                    b.C(0xE8281E); b.Cyl(V(0, -0.17f, 0), 0.008f, 0.06f, 0.3f, 8, false);
                    b.Sphere(V(0, 0.13f, 0), V(0.06f, 0.035f, 0.06f), 8, 4);
                    b.C(0x3F9A3C); b.Cyl(V(0, 0.14f, 0), 0.045f, 0.012f, 0.05f, 6, true); b.Cyl(V(0, 0.19f, 0), 0.012f, 0.01f, 0.05f, 5, true);
                    b.Pop();
                    break;
                case Item.Potato:
                    b.C(0xDDB878); b.Sphere(V(0, 0, 0), V(0.15f, 0.105f, 0.115f), 12, 8);
                    b.C(0xA8834A); for (int i = 0; i < 5; i++) { float a = i * 1.3f; b.Sphere(V(Mathf.Cos(a) * 0.09f, 0.07f + (i % 2) * 0.02f, Mathf.Sin(a) * 0.07f), 0.014f, 5, 4); }
                    break;
                case Item.Apple: Round(b, 0xE8383C, 0xFFC53D, V(0.12f, 0.108f, 0.12f)); break;
                case Item.Plum: Round(b, 0x7B3FA8, 0x9A5FD0, V(0.1f, 0.115f, 0.1f)); break;
                case Item.Lemon:
                    Round(b, 0xFFE04A, 0xFFF08A, V(0.135f, 0.1f, 0.1f), false);
                    b.C(0xFFE04A); for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.13f, 0, 0), 0.03f, 6, 4);
                    break;
                case Item.Pear:
                {
                    int f = b.Count;
                    b.C(0xC9D84A); b.Sphere(V(0, -0.03f, 0), V(0.11f, 0.1f, 0.11f), 12, 8);
                    b.Sphere(V(0, 0.07f, 0), V(0.07f, 0.09f, 0.07f), 10, 7);
                    b.Grad(f, -0.05f, 0.2f, MeshB.H(0xE8E06A));
                    b.C(0x7A4A24); b.Cyl(V(0, 0.15f, 0), 0.011f, 0.009f, 0.05f, 5, true);
                    break;
                }
                case Item.Blueberry:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.047f, rr = i == 0 ? 0f : 0.075f;
                        b.C(i % 2 == 0 ? 0x4A5FD6u : 0x5F78E8u); b.Sphere(V(Mathf.Cos(a) * rr, i == 0 ? 0.05f : 0f, Mathf.Sin(a) * rr), 0.06f, 8, 6);
                    }
                    b.C(0x4CAC43); b.Sphere(V(0, 0.12f, 0), V(0.05f, 0.012f, 0.03f), 6, 4);
                    break;
                case Item.Fig:
                {
                    int f = b.Count;
                    b.C(0x6E3A7A); b.Sphere(V(0, -0.02f, 0), V(0.11f, 0.105f, 0.11f), 12, 8);
                    b.Cyl(V(0, 0.04f, 0), 0.075f, 0.02f, 0.11f, 10, false);
                    b.Grad(f, -0.02f, 0.18f, MeshB.H(0x9AB85A));
                    break;
                }
                case Item.Cherry:
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        b.C(0xD9142B); b.Sphere(V(sx * 0.075f, -0.05f, 0), 0.075f, 10, 7);
                        b.C(0x4CAC43); b.Capsule(V(sx * 0.075f, 0.01f, 0), V(0, 0.16f, 0), 0.01f, 0.01f, 4, 1);
                    }
                    b.C(0x4CAC43); b.Push(V(0.01f, 0.16f, 0), V(0, 0, -60)); b.Sphere(V(0, 0.045f, 0), V(0.008f, 0.055f, 0.03f), 5, 5); b.Pop();
                    break;
                case Item.Banana:
                    for (int k = 0; k < 3; k++)
                    {
                        b.Push(V(0, 0, (k - 1) * 0.055f), V(0, 0, 0));
                        Vector3 prev = Vector3.zero;
                        for (int i = 0; i <= 4; i++)
                        {
                            float a = (-50 + i * 25) * Mathf.Deg2Rad;
                            Vector3 q = V(Mathf.Sin(a) * 0.19f, -Mathf.Cos(a) * 0.19f + 0.14f, 0);
                            if (i > 0) { b.C(k == 1 ? 0xFFE04Au : 0xF7D23Au); b.Capsule(prev, q, 0.036f, 0.036f, 6, 2); }
                            prev = q;
                        }
                        b.Pop();
                    }
                    b.C(0x7A5A24); b.Sphere(V(0.15f, 0.04f, 0), 0.03f, 5, 4);
                    break;
                case Item.Pomegranate:
                    Round(b, 0xD92B3A, 0xF06A4A, V(0.125f, 0.118f, 0.125f), false);
                    b.C(0xB81F2E); b.Cyl(V(0, 0.1f, 0), 0.03f, 0.05f, 0.05f, 6, false);
                    break;
                case Item.DragonFruit:
                    b.C(0xF0469A); b.Sphere(V(0, 0, 0), V(0.105f, 0.14f, 0.105f), 12, 8);
                    b.C(0x6FD06A);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 0.785f, y = -0.06f + (i % 3) * 0.06f;
                        b.Push(V(Mathf.Cos(a) * 0.09f, y, Mathf.Sin(a) * 0.09f), V(Mathf.Sin(a) * 50, 0, -Mathf.Cos(a) * 50));
                        b.Cyl(V(0, 0, 0), 0.03f, 0f, 0.08f, 4, false); b.Pop();
                    }
                    b.Cyl(V(0, 0.12f, 0), 0.04f, 0f, 0.09f, 5, false);
                    break;
                case Item.GooseEgg:
                    b.C(0xFFFFFF); b.Sphere(V(0, 0, 0), V(0.115f, 0.15f, 0.115f), 12, 8);
                    break;
                case Item.Salmon:
                    b.Push(Matrix4x4.Scale(V(1.35f, 1.35f, 1.35f))); FishMesh(b, 0xFF8F7A, 0xE0604A); b.Pop();
                    break;
                case Item.Honey:
                    b.C(0xF2A81F); b.Cyl(V(0, -0.11f, 0), 0.105f, 0.115f, 0.19f, 12, true, true);
                    b.C(0xFFD24A); b.Cyl(V(0, -0.06f, 0), 0.118f, 0.118f, 0.07f, 12, false);
                    b.C(0xF8F4EC); b.Cyl(V(0, 0.08f, 0), 0.115f, 0.115f, 0.045f, 12, true);
                    b.C(0xE8383C); b.Torus(V(0, 0.075f, 0), 0.118f, 0.012f, 12, 4);
                    break;
                case Item.GrapeJuice: Bottle(b, 0x8E4FE0, 0xFFC928); break;
                case Item.MelonJuice: Bottle(b, 0xFF6B7F, 0x2F9A4A); break;
                default: Bottle(b, 0xE8281E, 0x3F9A3C); break;      // hot sauce
            }
        });
    }
}
