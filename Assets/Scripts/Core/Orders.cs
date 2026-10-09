using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Customer orders: three customers each ask for a number of one thing the farm can make and pay more than the
/// market does. An order is filled from the backpack and the barn storage together (wheat also from the silo),
/// from anywhere. A delivered or turned-down order is replaced after a short wait.
/// </summary>
public static class Orders
{
    public const int Normal = 0, Big = 1, Special = 2;

    public static List<OrderSave> List => Save.D.orders;
    /// <summary>Orders start once the market is open.</summary>
    public static bool Unlocked => Game.I != null && Game.I.world != null && Game.I.world.markets.Count > 0;
    public static bool Empty(OrderSave o) { return o.count <= 0; }

    /// <summary>Fills empty slots whose wait is over. True if anything changed.</summary>
    public static bool Tick()
    {
        if (!Unlocked) return false;
        bool changed = false;
        while (List.Count < Balance.OrderSlots) { List.Add(new OrderSave()); changed = true; }
        long now = Offline.Now;
        for (int i = 0; i < List.Count; i++)
            if (Empty(List[i]) && List[i].readyAt <= now && Make(i)) changed = true;
        if (changed) Save.Dirty();
        return changed;
    }

    /// <summary>The slot is free and its wait is over, but the farm has nothing else to offer yet.</summary>
    public static bool Waiting(int i) { return Empty(List[i]) && List[i].readyAt <= Offline.Now; }

    public static int SecondsLeft(int i) { return (int)Mathf.Max(0, List[i].readyAt - Offline.Now); }

    /// <summary>How many of an item are at hand: in the backpack, in the barn storage, and for wheat in the silo.</summary>
    public static int Have(Item it)
    {
        int n = Game.I.player.inv.CountOf(it);
        var store = Save.D.store;
        for (int i = 0; i < store.Count; i++) if (store[i] == (int)it) n++;
        if (it == Item.Wheat) n += Save.D.silo;
        return n;
    }

    public static bool CanDeliver(int i) { return i >= 0 && i < List.Count && !Empty(List[i]) && Have((Item)List[i].item) >= List[i].count; }

    public static bool Deliver(int i)
    {
        if (!CanDeliver(i)) return false;
        var g = Game.I;
        var o = List[i];
        Item it = (Item)o.item;
        Take(it, o.count);
        int count = o.count, coins = o.coins, gems = o.gems;
        Clear(i);
        g.AddCoins(coins);
        if (gems > 0) g.AddGems(gems);
        Save.Dirty();
        GameEvents.Order(it, count, coins);
        return true;
    }

    /// <summary>Takes this many of an item from wherever they are: the backpack first, then the barn storage (wheat: then the silo).</summary>
    public static void Take(Item it, int count)
    {
        var g = Game.I;
        int left = count;
        while (left > 0 && g.player.inv.Remove(it)) left--;
        while (left > 0 && Save.D.store.Remove((int)it)) left--;
        if (it == Item.Wheat && left > 0) { int take = Mathf.Min(left, Save.D.silo); Save.D.silo -= take; left -= take; }
        if (g.world.barn != null) g.world.barn.Refresh();
    }

    /// <summary>How many of an item a customer or the ship asks for at once, and what one is worth to them.</summary>
    public static float Value(Item it) { return it == Item.Wheat ? Balance.WheatOrderValue : Game.BasePrice(it); }
    public static bool IsFruit(Item it) { foreach (var t in Game.I.world.trees) if (t.item == it) return true; return false; }

    /// <summary>Turns an order down; another customer comes after the usual wait.</summary>
    public static void Discard(int i) { if (i >= 0 && i < List.Count && !Empty(List[i])) { Clear(i); Save.Dirty(); } }

    /// <summary>Brings the next customer right away (rewarded ad).</summary>
    public static void RefillNow(int i) { if (i >= 0 && i < List.Count && Empty(List[i])) { List[i].readyAt = 0; Tick(); } }

    static void Clear(int i) { var o = List[i]; o.count = 0; o.coins = 0; o.gems = 0; o.readyAt = Offline.Now + (long)Balance.OrderCooldown; }

    /// <summary>Everything the farm can produce right now.</summary>
    public static List<Item> Available()
    {
        var w = Game.I.world;
        var list = new List<Item>();
        foreach (var f in w.fields) if (!list.Contains(f.crop)) list.Add(f.crop);
        foreach (var t in w.trees) if (!list.Contains(t.item)) list.Add(t.item);
        foreach (var p in w.producers) if (!list.Contains(p.item)) list.Add(p.item);
        if (w.fishing != null && !list.Contains(Item.Fish)) list.Add(Item.Fish);
        if (w.wheat != null && !list.Contains(Item.Wheat)) list.Add(Item.Wheat);
        if (w.beeTree != null && BeeTree.Hives > 0 && !list.Contains(Item.Honeycomb)) list.Add(Item.Honeycomb);
        return list;
    }

    static bool Make(int slot)
    {
        var g = Game.I;
        var pool = Available();
        // every customer wants something different; with fewer kinds of produce than customers a slot stays free
        for (int i = 0; i < List.Count; i++) if (i != slot && !Empty(List[i])) pool.Remove((Item)List[i].item);
        if (pool.Count == 0) return false;
        Item it = pool[Random.Range(0, pool.Count)];
        int roll = Random.Range(0, 100);
        int kind = roll < Balance.OrderBigChance ? Big : roll < Balance.OrderBigChance + Balance.OrderGemChance ? Special : Normal;

        // never more than can be gathered in one place: a backpack, plus half the storage once there is a barn
        int room = g.player.inv.Cap + (g.world.barn != null ? Barn.Cap / 2 : 0);
        int count;
        if (Balance.CropIndex(it) >= 0)
        {
            int top = Mathf.Min(room, Balance.OrderCropCap);
            count = Mathf.Max(5, Mathf.RoundToInt(top * Random.Range(Balance.OrderCropMin, Balance.OrderCropMax) / 5f) * 5);
        }
        else
        {
            int[] r = it == Item.Wheat ? Balance.OrderWheat : it == Item.Fish || it == Item.GoldFish ? Balance.OrderFish : IsFruit(it) ? Balance.OrderFruit : Balance.OrderProduct;
            count = Random.Range(r[0], r[1] + 1);
        }
        if (kind == Big) count = Mathf.RoundToInt(count * Balance.OrderBigCount);
        count = Mathf.Clamp(count, 1, Mathf.Max(1, it == Item.Wheat ? room + Silo.Cap : room));

        var o = List[slot];
        o.item = (int)it; o.count = count; o.kind = kind; o.readyAt = 0;
        o.coins = Mathf.Max(10, Mathf.RoundToInt(count * Value(it) * Balance.OrderPay[kind] / 10f) * 10);
        o.gems = kind == Special ? Balance.OrderGems(o.coins) : 0;
        return true;
    }

}
