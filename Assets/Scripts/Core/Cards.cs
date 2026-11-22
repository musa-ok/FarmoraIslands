using UnityEngine;

/// <summary>
/// Lucky cards: the rules and the run in progress (kept in the save, so that a run survives closing the game).
/// Twenty stages of four cards. In most stages three cards hide 1 emerald and one a bomb (Balance.CardPrizes, shuffled);
/// in stages 5, 10 and 15 there is no bomb and every card holds 5 (Balance.CardTopPrize), in stage 20 every card 25 (CardFinalPrize). A card's emeralds go into the
/// pot. A bomb ends the run and the pot is paid out: nothing gathered is ever lost, so there is no betting (the App Store
/// does not allow simulated gambling from an individual developer's account). Clearing stage 20 adds the big prize.
/// </summary>
public static class Cards
{
    public enum Result { None, Safe, Checkpoint, Bomb, Grand }

    static SaveData D => Save.D;
    public static bool Active => D.cardStage > 0;
    /// <summary>The stage being played (1..20); 0 when no run is on.</summary>
    public static int Stage => D.cardStage;
    /// <summary>Stages cleared in this run.</summary>
    public static int Cleared => Mathf.Max(0, D.cardStage - 1);
    /// <summary>Emeralds gathered in this run.</summary>
    public static int Pot => D.cardPot;
    /// <summary>What the last run paid out when it ended (by a bomb, or after stage 20 with the big prize).</summary>
    public static int LastPot { get; private set; }
    /// <summary>Tickets in hand: a run takes one.</summary>
    public static int Tickets => D.cardTickets;
    public static void GiveTickets(int n) { if (n <= 0) return; D.cardTickets += n; Save.Dirty(); }
    /// <summary>Videos watched today towards the day's ticket (0..CardAdsPerTicket); the ticket comes with the last one.</summary>
    public static int AdsToday => D.cardAdDay == Daily.Today ? D.cardAds : 0;
    public static bool AdTicketTaken => AdsToday >= Balance.CardAdsPerTicket;
    /// <summary>One video watched for the day's ticket. True when it was the last one and the ticket was given.</summary>
    public static bool WatchedAd()
    {
        if (AdTicketTaken) return false;
        if (D.cardAdDay != Daily.Today) { D.cardAdDay = Daily.Today; D.cardAds = 0; }
        D.cardAds++;
        Save.Dirty();
        if (D.cardAds < Balance.CardAdsPerTicket) return false;
        GiveTickets(1);
        return true;
    }
    /// <summary>The stages with no bomb, where every card holds the top prize (5, 10, 15, 20).</summary>
    public static bool IsCheckpoint(int stage) { return stage % Balance.CardCheckEvery == 0; }
    /// <summary>The emeralds under a card of the stage being played; 0 is the bomb.</summary>
    public static int PrizeAt(int card)
    {
        if (D.cardStage >= Balance.CardStages) return Balance.CardFinalPrize;
        if (IsCheckpoint(D.cardStage)) return Balance.CardTopPrize;
        return Balance.CardPrizes[(D.cardDeal >> (card * 2)) & 3];
    }
    /// <summary>Where the bomb lies in this stage, -1 if it has none (for the test bot).</summary>
    public static int BombAt { get { for (int c = 0; c < Balance.CardCount; c++) if (PrizeAt(c) == 0) return c; return -1; } }
    static int Unit => D.cardUnit > 0 ? D.cardUnit : Daily.CoinUnit;
    public static int GrandCoins => Balance.CardGrandCoins * Unit;

    /// <summary>Starts a run for a ticket. False if there is none (or a run is on already).</summary>
    public static bool Start()
    {
        if (Active || D.cardTickets <= 0) return false;
        if (!Paradise.On) D.cardTickets--;
        D.cardStage = 1; D.cardPot = 0; D.cardWait = false; D.cardLost = false; D.cardUnit = Daily.CoinUnit;
        Deal();
        return true;
    }

    /// <summary>Shuffles the four prizes (CardPrizes) over the four cards: two bits per card, the index of its prize.</summary>
    static void Deal()
    {
        int[] order = { 0, 1, 2, 3 };
        for (int i = order.Length - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = order[i]; order[i] = order[j]; order[j] = t; }
        D.cardDeal = 0;
        for (int c = 0; c < order.Length; c++) D.cardDeal |= order[c] << (c * 2);
        Save.Dirty();
    }

    /// <summary>A run saved by an older version (other rules, no cards dealt the new way) starts its stage afresh.</summary>
    public static void Settle()
    {
        if (!Active) return;
        if (D.cardWait || D.cardLost || D.cardDeal == 0) { D.cardWait = false; D.cardLost = false; Deal(); }
    }

    /// <summary>Turns a card over.</summary>
    public static Result Pick(int card)
    {
        Settle();
        if (!Active) return Result.None;
        int prize = PrizeAt(card);
        if (prize == 0)
        {
            // the run ends, and the pot gathered so far is the player's
            LastPot = D.cardPot;
            Pay(0, LastPot);
            End();
            return Result.Bomb;
        }
        D.cardPot += prize;
        int cleared = D.cardStage;
        if (cleared >= Balance.CardStages)
        {
            // all twenty: the pot and the big prize
            LastPot = D.cardPot;
            Pay(GrandCoins, LastPot + Balance.CardGrandGems);
            Chests.Give(ChestKind.Gold, Balance.CardGrandChests);
            End();
            return Result.Grand;
        }
        D.cardStage++;
        Deal();
        return IsCheckpoint(cleared) ? Result.Checkpoint : Result.Safe;
    }

    static void Pay(int coins, int gems)
    {
        var g = Game.I;
        if (coins > 0) g.AddCoins(coins);
        if (gems > 0) g.AddGems(gems);
    }

    static void End() { D.cardStage = 0; D.cardPot = 0; D.cardWait = false; D.cardLost = false; Save.Dirty(); }
}
