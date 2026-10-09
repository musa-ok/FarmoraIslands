using System.Collections.Generic;

/// <summary>
/// The collection: everything the farm has ever produced, the staff, the vehicles and the costumes.
/// Items enter it the first time they are harvested, produced, caught, picked or sold; the rest is read from the save.
/// </summary>
public static class Collection
{
    public static void Init()
    {
        GameEvents.CropHarvested += (crop, n, byPlayer) => Discover(crop);
        GameEvents.ItemProduced += Discover;
        GameEvents.FishCaught += Discover;
        GameEvents.TreeHarvested += (it, n) => Discover(it);
        GameEvents.ItemSold += (it, coins) => Discover(it);
    }

    public static bool Seen(Item it) { return Save.D.seen.Contains((int)it); }

    static void Discover(Item it)
    {
        if (Save.D.seen.Contains((int)it)) return;
        Save.D.seen.Add((int)it);
        Save.Dirty();
        if (System.Array.IndexOf(Balance.CollectionItems, it) < 0) return;
        GameEvents.Discover(it);
        Progress.Add(Balance.XpDiscovery);
    }

    public static int ItemsSeen { get { int n = 0; foreach (var it in Balance.CollectionItems) if (Seen(it)) n++; return n; } }
    public static int ItemsTotal => Balance.CollectionItems.Length;

    // staff: the field workers of the crops that are grown, then milker, shepherd, hen-house hand, fowl farm hand, fish farm hand, bakery helper
    static readonly string[] HandIcons = { "milker", "shepherd", "farmhand0", "farmhand0", "farmhand1", "farmhand1" };
    static int[] fieldStaff;
    static int[] FieldStaff
    {
        get
        {
            if (fieldStaff != null) return fieldStaff;
            var list = new List<int>();
            for (int i = 0; i < Balance.Crops.Length; i++) if (Balance.CropGrown(i)) list.Add(i);
            return fieldStaff = list.ToArray();
        }
    }
    public static int StaffTotal => FieldStaff.Length + HandIcons.Length;
    public static bool HasStaff(int i)
    {
        var d = Save.D;
        if (i < FieldStaff.Length) return d.workers.Contains(FieldStaff[i]);
        switch (i - FieldStaff.Length)
        {
            case 0: return d.milker;
            case 1: return d.sheepWorker;
            case 2: return d.henWorker;
            case 3: return d.fowlWorker;
            case 4: return d.fishWorker;
            default: return d.bakeryWorker;
        }
    }
    public static string StaffIcon(int i) { return i < FieldStaff.Length ? "worker" + FieldStaff[i] : HandIcons[i - FieldStaff.Length]; }
    public static int StaffSeen { get { int n = 0; for (int i = 0; i < StaffTotal; i++) if (HasStaff(i)) n++; return n; } }

    public static int VehiclesTotal => Balance.VehicleCost.Length;
    public static int VehiclesSeen => Save.D.vehicles.Count;
    public static int CostumesTotal => Character.Costumes.Length;
    public static int CostumesSeen => Save.D.costumes.Count;

    public static int Seen_ => ItemsSeen + StaffSeen + VehiclesSeen + CostumesSeen;
    public static int Total => ItemsTotal + StaffTotal + VehiclesTotal + CostumesTotal;
    public static int Percent => Total > 0 ? Seen_ * 100 / Total : 0;
}
