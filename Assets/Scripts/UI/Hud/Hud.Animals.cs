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
            GameEvents.Purchase(btn == Loc.T("upgrade") ? "upgrade" : btn == Loc.T("hire") ? "hire" : "buy", title);
            Reopen(rebuild);
        });
        Price(win.GetChild(win.childCount - 1), Loc.Num(cost));
    }

    public void ShowPen(Pen pen, bool on)
    {
        string kind = PenKind(pen);
        if (!on) { if (popupKind == kind) Close(); return; }
        if (popup != null && popupKind != kind) return;
        BuildPen(pen);
    }

    static string PenKind(Pen pen) { return pen.ducks ? "ducks" : pen.sheep ? "sheep" : "hens"; }

    void BuildPen(Pen pen)
    {
        // the hen house has three rows (hens, feed, a hand), the sheep meadow two (sheep, the shepherd), a duck house one
        bool hens = pen.kind == 0;
        var win = Open(PenKind(pen), Loc.T(pen.ducks ? "duck_house" : pen.sheep ? "sheep_pen" : "coop"), pen.ducks ? 330 : pen.sheep ? 500 : 666, false, -380);
        string animal = pen.ducks ? "duck" : pen.sheep ? "sheep" : "hen";
        string rate = Mathf.RoundToInt(pen.nest.interval) + " " + Loc.T(pen.sheep ? "wool_rate" : "egg_rate");
        BuyRow(win, -110, Icons.Get(animal), Loc.T(animal) + "  " + pen.Count + "/" + pen.Max, rate, pen.BuyCost, pen.Count >= pen.Max, Loc.T("buy"), pen.Buy, () => BuildPen(pen));
        if (hens)
            BuyRow(win, -276, Icons.Get("feed"), Loc.T("feed") + "  " + Loc.T("lvl") + (Save.D.feedLvl + 1), Loc.T("feed_info"), Pen.FeedCost, Save.D.feedLvl >= Pen.MaxFeed, Loc.T("upgrade"), () => { Save.D.feedLvl++; pen.Sync(false); Sfx.Hire(); }, () => BuildPen(pen));
        if (pen.ducks) return;
        float y = hens ? -442 : -276;
        string icon = pen.sheep ? "shepherd" : "farmhand0", name = Loc.T(pen.sheep ? "shepherd" : "farm_worker");
        if (pen.Hired) Row(win, y, Icons.Get(icon), name, Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else BuyRow(win, y, Icons.Get(icon), name, Loc.T("farm_worker_info"), pen.WorkerCost, false, Loc.T("hire"), pen.HireWorker, () => BuildPen(pen));
    }
}
