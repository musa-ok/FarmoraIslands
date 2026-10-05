using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- workers
    public void ShowHire(bool on)
    {
        if (!on) { if (popupKind == "hire") Close(); return; }
        if (popup != null && popupKind != "hire") return;
        BuildHire();
    }

    void BuildHire()
    {
        var g = Game.I;
        // workers of factory islands are hired at their factory, not here
        int listed = 1;
        for (int i = 0; i < Barn.Crops.Length; i++) if (Factory.IndexFor(Barn.Crops[i]) < 0) listed++;
        var win = Open("hire", Loc.T("barn"), 150 + listed * 132, false, -30);

        // storage bin
        {
            bool maxed = Save.D.storeLvl >= Barn.MaxStoreLvl;
            string title = Loc.T("storage") + "  " + Loc.T("lvl") + (Save.D.storeLvl + 1);
            string sub = Loc.T("capacity_word") + " " + Barn.Cap + (maxed ? "  " + Loc.T("max") : " → " + Barn.CapAt(Save.D.storeLvl + 1));
            if (maxed) Row(win, -110, Icons.Get("crate"), title, sub, null, null, null, Color.white, Color.white, true, null);
            else
            {
                Row(win, -110, Icons.Get("crate"), title, sub, null, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!g.Spend(Cur.Coin, Barn.StoreUpgradeCost)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Save.D.storeLvl++; Save.Dirty();
                    g.world.barn.Refresh();
                    Sfx.Unlock();
                    Reopen(BuildHire);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.StoreUpgradeCost));
            }
        }

        for (int i = 0; i < Barn.Crops.Length; i++)
        {
            if (Factory.IndexFor(Barn.Crops[i]) >= 0) continue;
            int idx = i;
            bool hired = Save.D.workers.Contains(i), unlocked = g.world.WorkerUnlocked(i);
            int lvl = Save.D.workerLvl[i];
            string name = Loc.T("worker") + " " + (i + 1);
            Sprite crop = Icons.Of(Barn.Crops[i]);
            float y = -110 - (i + 1) * 166;
            if (hired)
            {
                bool maxed = lvl >= Barn.MaxWorkerLvl;
                string title = name + "  " + Loc.T("lvl") + (lvl + 1);
                string sub = Loc.T("fast") + " +" + (lvl * 18) + "%" + (maxed ? "  " + Loc.T("max") : " → +" + ((lvl + 1) * 18) + "%");
                if (maxed) Row(win, y, Icons.Get("worker" + i), title, sub, crop, null, null, Color.white, Color.white, true, null);
                else
                {
                    Row(win, y, Icons.Get("worker" + i), title, sub, crop, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                    {
                        if (!g.Spend(Cur.Coin, Barn.WorkerUpgradeCost(idx))) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                        Save.D.workerLvl[idx]++; Save.Dirty();
                        Sfx.Hire();
                        Reopen(BuildHire);
                    });
                    Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.WorkerUpgradeCost(i)));
                }
            }
            else if (!unlocked) Row(win, y, Icons.Get("worker" + i), name, Loc.T("need_field"), crop, null, null, Color.white, Color.white, false, null);
            else
            {
                Row(win, y, Icons.Get("worker" + i), name, null, crop, Loc.T("hire"), Icons.Get("coin"), UIKit.Orange, UIKit.OrangeDark, true, () =>
                {
                    if (!g.Spend(Cur.Coin, Barn.Costs[idx])) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Save.D.workers.Add(idx); Save.Dirty();
                    g.world.SpawnWorker(idx, true);
                    Reopen(BuildHire);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.Costs[i]));
            }
        }
        // ten rows: shrink them a little so the list fits on one screen
        int k = 0;
        foreach (Transform ch in win)
        {
            if (ch.name != "row") continue;
            ch.localScale = Vector3.one * 0.86f;
            ((RectTransform)ch).anchoredPosition = new Vector2(0, -100 - k * 132);
            k++;
        }
    }
}
