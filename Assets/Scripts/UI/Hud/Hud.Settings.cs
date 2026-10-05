using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- settings
    public void OpenSettings() { resetArmed = false; BuildSettings(); }

    void BuildSettings()
    {
        var win = Open("settings", Loc.T("settings"), Game.TestTools ? 870 : 720);
        if (Game.TestTools)
        {
            RectTransform tf;
            UIKit.Button("test", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 210), new Vector2(620, 110), UIKit.Orange, UIKit.OrangeDark, 28, () =>
            {
                Game.I.AddCoins(5000); Game.I.AddGems(100);
                Save.D.piggy = Mathf.Min(Store.PiggyMax, Save.D.piggy + 5000); PiggyChanged();
                Sfx.Unlock();
                Toast("+5000  +100");
            }, out tf);
            UIKit.Icon("c", tf, Icons.Get("coin"), new Vector2(-190, 0), 52); UIKit.Label("c1", tf, "+5000", 38, Color.white, TextAnchor.MiddleLeft, new Vector2(-82, 2), new Vector2(150, 60));
            UIKit.Icon("g", tf, Icons.Get("gem"), new Vector2(60, 0), 52); UIKit.Label("g1", tf, "+100", 38, Color.white, TextAnchor.MiddleLeft, new Vector2(158, 2), new Vector2(130, 60));
        }
        Row(win, -120, Icons.Get("drop"), Loc.T("sound"), null, null, Save.D.sound ? Loc.T("on") : Loc.T("off"), null, Save.D.sound ? UIKit.Green : UIKit.Grey, Save.D.sound ? UIKit.GreenDark : UIKit.GreyDark, true, () =>
        {
            Save.D.sound = !Save.D.sound; Save.Dirty();
            Sfx.SetEnabled(Save.D.sound);
            Reopen(BuildSettings);
        });
        win.GetChild(win.childCount - 1).Find("i").GetComponent<Image>().sprite = UIKit.Bolt;
        win.GetChild(win.childCount - 1).Find("i").GetComponent<Image>().color = UIKit.Orange;
        ((RectTransform)win.GetChild(win.childCount - 1).Find("i")).sizeDelta = new Vector2(76, 76);
        Row(win, -290, Icons.Get("worker0"), Loc.T("language"), null, null, Loc.T("lang_name"), null, UIKit.Blue, UIKit.BlueDark, true, () =>
        {
            Loc.Lang = 1 - Loc.Lang; Save.D.lang = Loc.Lang; Save.Dirty();
            Build();
            BuildSettings();
        });
        RectTransform f;
        UIKit.Button("reset", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(620, 110), resetArmed ? UIKit.Pink : UIKit.Grey, resetArmed ? UIKit.PinkDark : UIKit.GreyDark, 28, () =>
        {
            if (!resetArmed) { resetArmed = true; Reopen(BuildSettings); return; }
            Game.I.ResetProgress();
        }, out f);
        UIKit.Label("t", f, resetArmed ? Loc.T("reset_sure") : Loc.T("reset"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(600, 60));
    }
}
