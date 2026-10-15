using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- garage: vehicles are bought once with emeralds and then ridden for free
    public void OpenBike() { BuildGarage(); }

    void BuildGarage()
    {
        var g = Game.I;
        int n = Models.VehicleCount;
        bool riding = Save.D.vehicle >= 0;
        var win = Open("garage", Loc.T("garage"), 136 + n * 166 + (riding ? 150 : 0));
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            bool owned = Save.D.vehicles.Contains(i), current = Save.D.vehicle == i;
            float y = -110 - i * 166;
            string sub = Loc.T("fast") + " +" + Mathf.RoundToInt((Player.VehicleSpeed(i) - 1f) * 100f) + "%";
            if (current) Row(win, y, Icons.Get("veh" + i), Loc.T("veh" + i), sub + "   •  " + Loc.T("riding"), null, null, null, Color.white, Color.white, true, null, new Color32(0xBF, 0xF0, 0xD2, 255));
            else if (owned) Row(win, y, Icons.Get("veh" + i), Loc.T("veh" + i), sub, null, Loc.T("ride"), null, UIKit.Blue, UIKit.BlueDark, true, () => { g.player.SetVehicle(idx); Sfx.Hire(); Close(); });
            else if (Balance.VehiclePack(i) != null)
            {
                // sold for real money: the button shows its price and goes through the store
                Pack pack = Store.Find(Balance.VehiclePack(i));
                Row(win, y, Icons.Get("veh" + i), Loc.T("veh" + i), sub, null, Store.PriceText(pack), null, UIKit.Green, UIKit.GreenDark, true, () =>
                    Store.Buy(pack, ok =>
                    {
                        if (!ok) { StoreFailed(); return; }
                        Sfx.Unlock(); Fx.Confetti(g.player.Chest + Vector3.up, 40);
                        Toast(Loc.T("veh" + idx) + "!");
                        if (popupKind == "garage") Close();
                    }));
            }
            else
            {
                Row(win, y, Icons.Get("veh" + i), Loc.T("veh" + i), sub, null, Loc.T("buy"), Icons.Get("gem"), UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!g.SpendGems(Balance.VehicleCost[idx])) { Sfx.Error(); Toast(Loc.T("no_gems")); return; }
                    Save.D.vehicles.Add(idx); Save.Dirty();
                    g.player.SetVehicle(idx);
                    Sfx.Unlock();
                    Close();
                });
                Price(win.GetChild(win.childCount - 1), Balance.VehicleCost[i].ToString());
            }
        }
        if (riding)
        {
            RectTransform f;
            UIKit.Button("walk", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(460, 110), UIKit.Grey, UIKit.GreyDark, 28, () => { g.player.SetVehicle(-1); Close(); }, out f);
            UIKit.Label("t", f, Loc.T("walk"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(440, 60));
        }
    }
}
