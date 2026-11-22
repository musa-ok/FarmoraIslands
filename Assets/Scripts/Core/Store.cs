using System;
using UnityEngine;

public class Pack
{
    public string id, title, price, icon;
    public int gems, coins, costume = -1;
    public bool noAds, once;
    public int tickets;         // lucky-card tickets
    public int goldChests, silverChests;
    public bool deal;           // a special offer: sold in its own window (Deals), not in the store's list
    public int step;            // a step of the harvest ladder
    public bool hidden;         // not in the store's list: sold in a window of its own
    public bool season;         // the season pass
    public bool piggy;          // opens the piggy bank: pays out the emeralds saved in it
    public int pet = -1;        // a pet that comes with it
    public int boosts;          // this many of each kind of boost
    public int vehicle = -1;    // a vehicle that comes with it
    public string badge;        // a ribbon over its card in the store ("most popular", ...), or null
    public bool paradise;       // "Unlimited Resource Paradise": everything, and purses that never run out (Paradise)
    public bool sub;            // a subscription the store renews every month until it is cancelled (the FarmPass)
}

/// <summary>
/// Real-money products and the piggy bank. Purchases go through Services.Store: on phones the real store (IapStore),
/// elsewhere the stand-in, which grants every pack for free in test mode and otherwise answers "couldn't reach the store".
/// The packs and their placeholder prices are in Balance; once the store is connected the price shown is the one the
/// store reports for this player.
/// </summary>
public static class Store
{
    public static Pack[] Packs => Balance.Packs;
    public const int PiggyMin = Balance.PiggyMin, PiggyMax = Balance.PiggyMax, PiggyPerGem = Balance.PiggyPerGem;

    public static void Init() { busy = false; LastPiggy = 0; }

    /// <summary>The piggy bank puts emeralds aside for every emerald earned by playing (a bonus: nothing is taken from the player).</summary>
    public static void FeedPiggy(int earned)
    {
        if (earned <= 0 || Save.D.piggy >= PiggyMax) return;
        Save.D.piggy = Mathf.Min(PiggyMax, Save.D.piggy + earned * PiggyPerGem);
        Save.Dirty();
        GameEvents.Piggy();
    }

    public static bool PiggyReady => Save.D.piggy >= PiggyMin;
    /// <summary>How many emeralds the piggy bank paid out the last time it was opened.</summary>
    public static int LastPiggy { get; private set; }

    /// <summary>How many coins a pack gives this player right now: its base amount grown with the farm (Balance.CoinScale),
    /// rounded to two leading figures.</summary>
    public static int CoinsOf(Pack p)
    {
        if (p.coins <= 0) return 0;
        float v = p.coins * Balance.CoinScale(Save.D.unlocked.Count);
        float step = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(v)) - 1f);
        return Mathf.RoundToInt(Mathf.Round(v / step) * step);
    }

    public static bool Connected => Services.Store != null && Services.Store.Ready;
    public enum Fail { NotReady, Cancelled, Deferred, Failed }
    /// <summary>Why the last purchase did not go through (the store backend tells it; the HUD words its message after it).</summary>
    public static Fail LastFail;
    public static bool Owned(Pack p) { return p.season ? Season.HasPass : p.once && (Paradise.On || Save.D.packs.Contains(p.id) || (p.vehicle >= 0 && Save.D.vehicles.Contains(p.vehicle))); }      // (a car bought with emeralds before it was sold for money stays owned)
    public static Pack Find(string id) { foreach (var p in Packs) if (p.id == id) return p; return null; }
    static bool busy;

    /// <summary>The price to show: the store's own (localised) one when it is known, the placeholder otherwise.</summary>
    public static string PriceText(Pack p)
    {
        string s = Services.Store != null ? Services.Store.PriceOf(p.id) : null;
        return (string.IsNullOrEmpty(s) ? p.price : s) + (p.sub ? Loc.T("per_month") : "");
    }

    /// <summary>Starts a purchase. The pack is granted only when the store confirms it; done(false) otherwise.</summary>
    public static void Buy(Pack p, Action<bool> done)
    {
        LastFail = Fail.NotReady;
        if (busy || !Connected || Owned(p) || (p.piggy && !PiggyReady) || (p.deal && !Deals.CanBuy(p))) { done(false); return; }
        busy = true;
        Services.Store.Purchase(p.id, ok =>
        {
            busy = false;
            if (ok) Grant(p);
            done(ok);
        });
    }

    /// <summary>
    /// "Restore purchases": one-time packs the store says this account owns are given back (their lasting parts:
    /// no ads, the costume). Emerald and coin packs are used up when bought, so there is nothing to restore for them.
    /// done gets how many came back, or -1 if the store cannot be reached.
    /// </summary>
    public static void Restore(Action<int> done)
    {
        if (!Connected) { done(-1); return; }
        Services.Store.Restore(ids =>
        {
            int n = 0;
            if (ids != null)
                foreach (var p in Packs)
                {
                    if (p.sub && Array.IndexOf(ids, p.id) >= 0) { if (!Season.Subscribed) n++; Season.GivePass(); continue; }
                    if (!p.once || Owned(p) || Array.IndexOf(ids, p.id) < 0) continue;
                    if (p.costume >= 0 && !Save.D.costumes.Contains(p.costume)) Save.D.costumes.Add(p.costume);
                    if (p.noAds) Save.D.noAds = true;
                    if (p.pet >= 0 && !Save.D.pets.Contains(p.pet)) Save.D.pets.Add(p.pet);
                    if (p.vehicle >= 0 && !Save.D.vehicles.Contains(p.vehicle)) Save.D.vehicles.Add(p.vehicle);
                    Save.D.packs.Add(p.id);
                    n++;
                }
            if (n > 0) Save.Dirty();
            Paradise.Apply();
            done(n);
        });
    }

    public static void Grant(Pack p)
    {
        var g = Game.I;
        if (p.gems > 0) g.AddGems(p.gems, false);
        if (p.piggy)
        {
            LastPiggy = Save.D.piggy; Save.D.piggy = 0;
            if (LastPiggy > 0) g.AddGems(LastPiggy, false);
            GameEvents.Piggy();
        }
        if (p.coins > 0) g.AddCoins(CoinsOf(p));
        if (p.boosts > 0) for (int b = 0; b < Balance.BoostSeconds.Length; b++) Boosts.Give((Boost)b, p.boosts);
        if (p.costume >= 0 && !Save.D.costumes.Contains(p.costume)) Save.D.costumes.Add(p.costume);
        if (p.noAds) Save.D.noAds = true;
        if (p.season) Season.GivePass();
        if (p.pet >= 0) { if (!Save.D.pets.Contains(p.pet)) Save.D.pets.Add(p.pet); Save.D.pet = p.pet; if (g.world != null) g.world.SyncPet(true); }
        if (p.tickets > 0) Cards.GiveTickets(p.tickets);
        if (p.goldChests > 0) Chests.Give(ChestKind.Gold, p.goldChests);
        if (p.silverChests > 0) Chests.Give(ChestKind.Silver, p.silverChests);
        if (p.deal) Deals.Bought(p);
        if (p.vehicle >= 0) { if (!Save.D.vehicles.Contains(p.vehicle)) Save.D.vehicles.Add(p.vehicle); if (g.player != null) g.player.SetVehicle(p.vehicle); }
        if (p.once && !Save.D.packs.Contains(p.id)) Save.D.packs.Add(p.id);
        if (p.paradise) { Paradise.Apply(); if (g.player != null) g.player.SetVehicle(Balance.VehicleCost.Length - 1); }
        if (p.id == "starter_offer" && !Save.D.packs.Contains("starter")) Save.D.packs.Add("starter");       // the offer IS the starter pack
        Save.Dirty();
        GameEvents.Pack(p.id);
    }
}
