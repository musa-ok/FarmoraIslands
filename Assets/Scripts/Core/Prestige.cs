using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rebirth: from Balance.PrestigeLevel on the farm can be started over. Coins, land, staff, animals and upgrades go;
/// emeralds, pets, costumes, vehicles, the collection, achievements and everything bought with real money stay.
/// In return everything sells for Balance.PrestigeBonus more per rebirth, for good, and a few emeralds are paid.
/// </summary>
public static class Prestige
{
    public static int Count => Save.D.prestige;
    public static bool Maxed => Count >= Balance.PrestigeMax;
    public static bool CanDo => !Maxed && Save.D.level >= Balance.PrestigeLevel;
    /// <summary>What the rebirths so far add to every sale (0.2 = +20%).</summary>
    public static float Bonus => Balance.PrestigeBonus * Count;
    public static float PriceMul => 1f + Bonus;

    /// <summary>The save a rebirth leaves behind: a new farm that keeps what is listed above.</summary>
    public static SaveData After(SaveData old)
    {
        var d = new SaveData();
        d.prestige = old.prestige + 1;
        d.gems = old.gems + Balance.PrestigeGems;
        d.costumes = new List<int>(old.costumes); d.costume = old.costume;
        d.workerOutfits = new List<int>(old.workerOutfits); d.workerCostume = old.workerCostume;
        d.vehicles = new List<int>(old.vehicles); d.vehicle = old.vehicle;
        d.pets = new List<int>(old.pets); d.pet = old.pet;
        d.seen = new List<int>(old.seen); d.achTier = new List<int>(old.achTier); d.stats = new List<int>(old.stats);
        d.chests = new List<int>(old.chests); d.boostOwned = new List<int>(old.boostOwned);
        d.noAds = old.noAds; d.packs = new List<string>(old.packs);
        d.sound = old.sound; d.music = old.music; d.haptics = old.haptics; d.notify = old.notify; d.notifyAsked = old.notifyAsked; d.lang = old.lang;
        d.rated = old.rated; d.rateAsked = old.rateAsked;
        d.firstSeen = old.firstSeen; d.offerSeen = old.offerSeen;
        d.seasonId = old.seasonId; d.seasonXp = old.seasonXp; d.seasonFree = old.seasonFree; d.seasonPaid = old.seasonPaid; d.seasonPass = old.seasonPass; d.passSubUntil = old.passSubUntil;
        d.dailyDay = old.dailyDay; d.dailyStreak = old.dailyStreak; d.wheelDay = old.wheelDay; d.wheelAdDay = old.wheelAdDay; d.wheelAdSpins = old.wheelAdSpins; d.freeGemDay = old.freeGemDay; d.freeGems = old.freeGems;
        d.freeChestAt = old.freeChestAt;
        d.tutStep = Tutorial.Steps;             // the lessons are not taught twice
        d.lastSeen = Offline.Now;
        return d;
    }

    /// <summary>Starts the farm over. False if it is not allowed yet.</summary>
    public static bool Do()
    {
        if (!CanDo) return false;
        Save.Replace(After(Save.D));
        Game.I.Restart();
        return true;
    }
}
