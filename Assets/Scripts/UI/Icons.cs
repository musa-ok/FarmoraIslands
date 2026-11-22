using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Renders the 3D models into small sprites so HUD icons always match the world art.</summary>
public static class Icons
{
    const int Layer = 31;
    const int Size = 192;
    const int BigSize = 512;        // the large pictures of the offer windows
    static int cur = Size;          // the size being drawn
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Camera cam;
    static RenderTexture rt, plain;
    static bool redraw;
    /// <summary>
    /// Second way of drawing an icon, used when the first one came out empty on a device: every icon is drawn twice,
    /// on black and on white, and its transparency is worked out from the difference. It needs no alpha channel
    /// in the render target at all, only colours that can be read back.
    /// </summary>
    static bool matte;
    static Transform root;

    public static Sprite Get(string key)
    {
        if (key == "ticket") return UIKit.Ticket;      // (drawn flat, not rendered from a model)
        Sprite s;
        return cache.TryGetValue(key, out s) ? s : null;
    }

    public static Sprite Of(Item i) { return Get("item" + (int)i); }

    /// <summary>True when the icons came out empty (seen on some phones when they are drawn before the first frame).</summary>
    public static bool LooksBlank()
    {
        Sprite s;
        if (!cache.TryGetValue("coin", out s) || s == null) return false;
        var px = s.texture.GetPixels32();
        int solid = 0;
        for (int i = 0; i < px.Length; i += 7) if (px[i].a > 40) solid++;
        return solid < 20;
    }

    /// <summary>Draws every icon again into the textures that are already in use.</summary>
    public static void Redraw(bool byDifference = true) { redraw = true; matte = byDifference; try { Init(); } finally { redraw = false; matte = false; } }
    public static void Reset() { cache.Clear(); }

    /// <summary>Writes every icon as a PNG (debugging aid for the screenshot bot).</summary>
    public static void Dump(string dir)
    {
        foreach (var kv in cache) System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "icon_" + kv.Key + ".png"), kv.Value.texture.EncodeToPNG());
    }

    static GameObject M(Mesh mesh, Material mat, Vector3 pos, Vector3 euler, float scale = 1f)
    {
        var go = Models.Make("icon", mesh, mat, root, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    public static void Init()
    {
        if (cache.Count > 0 && !redraw) return;
        var camGo = new GameObject("IconCam");
        cam = camGo.AddComponent<Camera>();
        cam.enabled = false;
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.cullingMask = 1 << Layer;
        cam.allowHDR = false;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 40f;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        data.renderShadows = false;
        // Drawn at twice the size into a target WITHOUT multisampling and then shrunk: the edges come out as smooth as
        // with 4x anti-aliasing, and reading back a multisampled target (which gives empty images on some phones) is avoided.
        rt = new RenderTexture(Size * 2, Size * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1, filterMode = FilterMode.Bilinear };
        plain = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32);       // what the pixels are read from
        cam.targetTexture = rt;
        root = new GameObject("IconRoot").transform;
        root.position = new Vector3(0, -300, 0);

        // The first draw of a shader can come out with unset material data, so throw one render away.
        Shot("warmup", () =>
        {
            M(Models.Coin, Mats.Shiny, Vector3.zero, Vector3.zero);
            var c = Character.Create("w", Character.Costumes[0]);
            c.transform.SetParent(root, false);
        }, 14);
        Shot("warmup", () => M(Models.Coin, Mats.Shiny, Vector3.zero, Vector3.zero), 14);
        cache.Remove("warmup");

        Shot("coin", () => M(Models.Coin, Mats.Shiny, Vector3.zero, new Vector3(-62, 0, 14)), 14);
        Shot("gem", () => M(Models.Gem, Mats.Gem, Vector3.zero, new Vector3(-12, 28, 0)), 20);
        Shot("block", () => M(Models.Block, Mats.Toon, Vector3.zero, new Vector3(0, 38, 0)), 26);
        for (int i = 0; i < Balance.ItemCount; i++)
        {
            Item it = (Item)i;
            Vector3 e = it == Item.Carrot || it == Item.Corn ? new Vector3(0, 0, 35) : it == Item.Lavender ? new Vector3(0, 0, -25) : (it == Item.Fish || it == Item.GoldFish) ? new Vector3(0, 100, 0) : new Vector3(0, 25, 0);
            Shot("item" + i, () => M(Models.ItemMesh(it), Mats.Toon, Vector3.zero, e), 20);
        }
        Shot("seed", () => M(Models.SeedBag, Mats.Toon, Vector3.zero, new Vector3(0, 18, -6)), 16);
        Shot("scythe", () => M(Models.Scythe, Mats.Toon, Vector3.zero, new Vector3(0, 0, 0)), 14);
        Shot("drop", () => M(Models.Drop, Mats.Shiny, Vector3.zero, Vector3.zero), 12);
        Shot("tree", () => M(Models.Tree(2, true), Mats.Toon, Vector3.zero, Vector3.zero), 16);
        Shot("rod", () => { M(Models.Rod, Mats.Toon, Vector3.zero, new Vector3(0, 0, -32)); M(Models.ItemMesh(Item.Fish), Mats.Toon, new Vector3(0.55f, 0.35f, 0), new Vector3(0, 100, 60), 1.5f); }, 12);
        Shot("bucket", () => { M(Models.Bucket, Mats.Shiny, Vector3.zero, Vector3.zero); M(Models.MilkDisc, Mats.Toon, new Vector3(0, 0.3f, 0), Vector3.zero, 1.27f); }, 28);
        Shot("gift", () => M(Models.Gift, Mats.Toon, Vector3.zero, new Vector3(0, 30, 0)), 24);
        Shot("beetree", () => { M(Models.BeeOak(3), Mats.Toon, Vector3.zero, Vector3.zero); M(Models.SkepHive, Mats.Toon, new Vector3(0.2f, 2.1f, -1.2f), Vector3.zero, 1.3f); }, 12);
        for (int i = 0; i < 3; i++) { int k = i; Shot("chest" + i, () => M(Models.Chest(k), k == 0 ? Mats.Toon : Mats.Shiny, Vector3.zero, new Vector3(0, 28, 0)), 22); }
        // the same chests with the lid up (same angle: the window swaps one picture for the other as the chest bursts open)
        for (int i = 0; i < 3; i++) { int k = i; Shot("chestopen" + i, () => M(Models.ChestOpen(k), k == 0 ? Mats.Toon : Mats.Shiny, Vector3.zero, new Vector3(0, 28, 0)), 22); }
        Shot("piggy", () => M(Models.Piggy, Mats.Shiny, Vector3.zero, new Vector3(0, 145, 0)), 20);
        Shot("scooter", () =>
        {
            M(Models.Scooter, Mats.Toon, Vector3.zero, new Vector3(0, 120, 0));
            var c = Character.Create("rider", Character.Costumes[0]);
            c.transform.SetParent(root, false);
            c.transform.localPosition = new Vector3(0, 0.16f, 0);
            c.transform.localRotation = Quaternion.Euler(0, 120, 0);
            c.Refresh();
            c.SetLayer(Layer);
        }, 14);
        for (int i = 0; i < Models.VehicleCount; i++)
        {
            int idx = i;
            Shot("veh" + i, () =>
            {
                M(Models.Vehicle(idx), Mats.Toon, Vector3.zero, new Vector3(0, 125, 0));
                var c = Character.Create("rider", Character.Costumes[0]);
                c.transform.SetParent(root, false);
                c.transform.localRotation = Quaternion.Euler(0, 125, 0);
                c.seat = idx == 0 ? new Vector3(0, 0.16f, 0) : idx == 1 ? new Vector3(0, 0.12f, -0.1f) : idx == 2 ? new Vector3(0, 0.2f, -0.1f) : new Vector3(-0.18f, 0.1f, -0.12f);
                if (idx > 0) c.pose = Character.Pose.Sit;
                c.Refresh();
                c.SetLayer(Layer);
            }, 14);
        }
        Shot("goose", () => { M(Models.GooseBody, Mats.Char(Color.white, 0.012f), Vector3.zero, new Vector3(0, 140, 0)); M(Models.GooseBits, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); }, 16);
        Shot("silo", () => M(Models.Silo, Mats.Toon, Vector3.zero, new Vector3(0, 20, 0)), 14);
        Shot("shepherd", () => Bust(Pen.ShepherdLook), 10, 0.66f);
        for (int i = 0; i < Factory.Inputs.Length; i++) { int idx = i; Shot("fac" + i, () => M(Models.Factory(idx, 0), Mats.Toon, Vector3.zero, new Vector3(0, 25, 0)), 20); }
        Shot("oven", () => M(Models.Bakery, Mats.Toon, Vector3.zero, new Vector3(0, 25, 0)), 20);
        Shot("farmhand0", () => Bust(new Look("", "", 0x7BD957, 0x8A5A34, 0x4B2C16, 0, 0)), 10, 0.66f);
        Shot("farmhand1", () => Bust(new Look("", "", 0xFFB830, 0x2B4FA8, 0x2B2B38, 8, 3)), 10, 0.66f);
        Shot("beekeeper", () => Bust(BeeTree.KeeperLook), 10, 0.66f);
        Shot("baker", () => Bust(Baker.BakerLook), 10, 0.66f);
        Shot("basket", () => M(Models.Basket, Mats.Toon, Vector3.zero, new Vector3(0, 20, 0)), 26);
        Shot("wardrobe", () =>
        {
            M(Models.Hat(7), Mats.Toon, new Vector3(-0.12f, 0.3f, 0), new Vector3(8, 0, 14), 1.15f);
            M(Models.Hat(0), Mats.Toon, new Vector3(0.14f, 0.02f, -0.2f), new Vector3(-10, 20, -8), 1.1f);
            M(Models.Acc(2), Mats.Toon, new Vector3(0.02f, -0.36f, -0.5f), new Vector3(-20, 0, 0), 1.7f);
        }, 24);
        Shot("stall", () => M(Models.Stall, Mats.Toon, Vector3.zero, new Vector3(0, 28, 0)), 22);
        Shot("cart", () => M(Models.Cart, Mats.Toon, Vector3.zero, new Vector3(0, 32, 0)), 24);
        Shot("upgrade", () => M(Models.UpArrow, Mats.Toon, Vector3.zero, new Vector3(-14, 18, 0)), 24);
        Shot("tractor", () => { M(Models.TractorBody, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); M(Models.TractorReel, Mats.Toon, Quaternion.Euler(0, 140, 0) * new Vector3(0, 0.5f, 1.55f), new Vector3(0, 140, 0)); }, 18);
        Shot("crate", () => M(Models.Storage(3), Mats.Toon, Vector3.zero, new Vector3(0, 28, 0)), 24);
        Shot("machine", () => M(Models.MilkMachine, Mats.Toon, Vector3.zero, new Vector3(0, 25, 0)), 22);
        Shot("hen", () => { M(Models.ChickenBody, Mats.Char(Color.white, 0.012f), Vector3.zero, new Vector3(0, 140, 0)); M(Models.ChickenBits, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); }, 16);
        Shot("duck", () => { M(Models.DuckBody, Mats.Char(Color.white, 0.012f), Vector3.zero, new Vector3(0, 140, 0)); M(Models.DuckBits, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); }, 16);
        Shot("ship", () => M(Models.Ship, Mats.Toon, Vector3.zero, new Vector3(0, 25, 0)), 18);
        Shot("pickaxe", () => M(Models.Pickaxe, Mats.Toon, Vector3.zero, new Vector3(0, 0, -35)), 12);
        Shot("key", () => M(Models.Key, Mats.Shiny, Vector3.zero, new Vector3(0, 0, -40)), 10);
        for (int i = 0; i < Balance.PetCost.Length; i++) { int k = i; Shot("pet" + i, () => { M(Models.PetBody(k), Mats.Char(Color.white, 0.012f), Vector3.zero, new Vector3(0, 152, 0)); M(Models.PetBits(k), Mats.Toon, Vector3.zero, new Vector3(0, 152, 0)); }, 9); }
        Shot("lock", () => M(Models.Padlock, Mats.Shiny, Vector3.zero, new Vector3(0, 20, 0)), 16);
        Shot("sheep", () => { M(Models.SheepBody, Mats.Char(Color.white, 0.014f), Vector3.zero, new Vector3(0, 140, 0)); M(Models.SheepBits, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); }, 16);
        Shot("cow", () => { M(Models.CowBody, Mats.Char(Color.white, 0.016f), Vector3.zero, new Vector3(0, 140, 0)); M(Models.CowBits, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); }, 16);
        Shot("feed", () => M(Models.Nest, Mats.Toon, Vector3.zero, new Vector3(0, 20, 0)), 30);
        Shot("milker", () => Bust(new Look("", "", 0xFFFFFF, 0x4AA8F5, 0x7A4A24, 4, 0)), 10, 0.62f);
        for (int i = 0; i < Barn.Colors.Length; i++)
        {
            int idx = i;
            Shot("worker" + i, () => Bust(new Look("", "", Barn.Colors[idx], 0x4A5568, 0x4B2C16, -1, 0)), 10, 0.6f);
        }
        for (int i = 0; i < Character.Costumes.Length; i++) { int idx = i; Shot("costume" + i, () => Bust(Character.Costumes[idx]), 10, 0.66f); }
        for (int i = 0; i < Character.WorkerOutfits.Length; i++)
        {
            int idx = i;
            Shot("outfit" + i, () => { var o = Character.WorkerOutfits[idx]; Bust(new Look("", "", o.shirt, o.pants, o.hair, o.hat, o.acc)); }, 10, 0.66f);
        }

        // ---- the large pictures of the offer windows and the harvest machine: drawn the same way, only bigger
        {
            var rtSmall = rt; var plainSmall = plain;
            rt = new RenderTexture(BigSize * 2, BigSize * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1, filterMode = FilterMode.Bilinear };
            plain = new RenderTexture(BigSize, BigSize, 0, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt; cur = BigSize;
            Shot("big_farmer", () =>
            {
                var c = Character.Create("w", Character.Costumes[0]);
                c.transform.SetParent(root, false);
                c.transform.localRotation = Quaternion.Euler(0, 166, 0);
                c.pose = Character.Pose.Wave;
                c.Refresh();
                c.SetLayer(Layer);
            }, 8);
            Shot("big_coins", () =>
            {
                // three stacks and a few loose ones in front
                int[] hs = { 5, 8, 4 }; float[] xs = { -0.36f, 0.02f, 0.38f }, zs = { 0.04f, 0.2f, 0f };
                for (int s = 0; s < 3; s++) for (int i = 0; i < hs[s]; i++) M(Models.Coin, Mats.Shiny, new Vector3(xs[s] + (i % 2) * 0.012f, i * 0.072f, zs[s]), new Vector3(0, i * 37f, 0));
                M(Models.Coin, Mats.Shiny, new Vector3(-0.12f, 0.13f, -0.36f), new Vector3(-66, 0, 12));
                M(Models.Coin, Mats.Shiny, new Vector3(0.3f, 0.02f, -0.34f), new Vector3(-14, 0, 6));
                M(Models.Coin, Mats.Shiny, new Vector3(-0.52f, 0.0f, -0.3f), new Vector3(-8, 30, -4));
            }, 24);
            Shot("big_gems", () =>
            {
                M(Models.Gem, Mats.Gem, new Vector3(0, 0.06f, 0), new Vector3(-12, 28, 0), 1.5f);
                M(Models.Gem, Mats.Gem, new Vector3(-0.33f, -0.08f, -0.14f), new Vector3(-14, -24, 12));
                M(Models.Gem, Mats.Gem, new Vector3(0.34f, -0.1f, -0.1f), new Vector3(-10, 60, -10), 0.9f);
            }, 20);
            Shot("big_coin", () => M(Models.Coin, Mats.Shiny, Vector3.zero, new Vector3(-62, 0, 14)), 14);
            Shot("big_gem", () => M(Models.Gem, Mats.Gem, Vector3.zero, new Vector3(-12, 28, 0)), 20);
            Shot("big_gift", () => M(Models.Gift, Mats.Toon, Vector3.zero, new Vector3(0, 30, 0)), 24);
            Shot("big_chest", () => M(Models.ChestOpen(2), Mats.Shiny, Vector3.zero, new Vector3(0, 28, 0)), 22);
            Shot("big_tractor", () => { M(Models.TractorBody, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); M(Models.TractorReel, Mats.Toon, Quaternion.Euler(0, 140, 0) * new Vector3(0, 0.5f, 1.55f), new Vector3(0, 140, 0)); }, 18);
            for (int i = 0; i < Character.Costumes.Length; i++) if (Character.Costumes[i].rarity == 3) { int idx = i; Shot("big_costume" + i, () => Bust(Character.Costumes[idx]), 10, 0.66f); }
            cur = Size;
            cam.targetTexture = null;
            rt.Release(); UnityEngine.Object.Destroy(rt);
            plain.Release(); UnityEngine.Object.Destroy(plain);
            rt = rtSmall; plain = plainSmall;
        }

        cam.targetTexture = null;
        UnityEngine.Object.Destroy(camGo);
        UnityEngine.Object.Destroy(root.gameObject);
        rt.Release();
        UnityEngine.Object.Destroy(rt);
        plain.Release();
        UnityEngine.Object.Destroy(plain);
    }

    /// <summary>Renders the store / launcher icon: the farmer waving in front of the crops.</summary>
    public static Texture2D AppIcon(int size)
    {
        var camGo = new GameObject("AppIconCam");
        var c = camGo.AddComponent<Camera>();
        c.enabled = false; c.orthographic = true; c.orthographicSize = 1.36f;
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Mats.Hex(0x2FB8E0);
        c.cullingMask = 1 << Layer; c.allowHDR = false; c.nearClipPlane = 0.1f; c.farClipPlane = 60f;
        var data = c.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false; data.renderShadows = false;
        var tex = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        c.targetTexture = tex;
        var r = new GameObject("AppIconRoot").transform;
        r.position = new Vector3(40, -300, 0);
        root = r;

        var sky = new MeshB();
        // vertical gradient backdrop
        for (int i = 0; i < 40; i++)
        {
            float k = i / 39f;
            sky.C(Color32.Lerp(MeshB.H(0x9BE8FF), MeshB.H(0x2A86F5), k));
            sky.Box(new Vector3(0, -1.2f + i * 0.09f, 9f), new Vector3(8, 0.095f, 0.1f));
        }
        M(sky.ToMesh("sky"), Mats.Flat, Vector3.zero, Vector3.zero);
        for (int i = 0; i < 3; i++) M(Models.Cloud(i), Mats.Toon, new Vector3(-1.25f + i * 1.25f, 1.15f + (i % 2) * 0.4f, 7f), new Vector3(0, 0, 0), 0.13f + i * 0.02f);
        var hill = new MeshB();
        hill.C(0x7ED957); hill.Sphere(new Vector3(0, -3.6f, 1.2f), new Vector3(4.2f, 3.6f, 3.2f), 40, 20);
        hill.C(0x62BF45); hill.Sphere(new Vector3(1.6f, -3.3f, 2.6f), new Vector3(3.2f, 3.6f, 2.2f), 32, 16);
        M(hill.ToMesh("hill"), Mats.Toon, Vector3.zero, Vector3.zero);
        M(Models.Palm(3), Mats.Toon, new Vector3(-1.25f, -0.6f, 1.6f), new Vector3(0, 200, 0), 0.72f);
        M(Models.Crop(Item.Pineapple, true), Mats.Toon, new Vector3(0.85f, -0.42f, 0.7f), new Vector3(0, 10, 4), 1.9f);
        M(Models.Crop(Item.Lavender, true), Mats.Toon, new Vector3(1.12f, -0.58f, 0.2f), new Vector3(0, -14, 8), 1.5f);
        M(Models.Crop(Item.Carrot, true), Mats.Toon, new Vector3(-0.92f, -0.52f, 0.2f), new Vector3(0, 60, -6), 2.0f);
        M(Models.ItemMesh(Item.Strawberry), Mats.Toon, new Vector3(0.52f, -0.4f, -0.5f), new Vector3(10, 0, 12), 1.7f);
        M(Models.ItemMesh(Item.Orange), Mats.Toon, new Vector3(-0.55f, -0.36f, -0.45f), new Vector3(0, 20, -6), 1.8f);
        var ch = Character.Create("hero", Character.Costumes[0], 1.38f);
        ch.transform.SetParent(r, false);
        ch.transform.localPosition = new Vector3(0, -0.72f, 0);
        ch.transform.localRotation = Quaternion.Euler(0, 172, 0);
        ch.pose = Character.Pose.Wave;
        ch.Refresh();
        foreach (var rr in r.GetComponentsInChildren<Renderer>()) { rr.gameObject.layer = Layer; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        Quaternion rot = Quaternion.Euler(6, 0, 0);
        c.transform.rotation = rot;
        c.transform.position = r.position + new Vector3(0, 0.5f, 0) - rot * Vector3.forward * 20f;
        c.Render(); c.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = tex;
        var outTex = new Texture2D(size, size, TextureFormat.RGB24, false);
        outTex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        outTex.Apply();
        RenderTexture.active = prev;
        c.targetTexture = null;
        UnityEngine.Object.Destroy(camGo); UnityEngine.Object.Destroy(r.gameObject);
        tex.Release(); UnityEngine.Object.Destroy(tex);
        return outTex;
    }

    static void Bust(Look look)
    {
        var c = Character.Create("w", look);
        c.transform.SetParent(root, false);
        c.transform.localRotation = Quaternion.Euler(0, 162, 0);
        c.Refresh();
        c.SetLayer(Layer);
    }

    /// <summary>Renders the icon camera and returns the picture as pixels (shrunk to icon size on the way).</summary>
    static Color32[] Grab(Texture2D tex)
    {
        cam.Render();
        Graphics.Blit(rt, plain);
        RenderTexture.active = plain;
        tex.ReadPixels(new Rect(0, 0, cur, cur), 0, 0);
        return tex.GetPixels32();
    }

    static void Shot(string key, Action build, float pitch, float top = 1f)
    {
        for (int i = root.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(root.GetChild(i).gameObject);
        build();
        bool first = true; Bounds b = new Bounds();
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            r.gameObject.layer = Layer;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        if (top < 1f)
        {
            // keep only the upper part (head and shoulders portraits)
            float h = b.size.y * top;
            b = new Bounds(new Vector3(b.center.x, b.max.y - h * 0.5f, b.center.z), new Vector3(h, h, b.size.z));
        }
        Quaternion rot = Quaternion.Euler(pitch, 0, 0);
        cam.transform.rotation = rot;
        cam.transform.position = b.center - rot * Vector3.forward * 15f;
        // fit the bounds' corners into the view
        float ext = 0.01f;
        for (int i = 0; i < 8; i++)
        {
            Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 l = Quaternion.Inverse(rot) * (c - b.center);
            ext = Mathf.Max(ext, Mathf.Max(Mathf.Abs(l.x), Mathf.Abs(l.y)));
        }
        cam.orthographicSize = ext * 1.08f;

        var prev = RenderTexture.active;
        // when icons are drawn again, the same textures are filled, so every sprite already on screen updates by itself
        Sprite old;
        Texture2D tex = cache.TryGetValue(key, out old) && old != null ? old.texture : new Texture2D(cur, cur, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "icon_" + key };
        Color32[] px;
        if (!matte)
        {
            cam.backgroundColor = new Color(0, 0, 0, 0);
            px = Grab(tex);
            // the render is premultiplied against black: undo that so edges stay clean
            for (int i = 0; i < px.Length; i++)
            {
                Color32 p = px[i];
                if (p.a > 0 && p.a < 255) { float k = 255f / p.a; p.r = (byte)Mathf.Min(255, p.r * k); p.g = (byte)Mathf.Min(255, p.g * k); p.b = (byte)Mathf.Min(255, p.b * k); px[i] = p; }
            }
        }
        else
        {
            cam.backgroundColor = Color.black; px = Grab(tex);
            cam.backgroundColor = Color.white; var onWhite = Grab(tex);
            for (int i = 0; i < px.Length; i++)
            {
                Color32 k = px[i], w = onWhite[i];
                // where the picture covers the pixel the two renders agree; where it does not, they differ by the whole background
                int diff = ((w.r - k.r) + (w.g - k.g) + (w.b - k.b)) / 3;
                int alpha = Mathf.Clamp(255 - diff, 0, 255);
                if (alpha <= 2) { px[i] = new Color32(0, 0, 0, 0); continue; }
                float f = 255f / alpha;
                px[i] = new Color32((byte)Mathf.Min(255, k.r * f), (byte)Mathf.Min(255, k.g * f), (byte)Mathf.Min(255, k.b * f), (byte)alpha);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        RenderTexture.active = prev;
        if (old == null) cache[key] = Sprite.Create(tex, new Rect(0, 0, cur, cur), new Vector2(0.5f, 0.5f), 100);
    }
}
