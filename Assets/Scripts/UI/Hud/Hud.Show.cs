using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Colours a text from its top to its bottom.</summary>
public class TextGrad : BaseMeshEffect
{
    public Color top = Color.white, bottom = Color.white;
    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;
        var v = new UIVertex();
        for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); v.color = (i % 4) < 2 ? top : bottom; vh.SetUIVertex(v, i); }
    }
}

/// <summary>Runs a little animation on a piece of the screen for as long as it lives (f gets the seconds gone by).</summary>
public class UiLoop : MonoBehaviour
{
    public Action<float> f; float t;
    void Update() { t += Game.RealDt; if (f != null) f(t); }
}

/// <summary>
/// The showy look of the offers and the harvest machine: a dark violet backdrop, a tall card with a coloured scene in
/// it, fat outlined titles, big pictures with fat numbers, a scalloped red badge, a glossy green price button.
/// </summary>
public partial class Hud
{
    static readonly Color Night = new Color32(0x1A, 0x0A, 0x38, 255), Navy = new Color32(0x14, 0x22, 0x5C, 255);

    static void Loop(Component c, Action<float> f) { c.gameObject.AddComponent<UiLoop>().f = f; }
    static Color Shade(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }
    static string Upper(string s) { return (Loc.Lang == 0 ? s.Replace('i', 'İ').Replace('ı', 'I') : s).ToUpperInvariant(); }
    static void Fit(Text t, float width) { if (t.preferredWidth > width) t.fontSize = Mathf.Max(12, Mathf.FloorToInt(t.fontSize * width / t.preferredWidth)); }

    /// <summary>A fat text: filled (plain, or from one colour down to another), with a thick edge and a drop under it.</summary>
    static Text Chunky(string name, Transform parent, string text, int size, Color fill, Color edge, Vector2 pos, Vector2 box, Color? fill2 = null)
    {
        var t = UIKit.Label(name, parent, text, size, fill, TextAnchor.MiddleCenter, pos, box);
        if (fill2 != null) { var gr = t.gameObject.AddComponent<TextGrad>(); gr.top = fill; gr.bottom = fill2.Value; }
        float d = Mathf.Clamp(size * 0.055f, 2f, 8f);
        var o1 = t.gameObject.AddComponent<Outline>(); o1.effectColor = edge; o1.effectDistance = new Vector2(d, 0.01f);
        var o2 = t.gameObject.AddComponent<Outline>(); o2.effectColor = edge; o2.effectDistance = new Vector2(0.01f, d);
        var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = Shade(edge, 0.7f); sh.effectDistance = new Vector2(0, -d * 1.3f);
        return t;
    }

    /// <summary>Rays of light turning round a point.</summary>
    static RectTransform Rays(Transform parent, Vector2 pos, int n, float len, Color col, float degPerSecond)
    {
        var rays = UIKit.Rect("rays", parent, MC, MC, pos, new Vector2(10, 10));
        for (int i = 0; i < n; i++)
        {
            var r = UIKit.Img(UIKit.Rect("r", rays, MC, new Vector2(0.5f, 0.125f), Vector2.zero, new Vector2(len * 0.42f * 12f / n, len * 1.33f)), UIKit.Pointer, col);
            r.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 360f / n);
        }
        if (degPerSecond != 0) Loop(rays, t => rays.localRotation = Quaternion.Euler(0, 0, t * degPerSecond));
        return rays;
    }

    /// <summary>A soft cloud made of a few white blobs.</summary>
    static void Cloud(Transform parent, Vector2 pos, float size, float alpha = 0.85f)
    {
        var c = UIKit.Rect("cloud", parent, MC, MC, pos, new Vector2(10, 10));
        Color col = new Color(1, 1, 1, alpha);
        UIKit.Icon("a", c, UIKit.Dot, new Vector2(-size * 0.32f, -size * 0.05f), size * 0.5f, col);
        UIKit.Icon("b", c, UIKit.Dot, new Vector2(0, size * 0.1f), size * 0.66f, col);
        UIKit.Icon("c", c, UIKit.Dot, new Vector2(size * 0.34f, -size * 0.04f), size * 0.52f, col);
        var flat = UIKit.Panel("d", c, MC, MC, new Vector2(0, -size * 0.17f), new Vector2(size * 1.1f, size * 0.26f), col, size * 0.13f);
        float x0 = pos.x, ph = pos.y * 0.01f;
        Loop(c, t => c.anchoredPosition = new Vector2(x0 + Mathf.Sin(t * 0.35f + ph) * 26f, pos.y));
    }

    /// <summary>Little stars that twinkle over an area.</summary>
    static void Sparkles(Transform parent, Vector2 centre, Vector2 area, int n, Color col)
    {
        for (int i = 0; i < n; i++)
        {
            var s = UIKit.Icon("spark", parent, UIKit.Star, centre + new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f) * area.x, UnityEngine.Random.Range(-0.5f, 0.5f) * area.y), UnityEngine.Random.Range(22f, 54f), col).rectTransform;
            float ph = UnityEngine.Random.Range(0f, 6.28f), sp = UnityEngine.Random.Range(2.2f, 4.2f);
            Loop(s, t => { float k = Mathf.Max(0f, Mathf.Sin(t * sp + ph)); s.localScale = Vector3.one * k; s.localRotation = Quaternion.Euler(0, 0, t * 40f); });
        }
    }

    /// <summary>Pictures that drift gently up and down (coins round a mascot, and the like).</summary>
    static RectTransform Floater(Transform parent, Sprite sp, Vector2 pos, float size, float tilt)
    {
        var f = UIKit.Icon("float", parent, sp, pos, size).rectTransform;
        f.localRotation = Quaternion.Euler(0, 0, tilt);
        float ph = pos.x * 0.013f + pos.y * 0.007f;
        Loop(f, t => f.anchoredPosition = pos + new Vector2(0, Mathf.Sin(t * 1.7f + ph) * 12f));
        return f;
    }

    /// <summary>The scalloped red badge: "365% more".</summary>
    static RectTransform Burst(Transform parent, Vector2 pos, float size, int percent)
    {
        var b = UIKit.Rect("badge", parent, MC, MC, pos, new Vector2(size, size));
        Color dark = new Color32(0x97, 0x0E, 0x27, 255), red = new Color32(0xEB, 0x26, 0x40, 255);
        for (int pass = 0; pass < 2; pass++)
        {
            float r = size * (pass == 0 ? 0.42f : 0.395f), ds = size * (pass == 0 ? 0.25f : 0.2f);
            for (int i = 0; i < 14; i++) { float a = i * Mathf.PI * 2f / 14f; UIKit.Icon("s", b, UIKit.Dot, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, ds, pass == 0 ? dark : red); }
            UIKit.Icon("d", b, UIKit.Dot, Vector2.zero, r * 2f + ds * 0.25f, pass == 0 ? dark : red);
        }
        var gl = UIKit.Icon("gloss", b, UIKit.Dot, new Vector2(0, size * 0.2f), size * 0.6f, new Color(1, 1, 1, 0.16f)); gl.preserveAspect = false; gl.rectTransform.sizeDelta = new Vector2(size * 0.62f, size * 0.3f);
        string[] parts = string.Format(Loc.T("deal_more"), percent).Split('\n');
        Chunky("p", b, parts[0], Mathf.RoundToInt(size * 0.29f), Color.white, dark, new Vector2(0, size * 0.1f), new Vector2(size, size * 0.4f));
        if (parts.Length > 1) Fit(Chunky("m", b, parts[1], Mathf.RoundToInt(size * 0.135f), new Color32(0xFF, 0xF2, 0xB0, 255), dark, new Vector2(0, -size * 0.13f), new Vector2(size, size * 0.2f)), size * 0.72f);
        b.localRotation = Quaternion.Euler(0, 0, -12f);
        Loop(b, t => { b.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(t * 5f)); b.localRotation = Quaternion.Euler(0, 0, -12f + Mathf.Sin(t * 2.3f) * 3f); });
        return b;
    }

    /// <summary>One thing an offer holds: a big picture with a fat number under it (a soft light behind).</summary>
    RectTransform Loot(Transform parent, Vector2 pos, float size, Sprite sp, string text, int textSize, float delay, Color? tint = null)
    {
        var root = UIKit.Rect("loot", parent, MC, MC, pos, new Vector2(size, size));
        UIKit.Icon("glow", root, UIKit.Dot, Vector2.zero, size * 1.25f, new Color(1, 1, 1, 0.08f));
        UIKit.Icon("i", root, sp, Vector2.zero, size, tint);
        Fit(Chunky("n", root, text, textSize, Color.white, Navy, new Vector2(0, -size * 0.5f), new Vector2(size * 2f, textSize * 1.3f)), size * 1.7f);
        if (!quiet) { root.localScale = Vector3.zero; Tw.Run(0.32f, k => { if (root != null) root.localScale = Vector3.one * k; }, null, 0.2f + delay, Tw.OutBack, root); }
        return root;
    }

    struct LootItem { public Sprite sp; public string text; public Color? tint; }

    /// <summary>What a pack holds, in the order it is shown: emeralds, coins, tokens, boosts, turns of the golden wheel.</summary>
    static List<LootItem> LootOf(Pack p)
    {
        var l = new List<LootItem>();
        if (p.gems > 0) l.Add(new LootItem { sp = Icons.Get("big_gems"), text = Loc.Num(p.gems) });
        if (p.coins > 0) l.Add(new LootItem { sp = Icons.Get("big_coins"), text = Loc.Num(Store.CoinsOf(p)) });
        if (p.tickets > 0) l.Add(new LootItem { sp = UIKit.Ticket, text = "x" + p.tickets });
        if (p.boosts > 0) l.Add(new LootItem { sp = UIKit.Bolt, tint = new Color32(0xFF, 0xD2, 0x2E, 255), text = "x" + p.boosts * Balance.BoostSeconds.Length });
        if (p.goldChests > 0) l.Add(new LootItem { sp = Icons.Get("chest2"), text = "x" + p.goldChests });
        if (p.silverChests > 0) l.Add(new LootItem { sp = Icons.Get("chest1"), text = "x" + p.silverChests });
        if (p.costume >= 0) l.Add(new LootItem { sp = Icons.Get("costume" + p.costume), text = Character.NameOf(Character.Costumes[p.costume]) });
        return l;
    }

    /// <summary>The glossy green pill a price is written on (also used for other big "go" buttons).</summary>
    Button Pill(string name, Transform parent, Vector2 pos, Vector2 size, string text, Action onClick, bool gold = false)
    {
        RectTransform f;
        Color face = gold ? new Color32(0xFF, 0xC4, 0x1F, 255) : new Color32(0x45, 0xCC, 0x30, 255), lip = gold ? new Color32(0xC2, 0x76, 0x00, 255) : new Color32(0x1C, 0x80, 0x1C, 255);
        var b = UIKit.Button(name, parent, MC, MC, pos, size, face, lip, size.y * 0.5f, onClick, out f);
        Fit(Chunky("t", f, text, Mathf.RoundToInt(size.y * 0.44f), Color.white, gold ? (Color)new Color32(0x8A, 0x4A, 0x00, 255) : new Color32(0x12, 0x5C, 0x14, 255), new Vector2(0, 2), size), size.x - 60f);
        // a light that runs over it now and then
        var clip = UIKit.Rect("clip", f, MC, MC, Vector2.zero, size - new Vector2(size.y * 0.5f, 14));
        clip.gameObject.AddComponent<RectMask2D>();
        var glint = UIKit.Img(UIKit.Rect("glint", clip, MC, MC, new Vector2(-size.x, 0), new Vector2(size.y * 0.5f, size.y * 2f)), UIKit.Grad, new Color(1f, 1f, 1f, 0.45f)).rectTransform;
        glint.localRotation = Quaternion.Euler(0, 0, -24f);
        float w = size.x;
        Loop(glint, t => glint.anchoredPosition = new Vector2(-w * 0.7f + Mathf.Repeat(t, 2.8f) / 0.75f * w * 1.4f, 0));
        return b;
    }

    /// <summary>A dark pill with a line of light text (a countdown, the chances).</summary>
    static Text Note(string name, Transform parent, Vector2 pos, Vector2 size, string text, int textSize)
    {
        var p = UIKit.Panel(name, parent, MC, MC, pos, size, new Color(0.06f, 0.02f, 0.16f, 0.62f), size.y * 0.5f);
        var t = UIKit.Label("t", p.transform, text, textSize, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), size);
        Fit(t, size.x - 30f);
        return t;
    }

    /// <summary>
    /// Opens a show window: the screen goes dark violet with light turning behind, and a tall card (a coloured rim
    /// round a scene that runs from one colour at the top to another at the bottom) pops up. Things put in `scene`
    /// are cut off at the card's rounded edge; things put in the returned window are not.
    /// </summary>
    RectTransform OpenShow(string kind, float w, float h, Color top, Color bottom, Color rim, out RectTransform scene, Action onClose = null, float y = 40)
    {
        Shut();
        popupKind = kind; popupModal = true;
        var root = UIKit.Fill("popup_" + kind, popupLayer);
        popup = root.gameObject;
        Action close = onClose ?? Close;
        var d = UIKit.Img(UIKit.Fill("dim", root), null, new Color(0.05f, 0.015f, 0.13f, 0.975f), true);      // (colours are blended in linear light: a veil has to be nearly solid to look dark)
        var db = d.gameObject.AddComponent<Button>(); db.transition = Selectable.Transition.None; db.onClick.AddListener(() => close());
        InputCtl.Locked = true;
        Rays(root, new Vector2(0, y), 14, 1500f, new Color(0.6f, 0.3f, 1f, 0.07f), 7f);
        var win = UIKit.Rect("win", root, MC, MC, new Vector2(0, y), new Vector2(w, h));
        UIKit.Panel("lip", win, MC, MC, new Vector2(0, -12), new Vector2(w, h), Shade(rim, 0.62f), 72);
        UIKit.Panel("rim", win, MC, MC, Vector2.zero, new Vector2(w, h), rim, 72, true);
        var sc = UIKit.Panel("scene", win, MC, MC, Vector2.zero, new Vector2(w - 30, h - 30), bottom, 58);
        sc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        scene = (RectTransform)sc.transform;
        UIKit.Img(UIKit.Fill("grad", scene), UIKit.Grad, top);
        RectTransform face;
        UIKit.Panel("xRim", win, TR, MC, new Vector2(-26, -30), new Vector2(112, 114), Color.white, 56);
        UIKit.Button("x", win, TR, MC, new Vector2(-26, -28), new Vector2(96, 96), new Color32(0xF0, 0x3A, 0x4E, 255), new Color32(0xB0, 0x1C, 0x34, 255), 48, () => close(), out face);
        UIKit.Icon("i", face, UIKit.Cross, Vector2.zero, 58);
        if (!quiet) Tw.Pop(win, 1f, 0.34f);
        return win;
    }

    /// <summary>The name of a show window, fat and in two lines over the card's top edge: the last word big and golden.</summary>
    static void ShowTitle(Transform win, string title, float top)
    {
        string up = Upper(title); int cut = up.LastIndexOf(' ');
        string a = cut > 0 ? up.Substring(0, cut) : null, b = cut > 0 ? up.Substring(cut + 1) : up;
        Color gold = new Color32(0xFF, 0xF0, 0x6A, 255), gold2 = new Color32(0xFF, 0xA8, 0x12, 255), brown = new Color32(0x86, 0x1C, 0x10, 255);
        var big = Chunky("title", win, b, 132, gold, brown, new Vector2(0, top - (a != null ? 50 : 10)), new Vector2(900, 150), gold2);
        Fit(big, 680f);
        if (a != null) Fit(Chunky("title0", win, a, 80, Color.white, new Color32(0x8A, 0x14, 0x6A, 255), new Vector2(0, top + 62), new Vector2(900, 100), new Color32(0xFF, 0xC4, 0xEE, 255)), 700f);
        big.transform.SetAsLastSibling();
    }

    /// <summary>Stars that burst out from a point of a window.</summary>
    static void StarBurst(Transform parent, Vector2 from, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float a = i * 6.283f / n + UnityEngine.Random.Range(-0.2f, 0.2f), far = UnityEngine.Random.Range(220f, 520f);
            var star = UIKit.Icon("star", parent, UIKit.Star, from, UnityEngine.Random.Range(36f, 78f), i % 2 == 0 ? new Color(1f, 0.86f, 0.25f) : Color.white);
            var srt = star.rectTransform; Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Tw.Run(0.9f, q => { if (srt == null) return; srt.anchoredPosition = from + dir * far * Tw.OutCubic(q); srt.localRotation = Quaternion.Euler(0, 0, q * 240f); srt.localScale = Vector3.one * (1f - q * q); }, () => { if (srt != null) Destroy(srt.gameObject); }, 0, null, srt);
        }
    }

    /// <summary>Pictures that rain down over a window (coins after a win).</summary>
    static void Rain(Transform parent, Sprite sp, int n, float width, float top, float fall)
    {
        for (int i = 0; i < n; i++)
        {
            float x = UnityEngine.Random.Range(-0.5f, 0.5f) * width, sx = UnityEngine.Random.Range(-90f, 90f), size = UnityEngine.Random.Range(60f, 110f), spin = UnityEngine.Random.Range(-260f, 260f);
            var c = UIKit.Icon("drop", parent, sp, new Vector2(x, top), size).rectTransform;
            c.localScale = Vector3.zero;
            Tw.Run(UnityEngine.Random.Range(0.9f, 1.4f), q => { if (c == null) return; c.localScale = Vector3.one; c.anchoredPosition = new Vector2(x + sx * q, top - fall * q * q); c.localRotation = Quaternion.Euler(0, 0, spin * q); }, () => { if (c != null) Destroy(c.gameObject); }, i * 0.035f, null, c);
        }
    }
}
