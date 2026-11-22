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
        if (CardPrizes.Length != CardCount) Debug.LogError("Balance.CardPrizes must have one prize per card");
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
    // Things are worth more the dearer the island they come from, and by a measured rule: everything a crop island
    // costs (the island, its field, its factory, its worker) is earned back by what it makes in about two hours of
    // play, whichever island it is (measured on a farm with everything open: a field gives 14-23 crops a minute,
    // its factory 7-9 products). A tree earns its own price back in about 45 minutes. So an island that costs
    // millions sells its goods for thousands: the home fields 1x, lavender 1.5x, eggs / fowl / honey 2x, wool and
    // the bakery 2.5x, the dairy 3x, fish 3.5x, the grape island 5x, sugar beet 7x, pineapple 15x, watermelon 26x,
    // cotton 54x, and the tropical island's fruit (the dearest island, with nothing but trees) far above them all.
    public static readonly int[] Price =
    {
        2, 8, 2200, 24, 700,        // Carrot (no longer grown), Strawberry, Cotton, Lavender, Pineapple
        30, 26000,                  // Orange, Coconut
        18, 32, 110,                // Egg, DuckEgg, Milk
        55, 320,                    // Fish, GoldFish
        20, 150,                    // Wheat (sold at the market since build 41: 3 make a flour worth 60), Bread
        45, 175, 350, 29000,        // Peach, Cookie, Cake, Cocoa (a tree of the tropical island)
        900, 200, 46, 5,            // Watermelon, Grape, Chili, Potato
        30, 54, 80, 19000, 46, 54, 62, 300, 330, 31000,     // Apple, Plum, Pear, Blueberry, Fig, Cherry, Banana, Lemon, Pomegranate, DragonFruit
        48, 100, 44,                // GooseEgg, Salmon, Honey
        600, 3600, 1900,            // Molasses, MelonJuice, PineJuice
        60, 300,                    // Flour, Cheese
        600,                        // Honeycomb
        2,                          // Corn
        100,                        // Wool
        12, 85,                     // Stone, GoldOre (from a mine design that was dropped; nothing makes them)
        33000, 37000,               // Mango, Avocado (the tropical island's trees)
        22000,                      // Blackberry
        210, 740, 8600,             // SugarBeet, Sugar, Cloth
        1800, 4300,                 // Raspberry, Currant (the bushes on the watermelon and the cotton island)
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
    // (build 41: emeralds only every fifth level, coins lower: emeralds were too easy to come by)
    public static int LevelGems(int level) { return level % 5 == 0 ? 3 : 0; }
    public static int LevelCoins(int level) { return 6 * level; }

    // ================================================================== upgrade tree
    // Branches: 0 the farmer, 1 the staff, 2 the business. The existing backpack / speed / income / rod / storage
    // upgrades are nodes of this tree, with the costs they always had.
    public static readonly UpDef[] Upgrades =
    {
        //         id            branch max opens  base  growth icon       name (Loc key)
        new UpDef(Up.Bag,        0,     8,  1,    100f,  3.4f,  "basket",  "capacity"),
        new UpDef(Up.Speed,      0,     5,  1,    150f,  4.5f,  "scooter", "speed"),
        new UpDef(Up.Rod,        0,     4,  1,    400f,  4.0f,  "rod",     "rod"),
        new UpDef(Up.Harvest,    1,     5,  3,    800f,  5.0f,  "scythe",  "up_harvest"),
        new UpDef(Up.Carry,      1,     5,  5,    600f,  5.0f,  "worker0", "up_carry"),
        new UpDef(Up.Production, 1,     5,  7,   1200f,  5.5f,  "fac0",    "up_prod"),
        new UpDef(Up.Income,     2,     6,  1,    400f,  6.0f,  "coin",    "income"),
        new UpDef(Up.Storage,    2,     8,  1,    100f,  3.0f,  "crate",   "storage"),
        new UpDef(Up.Offline,    2,     2,  4,   1500f, 10.0f,  "clock",   "up_offline"),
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
    public const int CostumeCost = 60, OutfitCost = 40;
    /// <summary>A costume draw, in percent: rare, epic, legendary (they add up to 100; the window shows them before the draw).</summary>
    public static readonly int[] CostumeOdds = { 75, 21, 4 };
    /// <summary>After this many draws without a legendary one, the next draw is legendary.</summary>
    public const int CostumePity = 40;
    /// <summary>Drawing a rarity whose costumes are all owned gives one of them again: these emeralds come back (rare, epic, legendary).</summary>
    public static readonly int[] CostumeDupGems = { 30, 40, 60 };
    public static readonly int[] VehicleCost = { 120, 300, 600, 1000 };           // scooter, bicycle, quad bike, car (doubled in build 42)
    /// <summary>The pack a vehicle is sold as for real money (the car), or null for one bought with emeralds.</summary>
    public static string VehiclePack(int vehicle) { return vehicle == 3 ? "car" : null; }
    public static readonly float[] VehicleSpeed = { 1.25f, 1.4f, 1.55f, 1.75f };

    // ================================================================== barn storage and field workers
    public static readonly int[] StorageCap = { 60, 120, 220, 380, 650, 1100, 1900, 3200, 5000 };
    public const int StorageMaxLevel = 8;
    public static int StorageUpgradeCost(int lvl) { return UpgradeCost(Up.Storage, lvl); }

    /// <summary>Hiring a field worker, by crop index (rising in the order the fields open).</summary>
    public static readonly int[] WorkerHireCost = { 200, 900, 2300000, 3500, 660000, 1100000, 110000, 660000, 600, 270000 };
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
    public static readonly int[] FeedCost = { 2000, 8000, 24000 };
    public const int HenWorkerCost = 3000, ShepherdCost = 8000;
    public const int HenHouseCost = 1500;                // the hen house is bought on the animal island's first piece

    public const int CowMax = 3, MachineMaxLevel = 3, MilkerCost = 9000;
    public const int HandMilkYield = 1, MachineMilkYield = 1;
    public static int CowCost(int owned) { return Curve(700f, 1.8f, owned - 1); }
    public static readonly int[] MachineCost = { 20000, 60000, 170000 };            // buying it, then its two upgrades
    /// <summary>Seconds until a cow can be milked again.</summary>
    public static float CowRefill(int machineLvl) { return 14f / (1f + 0.25f * machineLvl); }
    public static float MachineMilkTime(int machineLvl) { return 6f / (1f + 0.5f * Mathf.Max(0, machineLvl - 1)); }

    public const int FowlWorkerCost = 5000, FishWorkerCost = 18000;
    public const int SalmonMax = 5;
    public static int SalmonCost(int owned) { return Curve(500f, 1.7f, owned - 1); }
    public static float SalmonTime(int owned) { return 30f / Mathf.Max(1, owned); }
    public static int SalmonCrateCap(int owned) { return 6 + 2 * owned; }

    // the bee garden: hives are bought for its big tree; each makes one honeycomb every five minutes and keeps a few until collected
    public const float HoneycombSeconds = 300f;
    public const int HoneycombRack = 3, BeeHiveCount = 3;      // combs a hive keeps; hives the tree can carry
    public static readonly int[] BeeHiveCost = { 6000, 14000, 30000 };
    public const int BeeWorkerCost = 12000;                     // the beekeeper: carries the combs from the rack to the barn
    public const int BeeIslandCost = 11000;


    // ================================================================== pets (0 the dog, 1 the cat): bought with emeralds at the kennel
    // A pet follows the farmer, fetches what is waiting in nests, stands and shelves nearby and brings it to the backpack.
    // 0 dog, 1 cat, 2 panda, 3 parrot, 4 penguin, 5 fox, 6 raccoon, 7 unicorn (new ones go at the end: the save keeps these numbers)
    // The dog and the cat are bought with coins, the unicorn with real money (the pack PetPack names), the others with emeralds.
    public static readonly int[] PetCost = { 50000, 400000, 750, 500, 600, 400, 450, 600 };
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
    public const int MineLandCost = 1100000;
    public const int MineLevels = 3;
    /// <summary>By mine: what opening it costs, then each of its two upgrades.</summary>
    public static readonly int[][] MineCost = { new[] { 8000000, 12000000, 16000000 }, new[] { 6000000, 9000000, 12000000 } };
    /// <summary>What a mine makes in an hour at its first level (emeralds; coins); every level adds the same again.</summary>
    public static readonly int[] MineHourly = { 6, 1000000 };      // (the gold mine earns its price back in six to twelve hours, working day and night)
    /// <summary>How much a mine holds at its first level; every level adds the same again (emeralds: three hours' worth; coins: two).</summary>
    public static readonly int[] MineHold = { 18, 2000000 };
    public static int MinePerHour(int kind, int lvl) { return MineHourly[kind] * (lvl + 1); }
    public static int MineStore(int kind, int lvl) { return MineHold[kind] * (lvl + 1); }

    // ================================================================== harbour: the ship's cargo
    public const int ShipCrates = 5;
    public const float ShipHours = 3f;              // a ship comes every three hours and leaves when the next one is due
    public const int HarborCost = 150000, HarborLevel = 0;        // (no level is asked for the harbour any more: 0)
    // Nothing is paid while loading: the reward comes when the full ship is sent off.
    public const float ShipPay = 1.6f;              // a crate is worth this many times the market value of what is in it
    public const float ShipBonus = 0.25f;           // a full ship pays this share of its crates on top...
    public const int ShipBonusMin = 7500;           // ...and never less than this
    public const int ShipGems = 1;                  // ...and these emeralds, and a wooden chest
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
    public static readonly int[] WheatExpandCost = { 20000, 50000 };

    public const int TractorMaxLevel = 4;
    public static int TractorCap(int lvl) { return 60 + 20 * lvl; }
    public static float TractorSpeed(int lvl) { return 5.2f * (1f + 0.08f * lvl); }
    public static float TractorReach(int lvl) { return 1.25f + 0.1f * lvl; }
    public static int TractorUpgradeCost(int lvl) { return Curve(10000f, 2.6f, lvl); }

    public const int SiloMaxLevel = 4;
    public static int SiloCap(int lvl) { return 200 + 100 * lvl; }
    public static int SiloUpgradeCost(int lvl) { return Curve(7000f, 2.4f, lvl); }

    // the bakery is the end of the wheat chain: wheat -> flour (mill) -> dough (kneaded here) -> bread (baked here); bread is all it bakes
    public const int BakeryMaxLevel = 2, BakeryWorkerCost = 75000, BakerCost = 50000;
    public const float KneadTime = 1.5f;            // seconds to turn one flour into one dough
    public const int DoughCap = 6;                  // dough waiting for the oven
    /// <summary>How much flour the bakery holds, by its level (it grows with every upgrade, like a factory's stock).</summary>
    public static int BakeryFlourCap(int lvl) { return FactoryStockCap(lvl); }
    public static readonly int[] BakeryUpgradeCost = { 90000, 270000 };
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
    /// <summary>A factory's two upgrades, for the mill and the dairy; the crop islands' factories pay more, in step with their island.</summary>
    public static readonly int[] FactoryUpgradeCost = { 40000, 60000 };
    /// <summary>What comes out of a factory sells for this much more for each of its levels (an upgrade that only made
    /// it faster earned nothing: the field, not the factory, decides how much is made).</summary>
    public const float FactoryPricePerLevel = 0.2f;
    static readonly float[] FactoryUpgradeMul = { 3f, 30f, 14f, 1f, 1f, 6f, 60f };      // molasses, melon juice, pineapple juice, mill, dairy, sugar, cloth
    public static int FactoryUpgradeCostOf(int factory, int lvl) { return Round10(FactoryUpgradeCost[Mathf.Clamp(lvl, 0, FactoryUpgradeCost.Length - 1)] * FactoryUpgradeMul[Mathf.Clamp(factory, 0, FactoryUpgradeMul.Length - 1)]); }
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
    public static readonly int[] TutorialCoins = { 20, 300, 100, 50, 300, 200 };     // by lesson: harvest, sell (enough to go for the barn), worker, upgrade, factory, new area
    public const int TutorialXp = 30, TutorialGems = 10;        // XP per lesson; emeralds for finishing all six

    // ================================================================== customer orders
    public const int OrderSlots = 3;
    public const float OrderCooldown = 90f;         // seconds until a delivered or turned-down order is replaced
    /// <summary>What a customer pays, as a multiple of the market value: 0 normal, 1 big (more items), 2 special (less coin, but emeralds).</summary>
    public static readonly float[] OrderPay = { 1.5f, 1.8f, 1.2f };
    public const int OrderBigChance = 20, OrderGemChance = 8;       // percent of new orders
    public const float OrderBigCount = 1.6f;        // a big order asks for this many times more
    public static int OrderXp(int count) { return 10 + count / 2; }
    public static int OrderGems(int coins) { return Mathf.Clamp(coins / 1200, 1, 2); }
    // how many are asked for, by kind of item (crops also grow with the backpack and the storage)
    public const float OrderCropMin = 0.5f, OrderCropMax = 1f;
    public const int OrderCropCap = 120;
    public static readonly int[] OrderFruit = { 4, 10 }, OrderProduct = { 4, 12 }, OrderFish = { 2, 5 }, OrderWheat = { 20, 50 };

    // ================================================================== daily quests
    public const int QuestCount = 3;
    /// <summary>What a quest asks for, scaled to how far the farm has come. Sized to take a good part of a play session:
    /// measured with the play-through bot, smaller targets were all done within the first two minutes. Made about a third harder in build 48.</summary>
    public static int QuestTarget(Stat s, int unlocked, int level)
    {
        switch (s)
        {
            case Stat.Harvested: return Round10(200 + 52 * unlocked);
            case Stat.Sold: return Round10(160 + 40 * unlocked);
            case Stat.Earned: return Mathf.RoundToInt(52 * CoinUnit(unlocked) / 100f) * 100;
            case Stat.Produced: return Mathf.RoundToInt((26 + 7 * unlocked) / 5f) * 5;
            case Stat.Fish: return Mathf.Min(15, 6 + level / 4);
            case Stat.Fruit: return Round10(26 + 3 * level);
            case Stat.Orders: return Mathf.Min(8, 4 + level / 10);
            default: return 4;                      // purchases
        }
    }
    public static int QuestCoins(int unlocked) { return Round10(1f * CoinUnit(unlocked)); }
    public const int QuestGems = 1, QuestXp = 50;
    public const int QuestBonusGems = 3, QuestBonusXp = 100;      // for finishing all of the day's quests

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
    public static readonly int[] AchievementGems = { 1, 2, 4, 8 };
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
        new Pack { id = "starter", title = "pack_starter", price = "₺99,99", icon = "gift", gems = 300, coins = 20000, costume = 5, once = true },
        // the same pack at half price, offered only in a new player's first two days (never listed in the store)
        new Pack { id = "starter_offer", title = "pack_starter", price = "₺49,99", icon = "gift", gems = 300, coins = 20000, costume = 5, once = true, hidden = true },
        // the FarmPass: a monthly subscription, renewed by the store until the player cancels it (sold in the season window and the store).
        // (Until build 47 it was a one-time "season" product, bought anew every season.)
        new Pack { id = "farmpass", title = "pack_season", price = "₺249,99", icon = "", season = true, sub = true, hidden = true },
        new Pack { id = "noads", title = "pack_noads", price = "₺49,99", icon = "", noAds = true, once = true },     // no ads, and the game may be played without a connection
        new Pack { id = "gems1", title = "pack_gems", price = "₺59,99", icon = "gem", gems = 100 },
        new Pack { id = "gems2", title = "pack_gems", price = "₺249,99", icon = "gem", gems = 550 },
        new Pack { id = "gems3", title = "pack_gems", price = "₺499,99", icon = "gem", gems = 1200 },
        new Pack { id = "gems4", title = "pack_gems", price = "₺899,99", icon = "gem", gems = 2500 },
        new Pack { id = "coins1", title = "pack_coins", price = "₺39,99", icon = "coin", coins = 30000 },
        new Pack { id = "coins2", title = "pack_coins", price = "₺179,99", icon = "coin", coins = 150000 },
        // opening the piggy bank: pays out the emeralds saved in it (never listed in the store: it is sold in the piggy bank's window)
        new Pack { id = "piggy", title = "piggy", price = "₺80,00", icon = "", piggy = true, hidden = true },
        // the unicorn, the one pet that is bought with real money (never listed in the store: it is sold in the pets window)
        new Pack { id = "unicorn", title = "pet7", price = "₺59,99", icon = "", pet = 7, once = true, hidden = true },
        // bundles: emeralds, coins and boosts together, each a better bargain than buying its parts (appended: the order above is kept)
        new Pack { id = "bundle1", title = "pack_bundle1", price = "₺149,99", icon = "gift", gems = 200, coins = 40000, boosts = 2 },
        new Pack { id = "bundle2", title = "pack_bundle2", price = "₺379,99", icon = "gift", gems = 600, coins = 150000, boosts = 5, badge = "badge_popular" },
        new Pack { id = "bundle3", title = "pack_bundle3", price = "₺799,99", icon = "gift", gems = 1500, coins = 400000, boosts = 10, badge = "badge_best" },
        // the car: the fastest vehicle, sold for real money (the three before it are bought with emeralds)
        new Pack { id = "car", title = "veh3", price = "₺69,00", icon = "", vehicle = 3, once = true, hidden = true },
        // tickets for the lucky cards
        new Pack { id = "ticket1", title = "pack_ticket", price = "₺19,99", icon = "ticket", tickets = 1 },
        new Pack { id = "ticket5", title = "pack_ticket", price = "₺79,99", icon = "ticket", tickets = 5 },
        new Pack { id = "ticket25", title = "pack_ticket", price = "₺324,99", icon = "ticket", tickets = 25, badge = "badge_popular" },
        new Pack { id = "ticket100", title = "pack_ticket", price = "₺999,99", icon = "ticket", tickets = 100, badge = "badge_best" },
        // ---- special offers, each in its own window (Core/Deals.cs). Coins grow with the farm like every pack's.
        new Pack { id = "deal_harvest", title = "deal_harvest", price = "₺94,99", gems = 400, coins = 200000, boosts = 2, tickets = 3, deal = true },
        // (a step with no price is free: the first and the fourth, with less in them; the last one is paid)
        new Pack { id = "ladder1", title = "deal_ladder", price = "", gems = 2, coins = 2500, deal = true, step = 1 },
        new Pack { id = "ladder2", title = "deal_ladder", price = "₺79,99", gems = 300, coins = 80000, tickets = 2, deal = true, step = 2 },
        new Pack { id = "ladder3", title = "deal_ladder", price = "₺149,99", gems = 600, coins = 150000, tickets = 4, boosts = 1, deal = true, step = 3 },
        new Pack { id = "ladder4", title = "deal_ladder", price = "", gems = 3, tickets = 1, deal = true, step = 4 },
        new Pack { id = "ladder5", title = "deal_ladder", price = "₺149,99", gems = 700, coins = 200000, tickets = 5, goldChests = 1, deal = true, step = 5 },
        new Pack { id = "ladder6", title = "deal_ladder", price = "₺249,99", gems = 1200, coins = 400000, tickets = 8, goldChests = 2, boosts = 3, deal = true, step = 6 },
        new Pack { id = "ladder_all", title = "deal_ladder", price = "₺299,99", deal = true },                                                  // the steps not yet taken, all at once (while no paid one is taken; ₺529,99 before build 42)
        new Pack { id = "king", title = "deal_king", price = "₺47,99", deal = true },                                                          // one draw on the king's board
        new Pack { id = "one6", title = "deal_one6", price = "₺94,99", gems = 300, coins = 150000, tickets = 3, deal = true },
        new Pack { id = "endless0", title = "deal_endless0", price = "₺149,99", deal = true },                                                 // a paid card of the endless harvest
        new Pack { id = "endless1", title = "deal_endless1", price = "₺144,99", deal = true },                                                 // a paid card of the endless offer
        // everything, for good (Core/Paradise.cs); on Google Play only, and only where it is sold (the United States, $99.99)
        new Pack { id = Paradise.Id, title = "pack_paradise", price = "$99.99", icon = "", once = true, paradise = true },
    };

    // ================================================================== new player offer
    /// <summary>For this long after the first start the starter pack is offered at the price of the "starter_offer" pack.</summary>
    public const float OfferHours = 24f;
    public const int OfferFromLevel = 2;            // the offer is first shown once the player has reached this level

    // ================================================================== season pass
    // A season lasts SeasonDays. Every XP earned is also a season point; every SeasonXpPerTier points open a tier.
    // Each tier has a free reward and one for holders of the pass. Rewards are { kind, amount } like the calendar's:
    // 0 coins (x CoinUnit), 1 emeralds, 2 a boost (which Boost), 3 a chest (which ChestKind).
    public const int SeasonDays = 28, SeasonTiers = 50, SeasonXpPerTier = 400;
    /// <summary>How long the FarmPass subscription counts as running after the store last said it is (offline play).</summary>
    public const long PassSubHold = 7L * 86400L;
    /// <summary>The season that was running when the game came out: it is shown as "Season 1" and the count goes on from
    /// there. (Seasons are 28-day stretches of the calendar, counted from 1970; this is the number of the one in October 2026.)</summary>
    public const int SeasonFirst = 740;
    public static int[] SeasonFree(int tier)
    {
        int n = tier + 1;
        if (n == SeasonTiers) return new[] { 3, (int)ChestKind.Gold };
        if (n % 10 == 0) return new[] { 3, (int)ChestKind.Silver };
        if (n % 5 == 0) return new[] { 3, (int)ChestKind.Wood };
        if (n % 4 == 0) return new[] { 1, 1 };
        if (n % 3 == 0) return new[] { 2, (n / 3) % 3 };
        return new[] { 0, 1 + n / 5 };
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
    public static readonly int[] LightCost = { 50000000, 80000000, 110000000, 160000000 };
    public const int LightStageLen = 4;
    public const int EndingGems = 100;

    // ================================================================== piggy bank
    // It saves emeralds: every emerald earned by playing (quests, orders, levels, the wheel, chests, the season, ships...)
    // puts PiggyPerGem more aside. Bought emeralds, the emerald mine and the piggy bank's own pay-out do not count.
    // It is opened with real money (the "piggy" pack) once it holds PiggyMin, and stops filling at PiggyMax.
    // Free emeralds were cut down in build 41 (levels, orders, quests, chests, the wheel, the calendar, the emeralds lying
    // about); PiggyPerGem went up from 3 to 5 so that the piggy bank still fills in one to three weeks.
    public const int PiggyMin = 150, PiggyMax = 500, PiggyPerGem = 5;

    // ================================================================== lucky cards
    // Twenty stages; each shows four cards face down, one of them a bomb (the same one in four chances every time,
    // written in the window). A safe card adds to the pot. After stages 5, 10 and 15 the pot can be taken home (or
    // risked further); clearing stage 20 pays the pot and the big prize. A bomb loses the pot, unless the player goes
    // on for emeralds: 200 the first time in a run, then twice as much each time.
    public const int CardStages = 20, CardCheckEvery = 5, CardCount = 4;
    /// <summary>A run takes a ticket. One comes with a new game; one a day for watching this many videos; chests can hold
    /// one (wood, silver, gold: the chance in percent); and they are sold (the "ticket…" packs).</summary>
    public const int CardStartTickets = 1, CardAdsPerTicket = 3;

    // ================================================================== special offers (Deals)
    public const float DealHarvestHours = 4f;         // (the farm king and the ladder start afresh every day, at midnight)
    public const int DealKingBonusEvery = 4;
    /// <summary>When the game opens, the offers come up one after the other (the next when one is closed), this soon.
    /// After that one offer picked at random comes up every DealRandomEvery seconds of play, and the piggy bank in a
    /// pop-up of its own every DealPiggyEvery seconds (while it can be opened).</summary>
    public const float DealChainFirst = 6f, DealRandomEvery = 240f, DealPiggyEvery = 300f;
    /// <summary>The endless harvest's first cards that are free; after them paid and free ones take turns.</summary>
    public const int DealEndless0Free = 2;
    /// <summary>The endless chains: points a paid / a free card brings, and how many fill the bar.</summary>
    public static readonly int[] DealEndlessPaidPts = { 20, 15 }, DealEndlessFreePts = { 5, 5 }, DealEndlessGoal = { 20, 10 };
    public static readonly int[] ChestTicketChance = { 0, 10, 17 };
    /// <summary>The emeralds under the four cards of a stage, shuffled; 0 is the bomb.</summary>
    public static readonly int[] CardPrizes = { 0, 1, 1, 1 };
    /// <summary>What every card holds in stages 5, 10 and 15 (no bomb there), and in the last one, stage 20.</summary>
    public const int CardTopPrize = 5, CardFinalPrize = 25;
    /// <summary>The big prize for clearing all twenty, on top of the pot.</summary>
    public const int CardGrandGems = 0, CardGrandChests = 2, CardGrandCoins = 300;       // (the 500 emeralds went in build 41: stage 20 pays CardFinalPrize)

    // ================================================================== daily reward, wheel, free emeralds
    /// <summary>Coin prizes grow with the farm so they stay worth having: 50 at the start, +25 for everything bought.</summary>
    public static int CoinUnit(int unlocked) { return Round10(Mathf.Max(50f, 80f * Mathf.Pow(unlocked / 6f, 2.9f))); }
    /// <summary>Coins sold for real money grow with the farm in the same way, so that a pack is worth having at any point:
    /// a pack's coins are multiplied by this (1 for a new farm, about 100 for one with everything).</summary>
    public static float CoinScale(int unlocked) { return Mathf.Max(1f, Mathf.Pow(unlocked / 10f, 2.6f)); }
    /// <summary>The seven-day login calendar. Each day is { kind, amount }: kind 0 coins (amount x CoinUnit), 1 emeralds,
    /// 2 a boost (amount = which Boost), 3 a chest (amount = which ChestKind). A missed day is not punished: the calendar waits.</summary>
    public static readonly int[][] DailyReward =
    {
        new[] { 0, 2 }, new[] { 2, (int)Boost.Coins }, new[] { 1, 3 }, new[] { 3, (int)ChestKind.Wood },
        new[] { 1, 4 }, new[] { 2, (int)Boost.Production }, new[] { 3, (int)ChestKind.Silver },
    };
    public const int MaxAdSpins = 5, MaxFreeGems = 3, FreeGemAmount = 2;
    /// <summary>The sixteen slices of the lucky wheel, clockwise from the top: { kind, amount, weight }. Kinds as the
    /// calendar's (0 coins, amount x CoinUnit; 1 emeralds; 2 a boost, amount = which Boost; 3 a chest, amount = which
    /// ChestKind) and 4 lucky-card tickets. The weight is how likely it is (out of their sum, 100).
    /// On average a turn gives about 1 emerald and 1.3 CoinUnit (the eight-slice wheel before build 48: 1.3 and 1.5),
    /// and now and then a boost, a chest or a ticket; slice 0 is the jackpot.</summary>
    public static readonly int[][] WheelSlices =
    {
        new[] { 1, 25, 1 }, new[] { 0, 2, 11 }, new[] { 1, 1, 10 }, new[] { 0, 3, 9 },
        new[] { 2, (int)Boost.Production, 4 }, new[] { 0, 1, 10 }, new[] { 1, 2, 8 }, new[] { 3, (int)ChestKind.Wood, 4 },
        new[] { 0, 5, 6 }, new[] { 1, 1, 10 }, new[] { 0, 2, 9 }, new[] { 2, (int)Boost.Coins, 4 },
        new[] { 1, 5, 3 }, new[] { 0, 10, 2 }, new[] { 4, 1, 4 }, new[] { 1, 3, 5 },
    };

    // ================================================================== boosts
    /// <summary>How long one boost lasts, by Boost (coins 30 min, production 15 min, workers 20 min). Time only runs while playing.</summary>
    public static readonly float[] BoostSeconds = { 30 * 60f, 15 * 60f, 20 * 60f };
    public const float ProductionBoostMul = 2f, WorkerBoostMul = 2f;       // (the coin boost is IncomeBoostMul)

    // ================================================================== chests
    /// <summary>By ChestKind: { coins from, coins to (in tenths of CoinUnit), emeralds from, emeralds to, chance of a boost in percent, boosts at most }.</summary>
    public static readonly int[][] ChestLoot =
    {
        // (cut to a third in build 42: coins are in tenths of CoinUnit since then)
        new[] { 3, 10, 0, 0, 10, 1 },           // wood
        new[] { 13, 23, 0, 1, 20, 1 },          // silver
        new[] { 33, 53, 1, 2, 33, 2 },          // gold
    };
    public const float FreeChestHours = 4f;     // a wooden chest for watching an ad, this often
    /// <summary>An emerald appears on the farm once in this many seconds (at most one lies about at a time; it was every
    /// 28 to 45 seconds, two at a time, before build 41), and a lucky horseshoe pays this share of the next thing to buy.</summary>
    public static readonly float[] GemPickupEvery = { 150f, 240f };
    public const float HorseshoeShare = 0.05f;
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
    public const float AdGap = 180f;                // seconds of play between two interstitials (every three minutes)
    public const float AdQuietAfterPurchase = 30f;  // no interstitial for this long after the player bought something
    /// <summary>0: interstitials come only at natural breaks. Otherwise one also comes after this much play without any
    /// break, with a 3-second notice first (so that there is one every three minutes of play).</summary>
    public const float AdTimedFallback = 180f;
    public const float AdWarn = 3f;                 // the notice before a timed interstitial
    public const int AdFirstAfter = 4;              // and none until this many things were bought

    // ================================================================== earnings while the game is closed
    public const float OfflineMinSeconds = 120f;        // shorter breaks are not worth a window
    // (how long earnings pile up is the Offline node of the upgrade tree: OfflineHours, three hours at most)
    public const float OfflineShare = 0.1f;             // away, the staff earn this part of what they produce while you play
}
