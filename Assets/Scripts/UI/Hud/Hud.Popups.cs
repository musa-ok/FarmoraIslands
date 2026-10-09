using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== popups
    bool popupModal;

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
        var win = UIKit.Panel("win", root, MC, MC, new Vector2(0, y), new Vector2(900, height), UIKit.Cream, 48, true);
        UIKit.Shadow(win.transform, new Vector2(900, height), 48, 0.3f);
        if (title != null)
        {
            var head = UIKit.Panel("head", win.transform, TC, TC, new Vector2(0, 26), new Vector2(560, 104), UIKit.Teal, 52);
            UIKit.Label("t", head.transform, title, title.Length > 17 ? 40 : title.Length > 13 ? 48 : 58, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 3), new Vector2(540, 104));
        }
        RectTransform face;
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
        var row = UIKit.Panel("row", parent, TC, TC, new Vector2(0, y), new Vector2(820, 150), enabled ? new Color32(0xFF, 0xE9, 0xC4, 255) : new Color32(0xE4, 0xE0, 0xD8, 255), 30);
        var av = UIKit.Icon("avatar", row.transform, UIKit.Dot, new Vector2(-330, 0), 122, tint ?? new Color32(0xFF, 0xD9, 0xA6, 255));
        var ic = UIKit.Icon("i", row.transform, icon, new Vector2(-330, 2), 108);
        if (!enabled) ic.color = new Color(1, 1, 1, 0.5f);
        UIKit.Label("t", row.transform, title, 46, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-60, sub != null || subIcon != null ? 26 : 0), new Vector2(380, 60));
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
