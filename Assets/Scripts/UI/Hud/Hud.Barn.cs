using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ================================================================== the barn: what is in the storage
    public void ShowBarn(bool on)
    {
        if (!on) { if (popupKind == "barn") Close(); return; }
        if (popup != null && popupKind != "barn") return;
        BuildBarn();
    }

    /// <summary>
    /// The barn's side panel: the storage upgrade, "sell everything", and every kind of item in the storage with how
    /// many there are and what they are worth, each with "take" (into the backpack, as many as fit) and "sell".
    /// </summary>
    void BuildBarn()
    {
        var g = Game.I;
        var kinds = Barn.Kinds;
        int rows = 2 + Mathf.Max(1, kinds.Count);
        bool shrink = rows >= 6;
        var win = Open("barn", Loc.T("barn"), shrink ? 160 + rows * 132 : 170 + rows * 166, false, -30);

        // storage bin
        {
            bool maxed = Save.D.storeLvl >= Barn.MaxStoreLvl;
            string title = Loc.T("storage") + "  " + Loc.T("lvl") + (Save.D.storeLvl + 1);
            string sub = Barn.Count + "/" + Barn.Cap + (maxed ? "  " + Loc.T("max") : "  → " + Barn.CapAt(Save.D.storeLvl + 1));
            if (maxed) Row(win, -110, Icons.Get("crate"), title, sub, null, null, null, Color.white, Color.white, true, null);
            else
            {
                Row(win, -110, Icons.Get("crate"), title, sub, null, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!Upgrades.Buy(Up.Storage)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Reopen(BuildBarn);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.StoreUpgradeCost));
            }
        }

        // sell everything
        {
            int n = Barn.Count, value = Barn.StoreValue;
            Row(win, -276, Icons.Get("coin"), Loc.T("barn_sell") + "  " + n, n > 0 ? "+" + value.ToString("N0", Loc.Culture) + " " + Loc.T("coins_word") : Loc.T("barn_empty"), null, Loc.T("sell_all"), null, n > 0 ? UIKit.Orange : UIKit.Grey, n > 0 ? UIKit.OrangeDark : UIKit.GreyDark, true, () =>
            {
                int paid = g.world.barn.SellAll();
                if (paid <= 0) { Sfx.Error(); Toast(Loc.T("barn_empty")); return; }
                Sold(paid);
                Reopen(BuildBarn);
            });
        }

        // each kind of item: take it, or sell it
        if (kinds.Count == 0)
            Top(UIKit.Label("empty", win, Loc.T("barn_empty"), 38, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(800, 120)).rectTransform, 0, -442);
        for (int i = 0; i < kinds.Count; i++)
        {
            Item it = kinds[i];
            int n = Barn.CountOf(it), value = n * g.PriceOf(it);
            string name = it == Item.Carrot ? Loc.T("item_carrot") : it == Item.Wheat ? Loc.T("item_wheat") : Balance.CropIndex(it) >= 0 ? Loc.Crop(it) : "";
            Row(win, -442 - i * 166, Icons.Of(it), name + "  ×" + n, "+" + value.ToString("N0", Loc.Culture) + " " + Loc.T("coins_word"), null, Loc.T("sell"), null, UIKit.Orange, UIKit.OrangeDark, true, () =>
            {
                int paid = g.world.barn.SellKind(it);
                if (paid <= 0) { Sfx.Error(); return; }
                Sold(paid);
                Reopen(BuildBarn);
            });
            // "take", left of "sell"
            var row = win.GetChild(win.childCount - 1);
            RectTransform f;
            UIKit.Button("take", row, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-266, 0), new Vector2(170, 108), UIKit.Blue, UIKit.BlueDark, 26, () =>
            {
                if (!g.player.inv.HasSpace) { Sfx.Error(); g.player.SayFull(); Toast(Loc.T("full")); return; }
                int took = g.world.barn.Take(it);
                if (took <= 0) { Sfx.Error(); return; }
                Sfx.Pop(1.1f);
                Toast("+" + took + " " + name);
                Reopen(BuildBarn);
            }, out f);
            UIKit.Label("t", f, Loc.T("take"), 38, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(160, 60));
            // (the name is kept clear of the two buttons)
            var t = row.Find("t"); if (t != null) { var tt = t.GetComponent<Text>(); tt.rectTransform.sizeDelta = new Vector2(250, 60); tt.rectTransform.anchoredPosition = new Vector2(-130, tt.rectTransform.anchoredPosition.y); Fit(tt, 245f); }
            var s = row.Find("s"); if (s != null) { var st = s.GetComponent<Text>(); st.rectTransform.sizeDelta = new Vector2(250, 44); st.rectTransform.anchoredPosition = new Vector2(-130, st.rectTransform.anchoredPosition.y); Fit(st, 245f); }
        }
        if (shrink) ShrinkRows(win, -100);
    }

    void Sold(int paid)
    {
        var g = Game.I;
        Sfx.Cash(); Fx.Confetti(g.player.Chest + Vector3.up, 24);
        Toast("+" + paid.ToString("N0", Loc.Culture) + " " + Loc.T("coins_word"));
    }

    /// <summary>Many rows: shrink them a little and close them up, so the list fits on one screen.</summary>
    static void ShrinkRows(RectTransform win, float top)
    {
        int k = 0;
        foreach (Transform ch in win)
        {
            if (ch.name != "row") continue;
            ch.localScale = Vector3.one * 0.86f;
            ((RectTransform)ch).anchoredPosition = new Vector2(0, top - k * 132);
            k++;
        }
    }

    // ================================================================== workers (a tab of the upgrades window)
    /// <summary>The barn hires the workers of fields that stand alone: not those of factory islands, nor of crops that are no longer grown.</summary>
    static bool Listed(int crop) { return Balance.CropGrown(crop) && Factory.IndexFor(Barn.Crops[crop]) < 0; }
    public static int ListedWorkers { get { int n = 0; for (int i = 0; i < Barn.Crops.Length; i++) if (Listed(i)) n++; return n; } }

    /// <summary>The field workers, from y down: hire one, or train a hired one (each row as the barn's used to be).</summary>
    void BuildWorkers(RectTransform win, float y0)
    {
        var g = Game.I;
        int row = 0;
        for (int i = 0; i < Barn.Crops.Length; i++)
        {
            if (!Listed(i)) continue;
            int idx = i;
            bool hired = Save.D.workers.Contains(i), unlocked = g.world.WorkerUnlocked(i);
            int lvl = Save.D.workerLvl[i];
            string name = Barn.TraitName(i);
            Sprite crop = Icons.Of(Barn.Crops[i]);
            float y = y0 - row * 166;
            row++;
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
                        GameEvents.Purchase("upgrade", name + "  " + Loc.T("lvl") + (Save.D.workerLvl[idx] + 1));
                        Reopen(BuildUpgrades);
                    });
                    Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.WorkerUpgradeCost(i)));
                }
                TraitLine(win.GetChild(win.childCount - 1), i);
            }
            else if (!unlocked) { Row(win, y, Icons.Get("worker" + i), name, Loc.T("need_field"), crop, null, null, Color.white, Color.white, false, null); TraitLine(win.GetChild(win.childCount - 1), i); }
            else
            {
                Row(win, y, Icons.Get("worker" + i), name, "★ " + Barn.TraitText(i), crop, Loc.T("hire"), Icons.Get("coin"), UIKit.Orange, UIKit.OrangeDark, true, () =>
                {
                    if (!g.Spend(Cur.Coin, Barn.Costs[idx])) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Save.D.workers.Add(idx); Save.Dirty();
                    g.world.SpawnWorker(idx, true);
                    GameEvents.Purchase("hire", name);
                    Reopen(BuildUpgrades);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.Costs[i]));
                // the worker lesson points at the cheapest one, when it can be paid
                if (!Tutorial.Done && Tutorial.Step == Tutorial.Worker && Barn.Costs[i] == Tutorial.FirstWorkerCost() && Save.D.coins >= Barn.Costs[i] && win.Find(TutTarget) == null)
                {
                    var b = win.GetChild(win.childCount - 1).Find("b");
                    if (b != null && !HasTutTarget(win)) b.name = TutTarget;
                }
            }
        }
    }
}
