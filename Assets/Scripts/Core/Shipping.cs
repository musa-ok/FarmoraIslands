using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The harbour's ship. A ship comes in every Balance.ShipHours with a cargo list of Balance.ShipCrates crates, each
/// asking for a number of one thing the farm can make. A crate is filled in one go from the backpack and the barn
/// storage; nothing is paid for it yet. When every crate is aboard the ship is sent off, and that is when the reward
/// comes: the crates' worth, a bonus, emeralds and a chest. Whether it sailed or not, the next ship arrives when the
/// three hours are over (a ship that leaves half loaded pays for what is aboard, without the bonus).
/// The time is real time, so ships also come and go while the game is closed.
/// </summary>
public static class Shipping
{
    public static List<CrateSave> Crates => Save.D.ship;
    public static long Period => (long)(Balance.ShipHours * 3600f);
    public static bool Unlocked => Game.I != null && Game.I.world != null && Game.I.world.harbor != null;
    /// <summary>A ship is at the pier, waiting for cargo.</summary>
    public static bool Docked => Unlocked && Save.D.shipAt > 0 && !Save.D.shipSent;
    /// <summary>Seconds until the ship at the pier leaves, or, once it has sailed, until the next one comes in.</summary>
    public static int SecondsLeft => Save.D.shipAt <= 0 ? 0 : (int)Mathf.Max(0, Save.D.shipAt + Period - Offline.Now);
    public static int Filled { get { int n = 0; foreach (var c in Crates) if (c.done) n++; return n; } }
    /// <summary>What the last full ship paid on top (for the banner).</summary>
    public static int LastBonus;
    /// <summary>What a ship that left half loaded paid for the crates that were aboard (0 = nothing to tell).</summary>
    public static int LastPartial;
    /// <summary>True only while the "order delivered" announcement of a full ship is being made (so it can say "ship").</summary>
    public static bool JustSailed;

    /// <summary>Brings in the first ship, and the next one whenever its time has come. True if a new ship came in.</summary>
    public static bool Tick()
    {
        if (!Unlocked) return false;
        if (Save.D.shipAt > 0 && Offline.Now < Save.D.shipAt + Period && (Save.D.shipSent || Crates.Count > 0)) return false;
        Arrive();
        return true;
    }

    static void Arrive()
    {
        var g = Game.I;
        // the ship that was here leaves: full but never sent, it is sent now; half loaded, what is aboard is paid for without the bonus
        if (Save.D.shipAt > 0 && !Save.D.shipSent && Crates.Count > 0)
        {
            if (AllLoaded) Send();
            else { int part = 0; foreach (var c in Crates) if (c.done) part += c.coins; if (part > 0) { g.AddCoins(part); LastPartial = part; } }
        }
        Save.D.shipAt = Offline.Now; Save.D.shipSent = false;
        Crates.Clear();
        var pool = Orders.Available();
        if (pool.Count == 0) { Save.Dirty(); return; }      // nothing to ask for yet: tried again on the next tick
        // different things in every crate as far as the farm allows, then the same things again
        var pick = new List<Item>(pool);
        int room = g.player.inv.Cap + (g.world.barn != null ? Barn.Cap / 2 : 0);
        for (int i = 0; i < Balance.ShipCrates; i++)
        {
            if (pick.Count == 0) pick.AddRange(pool);
            Item it = pick[Random.Range(0, pick.Count)];
            pick.Remove(it);
            int count;
            if (Balance.CropIndex(it) >= 0) count = Mathf.Max(5, Mathf.RoundToInt(Mathf.Min(room, Balance.ShipCropCap) * Random.Range(0.4f, 1f) / 5f) * 5);
            else
            {
                int[] r = it == Item.Wheat ? Balance.OrderWheat : it == Item.Fish || it == Item.GoldFish ? Balance.OrderFish : Orders.IsFruit(it) ? Balance.OrderFruit : Balance.OrderProduct;
                count = Mathf.Max(1, Random.Range(r[0], r[1] + 1) * 2 / 3);
            }
            count = Mathf.Clamp(count, 1, Mathf.Max(1, room));
            Crates.Add(new CrateSave { item = (int)it, count = count, coins = Mathf.Max(10, Mathf.RoundToInt(count * Orders.Value(it) * Balance.ShipPay / 10f) * 10) });
        }
        Save.Dirty();
    }

    public static bool CanLoad(int i) { return Docked && i >= 0 && i < Crates.Count && !Crates[i].done && Orders.Have((Item)Crates[i].item) >= Crates[i].count; }
    public static bool AllLoaded => Crates.Count > 0 && Filled >= Crates.Count;
    /// <summary>What the crates are worth together, and what a full ship pays on top.</summary>
    public static int CratesValue { get { int v = 0; foreach (var c in Crates) v += c.coins; return v; } }
    public static int Bonus => Mathf.Max(Balance.ShipBonusMin, Mathf.RoundToInt(CratesValue * Balance.ShipBonus / 10f) * 10);

    /// <summary>Puts the goods of one crate aboard. Nothing is paid yet: the reward comes when the ship is sent.</summary>
    public static bool Load(int i)
    {
        if (!CanLoad(i)) return false;
        var c = Crates[i];
        Orders.Take((Item)c.item, c.count);
        c.done = true;
        Save.Dirty();
        return true;
    }

    /// <summary>Sends the full ship off and pays the reward: every crate, the bonus, emeralds and a chest.</summary>
    public static bool Send()
    {
        if (!Docked || !AllLoaded) return false;
        var g = Game.I;
        int total = CratesValue, count = 0; foreach (var c in Crates) count += c.count;
        LastBonus = Bonus;
        Save.D.shipSent = true; Save.D.shipTrips++;
        g.AddCoins(total + LastBonus);
        g.AddGems(Balance.ShipGems);
        Chests.Give(ChestKind.Wood, 1);
        Progress.Add(Balance.OrderXp(count));
        Save.Dirty();
        JustSailed = true;
        try { GameEvents.Order((Item)Crates[0].item, count, total + LastBonus); }      // a full ship counts as a delivered order
        finally { JustSailed = false; }
        return true;
    }

    /// <summary>Brings the next ship in right away (rewarded ad), once this one has sailed.</summary>
    public static void CallNow() { if (Unlocked && Save.D.shipSent) Arrive(); }
}
