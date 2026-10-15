using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The world map: every area drawn to scale, open ones in their own colours, the ones that can be bought next
/// with their price, the rest dark and locked. Tapping an area shows what it is and what it needs; "Go" sends
/// the guide arrow there.
/// </summary>
public partial class Hud
{
    string mapSel;
    const float MapW = 840f;
    static readonly Color MapWater = new Color32(0x3F, 0xB6, 0xEA, 255), MapLocked = new Color32(0x2C, 0x7F, 0xB8, 255), MapOffer = new Color32(0xFF, 0xF3, 0xC4, 255), MapWood = new Color32(0xD9, 0xA0, 0x66, 255);

    public void OpenMap() { mapSel = null; BuildMap(); }
    public void MapSelect(string id) { mapSel = id; BuildMap(); }

    void BuildMap()
    {
        var g = Game.I;
        var areas = g.world.MapAreas();
        int owned = 0, total = 0;
        MapArea next = null, sel = null;
        foreach (var a in areas)
        {
            if (a.id != "start" && a.id != "light") { total++; if (a.state == AreaState.Owned) owned++; }
            if (a.state == AreaState.Available && (next == null || a.cost < next.cost)) next = a;
            if (a.id == mapSel) sel = a;
        }
        if (sel == null) sel = next;

        float s = Mathf.Min(MapW / Island.W, 840f / Island.H), mapH = Island.H * s;      // the whole map, however tall it has grown, in the same window
        var win = Open("map", Loc.T("world_map"), 800 + mapH);

        // header: level, and how much of the world is open
        var star = UIKit.Icon("star", win, UIKit.Star, Vector2.zero, 96, Gold);
        Top(star.rectTransform, -350, -112);
        UIKit.Label("n", star.transform, Progress.Level.ToString(), 40, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -4), new Vector2(90, 56));
        Top(UIKit.Label("lv", win, Loc.T("level") + " " + Progress.Level, 40, UIKit.Ink, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(240, 56)).rectTransform, -170, -96);
        Top(UIKit.Label("pr", win, Loc.T("map_open") + "  " + owned + " / " + total, 30, Soil, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(300, 40)).rectTransform, -140, -136);
        var bar = Bar(win, Vector2.zero, 300, 24, total > 0 ? owned / (float)total : 0, UIKit.Green);
        Top(bar.rectTransform, 120, -112);
        RectTransform f;
        var bird = UIKit.Button("bird", win, TC, MC, new Vector2(350, -112), new Vector2(96, 84), UIKit.Orange, UIKit.OrangeDark, 22, () => { Close(); Game.I.ToggleMap(); }, out f);
        UIKit.Icon("i", f, UIKit.Map, Vector2.zero, 54);

        // the map itself: one unit of the world is s pixels, north is up
        var sea = UIKit.Panel("sea", win, TC, TC, new Vector2(0, -180), new Vector2(MapW + 20, mapH + 20), MapWater, 26, true).transform;
        var root = UIKit.Rect("root", sea, Vector2.zero, Vector2.zero, new Vector2(10 + (MapW - Island.W * s) * 0.5f, 10), new Vector2(Island.W * s, mapH));
        Func<float, float, Vector2> at = (x, z) => new Vector2((x - Island.X0) * s, (z - Island.Z0) * s);

        // land, darkest first so that open land lies on top
        for (int pass = 0; pass < 3; pass++)
            foreach (var a in areas)
            {
                if (!a.land) continue;
                if ((a.state == AreaState.Locked ? 0 : a.state == AreaState.Available ? 1 : 2) != pass) continue;
                MapArea area = a;
                Color col = a.state == AreaState.Owned ? a.color : a.state == AreaState.Available ? MapOffer : MapLocked;
                foreach (var r in a.plots)
                {
                    var p = UIKit.Panel("land", root, Vector2.zero, Vector2.zero, at(r.x, r.y), new Vector2(r.width * s, r.height * s), col, 7, true);
                    var b = p.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                    b.onClick.AddListener(() => { Sfx.Tap(); mapSel = area.id; Reopen(BuildMap); });
                }
                if (a.state == AreaState.Owned && a.bridge.width > 0)
                    UIKit.Panel("bridge", root, Vector2.zero, Vector2.zero, at(a.bridge.x, a.bridge.y), new Vector2(a.bridge.width * s, a.bridge.height * s), MapWood, 3);
            }

        // labels and markers
        foreach (var a in areas)
        {
            MapArea area = a;
            Vector2 c = at(a.pos.x, a.pos.z);
            if (a.land)
            {
                if (a.state == AreaState.Locked) UIKit.Label("q", root, "?", 40, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(60, 50)).rectTransform.anchorMin = Vector2.zero;
                else if (a.state == AreaState.Available) Chip(root, c, a.cost);
                else continue;
                if (a.state == AreaState.Locked) { var q = (RectTransform)root.GetChild(root.childCount - 1); q.anchorMax = Vector2.zero; q.anchoredPosition = c; }
                continue;
            }
            // fields, factories and farms sit on land that is already drawn
            if (a.state == AreaState.Available) { Chip(root, c, a.cost).gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx.Tap(); mapSel = area.id; Reopen(BuildMap); }); continue; }
            var dot = UIKit.Icon("m", root, UIKit.Dot, Vector2.zero, a.state == AreaState.Owned ? 46 : 26, a.state == AreaState.Owned ? new Color(1, 1, 1, 0.92f) : new Color(0.1f, 0.25f, 0.45f, 0.75f));
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.zero; dot.rectTransform.anchoredPosition = c;
            dot.raycastTarget = true;
            var db = dot.gameObject.AddComponent<Button>(); db.transition = Selectable.Transition.None;
            db.onClick.AddListener(() => { Sfx.Tap(); mapSel = area.id; Reopen(BuildMap); });
            if (a.state == AreaState.Owned) UIKit.Icon("i", dot.transform, a.icon, Vector2.zero, 38);
        }

        // what is selected, and where the player is
        if (sel != null)
        {
            Vector2 c = at(sel.pos.x, sel.pos.z);
            var ring = UIKit.Icon("sel", root, UIKit.RingSp, Vector2.zero, 110, UIKit.Pink);
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = Vector2.zero; ring.rectTransform.anchoredPosition = c;
            Tw.Run(1.2f, k => ring.rectTransform.localScale = Vector3.one * (0.85f + 0.2f * Mathf.Sin(k * Mathf.PI)), null, 0, null, ring);
        }
        Vector3 pp = g.player.transform.position;
        var me = UIKit.Icon("me", root, UIKit.Dot, Vector2.zero, 34, Color.white);
        me.rectTransform.anchorMin = me.rectTransform.anchorMax = Vector2.zero; me.rectTransform.anchoredPosition = at(pp.x, pp.z);
        UIKit.Icon("me2", me.transform, UIKit.Dot, Vector2.zero, 22, new Color(1f, 0.22f, 0.28f));

        // the card under the map
        float cy = -180 - mapH - 20 - 22;
        var card = UIKit.Panel("card", win, TC, TC, new Vector2(0, cy), new Vector2(820, 300), sel != null && sel.state == AreaState.Owned ? CardDone : CardOn, 32).transform;
        if (sel == null)
        {
            UIKit.Label("t", card, Loc.T("map_all"), 44, UIKit.Ink, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(760, 120));
            return;
        }
        UIKit.Icon("ring", card, UIKit.Dot, new Vector2(-300, 0), 190, new Color32(0xF5, 0xC2, 0x82, 255));
        UIKit.Icon("i", card, sel.icon, new Vector2(-300, 2), 160);
        if (sel == next) UIKit.Label("k", card, Loc.T("map_next"), 30, UIKit.TealDark, TextAnchor.MiddleLeft, new Vector2(70, 104), new Vector2(500, 40));
        UIKit.Label("t", card, sel.title, 48, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(70, 52), new Vector2(500, 64));
        if (sel.state == AreaState.Owned) { UIKit.Label("s", card, Loc.T("map_owned"), 38, UIKit.GreenDark, TextAnchor.MiddleLeft, new Vector2(70, -10), new Vector2(500, 50)); return; }
        UIKit.Icon("c", card, Icons.Get("coin"), new Vector2(-150, -14), 60);
        UIKit.Label("p", card, sel.cost.ToString("N0", Loc.Culture), 48, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(60, -12), new Vector2(340, 60));
        if (sel.state == AreaState.Locked)
        {
            UIKit.Label("s", card, sel.needLevel > 0 ? string.Format(Loc.T("needs_level"), sel.needLevel) : string.Format(Loc.T("map_needs"), sel.requiresTitle ?? "?"), 32, Soil, TextAnchor.MiddleLeft, new Vector2(70, -86), new Vector2(500, 44));
            return;
        }
        Bar(card, new Vector2(-10, -86), 340, 24, Save.D.coins / (float)Mathf.Max(1, sel.cost), Save.D.coins >= sel.cost ? UIKit.Green : UIKit.Orange);
        string id = sel.id;
        UIKit.Button(!Tutorial.Done && Tutorial.Step == Tutorial.NewArea && Save.D.coins >= sel.cost ? TutTarget : "go", card, MC, MC, new Vector2(292, -46), new Vector2(200, 110), UIKit.Green, UIKit.GreenDark, 28, () =>
        {
            Close();
            if (Game.I.world.guide != null) Game.I.world.guide.LeadTo(id);
        }, out f);
        UIKit.Label("t", f, Loc.T("map_go"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(190, 60));
    }

    static RectTransform Chip(Transform root, Vector2 pos, int cost)
    {
        string text = Loc.Num(cost);
        float w = 56 + text.Length * 19f;
        var chip = UIKit.Panel("chip", root, Vector2.zero, new Vector2(0.5f, 0.5f), pos, new Vector2(w, 42), UIKit.Ink, 21, true);
        UIKit.Icon("c", chip.transform, Icons.Get("coin"), new Vector2(-w * 0.5f + 24, 0), 32);
        UIKit.Label("t", chip.transform, text, 28, Color.white, TextAnchor.MiddleCenter, new Vector2(14, 1), new Vector2(w - 40, 40));
        return (RectTransform)chip.transform;
    }
}
