using UnityEngine;

/// <summary>
/// Lucky cards: the rules and the run in progress (kept in the save, so that a run survives closing the game).
/// Twenty stages of four cards, one a bomb. A safe card moves on and adds to the pot; after stages 5, 10 and 15 the
/// pot may be taken; stage 20 pays the pot and the big prize. A bomb ends the run and loses the pot, unless the
/// player goes on for emeralds (Balance.CardReviveGems, doubling each time in the same run). The numbers are in Balance.
/// </summary>
public static class Cards
{
    public enum Result { None, Safe, Checkpoint, Bomb, Grand }

    static SaveData D => Save.D;
    public static bool Active => D.cardStage > 0;
    /// <summary>The stage being played (1..20); 0 when no run is on.</summary>
    public static int Stage => D.cardStage;
    /// <summary>Stages cleared in this run.</summary>
    public static int Cleared => D.cardWait ? D.cardStage - 1 : Mathf.Max(0, D.cardStage - 1);
    /// <summary>Waiting for the choice after a checkpoint: take the pot, or go on.</summary>
    public static bool Waiting => Active && D.cardWait;
    /// <summary>A bomb came up: go on for emeralds, or give up.</summary>
    public static bool Lost => Active && D.cardLost;
    public static int ReviveCost => Balance.CardReviveGems * (1 << Mathf.Clamp(D.cardRevives, 0, 12));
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
    public static bool IsCheckpoint(int stage) { return stage % Balance.CardCheckEvery == 0; }
    /// <summary>Where the bomb lies in this stage (for the test bot).</summary>
    public static int BombAt => D.cardBomb;

    /// <summary>The pot after `cleared` stages of this run: coins and emeralds.</summary>
    public static int PotCoins(int cleared) { int u = 0; for (int i = 0; i < Mathf.Min(cleared, Balance.CardStages); i++) u += Balance.CardCoins[i]; return u * Unit; }
    public static int PotGems(int cleared) { int n = 0; for (int i = 0; i < Mathf.Min(cleared, Balance.CardStages); i++) n += Balance.CardGems[i]; return n; }
    static int Unit => D.cardUnit > 0 ? D.cardUnit : Daily.CoinUnit;
    public static int GrandCoins => Balance.CardGrandCoins * Unit;

    /// <summary>Starts a run for a ticket. False if there is none (or a run is on already).</summary>
    public static bool Start()
    {
        if (Active || D.cardTickets <= 0) return false;
        D.cardTickets--;
        D.cardStage = 1; D.cardRevives = 0; D.cardWait = false; D.cardLost = false; D.cardUnit = Daily.CoinUnit;
        Deal();
        return true;
    }

    static void Deal() { D.cardBomb = Random.Range(0, Balance.CardCount); Save.Dirty(); }

    /// <summary>Turns a card over.</summary>
    public static Result Pick(int card)
    {
        if (!Active || D.cardWait || D.cardLost) return Result.None;
        if (card == D.cardBomb) { D.cardLost = true; Save.Dirty(); return Result.Bomb; }
        int cleared = D.cardStage;
        if (cleared >= Balance.CardStages)
        {
            // all twenty: the pot and the big prize
            Pay(PotCoins(cleared) + GrandCoins, PotGems(cleared) + Balance.CardGrandGems);
            Chests.Give(ChestKind.Gold, Balance.CardGrandChests);
            End();
            return Result.Grand;
        }
        D.cardStage++;
        if (IsCheckpoint(cleared)) D.cardWait = true;
        Deal();
        return D.cardWait ? Result.Checkpoint : Result.Safe;
    }

    /// <summary>At a checkpoint: take the pot home and end the run.</summary>
    public static bool CashOut()
    {
        if (!Waiting) return false;
        int cleared = D.cardStage - 1;
        Pay(PotCoins(cleared), PotGems(cleared));
        End();
        return true;
    }

    /// <summary>At a checkpoint: risk the pot on the next stages.</summary>
    public static void GoOn() { if (Waiting) { D.cardWait = false; Save.Dirty(); } }

    /// <summary>After a bomb: pay emeralds and play the same stage again (with the pot kept). False if the emeralds are short.</summary>
    public static bool Revive()
    {
        if (!Lost) return false;
        if (!Game.I.SpendGems(ReviveCost)) return false;
        D.cardRevives++; D.cardLost = false;
        Deal();
        return true;
    }

    /// <summary>After a bomb: give up; the pot is lost.</summary>
    public static void GiveUp() { if (Lost) End(); }

    static void Pay(int coins, int gems)
    {
        var g = Game.I;
        if (coins > 0) g.AddCoins(coins);
        if (gems > 0) g.AddGems(gems);
    }

    static void End() { D.cardStage = 0; D.cardWait = false; D.cardLost = false; D.cardRevives = 0; Save.Dirty(); }
}
