using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Procedural UI sprites and small factory helpers. No image files are needed.</summary>
public static class UIKit
{
    public static Font Font;
    public static Sprite Ticket;
    public static Sprite Round, Soft, Dot, RingSp, Gear, Map, Cross, Check, Bolt, Grad, Play, Pointer, WheelSp, Star, Clock, Paw, Wave, TreeSp, Barn;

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
        // a paw print: one pad and four toes
        Paw = Plain(Draw(128, 128, (x, y) =>
        {
            float d = 26f - Mathf.Sqrt(x * x * 0.72f + (y + 20f) * (y + 20f) * 1.25f);
            float[] tx = { -36f, -13f, 13f, 36f }, ty = { 6f, 28f, 28f, 6f };
            for (int i = 0; i < 4; i++) d = Mathf.Max(d, 13.5f - Mathf.Sqrt((x - tx[i]) * (x - tx[i]) + (y - ty[i]) * (y - ty[i]) * 0.8f));
            return 0.5f + d;
        }));
        // two rolling waves
        Wave = Plain(Draw(128, 128, (x, y) =>
        {
            float a = 8f - Mathf.Abs(y - 16f - Mathf.Sin(x * 0.11f) * 10f), c = 8f - Mathf.Abs(y + 18f - Mathf.Sin(x * 0.11f) * 10f);
            return 0.5f + Mathf.Min(Mathf.Max(a, c), 52f - Mathf.Abs(x));
        }));
        // a fir tree: three tiers and a trunk
        TreeSp = Plain(Draw(128, 128, (x, y) =>
        {
            float d = Mathf.Min(8f - Mathf.Abs(x), Mathf.Min(y + 54f, -26f - y) + 8f);
            for (int i = 0; i < 3; i++) { float top = 52f - i * 22f, h = 34f, w = 22f + i * 9f; float yy = top - y; if (yy >= 0 && yy <= h) d = Mathf.Max(d, yy / h * w - Mathf.Abs(x)); }
            return 0.5f + d;
        }));
        // a barn: a box under a pitched roof
        Barn = Plain(Draw(128, 128, (x, y) => 0.5f + Mathf.Max(Mathf.Min(38f - Mathf.Abs(x), Mathf.Min(y + 44f, 8f - y)), Mathf.Min(y - 4f, (50f - y) * 1.15f - Mathf.Abs(x) + 2f))));
        WheelSp = MakeWheel(640);
        Star = Plain(Draw(128, 128, (x, y) => 0.5f - (SdStar(new Vector2(x, y - 4f), 50f, 0.52f) - 6f)));                 // five points, softened corners
        Clock = Plain(Draw(96, 96, (x, y) =>
        {
            Vector2 p = new Vector2(x, y);
            float ring = Mathf.Abs(p.magnitude - 36f) - 5f;
            float hands = Mathf.Min(Seg(p, Vector2.zero, new Vector2(0, 22)), Seg(p, Vector2.zero, new Vector2(15, -8))) - 4.5f;
            return 0.5f - Mathf.Min(ring, hands);
        }));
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
        Ticket = MakeTicket(256, 168);
    }

    /// <summary>A lucky-card ticket: a golden stub with round notches in its sides, a torn line, and a white star.</summary>
    static Sprite MakeTicket(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        Color edge = new Color32(0xC0, 0x62, 0x10, 255), hi = new Color32(0xFF, 0xDE, 0x58, 255), lo = new Color32(0xFF, 0x96, 0x2A, 255), pale = new Color32(0xFF, 0xF2, 0xC6, 255);
        float hw = w * 0.5f - 4f, hh = h * 0.5f - 10f, cut = -w * 0.2f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x + 0.5f - w * 0.5f, fy = y + 0.5f - h * 0.5f;
                float d = SdBox(fx, fy, hw, hh, 22f);
                float notch = Mathf.Min(new Vector2(fx - hw, fy).magnitude, new Vector2(fx + hw, fy).magnitude) - 24f;
                d = Mathf.Max(d, -notch);
                if (d > 1f) { px[y * w + x] = new Color32(0, 0, 0, 0); continue; }
                Color c = Color.Lerp(lo, hi, (fy + hh) / (2f * hh));
                if (d > -9f) c = edge;
                else
                {
                    if (Mathf.Abs(fx - cut) < 2.6f && Mathf.Repeat(fy, 16f) < 9f) c = pale;           // the torn line
                    float st = SdStar(new Vector2(fx - w * 0.14f, fy - 2f), 40f, 0.5f);
                    if (st < 0f) c = Color.Lerp(c, Color.white, Mathf.Clamp01(-st));
                    float dot = new Vector2(fx - (cut - w * 0.13f), fy).magnitude - 13f;            // a round hole on the stub
                    if (dot < 0f) c = Color.Lerp(c, pale, Mathf.Clamp01(-dot));
                }
                c.a = Mathf.Clamp01(0.5f - d);
                px[y * w + x] = c;
            }
        tex.SetPixels32(px); tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
    }

    /// <summary>The lucky wheel: sixteen bright slices (slice 0 centred at the top, the rest clockwise), each lighter
    /// towards the middle, parted by thin gold lines, inside a thick gold rim that is lit from above. The light bulbs on
    /// the rim are not drawn here: the wheel window puts them on (so that they can blink).</summary>
    public const int WheelSlices = 16;
    public const float WheelRim = 0.84f;        // where the slices end, as a share of the radius (the gold rim is outside it)
    static Sprite MakeWheel(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        Color32[] cols = { new Color32(0xF0, 0x3E, 0x4E, 255), new Color32(0xFF, 0x96, 0x1E, 255), new Color32(0x2E, 0xB8, 0x4A, 255), new Color32(0x2F, 0x86, 0xEE, 255),
                           new Color32(0xB0, 0x4C, 0xE6, 255), new Color32(0xFF, 0xC4, 0x1C, 255), new Color32(0x16, 0xB4, 0xB0, 255), new Color32(0xFF, 0x5A, 0xA8, 255) };
        Color gold = new Color32(0xFF, 0xD2, 0x3A, 255), goldHi = new Color32(0xFF, 0xF2, 0x9A, 255), goldLo = new Color32(0xC8, 0x82, 0x10, 255), edge = new Color32(0x8E, 0x4E, 0x08, 255);
        var px = new Color32[size * size];
        float R = size * 0.5f - 2f, inner = R * WheelRim, step = 360f / WheelSlices;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - size * 0.5f, dy = y + 0.5f - size * 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                Color col;
                if (d < inner)
                {
                    float c = (90f - Mathf.Atan2(dy, dx) * Mathf.Rad2Deg + 360f + step * 0.5f) % 360f;
                    int k = (int)(c / step) % WheelSlices;
                    Color sc = cols[k % cols.Length];
                    float r = d / inner;
                    col = Color.Lerp(Color.Lerp(Color.white, sc, 0.55f), sc, Mathf.Clamp01(r * 1.6f));        // lighter in the middle
                    col = Color.Lerp(col, Shade(sc, 0.8f), Mathf.Clamp01((r - 0.82f) / 0.18f));                     // a darker band by the rim
                    float toEdge = Mathf.Min(c % step, step - c % step) * Mathf.Deg2Rad * d;                         // pixels to the nearest divider
                    col = Color.Lerp(gold, col, Mathf.Clamp01(toEdge - 2.2f));
                    col = Color.Lerp(edge, col, Mathf.Clamp01(inner - 3f - d));                                       // a dark line inside the rim
                }
                else
                {
                    float lit = Mathf.Clamp01(0.5f + dy / R * 0.6f);                                                  // lit from above
                    col = Color.Lerp(goldLo, goldHi, lit);
                    float mid = (d - inner) / (R - inner);
                    col = Color.Lerp(col, gold, 1f - Mathf.Abs(mid - 0.5f) * 2f);
                    if (d > R - 4f) col = Color.Lerp(col, edge, Mathf.Clamp01(d - (R - 4f)));
                }
                col.a = Mathf.Clamp01(R - d + 0.5f);
                px[y * size + x] = col;
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Plain(tex);
    }
    static Color Shade(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

    static float SdBox(float x, float y, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(x) - (hx - r), qy = Mathf.Abs(y) - (hy - r);
        float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }

    /// <summary>Signed distance to a five-pointed star of outer radius r (rf sets how deep the notches go).</summary>
    static float SdStar(Vector2 p, float r, float rf)
    {
        Vector2 k1 = new Vector2(0.809016994375f, -0.587785252292f), k2 = new Vector2(-k1.x, k1.y);
        p.x = Mathf.Abs(p.x);
        p -= 2f * Mathf.Max(Vector2.Dot(k1, p), 0f) * k1;
        p -= 2f * Mathf.Max(Vector2.Dot(k2, p), 0f) * k2;
        p.x = Mathf.Abs(p.x);
        p.y -= r;
        Vector2 ba = rf * new Vector2(-k1.y, k1.x) - new Vector2(0, 1);
        float h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0f, r);
        return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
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
        btn.onClick.AddListener(() => { Sfx.Tap(); Haptics.Light(); if (onClick != null) onClick(); });
        return btn;
    }
}
