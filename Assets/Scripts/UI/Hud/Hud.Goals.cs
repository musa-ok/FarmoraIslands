using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The "Goals" window: customer orders, daily quests and achievements, behind one button on the left.</summary>
public partial class Hud
{
    int goalTab;
    RectTransform goalDot;
    readonly List<Text> orderTimers = new List<Text>();
    readonly List<int> orderTimerSlot = new List<int>();
    Text questResetT;

    static readonly Color CardOn = new Color32(0xFF, 0xE9, 0xC4, 255), CardOff = new Color32(0xE4, 0xE0, 0xD8, 255), CardDone = new Color32(0xBF, 0xF0, 0xD2, 255);

    void BuildGoalsButton()
    {
        RectTransform face;
        UIKit.Button("goals", main, TL, TL, new Vector2(26, -1072), new Vector2(98, 98), UIKit.Teal, UIKit.TealDark, 24, OpenGoals, out face);
        UIKit.Icon("i", face, UIKit.Check, Vector2.zero, 74);
        goalDot = UIKit.Icon("dot", face, UIKit.Dot, new Vector2(42, 40), 30, new Color(1f, 0.22f, 0.28f)).rectTransform;
        goalDot.gameObject.SetActive(false);
    }

    void ListenGoals()
    {
        GameEvents.OrderDone += (it, n, coins) => Banner(Loc.T(Shipping.JustSailed ? "ship_done" : "order_done"), "+" + Loc.Num(coins) + " " + Loc.T("coins_word"), UIKit.Orange, UIKit.OrangeDark, false, () => Sfx.Cash());
        GameEvents.Discovered += it => Banner(Loc.T("col_new"), Loc.T("goal_tab3") + "  %" + Collection.Percent, UIKit.Blue, UIKit.BlueDark, false, () => Sfx.Gem());
        GameEvents.BoostChanged += b => Toast(BoostName(b) + (Boosts.Left(b) > 0f ? "!" : " " + Loc.T("boost_over")));
        GameEvents.GoalReady += (kind, text) => Banner(Loc.T(kind == "quest" ? "quest_done" : kind == "season" ? "season_up" : "ach_done"), text, UIKit.Teal, UIKit.TealDark, false, () => Sfx.Quest());
    }

    /// <summary>Once a second: the red dot, the countdowns, and a refresh when a new customer arrives.</summary>
    void TickGoals()
    {
        TickHarbor();
        TickSeason();
        TickOffer();
        TickCardsDot();
        TickDeals();
        bool ready = Quests.AnyReady || Achievements.AnyReady;
        if (!ready && Orders.Unlocked) for (int i = 0; i < Orders.List.Count; i++) if (Orders.CanDeliver(i)) { ready = true; break; }
        if (goalDot != null && goalDot.gameObject.activeSelf != ready) goalDot.gameObject.SetActive(ready);
        if (popupKind != "goals") return;
        for (int i = 0; i < orderTimers.Count; i++) if (orderTimers[i] != null) orderTimers[i].text = Clock(Orders.SecondsLeft(orderTimerSlot[i]));
        if (questResetT != null) questResetT.text = Loc.T("quest_reset") + " " + Duration(Quests.SecondsToReset);
    }

    static void Cheer() { Sfx.Unlock(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 36); }

    public void OrdersChanged() { if (popupKind == "goals" && goalTab == 0) Reopen(BuildGoals); }

    static string Clock(int s) { return (s / 60) + ":" + (s % 60).ToString("00"); }

    public void OpenGoals() { BuildGoals(); }
    public void OpenGoals(int tab) { goalTab = tab; BuildGoals(); }

    void BuildGoals()
    {
        orderTimers.Clear(); orderTimerSlot.Clear(); questResetT = null;
        Quests.Refresh(); Orders.Tick();
        float[] heights = { 1090, 1100, 1340, 1560 };
        var win = Open("goals", Loc.T("goals"), heights[goalTab]);
        bool[] dots = { false, Quests.AnyReady, Achievements.AnyReady, false };
        if (Orders.Unlocked) for (int i = 0; i < Orders.List.Count; i++) if (Orders.CanDeliver(i)) dots[0] = true;
        for (int t = 0; t < 4; t++)
        {
            int tab = t; bool on = t == goalTab;
            RectTransform tf;
            UIKit.Button("tab" + t, win, TC, TC, new Vector2(-309 + t * 206, -96), new Vector2(198, 92), on ? UIKit.Orange : UIKit.Grey, on ? UIKit.OrangeDark : UIKit.GreyDark, 24, () => { goalTab = tab; Reopen(BuildGoals); }, out tf);
            UIKit.Label("t", tf, Loc.T("goal_tab" + t), 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(192, 60));
            if (dots[t]) UIKit.Icon("dot", tf, UIKit.Dot, new Vector2(82, 30), 24, new Color(1f, 0.22f, 0.28f));
        }
        if (goalTab == 0) BuildOrders(win);
        else if (goalTab == 1) BuildQuests(win);
        else if (goalTab == 2) BuildAchievements(win);
        else BuildCollection(win);
    }

    static Image Bar(Transform parent, Vector2 pos, float w, float h, float k, Color col)
    {
        var track = UIKit.Panel("bar", parent, MC, MC, pos, new Vector2(w, h), Track, h * 0.5f);
        k = Mathf.Clamp01(k);
        if (k > 0.001f) UIKit.Panel("f", track.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(Mathf.Max(h, w * k), h), col, h * 0.5f);
        return track;
    }

    static Sprite StatIcon(Stat s)
    {
        switch (s)
        {
            case Stat.Harvested: return Icons.Get("scythe");
            case Stat.Sold: return Icons.Get("stall");
            case Stat.Earned: return Icons.Get("coin");
            case Stat.Produced: return Icons.Get("hen");
            case Stat.Fish: return Icons.Get("rod");
            case Stat.Fruit: return Icons.Get("tree");
            case Stat.Orders: return Icons.Get("crate");
            case Stat.Purchases: return Icons.Get("basket");
            case Stat.Lands: return Icons.Get("block");
            default: return UIKit.Star;
        }
    }

    // ================================================================== orders
    void BuildOrders(RectTransform win)
    {
        if (!Orders.Unlocked)
        {
            Top(UIKit.Label("t", win, Loc.T("orders_locked"), 44, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(800, 120)).rectTransform, 0, -500);
            return;
        }
        Top(UIKit.Label("info", win, Loc.T("orders_info"), 30, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(840, 44)).rectTransform, 0, -224);
        for (int i = 0; i < Orders.List.Count; i++)
        {
            int slot = i;
            var o = Orders.List[i];
            bool empty = Orders.Empty(o);
            var card = UIKit.Panel("order", win, TC, TC, new Vector2(0, -262 - i * 266), new Vector2(820, 246), empty ? CardOff : CardOn, 32).transform;
            RectTransform f;
            if (empty && Orders.Waiting(i))
            {
                UIKit.Label("t", card, Loc.T("order_more"), 38, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(760, 120));
                continue;
            }
            if (empty)
            {
                UIKit.Label("t", card, Loc.T("order_wait"), 40, Soil, TextAnchor.MiddleLeft, new Vector2(-120, 30), new Vector2(520, 60));
                orderTimers.Add(UIKit.Label("c", card, Clock(Orders.SecondsLeft(i)), 64, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-120, -40), new Vector2(520, 80)));
                orderTimerSlot.Add(i);
                UIKit.Button("now", card, MC, MC, new Vector2(262, 0), new Vector2(250, 104), UIKit.Blue, UIKit.BlueDark, 26, () =>
                    Ads.ShowRewarded("order", () => { Orders.RefillNow(slot); if (popupKind == "goals") Reopen(BuildGoals); }), out f);
                UIKit.Icon("ad", f, UIKit.Play, new Vector2(-86, 0), 40);
                UIKit.Label("t", f, Loc.T("order_now"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(20, 2), new Vector2(180, 60));
                continue;
            }
            Item it = (Item)o.item;
            int have = Mathf.Min(Orders.Have(it), o.count);
            bool can = have >= o.count;
            UIKit.Icon("ring", card, UIKit.Dot, new Vector2(-316, 0), 170, new Color32(0xF5, 0xC2, 0x82, 255));
            UIKit.Icon("i", card, Icons.Of(it), new Vector2(-316, 2), 150);
            UIKit.Label("n", card, "× " + o.count, 66, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-60, 56), new Vector2(330, 80));
            if (o.kind != Orders.Normal)
            {
                var chip = UIKit.Panel("kind", card, MC, MC, new Vector2(66, 60), new Vector2(150, 44), o.kind == Orders.Big ? UIKit.Orange : UIKit.Blue, 22);
                UIKit.Label("t", chip.transform, Loc.T(o.kind == Orders.Big ? "order_big" : "order_special"), 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(146, 44));
            }
            Bar(card, new Vector2(-80, -12), 290, 26, have / (float)o.count, can ? UIKit.Green : UIKit.Orange);
            UIKit.Label("h", card, have + " / " + o.count, 30, can ? UIKit.GreenDark : Soil, TextAnchor.MiddleLeft, new Vector2(-80, -58), new Vector2(290, 40));
            // what the customer pays
            UIKit.Icon("c", card, Icons.Get("coin"), new Vector2(168, 66), 56);
            UIKit.Label("p", card, Loc.Num(o.coins), 44, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(288, 67), new Vector2(170, 56));
            if (o.gems > 0)
            {
                UIKit.Icon("g", card, Icons.Get("gem"), new Vector2(318, 66), 50);
                UIKit.Label("gp", card, o.gems.ToString(), 40, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(396, 67), new Vector2(90, 56));
            }
            UIKit.Button("give", card, MC, MC, new Vector2(214, -46), new Vector2(236, 104), can ? UIKit.Green : UIKit.Grey, can ? UIKit.GreenDark : UIKit.GreyDark, 26, () =>
            {
                if (!Orders.Deliver(slot)) { Sfx.Error(); Toast(Loc.T("order_missing")); return; }
                Fx.Confetti(Game.I.player.Chest + Vector3.up, 30);
                if (popupKind == "goals") Reopen(BuildGoals);
            }, out f);
            UIKit.Label("t", f, Loc.T("order_give"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(226, 60));
            UIKit.Button("no", card, MC, MC, new Vector2(372, -46), new Vector2(60, 60), UIKit.Grey, UIKit.GreyDark, 20, () =>
            {
                Sfx.Tap(); Orders.Discard(slot);
                if (popupKind == "goals") Reopen(BuildGoals);
            }, out f);
            UIKit.Icon("x", f, UIKit.Cross, Vector2.zero, 34);
        }
    }

    // ================================================================== daily quests
    void BuildQuests(RectTransform win)
    {
        var list = Quests.List;
        for (int i = 0; i < list.Count; i++)
        {
            int idx = i;
            var q = list[i];
            bool done = Quests.Done(q);
            var card = UIKit.Panel("quest", win, TC, TC, new Vector2(0, -214 - i * 210), new Vector2(820, 192), q.claimed ? CardDone : CardOn, 32).transform;
            UIKit.Icon("ring", card, UIKit.Dot, new Vector2(-326, 0), 136, new Color32(0xF5, 0xC2, 0x82, 255));
            UIKit.Icon("i", card, StatIcon((Stat)q.stat), new Vector2(-326, 2), 112);
            UIKit.Label("t", card, Quests.Text(q), 40, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-10, 50), new Vector2(480, 54));
            Bar(card, new Vector2(-40, 2), 420, 26, Quests.Progress(q) / (float)q.target, done ? UIKit.Green : UIKit.Blue);
            UIKit.Label("p", card, Quests.Progress(q).ToString("N0", Loc.Culture) + " / " + q.target.ToString("N0", Loc.Culture), 28, Soil, TextAnchor.MiddleLeft, new Vector2(-40, -44), new Vector2(240, 40));
            UIKit.Icon("c", card, Icons.Get("coin"), new Vector2(40, -46), 42);
            UIKit.Label("cp", card, Loc.Num(Quests.RewardCoins), 30, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(118, -45), new Vector2(110, 40));
            UIKit.Icon("g", card, Icons.Get("gem"), new Vector2(140, -46), 38);
            UIKit.Label("gp", card, Balance.QuestGems.ToString(), 30, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(196, -45), new Vector2(60, 40));
            if (q.claimed) { UIKit.Icon("ok", card, UIKit.Check, new Vector2(300, 0), 90, UIKit.GreenDark); continue; }
            if (!done) continue;
            RectTransform f;
            UIKit.Button("claim", card, MC, MC, new Vector2(296, 0), new Vector2(190, 100), UIKit.Green, UIKit.GreenDark, 26, () =>
            {
                if (!Quests.Claim(idx)) return;
                Cheer(); if (popupKind == "goals") Reopen(BuildGoals);
            }, out f);
            UIKit.Label("t", f, Loc.T("claim"), 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(180, 60));
        }
        // bonus for finishing the whole day
        float y = -214 - Balance.QuestCount * 210;
        var bonus = UIKit.Panel("bonus", win, TC, TC, new Vector2(0, y), new Vector2(820, 150), Save.D.questBonus ? CardDone : new Color32(0xFF, 0xD9, 0x5A, 255), 32).transform;
        UIKit.Icon("i", bonus, Icons.Get("gift"), new Vector2(-326, 0), 116);
        UIKit.Label("t", bonus, Loc.T("quest_bonus"), 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-10, 24), new Vector2(480, 50));
        UIKit.Icon("g", bonus, Icons.Get("gem"), new Vector2(-226, -30), 46);
        UIKit.Label("gp", bonus, "+" + Balance.QuestBonusGems, 34, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-100, -29), new Vector2(180, 44));
        if (Save.D.questBonus) UIKit.Icon("ok", bonus, UIKit.Check, new Vector2(300, 0), 80, UIKit.GreenDark);
        else if (Quests.BonusReady)
        {
            RectTransform f;
            UIKit.Button("claim", bonus, MC, MC, new Vector2(296, 0), new Vector2(190, 96), UIKit.Green, UIKit.GreenDark, 26, () =>
            {
                if (!Quests.ClaimBonus()) return;
                Cheer(); if (popupKind == "goals") Reopen(BuildGoals);
            }, out f);
            UIKit.Label("t", f, Loc.T("claim"), 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(180, 60));
        }
        questResetT = UIKit.Label("reset", win, Loc.T("quest_reset") + " " + Duration(Quests.SecondsToReset), 32, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(800, 44));
        Top(questResetT.rectTransform, 0, y - 196);
    }

    // ================================================================== achievements
    void BuildAchievements(RectTransform win)
    {
        for (int i = 0; i < Balance.Achievements.Length; i++)
        {
            int idx = i;
            var def = Balance.Achievements[i];
            bool finished = Achievements.Finished(i), can = Achievements.CanClaim(i);
            int tier = Achievements.Tier(i), value = Achievements.Value(i), target = Achievements.Target(i);
            var card = UIKit.Panel("ach", win, TC, TC, new Vector2(0, -206 - i * 110), new Vector2(820, 100), finished ? CardDone : CardOn, 26).transform;
            var ic = UIKit.Icon("i", card, StatIcon(def.stat), new Vector2(-360, 0), 78, def.stat == Stat.Level ? (Color?)Gold : null);
            UIKit.Label("n", card, Loc.T(def.name), 34, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-190, 22), new Vector2(230, 44));
            for (int s = 0; s < def.tiers.Length; s++) UIKit.Icon("s" + s, card, UIKit.Star, new Vector2(-40 + s * 34, 24), 34, s < tier ? Gold : new Color32(0xD9, 0xCB, 0xAE, 255));
            UIKit.Label("d", card, Achievements.Text(i), 26, Soil, TextAnchor.MiddleLeft, new Vector2(-130, -24), new Vector2(350, 36));
            if (!finished)
            {
                Bar(card, new Vector2(168, 22), 150, 18, value / (float)target, can ? UIKit.Green : UIKit.Blue);
                UIKit.Label("p", card, Loc.Num(Mathf.Min(value, target)) + " / " + Loc.Num(target), 24, Soil, TextAnchor.MiddleCenter, new Vector2(168, -22), new Vector2(200, 34));
            }
            if (finished) { UIKit.Icon("ok", card, UIKit.Check, new Vector2(330, 0), 64, UIKit.GreenDark); continue; }
            if (can)
            {
                RectTransform f;
                UIKit.Button("claim", card, MC, MC, new Vector2(326, 0), new Vector2(150, 78), UIKit.Green, UIKit.GreenDark, 22, () =>
                {
                    if (!Achievements.Claim(idx)) return;
                    Cheer(); if (popupKind == "goals") Reopen(BuildGoals);
                }, out f);
                UIKit.Icon("g", f, Icons.Get("gem"), new Vector2(-36, 0), 40);
                UIKit.Label("t", f, "+" + Achievements.Gems(i), 34, Color.white, TextAnchor.MiddleCenter, new Vector2(24, 2), new Vector2(80, 50));
            }
            else
            {
                UIKit.Icon("g", card, Icons.Get("gem"), new Vector2(300, 0), 44);
                UIKit.Label("gp", card, Achievements.Gems(i).ToString(), 32, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(376, 1), new Vector2(80, 44));
            }
        }
    }
}
