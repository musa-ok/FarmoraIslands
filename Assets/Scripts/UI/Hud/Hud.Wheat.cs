using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- wheat farm: tractor and silo upgrades
    public void ShowWheatFarm(bool on)
    {
        if (!on) { if (popupKind == "wheat") Close(); return; }
        if (popup != null && popupKind != "wheat") return;
        BuildWheatFarm();
    }

    void BuildWheatFarm()
    {
        var win = Open("wheat", Loc.T("wheat_farm"), 666, false, -360);
        BuyRow(win, -442, Icons.Of(Item.Wheat), Loc.T("field") + "  " + Loc.T("lvl") + (Save.D.wheatLvl + 1),
            Save.D.wheatLvl >= WheatField.MaxLvl ? WheatField.Rows + " " + Loc.T("cells") : WheatField.Rows + " → " + (WheatField.Rows + 2) + " " + Loc.T("cells"),
            WheatField.ExpandCost, Save.D.wheatLvl >= WheatField.MaxLvl, Loc.T("buy"), () =>
            {
                // the island grows southwards first, then the field fills the new land
                Save.D.wheatLvl++;
                var w = Game.I.world;
                w.Unlock("wheat_x" + Save.D.wheatLvl, w.wheat.transform.position);
                w.wheat.SetLevel(true);
            }, BuildWheatFarm);
        BuyRow(win, -110, Icons.Get("tractor"), Loc.T("tractor") + "  " + Loc.T("lvl") + (Save.D.tractorLvl + 1),
            Loc.T("load") + " " + Tractor.Cap + " → " + (Tractor.Cap + 20) + ",  " + Loc.T("fast") + " +8%",
            Tractor.UpgradeCost, Save.D.tractorLvl >= Tractor.MaxLvl, Loc.T("upgrade"), () => { Save.D.tractorLvl++; Sfx.Hire(); }, BuildWheatFarm);
        BuyRow(win, -276, Icons.Get("silo"), Loc.T("silo") + "  " + Loc.T("lvl") + (Save.D.siloLvl + 1),
            Loc.T("capacity_word") + " " + Silo.Cap + " → " + (Silo.Cap + 100),
            Silo.UpgradeCost, Save.D.siloLvl >= Silo.MaxLvl, Loc.T("upgrade"), () => { Save.D.siloLvl++; Sfx.Hire(); }, BuildWheatFarm);
    }

    // ---- bakery: what is inside, the oven's level, the helper
    public void ShowBakery(bool on)
    {
        if (!on) { if (popupKind == "bakery") Close(); return; }
        if (popup != null && popupKind != "bakery") return;
        BuildBakery();
    }

    void BuildBakery()
    {
        var g = Game.I;
        var sd = Save.D;
        var win = Open("bakery", Loc.T("bakery"), 834, false, -300);
        int lvl = sd.bakeryLvl;
        // flour -> dough -> bread
        Row(win, -110, Icons.Of(Item.Bread), Loc.T("prod0"), "1 → " + g.PriceOf(Item.Bread) + "     " + Loc.T("flour_word") + " " + sd.bakeryFlour + "  •  " + Loc.T("dough_word") + " " + sd.bakeryDough,
            Icons.Of(Item.Flour), null, null, Color.white, Color.white, true, null);
        BuyRow(win, -276, Icons.Get("oven"), Loc.T("oven") + "  " + Loc.T("lvl") + (lvl + 1),
            Loc.T("fast") + " +" + (lvl * 50) + "%" + (lvl >= Bakery.MaxLvl ? "" : " → +" + ((lvl + 1) * 50) + "%"),
            Bakery.UpgradeCost, lvl >= Bakery.MaxLvl, Loc.T("upgrade"), () => { Save.D.bakeryLvl++; Sfx.Unlock(); Fx.Confetti(g.player.Chest + Vector3.up, 24); }, BuildBakery);
        SecondLine(win.GetChild(win.childCount - 1), Loc.T("capacity_word") + " " + Balance.BakeryFlourCap(lvl) + (lvl >= Bakery.MaxLvl ? "" : " → " + Balance.BakeryFlourCap(lvl + 1)));
        if (sd.bakeryWorker) Row(win, -442, Icons.Get("farmhand1"), Loc.T("farm_worker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else BuyRow(win, -442, Icons.Get("farmhand1"), Loc.T("farm_worker"), Loc.T("farm_worker_info"), Bakery.WorkerCost, false, Loc.T("hire"), g.world.bakery.Hire, BuildBakery);
        // the baker fetches the flour from the mill (or the barn) and puts it in
        if (sd.baker) Row(win, -608, Icons.Get("baker"), Loc.T("baker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else BuyRow(win, -608, Icons.Get("baker"), Loc.T("baker"), Loc.T("baker_info"), Balance.BakerCost, false, Loc.T("hire"), g.world.bakery.HireBaker, BuildBakery);
    }
}
