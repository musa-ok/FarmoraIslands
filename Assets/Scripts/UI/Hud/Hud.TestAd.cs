using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== test ad overlay
    /// <summary>Stand-in for a real ad while no ad network is connected: a full-screen card with a 3 second countdown.</summary>
    public void ShowTestAd(bool rewarded, Action done)
    {
        if (adOverlay != null) return;
        var root = UIKit.Fill("testad", transform);
        adOverlay = root.gameObject;
        adDone = done;
        adLockedBefore = InputCtl.Locked;
        InputCtl.Locked = true;
        UIKit.Img(root, null, new Color(0.05f, 0.07f, 0.14f, 0.97f), true);
        UIKit.Label("t", root, Loc.T("ad_title"), 130, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 260), new Vector2(1000, 160));
        UIKit.Label("s", root, Loc.T("ad_test"), 44, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleCenter, new Vector2(0, 150), new Vector2(1000, 60));
        var count = UIKit.Label("c", root, "3", 260, new Color(1f, 0.82f, 0.25f), TextAnchor.MiddleCenter, new Vector2(0, -120), new Vector2(400, 300));
        Tw.Run(3f, k => count.text = Mathf.Max(1, Mathf.CeilToInt(3f * (1f - k))).ToString(), () =>
        {
            count.text = rewarded ? Loc.T("ad_reward") : "";
            count.fontSize = 90;
            RectTransform f;
            UIKit.Button("x", root, MC, MC, new Vector2(0, -330), new Vector2(360, 124), UIKit.Green, UIKit.GreenDark, 30, FinishTestAd, out f);
            UIKit.Label("t", f, Loc.T("close"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(340, 60));
        }, 0, null, root);
    }

    /// <summary>Closes the test ad and pays the reward (also called by the test bot).</summary>
    public void FinishTestAd()
    {
        if (adOverlay == null) return;
        Destroy(adOverlay);
        adOverlay = null;
        InputCtl.Locked = adLockedBefore;
        var d = adDone; adDone = null;
        if (d != null) d();
    }
}
