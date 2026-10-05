using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Procedural UI sprites and small factory helpers. No image files are needed.</summary>
public static class UIKit
{
    public static Font Font;
    public static Sprite Round, Soft, Dot, RingSp, Gear, Map, Cross, Check, Bolt, Grad, Play, Pointer, WheelSp;

    public static readonly Color Ink = new Color32(0x4A, 0x34, 0x26, 255);
    public static readonly Color Cream = new Color32(0xFF, 0xF8, 0xE7, 255);
    public static readonly Color Teal = new Color32(0x1F, 0xB5, 0xA8, 255);
    public static readonly Color TealDark = new Color32(0x14, 0x8A, 0x80, 255);
    public static readonly Color Orange = new Color32(0xFF, 0xB0, 0x2E, 255);
    public static readonly Color OrangeDark = new Color32(0xD9, 0x8A, 0x10, 255);
    public static readonly Color Green = new Color32(0x4C, 0xD1, 0x5A, 255);
    public static readonly Color GreenDark = new Color32(0x2F, 0xA5, 0x44, 255);
    public static readonly Color Grey = new Color32(0xA9, 0xAC, 0xB6, 255);
    public static readonly Color GreyDark = new Color32(0x7F, 0x82, 0x8E, 255);
    public static readonly Color Pink = new Color32(0xFF, 0x6B, 0x5A, 255);
    public static readonly Color PinkDark = new Color32(0xD1, 0x4A, 0x3C, 255);
    public static readonly Color Blue = new Color32(0x35, 0xA8, 0xFF, 255);
    public static readonly Color BlueDark = new Color32(0x1C, 0x7F, 0xD6, 255);

    const int R = 48;

    public static void Init()
    {
        if (Font != null) return;
        Font = Resources.Load<Font>("Fonts/Game");
        if (Font == null) Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Round = Sliced(Draw(R * 2 + 4, R * 2 + 4, (x, y) => 0.5f - SdBox(x, y, R + 2, R + 2, R)), R + 1);
        const int blur = 28;
        int ss = (R + blur) * 2 + 4;
        Soft = Sliced(Draw(ss, ss, (x, y) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(-SdBox(x, y, R + 2, R + 2, R) / blur + 0.15f)) * 0.9f), R + blur + 1);
        Dot = Plain(Draw(128, 128, (x, y) => 0.5f - (Mathf.Sqrt(x * x + y * y) - 62f)));
        RingSp = Plain(Draw(128, 128, (x, y) => 0.5f - (Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 55f) - 7f)));
        Gear = Plain(Draw(128, 128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            float tooth = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Cos(a * 8f) * 2.2f + 0.5f));
            float outer = d - (40f + tooth * 15f);
            return 0.5f - Mathf.Max(outer, 18f - d);
        }));
        Map = Plain(Draw(128, 128, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);
            float sd = 999f;
            float[] xs = { -46, -15, 15, 46 };
            float[] off = { 10, -10, 10, -10 };
            for (int i = 0; i < 4; i++)
            {
                sd = Mathf.Min(sd, Seg(p, new Vector2(xs[i], -36 + off[i]), new Vector2(xs[i], 36 + off[i])));
                if (i < 3)
                {
                    sd = Mathf.Min(sd, Seg(p, new Vector2(xs[i], 36 + off[i]), new Vector2(xs[i + 1], 36 + off[i + 1])));
                    sd = Mathf.Min(sd, Seg(p, new Vector2(xs[i], -36 + off[i]), new Vector2(xs[i + 1], -36 + off[i + 1])));
                }
            }
            return 0.5f - (sd - 5.5f);
        }));
        Cross = Plain(Draw(96, 96, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);
            return 0.5f - (Mathf.Min(Seg(p, new Vector2(-24, -24), new Vector2(24, 24)), Seg(p, new Vector2(-24, 24), new Vector2(24, -24))) - 9f);
        }));
        Check = Plain(Draw(96, 96, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);
            return 0.5f - (Mathf.Min(Seg(p, new Vector2(-28, 0), new Vector2(-8, -20)), Seg(p, new Vector2(-8, -20), new Vector2(28, 22))) - 9f);
        }));
        Play = Plain(Draw(64, 64, (x, y) => 0.5f + Mathf.Min(x + 18f, (22f - x) * 0.62f - Mathf.Abs(y))));              // triangle pointing right
        Pointer = Plain(Draw(96, 96, (x, y) => 0.5f + Mathf.Min(36f - y, (y + 36f) * 0.6f - Mathf.Abs(x))));           // triangle pointing down
        WheelSp = MakeWheel(512);
        Bolt = Plain(Draw(96, 96, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);
            float sd = Mathf.Min(Seg(p, new Vector2(10, 38), new Vector2(-16, -2)), Mathf.Min(Seg(p, new Vector2(-16, -2), new Vector2(14, 4)), Seg(p, new Vector2(14, 4), new Vector2(-10, -38))));
            return 0.5f - (sd - 8f);
        }));
        var gt = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) for (int x = 0; x < 4; x++) gt.SetPixel(x, y, new Color(1, 1, 1, y / 63f));
        gt.Apply();
        Grad = Sprite.Create(gt, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), 100);
    }

    /// <summary>Lucky wheel: eight coloured segments (segment 0 is centred at the top, the rest follow clockwise) and a gold rim.</summary>
    static Sprite MakeWheel(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color32[] cols = { new Color32(0xFF, 0x9A, 0x2E, 255), new Color32(0x1F, 0xB5, 0xA8, 255), new Color32(0xFF, 0x6B, 0x8A, 255), new Color32(0x35, 0x8E, 0xF0, 255),
                           new Color32(0xF2, 0xB8, 0x1F, 255), new Color32(0x4C, 0xC1, 0x5A, 255), new Color32(0x9B, 0x5F, 0xE8, 255), new Color32(0xF0, 0x4A, 0x4A, 255) };
        var px = new Color32[size * size];
        float R = size * 0.5f - 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - size * 0.5f, dy = y + 0.5f - size * 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                float c = (90f - Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 360f + 22.5f) % 360f;
                Color col = cols[(int)(c / 45f) % 8];
                float toEdge = Mathf.Min(c % 45f, 45f - c % 45f) * Mathf.Deg2Rad * d;        // pixels to the nearest divider
                col = Color.Lerp(Color.white, col, Mathf.Clamp01(toEdge - 1.5f));
                col = Color.Lerp(col, col * 0.86f, Mathf.Clamp01((d - R * 0.55f) / (R * 0.45f)) * 0.5f);
                if (d > R - 16f) col = Color.Lerp(col, new Color32(0xFF, 0xC9, 0x28, 255), Mathf.Clamp01(d - (R - 16f)));
                col.a = Mathf.Clamp01(R - d + 0.5f);
                px[y * size + x] = col;
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Plain(tex);
    }

    static float SdBox(float x, float y, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(x) - (hx - r), qy = Mathf.Abs(y) - (hy - r);
        float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }

    static float Seg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a, ap = p - a;
        float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
        return (ap - ab * t).magnitude;
    }

    /// <summary>Rasterises a white shape; f returns coverage (alpha) for pixel offsets from the centre.</summary>
    static Texture2D Draw(int w, int h, Func<float, float, float> f)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(f(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f)) * 255f));
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    static Sprite Plain(Texture2D t) { return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100); }
    static Sprite Sliced(Texture2D t, int border) { return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border)); }

    // ------------------------------------------------------------------ layout helpers
    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Fill(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Img(RectTransform rt, Sprite sp, Color col, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sp; img.color = col; img.raycastTarget = raycast;
        return img;
    }

    /// <summary>Rounded panel with the given corner radius (canvas units).</summary>
    public static Image Panel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color col, float radius = 40, bool raycast = false)
    {
        var rt = Rect(name, parent, anchor, pivot, pos, size);
        var img = Img(rt, Round, col, raycast);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = R / Mathf.Max(1f, radius);
        return img;
    }

    public static Image Shadow(Transform parent, Vector2 size, float radius = 40, float alpha = 0.22f)
    {
        var rt = Rect("shadow", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -8), size + new Vector2(44, 44));
        var img = Img(rt, Soft, new Color(0.05f, 0.1f, 0.3f, alpha));
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = (R + 28) / Mathf.Max(1f, radius + 22);
        // a child normally draws over its parent; a nested canvas one order lower puts the shadow underneath
        var cv = rt.gameObject.AddComponent<Canvas>();
        cv.overrideSorting = true;
        cv.sortingOrder = 9;
        return img;
    }

    public static Image Icon(string name, Transform parent, Sprite sp, Vector2 pos, float size, Color? col = null)
    {
        var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
        var img = Img(rt, sp, col ?? Color.white);
        img.preserveAspect = true;
        return img;
    }

    public static Text Label(string name, Transform parent, string text, int size, Color col, TextAnchor align, Vector2 pos, Vector2 box)
    {
        var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font; t.fontSize = size; t.color = col; t.alignment = align; t.text = text; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    /// <summary>Small floating label in the world (storage counter, tree timer). Rotate its root to face the camera.</summary>
    public static Text WorldTag(Transform parent, Vector3 pos, out Transform root)
    {
        var go = new GameObject("tag");
        go.transform.SetParent(parent, false);
        var cv = go.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace;
        cv.sortingOrder = 5;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(400, 130);
        rt.localScale = Vector3.one * 0.0052f;
        rt.position = pos;
        root = rt;
        var bg = Panel("bg", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250, 104), Cream, 52);
        return Label("t", bg.transform, "", 70, Ink, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(250, 104));
    }

    /// <summary>Chunky "3D" button: darker lip underneath, face on top that sinks when pressed.</summary>
    public static Button Button(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color face, Color lip, float radius, Action onClick, out RectTransform faceRt)
    {
        var root = Panel(name, parent, anchor, pivot, pos, size, lip, radius, true);
        var f = Panel("face", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 5), size - new Vector2(0, 10), face, radius);
        var gloss = Panel("gloss", f.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -5), new Vector2(size.x - 14, (size.y - 10) * 0.42f), new Color(1, 1, 1, 0.2f), radius * 0.8f);
        faceRt = (RectTransform)f.transform;
        var btn = root.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        var press = root.gameObject.AddComponent<PressFx>();
        press.face = faceRt;
        btn.onClick.AddListener(() => { Sfx.Tap(); if (onClick != null) onClick(); });
        return btn;
    }
}

/// <summary>Sinks a button's face while it is held.</summary>
public class PressFx : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
{
    public RectTransform face;
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (face) face.anchoredPosition = new Vector2(0, -1); }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { if (face) face.anchoredPosition = new Vector2(0, 5); }
}

/// <summary>Button that reports press and release, for actions that repeat while held.</summary>
public class HoldButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
{
    public Action down, up;
    bool held;
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { held = true; if (down != null) down(); }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { Release(); }
    void OnDisable() { Release(); }
    void Release() { if (!held) return; held = false; if (up != null) up(); }
}

/// <summary>Renders the 3D models into small sprites so HUD icons always match the world art.</summary>
public static class Icons
{
    const int Layer = 31;
    const int Size = 192;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Camera cam;
    static RenderTexture rt;
    static Transform root;

    public static Sprite Get(string key)
    {
        Sprite s;
        return cache.TryGetValue(key, out s) ? s : null;
    }

    public static Sprite Of(Item i) { return Get("item" + (int)i); }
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
        if (cache.Count > 0) return;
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
        rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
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
        for (int i = 0; i < Models.ItemCount; i++)
        {
            Item it = (Item)i;
            Vector3 e = it == Item.Carrot ? new Vector3(0, 0, 35) : it == Item.Lavender ? new Vector3(0, 0, -25) : (it == Item.Fish || it == Item.GoldFish) ? new Vector3(0, 100, 0) : new Vector3(0, 25, 0);
            Shot("item" + i, () => M(Models.ItemMesh(it), Mats.Toon, Vector3.zero, e), 20);
        }
        Shot("seed", () => M(Models.SeedBag, Mats.Toon, Vector3.zero, new Vector3(0, 18, -6)), 16);
        Shot("scythe", () => M(Models.Scythe, Mats.Toon, Vector3.zero, new Vector3(0, 0, 0)), 14);
        Shot("drop", () => M(Models.Drop, Mats.Shiny, Vector3.zero, Vector3.zero), 12);
        Shot("tree", () => M(Models.Tree(2, true), Mats.Toon, Vector3.zero, Vector3.zero), 16);
        Shot("rod", () => { M(Models.Rod, Mats.Toon, Vector3.zero, new Vector3(0, 0, -32)); M(Models.ItemMesh(Item.Fish), Mats.Toon, new Vector3(0.55f, 0.35f, 0), new Vector3(0, 100, 60), 1.5f); }, 12);
        Shot("bucket", () => { M(Models.Bucket, Mats.Shiny, Vector3.zero, Vector3.zero); M(Models.MilkDisc, Mats.Toon, new Vector3(0, 0.3f, 0), Vector3.zero, 1.27f); }, 28);
        Shot("gift", () => M(Models.Gift, Mats.Toon, Vector3.zero, new Vector3(0, 30, 0)), 24);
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
        Shot("beekeeper", () => Bust(new Look("", "", 0xFFF6E0, 0xF2C94C, 0x4B2C16, 0, 1)), 10, 0.66f);
        for (int i = 0; i < Factory.Inputs.Length; i++) { int idx = i; Shot("fac" + i, () => M(Models.Factory(idx, 0), Mats.Toon, Vector3.zero, new Vector3(0, 25, 0)), 20); }
        Shot("oven", () => M(Models.Bakery, Mats.Toon, Vector3.zero, new Vector3(0, 25, 0)), 20);
        Shot("farmhand0", () => Bust(new Look("", "", 0x7BD957, 0x8A5A34, 0x4B2C16, 0, 0)), 10, 0.66f);
        Shot("farmhand1", () => Bust(new Look("", "", 0xFFB830, 0x2B4FA8, 0x2B2B38, 8, 3)), 10, 0.66f);
        Shot("basket", () => M(Models.Basket, Mats.Toon, Vector3.zero, new Vector3(0, 20, 0)), 26);
        Shot("wardrobe", () =>
        {
            M(Models.Hat(7), Mats.Toon, new Vector3(-0.12f, 0.3f, 0), new Vector3(8, 0, 14), 1.15f);
            M(Models.Hat(0), Mats.Toon, new Vector3(0.14f, 0.02f, -0.2f), new Vector3(-10, 20, -8), 1.1f);
            M(Models.Acc(2), Mats.Toon, new Vector3(0.02f, -0.36f, -0.5f), new Vector3(-20, 0, 0), 1.7f);
        }, 24);
        Shot("stall", () => M(Models.Stall, Mats.Toon, Vector3.zero, new Vector3(0, 28, 0)), 22);
        Shot("tractor", () => { M(Models.TractorBody, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); M(Models.TractorReel, Mats.Toon, Quaternion.Euler(0, 140, 0) * new Vector3(0, 0.5f, 1.55f), new Vector3(0, 140, 0)); }, 18);
        Shot("crate", () => M(Models.Storage(3), Mats.Toon, Vector3.zero, new Vector3(0, 28, 0)), 24);
        Shot("machine", () => M(Models.MilkMachine, Mats.Toon, Vector3.zero, new Vector3(0, 25, 0)), 22);
        Shot("hen", () => { M(Models.ChickenBody, Mats.Char(Color.white, 0.012f), Vector3.zero, new Vector3(0, 140, 0)); M(Models.ChickenBits, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); }, 16);
        Shot("duck", () => { M(Models.DuckBody, Mats.Char(Color.white, 0.012f), Vector3.zero, new Vector3(0, 140, 0)); M(Models.DuckBits, Mats.Toon, Vector3.zero, new Vector3(0, 140, 0)); }, 16);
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
            Shot("outfit" + i, () => { var o = Character.WorkerOutfits[idx]; Bust(new Look("", "", Barn.Colors[idx % Barn.Colors.Length], o.pants, o.hair, o.hat, o.acc)); }, 10, 0.66f);
        }

        cam.targetTexture = null;
        UnityEngine.Object.Destroy(camGo);
        UnityEngine.Object.Destroy(root.gameObject);
        rt.Release();
        UnityEngine.Object.Destroy(rt);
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
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "icon_" + key };
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        // the render is premultiplied against black: undo that so edges stay clean
        var px = tex.GetPixels32();
        for (int i = 0; i < px.Length; i++)
        {
            Color32 p = px[i];
            if (p.a > 0 && p.a < 255) { float k = 255f / p.a; p.r = (byte)Mathf.Min(255, p.r * k); p.g = (byte)Mathf.Min(255, p.g * k); p.b = (byte)Mathf.Min(255, p.b * k); px[i] = p; }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        RenderTexture.active = prev;
        cache[key] = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100);
    }
}
