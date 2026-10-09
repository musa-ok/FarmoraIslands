using UnityEngine;

/// <summary>Lifetime counters that daily quests and achievements are measured in.</summary>
public enum Stat { Harvested, Sold, Earned, Produced, Fish, Fruit, Orders, Purchases, Lands, Level }

/// <summary>A long-term goal: a counter and the steps at which it pays out.</summary>
public class AchDef
{
    public readonly Stat stat; public readonly string name; public readonly int[] tiers;
    public AchDef(Stat stat, string name, params int[] tiers) { this.stat = stat; this.name = name; this.tiers = tiers; }
}

/// <summary>What makes a field worker special. Every worker has one, fixed (see Balance.WorkerTrait).</summary>
public enum Trait { Harvest, Carry, Walk, Factory, Offline }

/// <summary>Temporary doublers: coins from sales, production (animals, hives, factories, oven), field workers' speed.</summary>
public enum Boost { Coins, Production, Workers }

/// <summary>Reward chests. They are only ever earned (never sold), and what each may hold is shown before opening.</summary>
public enum ChestKind { Wood, Silver, Gold }

/// <summary>The upgrade tree's nodes.</summary>
public enum Up { Bag, Speed, Rod, Harvest, Carry, Production, Income, Storage, Offline }

/// <summary>One node of the upgrade tree: its branch, how far it goes, when it opens and what it costs (cost = baseCost x growth^level).</summary>
public class UpDef
{
    public readonly Up id;
    public readonly int branch, max, unlockLevel;
    public readonly float baseCost, growth;
    public readonly string icon, name;
    public UpDef(Up id, int branch, int max, int unlockLevel, float baseCost, float growth, string icon, string name)
    { this.id = id; this.branch = branch; this.max = max; this.unlockLevel = unlockLevel; this.baseCost = baseCost; this.growth = growth; this.icon = icon; this.name = name; }
}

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
        if (Upgrade(Up.Storage).max != StorageMaxLevel) Debug.LogError("The Storage node of Balance.Upgrades does not match StorageMaxLevel");
        if (Upgrade(Up.Rod).max != RodMaxLevel) Debug.LogError("The Rod node of Balance.Upgrades does not match RodMaxLevel");
        foreach (var a in Achievements) if (a.tiers.Length != AchievementGems.Length) Debug.LogError("Achievement " + a.name + " does not have " + AchievementGems.Length + " tiers");
        foreach (Up u in System.Enum.GetValues(typeof(Up))) if (Upgrade(u) == null) Debug.LogError("Balance.Upgrades has no row for " + u);
        if (FactoryInput.Length != FactoryOutput.Length || FactoryNeeds.Length != FactoryInput.Length) Debug.LogError("Balance.FactoryInput, FactoryOutput and FactoryNeeds differ in length");
        if (BeeHiveCost.Length != BeeHiveCount) Debug.LogError("Balance.BeeHiveCost does not match BeeHiveCount");
        if (WorkerTrait.Length != Crops.Length) Debug.LogError("Balance.WorkerTrait does not match Balance.Crops");
        foreach (var c in MineCost) if (c.Length != MineLevels) Debug.LogError("A row of Balance.MineCost does not have " + MineLevels + " prices");
        if (PetCost.Length != PetSpeed.Length || PetCarry.Length != PetCost.Length || PetWalkBonus.Length != PetCost.Length || PetPriceBonus.Length != PetCost.Length || PetGems.Length != PetCost.Length || PetGroup.Length != PetCost.Length || PetOrder.Length != PetCost.Length) Debug.LogError("The pet tables of Balance differ in length");
        if (VehicleCost.Length != VehicleSpeed.Length) Debug.LogError("Balance.VehicleCost and VehicleSpeed differ in length");
    }

    // ================================================================== a new game starts with
    public const int StartCoins = 10, StartGems = 30;

    // ================================================================== items
    public static readonly int ItemCount = System.Enum.GetValues(typeof(Item)).Length;

    /// <summary>What can be grown on a field, in the order used for workers, crop levels and the save.
    /// Chili is no longer grown anywhere; its place stays so that the saved numbers keep their meaning. New crops go at the end.</summary>
    public static readonly Item[] Crops = { Item.Corn, Item.Strawberry, Item.Cotton, Item.Lavender, Item.Pineapple, Item.Watermelon, Item.Grape, Item.Chili, Item.Potato, Item.SugarBeet };
    public static int CropIndex(Item it) { return System.Array.IndexOf(Crops, it); }
    /// <summary>False for the places of crops that are no longer grown (their workers cannot be hired any more).</summary>
    public static bool CropGrown(int crop) { return Crops[crop] != Item.Chili; }

    /// <summary>Seconds from watered to ripe, by crop index.</summary>
    public static readonly float[] GrowTime = { 2f, 2f, 2f, 2f, 2f, 2f, 2f, 2f, 2f, 2f };

    /// <summary>Coins at the market, by Item (same order as the enum). 0 = cannot be sold (wheat is only for baking).</summary>
    public static readonly int[] Price =
    {
        2, 8, 40, 16, 46,           // Carrot (no longer grown), Strawberry, Cotton, Lavender, Pineapple
        30, 70,                     // Orange, Coconut
        9, 16, 36,                  // Egg, DuckEgg, Milk
        16, 90,                     // Fish, GoldFish
        0, 44,                      // Wheat, Bread
        45, 70, 140, 75,            // Peach, Cookie, Cake, Cocoa (cocoa grows on a tree of the tropical island now: it was 22 as a field crop)
        34, 40, 46, 5,              // Watermelon, Grape, Chili, Potato
        30, 36, 40, 50, 46, 54, 62, 42, 66, 80,     // Apple, Plum, Pear, Blueberry, Fig, Cherry, Banana, Lemon, Pomegranate, DragonFruit
        24, 28, 22,                 // GooseEgg, Salmon, Honey
        120, 140, 125,              // Molasses (grape juice until the factory was changed), MelonJuice (on the far watermelon island now), PineJuice
        24, 100,                    // Flour, Cheese
        300,                        // Honeycomb
        2,                          // Corn
        40,                         // Wool
        12, 85,                     // Stone, GoldOre (from a mine design that was dropped; nothing makes them)
        90, 100,                    // Mango, Avocado (the tropical island's trees)
        60,                         // Blackberry
        30, 105, 160,               // SugarBeet, Sugar, Cloth
        70, 78,                     // Raspberry, Currant (the bushes on the watermelon and the cotton island)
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

    // ================================================================== player level
    public const int MaxPlayerLevel = 50;
    /// <summary>XP needed to go from this level to the next.</summary>
    public static int XpForLevel(int level) { return Curve(100f, 1.22f, level - 1); }
    // what earns XP
    public const int XpHarvest = 1;             // per crop the player cuts (workers' crops earn when they are sold)
    public const int XpSell = 1;                // per item sold
    public const int XpProduce = 2;             // per egg, milk can, honey jar, bottle, loaf
    public const int XpFish = 5, XpGoldFish = 15;
    public const int XpTreeFruit = 2;
    public const int XpNewLand = 60, XpNewField = 40;
    public const int XpPurchase = 15;           // every upgrade, hire or animal bought
    // what a new level pays
    // (kept small on purpose: measured with the play-through bot, bigger coin prizes made the first islands open twice as fast)
    public static int LevelGems(int level) { return level % 5 == 0 ? 5 : 1; }
    public static int LevelCoins(int level) { return 10 * level; }

    // ================================================================== upgrade tree
    // Branches: 0 the farmer, 1 the staff, 2 the business. The existing backpack / speed / income / rod / storage
    // upgrades are nodes of this tree, with the costs they always had.
    public static readonly UpDef[] Upgrades =
    {
        //         id            branch max opens  base  growth icon       name (Loc key)
        new UpDef(Up.Bag,        0,     8,  1,     80f,  2.0f,  "basket",  "capacity"),
        new UpDef(Up.Speed,      0,     5,  1,    120f,  2.3f,  "scooter", "speed"),
        new UpDef(Up.Rod,        0,     4,  1,    300f,  2.2f,  "rod",     "rod"),
        new UpDef(Up.Harvest,    1,     5,  3,    500f,  1.9f,  "scythe",  "up_harvest"),
        new UpDef(Up.Carry,      1,     5,  5,    400f,  1.9f,  "worker0", "up_carry"),
        new UpDef(Up.Production, 1,     5,  7,    700f,  2.0f,  "fac0",    "up_prod"),
        new UpDef(Up.Income,     2,     6,  1,    250f,  2.4f,  "coin",    "income"),
        new UpDef(Up.Storage,    2,     8,  1,     80f,  1.9f,  "crate",   "storage"),
        new UpDef(Up.Offline,    2,     2,  4,    900f,  2.8f,  "clock",   "up_offline"),
    };
    /// <summary>Every node, for loops (asking the enum for its values allocates each time).</summary>
    public static readonly Up[] AllUps = (Up[])System.Enum.GetValues(typeof(Up));
    public static UpDef Upgrade(Up u) { foreach (var d in Upgrades) if (d.id == u) return d; return null; }
    public static int UpgradeCost(Up u, int lvl) { var d = Upgrade(u); return Curve(d.baseCost, d.growth, lvl); }

    public const float HarvestSpeedPerLevel = 0.08f;    // field workers walk and work this much faster per level
    public const int CarryPerLevel = 2;                 // every worker and farm hand carries this many more per level
    public const float ProductionPerLevel = 0.10f;      // animals, hives, factories and the oven make things this much faster per level
    public static float HarvestMul(int lvl) { return 1f + HarvestSpeedPerLevel * lvl; }
    public static float ProductionMul(int lvl) { return 1f + ProductionPerLevel * lvl; }
    /// <summary>How many hours of earnings pile up while the game is closed: 1 at first, 3 with the last level (never more).</summary>
    public static int OfflineHours(int lvl) { return 1 + lvl; }

    // ================================================================== emeralds
    public const int CostumeCost = 30, OutfitCost = 20;
    public static readonly int[] VehicleCost = { 25, 50, 90, 150 };             // scooter, bicycle, quad bike, car
    public static readonly float[] VehicleSpeed = { 1.25f, 1.4f, 1.55f, 1.75f };

    // ================================================================== barn storage and field workers
    public static readonly int[] StorageCap = { 60, 120, 220, 380, 650, 1100, 1900, 3200, 5000 };
    public const int StorageMaxLevel = 8;
    public static int StorageUpgradeCost(int lvl) { return UpgradeCost(Up.Storage, lvl); }

    /// <summary>Hiring a field worker, by crop index (rising in the order the fields open).</summary>
    public static readonly int[] WorkerHireCost = { 200, 900, 7600, 1400, 5600, 6800, 4000, 5600, 600, 4800 };
    public const int WorkerMaxLevel = 5;
    public static int WorkerUpgradeCost(int crop, int lvl) { return Round10(WorkerHireCost[crop] * 0.8f * (lvl + 1)); }
    // (workers were made a little slower when the barn began to sell what they bring in on the spot)
    public static float WorkerSpeed(int lvl) { return 2.15f * (1f + 0.18f * lvl); }
    public static int WorkerCarry(int lvl) { return 8 + 3 * lvl; }
    /// <summary>Each worker's own talent, by crop index. Factory-island workers (pineapple, watermelon, grape) speed up their factory.</summary>
    public static readonly Trait[] WorkerTrait = { Trait.Harvest, Trait.Carry, Trait.Factory, Trait.Offline, Trait.Factory, Trait.Factory, Trait.Factory, Trait.Factory, Trait.Carry, Trait.Factory };
    /// <summary>How much each talent gives: harvest speed, carry capacity, walking speed, factory speed, production while the game is closed.</summary>
    public static readonly float[] TraitBonus = { 0.10f, 0.15f, 0.10f, 0.10f, 0.10f };
    public static float TraitMul(int crop, Trait t) { return WorkerTrait[crop] == t ? 1f + TraitBonus[(int)t] : 1f; }

    /// <summary>Seconds a worker spends on one cell (plant, water or cut).</summary>
    public static float WorkerActTime(int lvl) { return 0.34f / (1f + 0.12f * lvl); }

    // ================================================================== animals (pen kind: 0 hens, 1 ducks, 2 geese, 3 sheep)
    public const int Sheep = 3;
    public static readonly int[] PenMax = { 6, 4, 3, 4 };
    static readonly float[] PenBuyBase = { 150f, 300f, 450f, 600f };
    public static int PenBuyCost(int kind, int owned) { return Curve(PenBuyBase[kind], 1.7f, owned - 1); }
    /// <summary>Seconds one animal needs for one egg (a sheep: for one ball of wool); better feed speeds up the hens only.</summary>
    public static readonly float[] PenSecondsEach = { 16f, 22f, 30f, 24f };
    public static float PenInterval(int kind, int owned, int feedLvl) { return PenSecondsEach[kind] / Mathf.Max(1, owned) / (kind == 0 ? 1f + 0.25f * feedLvl : 1f); }
    public static int NestCap(int owned) { return 4 + owned * 2; }
    public const int FeedMaxLevel = 3;
    public static readonly int[] FeedCost = { 300, 700, 1500 };
    public const int HenWorkerCost = 1000, ShepherdCost = 1400;
    public const int HenHouseCost = 600;                // the hen house is bought on the animal island's first piece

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

    // the bee garden: hives are bought for its big tree; each makes one honeycomb every five minutes and keeps a few until collected
    public const float HoneycombSeconds = 300f;
    public const int HoneycombRack = 3, BeeHiveCount = 3;      // combs a hive keeps; hives the tree can carry
    public static readonly int[] BeeHiveCost = { 1200, 2000, 3200 };
    public const int BeeIslandCost = 1500;


    // ================================================================== pets (0 the dog, 1 the cat): bought with emeralds at the kennel
    // A pet follows the farmer, fetches what is waiting in nests, stands and shelves nearby and brings it to the backpack.
    // 0 dog, 1 cat, 2 panda, 3 parrot, 4 penguin, 5 fox, 6 raccoon, 7 unicorn (new ones go at the end: the save keeps these numbers)
    // The dog and the cat are bought with coins, the unicorn with real money (the pack PetPack names), the others with emeralds.
    public static readonly int[] PetCost = { 3000, 8000, 380, 260, 300, 200, 220, 600 };
    public static bool PetCostsCoins(int pet) { return pet == 0 || pet == 1; }
    /// <summary>The parrot flies beside the farmer; the others walk.</summary>
    public static bool PetFlies(int pet) { return pet == 3; }
    public static string PetPack(int pet) { return pet == 7 ? "unicorn" : null; }
    public static readonly float[] PetSpeed = { 5.0f, 5.8f, 4.6f, 6.0f, 4.8f, 6.2f, 5.4f, 6.0f };
    public static readonly int[] PetCarry = { 5, 3, 8, 3, 5, 4, 6, 6 };
    /// <summary>Which page of the pets window each one is on: 0 farm, 1 forest, 2 sea, 3 special.</summary>
    public static readonly int[] PetGroup = { 0, 0, 1, 2, 2, 1, 1, 3 };
    /// <summary>The order they are shown in.</summary>
    public static readonly int[] PetOrder = { 0, 1, 5, 6, 2, 3, 4, 7 };
    public const float PetReach = 7f;               // how far from the farmer it goes to fetch
    // what a pet gives wherever the farmer goes, while it is out with him: the dog makes him walk faster, the cat makes everything sell for more
    public static readonly float[] PetWalkBonus = { 0.10f, 0f, 0f, 0f, 0.08f, 0.12f, 0f, 0.12f };
    public static readonly float[] PetPriceBonus = { 0f, 0.05f, 0.04f, 0.06f, 0.03f, 0f, 0f, 0.08f };
    static readonly bool[] PetGems = { false, true, false, false, false, false, true, true };
    /// <summary>The cat also picks up the emeralds and horseshoes that lie about.</summary>
    public static bool PetFindsGems(int pet) { return pet >= 0 && pet < PetGems.Length && PetGems[pet]; }

    // ================================================================== mines (kind 0 the emerald mine, 1 the gold mine)
    // Late-game goals: very expensive to open and to upgrade. They work on their own in real time (also while the game
    // is closed) and keep what they made until it is tapped; a full mine stops.
    public const int MineLandCost = 5000;
    public const int MineLevels = 3;
    /// <summary>By mine: what opening it costs, then each of its two upgrades.</summary>
    public static readonly int[][] MineCost = { new[] { 100000, 200000, 350000 }, new[] { 75000, 150000, 250000 } };
    /// <summary>What a mine makes in an hour at its first level (emeralds; coins); every level adds the same again.</summary>
    public static readonly int[] MineHourly = { 1, 1500 };
    /// <summary>How much a mine holds at its first level; every level adds the same again (two hours' worth).</summary>
    public static readonly int[] MineHold = { 2, 3000 };
    public static int MinePerHour(int kind, int lvl) { return MineHourly[kind] * (lvl + 1); }
    public static int MineStore(int kind, int lvl) { return MineHold[kind] * (lvl + 1); }

    // ================================================================== harbour: the ship's cargo
    public const int ShipCrates = 5;
    public const float ShipHours = 3f;              // a ship comes every three hours and leaves when the next one is due
    public const int HarborCost = 100000, HarborLevel = 10;      // the harbour is offered from this player level on
    // Nothing is paid while loading: the reward comes when the full ship is sent off.
    public const float ShipPay = 1.6f;              // a crate is worth this many times the market value of what is in it
    public const float ShipBonus = 0.25f;           // a full ship pays this share of its crates on top...
    public const int ShipGems = 2;                  // ...and these emeralds, and a wooden chest
    public const float ShipSailSeconds = 7f;        // how long the ship takes to come in, and to sail off
    public const int ShipCropCap = 40;              // a crate never asks for more of a crop than this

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

    // the bakery is the end of the wheat chain: wheat -> flour (mill) -> dough (kneaded here) -> bread (baked here); bread is all it bakes
    public const int BakeryMaxLevel = 2, BakeryWorkerCost = 2000;
    public const float KneadTime = 1.5f;            // seconds to turn one flour into one dough
    public const int DoughCap = 6;                  // dough waiting for the oven
    /// <summary>How much flour the bakery holds, by its level (it grows with every upgrade, like a factory's stock).</summary>
    public static int BakeryFlourCap(int lvl) { return FactoryStockCap(lvl); }
    public static readonly int[] BakeryUpgradeCost = { 2500, 6000 };
    public static float BakeTime(int lvl) { return 3f / (1f + 0.5f * lvl); }

    // ================================================================== factories and workshops
    // The factories on the crop islands are fed by the island's worker: 0 molasses (grape), 1 melon juice, 2 pineapple
    // juice, 5 sugar (sugar beet), 6 cloth (cotton). 3 the mill and 4 the dairy are fed by hand.
    public static readonly Item[] FactoryInput = { Item.Grape, Item.Watermelon, Item.Pineapple, Item.Wheat, Item.Milk, Item.SugarBeet, Item.Cotton };
    public static readonly Item[] FactoryOutput = { Item.Molasses, Item.MelonJuice, Item.PineJuice, Item.Flour, Item.Cheese, Item.Sugar, Item.Cloth };
    /// <summary>How many of the input make one of the output.</summary>
    public static readonly int[] FactoryNeeds = { 2, 2, 2, 3, 2, 2, 2 };
    public const int Mill = 3, Dairy = 4;
    public const int FactoryMaxLevel = 2;
    /// <summary>How much of its crop a factory holds, by its level: every upgrade makes it faster and lets it hold more.</summary>
    public static readonly int[] FactoryStockCaps = { 40, 70, 110 };
    public static int FactoryStockCap(int lvl) { return FactoryStockCaps[Mathf.Clamp(lvl, 0, FactoryStockCaps.Length - 1)]; }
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
            case Item.Blackberry: count = 12; minutes = 8.5f; break;
            case Item.Raspberry: count = 12; minutes = 9f; break;
            case Item.Currant: count = 12; minutes = 9.5f; break;
            case Item.Cocoa: count = 9; minutes = 10.5f; break;
            case Item.Mango: count = 8; minutes = 11.5f; break;
            case Item.Avocado: count = 8; minutes = 12f; break;
            default: count = 8; minutes = 11f; break;      // dragon fruit
        }
    }

    // ================================================================== tutorial (six lessons, in this order)
    // 0 harvest, 1 sell, 2 upgrade, 3 worker, 4 factory, 5 new area
    public const int TutorialHarvest = 20, TutorialSell = 20;
    public static readonly int[] TutorialCoins = { 20, 30, 50, 100, 300, 200 };
    public const int TutorialXp = 30, TutorialGems = 10;        // XP per lesson; emeralds for finishing all six

    // ================================================================== customer orders
    public const int OrderSlots = 3;
    public const float OrderCooldown = 90f;         // seconds until a delivered or turned-down order is replaced
    /// <summary>What a customer pays, as a multiple of the market value: 0 normal, 1 big (more items), 2 special (less coin, but emeralds).</summary>
    public static readonly float[] OrderPay = { 1.5f, 1.8f, 1.2f };
    public const int OrderBigChance = 20, OrderGemChance = 15;      // percent of new orders
    public const float OrderBigCount = 1.6f;        // a big order asks for this many times more
    public const int WheatOrderValue = 12;          // wheat has no market price; this is what a customer pays for one
    public static int OrderXp(int count) { return 10 + count / 2; }
    public static int OrderGems(int coins) { return Mathf.Clamp(coins / 600, 1, 4); }
    // how many are asked for, by kind of item (crops also grow with the backpack and the storage)
    public const float OrderCropMin = 0.5f, OrderCropMax = 1f;
    public const int OrderCropCap = 120;
    public static readonly int[] OrderFruit = { 4, 10 }, OrderProduct = { 4, 12 }, OrderFish = { 2, 5 }, OrderWheat = { 20, 50 };

    // ================================================================== daily quests
    public const int QuestCount = 3;
    /// <summary>What a quest asks for, scaled to how far the farm has come. Sized to take a good part of a play session:
    /// measured with the play-through bot, smaller targets were all done within the first two minutes.</summary>
    public static int QuestTarget(Stat s, int unlocked, int level)
    {
        switch (s)
        {
            case Stat.Harvested: return Round10(150 + 40 * unlocked);
            case Stat.Sold: return Round10(120 + 30 * unlocked);
            case Stat.Earned: return Mathf.RoundToInt(40 * CoinUnit(unlocked) / 100f) * 100;
            case Stat.Produced: return Mathf.RoundToInt((20 + 5 * unlocked) / 5f) * 5;
            case Stat.Fish: return Mathf.Min(12, 5 + level / 4);
            case Stat.Fruit: return Round10(20 + 2 * level);
            case Stat.Orders: return Mathf.Min(6, 3 + level / 10);
            default: return 3;                      // purchases
        }
    }
    public static int QuestCoins(int unlocked) { return Round10(1.5f * CoinUnit(unlocked)); }
    public const int QuestGems = 1, QuestXp = 50;
    public const int QuestBonusGems = 5, QuestBonusXp = 100;      // for finishing all of the day's quests

    // ================================================================== achievements
    public static readonly AchDef[] Achievements =
    {
        new AchDef(Stat.Harvested, "a_harvest", 100, 1000, 10000, 50000),
        new AchDef(Stat.Sold,      "a_sell",    100, 1000, 10000, 50000),
        new AchDef(Stat.Earned,    "a_earn",    1000, 25000, 250000, 1000000),
        new AchDef(Stat.Lands,     "a_lands",   5, 12, 22, 32),
        new AchDef(Stat.Produced,  "a_produce", 50, 500, 5000, 25000),
        new AchDef(Stat.Fruit,     "a_fruit",   30, 300, 1500, 6000),
        new AchDef(Stat.Fish,      "a_fish",    5, 25, 100, 400),
        new AchDef(Stat.Orders,    "a_orders",  5, 25, 100, 400),
        new AchDef(Stat.Purchases, "a_buy",     5, 20, 50, 100),
        new AchDef(Stat.Level,     "a_level",   5, 10, 20, 35),
    };
    /// <summary>Emeralds for each step of an achievement.</summary>
    public static readonly int[] AchievementGems = { 1, 3, 6, 12 };
    public static int AchievementXp(int tier) { return 30 * (tier + 1); }

    // ================================================================== real-money packs
    // The prices are placeholders: the real ones come from App Store Connect / Play Console.
    //
    // How the three currencies relate (keep this in step when changing a price):
    //   1 emerald is about ₺0,30 in the smallest pack and ₺0,18 in the largest; bigger packs are always cheaper per emerald.
    //   A full piggy bank is 500 emeralds for ₺59,99 (₺0,12 an emerald): the best deal in the game, but it has to be
    //   filled by playing first, and opened at its minimum (150) it is dearer per emerald than any pack.
    //   Free emeralds (quests, wheel, calendar, ad button, special orders, levels, achievements, chests) were halved after play-testing:
    //   they now come to roughly 8 a day without ads and 30 with them;
    //   everything emeralds buy once (15 costumes, 8 work outfits, 4 vehicles) adds up to about 925.
    public static readonly Pack[] Packs =
    {
        new Pack { id = "starter", title = "pack_starter", price = "₺49,99", icon = "gift", gems = 300, coins = 5000, costume = 5, once = true },
        // the same pack at half price, offered only in a new player's first two days (never listed in the store)
        new Pack { id = "starter_offer", title = "pack_starter", price = "₺24,99", icon = "gift", gems = 300, coins = 5000, costume = 5, once = true, hidden = true },
        // the season pass: bought anew every season (never listed in the store: it is sold in the season window)
        new Pack { id = "season", title = "pack_season", price = "₺149,99", icon = "", season = true, hidden = true },
        new Pack { id = "noads", title = "pack_noads", price = "₺199,99", icon = "", noAds = true, once = true },     // no ads, and the game may be played without a connection
        new Pack { id = "gems1", title = "pack_gems", price = "₺29,99", icon = "gem", gems = 100 },
        new Pack { id = "gems2", title = "pack_gems", price = "₺129,99", icon = "gem", gems = 550 },
        new Pack { id = "gems3", title = "pack_gems", price = "₺249,99", icon = "gem", gems = 1200 },
        new Pack { id = "gems4", title = "pack_gems", price = "₺449,99", icon = "gem", gems = 2500 },
        new Pack { id = "coins1", title = "pack_coins", price = "₺19,99", icon = "coin", coins = 6000 },
        new Pack { id = "coins2", title = "pack_coins", price = "₺79,99", icon = "coin", coins = 30000 },
        // opening the piggy bank: pays out the emeralds saved in it (never listed in the store: it is sold in the piggy bank's window)
        new Pack { id = "piggy", title = "piggy", price = "₺59,99", icon = "", piggy = true, hidden = true },
        // the unicorn, the one pet that is bought with real money (never listed in the store: it is sold in the pets window)
        new Pack { id = "unicorn", title = "pet7", price = "₺79,99", icon = "", pet = 7, once = true, hidden = true },
    };

    // ================================================================== new player offer
    /// <summary>For this long after the first start the starter pack is offered at the price of the "starter_offer" pack.</summary>
    public const float OfferHours = 48f;
    public const int OfferFromLevel = 2;            // the offer is first shown once the player has reached this level

    // ================================================================== season pass
    // A season lasts SeasonDays. Every XP earned is also a season point; every SeasonXpPerTier points open a tier.
    // Each tier has a free reward and one for holders of the pass. Rewards are { kind, amount } like the calendar's:
    // 0 coins (x CoinUnit), 1 emeralds, 2 a boost (which Boost), 3 a chest (which ChestKind).
    public const int SeasonDays = 28, SeasonTiers = 20, SeasonXpPerTier = 250;
    /// <summary>The season that was running when the game came out: it is shown as "Season 1" and the count goes on from
    /// there. (Seasons are 28-day stretches of the calendar, counted from 1970; this is the number of the one in October 2026.)</summary>
    public const int SeasonFirst = 740;
    public static int[] SeasonFree(int tier)
    {
        int n = tier + 1;
        if (n == SeasonTiers) return new[] { 3, (int)ChestKind.Gold };
        if (n % 10 == 0) return new[] { 3, (int)ChestKind.Silver };
        if (n % 5 == 0) return new[] { 3, (int)ChestKind.Wood };
        if (n % 4 == 0) return new[] { 1, 2 };
        if (n % 3 == 0) return new[] { 2, (n / 3) % 3 };
        return new[] { 0, 2 + n / 4 };
    }
    public static int[] SeasonPaid(int tier)
    {
        int n = tier + 1;
        if (n == SeasonTiers) return new[] { 1, 60 };
        if (n % 10 == 0) return new[] { 3, (int)ChestKind.Gold };
        if (n % 5 == 0) return new[] { 1, 20 };
        if (n % 2 == 0) return new[] { 1, 6 };
        return new[] { 0, 6 + n / 2 };
    }
    /// <summary>Every week one thing the farm makes sells for this much more.</summary>
    public const float WeekItemBonus = 0.5f;

    // ================================================================== rebirth (prestige)
    // From PrestigeLevel on the farm can be started over: coins, land, staff and upgrades go; emeralds, pets, costumes,
    // vehicles, the collection and what was bought stay, and everything sells for PrestigeBonus more, for good.
    public const int PrestigeLevel = 30, PrestigeMax = 10, PrestigeGems = 50;
    public const float PrestigeBonus = 0.10f;

    // ================================================================== day and night
    /// <summary>Seconds one whole day lasts (it is only a change of light: nothing in the game depends on it).</summary>
    public const float DayLength = 480f;

    // ================================================================== the lighthouse (the ending)
    // Every island (a piece of land reached over its own bridge) gives a key when it is bought. With all the keys the
    // long bridge to the lighthouse can be built, one stage after another, each paid for at the end of the last.
    // The lighthouse is far out, so every stage is a long stretch (LightStageLen cells).
    // When the last stage is paid the ending plays; the first time it also gives EndingGems.
    public static readonly int[] LightCost = { 50000, 100000, 175000, 275000 };
    public const int LightStageLen = 4;
    public const int EndingGems = 100;

    // ================================================================== piggy bank
    // It saves emeralds: every emerald earned by playing (quests, orders, levels, the wheel, chests, the season, ships...)
    // puts PiggyPerGem more aside. Bought emeralds, the emerald mine and the piggy bank's own pay-out do not count.
    // It is opened with real money (the "piggy" pack) once it holds PiggyMin, and stops filling at PiggyMax.
    // Free emeralds come to about 8 a day without ads and 30 with them, so it fills in one to three weeks.
    public const int PiggyMin = 150, PiggyMax = 500, PiggyPerGem = 3;

    // ================================================================== daily reward, wheel, free emeralds
    /// <summary>Coin prizes grow with the farm so they stay worth having: 50 at the start, +25 for everything bought.</summary>
    public static int CoinUnit(int unlocked) { return 50 + 25 * unlocked; }
    /// <summary>The seven-day login calendar. Each day is { kind, amount }: kind 0 coins (amount x CoinUnit), 1 emeralds,
    /// 2 a boost (amount = which Boost), 3 a chest (amount = which ChestKind). A missed day is not punished: the calendar waits.</summary>
    public static readonly int[][] DailyReward =
    {
        new[] { 0, 3 }, new[] { 2, (int)Boost.Coins }, new[] { 1, 5 }, new[] { 3, (int)ChestKind.Silver },
        new[] { 1, 8 }, new[] { 2, (int)Boost.Production }, new[] { 3, (int)ChestKind.Gold },
    };
    public const int MaxAdSpins = 5, MaxFreeGems = 3, FreeGemAmount = 3;
    /// <summary>The eight wheel slices, clockwise from the top: emeralds, or coins as a multiple of CoinUnit, and how likely each is.</summary>
    public static readonly int[] WheelGems = { 0, 2, 0, 5, 0, 10, 0, 25 };
    public static readonly int[] WheelCoinMul = { 1, 0, 2, 0, 4, 0, 8, 0 };
    public static readonly int[] WheelWeight = { 22, 16, 18, 12, 12, 8, 9, 3 };

    // ================================================================== boosts
    /// <summary>How long one boost lasts, by Boost (coins 30 min, production 15 min, workers 20 min). Time only runs while playing.</summary>
    public static readonly float[] BoostSeconds = { 30 * 60f, 15 * 60f, 20 * 60f };
    public const float ProductionBoostMul = 2f, WorkerBoostMul = 2f;       // (the coin boost is IncomeBoostMul)

    // ================================================================== chests
    /// <summary>By ChestKind: { coins from, coins to (x CoinUnit), emeralds from, emeralds to, chance of a boost in percent, boosts at most }.</summary>
    public static readonly int[][] ChestLoot =
    {
        new[] { 2, 4, 0, 1, 30, 1 },            // wood
        new[] { 6, 10, 2, 4, 60, 1 },           // silver
        new[] { 15, 25, 6, 12, 100, 2 },        // gold
    };
    public const float FreeChestHours = 4f;     // a wooden chest for watching an ad, this often
    public const int LevelChestEvery = 5;       // a silver chest on every fifth level
    public const int XpDiscovery = 5;           // for every new entry in the collection

    // ================================================================== collection
    /// <summary>Every item the collection has a slot for, in display order (items that are no longer made are left out).</summary>
    public static readonly Item[] CollectionItems =
    {
        Item.Corn, Item.Potato, Item.Strawberry, Item.Lavender, Item.Grape, Item.SugarBeet, Item.Pineapple, Item.Watermelon, Item.Cotton, Item.Wheat,
        Item.Peach, Item.Plum, Item.Pear, Item.Pomegranate, Item.Lemon, Item.DragonFruit, Item.Coconut, Item.Mango, Item.Avocado, Item.Blueberry, Item.Blackberry, Item.Raspberry, Item.Currant, Item.Cocoa,
        Item.Egg, Item.DuckEgg, Item.GooseEgg, Item.Milk, Item.Wool, Item.Honeycomb, Item.Fish, Item.GoldFish, Item.Salmon,
        Item.Flour, Item.Bread, Item.Cheese, Item.Molasses, Item.Sugar, Item.PineJuice, Item.MelonJuice, Item.Cloth,
    };

    // ================================================================== asking for a store rating
    /// <summary>The levels at which the player is asked to rate the game (once each, and never again after opening the store page).</summary>
    public static readonly int[] RateLevels = { 6, 12, 20 };

    // ================================================================== ads
    public const float AdGap = 150f;                // seconds of play between two interstitials
    public const float AdQuietAfterPurchase = 30f;  // no interstitial for this long after the player bought something
    /// <summary>0: interstitials come only at natural breaks. Set to a number of seconds (say 150) to also show one
    /// after that much play without any break, with a 3-second notice first.</summary>
    public const float AdTimedFallback = 0f;
    public const float AdWarn = 3f;                 // the notice before a timed interstitial
    public const int AdFirstAfter = 4;              // and none until this many things were bought

    // ================================================================== earnings while the game is closed
    public const float OfflineMinSeconds = 120f;        // shorter breaks are not worth a window
    // (how long earnings pile up is the Offline node of the upgrade tree: OfflineHours, three hours at most)
    public const float OfflineShare = 0.1f;             // away, the staff earn this part of what they produce while you play
}
