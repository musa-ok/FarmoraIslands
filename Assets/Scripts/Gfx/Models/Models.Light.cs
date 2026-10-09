using System;
using System.Collections.Generic;
using UnityEngine;

public static partial class Models
{
    // ================================================================== the lighthouse and the ending

    /// <summary>The lighthouse tower, standing at the origin with its doorway towards -Z. The door, the lamp's beam
    /// and whoever stands on the gallery are separate (see Lighthouse).</summary>
    public static Mesh LighthouseTower => Get("lighttower", b =>
    {
        // rock footing and stone base
        b.C(0x8E8A80); b.Blob(V(0, 0.1f, 0.1f), V(1.75f, 0.4f, 1.6f), 0.12f, 1.6f, 4.2f, 2, true, -0.1f);
        b.C(0xB9B5AA); b.Cyl(V(0, 0, 0), 1.18f, 1.08f, 0.3f, 20, true);
        // the tower: white and red bands, tapering
        int f = b.Count;
        for (int i = 0; i < 5; i++)
        {
            float r0 = 1.0f - i * 0.07f, r1 = 1.0f - (i + 1) * 0.07f;
            b.C(i % 2 == 0 ? 0xFFFFFFu : 0xE8452Bu); b.Cyl(V(0, 0.3f + i * 1.0f, 0), r0, r1, 1.0f, 20, false);
        }
        b.Shade(f, 0.3f, 5.3f, 0.86f);
        // the gallery and its rail
        b.C(0x3A3F4B); b.Cyl(V(0, 5.3f, 0), 0.7f, 1.0f, 0.12f, 20, false); b.Cyl(V(0, 5.42f, 0), 1.0f, 1.0f, 0.07f, 20, true);
        b.C(0xFFFFFF); b.Torus(V(0, 5.88f, 0), 0.96f, 0.025f, 20, 5);
        for (int i = 0; i < 10; i++) { float a = i * 0.6283f + 0.3f; b.Cyl(V(Mathf.Cos(a) * 0.96f, 5.49f, Mathf.Sin(a) * 0.96f), 0.02f, 0.02f, 0.39f, 5, false); }
        // the lamp room: glass between dark frames, under a red roof
        b.C(0xFFF2B0); b.Cyl(V(0, 5.49f, 0), 0.5f, 0.5f, 0.8f, 12, false);
        b.C(0x3A3F4B); for (int i = 0; i < 6; i++) { float a = i * 1.0472f; b.Cyl(V(Mathf.Cos(a) * 0.5f, 5.49f, Mathf.Sin(a) * 0.5f), 0.035f, 0.035f, 0.8f, 5, false); }
        b.C(0xE8452B); b.Cyl(V(0, 6.27f, 0), 0.72f, 0.7f, 0.06f, 14, false); b.Cyl(V(0, 6.33f, 0), 0.7f, 0.05f, 0.62f, 14, true);
        b.C(0xFFC928); b.Sphere(V(0, 7.0f, 0), 0.09f, 8, 6);
        // windows up the front
        b.C(0x2F4A7A); b.RBox(V(0, 2.9f, -0.8f), V(0.3f, 0.42f, 0.12f), 0.05f, 1); b.RBox(V(0, 4.3f, -0.7f), V(0.26f, 0.36f, 0.12f), 0.05f, 1);
        b.C(0xFFFFFF); b.RBox(V(0, 2.66f, -0.84f), V(0.4f, 0.05f, 0.1f), 0.02f, 1); b.RBox(V(0, 4.09f, -0.74f), V(0.36f, 0.05f, 0.1f), 0.02f, 1);
        // the doorway: a stone frame round a dark opening, one step in front
        b.C(0xB9B5AA); b.RBox(V(0, 1.02f, -0.96f), V(1.0f, 1.56f, 0.22f), 0.08f, 1);
        b.C(0x231F2A); b.RBox(V(0, 0.95f, -1.03f), V(0.72f, 1.34f, 0.12f), 0.04f, 1);
        b.C(0xA9A59A); b.RBox(V(0, 0.1f, -1.3f), V(1.2f, 0.2f, 0.5f), 0.04f, 1);
    });

    /// <summary>The lighthouse door: its hinge is at the origin and it closes along +X (its outside towards -Z).</summary>
    public static Mesh LightDoor => Get("lightdoor", b =>
    {
        b.C(0x9A6235); b.RBox(V(0.36f, 0.67f, 0), V(0.72f, 1.34f, 0.07f), 0.03f, 1);
        b.C(0x7A4A24); for (int i = 1; i < 4; i++) b.RBox(V(i * 0.18f, 0.67f, -0.036f), V(0.015f, 1.3f, 0.01f), 0.004f, 1);
        b.C(0x4A4F5C); b.RBox(V(0.36f, 1.08f, -0.04f), V(0.7f, 0.07f, 0.02f), 0.01f, 1); b.RBox(V(0.36f, 0.26f, -0.04f), V(0.7f, 0.07f, 0.02f), 0.01f, 1);
        b.C(0xFFC928); b.RBox(V(0.58f, 0.67f, -0.045f), V(0.16f, 0.22f, 0.03f), 0.03f, 1);
        b.C(0x3A2A22); b.Sphere(V(0.58f, 0.7f, -0.062f), V(0.03f, 0.03f, 0.012f), 8, 5); b.RBox(V(0.58f, 0.64f, -0.062f), V(0.022f, 0.07f, 0.012f), 0.005f, 1);
    });

    /// <summary>The lighthouse islet as it always looked from afar: a sand bank, a grassy mound and three trees
    /// (the tower stands on it separately). Its origin is at the water line; World.LightHeight follows these shapes.</summary>
    public static Mesh LightIsle => Get("lightisle", b =>
    {
        b.C(0xF2D58A); b.Blob(V(0, -0.2f, 0), V(7f, 1.2f, 5f), 0.06f, 1.2f, 3, 2, false, -0.9f);
        b.C(0x63D64D); b.Blob(V(0.5f, 0.5f, 0), V(5.2f, 0.7f, 3.6f), 0.06f, 1.3f, 5, 2, false, -0.3f);
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = V(1.5f + i * 1.3f, 0.9f, -0.4f + (i % 2) * 0.9f);
            b.C(0x9B6A47); b.Cyl(p, 0.14f, 0.1f, 0.9f, 7, false);
            b.C(0x33C48B); b.Blob(p + V(0, 1.6f, 0), V(0.9f, 0.95f, 0.9f), 0.08f, 1.6f, i * 7 + 1, 2);
        }
    });

    /// <summary>The lamp itself, glowing in its glass room.</summary>
    public static Mesh LightBulb => Get("lightbulb", b => { b.C(0xFFF6C4); b.Sphere(V(0, 0, 0), 0.3f, 12, 8); });

    /// <summary>The two beams of the lighthouse lamp, pointing along +X and -X from the origin.</summary>
    public static Mesh LightBeam => Get("lightbeam", b =>
    {
        b.C(0xFFFFFF);
        for (int s = -1; s <= 1; s += 2) { b.Push(V(0, 0, 0), V(0, 0, s * 90)); b.Cyl(V(0, 0.35f, 0), 0.14f, 1.7f, 10f, 12, false, false); b.Pop(); }
    });

    static void KeyShape(MeshB b, Vector3 p, float s, uint col, uint teeth)
    {
        b.C(col);
        b.Push(p + V(0, 0.2f * s, 0), V(90, 0, 0), V(s, s, s)); b.Torus(V(0, 0, 0), 0.12f, 0.045f, 14, 6); b.Pop();
        b.Cyl(p + V(0, -0.36f * s, 0), 0.04f * s, 0.04f * s, 0.46f * s, 8, true, true);
        b.C(teeth); b.RBox(p + V(0.07f * s, -0.3f * s, 0), V(0.12f, 0.06f, 0.05f) * s, 0.01f * s, 1); b.RBox(p + V(0.06f * s, -0.19f * s, 0), V(0.1f, 0.06f, 0.05f) * s, 0.01f * s, 1);
    }

    /// <summary>A golden key: every island gives one, and together they open the way to the lighthouse.</summary>
    public static Mesh Key => Get("key", b => KeyShape(b, V(0, 0.05f, 0), 1f, 0xFFC928, 0xE8A21C));

    /// <summary>A little heart.</summary>
    public static Mesh Heart => Get("heart", b =>
    {
        b.C(0xFF4F86);
        b.Push(V(0, 0, 0), V(0, 0, 0), V(1, 1, 0.6f));
        for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.085f, 0.06f, 0), 0.115f, 10, 8);
        b.Cyl(V(0, -0.2f, 0), 0.0f, 0.185f, 0.24f, 12, false, false);
        b.Pop();
    });

    /// <summary>The big ship of the ending: a white liner with two funnels, bow towards +X, its waterline at the origin.
    /// The fore deck (x 0.4 .. 2.8, y 1.02) is free for whoever sails on it.</summary>
    public static Mesh Liner => Get("liner", b =>
    {
        // hull: navy below, a white band, a rounded bow
        b.C(0x2B4FA8); b.RBox(V(-0.5f, 0.3f, 0), V(6.4f, 1.2f, 2.3f), 0.35f, 3);
        b.Sphere(V(2.6f, 0.3f, 0), V(1.7f, 0.62f, 1.15f), 14, 8);
        b.C(0xFFFFFF); b.RBox(V(-0.5f, 0.86f, 0), V(6.48f, 0.24f, 2.38f), 0.08f, 1);
        b.Sphere(V(2.6f, 0.86f, 0), V(1.74f, 0.12f, 1.19f), 14, 5);
        b.C(0xFFC928); b.RBox(V(-0.5f, 0.68f, 0), V(6.5f, 0.06f, 2.4f), 0.02f, 1);
        b.C(0xE9D2A0); b.RBox(V(-0.45f, 0.99f, 0), V(6.2f, 0.06f, 2.1f), 0.03f, 1);
        b.Sphere(V(2.55f, 0.99f, 0), V(1.6f, 0.03f, 1.05f), 14, 4);
        b.C(0xFFE08A); for (int i = 0; i < 7; i++) for (int s = -1; s <= 1; s += 2) b.Sphere(V(-3.2f + i * 0.85f, 0.4f, s * 1.15f), V(0.1f, 0.1f, 0.03f), 8, 5);
        // two tiers of cabins over the stern half
        b.C(0xFFFFFF); b.RBox(V(-1.9f, 1.5f, 0), V(3.3f, 1.0f, 1.7f), 0.1f, 2);
        b.C(0x6EC4F0);
        for (int i = 0; i < 5; i++) for (int s = -1; s <= 1; s += 2) b.RBox(V(-3.15f + i * 0.62f, 1.6f, s * 0.86f), V(0.38f, 0.34f, 0.04f), 0.04f, 1);
        b.RBox(V(-0.24f, 1.6f, 0), V(0.04f, 0.34f, 1.2f), 0.04f, 1);
        b.C(0xE8552B); b.RBox(V(-1.9f, 2.04f, 0), V(3.46f, 0.08f, 1.86f), 0.03f, 1);
        b.C(0xFFFFFF); b.RBox(V(-2.2f, 2.46f, 0), V(2.2f, 0.8f, 1.3f), 0.1f, 2);
        b.C(0x6EC4F0);
        for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2) b.RBox(V(-2.82f + i * 0.62f, 2.52f, s * 0.66f), V(0.38f, 0.3f, 0.04f), 0.04f, 1);
        b.RBox(V(-1.09f, 2.52f, 0), V(0.04f, 0.3f, 0.9f), 0.04f, 1);
        b.C(0xE8552B); b.RBox(V(-2.2f, 2.9f, 0), V(2.36f, 0.08f, 1.46f), 0.03f, 1);
        // funnels
        for (int i = 0; i < 2; i++)
        {
            float fx = -1.75f - i * 0.9f;
            b.C(0xE8452B); b.Cyl(V(fx, 2.94f, 0), 0.3f, 0.27f, 0.8f, 12, false);
            b.C(0x2F2A36); b.Cyl(V(fx, 3.74f, 0), 0.28f, 0.27f, 0.2f, 12, true);
            b.C(0xFFFFFF); b.Cyl(V(fx, 3.4f, 0), 0.292f, 0.285f, 0.1f, 12, false);
        }
        // rail round the fore deck
        b.C(0xFFFFFF);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Capsule(V(0.1f, 1.36f, s * 1.02f), V(2.9f, 1.36f, s * 0.82f), 0.024f, 0.024f, 5, 1);
            for (int i = 0; i < 5; i++) b.Cyl(V(0.1f + i * 0.7f, 1.02f, s * (1.02f - i * 0.05f)), 0.022f, 0.022f, 0.34f, 5, false);
        }
        // a mast at the bow, and a string of flags from its top back to the funnels
        b.C(0x8A5A34); b.Cyl(V(3.3f, 1.0f, 0), 0.045f, 0.03f, 1.9f, 6, true);
        uint[] flags = { 0xFF5A6E, 0xFFC928, 0x4AA8F5, 0x7BD957, 0xFFFFFF };
        Vector3 a0 = V(3.3f, 2.86f, 0), a1 = V(-1.75f, 3.96f, 0);
        b.C(0xFAEBC8); b.Capsule(a0, a1, 0.012f, 0.012f, 4, 1);
        for (int i = 1; i < 12; i++)
        {
            Vector3 p = Vector3.Lerp(a0, a1, i / 12f);
            b.C(flags[i % flags.Length]); b.Push(p, V(0, 0, 180)); b.Cyl(V(0, 0, 0), 0.1f, 0f, 0.2f, 3, false, false, false); b.Pop();
        }
        b.Push(V(3.3f, 2.9f, 0)); b.C(0xFF4F86); b.Prism(new[] { new Vector2(0, 0), new Vector2(0.5f, 0.16f), new Vector2(0, 0.32f) }, 0.02f); b.Pop();
        b.Shade(0, -0.3f, 0.9f, 0.85f);
    });
}
