using System;
using UnityEngine;

public static partial class Models
{
    // ================================================================== the tropical island

    /// <summary>A bamboo torch with a bowl of fire.</summary>
    public static Mesh TikiTorch => Get("tikitorch", b =>
    {
        b.C(0xC9A45A); b.Cyl(V(0, 0, 0), 0.05f, 0.04f, 1.25f, 7, false);
        b.C(0x8A6A34); for (int i = 1; i < 4; i++) b.Cyl(V(0, i * 0.3f, 0), 0.056f, 0.056f, 0.03f, 7, false);
        b.C(0x6E4526); b.Cyl(V(0, 1.22f, 0), 0.06f, 0.13f, 0.14f, 8, true);
        b.C(0xFF7A1F); b.Sphere(V(0, 1.45f, 0), V(0.1f, 0.14f, 0.1f), 8, 6);
        b.C(0xFFD23F); b.Cyl(V(0, 1.47f, 0), 0.07f, 0f, 0.26f, 6, false);
    });

    /// <summary>A hammock slung between two posts, len apart along X (the origin is in the middle, on the ground).</summary>
    public static Mesh Hammock(float len)
    {
        return Get("hammock" + len, b =>
        {
            float h = len * 0.5f;
            b.C(0x8A5A34); for (int s = -1; s <= 1; s += 2) b.Cyl(V(s * h, 0, 0), 0.06f, 0.05f, 1.15f, 7, true);
            // the cloth: strips that sag in the middle, in two colours
            int n = 9;
            for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1) / (float)n;
                float x0 = Mathf.Lerp(-h + 0.12f, h - 0.12f, t0), x1 = Mathf.Lerp(-h + 0.12f, h - 0.12f, t1);
                float y0 = 0.95f - Mathf.Sin(t0 * Mathf.PI) * 0.42f, y1 = 0.95f - Mathf.Sin(t1 * Mathf.PI) * 0.42f;
                float w = 0.12f + Mathf.Sin((t0 + t1) * 0.5f * Mathf.PI) * 0.26f;
                b.C(i % 2 == 0 ? 0xFF7A6Bu : 0xFFF3DCu);
                Vector3 m = V((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0);
                b.Push(m, V(0, 0, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg));
                b.RBox(V(0, 0, 0), V(Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) + 0.02f, 0.035f, w * 2f), 0.012f, 1);
                b.Pop();
            }
        });
    }

    /// <summary>A beach parasol with a striped top, and a towel beside it.</summary>
    public static Mesh Parasol => Get("parasol", b =>
    {
        b.C(0xFAEBC8); b.Cyl(V(0, 0, 0), 0.035f, 0.03f, 1.5f, 6, false);
        for (int i = 0; i < 8; i++)
        {
            b.C(i % 2 == 0 ? 0xFF5A6Eu : 0xFFFFFFu);
            b.Push(V(0, 1.42f, 0), V(0, i * 45f, 0));
            b.Prism(new[] { new Vector2(0, 0.32f), new Vector2(-0.36f, 0), new Vector2(0.36f, 0) }, 0.02f);
            b.Pop();
        }
        b.C(0xFF5A6E); b.Cyl(V(0, 1.36f, 0), 0.92f, 0.04f, 0.4f, 8, false, false, false);
        b.C(0xFFFFFF); b.Cyl(V(0, 1.365f, 0), 0.93f, 0.05f, 0.4f, 4, false, false, false);
        b.C(0xFFC928); b.Sphere(V(0, 1.78f, 0), 0.05f, 6, 5);
        b.C(0x4AA8F5); b.RBox(V(0.75f, 0.02f, 0.25f), V(0.6f, 0.03f, 1.2f), 0.02f, 1);
        b.C(0xFFFFFF); for (int i = -1; i <= 1; i++) b.RBox(V(0.75f, 0.024f, 0.25f + i * 0.36f), V(0.6f, 0.03f, 0.1f), 0.01f, 1);
    });

    /// <summary>Two surfboards stuck in the sand.</summary>
    public static Mesh Surfboards => Get("surfboards", b =>
    {
        uint[] cols = { 0x35C6F7, 0xFFB830 }, stripe = { 0xFFFFFF, 0xFF5A6E };
        for (int i = 0; i < 2; i++)
        {
            b.Push(V(i * 0.5f - 0.25f, 0, i * 0.12f), V(i == 0 ? -8 : 6, i * 25f, i == 0 ? -6 : 9));
            b.C(cols[i]); b.Sphere(V(0, 0.82f, 0), V(0.2f, 0.86f, 0.035f), 10, 8);
            b.C(stripe[i]); b.Sphere(V(0, 0.82f, -0.012f), V(0.045f, 0.8f, 0.03f), 6, 8);
            b.Pop();
        }
    });
}
