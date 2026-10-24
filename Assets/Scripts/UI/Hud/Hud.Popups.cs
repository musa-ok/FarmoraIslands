using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== popups
    bool popupModal;

    static readonly Color Frame = new Color32(0xE2, 0xA8, 0x5E, 255), FrameDark = new Color32(0xB9, 0x78, 0x3A, 255), Plank = new Color32(0xB8, 0x6C, 0x34, 255), PlankDark = new Color32(0x7E, 0x45, 0x1E, 255),
        PlankLight = new Color(0.86f, 0.56f, 0.3f, 0.75f), Leaf = new Color32(0x5F, 0xC2, 0x4E, 255), LeafDark = new Color32(0x3F, 0x9E, 0x3C, 255);

    /// <summary>The colour a window wears (build 42): its frame, its title ribbon, a wash over its sheet and the light
    /// turning behind it. Windows not listed keep the wooden frame and plank.</summary>
    static bool ThemeOf(string kind, out Color c)
    {
        switch (kind)
        {
            case "shop": c = new Color32(0x3C, 0xC0, 0x50, 255); return true;                                   // upgrades: green
            case "packs": case "piggy": c = new Color32(0xFF, 0x4F, 0xA0, 255); return true;                    // the store: pink
            case "garage": c = new Color32(0x2E, 0x9C, 0xFF, 255); return true;                                 // blue
            case "wheel": c = new Color32(0xA0, 0x50, 0xFF, 255); return true;                                  // purple
            case "chestopen": case "daily": c = new Color32(0xFF, 0xA8, 0x1E, 255); return true;                // chests and the calendar: gold
            case "costumes": c = new Color32(0x1E, 0xC0, 0xB0, 255); return true;                               // teal
            case "boosts": c = new Color32(0xFF, 0x7A, 0x2A, 255); return true;                                 // orange
        }
        c = Color.white; return false;
    }

    RectTransform Open(string kind, string title, float height, bool dim = true, float y = 0)
    {
        Shut();
        popupKind = kind; popupModal = dim;
        var root = UIKit.Fill("popup_" + kind, popupLayer);
        popup = root.gameObject;
        if (dim)
        {
            var d = UIKit.Img(UIKit.Fill("dim", root), null, new Color(0.03f, 0.08f, 0.2f, 0.55f), true);
            d.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            d.GetComponent<Button>().transition = Selectable.Transition.None;
            InputCtl.Locked = true;
        }
        Color th;
        bool themed = ThemeOf(kind, out th);
        if (themed && dim) Rays(root, new Vector2(0, y), 14, 1500f, new Color(th.r, th.g, th.b, 0.16f), 6f);
        // the window: a frame (wooden, or in the window's colour) round a cream sheet (lighter towards the top), over a soft shadow
        var win = UIKit.Panel("win", root, MC, MC, new Vector2(0, y), new Vector2(900, height), themed ? th : Frame, 54, true);
        UIKit.Shadow(win.transform, new Vector2(900, height), 54, 0.42f);
        UIKit.Panel("frameLo", win.transform, MC, MC, new Vector2(0, -5), new Vector2(888, height - 14), themed ? Shade(th, 0.72f) : FrameDark, 48);
        UIKit.Panel("sheet", win.transform, MC, MC, new Vector2(0, 2), new Vector2(876, height - 28), UIKit.Cream, 42);
        var sheen = UIKit.Panel("sheen", win.transform, TC, TC, new Vector2(0, -18), new Vector2(840, Mathf.Min(220f, height * 0.3f)), new Color(1f, 1f, 1f, 0.55f), 36);
        sheen.sprite = UIKit.Grad; sheen.type = Image.Type.Simple;
        if (themed)
        {
            // a wash of the window's colour from the top, and a few confetti dots at the edges
            var wash = UIKit.Panel("wash", win.transform, TC, TC, new Vector2(0, -16), new Vector2(872, Mathf.Min(520f, height * 0.5f)), new Color(th.r, th.g, th.b, 0.42f), 40);
            wash.sprite = UIKit.Grad; wash.type = Image.Type.Simple;
            Color[] conf = { th, new Color32(0xFF, 0xC8, 0x3A, 255), new Color32(0x45, 0xCC, 0x30, 255), new Color32(0x3A, 0xA8, 0xF0, 255), new Color32(0xFF, 0x5F, 0xB0, 255) };
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, fy = -90f - (i / 2) * Mathf.Max(80f, (height - 200f) / 5f);
                var dot = UIKit.Icon("conf", win.transform, i % 3 == 0 ? UIKit.Star : UIKit.Dot, Vector2.zero, i % 3 == 0 ? 30 : 18, new Color(conf[i % 5].r, conf[i % 5].g, conf[i % 5].b, 0.5f)).rectTransform;
                dot.anchorMin = dot.anchorMax = TC; dot.anchoredPosition = new Vector2(side * (412f - (i % 3) * 8f), fy);
            }
        }
        if (title != null && themed)
        {
            // the title on a ribbon of the window's colour, its tails folded behind, a golden star at each end
            var head = UIKit.Rect("head", win.transform, TC, TC, new Vector2(0, 56), new Vector2(640, 112));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var tail = UIKit.Panel("tail", head, MC, MC, new Vector2(sx * 318, -18), new Vector2(110, 80), Shade(th, 0.55f), 14).rectTransform;
                tail.localRotation = Quaternion.Euler(0, 0, sx * 12);
            }
            UIKit.Panel("lip", head, MC, MC, new Vector2(0, -6), new Vector2(620, 104), Shade(th, 0.6f), 34);
            UIKit.Panel("face", head, MC, MC, new Vector2(0, 2), new Vector2(620, 100), th, 32);
            var shine = UIKit.Panel("shine", head, MC, MC, new Vector2(0, 26), new Vector2(580, 38), new Color(1, 1, 1, 0.28f), 18); shine.sprite = UIKit.Grad; shine.type = Image.Type.Simple;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var st = UIKit.Icon("star", head, UIKit.Star, new Vector2(sx * 300, 34), 70, new Color32(0xFF, 0xD8, 0x3A, 255)).rectTransform;
                float ph = sx;
                Loop(st, t => { st.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(t * 3f + ph)); st.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.5f + ph) * 12f); });
            }
            var tl = Chunky("t", head, title, title.Length > 17 ? 42 : title.Length > 13 ? 50 : 60, Color.white, Shade(th, 0.42f), new Vector2(0, 6), new Vector2(560, 96));
            Fit(tl, 520f);
        }
        else if (title != null)
        {
            // the title on a wooden plank with a leaf at each end
            // (it rides high on the window's top edge, so that whatever a window starts with has room under it)
            var head = UIKit.Panel("head", win.transform, TC, TC, new Vector2(0, 56), new Vector2(604, 108), PlankDark, 32);
            UIKit.Panel("plank", head.transform, MC, MC, new Vector2(0, 6), new Vector2(604, 96), Plank, 30);
            UIKit.Panel("grain1", head.transform, MC, MC, new Vector2(0, 38), new Vector2(560, 11), PlankLight, 6);
            UIKit.Panel("grain2", head.transform, MC, MC, new Vector2(-40, -24), new Vector2(420, 5), new Color(0.45f, 0.24f, 0.1f, 0.25f), 3);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var l1 = UIKit.Icon("leaf", head.transform, UIKit.Dot, new Vector2(sx * 292, 40), 60, Leaf); l1.rectTransform.sizeDelta = new Vector2(74, 38); l1.rectTransform.localRotation = Quaternion.Euler(0, 0, sx * -32);
                var l2 = UIKit.Icon("leaf2", head.transform, UIKit.Dot, new Vector2(sx * 268, 54), 60, LeafDark); l2.rectTransform.sizeDelta = new Vector2(56, 30); l2.rectTransform.localRotation = Quaternion.Euler(0, 0, sx * 20);
            }
            var tl = UIKit.Label("t", head.transform, title, title.Length > 17 ? 40 : title.Length > 13 ? 48 : 58, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 8), new Vector2(560, 96));
            var to = tl.gameObject.AddComponent<Outline>(); to.effectColor = new Color(0.36f, 0.19f, 0.07f, 0.9f); to.effectDistance = new Vector2(3, -3);
            var ts = tl.gameObject.AddComponent<Shadow>(); ts.effectColor = new Color(0.25f, 0.12f, 0.04f, 0.55f); ts.effectDistance = new Vector2(0, -6);
        }
        RectTransform face;
        UIKit.Panel("xRim", win.transform, TR, MC, new Vector2(-18, -20), new Vector2(108, 110), Color.white, 54);
        UIKit.Button("x", win.transform, TR, MC, new Vector2(-18, -18), new Vector2(92, 92), UIKit.Pink, UIKit.PinkDark, 46, Close, out face);
        UIKit.Icon("i", face, UIKit.Cross, Vector2.zero, 56);
        if (!quiet) Tw.Pop(win.transform, 1f, 0.3f);
        return (RectTransform)win.transform;
    }

    /// <summary>The player closes the window. Closing a full window (not a building's side panel) is a natural break for an ad.</summary>
    public void Close()
    {
        bool modal = popup != null && popupModal;
        Shut();
        if (modal) Ads.Break("window");
    }

    void Shut()
    {
        if (popup != null) Destroy(popup);
        popup = null; popupKind = null;
        // a wheel prize that was still spinning is paid out all the same
        spinning = false;
        if (pendingGrant != null) { var pg = pendingGrant; pendingGrant = null; pg(); }
        if (Game.I != null && Game.I.state == Game.State.Playing && adOverlay == null) InputCtl.Locked = false;
    }

    /// <summary>Rebuilds the open popup in place (after a purchase) without replaying its pop-in.</summary>
    void Reopen(Action open)
    {
        if (popup != null) { popup.SetActive(false); Destroy(popup); popup = null; }
        quiet = true;
        open();
        quiet = false;
    }

    /// <summary>One list row: icon, two text lines and an action button on the right.</summary>
    void Row(Transform parent, float y, Sprite icon, string title, string sub, Sprite subIcon, string btnText, Sprite btnIcon, Color face, Color lip, bool enabled, Action onClick, Color? tint = null)
    {
        Color th; bool themed = ThemeOf(popupKind, out th);       // (in a coloured window the rows take a light shade of its colour)
        var row = UIKit.Panel("row", parent, TC, TC, new Vector2(0, y), new Vector2(820, 150), !enabled ? (Color)new Color32(0xCF, 0xCA, 0xC0, 255) : themed ? Color.Lerp(Color.white, th, 0.55f) : (Color)new Color32(0xF2, 0xD3, 0x9E, 255), 32);
        UIKit.Panel("rowFace", row.transform, MC, MC, new Vector2(0, 4), new Vector2(812, 138), !enabled ? (Color)new Color32(0xE8, 0xE4, 0xDC, 255) : themed ? Color.Lerp(Color.white, th, 0.14f) : (Color)new Color32(0xFF, 0xEE, 0xCF, 255), 28);
        UIKit.Icon("avatarRim", row.transform, UIKit.Dot, new Vector2(-330, 0), 132, themed && enabled ? th : Color.white);
        var av = UIKit.Icon("avatar", row.transform, UIKit.Dot, new Vector2(-330, 0), 120, tint ?? (themed ? Color.Lerp(Color.white, th, 0.3f) : (Color)new Color32(0xFF, 0xD9, 0xA6, 255)));
        var ic = UIKit.Icon("i", row.transform, icon, new Vector2(-330, 2), 108);
        if (!enabled) ic.color = new Color(1, 1, 1, 0.5f);
        UIKit.Label("t", row.transform, title, btnText != null && title.Length > 20 ? 34 : btnText != null && title.Length > 16 ? 40 : 46, UIKit.Ink, TextAnchor.MiddleLeft,       // (a long name is written smaller, clear of the button)
            new Vector2(-60, sub != null || subIcon != null ? 26 : 0), new Vector2(380, 60));
        if (subIcon != null) UIKit.Icon("si", row.transform, subIcon, new Vector2(-222, -30), 58);
        if (sub != null) UIKit.Label("s", row.transform, sub, 32, new Color32(0x6A, 0x6A, 0x7A, 255), TextAnchor.MiddleLeft, new Vector2(subIcon != null ? 14 : -60, -30), new Vector2(380, 44));
        if (btnText == null) return;
        if (!enabled && onClick == null) return;
        RectTransform f;
        UIKit.Button("b", row.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(230, 108), face, lip, 26, onClick, out f);
        if (btnIcon != null)
        {
            UIKit.Label("t", f, btnText, 38, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 22), new Vector2(220, 46));
            UIKit.Icon("ci", f, btnIcon, new Vector2(-48, -22), 44);
        }
        else UIKit.Label("t", f, btnText, 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(220, 60));
    }

    static void Price(Transform row, string amount)
    {
        var f = row.GetChild(row.childCount - 1).Find("face");
        UIKit.Label("p", f, amount, 36, Color.white, TextAnchor.MiddleLeft, new Vector2(34, -22), new Vector2(120, 44));
    }
}
