using System;

/// <summary>
/// The game's notice board. A system that does something announces it here and never needs to know who cares;
/// whoever cares (the HUD, the ads, the piggy bank, and later quests, achievements, XP and analytics) subscribes.
/// That keeps the world code free of references to the UI and to each other.
///
/// Rules: raise through the methods below, never invoke an event directly; subscribe in the listener's own
/// start-up; listeners must not assume the order in which they are called.
/// </summary>
public static class GameEvents
{
    // ---------------------------------------------------------------- things that happened
    /// <summary>An item was sold at a market for this many coins.</summary>
    public static event Action<Item, int> ItemSold;
    /// <summary>Crops were cut on a field: which crop, how many, and whether the player (true) or a worker (false) did it.</summary>
    public static event Action<Item, int, bool> CropHarvested;
    /// <summary>An animal, a hive, a factory or the oven made one item.</summary>
    public static event Action<Item> ItemProduced;
    public static event Action<Item> FishCaught;
    /// <summary>A fruit tree was shaken empty: which fruit and how many.</summary>
    public static event Action<Item, int> TreeHarvested;
    /// <summary>Something on the map was bought: its id, and whether it added new land.</summary>
    public static event Action<string, bool> Unlocked;
    /// <summary>A crop reached a new level through harvesting (level counts from 0).</summary>
    public static event Action<Item, int> CropLevelUp;
    /// <summary>A node of the upgrade tree was bought, and its new level.</summary>
    public static event Action<Up, int> UpgradeBought;
    /// <summary>Something was paid for at a building's panel: "upgrade", "hire" or "buy", and its name as shown.</summary>
    public static event Action<string, string> Purchased;
    /// <summary>A customer order was delivered: what, how many, and the coins paid.</summary>
    public static event Action<Item, int, int> OrderDone;
    /// <summary>One of the lifetime counters went up.</summary>
    public static event Action<Stat> StatChanged;
    /// <summary>A quest ("quest") or an achievement step ("achievement") can be collected now; the text names it.</summary>
    public static event Action<string, string> GoalReady;
    /// <summary>A lesson of the tutorial was finished; the number is the lesson that is active now (6 = all done).</summary>
    public static event Action<int> TutorialStep;
    /// <summary>A boost started or ran out.</summary>
    public static event Action<Boost> BoostChanged;
    /// <summary>Something was seen for the first time and entered the collection.</summary>
    public static event Action<Item> Discovered;
    /// <summary>The player gained this much XP.</summary>
    public static event Action<int> XpGained;
    /// <summary>The player reached this level.</summary>
    public static event Action<int> LevelUp;
    /// <summary>Coins or emeralds went up (positive) or down (negative).</summary>
    public static event Action<int> CoinsChanged, GemsChanged;
    public static event Action PiggyChanged;
    /// <summary>An island gave its key: how many there are now, of how many.</summary>
    public static event Action<int, int> KeysChanged;
    /// <summary>A rewarded ad was watched to the end, for this placement.</summary>
    public static event Action<string> AdRewarded;
    /// <summary>An interstitial was shown, at this placement.</summary>
    public static event Action<string> AdShown;
    /// <summary>A real-money pack was granted.</summary>
    public static event Action<string> PackBought;

    // ---------------------------------------------------------------- requests to the UI
    /// <summary>Show a short message on screen.</summary>
    public static event Action<string> ToastRequested;
    /// <summary>
    /// The player stepped into (true) or out of (false) the ring of a building. The UI answers whether it handled it;
    /// when another window is in the way it answers false and the building asks again.
    /// </summary>
    public static Func<object, bool, bool> PanelHandler;

    public static void Keys(int have, int total) { if (KeysChanged != null) KeysChanged(have, total); }
    public static void Sold(Item it, int coins) { if (ItemSold != null) ItemSold(it, coins); }
    public static void Harvested(Item crop, int count, bool byPlayer) { if (CropHarvested != null) CropHarvested(crop, count, byPlayer); }
    public static void Produced(Item it) { if (ItemProduced != null) ItemProduced(it); }
    public static void Fished(Item it) { if (FishCaught != null) FishCaught(it); }
    public static void TreeDone(Item fruit, int count) { if (TreeHarvested != null) TreeHarvested(fruit, count); }
    public static void Unlock(string id, bool newLand) { if (Unlocked != null) Unlocked(id, newLand); }
    public static void CropLevel(Item crop, int level) { if (CropLevelUp != null) CropLevelUp(crop, level); }
    public static void Upgrade(Up node, int level) { if (UpgradeBought != null) UpgradeBought(node, level); }
    public static void Purchase(string kind, string what) { if (Purchased != null) Purchased(kind, what); }
    public static void Order(Item it, int count, int coins) { if (OrderDone != null) OrderDone(it, count, coins); }
    public static void StatUp(Stat s) { if (StatChanged != null) StatChanged(s); }
    public static void Goal(string kind, string text) { if (GoalReady != null) GoalReady(kind, text); }
    public static void Tutorial(int step) { if (TutorialStep != null) TutorialStep(step); }
    public static void BoostChange(Boost b) { if (BoostChanged != null) BoostChanged(b); }
    public static void Discover(Item it) { if (Discovered != null) Discovered(it); }
    public static void Xp(int amount) { if (XpGained != null) XpGained(amount); }
    public static void Level(int level) { if (LevelUp != null) LevelUp(level); }
    public static void Coins(int delta) { if (CoinsChanged != null) CoinsChanged(delta); }
    public static void Gems(int delta) { if (GemsChanged != null) GemsChanged(delta); }
    public static void Piggy() { if (PiggyChanged != null) PiggyChanged(); }
    public static void Ad(string placement) { if (AdShown != null) AdShown(placement); }
    public static void AdWatched(string placement) { if (AdRewarded != null) AdRewarded(placement); }
    public static void Pack(string id) { if (PackBought != null) PackBought(id); }
    public static void Toast(string text) { if (ToastRequested != null) ToastRequested(text); }
    public static bool Panel(object owner, bool inside) { return PanelHandler == null || PanelHandler(owner, inside); }

    /// <summary>Drops every listener; called when the game (re)starts so nothing from the previous run lingers.</summary>
    public static void Clear()
    {
        ItemSold = null; CropHarvested = null; ItemProduced = null; FishCaught = null; TreeHarvested = null;
        Unlocked = null; CropLevelUp = null; UpgradeBought = null; CoinsChanged = null; GemsChanged = null;
        Purchased = null; XpGained = null; LevelUp = null; OrderDone = null; StatChanged = null; GoalReady = null; TutorialStep = null; BoostChanged = null; Discovered = null; AdShown = null;
        KeysChanged = null;
        PiggyChanged = null; AdRewarded = null; PackBought = null; ToastRequested = null; PanelHandler = null;
    }
}
