using UnityEngine;

/// <summary>
/// Every number that shapes the economy and the pacing, in one place: prices, costs, speeds, capacities and levels.
/// The game classes read these and only add the player's current level from the save
/// (for example Barn.StoreUpgradeCost is Balance.StorageUpgradeCost at the saved storage level).
///
/// To rebalance the game, or to add a crop, an item or a level, this is the file to change.
/// The map itself (which land costs what, and where it lies) is in World.Map.cs.
/// </summary>
public static class Balance
{
    static int Round10(float v) { return Mathf.RoundToInt(v / 10f) * 10; }
    /// <summary>The usual upgrade curve: cost = base x growth^level, rounded to tens.</summary>
    static int Curve(float baseCost, float growth, int level) { return Round10(baseCost * Mathf.Pow(growth, level)); }

    /// <summary>Catches a table that was not extended when something was added (reported once at start-up).</summary>
    public static void Check()
    {
        if (Price.Length != ItemCount) Debug.LogError("Balance.Price has " + Price.Length + " entries for " + ItemCount + " items");
        if (GrowTime.Length != Crops.Length) Debug.LogError("Balance.GrowTime does not match Balance.Crops");
        if (WorkerHireCost.Length != Crops.Length) Debug.LogError("Balance.WorkerHireCost does not match Balance.Crops");
        if (StorageCap.Length != StorageMaxLevel + 1) Debug.LogError("Balance.StorageCap does not match StorageMaxLevel");
        if (FactoryInput.Length != FactoryOutput.Length) Debug.LogError("Balance.FactoryInput and FactoryOutput differ in length");
        if (VehicleCost.Length != VehicleSpeed.Length) Debug.LogError("Balance.VehicleCost and VehicleSpeed differ in length");
    }

    // ================================================================== a new game starts with
    public const int StartCoins = 10, StartGems = 30;

    // ================================================================== items
    public static readonly int ItemCount = System.Enum.GetValues(typeof(Item)).Length;

    /// <summary>What can be grown on a field, in the order used for workers, crop levels and the save.</summary>
    public static readonly Item[] Crops = { Item.Carrot, Item.Strawberry, Item.Cotton, Item.Lavender, Item.Pineapple, Item.Watermelon, Item.Grape, Item.Chili, Item.Potato };
    public static int CropIndex(Item it) { return System.Array.IndexOf(Crops, it); }

    /// <summary>Seconds from watered to ripe, by crop index.</summary>
    public static readonly float[] GrowTime = { 2f, 2f, 2f, 2f, 2f, 2f, 2f, 2f, 2f };

    /// <summary>Coins at the market, by Item (same order as the enum). 0 = cannot be sold (wheat is only for baking).</summary>
    public static readonly int[] Price =
    {
        2, 5, 20, 16, 30,           // Carrot, Strawberry, Cotton, Lavender, Pineapple
        30, 70,                     // Orange, Coconut
        9, 16, 36,                  // Egg, DuckEgg, Milk
        16, 90,                     // Fish, GoldFish
        0, 40,                      // Wheat, Bread
        45, 70, 150, 22,            // Peach, Cookie, Cake, Cocoa
        34, 40, 46, 8,              // Watermelon, Grape, Chili, Potato
        30, 36, 40, 50, 46, 54, 62, 42, 66, 80,     // Apple, Plum, Pear, Blueberry, Fig, Cherry, Banana, Lemon, Pomegranate, DragonFruit
        24, 28, 22,                 // GooseEgg, Salmon, Honey
        110, 95, 125,               // GrapeJuice, MelonJuice, HotSauce
    };

    public const float PricePerIncomeLevel = 0.15f;     // the "income" upgrade
    public const float PricePerCropLevel = 0.15f;       // a crop that has levelled up through harvesting
    public const float IncomeBoostMul = 2f;             // while the 2x income boost runs
    public const float IncomeBoostSeconds = 180f;
    /// <summary>Harvests needed for each crop level.</summary>
    public static readonly int[] CropXpSteps = { 40, 120, 280, 600, 1200 };

    // ================================================================== player
    public const float WalkSpeed = 4.4f, WalkSpeedPerLevel = 0.07f;
    public static int BagCap(int lvl) { return 20 + 10 * lvl; }

    /// <summary>Upgrades bought with coins in the shop: 0 backpack, 1 speed, 2 income, 3 fishing rod.</summary>
    public static readonly int[] UpgradeMax = { 8, 5, 6, 4 };
    static readonly float[] UpgradeBase = { 80, 120, 250, 300 }, UpgradeGrowth = { 2.0f, 2.3f, 2.4f, 2.2f };
    public static int UpgradeCost(int kind, int lvl) { return Curve(UpgradeBase[kind], UpgradeGrowth[kind], lvl); }

    // ================================================================== emeralds
    public const int CostumeCost = 30, OutfitCost = 20;
    public static readonly int[] VehicleCost = { 25, 50, 90, 150 };             // scooter, bicycle, quad bike, car
    public static readonly float[] VehicleSpeed = { 1.25f, 1.4f, 1.55f, 1.75f };

    // ================================================================== barn storage and field workers
    public static readonly int[] StorageCap = { 60, 120, 220, 380, 650, 1100, 1900, 3200, 5000 };
    public const int StorageMaxLevel = 8;
    public static int StorageUpgradeCost(int lvl) { return Curve(80f, 1.9f, lvl); }

    /// <summary>Hiring a field worker, by crop index (rising in the order the fields open).</summary>
    public static readonly int[] WorkerHireCost = { 200, 600, 2000, 1400, 3200, 4800, 4000, 5600, 900 };
    public const int WorkerMaxLevel = 5;
    public static int WorkerUpgradeCost(int crop, int lvl) { return Round10(WorkerHireCost[crop] * 0.8f * (lvl + 1)); }
    public static float WorkerSpeed(int lvl) { return 2.4f * (1f + 0.18f * lvl); }
    public static int WorkerCarry(int lvl) { return 8 + 3 * lvl; }
    /// <summary>Seconds a worker spends on one cell (plant, water or cut).</summary>
    public static float WorkerActTime(int lvl) { return 0.3f / (1f + 0.12f * lvl); }

    // ================================================================== animals (pen kind: 0 hens, 1 ducks, 2 geese)
    public static readonly int[] PenMax = { 6, 4, 3 };
    static readonly float[] PenBuyBase = { 150f, 300f, 450f };
    public static int PenBuyCost(int kind, int owned) { return Curve(PenBuyBase[kind], 1.7f, owned - 1); }
    /// <summary>Seconds one animal needs for one egg; better feed speeds up the hens only.</summary>
    public static readonly float[] PenSecondsEach = { 16f, 22f, 30f };
    public static float PenInterval(int kind, int owned, int feedLvl) { return PenSecondsEach[kind] / Mathf.Max(1, owned) / (kind == 0 ? 1f + 0.25f * feedLvl : 1f); }
    public static int NestCap(int owned) { return 4 + owned * 2; }
    public const int FeedMaxLevel = 3;
    public static readonly int[] FeedCost = { 300, 700, 1500 };
    public const int HenWorkerCost = 1000;

    public const int CowMax = 3, MachineMaxLevel = 3, MilkerCost = 900;
    public const int HandMilkYield = 1, MachineMilkYield = 1;
    public static int CowCost(int owned) { return Curve(700f, 1.8f, owned - 1); }
    public static readonly int[] MachineCost = { 1500, 3200, 6000 };            // buying it, then its two upgrades
    /// <summary>Seconds until a cow can be milked again.</summary>
    public static float CowRefill(int machineLvl) { return 14f / (1f + 0.25f * machineLvl); }
    public static float MachineMilkTime(int machineLvl) { return 6f / (1f + 0.5f * Mathf.Max(0, machineLvl - 1)); }

    public const int FowlWorkerCost = 1500, FishWorkerCost = 2500;
    public const int SalmonMax = 5;
    public static int SalmonCost(int owned) { return Curve(500f, 1.7f, owned - 1); }
    public static float SalmonTime(int owned) { return 30f / Mathf.Max(1, owned); }
    public static int SalmonCrateCap(int owned) { return 6 + 2 * owned; }

    public const float HiveFillTime = 40f;
    public const int HiveYield = 2, BeekeeperCost = 1200;

    /// <summary>Farm hands that carry a full shelf to the barn.</summary>
    public const int CarrierCap = 10;
    public const float CarrierSpeed = 2.6f;

    // ================================================================== fishing by hand
    public const int RodMaxLevel = 4;
    public static int RodCost(int lvl) { return Curve(300f, 2.2f, lvl); }
    public static float GoldFishChance(int rodLvl) { return 0.08f + 0.04f * rodLvl; }

    // ================================================================== wheat, tractor, silo, bakery
    public const float WheatGrowTime = 40f, WheatCell = 0.8f;
    public const int WheatFieldMaxLevel = 2;
    public static int WheatRows(int lvl) { return 8 + 2 * Mathf.Clamp(lvl, 0, WheatFieldMaxLevel); }
    public static readonly int[] WheatExpandCost = { 2000, 3600 };

    public const int TractorMaxLevel = 4;
    public static int TractorCap(int lvl) { return 60 + 20 * lvl; }
    public static float TractorSpeed(int lvl) { return 5.2f * (1f + 0.08f * lvl); }
    public static float TractorReach(int lvl) { return 1.25f + 0.1f * lvl; }
    public static int TractorUpgradeCost(int lvl) { return Curve(1200f, 1.8f, lvl); }

    public const int SiloMaxLevel = 4;
    public static int SiloCap(int lvl) { return 200 + 100 * lvl; }
    public static int SiloUpgradeCost(int lvl) { return Curve(800f, 1.8f, lvl); }

    public const int BreadNeedsWheat = 3, BakeryMaxLevel = 2, BakeryWorkerCost = 2000;
    public static readonly int[] BakeryUpgradeCost = { 2500, 6000 };
    public static float BakeTime(int lvl) { return 3f / (1f + 0.5f * lvl); }

    // ================================================================== drink factories
    public static readonly Item[] FactoryInput = { Item.Grape, Item.Watermelon, Item.Chili };
    public static readonly Item[] FactoryOutput = { Item.GrapeJuice, Item.MelonJuice, Item.HotSauce };
    public const int FactoryNeed = 2, FactoryMaxLevel = 2, FactoryStockCap = 40;
    public static readonly int[] FactoryUpgradeCost = { 1500, 3500 };
    public static float FactoryMakeTime(int lvl) { return 4f / (1f + 0.5f * lvl); }

    // ================================================================== fruit trees
    /// <summary>How many fruits a tree carries and how many minutes it needs to fill up again (better fruit takes longer).</summary>
    public static void Tree(Item fruit, out int count, out float minutes)
    {
        switch (fruit)
        {
            case Item.Orange: count = 12; minutes = 5f; break;
            case Item.Apple: count = 12; minutes = 5f; break;
            case Item.Plum: count = 10; minutes = 6f; break;
            case Item.Pear: count = 10; minutes = 6.5f; break;
            case Item.Lemon: count = 10; minutes = 7f; break;
            case Item.Peach: count = 10; minutes = 7.5f; break;
            case Item.Fig: count = 10; minutes = 7.5f; break;
            case Item.Blueberry: count = 12; minutes = 8f; break;
            case Item.Cherry: count = 12; minutes = 8.5f; break;
            case Item.Banana: count = 7; minutes = 9f; break;
            case Item.Pomegranate: count = 9; minutes = 9.5f; break;
            case Item.Coconut: count = 7; minutes = 10f; break;
            default: count = 8; minutes = 11f; break;      // dragon fruit
        }
    }

    // ================================================================== real-money packs
    // The prices are placeholders: the real ones come from App Store Connect / Play Console.
    //
    // How the three currencies relate (keep this in step when changing a price):
    //   1 emerald is about ₺0,30 in the smallest pack and ₺0,18 in the largest; bigger packs are always cheaper per emerald.
    //   A full piggy bank turns 200 emeralds into 25.000 coins (125 coins an emerald), so coin packs sit a little
    //   above that per lira: the piggy bank is the better deal, but it has to be filled by playing first.
    //   Free emeralds (daily reward, wheel, ad button, pickups) come to roughly 15 a day without ads and 65 with them;
    //   everything emeralds buy once (15 costumes, 8 work outfits, 4 vehicles) adds up to about 925.
    public static readonly Pack[] Packs =
    {
        new Pack { id = "starter", title = "pack_starter", price = "₺49,99", icon = "gift", gems = 300, coins = 5000, costume = 5, once = true },
        new Pack { id = "noads", title = "pack_noads", price = "₺79,99", icon = "", noAds = true, once = true },
        new Pack { id = "gems1", title = "pack_gems", price = "₺29,99", icon = "gem", gems = 100 },
        new Pack { id = "gems2", title = "pack_gems", price = "₺129,99", icon = "gem", gems = 550 },
        new Pack { id = "gems3", title = "pack_gems", price = "₺249,99", icon = "gem", gems = 1200 },
        new Pack { id = "gems4", title = "pack_gems", price = "₺449,99", icon = "gem", gems = 2500 },
        new Pack { id = "coins1", title = "pack_coins", price = "₺19,99", icon = "coin", coins = 6000 },
        new Pack { id = "coins2", title = "pack_coins", price = "₺79,99", icon = "coin", coins = 30000 },
    };

    // ================================================================== piggy bank
    // a share of every sale is put aside as coins (a bonus: nothing is taken from the sale) and it is opened with emeralds
    public const int PiggyOpenGems = 200, PiggyMin = 2500, PiggyMax = 25000;
    public const float PiggyShare = 0.25f;

    // ================================================================== daily reward, wheel, free emeralds
    /// <summary>Coin prizes grow with the farm so they stay worth having: 50 at the start, +25 for everything bought.</summary>
    public static int CoinUnit(int unlocked) { return 50 + 25 * unlocked; }
    public static readonly int[] DailyCoinUnits = { 2, 0, 6, 0, 12, 0, 20 };    // x CoinUnit, by day of the week
    public static readonly int[] DailyGems = { 0, 5, 0, 10, 0, 15, 50 };
    public const int MaxAdSpins = 5, MaxFreeGems = 5, FreeGemAmount = 5;
    /// <summary>The eight wheel slices, clockwise from the top: emeralds, or coins as a multiple of CoinUnit, and how likely each is.</summary>
    public static readonly int[] WheelGems = { 0, 5, 0, 10, 0, 20, 0, 50 };
    public static readonly int[] WheelCoinMul = { 1, 0, 2, 0, 4, 0, 8, 0 };
    public static readonly int[] WheelWeight = { 22, 16, 18, 12, 12, 8, 9, 3 };

    // ================================================================== ads
    public const float AdAutoGap = 150f;        // an interstitial comes by itself after this much play without any ad
    public const float AdMinGap = 90f;          // an interstitial tied to an event (new land) waits at least this long after the last ad
    public const float AdWarn = 3f;             // heads-up before an automatic ad
    public const int AdFirstAfter = 4;          // no automatic ads until this many things were bought (the tutorial stays clean)

    // ================================================================== earnings while the game is closed
    public const float OfflineMinSeconds = 120f;        // shorter breaks are not worth a window
    public const float OfflineMaxSeconds = 2 * 3600f;   // nothing more piles up after this long away
    public const float OfflineShare = 0.1f;             // away, the staff earn this part of what they produce while you play
}
