using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== no connection
    GameObject noNet;
    public bool NoNetShowing => noNet != null;

    /// <summary>Puts up (or takes away) the notice that covers the screen while there is no internet connection.</summary>
    public void ShowNoNet(bool on)
    {
        if (on == (noNet != null)) return;
        InputCtl.Blocked = on;
        if (!on) { Destroy(noNet); noNet = null; Sfx.Unlock(); return; }
        var root = UIKit.Fill("nonet", transform);
        noNet = root.gameObject;
        UIKit.Img(root, null, new Color(0.05f, 0.09f, 0.18f, 0.96f), true);
        UIKit.Icon("ring", root, UIKit.Dot, new Vector2(0, 420), 300, new Color32(0x2B, 0x3A, 0x5C, 255));
        UIKit.Icon("x", root, UIKit.Cross, new Vector2(0, 420), 190, UIKit.Pink);
        UIKit.Label("t", root, Loc.T("nonet_title"), 78, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 170), new Vector2(1000, 110));
        UIKit.Label("s", root, Loc.T("nonet_info"), 42, new Color(1, 1, 1, 0.78f), TextAnchor.MiddleCenter, new Vector2(0, 30), new Vector2(940, 130));
        var card = UIKit.Panel("pack", root, MC, MC, new Vector2(0, -200), new Vector2(860, 210), new Color32(0x1E, 0x2C, 0x4A, 255), 40).transform;
        UIKit.Label("t", card, Loc.T("pack_noads"), 46, new Color32(0xFF, 0xD2, 0x3F, 255), TextAnchor.MiddleCenter, new Vector2(0, 52), new Vector2(820, 60));
        UIKit.Label("s", card, Loc.T("nonet_pack"), 34, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, new Vector2(0, -8), new Vector2(820, 50));
        Pack offline = null; foreach (var p in Balance.Packs) if (p.noAds) offline = p;
        UIKit.Label("p", card, offline != null ? Store.PriceText(offline) : "", 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0, -64), new Vector2(820, 56));
        RectTransform f;
        UIKit.Button("retry", root, MC, MC, new Vector2(0, -430), new Vector2(520, 130), UIKit.Green, UIKit.GreenDark, 32, () => { if (Net.MayPlay) ShowNoNet(false); else Sfx.Error(); }, out f);
        UIKit.Label("t", f, Loc.T("nonet_retry"), 52, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(500, 64));
    }
}
