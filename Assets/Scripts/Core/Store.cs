using System;
using UnityEngine;

public class Pack
{
    public string id, title, price, icon;
    public int gems, coins, costume = -1;
    public bool noAds, once;
}

/// <summary>
/// Real-money products and the piggy bank. No billing is connected yet: while Game.TestTools is on, "buying" simply
/// grants the pack so the flow can be tested; with TestTools off the buttons answer "store coming soon".
/// The packs, their placeholder prices and the piggy bank numbers are in Balance.
/// </summary>
public static class Store
{
    public static Pack[] Packs => Balance.Packs;
    public const int PiggyOpenGems = Balance.PiggyOpenGems, PiggyMin = Balance.PiggyMin, PiggyMax = Balance.PiggyMax;
    public const float PiggyShare = Balance.PiggyShare;

    static float piggyAcc;

    public static void Init()
    {
        piggyAcc = 0;
        // the piggy bank puts a share of every sale aside (a bonus: nothing is taken from the sale)
        GameEvents.ItemSold += (it, coins) =>
        {
            piggyAcc += coins * PiggyShare;
            if (piggyAcc < 1f || Save.D.piggy >= PiggyMax) return;
            int add = (int)piggyAcc; piggyAcc -= add;
            Save.D.piggy = Mathf.Min(PiggyMax, Save.D.piggy + add);
            Save.Dirty();
            GameEvents.Piggy();
        };
    }

    /// <summary>Opens the piggy bank: pays the emeralds and hands over the saved coins. Returns the coins, or 0 if it could not be opened.</summary>
    public static int OpenPiggy()
    {
        var g = Game.I;
        int amount = Save.D.piggy;
        if (amount < PiggyMin || !g.SpendGems(PiggyOpenGems)) return 0;
        Save.D.piggy = 0;
        g.AddCoins(amount);
        GameEvents.Piggy();
        Save.Dirty();
        return amount;
    }

    public static bool Connected => Game.TestTools;
    public static bool Owned(Pack p) { return p.once && Save.D.packs.Contains(p.id); }

    public static void Buy(Pack p, Action<bool> done)
    {
        // >>> REAL STORE HOOK: start the purchase of product `p.id` and call Grant + done(true) when the store confirms it.
        if (!Connected) { done(false); return; }
        Grant(p);
        done(true);
    }

    public static void Grant(Pack p)
    {
        var g = Game.I;
        if (p.gems > 0) g.AddGems(p.gems);
        if (p.coins > 0) g.AddCoins(p.coins);
        if (p.costume >= 0 && !Save.D.costumes.Contains(p.costume)) Save.D.costumes.Add(p.costume);
        if (p.noAds) Save.D.noAds = true;
        if (p.once && !Save.D.packs.Contains(p.id)) Save.D.packs.Add(p.id);
        Save.Dirty();
        GameEvents.Pack(p.id);
    }
}
