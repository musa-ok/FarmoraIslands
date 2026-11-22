using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PadSave { public string id; public int paid; }

[Serializable]
public class OrderSave { public int item, count, coins, gems, kind; public long readyAt; }      // count 0 = an empty slot that refills at readyAt (unix seconds)

[Serializable]
public class CrateSave { public int item, count, coins; public bool done; }      // one crate of the ship's cargo

[Serializable]
public class QuestSave { public int stat, target, start; public bool claimed, told; }

[Serializable]
public class SaveData
{
    public int version = Save.Version;
    public int coins = Balance.StartCoins;
    public int gems = Balance.StartGems;
    public int blocks = 0;
    public int piggy = 0;
    public bool ended;                  // the ending has been seen (the girl in the lighthouse is free)
    public int sold = 0;
    public List<string> unlocked = new List<string>();
    public List<PadSave> pads = new List<PadSave>();
    public List<int> workers = new List<int>();
    public List<int> workerLvl = new List<int> { 0, 0, 0, 0, 0 };
    public List<int> store = new List<int>();   // items waiting in the barn storage
    public int storeLvl;
    public List<int> carry = new List<int>();
    public int capLvl, speedLvl, priceLvl;
    public int harvestLvl, carryLvl, prodLvl, offlineLvl;   // the other nodes of the upgrade tree (rodLvl and storeLvl are older fields)
    public List<int> stats = new List<int>();          // lifetime counters, by Stat
    public List<OrderSave> orders = new List<OrderSave>();
    public List<QuestSave> quests = new List<QuestSave>();
    public List<CrateSave> ship = new List<CrateSave>();   // the cargo the ship in the harbour asks for
    public long shipAt;                                 // unix seconds when that ship came in (0 = none yet)
    public bool shipSent;                               // it was filled and has sailed; the next one is on its way
    public int shipTrips;                               // ships sent off full
    public List<int> mineLvl = new List<int>();        // by mine (0 emerald, 1 gold): its level, counting from 0
    public List<int> mineHeld = new List<int>();       // what was already waiting when its clock was last set
    public List<long> mineFrom = new List<long>();     // unix seconds its clock runs from (0 = not started)
    public int questDay = -1; public bool questBonus;
    public List<int> achTier = new List<int>();        // steps already collected, by achievement
    public int beeHives;                                // hives bought for the bee garden's tree
    public List<int> beeCombs = new List<int>();       // honeycombs waiting, by hive
    public List<long> beeNext = new List<long>();      // unix seconds when each hive's next comb is done (0 = the hive is full)
    public List<int> boostOwned = new List<int>();     // boosts waiting to be used, by Boost
    public List<float> boostLeft = new List<float>();  // seconds left of each running boost
    public List<int> chests = new List<int>();         // unopened chests, by ChestKind
    public long freeChestAt;                            // unix seconds when the next ad chest is ready
    public List<int> seen = new List<int>();           // items already in the collection
    public int tutStep, tutBase;                        // tutorial lesson in progress (6 = finished); areas owned when the last lesson began
    public int level = 1, xp;                           // player level and the XP gathered inside it
    public List<int> costumes = new List<int> { 0 };   // unlocked outfits
    public List<int> workerOutfits = new List<int>();  // unlocked worker outfits
    public int costume = 0, workerCostume = -1;
    // lucky cards: the run in progress (stage 0 = none), and today's runs
    public int cardStage, cardBomb, cardRevives, cardUnit, cardAdDay = -1, cardAds;
    public int cardDeal, cardPot;       // the prizes under this stage's four cards (Cards.Deal), and the emeralds gathered in the run
    public int cardTickets = Balance.CardStartTickets;
    // the special offers (Deals): their state, and which came up by themselves when
    public long dHarvestUntil; public int dHarvestDay = -1, dLadderWeek = -1, dLadderStep, dKingRound = -1, dKingTaken, dKingPicks;
    public int dNoAdsDay = -1, dPiggyDay = -1;          // the day the "no ads" and piggy bank offers last came up by themselves
    public bool dOne6Bought; public int dOne6Claimed; public long dOne6At;
    public int dEnd0Step, dEnd0Pts, dEnd1Step, dEnd1Pts;
    public bool dKingFreeUsed;      // (a new game, and a game saved before tickets came, starts with one)
    public bool cardWait, cardLost;
    public int costumeDraws;                            // costume draws since the last legendary one (the next is certain after Balance.CostumePity)
    public int chickens = 1, ducks = 1, cows = 1, geese = 1, salmon = 1, sheep = 1;
    public bool fowlWorker, fishWorker, henWorker, bakeryWorker, sheepWorker;
    public bool beeWorker;                              // the bee garden's keeper (carries the honeycombs to the barn)
    public bool baker;                                  // the bakery's baker (fetches flour from the mill / the barn and puts it in)
    public bool beekeeper;                              // (from older versions: the lavender island's hives are gone)
    public bool noAds;
    public long lastSeen;                               // unix seconds when the game was last running (offline earnings)
    public List<string> packs = new List<string>();     // one-time packs already bought
    public int dailyDay = -1, dailyStreak;
    public int wheelDay = -1, wheelAdDay = -1, wheelAdSpins, freeGemDay = -1, freeGems;
    public int wheatLvl;
    public long firstSeen;                              // unix seconds of the very first start (the new player offer counts from it)
    public bool offerSeen;                              // the offer window has been shown once
    public int prestige;                                // how many times the farm was started over
    public int seasonId = -1, seasonXp, seasonFree, seasonPaid; public bool seasonPass;     // the season it counts for, points, tiers already collected on each track
    public long passSubUntil;   // the FarmPass subscription counts as running until then (unix seconds; the store is asked again at every start)
    public List<int> pets = new List<int>();            // owned pets (0 dog, 1 cat)
    public int pet = -1;                                // the one that is out with the farmer, -1 = none
    public List<int> vehicles = new List<int>();        // owned vehicles
    public int vehicle = -1;                            // the one being ridden, -1 = on foot
    public bool milker;
    public int machineLvl, feedLvl, rodLvl;
    public int silo, bakeryWheat, bakeryCocoa;         // (bakeryWheat and bakeryCocoa are from older versions)
    public int bakeryFlour, bakeryDough;
    public int bakeryEggs, bakeryMilk;                  // (from older versions, when the bakery made cake)
    public int tractorLvl, siloLvl, bakeryLvl, bakeryRecipe;
    public List<int> factoryLvl = new List<int>(), factoryIn = new List<int>();   // per drink factory
    public List<int> cropXp = new List<int>();
    public bool sound = true;           // sound effects
    public bool music = true;
    public bool haptics = true;         // short vibrations
    public bool notify = true, notifyAsked;             // reminders while the game is closed; whether the system was asked for permission
    public bool rated; public int rateAsked;            // the store page was opened; how many of Balance.RateLevels already asked
    public int lang = -1;
    public int gfx = -1;                                // graphics: 0 low, 1 medium, 2 high; -1 = automatic (gfxAuto)
    public int gfxAuto = 2;                             // the automatic level: high at first, lowered by Gfx.Watch if the phone cannot keep up
    public bool gfxPicked;                              // the player chose a level in Settings
    public List<string> promoCodes = new List<string>(); // promo codes already used
    public float px = 3.2f, pz = 2.6f;
}

/// <summary>
/// The player's progress, kept as JSON in PlayerPrefs.
///
/// An update must never wipe it. The rules that keep it that way:
///  - the key below is permanent. Do not rename it to "start clean" after a change;
///  - a new field simply gets its default value when an older save is read, so adding fields needs nothing;
///  - when the MEANING of a saved value changes, raise Version and convert the old value in Migrate();
///  - when something is removed from the game (an island id, a costume, a level), Repair() and World.PruneSave()
///    drop or clamp what no longer exists instead of failing on it.
/// </summary>
public static class Save
{
    const string Key = "farmland_save";
    /// <summary>Keys used by earlier test builds: read once, carried over to Key, then removed.</summary>
    static readonly string[] OldKeys = { "farmland_save_v9" };
    const string BackupKey = "farmland_save_bak", BadKey = "farmland_save_bad";
    /// <summary>2: the piggy bank holds coins (it held emeralds in version 1). 3: player level and XP exist.
    /// 4: the bakery takes flour from the new mill instead of wheat. 5: the six-lesson tutorial exists.
    /// 6: the home island's fields were rearranged (one removed) and the bee garden has one tree with hives.
    /// 7: cotton, chili and the lavender hives are gone, pineapple moved to the old chili island, the animal island
    /// has sheep instead of fields, and earnings while away pile up for three hours at most.
    /// 8: the orange tree is gone. 9: the mines make emeralds and coins on their own (they were a quarry and an ore mine in a test build).
    /// 10: the apple and the cherry tree are gone. 11: the bakery bakes bread only (no cake).
    /// 12: fruit trees are bought one by one (they came with their land before). 13: the blueberry tree is gone.
    /// 14: the piece of land west of the home island (the old peach grove) is gone.
    /// 15: the hen house is bought separately (it came with the animal island before).
    /// 16: the piggy bank saves emeralds and is opened with real money (it held coins and was opened with emeralds).
    /// 17: the dragon fruit tree stands on the tropical island (it stood on the pineapple island).
    /// 18: the watermelon island is the sugar beet island (sugar factory); watermelon and cotton have islands of their own.</summary>
    public const int Version = 18;

    public static SaveData D = new SaveData();
    static bool dirty;
    static float timer;
    public static bool Disabled;

    /// <summary>Makes the per-crop lists long enough for every crop that exists now.</summary>
    static void Fit()
    {
        if (D.cropXp == null) D.cropXp = new List<int>();
        if (D.workerLvl == null) D.workerLvl = new List<int>();
        while (D.cropXp.Count < Balance.Crops.Length) D.cropXp.Add(0);
        while (D.workerLvl.Count < Balance.Crops.Length) D.workerLvl.Add(0);
        if (D.factoryLvl == null) D.factoryLvl = new List<int>();
        if (D.factoryIn == null) D.factoryIn = new List<int>();
        while (D.factoryLvl.Count < Factory.Inputs.Length) D.factoryLvl.Add(0);
        while (D.factoryIn.Count < Factory.Inputs.Length) D.factoryIn.Add(0);
        if (D.stats == null) D.stats = new List<int>();
        while (D.stats.Count < Enum.GetValues(typeof(Stat)).Length) D.stats.Add(0);
        if (D.achTier == null) D.achTier = new List<int>();
        while (D.achTier.Count < Balance.Achievements.Length) D.achTier.Add(0);
        if (D.beeCombs == null) D.beeCombs = new List<int>();
        if (D.beeNext == null) D.beeNext = new List<long>();
        if (D.mineLvl == null) D.mineLvl = new List<int>();
        if (D.mineHeld == null) D.mineHeld = new List<int>();
        if (D.mineFrom == null) D.mineFrom = new List<long>();
        while (D.mineLvl.Count < Balance.MineCost.Length) D.mineLvl.Add(0);
        while (D.mineHeld.Count < Balance.MineCost.Length) D.mineHeld.Add(0);
        while (D.mineFrom.Count < Balance.MineCost.Length) D.mineFrom.Add(0);
        while (D.beeCombs.Count < Balance.BeeHiveCount) D.beeCombs.Add(0);
        while (D.beeNext.Count < Balance.BeeHiveCount) D.beeNext.Add(0);
        if (D.boostOwned == null) D.boostOwned = new List<int>();
        if (D.boostLeft == null) D.boostLeft = new List<float>();
        if (D.chests == null) D.chests = new List<int>();
        if (D.seen == null) D.seen = new List<int>();
        while (D.boostOwned.Count < Balance.BoostSeconds.Length) D.boostOwned.Add(0);
        while (D.boostLeft.Count < Balance.BoostSeconds.Length) D.boostLeft.Add(0f);
        while (D.chests.Count < Balance.ChestLoot.Length) D.chests.Add(0);
    }

    public static void Load()
    {
        D = new SaveData();
        Fit();
        if (Disabled) { D.firstSeen = Offline.Now; return; }
        string json = PlayerPrefs.GetString(Key, "");
        string from = null;
        if (string.IsNullOrEmpty(json))
            foreach (string old in OldKeys)
            {
                json = PlayerPrefs.GetString(old, "");
                if (!string.IsNullOrEmpty(json)) { from = old; break; }
            }
        if (string.IsNullOrEmpty(json)) { D.firstSeen = Offline.Now; return; }     // (a new player starts on the automatic graphics: high)
        bool migrated;
        var d = Parse(json, out migrated);
        if (d == null)
        {
            // unreadable: start fresh, but keep the text so it is not lost for good
            PlayerPrefs.SetString(BadKey, json); PlayerPrefs.Save();
            return;
        }
        D = d;
        Fit();
        if (D.firstSeen <= 0) { D.firstSeen = Offline.Now; dirty = true; }
        // builds 45 and 46 (from 14 November 2026) started new players on low as though they had picked it: they get the automatic choice
        if (D.gfx == 0 && !D.gfxPicked && D.firstSeen >= 1794614400L) { D.gfx = -1; dirty = true; }
        if (migrated || from != null)
        {
            // keep the save as it was before converting, then write it under the permanent key
            // (written directly: Flush would also stamp "last seen" before the offline earnings are worked out)
            PlayerPrefs.SetString(BackupKey, json);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            if (from != null) PlayerPrefs.DeleteKey(from);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Reads a save of any version: converts older ones and repairs whatever no longer fits the game. Null if it cannot be read.</summary>
    public static SaveData Parse(string json, out bool migrated)
    {
        migrated = false;
        SaveData d = null;
        try { d = JsonUtility.FromJson<SaveData>(json); }
        catch (Exception e) { Debug.LogWarning("Save could not be read: " + e.Message); }
        if (d == null) return null;
        if (d.version < Version) { Migrate(d); migrated = true; }
        Repair(d);
        return d;
    }

    /// <summary>One step per version; each runs once, in order, on saves older than it.</summary>
    static void Migrate(SaveData d)
    {
        // 1 -> 2: the piggy bank saved 1 emerald per 100 coins sold; it now saves a quarter of every sale as coins
        if (d.version < 2) d.piggy = d.piggy * 25;
        // 2 -> 3: player levels are new; progress made before they existed counts (what was sold and what was bought)
        if (d.version < 3)
        {
            int xp = d.sold * Balance.XpSell + (d.unlocked != null ? d.unlocked.Count : 0) * Balance.XpNewField;
            d.level = 1;
            while (d.level < Balance.MaxPlayerLevel && xp >= Balance.XpForLevel(d.level)) { xp -= Balance.XpForLevel(d.level); d.level++; }
            d.xp = xp;
        }
        // 3 -> 4: wheat waiting in the bakery becomes flour, and whoever already owns the bakery gets the mill it now needs
        if (d.version < 4)
        {
            d.bakeryFlour += d.bakeryWheat / 3; d.bakeryWheat = 0;
            if (d.unlocked != null && d.unlocked.Contains("bakery") && !d.unlocked.Contains("wheat_f_fac")) d.unlocked.Add("wheat_f_fac");
        }
        // 4 -> 5: the tutorial is new; lessons an existing farm has clearly been through are not taught again
        if (d.version < 5)
        {
            int n = d.unlocked != null ? d.unlocked.Count : 0;
            bool factory = false; if (d.unlocked != null) foreach (string id in d.unlocked) if (id.EndsWith("_fac")) factory = true;
            int step = 0;
            if (d.sold >= Balance.TutorialSell) step = 2;
            if (step == 2 && d.capLvl + d.speedLvl + d.priceLvl + d.rodLvl + d.storeLvl > 0) step = 3;
            if (step == 3 && d.workers != null && d.workers.Count > 0) step = 4;
            if (step == 4 && factory) step = 6;
            d.tutStep = step; d.tutBase = n;
        }
        // 5 -> 6: the field and the piece of land that were removed are paid back; hive trees become hives on the one tree
        if (d.version < 6 && d.unlocked != null)
        {
            if (d.unlocked.Remove("far_f")) d.coins += 400;
            if (d.unlocked.Remove("far")) d.coins += 500;
            int hives = 0;
            for (int i = 0; i < 3; i++) if (d.unlocked.Remove("bee_t" + i)) hives++;
            if (hives > d.beeHives) d.beeHives = hives;
        }
        // 6 -> 7: what was removed is paid back, and the chili island's worker and crop level carry over to pineapple
        if (d.version < 7)
        {
            if (d.unlocked != null)
            {
                if (d.unlocked.Remove("snow_f")) d.coins += 1200;           // the cotton field
                if (d.unlocked.Remove("ceast_f")) d.coins += 2000;          // the old pineapple field
                if (d.unlocked.Remove("ceast")) d.coins += 2500;            // its land is part of the animal island now
            }
            if (d.beekeeper) { d.beekeeper = false; d.coins += 1200; }
            const int cotton = 2, pine = 4, chili = 7;
            if (d.workers != null)
            {
                while (d.workerLvl != null && d.workerLvl.Count <= chili) d.workerLvl.Add(0);
                if (d.workers.Remove(cotton)) d.coins += 2000 + LevelsPaid(2000, d.workerLvl, cotton);
                if (d.workers.Remove(chili))
                {
                    if (d.workers.Contains(pine)) d.coins += 3200 + LevelsPaid(3200, d.workerLvl, pine);    // two workers became one: the cheaper is paid back
                    else d.workers.Add(pine);
                    if (d.workerLvl != null) d.workerLvl[pine] = d.workerLvl[chili];
                }
                if (d.workerLvl != null) { d.workerLvl[cotton] = 0; d.workerLvl[chili] = 0; }
            }
            if (d.cropXp != null && d.cropXp.Count > chili) { d.cropXp[pine] = Mathf.Max(d.cropXp[pine], d.cropXp[chili]); d.cropXp[chili] = 0; }
            // customers who were waiting for something the farm no longer makes leave
            if (d.orders != null)
                foreach (var o in d.orders)
                    if (o != null && (o.item == (int)Item.Cotton || o.item == (int)Item.Chili || o.item == (int)Item.Coconut || o.item == (int)Item.Fig || o.item == (int)Item.Banana || o.item == (int)Item.Honey))
                    { o.count = 0; o.coins = 0; o.gems = 0; o.readyAt = 0; }
            // the offline node went from six levels (2 to 8 hours) to two (1 to 3 hours): levels above the new top are paid back
            for (int l = 2; l < d.offlineLvl; l++) d.coins += Mathf.RoundToInt(900f * Mathf.Pow(1.8f, l) / 10f) * 10;
            d.offlineLvl = Mathf.Min(d.offlineLvl, 2);
        }
        // 7 -> 8: customers who were waiting for oranges leave
        if (d.version < 8 && d.orders != null)
            foreach (var o in d.orders) if (o != null && o.item == (int)Item.Orange) { o.count = 0; o.coins = 0; o.gems = 0; o.readyAt = 0; }
        // 8 -> 9: the cheap quarry and ore mine of the test build are paid back; the new mines cost a great deal more
        if (d.version < 9 && d.unlocked != null)
        {
            if (d.unlocked.Remove("mine_0")) d.coins += 1000;
            if (d.unlocked.Remove("mine_1")) d.coins += 3500;
        }
        // 9 -> 10: customers who were waiting for apples or cherries leave
        if (d.version < 10 && d.orders != null)
            foreach (var o in d.orders) if (o != null && (o.item == (int)Item.Apple || o.item == (int)Item.Cherry)) { o.count = 0; o.coins = 0; o.gems = 0; o.readyAt = 0; }
        // 10 -> 11: no more cake: the eggs and milk waiting in the bakery are paid for at market price, and customers who wanted cake leave
        if (d.version < 11)
        {
            d.coins += Mathf.Max(0, d.bakeryEggs) * Balance.Price[(int)Item.Egg] + Mathf.Max(0, d.bakeryMilk) * Balance.Price[(int)Item.Milk];
            d.bakeryEggs = 0; d.bakeryMilk = 0;
            if (d.orders != null) foreach (var o in d.orders) if (o != null && o.item == (int)Item.Cake) { o.count = 0; o.coins = 0; o.gems = 0; o.readyAt = 0; }
        }
        // 11 -> 12: trees have to be bought now; whoever owns the land a tree came with keeps that tree
        if (d.version < 12 && d.unlocked != null)
        {
            string[] lands = { "grove", "lav", "fowl", "grape", "melon", "chili" };
            Item[] fruit = { Item.Peach, Item.Plum, Item.Pear, Item.Pomegranate, Item.Lemon, Item.DragonFruit };
            for (int i = 0; i < lands.Length; i++)
                if (d.unlocked.Contains(lands[i]) && !d.unlocked.Contains("tree_" + (int)fruit[i])) d.unlocked.Add("tree_" + (int)fruit[i]);
        }
        // 12 -> 13: customers who were waiting for blueberries leave
        if (d.version < 13 && d.orders != null)
            foreach (var o in d.orders) if (o != null && o.item == (int)Item.Blueberry) { o.count = 0; o.coins = 0; o.gems = 0; o.readyAt = 0; }
        // 13 -> 14: the old grove is paid back
        if (d.version < 14 && d.unlocked != null && d.unlocked.Remove("grove")) d.coins += 600;
        // 14 -> 15: whoever owns the animal island keeps the hen house that came with it
        if (d.version < 15 && d.unlocked != null && d.unlocked.Contains("bridge2") && !d.unlocked.Contains("hens")) d.unlocked.Add("hens");
        // 15 -> 16: the piggy bank saves emeralds and is opened with real money; the coins it held are handed over
        if (d.version < 16) { d.coins += Mathf.Max(0, d.piggy); d.piggy = 0; }
        // 16 -> 17: the dragon fruit tree moved from the pineapple island to the new tropical island; whoever had bought it gets its price back
        if (d.version < 17 && d.unlocked != null && d.unlocked.Remove("tree_" + (int)Item.DragonFruit)) d.coins += 2000;
        // 17 -> 18: the watermelon island grows sugar beet and makes sugar now (watermelons and their juice moved to a new
        // island). Whoever worked that island goes on doing so: the worker, his levels, the crop's level and the factory's
        // level and stock pass from watermelon (crop 5, factory 1) to sugar beet (crop 9, factory 5). Open orders for melon juice end.
        if (d.version < 18)
        {
            const int melon = 5, beet = 9, melonFac = 1, sugarFac = 5;
            if (d.workerLvl == null) d.workerLvl = new List<int>(); if (d.cropXp == null) d.cropXp = new List<int>();
            if (d.factoryLvl == null) d.factoryLvl = new List<int>(); if (d.factoryIn == null) d.factoryIn = new List<int>();
            while (d.workerLvl.Count <= beet) d.workerLvl.Add(0);
            while (d.cropXp.Count <= beet) d.cropXp.Add(0);
            while (d.factoryLvl.Count <= sugarFac) d.factoryLvl.Add(0);
            while (d.factoryIn.Count <= sugarFac) d.factoryIn.Add(0);
            if (d.workers != null && d.workers.Remove(melon) && !d.workers.Contains(beet)) d.workers.Add(beet);
            d.workerLvl[beet] = d.workerLvl[melon]; d.workerLvl[melon] = 0;
            d.cropXp[beet] = d.cropXp[melon];
            d.factoryLvl[sugarFac] = d.factoryLvl[melonFac]; d.factoryLvl[melonFac] = 0;
            d.factoryIn[sugarFac] = d.factoryIn[melonFac]; d.factoryIn[melonFac] = 0;
            if (d.orders != null)
                foreach (var o in d.orders) if (o != null && (o.item == (int)Item.MelonJuice || o.item == (int)Item.Watermelon)) { o.count = 0; o.coins = 0; o.gems = 0; o.readyAt = 0; }
        }
        d.version = Version;
    }

    /// <summary>What a worker's levels cost at the hire price he had (the formula of Balance.WorkerUpgradeCost).</summary>
    static int LevelsPaid(int hireCost, List<int> levels, int crop)
    {
        int sum = 0, lvl = levels != null && crop < levels.Count ? levels[crop] : 0;
        for (int l = 0; l < lvl; l++) sum += Mathf.RoundToInt(hireCost * 0.8f * (l + 1) / 10f) * 10;
        return sum;
    }

    static List<int> Valid(List<int> list, int count)
    {
        var r = new List<int>();
        if (list != null) foreach (int v in list) if (v >= 0 && v < count && !r.Contains(v)) r.Add(v);
        return r;
    }

    /// <summary>Brings every value back inside what the game has now, so an old or damaged save cannot break it.</summary>
    static void Repair(SaveData d)
    {
        if (d.unlocked == null) d.unlocked = new List<string>();
        if (d.pads == null) d.pads = new List<PadSave>();
        if (d.packs == null) d.packs = new List<string>();
        if (d.promoCodes == null) d.promoCodes = new List<string>();
        if (d.cropXp == null) d.cropXp = new List<int>();
        if (d.workerLvl == null) d.workerLvl = new List<int>();
        if (d.factoryLvl == null) d.factoryLvl = new List<int>();
        if (d.factoryIn == null) d.factoryIn = new List<int>();
        if (d.store == null) d.store = new List<int>();
        if (d.carry == null) d.carry = new List<int>();
        if (d.beeCombs == null) d.beeCombs = new List<int>();
        if (d.beeNext == null) d.beeNext = new List<long>();
        d.beeHives = Mathf.Clamp(d.beeHives, 0, Balance.BeeHiveCount);
        for (int i = 0; i < d.beeCombs.Count; i++) d.beeCombs[i] = Mathf.Clamp(d.beeCombs[i], 0, Balance.HoneycombRack);
        for (int i = 0; i < d.beeNext.Count; i++) d.beeNext[i] = System.Math.Max(0, d.beeNext[i]);
        if (d.boostOwned == null) d.boostOwned = new List<int>();
        if (d.boostLeft == null) d.boostLeft = new List<float>();
        if (d.chests == null) d.chests = new List<int>();
        if (d.seen == null) d.seen = new List<int>();
        for (int i = 0; i < d.boostOwned.Count; i++) d.boostOwned[i] = Mathf.Max(0, d.boostOwned[i]);
        for (int i = 0; i < d.boostLeft.Count; i++) d.boostLeft[i] = Mathf.Clamp(d.boostLeft[i], 0f, 24 * 3600f);
        for (int i = 0; i < d.chests.Count; i++) d.chests[i] = Mathf.Max(0, d.chests[i]);
        d.seen.RemoveAll(v => v < 0 || v >= Balance.ItemCount);
        if (d.stats == null) d.stats = new List<int>();
        if (d.orders == null) d.orders = new List<OrderSave>();
        if (d.quests == null) d.quests = new List<QuestSave>();
        if (d.achTier == null) d.achTier = new List<int>();
        if (d.ship == null) d.ship = new List<CrateSave>();
        d.ship.RemoveAll(c => c == null || c.item < 0 || c.item >= Balance.ItemCount || c.count <= 0);
        if (d.ship.Count > Balance.ShipCrates) d.ship.RemoveRange(Balance.ShipCrates, d.ship.Count - Balance.ShipCrates);
        d.shipAt = System.Math.Max(0, d.shipAt);
        if (d.mineLvl != null) for (int i = 0; i < d.mineLvl.Count; i++) d.mineLvl[i] = Mathf.Clamp(d.mineLvl[i], 0, Balance.MineLevels - 1);
        if (d.mineHeld != null) for (int i = 0; i < d.mineHeld.Count; i++) d.mineHeld[i] = Mathf.Max(0, d.mineHeld[i]);
        if (d.mineFrom != null) for (int i = 0; i < d.mineFrom.Count; i++) d.mineFrom[i] = System.Math.Max(0, d.mineFrom[i]);
        int statCount = Enum.GetValues(typeof(Stat)).Length;
        d.orders.RemoveAll(o => o == null || o.item < 0 || o.item >= Balance.ItemCount || o.count < 0);
        if (d.orders.Count > Balance.OrderSlots) d.orders.RemoveRange(Balance.OrderSlots, d.orders.Count - Balance.OrderSlots);
        d.quests.RemoveAll(q => q == null || q.stat < 0 || q.stat >= statCount || q.target <= 0);
        for (int i = 0; i < d.stats.Count; i++) d.stats[i] = Mathf.Max(0, d.stats[i]);
        for (int i = 0; i < d.achTier.Count; i++) d.achTier[i] = Mathf.Clamp(d.achTier[i], 0, Balance.AchievementGems.Length);
        d.store.RemoveAll(v => v < 0 || v >= Balance.ItemCount);
        d.carry.RemoveAll(v => v < 0 || v >= Balance.ItemCount);

        d.coins = Mathf.Max(0, d.coins); d.gems = Mathf.Max(0, d.gems);
        d.bakeryFlour = Mathf.Clamp(d.bakeryFlour, 0, Balance.BakeryFlourCap(Balance.FactoryMaxLevel)); d.bakeryDough = Mathf.Clamp(d.bakeryDough, 0, Balance.DoughCap);
        d.piggy = Mathf.Clamp(d.piggy, 0, Store.PiggyMax);
        d.capLvl = Mathf.Clamp(d.capLvl, 0, Balance.Upgrade(Up.Bag).max); d.speedLvl = Mathf.Clamp(d.speedLvl, 0, Balance.Upgrade(Up.Speed).max);
        d.priceLvl = Mathf.Clamp(d.priceLvl, 0, Balance.Upgrade(Up.Income).max); d.rodLvl = Mathf.Clamp(d.rodLvl, 0, Balance.Upgrade(Up.Rod).max);
        d.harvestLvl = Mathf.Clamp(d.harvestLvl, 0, Balance.Upgrade(Up.Harvest).max); d.carryLvl = Mathf.Clamp(d.carryLvl, 0, Balance.Upgrade(Up.Carry).max);
        d.prodLvl = Mathf.Clamp(d.prodLvl, 0, Balance.Upgrade(Up.Production).max); d.offlineLvl = Mathf.Clamp(d.offlineLvl, 0, Balance.Upgrade(Up.Offline).max);
        d.tutStep = Mathf.Clamp(d.tutStep, 0, Tutorial.Steps);
        d.level = Mathf.Clamp(d.level, 1, Balance.MaxPlayerLevel); d.xp = Mathf.Max(0, d.xp);
        d.prestige = Mathf.Clamp(d.prestige, 0, Balance.PrestigeMax);
        d.seasonXp = Mathf.Max(0, d.seasonXp); d.seasonFree = Mathf.Clamp(d.seasonFree, 0, Balance.SeasonTiers); d.seasonPaid = Mathf.Clamp(d.seasonPaid, 0, Balance.SeasonTiers);
        d.firstSeen = System.Math.Max(0, d.firstSeen);
        d.rateAsked = Mathf.Clamp(d.rateAsked, 0, Balance.RateLevels.Length);
        d.storeLvl = Mathf.Clamp(d.storeLvl, 0, Barn.MaxStoreLvl);
        for (int i = 0; i < d.workerLvl.Count; i++) d.workerLvl[i] = Mathf.Clamp(d.workerLvl[i], 0, Barn.MaxWorkerLvl);
        for (int i = 0; i < d.factoryLvl.Count; i++) d.factoryLvl[i] = Mathf.Clamp(d.factoryLvl[i], 0, Factory.MaxLvl);
        d.workers = Valid(d.workers, Balance.Crops.Length);
        d.chickens = Mathf.Clamp(d.chickens, 1, Balance.PenMax[0]); d.ducks = Mathf.Clamp(d.ducks, 1, Balance.PenMax[1]); d.geese = Mathf.Clamp(d.geese, 1, Balance.PenMax[2]); d.sheep = Mathf.Clamp(d.sheep, 1, Balance.PenMax[Balance.Sheep]);
        d.cows = Mathf.Clamp(d.cows, 1, CowPen.MaxCows); d.salmon = Mathf.Clamp(d.salmon, 1, Farm.MaxSalmon);
        d.machineLvl = Mathf.Clamp(d.machineLvl, 0, CowPen.MaxMachine); d.feedLvl = Mathf.Clamp(d.feedLvl, 0, Pen.MaxFeed);
        d.wheatLvl = Mathf.Clamp(d.wheatLvl, 0, WheatField.MaxLvl); d.tractorLvl = Mathf.Clamp(d.tractorLvl, 0, Tractor.MaxLvl);
        d.siloLvl = Mathf.Clamp(d.siloLvl, 0, Silo.MaxLvl); d.bakeryLvl = Mathf.Clamp(d.bakeryLvl, 0, Bakery.MaxLvl);

        d.costumes = Valid(d.costumes, Character.Costumes.Length);
        if (!d.costumes.Contains(0)) d.costumes.Insert(0, 0);
        if (!d.costumes.Contains(d.costume)) d.costume = 0;
        d.workerOutfits = Valid(d.workerOutfits, Character.WorkerOutfits.Length);
        if (!d.workerOutfits.Contains(d.workerCostume)) d.workerCostume = -1;
        d.pets = Valid(d.pets, Balance.PetCost.Length);
        if (!d.pets.Contains(d.pet)) d.pet = -1;
        d.vehicles = Valid(d.vehicles, Balance.VehicleCost.Length);
        if (!d.vehicles.Contains(d.vehicle)) d.vehicle = -1;
    }

    public static void Dirty() { dirty = true; }

    public static void Tick(float dt)
    {
        timer += dt;
        if ((dirty && timer > 3f) || timer > 30f) Flush();      // written at least every half minute so "last seen" stays fresh
    }

    public static void Flush()
    {
        timer = 0; dirty = false;
        if (Disabled) return;
        Offline.Stamp();
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
        PlayerPrefs.Save();
    }

    /// <summary>Puts a whole new save in place and writes it (rebirth).</summary>
    public static void Replace(SaveData d)
    {
        D = d;
        Fit();
        dirty = false; timer = 0;
        if (Disabled) return;
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
        PlayerPrefs.Save();
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        D = new SaveData();
        Fit();
    }

    public static int PadPaid(string id)
    {
        for (int i = 0; i < D.pads.Count; i++) if (D.pads[i].id == id) return D.pads[i].paid;
        return 0;
    }

    public static void SetPadPaid(string id, int paid)
    {
        for (int i = 0; i < D.pads.Count; i++) if (D.pads[i].id == id) { D.pads[i].paid = paid; dirty = true; return; }
        D.pads.Add(new PadSave { id = id, paid = paid });
        dirty = true;
    }
}
