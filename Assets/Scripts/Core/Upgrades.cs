using UnityEngine;

/// <summary>
/// The upgrade tree. The nodes and their costs are data (Balance.Upgrades); this class knows where each node's level
/// is saved, when a node may be bought and what one more level gives. Buying announces GameEvents.UpgradeBought,
/// and whatever is affected (the barn's shape, the nests, the HUD) reacts to that.
/// </summary>
public static class Upgrades
{
    public static int Level(Up u)
    {
        var d = Save.D;
        switch (u)
        {
            case Up.Bag: return d.capLvl;
            case Up.Speed: return d.speedLvl;
            case Up.Rod: return d.rodLvl;
            case Up.Harvest: return d.harvestLvl;
            case Up.Carry: return d.carryLvl;
            case Up.Production: return d.prodLvl;
            case Up.Income: return d.priceLvl;
            case Up.Storage: return d.storeLvl;
            default: return d.offlineLvl;
        }
    }

    static void Set(Up u, int v)
    {
        var d = Save.D;
        switch (u)
        {
            case Up.Bag: d.capLvl = v; break;
            case Up.Speed: d.speedLvl = v; break;
            case Up.Rod: d.rodLvl = v; break;
            case Up.Harvest: d.harvestLvl = v; break;
            case Up.Carry: d.carryLvl = v; break;
            case Up.Production: d.prodLvl = v; break;
            case Up.Income: d.priceLvl = v; break;
            case Up.Storage: d.storeLvl = v; break;
            default: d.offlineLvl = v; break;
        }
    }

    public static int Max(Up u) { return Balance.Upgrade(u).max; }
    public static bool Maxed(Up u) { return Level(u) >= Max(u); }
    public static int Cost(Up u) { return Balance.UpgradeCost(u, Level(u)); }

    /// <summary>Why the node cannot be bought yet, as text for the player; null when it is open.</summary>
    public static string Locked(Up u)
    {
        var def = Balance.Upgrade(u);
        if (Save.D.level < def.unlockLevel) return string.Format(Loc.T("needs_level"), def.unlockLevel);
        var w = Game.I != null ? Game.I.world : null;
        if (w == null) return null;
        if (u == Up.Storage && w.barn == null) return Loc.T("needs_barn");
        if (u == Up.Rod && w.fishing == null) return Loc.T("needs_lake");
        if ((u == Up.Harvest || u == Up.Carry) && w.barn == null) return Loc.T("needs_barn");       // nobody to speed up before the barn
        return null;
    }

    /// <summary>Pays for one more level. False if it is maxed, locked or too expensive.</summary>
    public static bool Buy(Up u)
    {
        if (Maxed(u) || Locked(u) != null || !Game.I.Spend(Cur.Coin, Cost(u))) return false;
        Set(u, Level(u) + 1);
        Save.Dirty();
        GameEvents.Upgrade(u, Level(u));
        return true;
    }

    /// <summary>What the node gives at a level, as short text: "30", "+14%", "3 sa".</summary>
    public static string Effect(Up u, int lvl)
    {
        switch (u)
        {
            case Up.Bag: return Balance.BagCap(lvl).ToString();
            case Up.Speed: return "+" + Mathf.RoundToInt(lvl * Balance.WalkSpeedPerLevel * 100f) + "%";
            case Up.Rod: return Loc.T("lvl") + (lvl + 1);
            case Up.Harvest: return "+" + Mathf.RoundToInt(lvl * Balance.HarvestSpeedPerLevel * 100f) + "%";
            case Up.Carry: return "+" + lvl * Balance.CarryPerLevel;
            case Up.Production: return "+" + Mathf.RoundToInt(lvl * Balance.ProductionPerLevel * 100f) + "%";
            case Up.Income: return "+" + Mathf.RoundToInt(lvl * Balance.PricePerIncomeLevel * 100f) + "%";
            case Up.Storage: return Barn.CapAt(lvl).ToString();
            default: return Balance.OfflineHours(lvl) + " " + Loc.T("hour_s");
        }
    }
}
