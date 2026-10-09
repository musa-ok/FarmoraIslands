using UnityEngine;

/// <summary>
/// Player level and XP. It only listens: whatever happens in the game is announced on GameEvents, and the
/// amounts each thing is worth are in Balance. A new level pays emeralds and coins and opens nodes of the upgrade tree.
/// </summary>
public static class Progress
{
    public static int Level => Save.D.level;
    public static int Xp => Save.D.xp;
    public static bool Maxed => Save.D.level >= Balance.MaxPlayerLevel;
    public static int Need => Balance.XpForLevel(Save.D.level);
    /// <summary>How far through the current level, 0..1.</summary>
    public static float Fraction => Maxed ? 1f : Mathf.Clamp01(Save.D.xp / (float)Need);

    /// <summary>What the last level-up paid (for the banner).</summary>
    public static int LastGems, LastCoins;

    public static void Init()
    {
        GameEvents.CropHarvested += (crop, n, byPlayer) => { if (byPlayer) Add(n * Balance.XpHarvest); };
        GameEvents.ItemSold += (it, coins) => Add(Balance.XpSell);
        GameEvents.ItemProduced += it => Add(Balance.XpProduce);
        GameEvents.FishCaught += it => Add(it == Item.GoldFish ? Balance.XpGoldFish : Balance.XpFish);
        GameEvents.TreeHarvested += (it, n) => Add(n * Balance.XpTreeFruit);
        GameEvents.Unlocked += (id, newLand) => Add(newLand ? Balance.XpNewLand : Balance.XpNewField);
        GameEvents.UpgradeBought += (node, level) => Add(Balance.XpPurchase);
        GameEvents.Purchased += (kind, what) => Add(Balance.XpPurchase);
        GameEvents.OrderDone += (it, n, coins) => Add(Balance.OrderXp(n));
    }

    public static void Add(int amount)
    {
        if (amount <= 0 || Maxed) return;
        var d = Save.D;
        d.xp += amount;
        Save.Dirty();
        GameEvents.Xp(amount);
        while (!Maxed && d.xp >= Need)
        {
            d.xp -= Need;
            d.level++;
            LastGems = Balance.LevelGems(d.level);
            LastCoins = Balance.LevelCoins(d.level);
            Game.I.AddGems(LastGems);
            Game.I.AddCoins(LastCoins);
            if (d.level % Balance.LevelChestEvery == 0) Chests.Give(ChestKind.Silver, 1);
            GameEvents.Level(d.level);
        }
        if (Maxed) d.xp = 0;
    }
}
