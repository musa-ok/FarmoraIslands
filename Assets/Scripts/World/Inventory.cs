using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory
{
    public readonly List<Item> items = new List<Item>();
    public int pending;                 // items already flying towards the stack
    public event Action Changed;

    public int Count => items.Count;
    public int Cap => Balance.BagCap(Save.D.capLvl);
    public bool HasSpace => items.Count + pending < Cap;
    public int Free => Mathf.Max(0, Cap - items.Count - pending);

    public void Add(Item it) { items.Add(it); Fire(); }
    /// <summary>Takes one item of the given kind out of the bag (the topmost one).</summary>
    public bool Remove(Item it)
    {
        for (int i = items.Count - 1; i >= 0; i--) if (items[i] == it) { items.RemoveAt(i); Fire(); return true; }
        return false;
    }

    public static bool Sellable(Item it) { return true; }      // (wheat too, since build 41; before it was only for baking)
    public int SellableCount { get { int n = 0; for (int i = 0; i < items.Count; i++) if (Sellable(items[i])) n++; return n; } }

    /// <summary>Takes the topmost item that a market will buy.</summary>
    public bool PopSellable(out Item it)
    {
        for (int i = items.Count - 1; i >= 0; i--)
            if (Sellable(items[i])) { it = items[i]; items.RemoveAt(i); Fire(); return true; }
        it = Item.Carrot;
        return false;
    }

    public Item Pop() { Item it = items[items.Count - 1]; items.RemoveAt(items.Count - 1); Fire(); return it; }
    public int CountOf(Item it) { int n = 0; for (int i = 0; i < items.Count; i++) if (items[i] == it) n++; return n; }

    void Fire()
    {
        Save.D.carry.Clear();
        for (int i = 0; i < items.Count; i++) Save.D.carry.Add((int)items[i]);
        Save.Dirty();
        if (Changed != null) Changed();
    }

    public void Load()
    {
        items.Clear();
        foreach (int i in Save.D.carry) if (i >= 0 && i < Balance.ItemCount) items.Add((Item)i);
        if (Changed != null) Changed();
    }
}
