using UnityEngine;

/// <summary>
/// The first-session tutorial: six short lessons taught one at a time, in this order:
/// harvest, sell, open the barn and hire a worker, upgrade, open a factory, open a new area from the map.
/// Until the first worker is hired the game leads the player through it and allows nothing else (Guided): only the
/// purchases on the way (the market; then the land before the barn, and the barn) can be made, the side buttons are
/// hidden, and no window comes up by itself.
/// A lesson is finished by doing the thing; the HUD shows which lesson is on and how far it is.
/// Some lessons lead the player by the hand and allow nothing else meanwhile: in the upgrade lesson no area can be
/// bought; in the worker lesson only the barn (and what leads to it), then nothing until the worker is hired (the
/// game makes up the coins for that first worker if they are short). Where a button has to be pressed, the HUD
/// darkens everything else and points at it (Hud.Tutorial).
/// </summary>
public static class Tutorial
{
    public const int Steps = 6;
    public const int Harvest = 0, Sell = 1, Worker = 2, Upgrade = 3, Factory = 4, NewArea = 5;
    /// <summary>The lessons' texts keep their old numbers (the upgrade lesson used to come before the worker one).</summary>
    static int Key(int step) { return step == Worker ? 3 : step == Upgrade ? 2 : step; }
    /// <summary>The first part of the game, led by the hand: until the first worker is hired nothing else can be done.</summary>
    public static bool Guided => !Done && Save.D.tutStep <= Worker;

    public static int Step => Save.D.tutStep;
    public static bool Done => Save.D.tutStep >= Steps;

    public static void Init()
    {
        GameEvents.StatChanged += s => Check();
        GameEvents.UpgradeBought += (node, level) => Check();
        GameEvents.Purchased += (kind, what) => Check();
        GameEvents.Unlocked += (id, land) => { GiftForWorker(id); Check(); };
    }

    /// <summary>The first worker is hired right after the barn is bought: what the player lacks for it is given.</summary>
    static void GiftForWorker(string id)
    {
        if (Done || Save.D.tutStep != Worker || id != "bridge1") return;
        int need = FirstWorkerCost();
        if (need <= 0 || Save.D.coins >= need) return;
        int gift = need - Save.D.coins;
        Game.I.AddCoins(gift);
        Game.I.hud.Toast(string.Format(Loc.T("tut_gift"), Loc.Num(gift)));
    }

    /// <summary>What the cheapest worker the barn can hire now costs (0 if none can be hired).</summary>
    public static int FirstWorkerCost()
    {
        var w = Game.I.world; int best = 0;
        for (int i = 0; i < Barn.Crops.Length; i++)
            if (!Save.D.workers.Contains(i) && w.WorkerUnlocked(i) && global::Factory.IndexFor(Barn.Crops[i]) < 0 && (best == 0 || Barn.Costs[i] < best)) best = Barn.Costs[i];
        return best;
    }

    /// <summary>
    /// Whether an area may be bought now. Until the first worker is hired, only what is on the way: the market while
    /// the first crops are grown and sold; then the barn and whatever has to be bought before it; then nothing until
    /// the worker is hired.
    /// </summary>
    public static bool PadAllowed(string id)
    {
        if (Done) return true;
        switch (Save.D.tutStep)
        {
            case Harvest: case Sell: return id == "market";
            case Worker:
            {
                var w = Game.I.world;
                if (w == null || w.barn != null) return false;
                for (string at = "bridge1", guard = ""; at != null && guard.Length < 40; at = w.RequiresOf(at), guard += ".")
                    if (at == id) return true;
                return false;
            }
        }
        return true;
    }

    /// <summary>The cheapest upgrade that can be bought now (the one the upgrade lesson points at), or -1.</summary>
    public static int CheapestUpgrade()
    {
        int best = -1, cost = int.MaxValue;
        foreach (Up u in Balance.AllUps) if (!Upgrades.Maxed(u) && Upgrades.Locked(u) == null && Upgrades.Cost(u) < cost) { cost = Upgrades.Cost(u); best = (int)u; }
        return best;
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

    public static string Name(int step) { return Loc.T("tut_name" + Key(step)); }
    public static string Text(int step) { return string.Format(Loc.T("tut" + Key(step)), Target(step)); }

    /// <summary>In the worker lesson, before the barn is bought: what the barn and the land before it still cost.</summary>
    public static int BarnNeed()
    {
        var w = Game.I.world; int need = 0;
        for (string at = "bridge1"; at != null && !Save.D.unlocked.Contains(at); at = w.RequiresOf(at))
        { var pad = w.PadFor(at); need += pad != null ? pad.Remaining : w.CostOf(at); }
        return need;
    }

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
                    // the barn, or the area that has to be bought before it
                    string at = "bridge1"; Pad pad = null;
                    for (int guard = 0; at != null && guard < 20; at = w.RequiresOf(at), guard++) { pad = w.PadFor(at); if (pad != null) break; }
                    if (pad == null) return false;
                    if (!pad.Affordable) { arrow.Say(string.Format(Loc.T("tut_save"), Loc.Num(pad.Remaining), pad.title)); return false; }
                    arrow.Point(pad.Pos, 1.3f, Loc.T(pad.id == "bridge1" ? "tut_go_barn" : "tut_go_land"));
                    return true;
                }
                int cheapest = int.MaxValue;
                for (int i = 0; i < Barn.Crops.Length; i++)
                    if (!Save.D.workers.Contains(i) && w.WorkerUnlocked(i) && global::Factory.IndexFor(Barn.Crops[i]) < 0) cheapest = Mathf.Min(cheapest, Barn.Costs[i]);
                if (coins < cheapest) return false;
                arrow.Say(Loc.T("tut_hint3"));        // (workers are hired in the upgrades window since build 42; the HUD points at its button)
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
