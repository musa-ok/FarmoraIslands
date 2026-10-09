using UnityEngine;
using UnityEngine.UI;

/// <summary>The collection tab of the Goals window: produce, staff, vehicles and costumes, found ones in colour, the rest as shadows.</summary>
public partial class Hud
{
    const int CollectCols = 8;
    float collectY;

    void BuildCollection(RectTransform win)
    {
        Top(UIKit.Label("pct", win, "%" + Collection.Percent, 60, UIKit.Ink, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(200, 70)).rectTransform, -300, -232);
        var bar = Bar(win, Vector2.zero, 520, 30, Collection.Seen_ / (float)Mathf.Max(1, Collection.Total), UIKit.Green);
        Top(bar.rectTransform, 110, -232);
        collectY = -290;

        Section(win, Loc.T("col_items"), Collection.ItemsSeen, Collection.ItemsTotal);
        for (int i = 0; i < Balance.CollectionItems.Length; i++) Tile(win, i, Icons.Of(Balance.CollectionItems[i]), Collection.Seen(Balance.CollectionItems[i]));
        EndSection(Balance.CollectionItems.Length);

        Section(win, Loc.T("col_staff"), Collection.StaffSeen, Collection.StaffTotal);
        for (int i = 0; i < Collection.StaffTotal; i++) Tile(win, i, Icons.Get(Collection.StaffIcon(i)), Collection.HasStaff(i));
        EndSection(Collection.StaffTotal);

        Section(win, Loc.T("col_vehicles"), Collection.VehiclesSeen, Collection.VehiclesTotal);
        for (int i = 0; i < Collection.VehiclesTotal; i++) Tile(win, i, Icons.Get("veh" + i), Save.D.vehicles.Contains(i));
        EndSection(Collection.VehiclesTotal);

        Section(win, Loc.T("col_costumes"), Collection.CostumesSeen, Collection.CostumesTotal);
        for (int i = 0; i < Collection.CostumesTotal; i++) Tile(win, i, Icons.Get("costume" + i), Save.D.costumes.Contains(i));
        EndSection(Collection.CostumesTotal);
    }

    void Section(RectTransform win, string name, int seen, int total)
    {
        Top(UIKit.Label("h", win, name, 34, UIKit.Ink, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(500, 44)).rectTransform, -150, collectY - 22);
        Top(UIKit.Label("c", win, seen + " / " + total, 30, seen >= total ? UIKit.GreenDark : Soil, TextAnchor.MiddleRight, Vector2.zero, new Vector2(240, 44)).rectTransform, 280, collectY - 22);
        collectY -= 52;
    }

    void Tile(RectTransform win, int index, Sprite icon, bool seen)
    {
        float x = -350 + (index % CollectCols) * 100, y = collectY - (index / CollectCols) * 100;
        var tile = UIKit.Panel("tile", win, TC, TC, new Vector2(x, y), new Vector2(92, 92), seen ? CardOn : CardOff, 20);
        var ic = UIKit.Icon("i", tile.transform, icon, Vector2.zero, 78);
        if (!seen) ic.color = new Color(0.12f, 0.14f, 0.2f, 0.28f);       // a shadow until it is found
    }

    void EndSection(int count) { collectY -= ((count + CollectCols - 1) / CollectCols) * 100 + 14; }
}
