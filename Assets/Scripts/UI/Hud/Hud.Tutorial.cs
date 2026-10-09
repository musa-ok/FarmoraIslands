using UnityEngine;
using UnityEngine.UI;

/// <summary>The tutorial chip at the top of the screen (which lesson, how far) and the nudges that go with a lesson.</summary>
public partial class Hud
{
    RectTransform tutRoot, tutFill, shopBtn, mapBtn;
    Text tutStepT, tutT, tutProgT;
    const float TutBarW = 300f;

    void BuildTutorialChip()
    {
        var p = UIKit.Panel("tutorial", main, TC, TC, new Vector2(0, -46), new Vector2(440, 96), new Color(0.06f, 0.16f, 0.36f, 0.86f), 34);
        tutRoot = (RectTransform)p.transform;
        var num = UIKit.Icon("n", tutRoot, UIKit.Dot, new Vector2(-170, 0), 70, Gold);
        tutStepT = UIKit.Label("t", num.transform, "1", 34, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -1), new Vector2(70, 50));
        tutT = UIKit.Label("text", tutRoot, "", 32, Color.white, TextAnchor.MiddleLeft, new Vector2(40, 20), new Vector2(330, 44));
        var track = UIKit.Panel("bar", tutRoot, MC, MC, new Vector2(10, -24), new Vector2(TutBarW - 50, 16), new Color(1, 1, 1, 0.25f), 8);
        tutFill = UIKit.Panel("f", track.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(16, 16), UIKit.Green, 8).rectTransform;
        tutProgT = UIKit.Label("p", tutRoot, "", 24, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleRight, new Vector2(176, -24), new Vector2(80, 30));
        RefreshTutorial();
    }

    void ListenTutorial()
    {
        GameEvents.TutorialStep += step =>
        {
            int done = step - 1;
            if (Tutorial.Done) Banner(Loc.T("tut_all"), "+" + Balance.TutorialGems + " " + Loc.T("gems_word"), Gold, UIKit.OrangeDark, true, () => { Sfx.LevelUp(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 60); });
            else Banner(Loc.T("tut_done"), Tutorial.Name(done) + "   +" + Balance.TutorialCoins[done] + " " + Loc.T("coins_word"), UIKit.Teal, UIKit.TealDark, false, () => Sfx.Unlock());
            RefreshTutorial();
            if (tutRoot != null && tutRoot.gameObject.activeSelf) Tw.Punch(tutRoot, 0.12f, 0.4f);
        };
    }

    /// <summary>Once a second: the chip's progress, and a nudge on the button the lesson is about.</summary>
    void TickTutorial()
    {
        RefreshTutorial();
        if (Tutorial.Done || PopupOpen) return;
        if (Tutorial.Step == Tutorial.Upgrade && shopBtn != null) Tw.Punch(shopBtn, 0.12f, 0.5f);
        if (Tutorial.Step == Tutorial.NewArea && mapBtn != null) Tw.Punch(mapBtn, 0.14f, 0.5f);
    }

    void RefreshTutorial()
    {
        if (tutRoot == null) return;
        bool on = !Tutorial.Done;
        if (tutRoot.gameObject.activeSelf != on) tutRoot.gameObject.SetActive(on);
        if (!on) return;
        int step = Tutorial.Step, have = Tutorial.Progress(step), want = Tutorial.Target(step);
        tutStepT.text = (step + 1).ToString();
        tutT.text = Tutorial.Text(step);
        tutProgT.text = want > 1 ? have + "/" + want : (step + 1) + "/" + Tutorial.Steps;
        float k = want > 1 ? have / (float)want : 0f;
        tutFill.gameObject.SetActive(k > 0.01f);
        tutFill.sizeDelta = new Vector2(Mathf.Max(16f, (TutBarW - 50) * k), 16);
    }
}
