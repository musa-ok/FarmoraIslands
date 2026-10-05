using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- animal pens
    /// <summary>Row whose button buys something for coins and then rebuilds the panel.</summary>
    void BuyRow(Transform win, float y, Sprite icon, string title, string sub, int cost, bool maxed, string btn, Action bought, Action rebuild)
    {
        if (maxed) { Row(win, y, icon, title, sub + "  " + Loc.T("max"), null, null, null, Color.white, Color.white, true, null); return; }
        Row(win, y, icon, title, sub, null, btn, Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
        {
            if (!Game.I.Spend(Cur.Coin, cost)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
            bought();
            Save.Dirty();
            Reopen(rebuild);
        });
        Price(win.GetChild(win.childCount - 1), Loc.Num(cost));
    }

    public void ShowPen(Pen pen, bool on)
    {
        string kind = pen.ducks ? "ducks" : "hens";
        if (!on) { if (popupKind == kind) Close(); return; }
        if (popup != null && popupKind != kind) return;
        BuildPen(pen);
    }

    void BuildPen(Pen pen)
    {
        string kind = pen.ducks ? "ducks" : "hens";
        var win = Open(kind, Loc.T(pen.ducks ? "duck_house" : "coop"), pen.ducks ? 330 : 666, false, -380);
        string rate = Mathf.RoundToInt(pen.nest.interval) + " " + Loc.T("egg_rate");
        BuyRow(win, -110, Icons.Get(pen.ducks ? "duck" : "hen"), Loc.T(pen.ducks ? "duck" : "hen") + "  " + pen.Count + "/" + pen.Max, rate, pen.BuyCost, pen.Count >= pen.Max, Loc.T("buy"), pen.Buy, () => BuildPen(pen));
        if (!pen.ducks)
            BuyRow(win, -276, Icons.Get("feed"), Loc.T("feed") + "  " + Loc.T("lvl") + (Save.D.feedLvl + 1), Loc.T("feed_info"), Pen.FeedCost, Save.D.feedLvl >= Pen.MaxFeed, Loc.T("upgrade"), () => { Save.D.feedLvl++; pen.Sync(false); Sfx.Hire(); }, () => BuildPen(pen));
        if (!pen.ducks)
        {
            if (Save.D.henWorker) Row(win, -442, Icons.Get("farmhand0"), Loc.T("farm_worker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
            else BuyRow(win, -442, Icons.Get("farmhand0"), Loc.T("farm_worker"), Loc.T("farm_worker_info"), Pen.WorkerCost, false, Loc.T("hire"), pen.HireWorker, () => BuildPen(pen));
        }
    }
}
