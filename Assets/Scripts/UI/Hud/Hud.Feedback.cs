using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Short celebrations at the top of the screen: "LEVEL UP!", "UPGRADED!", "HIRED!". They never block the game.
/// Small ones replace each other (the newest wins, so quick buying never builds a backlog); level-ups are shown
/// one at a time, and several levels gained at once become a single banner.
/// </summary>
public partial class Hud
{
    class BannerReq { public string title; public Func<string> sub; public Color face, lip; public bool big; public Action onShow; }

    RectTransform feedbackLayer, bannerNow;
    bool bannerNowBig;
    readonly List<BannerReq> bannerQueue = new List<BannerReq>();
    // level-ups waiting for their banner
    bool levelQueued; int levelGems, levelCoins;
    readonly List<string> levelNew = new List<string>();

    // coins that fly from the player to the coin counter whenever something is sold
    readonly Stack<Image> coinPool = new Stack<Image>();
    float coinFlyT; int coinFlyWaiting;

    void TickCoinFly(float dt)
    {
        coinFlyT -= dt;
        if (coinFlyWaiting <= 0 || coinFlyT > 0f || coinIcon == null) return;
        coinFlyT = 0.07f; coinFlyWaiting = Mathf.Min(coinFlyWaiting - 1, 6);
        var g = Game.I;
        if (g == null || g.player == null || g.rig == null || g.rig.cam == null) return;
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 from;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(feedbackLayer, g.rig.cam.WorldToScreenPoint(g.player.Chest), uiCam, out from)) return;
        Vector2 to = feedbackLayer.InverseTransformPoint(coinIcon.position);
        Image img = coinPool.Count > 0 ? coinPool.Pop() : UIKit.Icon("coinfly", feedbackLayer, Icons.Get("coin"), Vector2.zero, 60);
        img.gameObject.SetActive(true);
        var rt = img.rectTransform;
        Vector2 mid = Vector2.Lerp(from, to, 0.5f) + new Vector2(UnityEngine.Random.Range(-120f, 120f), 140f);
        Tw.Run(0.5f, k =>
        {
            Vector2 a = Vector2.Lerp(from, mid, k), b = Vector2.Lerp(mid, to, k);
            rt.localPosition = Vector2.Lerp(a, b, k);
            rt.localScale = Vector3.one * (0.6f + 0.5f * Mathf.Sin(k * Mathf.PI));
        }, () => { img.gameObject.SetActive(false); coinPool.Push(img); Bump(coinIcon); }, 0, Tw.OutCubic, img);
    }

    void ListenFeedback()
    {
        GameEvents.ItemSold += (it, coins) => coinFlyWaiting++;
        GameEvents.XpGained += n => RefreshLevel();
        GameEvents.LevelUp += OnLevelUp;
        GameEvents.UpgradeBought += (node, level) =>
        {
            if (node == Up.Bag) RefreshInventory();
            Banner(Loc.T("upgraded"), Loc.T(Balance.Upgrade(node).name) + "  " + level + "/" + Balance.Upgrade(node).max, UIKit.Green, UIKit.GreenDark, false, () => Sfx.Cash());
        };
        GameEvents.Purchased += (kind, what) => Banner(Loc.T(kind == "upgrade" ? "upgraded" : kind == "hire" ? "hired_done" : "bought"), what,
            kind == "hire" ? UIKit.Orange : UIKit.Green, kind == "hire" ? UIKit.OrangeDark : UIKit.GreenDark, false, null);
    }

    void OnLevelUp(int level)
    {
        RefreshLevel();
        levelGems += Progress.LastGems; levelCoins += Progress.LastCoins;
        foreach (var def in Balance.Upgrades) if (def.unlockLevel == level && level > 1) levelNew.Add(Loc.T(def.name));     // nodes of the tree that open now
        if (popupKind == "shop") Reopen(BuildUpgrades);
        if (levelQueued) return;
        levelQueued = true;
        Enqueue(new BannerReq
        {
            title = Loc.T("level_up"), face = Gold, lip = UIKit.OrangeDark, big = true,
            sub = () =>
            {
                string s = Loc.T("level") + " " + Progress.Level + "   +" + levelGems + " " + Loc.T("gems_word") + "   +" + Loc.Num(levelCoins) + " " + Loc.T("coins_word");
                if (levelNew.Count > 0) s += "\n" + Loc.T("new_upgrade") + " " + string.Join(", ", levelNew.ToArray());
                else if (Progress.Level % Balance.LevelChestEvery == 0) s += "\n+ " + Loc.T("chest1");
                levelQueued = false; levelGems = levelCoins = 0; levelNew.Clear();
                return s;
            },
            onShow = () =>
            {
                Sfx.LevelUp();
                if (levelStar != null) Tw.Punch(levelStar, 0.5f, 0.5f);
                var g = Game.I;
                if (g != null && g.player != null) Fx.Confetti(g.player.Chest + Vector3.up, 50);
            }
        });
    }

    /// <summary>Shows a banner; big ones are for level-ups.</summary>
    public void Banner(string title, string sub, Color face, Color lip, bool big, Action onShow)
    {
        Enqueue(new BannerReq { title = title, sub = sub == null ? (Func<string>)null : () => sub, face = face, lip = lip, big = big, onShow = onShow });
    }

    /// <summary>For the store screenshots: the banner on screen, the ones waiting and the message line all go.</summary>
    public void ClearBanners() { bannerQueue.Clear(); if (bannerNow != null) { Destroy(bannerNow.gameObject); bannerNow = null; } if (toastT != null) toastT.gameObject.SetActive(false); }

    void Enqueue(BannerReq req)
    {
        if (!req.big)
        {
            bannerQueue.RemoveAll(b => !b.big);
            if (bannerNow != null && !bannerNowBig) { Destroy(bannerNow.gameObject); bannerNow = null; }
        }
        bannerQueue.Add(req);
        if (bannerNow == null) NextBanner();
    }

    void NextBanner()
    {
        bannerNow = null;
        if (bannerQueue.Count == 0) return;
        var req = bannerQueue[0];
        bannerQueue.RemoveAt(0);
        ShowBanner(req);
    }

    void ShowBanner(BannerReq req)
    {
        bool big = req.big;
        string sub = req.sub != null ? req.sub() : null;
        bool third = sub != null && sub.Contains("\n");
        float w = big ? 900 : 680, h = big ? (third ? 300 : 240) : 150;
        var root = UIKit.Rect("banner", feedbackLayer, TC, MC, new Vector2(0, big ? -340 : -250), new Vector2(w, h));
        bannerNow = root; bannerNowBig = big;
        UIKit.Panel("lip", root, MC, MC, new Vector2(0, -12), new Vector2(w, h), req.lip, 46);
        var body = UIKit.Panel("face", root, MC, MC, Vector2.zero, new Vector2(w, h), req.face, 46).transform;
        float top = h * 0.5f;
        if (big)
        {
            UIKit.Icon("s0", body, UIKit.Star, new Vector2(-w * 0.5f + 86, top - 76), 120, Color.white);
            UIKit.Icon("s1", body, UIKit.Star, new Vector2(w * 0.5f - 86, top - 76), 120, Color.white);
        }
        var t = UIKit.Label("t", body, req.title, big ? 80 : 56, Color.white, TextAnchor.MiddleCenter, new Vector2(0, sub != null ? top - (big ? 76 : 51) : 0), new Vector2(w - (big ? 300 : 40), big ? 100 : 70));
        var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(req.lip.r * 0.8f, req.lip.g * 0.8f, req.lip.b * 0.8f, 0.9f); ol.effectDistance = new Vector2(3, -3);
        if (sub != null) UIKit.Label("s", body, sub, big ? 40 : 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0, big ? (third ? -64 : -58) : -34), new Vector2(w - 40, third ? 120 : 60));
        if (req.onShow != null) req.onShow();
        root.localScale = Vector3.zero;
        Tw.Run(0.32f, k => root.localScale = Vector3.one * k, null, 0, Tw.OutBack, root);
        Tw.After(big ? 2.4f : 1.25f, () => Tw.Shrink(root, 0.18f, () => { if (root != null) Destroy(root.gameObject); if (bannerNow == root) NextBanner(); }), root);
    }
}
