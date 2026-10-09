using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== harbour and mines

    /// <summary>A pier of planks running from the shore (the origin) out to sea towards -Z, with a lamp at its end.</summary>
    public static Mesh Dock(float len)
    {
        return Get("dock" + len, b =>
        {
            int n = Mathf.RoundToInt(len / 0.36f);
            for (int i = 0; i < n; i++) { b.C(i % 2 == 0 ? 0xD9A866u : 0xC9955Au); b.RBox(V(0, 0.05f, -(0.18f + i * 0.36f)), V(1.8f, 0.09f, 0.33f), 0.03f, 1); }
            b.C(0x8A5A34);
            for (int sx = -1; sx <= 1; sx += 2)
                for (float z = 0.3f; z < len + 0.1f; z += 1.3f) { b.Cyl(V(sx * 0.84f, -0.9f, -z), 0.08f, 0.08f, 1.4f, 7, true); b.C(0x6E4526); b.Cyl(V(sx * 0.84f, 0.5f, -z), 0.1f, 0.1f, 0.05f, 7, true); b.C(0x8A5A34); }
            b.C(0xFAEBC8);
            for (int sx = -1; sx <= 1; sx += 2) b.Capsule(V(sx * 0.84f, 0.36f, -0.3f), V(sx * 0.84f, 0.36f, -(len - 0.2f)), 0.028f, 0.028f, 5, 1);
            // lamp post at the far end
            b.C(0x4A4F5C); b.Cyl(V(0.84f, 0.5f, -(len - 0.1f)), 0.035f, 0.03f, 1.0f, 6, true);
            b.C(0xFFE08A); b.Sphere(V(0.84f, 1.58f, -(len - 0.1f)), 0.1f, 8, 6);
            b.C(0x4A4F5C); b.Cyl(V(0.84f, 1.66f, -(len - 0.1f)), 0.13f, 0.02f, 0.09f, 8, false);
        });
    }

    /// <summary>The cargo ship, bow towards +X, its waterline at the origin. The fore deck is left free for the crates.</summary>
    public static Mesh Ship => Get("ship", b =>
    {
        // hull: red below, a white band, a rounded bow
        b.C(0xD9472B); b.RBox(V(-0.25f, 0.2f, 0), V(3.8f, 0.9f, 1.6f), 0.28f, 3);
        b.Sphere(V(1.55f, 0.2f, 0), V(1.0f, 0.46f, 0.8f), 12, 8);
        b.C(0xFFFFFF); b.RBox(V(-0.25f, 0.6f, 0), V(3.86f, 0.2f, 1.66f), 0.07f, 1);
        b.Sphere(V(1.55f, 0.6f, 0), V(1.03f, 0.1f, 0.83f), 12, 5);
        b.C(0xE9D2A0); b.RBox(V(-0.2f, 0.71f, 0), V(3.6f, 0.06f, 1.44f), 0.03f, 1);
        b.Sphere(V(1.5f, 0.71f, 0), V(0.92f, 0.03f, 0.72f), 12, 4);
        b.C(0x2F2A36); for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) b.Sphere(V(-1.6f + i * 0.9f, 0.3f, s * 0.8f), V(0.09f, 0.09f, 0.03f), 8, 5);
        // cabin at the stern, with a funnel
        b.C(0xFFFFFF); b.RBox(V(-1.35f, 1.2f, 0), V(1.2f, 0.92f, 1.1f), 0.08f, 2);
        b.C(0x6EC4F0);
        b.RBox(V(-1.35f, 1.32f, -0.56f), V(0.9f, 0.3f, 0.04f), 0.03f, 1); b.RBox(V(-1.35f, 1.32f, 0.56f), V(0.9f, 0.3f, 0.04f), 0.03f, 1);
        b.RBox(V(-0.74f, 1.32f, 0), V(0.04f, 0.3f, 0.8f), 0.03f, 1);
        b.C(0xE8552B); b.RBox(V(-1.35f, 1.72f, 0), V(1.36f, 0.1f, 1.24f), 0.04f, 1);
        b.C(0x2F2A36); b.Cyl(V(-1.5f, 1.76f, 0), 0.2f, 0.18f, 0.62f, 10, true);
        b.C(0xE8552B); b.Cyl(V(-1.5f, 2.08f, 0), 0.205f, 0.2f, 0.14f, 10, false);
        // rail along the fore deck, a little mast with a flag
        b.C(0xFFFFFF);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Capsule(V(-0.6f, 0.98f, s * 0.7f), V(1.5f, 0.98f, s * 0.7f), 0.022f, 0.022f, 5, 1);
            for (int i = 0; i < 4; i++) b.Cyl(V(-0.6f + i * 0.7f, 0.72f, s * 0.7f), 0.02f, 0.02f, 0.26f, 5, false);
        }
        b.C(0x8A5A34); b.Cyl(V(2.0f, 0.72f, 0), 0.03f, 0.02f, 0.9f, 6, true);
        b.Push(V(2.0f, 1.36f, 0)); b.C(0xFFC928); b.Prism(new[] { new Vector2(0, 0), new Vector2(0.36f, 0.12f), new Vector2(0, 0.24f) }, 0.02f); b.Pop();
        b.Shade(0, -0.3f, 0.6f, 0.85f);
    });

    /// <summary>A wooden crate, as stowed on the ship's deck.</summary>
    public static Mesh CargoCrate => Get("cargocrate", b =>
    {
        b.C(0xC9955A); b.RBox(V(0, 0.2f, 0), V(0.46f, 0.4f, 0.46f), 0.03f, 1);
        b.C(0x8A5A34);
        for (int s = -1; s <= 1; s += 2)
        {
            b.RBox(V(s * 0.21f, 0.2f, 0), V(0.05f, 0.42f, 0.48f), 0.01f, 1);
            b.RBox(V(0, 0.2f, s * 0.21f), V(0.48f, 0.42f, 0.05f), 0.01f, 1);
        }
        b.RBox(V(0, 0.405f, 0), V(0.48f, 0.03f, 0.1f), 0.01f, 1);
    });

    /// <summary>A pointed crystal standing on the ground at p, leaning by tilt.</summary>
    static void Crystal(MeshB b, Vector3 p, float h, float r, Vector3 tilt, uint col, uint tip)
    {
        b.Push(p, tilt);
        int f = b.Count;
        b.C(col); b.Cyl(V(0, 0, 0), r, r * 0.82f, h * 0.7f, 6, false, false, false);
        b.Cyl(V(0, h * 0.7f, 0), r * 0.82f, 0f, h * 0.3f, 6, false, false, false);
        b.Grad(f, p.y, p.y + h, MeshB.H(tip));
        b.Pop();
    }

    /// <summary>What a mine holds, showing in the rock around it: emerald crystals (kind 0) or gold nuggets (kind 1).</summary>
    static void Ore(MeshB b, int kind, Vector3 p, float size, int seed)
    {
        if (kind == 0) Crystal(b, p, 0.42f * size, 0.1f * size, V((seed * 37) % 50 - 25, seed * 61, (seed * 53) % 50 - 25), 0x1FBF7A, 0x8DF5C4);
        else { b.C(seed % 2 == 0 ? 0xFFC928u : 0xFFD95Au); b.Sphere(p + V(0, 0.05f * size, 0), (0.1f + (seed % 3) * 0.02f) * size, 6, 4); }
    }

    /// <summary>The mouth of a mine in a rocky hill (front towards -Z): kind 0 the emerald mine, 1 the gold mine.
    /// Every level shows more of what it holds; the second adds lanterns and the third a gilded lintel and flags.</summary>
    public static Mesh MineEntrance(int kind, int lvl)
    {
        return Get("mine" + kind + "_" + lvl, b =>
        {
            b.C(kind == 0 ? 0xA9A59Au : 0x9A9488u); b.Blob(V(0, 0.55f, 0.35f), V(1.55f, 1.25f + lvl * 0.08f, 1.0f), 0.13f, 1.5f, 3.1f + kind * 4f, 2, true, -0.5f);
            b.C(kind == 0 ? 0x8E8A80u : 0x827C70u); b.Blob(V(-1.1f, 0.2f, -0.1f), V(0.6f, 0.55f, 0.5f), 0.14f, 1.8f, 7.7f, 1, true, -0.2f);
            b.Blob(V(1.15f, 0.15f, 0.0f), V(0.5f, 0.45f, 0.45f), 0.14f, 1.8f, 9.2f, 1, true, -0.15f);
            // the tunnel and its timbers
            b.C(0x231F2A); b.RBox(V(0, 0.55f, -0.5f), V(0.86f, 1.1f, 0.5f), 0.05f, 1);
            b.C(0x8A5A34);
            for (int s = -1; s <= 1; s += 2) b.RBox(V(s * 0.5f, 0.58f, -0.76f), V(0.16f, 1.16f, 0.16f), 0.03f, 1);
            b.C(lvl >= 2 ? 0xFFC928u : 0x8A5A34u); b.RBox(V(0, 1.2f, -0.76f), V(1.36f, 0.18f, 0.18f), 0.03f, 1);
            b.C(0x6E4526); for (int s = -1; s <= 1; s += 2) { b.Push(V(s * 0.36f, 1.0f, -0.77f), V(0, 0, s * 45)); b.RBox(V(0, 0, 0), V(0.08f, 0.42f, 0.08f), 0.02f, 1); b.Pop(); }
            // what it holds shows in the rock: more with every level
            int n = 5 + lvl * 4;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f + kind, up = 0.55f + (i % 4) * 0.28f, out_ = 1.45f - up * 0.42f;
                float x = Mathf.Cos(a) * out_; if (Mathf.Abs(x) < 0.75f) x = Mathf.Sign(x == 0 ? 1 : x) * (0.8f + (i % 3) * 0.2f);
                Ore(b, kind, V(x, up, -0.35f + Mathf.Abs(Mathf.Sin(a)) * 0.3f), 1f + (i % 3) * 0.25f + lvl * 0.12f, i + 1);
            }
            Ore(b, kind, V(0, 1.75f + lvl * 0.08f, 0.2f), 1.5f + lvl * 0.35f, 4);
            // a lantern over the entrance (two more from the second level), rails running out
            for (int k = lvl >= 1 ? -1 : 0; k <= (lvl >= 1 ? 1 : 0); k++)
            {
                b.C(0x4A4F5C); b.Cyl(V(k * 0.5f, 1.3f, -0.9f), 0.02f, 0.02f, 0.14f, 4, false);
                b.C(0xFFE08A); b.Sphere(V(k * 0.5f, 1.24f, -0.9f), 0.08f, 8, 6);
            }
            if (lvl >= 2)
            {
                uint[] flags = { 0xFF5A6E, 0xFFFFFF, kind == 0 ? 0x1FBF7Au : 0xFFC928u, 0x4AA8F5 };
                for (int i = 0; i < 7; i++) { b.C(flags[i % 4]); b.Push(V(-0.6f + i * 0.2f, 1.1f, -0.87f), V(0, 0, 180)); b.Cyl(V(0, 0, 0), 0.07f, 0f, 0.15f, 3, false, false, false); b.Pop(); }
            }
            b.C(0x5A5F6B); for (int s = -1; s <= 1; s += 2) b.RBox(V(s * 0.2f, 0.03f, -1.5f), V(0.05f, 0.05f, 1.6f), 0.01f, 1);
            b.C(0x8A5A34); for (int i = 0; i < 5; i++) b.RBox(V(0, 0.015f, -0.85f - i * 0.36f), V(0.6f, 0.03f, 0.1f), 0.01f, 1);
            b.Shade(0, 0, 0.5f, 0.84f);
        });
    }

    /// <summary>A cluster of crystals or nuggets on a stone, to stand around a mine.</summary>
    public static Mesh Crystals(int kind, int seed)
    {
        return Get("crystals" + kind + "_" + seed, b =>
        {
            b.C(0x8E8A80); b.Blob(V(0, 0.1f, 0), V(0.36f, 0.2f, 0.32f), 0.16f, 1.7f, seed * 2.3f, 1, true, -0.08f);
            for (int i = 0; i < 4; i++) { float a = i * 1.57f + seed; Ore(b, kind, V(Mathf.Cos(a) * 0.16f, 0.14f, Mathf.Sin(a) * 0.14f), 0.8f + (i % 2) * 0.35f, i + seed); }
        });
    }

    /// <summary>The cart on the mine's rails, heaped with what the mine brings out.</summary>
    public static Mesh MineCart(int kind)
    {
        return Get("minecart" + kind, b =>
        {
            b.C(0x5A5F6B); b.RBox(V(0, 0.34f, 0), V(1.1f, 0.42f, 0.74f), 0.05f, 1);
            b.C(0x7C828F); b.RBox(V(0, 0.55f, -0.37f), V(1.14f, 0.07f, 0.05f), 0.02f, 1); b.RBox(V(0, 0.55f, 0.37f), V(1.14f, 0.07f, 0.05f), 0.02f, 1);
            b.C(0x2F2A36);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) { b.Push(V(sx * 0.36f, 0.14f, sz * 0.36f), V(90, 0, 0)); b.Cyl(V(0, -0.03f, 0), 0.14f, 0.14f, 0.06f, 10, true, true); b.Pop(); }
            b.C(0x6E6A62); b.Blob(V(0, 0.56f, 0), V(0.46f, 0.14f, 0.28f), 0.14f, 2f, 1.9f, 1, true, -0.04f);
            for (int i = 0; i < 6; i++) Ore(b, kind, V((i % 3 - 1) * 0.28f, 0.6f, (i / 3 - 0.5f) * 0.26f), 0.8f, i + 2);
        });
    }

    /// <summary>A padlock, shown over something that has not been bought yet (its face towards -Z).</summary>
    public static Mesh Padlock => Get("padlock", b =>
    {
        b.C(0xB9C2CE); b.Push(V(0, 0.15f, 0), V(90, 0, 0)); b.Torus(V(0, 0, 0), 0.17f, 0.05f, 16, 6); b.Pop();
        b.C(0xFFC928); b.RBox(V(0, -0.1f, 0), V(0.54f, 0.44f, 0.22f), 0.08f, 2);
        b.C(0xE8A21C); b.RBox(V(0, -0.1f, -0.115f), V(0.42f, 0.32f, 0.02f), 0.06f, 1);
        b.C(0x3A2A22); b.Sphere(V(0, -0.06f, -0.13f), V(0.055f, 0.055f, 0.02f), 8, 5); b.RBox(V(0, -0.15f, -0.13f), V(0.04f, 0.12f, 0.02f), 0.01f, 1);
    });

    public static Mesh Pickaxe => Get("pickaxe", b =>
    {
        b.C(0x9A6235); b.Cyl(V(0, -0.38f, 0), 0.035f, 0.03f, 0.76f, 6, true, true);
        b.C(0x7C828F);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Push(V(0, 0.36f, 0), V(0, 0, s * -72)); b.Cyl(V(0, 0, 0), 0.06f, 0.012f, 0.4f, 6, false); b.Pop();
        }
        b.C(0x5A5F6B); b.RBox(V(0, 0.36f, 0), V(0.14f, 0.12f, 0.1f), 0.02f, 1);
    });

    static void StoneItem(MeshB b)
    {
        b.C(0xB9B5AA); b.Blob(V(0, 0, 0), V(0.16f, 0.12f, 0.14f), 0.2f, 1.9f, 2.4f, 1, true);
        b.C(0xD6D2C8); b.Blob(V(0.07f, 0.07f, -0.04f), V(0.08f, 0.07f, 0.08f), 0.2f, 1.9f, 6.1f, 1, true);
    }

    static void GoldOreItem(MeshB b)
    {
        b.C(0x86817A); b.Blob(V(0, -0.01f, 0), V(0.15f, 0.12f, 0.14f), 0.2f, 1.9f, 3.9f, 1, true);
        b.C(0xFFC928);
        for (int i = 0; i < 5; i++) { float a = i * 1.2566f; b.Sphere(V(Mathf.Cos(a) * 0.09f, 0.05f + (i % 2) * 0.05f, Mathf.Sin(a) * 0.09f), 0.045f + (i % 2) * 0.015f, 6, 4); }
        b.C(0xFFE25A); b.Sphere(V(0, 0.12f, 0), 0.05f, 6, 4);
    }
}
