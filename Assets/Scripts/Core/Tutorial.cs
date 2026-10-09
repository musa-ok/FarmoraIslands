using UnityEngine;

/// <summary>
/// The first-session tutorial: six short lessons taught one at a time, in this order:
/// harvest, sell, upgrade, hire a worker, open a factory, open a new area from the map.
/// A lesson is finished by doing the thing; the HUD shows which lesson is on and how far it is.
/// </summary>
public static class Tutorial
{
    public const int Steps = 6;
    public const int Harvest = 0, Sell = 1, Upgrade = 2, Worker = 3, Factory = 4, NewArea = 5;

    public static int Step => Save.D.tutStep;
    public static bool Done => Save.D.tutStep >= Steps;

    public static void Init()
    {
        GameEvents.StatChanged += s => Check();
        GameEvents.UpgradeBought += (node, level) => Check();
        GameEvents.Purchased += (kind, what) => Check();
        GameEvents.Unlocked += (id, land) => Check();
    }

    /// <summary>How much the lesson asks for, and how much of it is done.</summary>
    public static int Target(int step) { return step == Harvest ? Balance.TutorialHarvest : step == Sell ? Balance.TutorialSell : 1; }

    public static int Progress(int step)
    {
        var d = Save.D;
        switch (step)
        {
            case Harvest: return Mathf.Min(Stats.Get(Stat.Harvested), Target(step));
            case Sell: return Mathf.Min(Stats.Get(Stat.Sold), Target(step));
            case Upgrade: { int n = 0; foreach (Up u in Balance.AllUps) n += Upgrades.Level(u); return Mathf.Min(n, 1); }
            case Worker: return Mathf.Min(d.workers.Count, 1);
            case Factory: { foreach (string id in d.unlocked) if (id.EndsWith("_fac")) return 1; return 0; }
            default: return d.unlocked.Count > d.tutBase ? 1 : 0;
        }
    }

    public static string Name(int step) { return Loc.T("tut_name" + step); }
    public static string Text(int step) { return string.Format(Loc.T("tut" + step), Target(step)); }

    /// <summary>Finishes every lesson whose task is done (called whenever something relevant happens).</summary>
    public static void Check()
    {
        var d = Save.D;
        int guard = 0;
        while (!Done && Progress(d.tutStep) >= Target(d.tutStep) && guard++ < Steps)
        {
            int finished = d.tutStep;
            d.tutStep++;
            if (d.tutStep == NewArea) d.tutBase = d.unlocked.Count;
            Save.Dirty();
            Game.I.AddCoins(Balance.TutorialCoins[finished]);
            if (Done) { Game.I.AddGems(Balance.TutorialGems); Chests.Give(ChestKind.Silver, 1); }
            GameEvents.Tutorial(d.tutStep);
            global::Progress.Add(Balance.TutorialXp);
        }
    }

    /// <summary>
    /// What the guide arrow should say for the lesson in progress, when the lesson can be done right now.
    /// Returns false to leave the arrow to its usual advice (farming, selling, the next purchase).
    /// </summary>
    public static bool Guide(GuideArrow arrow)
    {
        if (Done) return false;
        var g = Game.I; var w = g.world;
        int coins = Save.D.coins;
        switch (Save.D.tutStep)
        {
            case Upgrade:
            {
                int cheapest = int.MaxValue;
                foreach (Up u in Balance.AllUps) if (!Upgrades.Maxed(u) && Upgrades.Locked(u) == null) cheapest = Mathf.Min(cheapest, Upgrades.Cost(u));
                if (coins < cheapest) return false;
                arrow.Say(Loc.T("tut_hint2"));
                return true;
            }
            case Worker:
            {
                if (w.barn == null)
                {
                    var pad = w.PadFor("bridge1");
                    if (pad == null || !pad.Affordable) return false;
                    arrow.Point(pad.Pos, 1.3f, string.Format(Loc.T("hint_buy"), pad.title));
                    return true;
                }
                int cheapest = int.MaxValue;
                for (int i = 0; i < Barn.Crops.Length; i++)
                    if (!Save.D.workers.Contains(i) && w.WorkerUnlocked(i) && global::Factory.IndexFor(Barn.Crops[i]) < 0) cheapest = Mathf.Min(cheapest, Barn.Costs[i]);
                if (coins < cheapest) return false;
                arrow.Point(w.barn.hirePos, 1.4f, Loc.T("tut_hint3"));
                return true;
            }
            case NewArea:
            {
                foreach (var p in w.pads) if (p.Affordable) { arrow.Say(Loc.T("tut_hint5")); return true; }
                return false;
            }
        }
        return false;
    }
}
