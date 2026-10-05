using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Every 3D model in the game, generated from code and cached as meshes.</summary>
public static partial class Models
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
}
