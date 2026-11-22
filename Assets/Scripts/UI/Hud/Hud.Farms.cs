using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- duck & goose farm / fish farm
    /// <summary>Returns false when another panel is in the way, so the farm can try again.</summary>
    public bool ShowFarm(Farm farm, bool on)
    {
        string kind = "farm" + farm.kind;
        if (!on) { if (popupKind == kind) Close(); return true; }
        if (popup != null && popupKind != kind) return false;
        BuildFarm(farm);
        return true;
    }

    void BuildFarm(Farm farm)
    {
        int rows = farm.kind == 0 ? 3 : 2;
        var win = Open("farm" + farm.kind, Loc.T(farm.kind == 0 ? "fowl_farm" : "fish_farm"), 170 + rows * 166, false, farm.kind == 0 ? -360 : -420);
        float y = -110;
        if (farm.kind == 0)
            foreach (var pen in farm.pens)
            {
                Pen p = pen;
                BuyRow(win, y, Icons.Get(p.kind == 1 ? "duck" : "goose"), Loc.T(p.kind == 1 ? "duck" : "goose") + "  " + p.Count + "/" + p.Max,
                    Mathf.RoundToInt(p.nest.interval) + " " + Loc.T("egg_rate"), p.BuyCost, p.Count >= p.Max, Loc.T("buy"), p.Buy, () => BuildFarm(farm));
                y -= 166;
            }
        else
        {
            BuyRow(win, y, Icons.Of(Item.Salmon), Loc.T("salmon") + "  " + Save.D.salmon + "/" + Farm.MaxSalmon,
                Mathf.RoundToInt(Farm.SalmonTime) + " " + Loc.T("fish_rate"), Farm.SalmonCost, Save.D.salmon >= Farm.MaxSalmon, Loc.T("buy"),
                () => { Save.D.salmon++; farm.Sync(false); Sfx.Hire(); }, () => BuildFarm(farm));
            y -= 166;
        }
        if (farm.Hired) Row(win, y, Icons.Get("farmhand" + farm.kind), Loc.T("farm_worker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else BuyRow(win, y, Icons.Get("farmhand" + farm.kind), Loc.T("farm_worker"), Loc.T("farm_worker_info"), farm.WorkerCost, false, Loc.T("hire"), farm.Hire, () => BuildFarm(farm));
    }

    public void ShowCowPen(CowPen pen, bool on)
    {
        if (!on) { if (popupKind == "cows") Close(); return; }
        if (popup != null && popupKind != "cows") return;
        BuildCowPen(pen);
    }

    void BuildCowPen(CowPen pen)
    {
        var win = Open("cows", Loc.T("cow_pen"), 660, false, -400);
        BuyRow(win, -110, Icons.Get("cow"), Loc.T("cow_name") + "  " + Save.D.cows + "/" + CowPen.MaxCows, Mathf.RoundToInt(CowPen.Refill) + " sn  x" + CowPen.HandYield, CowPen.CowCost, Save.D.cows >= CowPen.MaxCows, Loc.T("buy"), () => { Save.D.cows++; pen.Sync(true); }, () => BuildCowPen(pen));
        // the milking machine is bought first, then upgraded; without it cows are milked by hand only
        int ml = Save.D.machineLvl;
        if (ml == 0) BuyRow(win, -276, Icons.Get("machine"), Loc.T("machine"), Loc.T("machine_buy_info"), CowPen.MachineCost, false, Loc.T("buy"), () => { Save.D.machineLvl = 1; pen.Sync(true); }, () => BuildCowPen(pen));
        else BuyRow(win, -276, Icons.Get("machine"), Loc.T("machine") + "  " + Loc.T("lvl") + ml, Mathf.RoundToInt(CowPen.MilkTime) + " sn  x" + CowPen.Yield, CowPen.MachineCost, ml >= CowPen.MaxMachine, Loc.T("upgrade"), () => { Save.D.machineLvl++; pen.Sync(true); Sfx.Hire(); }, () => BuildCowPen(pen));
        if (Save.D.milker) Row(win, -442, Icons.Get("milker"), Loc.T("milker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else if (ml == 0) Row(win, -442, Icons.Get("milker"), Loc.T("milker"), Loc.T("need_machine"), null, null, null, Color.white, Color.white, false, null);
        else BuyRow(win, -442, Icons.Get("milker"), Loc.T("milker"), Loc.T("milker_info"), CowPen.MilkerCost, false, Loc.T("hire"), () => { Save.D.milker = true; pen.Sync(true); }, () => BuildCowPen(pen));
    }

    // ---- drink factories: upgrade the factory and hire / upgrade the island's worker right here
    public bool ShowFactory(Factory f, bool on)
    {
        string kind = "factory" + f.index;
        if (!on) { if (popupKind == kind) Close(); return true; }
        if (popup != null && popupKind != kind) return false;
        BuildFactory(f);
        return true;
    }

    void BuildFactory(Factory f)
    {
        var g = Game.I;
        int ci = f.CropIndex;
        Item outp = Factory.Outputs[f.index];
        bool workshop = ci < 0;         // the mill and the dairy are fed by hand
        var win = Open("factory" + f.index, Loc.T("fac" + f.index), 668, false, -360);
        Row(win, -110, Icons.Of(outp), Loc.T("drink" + f.index), f.Need + " → " + g.PriceOf(outp), Icons.Of(Factory.Inputs[f.index]), null, null, Color.white, Color.white, true, null);
        BuyRow(win, -276, Icons.Get("fac" + f.index), Loc.T(workshop ? "fac" + f.index : "factory_word") + "  " + Loc.T("lvl") + (f.Lvl + 1),
            Loc.T("fast") + " +" + (f.Lvl * 50) + "%" + (f.Lvl >= Factory.MaxLvl ? "" : " → +" + ((f.Lvl + 1) * 50) + "%"),
            f.UpgradeCost, f.Lvl >= Factory.MaxLvl, Loc.T("upgrade"), () => { Save.D.factoryLvl[f.index]++; f.Rebuild(true); }, () => BuildFactory(f));
        SecondLine(win.GetChild(win.childCount - 1), Loc.T("capacity_word") + " " + f.StockCap + (f.Lvl >= Factory.MaxLvl ? "" : " → " + Balance.FactoryStockCap(f.Lvl + 1))
            + "   •   " + Loc.T("fac_price") + " +%" + Mathf.RoundToInt(Balance.FactoryPricePerLevel * f.Lvl * 100f) + (f.Lvl >= Factory.MaxLvl ? "" : " → +%" + Mathf.RoundToInt(Balance.FactoryPricePerLevel * (f.Lvl + 1) * 100f)));
        if (workshop)
        {
            Row(win, -442, Icons.Of(Factory.Inputs[f.index]), Loc.T("workshop_feed"), Loc.T("workshop_info" + f.index), null, null, null, Color.white, Color.white, true, null);
            return;
        }
        bool hired = Save.D.workers.Contains(ci);
        int wl = Save.D.workerLvl[ci];
        if (hired)
            BuyRow(win, -442, Icons.Get("worker" + ci), Barn.TraitName(ci) + "  " + Loc.T("lvl") + (wl + 1),
                Loc.T("fast") + " +" + (wl * 18) + "%" + (wl >= Barn.MaxWorkerLvl ? "" : " → +" + ((wl + 1) * 18) + "%"),
                Barn.WorkerUpgradeCost(ci), wl >= Barn.MaxWorkerLvl, Loc.T("upgrade"), () => { Save.D.workerLvl[ci]++; Sfx.Hire(); }, () => BuildFactory(f));
        else if (!g.world.WorkerUnlocked(ci)) Row(win, -442, Icons.Get("worker" + ci), Barn.TraitName(ci), Loc.T("need_field"), null, null, null, Color.white, Color.white, false, null);
        else BuyRow(win, -442, Icons.Get("worker" + ci), Barn.TraitName(ci), Loc.T("fac_worker_info"), Barn.Costs[ci], false, Loc.T("hire"), () => { Save.D.workers.Add(ci); g.world.SpawnWorker(ci, true); }, () => BuildFactory(f));
        TraitLine(win.GetChild(win.childCount - 1), ci);
    }

    /// <summary>Adds the worker's talent as a third line to the row that was just built.</summary>
    static void TraitLine(Transform row, int crop) { SecondLine(row, "★ " + Barn.TraitText(crop)); }

    /// <summary>A second, smaller line of text under a row's own (the row's texts move up a little to make room).</summary>
    static void SecondLine(Transform row, string text)
    {
        var t = row.Find("t"); var s = row.Find("s");
        if (t != null) ((RectTransform)t).anchoredPosition += new Vector2(0, 14);
        if (s != null) ((RectTransform)s).anchoredPosition += new Vector2(0, 16);
        var si = row.Find("si"); if (si != null) ((RectTransform)si).anchoredPosition += new Vector2(0, 16);
        var tl = UIKit.Label("trait", row, text, 28, UIKit.TealDark, TextAnchor.MiddleLeft, new Vector2(-60, -52), new Vector2(380, 36));
        if (tl.preferredWidth > 384f) tl.fontSize = Mathf.Max(18, Mathf.FloorToInt(28f * 384f / tl.preferredWidth));       // (a long line is written smaller, clear of the button)
    }

    // ---- bee garden: hives are bought for the big tree, up to three
    public bool ShowBeeTree(BeeTree tree, bool on)
    {
        if (!on) { if (popupKind == "beetree") Close(); return true; }
        if (popup != null && popupKind != "beetree") return false;
        BuildBeeTree(tree);
        return true;
    }

    void BuildBeeTree(BeeTree tree)
    {
        var win = Open("beetree", Loc.T("bee_tree"), 150 + 3 * 166, false, -360);
        int hives = BeeTree.Hives;
        bool maxed = hives >= BeeTree.MaxHives;
        string each = string.Format(Loc.T("hive_rate"), Mathf.RoundToInt(BeeTree.Interval / 60f));
        // every upgrade of the tree is one more hive
        BuyRow(win, -110, Icons.Get("beetree"), Loc.T("bee_tree") + "  " + Loc.T("lvl") + (hives + 1),
            Loc.T("hive_word") + " " + hives + (maxed ? "" : " → " + (hives + 1)), BeeTree.HiveCost, maxed, Loc.T("upgrade"), () => { tree.AddHive(); Sfx.Unlock(); }, () => BuildBeeTree(tree));
        Row(win, -276, Icons.Of(Item.Honeycomb), Loc.T("hive_combs") + "  " + BeeTree.TotalCombs + "/" + hives * BeeTree.Cap, hives > 0 ? each : Loc.T("hive_none"), null, null, null, Color.white, Color.white, hives > 0, null);
        // the beekeeper carries the combs to the barn
        if (BeeTree.KeeperHired) Row(win, -442, Icons.Get("beekeeper"), Loc.T("bee_worker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else BuyRow(win, -442, Icons.Get("beekeeper"), Loc.T("bee_worker"), Loc.T("bee_worker_info"), Balance.BeeWorkerCost, false, Loc.T("hire"), tree.HireKeeper, () => BuildBeeTree(tree));
    }
}
