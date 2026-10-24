using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The special offers, each in its own window (Hud.Deals), their numbers in Balance and the packs they sell there:
/// - the harvest offer: once a day, for a few hours from when it first comes up;
/// - the harvest ladder: six steps, each opening the next; the first and the fourth are free (with less in them), the
///   others paid, the last too; new every day (at midnight); the steps not yet taken can also be had all at once,
///   for much less, while no paid step is taken (the free first one may be);
/// - the farm king: a board of twelve prizes; each draw gives one of those not yet won (all equally likely), the first
///   draw of every board is free (and gives a quarter of the prize), and every fourth draw pays a bonus; a new board every day (at midnight);
/// - "no ads + offline" (while not owned) and the piggy bank (once it can be opened): each comes up once a day in the chain;
/// - the unicorn (while not owned);
/// - one plus six: one pack bought, six free rewards after it, taken one after the other;
/// - two chains of cards (one in a column, one in a grid): free cards and paid ones in a fixed pattern, each adding
///   points to a bar that pays a bonus when full; there is always a next card. In the endless harvest the first two
///   cards are free, then paid and free ones take turns. Free cards give a quarter of what they gave before build 42.
/// When the game opens the offers come up one after the other (the next one when the last is closed); after that one
/// picked at random every few minutes, and the piggy bank in a pop-up of its own, at a quiet moment, never while the
/// tutorial leads the player (Hud.Deals).
/// </summary>
public static class Deals
{
    static SaveData D => Save.D;
    static long Now => Offline.Now;
    /// <summary>Seconds until local midnight, when the daily offers start afresh.</summary>
    public static int DaySeconds => Mathf.Max(1, (int)(System.DateTime.Now.Date.AddDays(1) - System.DateTime.Now).TotalSeconds);

    // ---------------------------------------------------------------- the harvest offer
    public static bool HarvestOn => Now < D.dHarvestUntil;
    public static int HarvestSeconds => (int)Mathf.Max(0, D.dHarvestUntil - Now);
    /// <summary>Today's harvest offer starts the first time it is looked at today.</summary>
    public static void StartHarvest()
    {
        if (HarvestOn || D.dHarvestDay == Daily.Today) return;
        D.dHarvestDay = Daily.Today; D.dHarvestUntil = Now + (long)(Balance.DealHarvestHours * 3600f); Save.Dirty();
    }
    public static bool HarvestToday => HarvestOn || D.dHarvestDay != Daily.Today;

    // ---------------------------------------------------------------- the harvest ladder (daily; the save field keeps its old name)
    static int Week => Daily.Today;
    public static int LadderSeconds => DaySeconds;
    /// <summary>Steps taken this week (0..6; the sixth is the free one).</summary>
    public static int LadderStep => D.dLadderWeek == Week ? Mathf.Clamp(D.dLadderStep, 0, 6) : 0;
    public static Pack LadderPack(int step) { return Store.Find("ladder" + Mathf.Clamp(step, 1, 6)); }
    public static bool LadderDone => LadderStep >= 6;
    /// <summary>Whether a step of the ladder is a free one.</summary>
    public static bool LadderFree(int step) { return string.IsNullOrEmpty(LadderPack(step).price); }
    /// <summary>Whether the next step is a free one, waiting to be taken.</summary>
    public static bool LadderFreeNow => !LadderDone && LadderFree(LadderStep + 1);
    static void LadderTo(int step) { D.dLadderWeek = Week; D.dLadderStep = step; Save.Dirty(); }
    /// <summary>"All at once" is on while no paid step is taken (taking the free first one does not end it).</summary>
    public static bool LadderAllOn { get { if (LadderDone) return false; for (int s = 1; s <= LadderStep; s++) if (!LadderFree(s)) return false; return true; } }
    /// <summary>How much more "all at once" gives than the plain packs, in percent (the emeralds and coins of the steps not yet taken).</summary>
    public static int LadderAllPercent()
    {
        var all = Store.Find("ladder_all");
        var sum = new Pack { price = all.price };
        for (int s = LadderStep + 1; s <= 6; s++) { var lp = LadderPack(s); sum.gems += lp.gems; sum.coins += lp.coins; }
        return BonusPercent(sum);
    }
    /// <summary>Takes the next step when it is a free one.</summary>
    public static bool ClaimLadderFree()
    {
        if (!LadderFreeNow) return false;
        int step = LadderStep + 1;
        Store.Grant(LadderPack(step)); LadderTo(step);
        return true;
    }

    // ---------------------------------------------------------------- the farm king's board
    public const int KingTiles = 12;
    static int KingRound => Daily.Today;
    public static int KingSeconds => DaySeconds;
    static void KingFresh() { if (D.dKingRound != KingRound) { D.dKingRound = KingRound; D.dKingTaken = 0; D.dKingPicks = 0; D.dKingFreeUsed = false; Save.Dirty(); } }
    /// <summary>Every board starts with one free draw.</summary>
    public static bool KingFree { get { KingFresh(); return !D.dKingFreeUsed && KingLeft > 0; } }
    public static void UseKingFree() { KingFresh(); D.dKingFreeUsed = true; Save.Dirty(); }
    public static bool KingTaken(int i) { KingFresh(); return (D.dKingTaken & (1 << i)) != 0; }
    public static int KingPicks { get { KingFresh(); return D.dKingPicks; } }
    public static int KingLeft { get { int n = 0; for (int i = 0; i < KingTiles; i++) if (!KingTaken(i)) n++; return n; } }
    /// <summary>What each tile of the board holds (the ninth is a costume the player does not have yet).</summary>
    public static Pack KingTile(int i)
    {
        switch (i)
        {
            case 0: return new Pack { id = "k0", coins = 40000 };
            case 1: return new Pack { id = "k1", costume = KingCostume() };
            case 2: return new Pack { id = "k2", coins = 120000 };
            case 3: return new Pack { id = "k3", goldChests = 1 };
            case 4: return new Pack { id = "k4", gems = 80 };
            case 5: return new Pack { id = "k5", tickets = 2 };
            case 6: return new Pack { id = "k6", silverChests = 1 };
            case 7: return new Pack { id = "k7", boosts = 1 };
            case 8: return new Pack { id = "k8", tickets = 4 };
            case 9: return new Pack { id = "k9", gems = 40 };
            case 10: return new Pack { id = "k10", gems = 250 };
            default: return new Pack { id = "k11", coins = 300000 };
        }
    }
    /// <summary>The bonus for every fourth draw.</summary>
    public static Pack KingBonus => new Pack { id = "kb", gems = 120, tickets = 3, goldChests = 1 };
    /// <summary>A rare or epic costume the player does not have (a legendary one if all those are owned; emeralds if every costume is).</summary>
    static int KingCostume()
    {
        for (int r = 1; r <= 3; r++) for (int i = 0; i < Character.Costumes.Length; i++) if (Character.Costumes[i].rarity == r && !Save.D.costumes.Contains(i)) return i;
        return -1;
    }
    /// <summary>A paid draw: one of the prizes not yet won, each as likely as the others; handed over at once. -1 if the board is empty.</summary>
    public static int KingDraw(out bool bonus, bool free = false)
    {
        bonus = false; KingFresh();
        var left = new List<int>(); for (int i = 0; i < KingTiles; i++) if (!KingTaken(i)) left.Add(i);
        if (left.Count == 0) return -1;
        int pick = left[Random.Range(0, left.Count)];
        var tile = KingTile(pick);
        if (tile.costume < 0 && pick == 1) tile.gems = 300;      // (every costume owned: emeralds instead)
        if (free) tile = Quarter(tile);
        Store.Grant(tile);
        D.dKingTaken |= 1 << pick; D.dKingPicks++;
        if (D.dKingPicks % Balance.DealKingBonusEvery == 0) { Store.Grant(KingBonus); bonus = true; }
        Save.Dirty();
        return pick;
    }

    // ---------------------------------------------------------------- one plus six
    public static bool One6Bought => D.dOne6Bought;
    public static int One6Claimed => D.dOne6Claimed;
    /// <summary>The offer is there until its six free rewards are all taken; a week after it was bought it comes back.</summary>
    public static bool One6On
    {
        get
        {
            if (D.dOne6Bought && D.dOne6Claimed >= 6 && Now > D.dOne6At + 604800L) { D.dOne6Bought = false; D.dOne6Claimed = 0; Save.Dirty(); }
            return !D.dOne6Bought || D.dOne6Claimed < 6;
        }
    }
    public static Pack One6Free(int i)
    {
        switch (i)
        {
            case 0: return new Pack { id = "o0", silverChests = 1 };
            case 1: return new Pack { id = "o1", tickets = 2 };
            case 2: return new Pack { id = "o2", coins = 100000 };
            case 3: return new Pack { id = "o3", boosts = 1 };
            case 4: return new Pack { id = "o4", gems = 150 };
            default: return new Pack { id = "o5", goldChests = 1 };
        }
    }
    /// <summary>Takes the next free reward (they come in order, after the pack is bought).</summary>
    public static bool ClaimOne6()
    {
        if (!D.dOne6Bought || D.dOne6Claimed >= 6) return false;
        Store.Grant(One6Free(D.dOne6Claimed)); D.dOne6Claimed++; Save.Dirty();
        return true;
    }

    // ---------------------------------------------------------------- the endless chains
    // chain 0, the endless harvest: free, free, then paid and free by turns.   chain 1, the endless offer: free, free, free, paid, free, free, ...
    public static int EndStep(int chain) { return chain == 0 ? D.dEnd0Step : D.dEnd1Step; }
    public static int EndPoints(int chain) { return chain == 0 ? D.dEnd0Pts : D.dEnd1Pts; }
    public static bool EndPaid(int chain, int k) { return chain == 0 ? k >= Balance.DealEndless0Free && (k - Balance.DealEndless0Free) % 2 == 0 : k % 6 == 3; }
    public static int EndPointsOf(int chain, int k) { return EndPaid(chain, k) ? Balance.DealEndlessPaidPts[chain] : Balance.DealEndlessFreePts[chain]; }
    public static Pack EndCard(int chain, int k)
    {
        var p = EndCardFull(chain, k);
        return EndPaid(chain, k) ? p : Quarter(p);
    }
    static Pack EndCardFull(int chain, int k)
    {
        bool paid = EndPaid(chain, k);
        if (k == 0) return chain == 0 ? new Pack { id = "e0", coins = 20000, gems = 10 } : new Pack { id = "e1", coins = 20000 };       // the first one is free, and small
        if (chain == 0)
        {
            if (paid) { switch ((k / 3) % 3) { case 0: return new Pack { id = "e0", gems = 500, coins = 300000, tickets = 3 }; case 1: return new Pack { id = "e0", gems = 600, coins = 400000, goldChests = 1 }; default: return new Pack { id = "e0", gems = 800, tickets = 5, boosts = 2 }; } }
            switch (k % 4) { case 0: return new Pack { id = "e0", coins = 150000, tickets = 1 }; case 1: return new Pack { id = "e0", tickets = 2, silverChests = 1 }; case 2: return new Pack { id = "e0", coins = 100000, gems = 30 }; default: return new Pack { id = "e0", gems = 50, boosts = 1 }; }
        }
        if (paid) { switch ((k / 6) % 2) { case 0: return new Pack { id = "e1", gems = 450, coins = 300000 }; default: return new Pack { id = "e1", gems = 500, tickets = 4, goldChests = 1 }; } }
        switch (k % 5) { case 0: return new Pack { id = "e1", coins = 80000 }; case 1: return new Pack { id = "e1", tickets = 1 }; case 2: return new Pack { id = "e1", gems = 20, boosts = 1 }; case 3: return new Pack { id = "e1", coins = 60000, tickets = 1 }; default: return new Pack { id = "e1", silverChests = 1 }; }
    }
    public static Pack EndBonus(int chain) { return chain == 0 ? new Pack { id = "eb0", goldChests = 1, tickets = 3 } : new Pack { id = "eb1", silverChests = 1, tickets = 2 }; }
    /// <summary>Takes the current card of a chain (a paid one only after its purchase). True if the bar filled and paid its bonus.</summary>
    public static bool EndTake(int chain)
    {
        int k = EndStep(chain);
        Store.Grant(EndCard(chain, k));
        int pts = EndPoints(chain) + EndPointsOf(chain, k), goal = Balance.DealEndlessGoal[chain];
        bool full = false;
        if (pts >= goal) { pts -= goal; Store.Grant(EndBonus(chain)); full = true; }
        if (chain == 0) { D.dEnd0Step = k + 1; D.dEnd0Pts = pts; } else { D.dEnd1Step = k + 1; D.dEnd1Pts = pts; }
        Save.Dirty();
        return full;
    }

    // ---------------------------------------------------------------- purchases
    /// <summary>Whether a deal pack may be bought now (the ladder only step by step, the king's board while prizes are left, ...).</summary>
    public static bool CanBuy(Pack p)
    {
        if (p.step > 0) return !LadderFree(p.step) && p.step == LadderStep + 1;
        if (p.id == "ladder_all") return LadderAllOn;
        if (p.id == "king") return KingLeft > 0;
        if (p.id == "one6") return One6On && !D.dOne6Bought;
        if (p.id == "endless0" || p.id == "endless1") return EndPaid(p.id == "endless0" ? 0 : 1, EndStep(p.id == "endless0" ? 0 : 1));
        return true;
    }

    /// <summary>A deal pack was bought (called by the store): what it changes here.</summary>
    public static void Bought(Pack p)
    {
        if (p.id == "deal_harvest") D.dHarvestUntil = 0;
        if (p.step > 0) LadderTo(Mathf.Max(LadderStep, p.step));
        if (p.id == "ladder_all") { for (int s = LadderStep + 1; s <= 6; s++) { var lp = LadderPack(s); var copy = new Pack { gems = lp.gems, coins = lp.coins, tickets = lp.tickets, boosts = lp.boosts, goldChests = lp.goldChests }; Store.Grant(copy); } LadderTo(6); }
        if (p.id == "one6") { D.dOne6Bought = true; D.dOne6Claimed = 0; D.dOne6At = Now; }
        quiet = 5f;
        Save.Dirty();
    }

    /// <summary>
    /// How much more an offer gives for its price than the plain packs, in percent (rounded down to a five): its emeralds
    /// and coins priced as the best-value emerald and coin packs price them, against what it costs. Tickets, boosts and
    /// chests are left out, so the true figure is higher.
    /// </summary>
    public static int BonusPercent(Pack p)
    {
        if (p == null) return 0;
        float gemUnit = float.MaxValue, coinUnit = float.MaxValue;
        foreach (var q in Store.Packs)
        {
            if (q.deal || q.boosts > 0 || q.tickets > 0 || q.id.StartsWith("starter")) continue;
            float price = Lira(q.price); if (price <= 0f) continue;
            if (q.gems > 0 && q.coins == 0) gemUnit = Mathf.Min(gemUnit, price / q.gems);
            if (q.coins > 0 && q.gems == 0) coinUnit = Mathf.Min(coinUnit, price / q.coins);
        }
        float cost = Lira(p.price);
        if (cost <= 0f || gemUnit == float.MaxValue) return 0;
        float worth = p.gems * gemUnit + (coinUnit < float.MaxValue ? p.coins * coinUnit : 0f);
        return Mathf.Max(0, Mathf.FloorToInt((worth / cost - 1f) * 20f) * 5);
    }
    static float Lira(string price)
    {
        string digits = "";
        foreach (char c in price ?? "") if (char.IsDigit(c)) digits += c; else if (c == ',' || c == '.') digits += '.';
        float v; return float.TryParse(digits, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0f;
    }

    // ---------------------------------------------------------------- the chain of pop-ups
    static float quiet;
    public static void Init()
    {
        quiet = 0f;
        GameEvents.AdRewarded += p => quiet = 5f;
        GameEvents.AdShown += p => quiet = 5f;
    }
    /// <summary>A moment ago an ad was on: the chain waits a little.</summary>
    public static bool Quiet(float dt) { quiet -= dt; return quiet > 0f; }

    // ---------------------------------------------------------------- no ads, and the piggy bank, as offers
    /// <summary>"No ads + offline" while it is not owned, from level 3 on.</summary>
    public static bool NoAdsOn => !D.noAds && D.level >= 3 && Store.Find("noads") != null && !Store.Owned(Store.Find("noads"));
    /// <summary>The piggy bank, once it holds enough to be opened.</summary>
    public static bool PiggyOn => Store.PiggyReady;
    /// <summary>Whether it still comes up by itself today (once a day each).</summary>
    public static bool NoAdsDue => NoAdsOn && D.dNoAdsDay != Daily.Today;
    public static bool PiggyDue => PiggyOn && D.dPiggyDay != Daily.Today;
    public static void ShownNoAds() { D.dNoAdsDay = Daily.Today; Save.Dirty(); }
    public static void ShownPiggy() { D.dPiggyDay = Daily.Today; Save.Dirty(); }

    // ---------------------------------------------------------------- the unicorn, as an offer
    /// <summary>The unicorn while it is not owned, from level 3 on.</summary>
    public static bool UnicornOn { get { var p = Store.Find("unicorn"); return p != null && D.level >= 3 && !Store.Owned(p) && !D.pets.Contains(p.pet); } }

    /// <summary>
    /// How much more the piggy bank gives for its price than the emerald packs, in percent (rounded down to a five): the
    /// emeralds in it priced as the best-value emerald pack prices them, against what opening it costs. 0 while it is
    /// not worth more than a pack.
    /// </summary>
    public static int PiggyProfitPercent()
    {
        var p = Store.Find("piggy");
        return p == null ? 0 : BonusPercent(new Pack { gems = D.piggy, price = p.price });
    }

    /// <summary>A free reward cut to a quarter: emeralds, coins and tickets (at least one of what there was);
    /// a single chest, boost or costume stays as it is.</summary>
    public static Pack Quarter(Pack p)
    {
        p.gems = p.gems > 0 ? Mathf.Max(1, p.gems / 4) : 0;
        p.coins = p.coins / 4;
        p.tickets = p.tickets > 0 ? Mathf.Max(1, p.tickets / 4) : 0;
        return p;
    }

    /// <summary>The offers that are on right now, in the order they come up one after the other when the game opens.</summary>
    public static List<string> Active()
    {
        var l = new List<string>();
        if (PiggyDue) l.Add("piggy");
        if (NoAdsDue) l.Add("noads");
        if (HarvestToday) l.Add("harvest");
        if (KingLeft > 0) l.Add("king");
        if (!LadderDone) l.Add("ladder");
        if (One6On) l.Add("one6");
        if (UnicornOn) l.Add("unicorn");
        l.Add("endless0"); l.Add("endless1");
        return l;
    }

    /// <summary>The offers one may come up from at random during play (the piggy bank has a pop-up of its own).</summary>
    public static List<string> RandomPool()
    {
        var l = new List<string>();
        if (NoAdsOn) l.Add("noads");
        if (HarvestToday) l.Add("harvest");
        if (KingLeft > 0) l.Add("king");
        if (!LadderDone) l.Add("ladder");
        if (One6On) l.Add("one6");
        if (UnicornOn) l.Add("unicorn");
        l.Add("endless0"); l.Add("endless1");
        return l;
    }
}
