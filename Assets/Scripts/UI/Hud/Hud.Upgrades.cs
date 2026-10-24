using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Player level (the pill at the top left) and the upgrade tree window.</summary>
public partial class Hud
{
    RectTransform levelStar, xpFill;
    Text levelT;
    const float XpBarW = 170f;
    static readonly Color Gold = new Color32(0xFF, 0xC9, 0x28, 255), Track = new Color32(0xEA, 0xD9, 0xBC, 255), Soil = new Color32(0x6A, 0x5A, 0x4A, 255);

    // ================================================================== level pill
    void BuildLevel()
    {
        var p = UIKit.Panel("level", main, TL, TL, new Vector2(-50, -46), new Vector2(350, 90), UIKit.Cream, 45, true);
        UIKit.Shadow(p.transform, new Vector2(350, 90), 45, 0.16f);
        levelStar = UIKit.Icon("star", p.transform, UIKit.Star, new Vector2(-350 * 0.5f + 108, 0), 88, Gold).rectTransform;
        levelT = UIKit.Label("n", levelStar, "1", 36, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -3), new Vector2(80, 50));
        var track = UIKit.Panel("xp", p.transform, MC, MC, new Vector2(64, 0), new Vector2(XpBarW, 24), Track, 12);
        xpFill = UIKit.Panel("f", track.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(XpBarW, 24), UIKit.Blue, 12).rectTransform;
        var b = p.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => { Sfx.Tap(); OpenShop(); });
        RefreshLevel();
    }

    void RefreshLevel()
    {
        if (levelT == null) return;
        levelT.text = Progress.Level.ToString();
        if (xpShown < 0f) xpShown = Progress.Fraction;          // first time: no glide
    }

    float xpShown = -1f;
    /// <summary>Every frame: the XP bar glides to where it should be (and restarts from empty after a level-up).</summary>
    void TickLevel(float dt)
    {
        if (xpFill == null) return;
        float want = Progress.Fraction;
        if (Mathf.Abs(want - xpShown) < 0.0005f) return;
        xpShown = want < xpShown - 0.02f ? 0f : Mathf.MoveTowards(xpShown, want, dt * Mathf.Max(0.25f, Mathf.Abs(want - xpShown) * 5f));
        xpFill.gameObject.SetActive(xpShown > 0.01f);
        xpFill.sizeDelta = new Vector2(Mathf.Max(24f, XpBarW * xpShown), 24);
    }

    // ================================================================== upgrade tree
    /// <summary>The window has two tabs: the upgrade tree (0) and the field workers (1, hired and trained here since build 42).</summary>
    int shopTab;
    public void OpenShop() { shopTab = !Tutorial.Done && Tutorial.Step == Tutorial.Worker ? 1 : 0; BuildUpgrades(); }
    public void OpenWorkers() { shopTab = 1; BuildUpgrades(); }

    void ShopTabs(RectTransform win)
    {
        for (int t = 0; t < 2; t++)
        {
            int tab = t; bool on = tab == shopTab;
            RectTransform tf;
            UIKit.Button("tab" + t, win, TC, TC, new Vector2(-205 + t * 410, -96), new Vector2(390, 96), on ? UIKit.Green : UIKit.Grey, on ? UIKit.GreenDark : UIKit.GreyDark, 28, () => { shopTab = tab; Reopen(BuildUpgrades); }, out tf);
            UIKit.Icon("i", tf, Icons.Get(tab == 0 ? "upgrade" : "worker0"), new Vector2(-130, 2), 70);
            Fit(UIKit.Label("t", tf, Loc.T(tab == 0 ? "shop" : "workers"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(30, 2), new Vector2(270, 60)), 260f);
        }
    }

    void BuildWorkersTab()
    {
        int n = ListedWorkers;
        bool shrink = n >= 6;
        var win = Open("shop", Loc.T("shop"), shrink ? 220 + n * 132 : 210 + n * 166);
        ShopTabs(win);
        BuildWorkers(win, -180);
        if (shrink) ShrinkRows(win, -176);
    }

    static readonly Color[] BranchCol = { UIKit.Teal, UIKit.Orange, UIKit.Blue };

    static Sprite UpIcon(UpDef d) { return d.icon == "clock" ? UIKit.Clock : Icons.Get(d.icon); }

    void BuildUpgrades()
    {
        if (shopTab == 1) { BuildWorkersTab(); return; }
        var win = Open("shop", Loc.T("shop"), 1250 + 110);
        ShopTabs(win);
        const float d = -110;       // (everything sits under the tabs)

        // where the player stands: level, and how far to the next one
        var star = UIKit.Icon("star", win, UIKit.Star, new Vector2(-330, 0), 104, Gold);
        star.rectTransform.anchorMin = star.rectTransform.anchorMax = TC; star.rectTransform.anchoredPosition = new Vector2(-330, -112 + d);
        UIKit.Label("n", star.transform, Progress.Level.ToString(), 42, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -4), new Vector2(90, 56));
        Top(UIKit.Label("lv", win, Loc.T("level") + " " + Progress.Level, 46, UIKit.Ink, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(300, 60)).rectTransform, -120, -96 + d);
        var track = UIKit.Panel("xp", win, TC, MC, new Vector2(150, -98 + d), new Vector2(430, 28), Track, 14);
        float k = Progress.Fraction;
        if (k > 0.01f) UIKit.Panel("f", track.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(Mathf.Max(28f, 430f * k), 28), UIKit.Blue, 14);
        Top(UIKit.Label("xpT", win, Progress.Maxed ? Loc.T("max") : Progress.Xp + " / " + Progress.Need + " XP", 28, Soil, TextAnchor.MiddleRight, Vector2.zero, new Vector2(430, 40)).rectTransform, 150, -136 + d);

        // three branches, three nodes each
        for (int b = 0; b < 3; b++)
        {
            float x = -284 + b * 284;
            UIKit.Panel("line", win, TC, MC, new Vector2(x, -640 + d), new Vector2(12, 800), new Color(BranchCol[b].r, BranchCol[b].g, BranchCol[b].b, 0.45f), 6);
            var chip = UIKit.Panel("branch", win, TC, MC, new Vector2(x, -216 + d), new Vector2(256, 58), BranchCol[b], 29);
            UIKit.Label("t", chip.transform, Loc.T("branch" + b), 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(250, 58));
            int row = 0;
            foreach (var def in Balance.Upgrades)
            {
                if (def.branch != b) continue;
                Node(win, def, new Vector2(x, -420 + d - row * 316));
                row++;
            }
        }
    }

    static void Top(RectTransform rt, float x, float y) { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2(x, y); }

    void Node(Transform win, UpDef def, Vector2 pos)
    {
        Up u = def.id;
        int lvl = Upgrades.Level(u);
        bool maxed = Upgrades.Maxed(u);
        string locked = Upgrades.Locked(u);
        // each card in a light shade of its branch's colour, with a rim and a ring of that colour (grey while locked)
        Color bc = BranchCol[def.branch];
        Color bg = locked != null ? new Color32(0xE4, 0xE0, 0xD8, 255) : maxed ? new Color32(0xBF, 0xF0, 0xD2, 255) : Color.Lerp(Color.white, bc, 0.16f);
        if (locked == null) UIKit.Panel("rim", win, TC, MC, pos + new Vector2(0, -4), new Vector2(272, 308), Shade(bc, 0.85f), 34);
        var card = UIKit.Panel("node", win, TC, MC, pos, new Vector2(264, 300), bg, 30).transform;
        UIKit.Icon("ring", card, UIKit.Dot, new Vector2(0, 88), 108, locked != null ? new Color32(0xD2, 0xCE, 0xC6, 255) : Color.Lerp(Color.white, bc, 0.55f));
        var ic = UIKit.Icon("i", card, UpIcon(def), new Vector2(0, 90), def.icon == "clock" ? 76 : 96, def.icon == "clock" ? (Color?)UIKit.Ink : null);
        if (locked != null) ic.color = new Color(ic.color.r, ic.color.g, ic.color.b, 0.45f);
        var badge = UIKit.Panel("lvl", card, MC, MC, new Vector2(86, 128), new Vector2(78, 38), UIKit.Ink, 19);
        UIKit.Label("t", badge.transform, lvl + "/" + def.max, 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(78, 38));
        UIKit.Label("name", card, Loc.T(def.name), 32, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 14), new Vector2(256, 44));
        string effect = maxed ? Upgrades.Effect(u, lvl) : Upgrades.Effect(u, lvl) + " → " + Upgrades.Effect(u, lvl + 1);
        UIKit.Label("fx", card, effect, 28, Soil, TextAnchor.MiddleCenter, new Vector2(0, -26), new Vector2(256, 40));

        if (locked != null) { UIKit.Label("lock", card, locked, 26, Soil, TextAnchor.MiddleCenter, new Vector2(0, -98), new Vector2(250, 70)); return; }
        if (maxed) { UIKit.Label("max", card, Loc.T("max"), 40, UIKit.GreenDark, TextAnchor.MiddleCenter, new Vector2(0, -98), new Vector2(250, 60)); return; }
        int cost = Upgrades.Cost(u);
        bool can = Save.D.coins >= cost;
        RectTransform f;
        var bb = UIKit.Button("buy", card, MC, MC, new Vector2(0, -98), new Vector2(228, 84), can ? UIKit.Green : UIKit.Grey, can ? UIKit.GreenDark : UIKit.GreyDark, 24, () =>
        {
            if (!Upgrades.Buy(u)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
            if (popupKind == "shop") Reopen(BuildUpgrades);
        }, out f);
        if (can && !Tutorial.Done && Tutorial.Step == Tutorial.Upgrade && Tutorial.CheapestUpgrade() == (int)u) bb.name = TutTarget;      // (the upgrade lesson points here)
        UIKit.Icon("c", f, Icons.Get("coin"), new Vector2(-70, 0), 46);
        UIKit.Label("p", f, Loc.Num(cost), 38, Color.white, TextAnchor.MiddleCenter, new Vector2(22, 1), new Vector2(150, 50));
    }
}
