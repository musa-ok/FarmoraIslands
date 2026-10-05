using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PadSave { public string id; public int paid; }

[Serializable]
public class SaveData
{
    public int version = Save.Version;
    public int coins = Balance.StartCoins;
    public int gems = Balance.StartGems;
    public int blocks = 0;
    public int piggy = 0;
    public int sold = 0;
    public List<string> unlocked = new List<string>();
    public List<PadSave> pads = new List<PadSave>();
    public List<int> workers = new List<int>();
    public List<int> workerLvl = new List<int> { 0, 0, 0, 0, 0 };
    public List<int> store = new List<int>();   // items waiting in the barn storage
    public int storeLvl;
    public List<int> carry = new List<int>();
    public int capLvl, speedLvl, priceLvl;
    public List<int> costumes = new List<int> { 0 };   // unlocked outfits
    public List<int> workerOutfits = new List<int>();  // unlocked worker outfits
    public int costume = 0, workerCostume = -1;
    public int chickens = 1, ducks = 1, cows = 1, geese = 1, salmon = 1;
    public bool fowlWorker, fishWorker, beekeeper, henWorker, bakeryWorker;
    public bool noAds;
    public long lastSeen;                               // unix seconds when the game was last running (offline earnings)
    public List<string> packs = new List<string>();     // one-time packs already bought
    public int dailyDay = -1, dailyStreak;
    public int wheelDay = -1, wheelAdDay = -1, wheelAdSpins, freeGemDay = -1, freeGems;
    public int wheatLvl;
    public List<int> vehicles = new List<int>();        // owned vehicles
    public int vehicle = -1;                            // the one being ridden, -1 = on foot
    public bool milker;
    public int machineLvl, feedLvl, rodLvl;
    public int silo, bakeryWheat, bakeryCocoa;
    public int tractorLvl, siloLvl, bakeryLvl, bakeryRecipe;
    public List<int> factoryLvl = new List<int>(), factoryIn = new List<int>();   // per drink factory
    public List<int> cropXp = new List<int>();
    public bool sound = true;
    public int lang = -1;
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
    /// <summary>2: the piggy bank holds coins (it held emeralds in version 1).</summary>
    public const int Version = 2;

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
    }

    public static void Load()
    {
        D = new SaveData();
        Fit();
        if (Disabled) return;
        string json = PlayerPrefs.GetString(Key, "");
        string from = null;
        if (string.IsNullOrEmpty(json))
            foreach (string old in OldKeys)
            {
                json = PlayerPrefs.GetString(old, "");
                if (!string.IsNullOrEmpty(json)) { from = old; break; }
            }
        if (string.IsNullOrEmpty(json)) return;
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
        d.version = Version;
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
        if (d.cropXp == null) d.cropXp = new List<int>();
        if (d.workerLvl == null) d.workerLvl = new List<int>();
        if (d.factoryLvl == null) d.factoryLvl = new List<int>();
        if (d.factoryIn == null) d.factoryIn = new List<int>();
        if (d.store == null) d.store = new List<int>();
        if (d.carry == null) d.carry = new List<int>();
        d.store.RemoveAll(v => v < 0 || v >= Balance.ItemCount);
        d.carry.RemoveAll(v => v < 0 || v >= Balance.ItemCount);

        d.coins = Mathf.Max(0, d.coins); d.gems = Mathf.Max(0, d.gems);
        d.piggy = Mathf.Clamp(d.piggy, 0, Store.PiggyMax);
        d.capLvl = Mathf.Clamp(d.capLvl, 0, Balance.UpgradeMax[0]); d.speedLvl = Mathf.Clamp(d.speedLvl, 0, Balance.UpgradeMax[1]);
        d.priceLvl = Mathf.Clamp(d.priceLvl, 0, Balance.UpgradeMax[2]); d.rodLvl = Mathf.Clamp(d.rodLvl, 0, Balance.UpgradeMax[3]);
        d.storeLvl = Mathf.Clamp(d.storeLvl, 0, Barn.MaxStoreLvl);
        for (int i = 0; i < d.workerLvl.Count; i++) d.workerLvl[i] = Mathf.Clamp(d.workerLvl[i], 0, Barn.MaxWorkerLvl);
        for (int i = 0; i < d.factoryLvl.Count; i++) d.factoryLvl[i] = Mathf.Clamp(d.factoryLvl[i], 0, Factory.MaxLvl);
        d.workers = Valid(d.workers, Balance.Crops.Length);
        d.chickens = Mathf.Clamp(d.chickens, 1, Balance.PenMax[0]); d.ducks = Mathf.Clamp(d.ducks, 1, Balance.PenMax[1]); d.geese = Mathf.Clamp(d.geese, 1, Balance.PenMax[2]);
        d.cows = Mathf.Clamp(d.cows, 1, CowPen.MaxCows); d.salmon = Mathf.Clamp(d.salmon, 1, Farm.MaxSalmon);
        d.machineLvl = Mathf.Clamp(d.machineLvl, 0, CowPen.MaxMachine); d.feedLvl = Mathf.Clamp(d.feedLvl, 0, Pen.MaxFeed);
        d.wheatLvl = Mathf.Clamp(d.wheatLvl, 0, WheatField.MaxLvl); d.tractorLvl = Mathf.Clamp(d.tractorLvl, 0, Tractor.MaxLvl);
        d.siloLvl = Mathf.Clamp(d.siloLvl, 0, Silo.MaxLvl); d.bakeryLvl = Mathf.Clamp(d.bakeryLvl, 0, Bakery.MaxLvl);

        d.costumes = Valid(d.costumes, Character.Costumes.Length);
        if (!d.costumes.Contains(0)) d.costumes.Insert(0, 0);
        if (!d.costumes.Contains(d.costume)) d.costume = 0;
        d.workerOutfits = Valid(d.workerOutfits, Character.WorkerOutfits.Length);
        if (!d.workerOutfits.Contains(d.workerCostume)) d.workerCostume = -1;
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
