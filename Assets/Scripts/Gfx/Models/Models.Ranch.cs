using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== the animal island: fences, the big market, the fountain

    /// <summary>A run of ranch fence from a to b: square posts with caps and three plank rails.</summary>
    static void RanchRun(MeshB b, Vector3 from, Vector3 to, float h)
    {
        float len = Vector3.Distance(from, to);
        if (len < 0.05f) return;
        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.0f) + 1);
        Vector3 dir = (to - from) / len; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        for (int i = 0; i < posts; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, i / (float)(posts - 1));
            b.C(0x9A6235); b.RBox(p + V(0, h * 0.5f, 0), V(0.15f, h, 0.15f), 0.03f, 1);
            b.C(0x6E4526); b.RBox(p + V(0, h + 0.03f, 0), V(0.2f, 0.07f, 0.2f), 0.02f, 1);
        }
        b.Push((from + to) * 0.5f, V(0, yaw, 0));
        b.C(0xF2E3C2);
        for (int k = 0; k < 3; k++) b.RBox(V(0, h * (0.26f + k * 0.29f), 0), V(0.06f, h * 0.15f, len), 0.02f, 1);
        b.Pop();
    }

    /// <summary>
    /// A paddock fence, w by d around the origin, h high, with its gateway in the middle of the north side (+Z):
    /// two tall posts carrying a beam and a hanging board. gate is how wide the way in is.
    /// </summary>
    public static Mesh RanchFence(float w, float d, float h, float gate)
    {
        return Get("ranch" + w + "_" + d + "_" + h + "_" + gate, b =>
        {
            float hx = w * 0.5f, hz = d * 0.5f, g = gate * 0.5f;
            RanchRun(b, V(-hx, 0, -hz), V(hx, 0, -hz), h);
            RanchRun(b, V(-hx, 0, -hz), V(-hx, 0, hz), h);
            RanchRun(b, V(hx, 0, -hz), V(hx, 0, hz), h);
            RanchRun(b, V(-hx, 0, hz), V(-g, 0, hz), h);
            RanchRun(b, V(g, 0, hz), V(hx, 0, hz), h);
            // the gateway
            float gh = h + 1.15f;
            for (int s = -1; s <= 1; s += 2)
            {
                b.C(0x8A5A34); b.RBox(V(s * g, gh * 0.5f, hz), V(0.2f, gh, 0.2f), 0.04f, 1);
                b.C(0x6E4526); b.RBox(V(s * g, gh + 0.04f, hz), V(0.28f, 0.09f, 0.28f), 0.03f, 1);
            }
            b.C(0x8A5A34); b.RBox(V(0, gh - 0.16f, hz), V(gate + 0.5f, 0.16f, 0.16f), 0.04f, 1);
            b.C(0xF2E3C2); b.RBox(V(0, gh - 0.5f, hz), V(Mathf.Min(1.1f, gate * 0.5f), 0.36f, 0.06f), 0.04f, 1);
            b.C(0x6E4526); for (int s = -1; s <= 1; s += 2) b.Cyl(V(s * Mathf.Min(0.4f, gate * 0.18f), gh - 0.34f, hz), 0.012f, 0.012f, 0.12f, 4, false);
            // corner posts stand a little taller, with a round top
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                { b.C(0x8A5A34); b.RBox(V(sx * hx, (h + 0.2f) * 0.5f, sz * hz), V(0.19f, h + 0.2f, 0.19f), 0.04f, 1); b.C(0x6E4526); b.Sphere(V(sx * hx, h + 0.26f, sz * hz), 0.1f, 8, 6); }
            b.Shade(0, 0, 0.4f, 0.84f);
        });
    }

    /// <summary>
    /// The big market of the animal island (front towards -Z): a long counter under a red and white awning, shelves
    /// of jars behind it, crates of produce at both ends, a board with a coin on the roof and flags on two masts.
    /// </summary>
    public static Mesh GrandStall => Get("grandstall", b =>
    {
        const float w = 3.6f;
        // platform, counter and its top
        b.C(0xD9B46A); b.RBox(V(0, 0.05f, 0.1f), V(w + 0.8f, 0.1f, 2.0f), 0.04f, 1);
        b.C(0xC98A50); b.RBox(V(0, 0.48f, 0.05f), V(w, 0.8f, 1.0f), 0.06f);
        b.C(0xA96F3C); for (int i = -1; i <= 1; i++) b.RBox(V(i * 1.12f, 0.48f, -0.46f), V(0.96f, 0.56f, 0.04f), 0.02f, 1);
        b.C(0xE6AE70); b.RBox(V(0, 0.92f, 0.0f), V(w + 0.2f, 0.09f, 1.26f), 0.035f);
        b.Shade(0, 0, 0.6f, 0.82f);
        // trays of goods on the counter
        uint[] goods = { 0xFFD23F, 0xF2304A, 0xF8F4EC, 0xF2B21C, 0x9457E8 };
        for (int i = 0; i < 5; i++)
        {
            b.Push(V(-1.4f + i * 0.7f, 1.08f, -0.14f), V(-20, 0, 0));
            b.C(0xF8F4EC); b.RBox(V(0, 0, 0), V(0.6f, 0.16f, 0.72f), 0.035f);
            b.C(0xD9CDBB); b.RBox(V(0, 0.05f, 0), V(0.5f, 0.08f, 0.62f), 0.02f, 1);
            b.C(goods[i]);
            for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++) b.Sphere(V(x * 0.15f, 0.12f, z * 0.19f), i == 2 ? V(0.06f, 0.075f, 0.06f) : V(0.075f, 0.075f, 0.075f), 7, 5);
            b.Pop();
        }
        // the back wall with two shelves of jars
        b.C(0xB7774A); b.RBox(V(0, 1.3f, 0.62f), V(w, 1.7f, 0.1f), 0.03f, 1);
        b.C(0x8A5A34); for (int k = 0; k < 2; k++) b.RBox(V(0, 1.35f + k * 0.5f, 0.5f), V(w - 0.3f, 0.06f, 0.26f), 0.02f, 1);
        uint[] jars = { 0xF2A81F, 0x8E4FE0, 0xFF6B7F, 0xFFC928, 0xF8F4EC };
        for (int k = 0; k < 2; k++) for (int i = 0; i < 9; i++) { b.C(jars[(i + k * 2) % 5]); b.Cyl(V(-1.44f + i * 0.36f, 1.38f + k * 0.5f, 0.48f), 0.09f, 0.08f, 0.2f, 8, true); }
        // posts and the striped awning with its scalloped edge
        b.C(0xF8F4EC);
        for (int sx = -1; sx <= 1; sx += 2) { b.Cyl(V(sx * (w * 0.5f + 0.05f), 0.1f, -0.62f), 0.06f, 0.06f, 2.0f, 8, true); b.Cyl(V(sx * (w * 0.5f + 0.05f), 0.1f, 0.62f), 0.06f, 0.06f, 2.5f, 8, true); }
        b.Push(V(0, 2.42f, 0), V(-16, 0, 0));
        const int n = 9; float sw = (w + 0.7f) / n;
        for (int i = 0; i < n; i++)
        {
            float x = -(w + 0.7f) * 0.5f + (i + 0.5f) * sw;
            b.C(i % 2 == 0 ? 0xE8383Cu : 0xFFFFFFu);
            b.RBox(V(x, 0, 0), V(sw + 0.004f, 0.08f, 1.9f), 0.03f, 1);
            b.Sphere(V(x, -0.08f, -0.95f), V(sw * 0.5f, 0.16f, 0.05f), 8, 5);
        }
        b.Pop();
        // the roof board: a gold coin between two scrolls
        b.C(0x8A5A34); b.RBox(V(0, 3.05f, 0.5f), V(1.9f, 0.7f, 0.1f), 0.08f, 2);
        b.C(0xF2E3C2); b.RBox(V(0, 3.05f, 0.44f), V(1.7f, 0.52f, 0.04f), 0.06f, 1);
        b.Push(V(0, 3.05f, 0.4f), V(90, 0, 0)); b.C(0xFFC928); b.Cyl(V(0, 0, 0), 0.24f, 0.24f, 0.06f, 16, true, true); b.C(0xE8A21C); b.Torus(V(0, 0.03f, 0), 0.2f, 0.025f, 16, 4); b.Pop();
        for (int sx = -1; sx <= 1; sx += 2) { b.C(0x8A5A34); b.Cyl(V(sx * 0.7f, 2.6f, 0.5f), 0.04f, 0.04f, 0.2f, 6, false); }
        // masts with pennants at both ends
        uint[] flags = { 0xFF5A6E, 0x2FB5A8, 0xFFFFFF, 0x4AA8F5, 0xFFC928 };
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.C(0xF8F4EC); b.Cyl(V(sx * (w * 0.5f + 0.45f), 0.1f, 0.4f), 0.045f, 0.035f, 3.3f, 7, true);
            b.C(0xFFC928); b.Sphere(V(sx * (w * 0.5f + 0.45f), 3.44f, 0.4f), 0.07f, 8, 6);
            b.Push(V(sx * (w * 0.5f + 0.45f), 3.05f, 0.4f), V(0, sx > 0 ? 0 : 180, 0)); b.C(sx > 0 ? 0xE8383Cu : 0x4AA8F5u); b.Prism(new[] { new Vector2(0, 0), new Vector2(0.5f, 0.14f), new Vector2(0, 0.3f) }, 0.02f); b.Pop();
        }
        // a string of little flags under the awning's edge
        for (int i = 0; i < 13; i++) { b.C(flags[i % 5]); b.Push(V(-1.8f + i * 0.3f, 2.02f, -0.98f), V(0, 0, 180)); b.Cyl(V(0, 0, 0), 0.08f, 0f, 0.18f, 3, false, false, false); b.Pop(); }
        // crates of produce and a barrel at the ends
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.C(0xC9955A); b.RBox(V(sx * 2.25f, 0.3f, -0.5f), V(0.6f, 0.4f, 0.6f), 0.03f, 1);
            b.C(0x8A5A34); b.RBox(V(sx * 2.25f, 0.3f, -0.81f), V(0.62f, 0.08f, 0.03f), 0.01f, 1);
            b.C(sx < 0 ? 0xF2304Au : 0xFFD23Fu); for (int k = 0; k < 5; k++) b.Sphere(V(sx * 2.25f + (k % 3 - 1) * 0.17f, 0.56f + (k / 3) * 0.06f, -0.5f + (k % 2 - 0.5f) * 0.22f), 0.1f, 7, 5);
        }
    });

    /// <summary>The fountain in the middle of the animal island's square: a round stone basin, a column and a bowl.</summary>
    public static Mesh Fountain => Get("fountain", b =>
    {
        b.C(0xD9D2C2); b.Cyl(V(0, 0, 0), 1.25f, 1.2f, 0.12f, 20, true);
        b.C(0xC2BBAA); b.Cyl(V(0, 0.12f, 0), 1.08f, 1.04f, 0.34f, 20, false); b.Torus(V(0, 0.46f, 0), 1.0f, 0.09f, 20, 6);
        b.C(0x5CC8F5); b.Cyl(V(0, 0.2f, 0), 0.94f, 0.94f, 0.2f, 20, true);
        b.C(0xD9D2C2); b.Cyl(V(0, 0.3f, 0), 0.2f, 0.14f, 0.9f, 10, false);
        b.C(0xC2BBAA); b.Cyl(V(0, 1.14f, 0), 0.14f, 0.5f, 0.14f, 14, false); b.Torus(V(0, 1.28f, 0), 0.46f, 0.05f, 14, 5);
        b.C(0x5CC8F5); b.Cyl(V(0, 1.22f, 0), 0.42f, 0.42f, 0.06f, 14, true);
        b.C(0xD9D2C2); b.Cyl(V(0, 1.26f, 0), 0.08f, 0.06f, 0.34f, 8, false);
        b.C(0xBFEAFB); b.Sphere(V(0, 1.68f, 0), V(0.13f, 0.16f, 0.13f), 8, 6);
        for (int i = 0; i < 6; i++) { float a = i * 1.047f; b.Capsule(V(Mathf.Cos(a) * 0.1f, 1.62f, Mathf.Sin(a) * 0.1f), V(Mathf.Cos(a) * 0.4f, 1.3f, Mathf.Sin(a) * 0.4f), 0.03f, 0.02f, 5, 2); }
        b.Shade(0, 0, 0.4f, 0.86f);
    });

    /// <summary>The kennel by the home farm (door towards -Z): a little wooden house with a red roof, a bone over the
    /// door and a bowl beside it.</summary>
    public static Mesh Kennel => Get("kennel", b =>
    {
        b.C(0xD9A866); b.RBox(V(0, 0.42f, 0), V(1.3f, 0.84f, 1.2f), 0.05f, 1);
        b.C(0xC9955A); for (int k = 0; k < 3; k++) b.RBox(V(0, 0.2f + k * 0.26f, -0.61f), V(1.3f, 0.03f, 0.02f), 0.005f, 1);
        b.Prism(new[] { new Vector2(-0.65f, 0.84f), new Vector2(0, 1.4f), new Vector2(0.65f, 0.84f) }, 1.2f);
        b.C(0xE8383C); for (int s = -1; s <= 1; s += 2) { b.Push(V(s * 0.38f, 1.18f, 0), V(0, 0, s * -40.7f)); b.RBox(V(0, 0, 0), V(1.06f, 0.09f, 1.44f), 0.03f, 1); b.Pop(); }
        b.C(0xFFFFFF); b.RBox(V(0, 1.47f, 0), V(0.14f, 0.09f, 1.48f), 0.03f, 1);
        // the doorway and the bone over it
        b.C(0x3A2A22); b.RBox(V(0, 0.34f, -0.6f), V(0.56f, 0.66f, 0.06f), 0.2f, 2);
        b.C(0xFFF6E0); b.Capsule(V(-0.14f, 0.98f, -0.63f), V(0.14f, 0.98f, -0.63f), 0.035f, 0.035f, 6, 2);
        for (int s = -1; s <= 1; s += 2) for (int t = -1; t <= 1; t += 2) b.Sphere(V(s * 0.16f, 0.98f + t * 0.035f, -0.63f), 0.05f, 6, 4);
        // a bowl and a ball
        b.C(0x4AA8F5); b.Cyl(V(0.95f, 0, -0.5f), 0.22f, 0.26f, 0.12f, 12, false, true);
        b.C(0x8A5A34); b.Cyl(V(0.95f, 0.09f, -0.5f), 0.2f, 0.2f, 0.02f, 12, true);
        b.C(0xFFD23F); b.Sphere(V(-0.9f, 0.13f, -0.55f), 0.13f, 10, 7);
        b.Shade(0, 0, 0.4f, 0.86f);
    });

    // ------------------------------------------------------------------ pets
    // All eight are built the same way: a small round body on four stubby legs (the two birds stand upright), a big
    // round head, and a face with large shining eyes. Their noses point to +Z. PetBody is drawn with the outlined
    // animal material, PetBits (faces, markings, collars) without an outline.
    static readonly Vector3 PetHead = new Vector3(0, 0.5f, 0.16f);

    static void PetTrunk(MeshB b, uint col, uint legs, float size = 1f)
    {
        b.C(col); b.Sphere(V(0, 0.25f, -0.08f), V(0.2f, 0.2f, 0.27f) * size, 16, 12);
        b.C(legs);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.Capsule(V(sx * 0.11f, 0.2f, 0.09f), V(sx * 0.115f, 0.05f, 0.11f), 0.066f, 0.07f, 10, 3);
            b.Capsule(V(sx * 0.125f, 0.2f, -0.22f), V(sx * 0.13f, 0.05f, -0.21f), 0.07f, 0.074f, 10, 3);
        }
    }

    static void PetSkull(MeshB b, uint col, float w = 0.26f, float h = 0.235f)
    {
        b.C(col); b.Sphere(PetHead, V(w, h, 0.24f), 18, 14);
    }

    /// <summary>Two big eyes with highlights, and rosy cheeks. z is how far forward the face is.</summary>
    static void PetFace(MeshB b, float y, float z, float apart = 0.105f, float size = 1f, bool cheeks = true)
    {
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.C(0x2B2B38); b.Sphere(V(sx * apart, y, z), V(0.05f, 0.06f, 0.028f) * size, 12, 9);
            b.C(0xFFFFFF); b.Sphere(V(sx * apart + 0.016f * size, y + 0.022f * size, z + 0.022f * size), 0.019f * size, 7, 5);
            b.Sphere(V(sx * apart - 0.015f * size, y - 0.018f * size, z + 0.024f * size), 0.009f * size, 5, 4);
            if (cheeks) { b.C(0xFF9EAE); b.Sphere(V(sx * (apart + 0.07f), y - 0.075f, z - 0.035f), V(0.04f, 0.026f, 0.014f), 8, 5); }
        }
    }

    static void PetCollar(MeshB b, uint col, uint tag)
    {
        b.C(col); b.Push(V(0, 0.36f, 0.1f), V(28, 0, 0)); b.Torus(V(0, 0, 0), 0.17f, 0.028f, 14, 5); b.Pop();
        b.C(tag); b.Sphere(V(0, 0.3f, 0.26f), 0.034f, 8, 6);
    }

    /// <summary>A pet's body: 0 dog, 1 cat, 2 panda, 3 parrot, 4 penguin, 5 fox, 6 raccoon, 7 unicorn.</summary>
    public static Mesh PetBody(int kind)
    {
        return Get("petbody" + kind, b =>
        {
            switch (kind)
            {
                case 0:     // dog
                    PetTrunk(b, 0xEDBE7C, 0xEDBE7C); PetSkull(b, 0xEDBE7C);
                    b.C(0x9A6235); for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.235f, 0.62f, 0.12f), V(0, 0, sx * 14)); b.Sphere(V(0, -0.13f, 0), V(0.075f, 0.16f, 0.1f), 10, 8); b.Pop(); }      // floppy ears
                    b.C(0xEDBE7C); b.Capsule(V(0, 0.32f, -0.3f), V(0, 0.56f, -0.42f), 0.05f, 0.032f, 8, 3);
                    break;
                case 1:     // cat
                    PetTrunk(b, 0xF6AE62, 0xF6AE62, 0.94f); PetSkull(b, 0xF6AE62);
                    for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.16f, 0.67f, 0.14f), V(0, 0, sx * -16)); b.Cyl(V(0, 0, 0), 0.1f, 0.012f, 0.17f, 8, true); b.Pop(); }
                    b.Capsule(V(0, 0.3f, -0.3f), V(0, 0.62f, -0.44f), 0.042f, 0.036f, 8, 3); b.Capsule(V(0, 0.62f, -0.44f), V(0.04f, 0.74f, -0.34f), 0.036f, 0.032f, 8, 3);
                    break;
                case 2:     // panda
                    PetTrunk(b, 0xFFFFFF, 0x2F2F3B, 1.08f); PetSkull(b, 0xFFFFFF, 0.275f, 0.245f);
                    b.C(0x2F2F3B); for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.2f, 0.7f, 0.12f), V(0.085f, 0.085f, 0.06f), 12, 9);
                    b.Sphere(V(0, 0.3f, -0.34f), 0.06f, 8, 6);
                    break;
                case 3:     // parrot (upright)
                    b.C(0xE9383F); b.Sphere(V(0, 0.32f, -0.02f), V(0.17f, 0.25f, 0.18f), 16, 12); b.Sphere(V(0, 0.64f, 0.05f), V(0.18f, 0.17f, 0.17f), 16, 12);
                    for (int k = 0; k < 3; k++) { b.Push(V(0, 0.82f, -0.02f - k * 0.05f), V(-25 - k * 22, 0, 0)); b.Sphere(V(0, 0.05f, 0), V(0.03f, 0.08f, 0.02f), 6, 5); b.Pop(); }      // crest
                    b.Push(V(0, 0.2f, -0.16f), V(-48, 0, 0)); b.Sphere(V(0, -0.16f, 0), V(0.075f, 0.24f, 0.035f), 10, 7); b.Pop();                                                     // tail
                    break;
                case 4:     // penguin (upright)
                    b.C(0x34405E); b.Sphere(V(0, 0.32f, 0), V(0.22f, 0.3f, 0.2f), 16, 12); b.Sphere(V(0, 0.67f, 0.03f), V(0.2f, 0.18f, 0.185f), 16, 12);
                    for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.215f, 0.44f, 0), V(0, 0, sx * 20)); b.Sphere(V(0, -0.08f, 0), V(0.04f, 0.17f, 0.1f), 10, 7); b.Pop(); }
                    break;
                case 5:     // fox
                    PetTrunk(b, 0xF58A3C, 0x4B2C16, 0.96f); PetSkull(b, 0xF58A3C);
                    for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.17f, 0.66f, 0.13f), V(0, 0, sx * -18)); b.C(0xF58A3C); b.Cyl(V(0, 0, 0), 0.11f, 0.03f, 0.17f, 8, false); b.C(0x4B2C16); b.Cyl(V(0, 0.17f, 0), 0.03f, 0.004f, 0.06f, 8, true); b.Pop(); }
                    b.C(0xF58A3C); b.Push(V(0, 0.3f, -0.3f), V(-52, 0, 0)); b.Sphere(V(0, 0.2f, 0), V(0.12f, 0.24f, 0.12f), 12, 9); b.Pop();
                    break;
                case 6:     // raccoon
                    PetTrunk(b, 0x9AA0AD, 0x3A3F4B, 1.02f); PetSkull(b, 0x9AA0AD, 0.27f);
                    for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.19f, 0.69f, 0.12f), V(0.075f, 0.08f, 0.05f), 10, 8);
                    for (int k = 0; k < 5; k++) { b.C(k % 2 == 0 ? 0x9AA0ADu : 0x3A3F4Bu); b.Sphere(V(0, 0.33f + k * 0.055f, -0.31f - k * 0.075f), V(0.1f - k * 0.008f, 0.1f - k * 0.008f, 0.07f), 10, 8); }
                    break;
                default:    // unicorn: as round as the others, a pearly white with a lilac hint
                    PetTrunk(b, 0xFFF6FF, 0xFFF6FF, 1.04f);
                    b.C(0xFFF6FF); b.Capsule(V(0, 0.33f, 0.04f), V(0, 0.48f, 0.13f), 0.13f, 0.12f, 12, 4);          // a short, thick neck
                    PetSkull(b, 0xFFF6FF, 0.25f, 0.24f);
                    for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.15f, 0.69f, 0.1f), V(-10, 0, sx * -22)); b.Sphere(V(0, 0.05f, 0), V(0.05f, 0.1f, 0.04f), 10, 7); b.Pop(); }     // soft pointed ears
                    break;
            }
        });
    }

    /// <summary>The rest of a pet: its face, markings and trimmings.</summary>
    /// <summary>The parrot's spread wing, from its shoulder (the origin) out along +X: green at the shoulder, then a
    /// yellow band, then long blue flight feathers. (The other wing is this one mirrored.)</summary>
    public static Mesh PetWing => Get("petwing", b =>
    {
        b.C(0x35B86A); b.Sphere(V(0.08f, 0, -0.01f), V(0.1f, 0.03f, 0.1f), 10, 6);
        b.C(0xFFC928); b.Sphere(V(0.19f, 0, -0.03f), V(0.09f, 0.026f, 0.12f), 10, 6);
        b.C(0x2F6FE0); for (int k = 0; k < 4; k++) { b.Push(V(0.26f + k * 0.045f, 0, -0.04f - k * 0.025f), V(0, -12f - k * 9f, 0)); b.Sphere(V(0.07f, 0, 0), V(0.11f - k * 0.008f, 0.02f, 0.045f), 8, 5); b.Pop(); }
    });

    /// <param name="flying">Without the folded wings (a flying pet has wings of its own that beat: PetWing).</param>
    public static Mesh PetBits(int kind, bool flying = false)
    {
        return Get("petbits" + kind + (flying ? "f" : ""), b =>
        {
            switch (kind)
            {
                case 0:
                    b.C(0xFFF6E0); b.Sphere(V(0, 0.44f, 0.36f), V(0.125f, 0.095f, 0.1f), 12, 9);                                    // muzzle
                    b.C(0x2B2B38); b.Sphere(V(0, 0.48f, 0.455f), V(0.042f, 0.032f, 0.03f), 8, 6);
                    b.C(0xFF7F92); b.Sphere(V(0, 0.385f, 0.43f), V(0.035f, 0.045f, 0.02f), 8, 5);                                   // tongue
                    b.C(0x9A6235); b.Sphere(V(0.12f, 0.57f, 0.34f), V(0.085f, 0.085f, 0.03f), 10, 6);                               // a patch round one eye
                    b.Sphere(V(0.03f, 0.43f, -0.12f), V(0.12f, 0.03f, 0.14f), 10, 5);
                    PetFace(b, 0.55f, 0.375f);
                    b.C(0xFFF6E0); for (int sx = -1; sx <= 1; sx += 2) { b.Sphere(V(sx * 0.115f, 0.04f, 0.13f), V(0.07f, 0.045f, 0.075f), 8, 5); b.Sphere(V(sx * 0.13f, 0.04f, -0.19f), V(0.074f, 0.045f, 0.08f), 8, 5); }
                    PetCollar(b, 0xE8383C, 0xFFC928);
                    break;
                case 1:
                    b.C(0xFFF6E0); b.Sphere(V(0, 0.44f, 0.37f), V(0.1f, 0.07f, 0.06f), 10, 7); b.Sphere(V(0, 0.2f, 0.14f), V(0.11f, 0.1f, 0.06f), 10, 6);
                    b.C(0xFF8FA6); b.Sphere(V(0, 0.47f, 0.425f), V(0.026f, 0.019f, 0.016f), 6, 4);
                    for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.16f, 0.68f, 0.165f), V(0, 0, sx * -16)); b.Cyl(V(0, 0.01f, 0), 0.06f, 0.008f, 0.11f, 6, false); b.Pop(); }      // inner ears
                    b.C(0xD9803A); for (int k = 0; k < 3; k++) { b.Sphere(V((k - 1) * 0.075f, 0.715f - Mathf.Abs(k - 1) * 0.02f, 0.2f), V(0.02f, 0.03f, 0.08f), 6, 5); b.Sphere(V(0, 0.44f - k * 0.01f, -0.16f + k * 0.11f), V(0.15f, 0.02f, 0.03f), 8, 4); }
                    b.C(0xFFFFFF); for (int sx = -1; sx <= 1; sx += 2) for (int k = 0; k < 2; k++) b.Capsule(V(sx * 0.1f, 0.44f + k * 0.03f, 0.39f), V(sx * 0.27f, 0.44f + k * 0.07f, 0.34f), 0.005f, 0.003f, 4, 1);
                    PetFace(b, 0.54f, 0.375f);
                    PetCollar(b, 0x4AA8F5, 0xFFC928);
                    break;
                case 2:
                    b.C(0x2F2F3B);
                    for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.115f, 0.535f, 0.365f), V(0, 0, sx * 24)); b.Sphere(V(0, 0, 0), V(0.075f, 0.095f, 0.03f), 10, 7); b.Pop(); }     // eye patches
                    b.Sphere(V(0, 0.455f, 0.425f), V(0.034f, 0.025f, 0.02f), 7, 5);
                    b.C(0xFFFFFF); b.Sphere(V(0, 0.43f, 0.375f), V(0.09f, 0.065f, 0.055f), 10, 7);
                    b.C(0x2F2F3B); b.Sphere(V(0, 0.457f, 0.43f), V(0.034f, 0.025f, 0.02f), 7, 5);
                    PetFace(b, 0.54f, 0.39f, 0.115f, 0.82f);
                    b.C(0x2F2F3B); b.Sphere(V(0, 0.33f, 0.08f), V(0.21f, 0.09f, 0.16f), 12, 7);                                     // the dark band across the shoulders
                    b.C(0x5FB84A); b.Capsule(V(0.2f, 0.14f, 0.2f), V(0.26f, 0.6f, 0.24f), 0.022f, 0.02f, 6, 3); for (int k = 1; k < 4; k++) b.Torus(V(0.2f + k * 0.015f, 0.14f + k * 0.115f, 0.2f + k * 0.01f), 0.022f, 0.006f, 6, 3);
                    b.C(0x7AD06A); b.Push(V(0.27f, 0.6f, 0.24f), V(0, 0, -40)); b.Sphere(V(0, 0.06f, 0), V(0.02f, 0.07f, 0.035f), 6, 5); b.Pop();
                    break;
                case 3:
                    b.C(0xFFFFFF); for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.105f, 0.66f, 0.165f), V(0.075f, 0.08f, 0.04f), 10, 7);
                    PetFace(b, 0.67f, 0.2f, 0.105f, 0.8f, false);
                    b.C(0xFFE9A8); b.Push(V(0, 0.62f, 0.2f), V(105, 0, 0)); b.Cyl(V(0, 0, 0), 0.07f, 0.012f, 0.15f, 8, false); b.Pop(); b.Sphere(V(0, 0.63f, 0.205f), V(0.07f, 0.05f, 0.05f), 8, 6);    // the hooked beak
                    b.C(0x3A3F4B); b.Sphere(V(0, 0.565f, 0.2f), V(0.045f, 0.03f, 0.04f), 7, 5);
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        if (!flying)
                        {
                            b.C(0x2F6FE0); b.Push(V(sx * 0.165f, 0.4f, -0.03f), V(8, 0, sx * 10)); b.Sphere(V(0, -0.08f, 0), V(0.04f, 0.21f, 0.125f), 10, 7); b.Pop();
                            b.C(0xFFC928); b.Sphere(V(sx * 0.17f, 0.44f, -0.02f), V(0.035f, 0.09f, 0.105f), 8, 6);
                            b.C(0x35B86A); b.Sphere(V(sx * 0.172f, 0.5f, -0.01f), V(0.03f, 0.05f, 0.085f), 8, 5);
                        }
                        b.C(0xFFB830); b.Sphere(V(sx * 0.07f, 0.035f, 0.07f), V(0.05f, 0.03f, 0.085f), 7, 4);
                    }
                    b.C(0x2F6FE0); b.Push(V(0, 0.2f, -0.19f), V(-48, 0, 0)); b.Sphere(V(0, -0.24f, 0), V(0.045f, 0.18f, 0.025f), 8, 6); b.Pop();
                    break;
                case 4:
                    b.C(0xFFFFFF); b.Sphere(V(0, 0.3f, 0.065f), V(0.17f, 0.26f, 0.16f), 14, 10);
                    for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.075f, 0.675f, 0.105f), V(0.095f, 0.105f, 0.1f), 10, 8);                  // the white face, two lobes
                    PetFace(b, 0.69f, 0.2f, 0.078f, 0.78f);
                    b.C(0xFF9A1F); b.Push(V(0, 0.635f, 0.2f), V(95, 0, 0)); b.Cyl(V(0, 0, 0), 0.05f, 0.008f, 0.1f, 8, false); b.Pop();
                    for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.1f, 0.03f, 0.09f), V(0.085f, 0.032f, 0.12f), 8, 5);
                    b.C(0xFF5A6E); b.Push(V(0, 0.52f, 0.03f), V(8, 0, 0)); b.Torus(V(0, 0, 0), 0.19f, 0.03f, 14, 5); b.Pop();                      // a red scarf
                    b.RBox(V(0.11f, 0.42f, 0.16f), V(0.06f, 0.16f, 0.03f), 0.015f, 1);
                    break;
                case 5:
                    b.C(0xFFFFFF); b.Sphere(V(0, 0.43f, 0.345f), V(0.15f, 0.085f, 0.085f), 12, 8); b.Sphere(V(0, 0.21f, 0.14f), V(0.12f, 0.11f, 0.06f), 10, 6);
                    b.Push(V(0, 0.3f, -0.3f), V(-52, 0, 0)); b.Sphere(V(0, 0.4f, 0), V(0.09f, 0.1f, 0.09f), 10, 8); b.Pop();                         // the tail's white tip
                    for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.17f, 0.67f, 0.155f), V(0, 0, sx * -18)); b.Cyl(V(0, 0.01f, 0), 0.065f, 0.01f, 0.11f, 6, false); b.Pop(); }
                    b.C(0x2B2B38); b.Sphere(V(0, 0.465f, 0.43f), V(0.03f, 0.024f, 0.02f), 7, 5);
                    PetFace(b, 0.545f, 0.375f);
                    PetCollar(b, 0x35B86A, 0xFFC928);
                    break;
                case 6:
                    b.C(0x3A3F4B); b.Sphere(V(0, 0.545f, 0.36f), V(0.21f, 0.068f, 0.05f), 12, 6);                                    // the mask
                    b.C(0xFFFFFF); b.Sphere(V(0, 0.44f, 0.37f), V(0.095f, 0.07f, 0.06f), 10, 7);
                    for (int sx = -1; sx <= 1; sx += 2) { b.Sphere(V(sx * 0.115f, 0.625f, 0.34f), V(0.06f, 0.02f, 0.025f), 7, 4); b.Sphere(V(sx * 0.19f, 0.695f, 0.15f), V(0.045f, 0.05f, 0.03f), 8, 6); }
                    b.C(0x2B2B38); b.Sphere(V(0, 0.47f, 0.425f), V(0.03f, 0.024f, 0.02f), 7, 5);
                    PetFace(b, 0.545f, 0.385f, 0.105f, 0.85f);
                    PetCollar(b, 0xFFC928, 0xE8383C);
                    break;
                default:
                {
                    uint[] rainbow = { 0xFF7FB6, 0xFFC93C, 0x6EC6F5, 0xB48CF5, 0x7FDC6A, 0xFF9A5C };
                    // the muzzle, a soft pink, with two little nostrils and a smile
                    b.C(0xFFDDE8); b.Sphere(V(0, 0.425f, 0.355f), V(0.15f, 0.1f, 0.1f), 12, 9);
                    b.C(0xE77FA0); for (int sx = -1; sx <= 1; sx += 2) b.Sphere(V(sx * 0.045f, 0.445f, 0.45f), V(0.016f, 0.012f, 0.008f), 6, 4);
                    b.C(0xC9587E); b.Push(V(0, 0.395f, 0.445f), V(0, 0, 90)); b.Torus(V(0, 0, 0), 0.03f, 0.006f, 10, 3); b.Pop();
                    PetFace(b, 0.56f, 0.375f, 0.11f, 1.02f);
                    // lashes: three short strokes over each eye, outwards
                    b.C(0x2B2B38); for (int sx = -1; sx <= 1; sx += 2) for (int k = 0; k < 3; k++) b.Capsule(V(sx * (0.12f + k * 0.022f), 0.615f + (k == 1 ? 0.008f : 0f), 0.375f), V(sx * (0.135f + k * 0.03f), 0.645f - k * 0.008f, 0.37f), 0.006f, 0.004f, 4, 1);
                    // the ears' insides
                    b.C(0xFFB7CF); for (int sx = -1; sx <= 1; sx += 2) { b.Push(V(sx * 0.15f, 0.69f, 0.135f), V(-10, 0, sx * -22)); b.Sphere(V(0, 0.05f, 0), V(0.028f, 0.065f, 0.02f), 8, 5); b.Pop(); }
                    // the horn: a golden spiral, leaning forward from the forehead
                    b.C(0xFFCF3A); b.Push(V(0, 0.735f, 0.27f), V(28, 0, 0)); b.Cyl(V(0, 0, 0), 0.05f, 0.006f, 0.25f, 10, false);
                    b.C(0xF2B01E); for (int k = 0; k < 4; k++) b.Torus(V(0, 0.035f + k * 0.05f, 0), 0.046f - k * 0.009f, 0.009f, 10, 3); b.Pop();
                    // the mane: big rainbow curls from the forelock over the head and down the back of the neck
                    Vector3[] curls = { V(0.04f, 0.735f, 0.33f), V(-0.03f, 0.8f, 0.22f), V(0.02f, 0.805f, 0.09f), V(-0.02f, 0.76f, -0.03f), V(0.01f, 0.68f, -0.1f), V(0f, 0.57f, -0.12f), V(0f, 0.46f, -0.1f), V(0.15f, 0.7f, 0.0f), V(0.19f, 0.6f, -0.04f), V(-0.15f, 0.72f, 0.02f) };
                    float[] big = { 0.07f, 0.095f, 0.1f, 0.098f, 0.09f, 0.085f, 0.075f, 0.075f, 0.07f, 0.07f };
                    for (int k = 0; k < curls.Length; k++) { b.C(rainbow[k % rainbow.Length]); b.Sphere(curls[k], V(big[k], big[k] * 0.95f, big[k]), 10, 8); }
                    // the tail: a fluffy rainbow plume
                    Vector3[] plume = { V(0, 0.34f, -0.37f), V(0.02f, 0.26f, -0.45f), V(-0.02f, 0.17f, -0.48f), V(0.01f, 0.09f, -0.45f) };
                    for (int k = 0; k < plume.Length; k++) { b.C(rainbow[(k + 2) % rainbow.Length]); b.Sphere(plume[k], V(0.1f - k * 0.008f, 0.1f - k * 0.008f, 0.09f), 10, 8); }
                    // a pink star on the flank, and golden hooves
                    b.C(0xFF7FB6); for (int sx = -1; sx <= 1; sx += 2) { b.Sphere(V(sx * 0.205f, 0.29f, -0.16f), V(0.012f, 0.04f, 0.04f), 6, 5); b.Sphere(V(sx * 0.205f, 0.29f, -0.16f), V(0.012f, 0.022f, 0.06f), 6, 4); }
                    b.C(0xFFCF3A); for (int sx = -1; sx <= 1; sx += 2) { b.Cyl(V(sx * 0.115f, 0, 0.11f), 0.074f, 0.07f, 0.06f, 12, true); b.Cyl(V(sx * 0.13f, 0, -0.21f), 0.078f, 0.074f, 0.06f, 12, true); }
                    break;
                }
            }
        });
    }

    /// <summary>
    /// The dairy (front towards -Z): a cream-walled creamery under a blue gabled roof, with a serving window under a
    /// striped awning, milk bottles on the sill, churns by the door, a big cheese on the gable and the steel tank the
    /// milk is poured into. lvl adds a second tank and flower boxes, then gold trim and flags.
    /// </summary>
    public static Mesh Dairy(int lvl)
    {
        return Get("dairy" + lvl, b =>
        {
            const float w = 2.6f, d = 2.0f, h = 1.5f, f = -d * 0.5f;
            b.C(lvl >= 2 ? 0xFFFFFFu : 0xFFF6E0u); b.RBox(V(0, h * 0.5f, 0), V(w, h, d), 0.06f, 1);
            b.C(0x3F8FD8); b.RBox(V(0, 0.17f, 0), V(w + 0.08f, 0.34f, d + 0.08f), 0.04f, 1);
            if (lvl >= 2) { b.C(0xFFC928); b.RBox(V(0, 0.36f, 0), V(w + 0.1f, 0.06f, d + 0.1f), 0.02f, 1); }
            // the roof: a blue gable to the front, white barge boards, a round window
            b.C(0x4AA8F5); b.Push(V(0, 0, 0)); b.Prism(new[] { new Vector2(-w * 0.5f - 0.2f, h), new Vector2(0, h + 1.0f), new Vector2(w * 0.5f + 0.2f, h) }, d + 0.36f); b.Pop();
            b.C(0x3F8FD8); for (int s = -1; s <= 1; s += 2) { b.Push(V(s * 0.75f, h + 0.56f, 0), V(0, 0, s * -33.7f)); b.RBox(V(0, 0, 0), V(1.82f, 0.07f, d + 0.4f), 0.02f, 1); b.Pop(); }
            b.C(0xFFFFFF); for (int s = -1; s <= 1; s += 2) { b.Push(V(s * 0.75f, h + 0.5f, f - 0.2f), V(0, 0, s * -33.7f)); b.RBox(V(0, 0, 0), V(1.8f, 0.13f, 0.07f), 0.02f, 1); b.Pop(); }
            b.Push(V(0, h + 0.36f, f - 0.19f), V(90, 0, 0)); b.C(0xFFFFFF); b.Cyl(V(0, 0, 0), 0.23f, 0.23f, 0.03f, 14, true, true); b.C(0x6EC4F0); b.Cyl(V(0, -0.02f, 0), 0.17f, 0.17f, 0.03f, 14, true, true); b.Pop();
            // rows of tiles and a white ridge on the roof, so it is not one flat sheet of blue from above
            for (int sd = -1; sd <= 1; sd += 2)
            {
                b.Push(V(sd * 0.75f, h + 0.56f, 0), V(0, 0, sd * -33.7f));
                b.C(0x7CC4FA); for (int k = 0; k < 4; k++) b.RBox(V(-sd * (0.66f - k * 0.42f), 0.045f, 0), V(0.05f, 0.03f, d + 0.36f), 0.01f, 1);
                b.Pop();
            }
            b.C(0xFFFFFF); b.RBox(V(0, h + 1.03f, 0), V(0.16f, 0.1f, d + 0.44f), 0.04f, 1);
            // a dormer with a round window on the slope over the side wall
            b.Push(V(-0.72f, h + 0.52f, -0.45f), V(0, 90, 0));
            b.C(0xFFF6E0); b.RBox(V(0, 0.1f, 0.1f), V(0.6f, 0.5f, 0.5f), 0.04f, 1);
            b.C(0x3F8FD8); b.Prism(new[] { new Vector2(-0.38f, 0.33f), new Vector2(0, 0.62f), new Vector2(0.38f, 0.33f) }, 0.62f);
            b.Pop();
            b.Push(V(-1.0f, h + 0.62f, -0.45f), V(0, 0, 90)); b.C(0x6EC4F0); b.Cyl(V(0, 0, 0), 0.13f, 0.13f, 0.03f, 12, true, true); b.Pop();
            // the sign on the ridge, seen from every side: a big milk bottle and a wedge of cheese on a board
            b.C(0x8A5A34); b.RBox(V(0, h + 1.12f, 0.1f), V(0.9f, 0.08f, 0.6f), 0.03f, 1);
            b.C(0xFFFFFF); b.Cyl(V(-0.2f, h + 1.16f, 0.1f), 0.17f, 0.17f, 0.42f, 12, false, true); b.Cyl(V(-0.2f, h + 1.58f, 0.1f), 0.17f, 0.08f, 0.14f, 12, false);
            b.C(0x4AA8F5); b.Cyl(V(-0.2f, h + 1.72f, 0.1f), 0.095f, 0.095f, 0.07f, 10, true); b.Torus(V(-0.2f, h + 1.36f, 0.1f), 0.172f, 0.03f, 12, 4);
            b.Push(V(0.24f, h + 1.34f, 0.1f), V(0, 205, 0), V(1.7f, 1.7f, 1.7f)); CheeseWedge(b); b.Pop();
            // the side wall has two windows with shutters and flower boxes
            for (int k = 0; k < 2; k++)
            {
                float wz = k == 0 ? -0.62f : 0.82f;
                b.C(0x6EC4F0); b.RBox(V(-w * 0.5f - 0.02f, 0.95f, wz), V(0.05f, 0.5f, 0.34f), 0.03f, 1);
                b.C(0x3F8FD8); for (int sd = -1; sd <= 1; sd += 2) b.RBox(V(-w * 0.5f - 0.03f, 0.95f, wz + sd * 0.24f), V(0.05f, 0.54f, 0.12f), 0.02f, 1);
                b.C(0x8A5A34); b.RBox(V(-w * 0.5f - 0.1f, 0.64f, wz), V(0.16f, 0.1f, 0.5f), 0.02f, 1);
                uint[] fl = { 0xFF5A6E, 0xFFD23F, 0xFFFFFF };
                for (int i = 0; i < 3; i++) { b.C(fl[(i + k) % 3]); b.Sphere(V(-w * 0.5f - 0.1f, 0.74f, wz + (i - 1) * 0.15f), 0.055f, 6, 5); }
            }
            // door with a little window, churns beside it
            b.C(0x8A5A34); b.RBox(V(-0.68f, 0.62f, f - 0.02f), V(0.62f, 1.14f, 0.07f), 0.05f, 1);
            b.C(0x6E4526); b.RBox(V(-0.68f, 0.62f, f - 0.05f), V(0.5f, 1.02f, 0.03f), 0.04f, 1);
            b.C(0x6EC4F0); b.RBox(V(-0.68f, 0.92f, f - 0.07f), V(0.3f, 0.26f, 0.02f), 0.04f, 1);
            b.C(0xFFC928); b.Sphere(V(-0.46f, 0.6f, f - 0.08f), 0.035f, 6, 4);
            for (int i = 0; i < 2; i++)
            {
                Vector3 c = V(-1.2f + i * 0.3f, 0, f - 0.32f - i * 0.12f);
                b.C(0xD6E0EC); b.Cyl(c, 0.13f, 0.13f, 0.3f, 10, false, true); b.Cyl(c + V(0, 0.3f, 0), 0.13f, 0.08f, 0.08f, 10, false);
                b.C(0xEEF3F8); b.Cyl(c + V(0, 0.38f, 0), 0.09f, 0.09f, 0.04f, 10, true);
            }
            // the serving window: sill, bottles and a wedge of cheese, a blue and white awning
            b.C(0x5A7D99); b.RBox(V(0.5f, 0.98f, f - 0.02f), V(1.0f, 0.6f, 0.05f), 0.05f, 1);
            b.C(0xFFFFFF); b.RBox(V(0.5f, 0.66f, f - 0.14f), V(1.14f, 0.08f, 0.28f), 0.03f, 1);
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = V(0.12f + i * 0.2f, 0.7f, f - 0.16f);
                b.C(0xFFFFFF); b.Cyl(c, 0.06f, 0.06f, 0.16f, 8, false); b.Cyl(c + V(0, 0.16f, 0), 0.06f, 0.03f, 0.05f, 8, false);
                b.C(0x4AA8F5); b.Cyl(c + V(0, 0.21f, 0), 0.035f, 0.035f, 0.03f, 8, true);
            }
            b.Push(V(0.84f, 0.78f, f - 0.16f), V(0, 35, 0), V(0.7f, 0.7f, 0.7f)); CheeseWedge(b); b.Pop();
            for (int i = 0; i < 6; i++)
            {
                b.Push(V(0.5f + (i - 2.5f) * 0.2f, 1.42f, f - 0.3f), V(-30, 0, 0));
                b.C(i % 2 == 0 ? 0x4AA8F5u : 0xFFFFFFu); b.RBox(V(0, 0, 0), V(0.2f, 0.05f, 0.62f), 0.02f, 1);
                b.Sphere(V(0, -0.03f, -0.31f), V(0.1f, 0.07f, 0.03f), 6, 4);
                b.Pop();
            }
            // the steel tank the milk goes into, with its pipe, and the chimney
            b.C(0xC9D1DC); b.Cyl(V(-1.75f, 0, 0.2f), 0.5f, 0.5f, 1.7f, 14, false);
            b.C(0xE8EEF5); b.Sphere(V(-1.75f, 1.7f, 0.2f), V(0.5f, 0.22f, 0.5f), 14, 6);
            b.C(0x4AA8F5); b.Torus(V(-1.75f, 0.6f, 0.2f), 0.505f, 0.05f, 14, 4); b.Torus(V(-1.75f, 1.2f, 0.2f), 0.505f, 0.05f, 14, 4);
            b.C(0x8D99AA); b.Capsule(V(-1.75f, 1.85f, 0.2f), V(-1.0f, 2.05f, 0.2f), 0.06f, 0.06f, 6, 2); b.Capsule(V(-1.0f, 2.05f, 0.2f), V(-0.9f, 1.7f, 0.2f), 0.06f, 0.06f, 6, 2);
            b.C(0xB5653F); b.RBox(V(0.95f, h + 0.72f, 0.45f), V(0.34f, 1.0f, 0.34f), 0.04f, 1);
            b.C(0x8A5A34); b.RBox(V(0.95f, h + 1.24f, 0.45f), V(0.42f, 0.08f, 0.42f), 0.02f, 1);
            if (lvl >= 1)
            {
                b.C(0xC9D1DC); b.Cyl(V(-1.7f, 0, -0.6f), 0.34f, 0.34f, 1.2f, 12, false);
                b.C(0xE8EEF5); b.Sphere(V(-1.7f, 1.2f, -0.6f), V(0.34f, 0.16f, 0.34f), 12, 6);
                b.C(0x4AA8F5); b.Torus(V(-1.7f, 0.6f, -0.6f), 0.345f, 0.04f, 12, 4);
                // a flower box under the window
                b.C(0x8A5A34); b.RBox(V(0.5f, 0.5f, f - 0.12f), V(0.9f, 0.14f, 0.18f), 0.02f, 1);
                uint[] fl = { 0xFF5A6E, 0xFFD23F, 0xFFFFFF, 0xFF8A2A };
                for (int i = 0; i < 5; i++) { b.C(fl[i % 4]); b.Sphere(V(0.14f + i * 0.18f, 0.62f, f - 0.14f), 0.06f, 6, 5); }
            }
            if (lvl >= 2)
            {
                uint[] flags = { 0xFF5A6E, 0xFFFFFF, 0x4AA8F5, 0xFFC928 };
                for (int i = 0; i < 11; i++) { b.C(flags[i % 4]); b.Push(V(-1.25f + i * 0.25f, h - 0.02f, f - 0.1f), V(0, 0, 180)); b.Cyl(V(0, 0, 0), 0.07f, 0f, 0.16f, 3, false, false, false); b.Pop(); }
            }
            b.Shade(0, 0, 0.5f, 0.86f);
        });
    }
}
