using System;
using System.Collections.Generic;
using UnityEngine;

public enum Item { Carrot, Strawberry, Cotton, Lavender, Pineapple, Orange, Coconut, Egg, DuckEgg, Milk, Fish, GoldFish, Wheat, Bread, Peach, Cookie, Cake, Cocoa, Watermelon, Grape, Chili, Potato,
    Apple, Plum, Pear, Blueberry, Fig, Cherry, Banana, Lemon, Pomegranate, DragonFruit, GooseEgg, Salmon, Honey, GrapeJuice, MelonJuice, HotSauce }

/// <summary>Every 3D model in the game, generated from code and cached as meshes.</summary>
public static class Models
{
    static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    public static void Reset() { cache.Clear(); }

    public static Mesh Get(string key, Action<MeshB> build)
    {
        Mesh mesh;
        if (!cache.TryGetValue(key, out mesh))
        {
            var b = new MeshB();
            build(b);
            mesh = b.ToMesh(key);
            cache[key] = mesh;
        }
        return mesh;
    }

    public static GameObject Make(string name, Mesh mesh, Material mat, Transform parent = null, bool shadows = true)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = true;
        return go;
    }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

    // ================================================================== currencies
    /// <summary>Gold coin with a raised star on both faces.</summary>
    public static Mesh Coin => Get("coin", b =>
    {
        b.C(0xE89A12); b.Cyl(V(0, -0.035f, 0), 0.175f, 0.175f, 0.07f, 24, true, true);
        b.C(0xFFCB3A); b.Cyl(V(0, 0.035f, 0), 0.145f, 0.145f, 0.008f, 24, true, false);
        for (int side = 0; side < 2; side++)
        {
            b.Push(V(0, 0, 0), V(side * 180, 0, 0));
            if (side == 1) { b.C(0xFFCB3A); b.Cyl(V(0, 0.035f, 0), 0.145f, 0.145f, 0.008f, 24, true, false); }
            b.C(0xFFF0A8);
            b.Cyl(V(0, 0.043f, 0), 0.05f, 0.045f, 0.012f, 5, true, false, false);
            for (int i = 0; i < 5; i++)
            {
                b.Push(V(0, 0.049f, 0), V(0, i * 72f + 36f, 0));
                b.Push(V(0.04f, 0, 0), V(0, 0, -90));
                b.Cyl(V(0, 0, 0), 0.03f, 0f, 0.07f, 3, false, false, false);
                b.Pop(); b.Pop();
            }
            b.Pop();
        }
    });

    /// <summary>Emerald (the premium currency): an eight-sided cut stone.</summary>
    public static Mesh Gem => Get("gem", b =>
    {
        b.C(0x7CF2B0); b.Cyl(V(0, 0.0f, 0), 0.165f, 0.105f, 0.07f, 8, true, false, false);
        b.C(0x2FD27F); b.Cyl(V(0, -0.03f, 0), 0.165f, 0.165f, 0.03f, 8, false, false, false);
        b.C(0x14A85F); b.Push(V(0, -0.03f, 0), V(180, 0, 0)); b.Cyl(V(0, 0, 0), 0.165f, 0f, 0.16f, 8, false, false, false); b.Pop();
    });

    /// <summary>"Land" currency: a little field sign (a staked board showing a tilled plot).</summary>
    public static Mesh Block => Get("block", b =>
    {
        b.C(0x9A6235); b.RBox(V(0, -0.1f, 0), V(0.05f, 0.24f, 0.05f), 0.015f, 1);
        b.C(0xC98A50); b.RBox(V(0, 0.07f, 0), V(0.36f, 0.26f, 0.06f), 0.03f, 2);
        b.C(0x7ED957); b.RBox(V(0, 0.07f, -0.032f), V(0.29f, 0.19f, 0.02f), 0.02f, 1);
        b.C(0xB9783F); for (int k = -1; k <= 1; k++) b.Box(V(k * 0.085f, 0.07f, -0.045f), V(0.045f, 0.15f, 0.01f));
        b.C(0x7ED957); b.RBox(V(0, 0.07f, 0.032f), V(0.29f, 0.19f, 0.02f), 0.02f, 1);
    });

    // ================================================================== crops
    /// <summary>Everything that grows in a hand-worked field, in unlock order. Workers, crop levels and names follow this list.</summary>
    public static readonly Item[] CropItems = { Item.Carrot, Item.Strawberry, Item.Cotton, Item.Lavender, Item.Pineapple, Item.Watermelon, Item.Grape, Item.Chili, Item.Potato };
    public static int CropIndex(Item it) { return System.Array.IndexOf(CropItems, it); }
    // Carrot, Strawberry, Cotton, Lavender, Pineapple | Orange, Coconut, Egg, DuckEgg, Milk, Fish, GoldFish
    public static readonly float[] GrowTime = { 2f, 2f, 2f, 2f, 2f, 2f, 2f, 2f, 2f };   // by CropIndex
    public static readonly int[] Price = { 2, 5, 20, 16, 30, 30, 70, 9, 16, 36, 16, 90, 0, 40, 45, 70, 150, 22, 34, 40, 46, 8,
        30, 36, 40, 50, 46, 54, 62, 42, 66, 80, 24, 28, 22, 110, 95, 125 };
    public static readonly int ItemCount = System.Enum.GetValues(typeof(Item)).Length;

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

    public const int HatCount = 12;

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
