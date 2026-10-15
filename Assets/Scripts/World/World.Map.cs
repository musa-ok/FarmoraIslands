using System;
using System.Collections.Generic;
using UnityEngine;

public enum AreaState { Owned, Available, Locked }

/// <summary>One area as the world map shows it.</summary>
public class MapArea
{
    public string id, title, requiresTitle;
    public Sprite icon;
    public RectInt[] plots;
    public RectInt bridge;
    public Color color;
    public Vector3 pos, padPos;
    public int cost;
    public AreaState state;
    public bool land;
    public int needLevel;       // the player level it waits for (0 = none)
}

public partial class World
{
    // ================================================================== definition helpers
    Def D(string id, Island.Biome biome) { var d = new Def { id = id, biome = biome }; defs.Add(d); return d; }
    static RectInt R(int x, int z, int w, int h) { return new RectInt(x, z, w, h); }
    /// <summary>A land purchase. title is a Loc key and icon an Icons key, both shown on the pad's signpost.</summary>
    void P(string id, string requires, float x, float z, int cost, string title = "pad_land", string icon = "block")
    {
        padDefs.Add(new PadDef { id = id, requires = requires, pos = new Vector3(x, 0, z), cost = cost, cur = Cur.Coin, title = title, icon = icon });
    }

    /// <summary>Coin price of the cheapest pad still for sale (used to scale lucky finds).</summary>
    public int NextCoinCost()
    {
        int best = 0;
        foreach (var p in pads) if (p.cur == Cur.Coin && (best == 0 || p.Remaining < best)) best = p.Remaining;
        return best;
    }

    /// <summary>A field that is bought separately, on land that is already owned.</summary>
    void F(string land, Item crop, float x, float z, float w, float h, int cost, string id = null)
    {
        var d = D(id ?? land + "_f", Island.Meadow);
        d.content = () => AddField(crop, x, z, w, h);
        padDefs.Add(new PadDef { id = d.id, requires = land, pos = new Vector3(x + w * 0.5f, 0, z + h * 0.5f), cost = cost, cur = Cur.Coin, onLand = true, isField = true, crop = crop });
    }

    /// <summary>
    /// A fruit tree on a piece of land. It stands there as soon as the land is owned, and is bought separately at
    /// the pad beside it (padX, padZ are where that pad lies, seen from the tree: far enough to stay clear of the crown,
    /// and never behind the tree as the camera sees it). The pad has no signpost: the tree says what it is.
    /// </summary>
    void T(string land, Item fruit, float x, float z, int seed, int cost, float padX, float padZ)
    {
        Def landDef = Find(land);
        Action before = landDef.content;
        landDef.content = () => { if (before != null) before(); AddTree(x, z, seed, fruit); };
        var d = D(TreeId(fruit), landDef.biome);
        d.content = () => OpenTree(fruit);
        padDefs.Add(new PadDef { id = d.id, requires = land, pos = new Vector3(x + padX, 0, z + padZ), cost = cost, cur = Cur.Coin, onLand = true, title = "pad_tree", icon = "item" + (int)fruit, noSign = true });
    }

    void Define()
    {
        // ================================================================ home island (meadow)
        var d = D("start", Island.Meadow);
        d.plots = new[] { R(0, 0, 9, 7), R(-2, 0, 2, 7) };          // (the strip to the west was added for the kennel)
        d.paths = new[] { new[] { 0.9f, 1.9f, 8.1f, 1.9f }, new[] { 3f, 1.9f, 3f, 7f }, new[] { -0.9f, 4.3f, 3f, 4.3f } };
        d.content = () =>
        {
            AddField(Item.Corn, 4.5f, 3.3f, 4f, 3.2f);
            AddKennel(-0.9f, 5.9f);
            Posy(-1.3f, 1.0f, 0, 55); Prop(Models.Bush(8), Mats.Plant, -1.4f, 2.6f, 80, 0.6f);
            Posy(1.4f, 5.6f, 0, 11);
            Prop(Models.Flowers(1), Mats.Plant, 3.85f, 3.1f);
            Prop(Models.Flowers(2), Mats.Plant, 0.9f, 0.7f);
            Prop(Models.Rock(1), Mats.Toon, 8.1f, 0.75f, 40);
            Prop(Models.Bush(1), Mats.Plant, 6.3f, 0.75f, 0, 0.8f);
            Tufts(0, 0, 9, 7, 16);
        };

        d = D("market", Island.Meadow);
        d.plots = new[] { R(0, 7, 5, 4) };
        d.paths = new[] { new[] { 3f, 7f, 3f, 8.25f, 1.9f, 8.25f } };
        d.content = () =>
        {
            AddMarket(1.7f, 9.95f);
            Posy(4.25f, 10.2f, 0, 12);
            Prop(Models.Rock(2), Mats.Toon, 4.2f, 7.7f, 200, 0.8f);
        };
        P("market", null, 2.6f, 8.3f, 10, "pad_market", "stall");

        d = D("north", Island.Meadow);
        d.plots = new[] { R(5, 7, 9, 4) };
        d.paths = new[] { new[] { 3f, 8.25f, 9f, 8.25f, 9f, 11f } };
        d.content = () =>
        {
            Prop(Models.Bush(2), Mats.Plant, 13.3f, 10.5f, 40, 0.6f);
            Posy(6.4f, 10.1f, 0, 13);
            Prop(Models.Flowers(4), Mats.Plant, 10.3f, 10.4f);
            Prop(Models.Flowers(3), Mats.Plant, 7.8f, 7.6f);
            Prop(Models.Rock(3), Mats.Toon, 7.6f, 9.9f, 120, 0.9f);
            Tufts(5, 7, 9, 4, 10);
        };
        P("north", "market", 7f, 8.3f, 60);
        T("north", Item.Peach, 12.4f, 9.7f, 3, 500, 0.1f, -1.95f);

        d = D("east", Island.Meadow);
        d.plots = new[] { R(9, 0, 5, 7) };
        d.paths = new[] { new[] { 9f, 8.25f, 11.2f, 8.25f, 11.2f, 6f, 14f, 6f } };
        d.content = () =>
        {
            Posy(13.3f, 4.8f, 0, 14);
            Prop(Models.Flowers(5), Mats.Plant, 9.7f, 5.1f);
        };
        P("east", "north", 10.35f, 5.6f, 100);
        F("east", Item.Potato, 9.8f, 1.2f, 3.4f, 3.4f, 140);

        d = D("south", Island.Meadow);
        d.plots = new[] { R(0, -6, 9, 6), R(9, -6, 5, 6) };        // the south-east corner comes with it: a flower garden, no field
        d.paths = new[] { new[] { 0.9f, 1.9f, 0.9f, -0.6f, 9.6f, -0.6f } };
        d.content = () =>
        {
            Posy(8.2f, -3.2f, 0, 15);
            Prop(Models.Bush(7), Mats.Plant, 0.6f, -1.6f, 200, 0.7f);
            Prop(Models.Rock(5), Mats.Toon, 8.2f, -5.2f, 70);
            Tufts(0, -6, 9, 6, 8);
            Posy(11.4f, -3.4f, 0, 41); Posy(13.0f, -1.4f, 0, 44); Posy(10.2f, -5.0f, 0, 47);
            Tufts(9, -6, 5, 6, 12);
        };
        P("south", "east", 4.5f, -1.3f, 250);
        F("south", Item.Strawberry, 1.3f, -5.0f, 6.4f, 3.4f, 300);

        // the harbour: a pier from the flower garden's shore out to the cargo ship (bought on land that is already owned)
        d = D("harbor", Island.Meadow);
        d.pier = R(11, -9, 2, 3); d.hasPier = true;
        d.paths = new[] { new[] { 9.6f, -0.6f, 12f, -0.6f, 12f, -6f } };
        d.content = () => AddHarbor(12f, -6f, 3f);
        // the pier is there to be seen as soon as the south land is owned: dark and locked until the harbour is bought
        { Def southDef = Find("south"); Action southBefore = southDef.content; southDef.content = () => { if (southBefore != null) southBefore(); AddHarborPreview(12f, -6f, 3f); }; }
        padDefs.Add(new PadDef { id = "harbor", requires = "south", pos = new Vector3(12f, 0, -4.4f), cost = Balance.HarborCost, cur = Cur.Coin, onLand = true, title = "harbor", icon = "ship", level = Balance.HarborLevel });

        // ================================================================ mine island (rock), west of the home island: the emerald mine and the gold mine
        d = D("mine", Island.Rock);
        d.plots = new[] { R(-13, 0, 9, 7) };
        d.bridge = R(-4, 3, 2, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { -2f, 4.3f, -0.9f, 4.3f }, new[] { -4f, 4f, -4.7f, 4f, -4.7f, 2.2f, -12f, 2.2f } };
        d.content = () =>
        {
            Prop(Models.Rock(21), Mats.Toon, -12.2f, 0.8f, 30, 1.5f); Prop(Models.Rock(22), Mats.Toon, -8.6f, 0.7f, 140, 1.2f); Prop(Models.Rock(23), Mats.Toon, -5.0f, 0.8f, 250, 1.4f);
            Prop(Models.Pebbles(3), Mats.Toon, -10.4f, 1.1f, 0, 1.4f); Prop(Models.Pebbles(5), Mats.Toon, -6.8f, 1.0f, 90, 1.4f);
            Prop(Models.Barrel, Mats.Toon, -4.6f, 6.3f, 20, 0.9f); Prop(Models.CargoCrate, Mats.Toon, -8.7f, 6.4f, 15, 1.2f);
            Prop(Models.Bush(31), Mats.Plant, -12.4f, 6.5f, 70, 0.6f);
        };
        P("mine", "south", -3f, 4f, Balance.MineLandCost, "pad_mine", "pickaxe");
        for (int mk = 0; mk < Balance.MineCost.Length; mk++)
        {
            int kind = mk; float mx = mk == 0 ? -10.9f : -6.6f;
            d = D("mine_" + mk, Island.Rock);
            d.content = () => AddMine(kind, mx, 5.9f);
            padDefs.Add(new PadDef { id = d.id, requires = "mine", pos = new Vector3(mx, 0, 3.6f), cost = Balance.MineCost[mk][0], cur = Cur.Coin, onLand = true, title = "mine" + mk, icon = mk == 0 ? "gem" : "coin" });
        }

        // ================================================================ barn island (autumn)
        d = D("bridge1", Island.Autumn);
        d.plots = new[] { R(4, 15, 12, 8) };
        d.bridge = R(8, 11, 2, 4); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 9f, 15f, 9f, 16.3f }, new[] { 4f, 18f, 4.7f, 18f, 4.7f, 16.3f, 14.6f, 16.3f, 14.6f, 22.2f, 12f, 22.2f, 12f, 23f } };
        d.content = () =>
        {
            AddBarn(10f, 20.6f);
            Prop(Models.GardenFence(2.4f, 1.8f), Mats.Toon, 6.1f, 19.6f);
            for (int i = 0; i < 6; i++) Prop(i % 2 == 0 ? Models.Sunflowers(i) : Models.Tulips(i), Mats.Plant, 5.4f + (i % 3) * 0.7f, 19.2f + (i / 3) * 0.8f, i * 47, 1.15f);
            Prop(Models.HayBale, Mats.Toon, 6.0f, 22.0f, 20, 1f, 0.45f); Prop(Models.HayBale, Mats.Toon, 6.9f, 22.2f, 75, 0.95f, 0.45f); Prop(Models.HayBale, Mats.Toon, 6.4f, 22.1f, 130, 0.9f, 0f, 0.6f);
            Prop(Models.CargoCrate, Mats.Toon, 15.3f, 17.6f, 15, 1.2f, 0.3f); Prop(Models.CargoCrate, Mats.Toon, 15.35f, 18.4f, 60, 1.0f); Prop(Models.Barrel, Mats.Toon, 15.3f, 19.2f, 40, 0.9f);
            Prop(Models.Bush(3), Mats.Plant, 15.3f, 22.4f, 10, 0.75f);
            Prop(Models.Bush(4), Mats.Plant, 4.8f, 22.3f, 170, 0.7f);
            Posy(12.4f, 15.6f, 0, 23); Posy(8.0f, 22.4f, 0, 27); Posy(13.4f, 20.6f, 3, 29); Posy(6.4f, 15.6f, 0, 31);
        };
        P("bridge1", "north", 9f, 12.3f, 400, "pad_barn", "crate");

        // ================================================================ lavender island (heath): lavender, a plum tree and a flower garden
        d = D("lav", Island.Heath);
        d.plots = new[] { R(-6, 14, 8, 8) };
        d.bridge = R(2, 17, 2, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { 2f, 18f, -0.4f, 18f, -0.4f, 20.2f, -5.2f, 20.2f } };
        d.content = () =>
        {
            // a flower garden where the hives used to stand (the bees have their own garden to the west)
            Prop(Models.GardenFence(4.6f, 1.5f), Mats.Toon, -3.2f, 21.2f);
            for (int i = 0; i < 12; i++) Prop(i % 3 == 1 ? Models.Flowers(21 + i) : Models.Tulips(i), Mats.Plant, -5.1f + (i % 6) * 0.76f, 20.85f + (i / 6) * 0.7f, i * 53, 1.2f);
            Prop(Models.Flowers(6), Mats.Plant, 0.4f, 16.9f);
            Prop(Models.Flowers(12), Mats.Plant, -0.7f, 15.2f);
            Prop(Models.Flowers(14), Mats.Plant, -5.5f, 19.7f);
            Prop(Models.Flowers(15), Mats.Plant, -0.6f, 19.3f);
            Prop(Models.Flowers(16), Mats.Plant, 0.3f, 14.5f);
            Prop(Models.Bush(9), Mats.Plant, -5.5f, 19.4f, 60, 0.6f);
            Prop(Models.Bush(11), Mats.Plant, 1.5f, 17.0f, 150, 0.55f);
            Prop(Models.Rock(13), Mats.Toon, -0.9f, 16.6f, 40, 0.8f);
            Tufts(-6, 14, 8, 8, 12);
        };
        P("lav", "bridge1", 3f, 18f, 1200, "pad_lav", "item" + (int)Item.Lavender);
        T("lav", Item.Plum, 1.0f, 21.0f, 17, 600, -0.1f, -1.95f);
        F("lav", Item.Lavender, -4.9f, 15.1f, 4.0f, 4.4f, 900);

        // ================================================================ bee garden (clover), west of the lavender: one big tree, hives bought at its ring
        d = D("bee", Island.Clover);
        d.plots = new[] { R(-17, 16, 8, 7) };
        d.bridge = R(-9, 19, 3, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { -9f, 19.9f, -11.2f, 19.9f }, new[] { -11.2f, 19.9f, -13f, 18.4f } };
        d.content = () => AddBeeGarden(-13f, 20.7f);
        P("bee", "lav", -7.5f, 20f, Balance.BeeIslandCost, "pad_bee", "item" + (int)Item.Honeycomb);

        // ================================================================ duck & goose farm (moss, big lagoon)
        d = D("fowl", Island.Moss);
        d.plots = new[] { R(6, 25, 13, 9) };
        var lagoon = new List<Vector2Int>();
        for (int x = 9; x < 16; x++)
            for (int z = 28; z < 32; z++)
                if (!((x == 9 || x == 15) && (z == 28 || z == 31))) lagoon.Add(new Vector2Int(x, z));
        d.lake = lagoon.ToArray();
        d.bridge = R(11, 23, 2, 2); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 12f, 25f, 12f, 26.9f } };
        d.content = () =>
        {
            AddFowlFarm();
            Prop(Models.LilyPad, Mats.Toon, 10.6f, 30.6f, 30, 1f, 0f, Island.WaterY + 0.01f);
            Prop(Models.LilyPad, Mats.Toon, 14.6f, 29.2f, 200, 0.8f, 0f, Island.WaterY + 0.01f);
            Prop(Models.LilyPad, Mats.Toon, 12.4f, 31.3f, 110, 0.7f, 0f, Island.WaterY + 0.01f);
            Prop(Models.Reeds(1), Mats.Plant, 7.4f, 27.3f);
            Prop(Models.Reeds(2), Mats.Plant, 17.9f, 30.4f);
            Prop(Models.Reeds(3), Mats.Plant, 7.2f, 31.0f);
            Prop(Models.Rock(8), Mats.Toon, 6.8f, 25.7f, 30);
        };
        P("fowl", "bridge1", 12f, 24f, 8000, "fowl_farm", "duck");
        T("fowl", Item.Pear, 17.8f, 28.3f, 22, 2500, -0.1f, -1.95f);

        // ================================================================ fish farm (ice)
        d = D("ice", Island.Snow);
        d.plots = new[] { R(7, 37, 11, 8) };
        var pool = new List<Vector2Int>();
        for (int x = 9; x < 16; x++)
            for (int z = 40; z < 44; z++)
                if (!((x == 9 || x == 15) && (z == 40 || z == 43))) pool.Add(new Vector2Int(x, z));
        d.lake = pool.ToArray();
        d.pier = R(11, 40, 2, 1); d.hasPier = true;
        d.bridge = R(12, 34, 2, 3); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 13f, 37f, 13f, 38.6f, 12f, 38.6f, 12f, 39.6f } };
        d.content = () =>
        {
            AddFishFarm();
            Posy(16.9f, 38.4f, 2, 23); Prop(Models.Rock(17), Mats.Toon, 17.3f, 38.1f, 60, 1.1f);     // (the north-west corner is kept clear: the lighthouse bridge starts there)
            Prop(Models.Igloo, Mats.Toon, 16.6f, 44.0f, 20, 1f, 1.0f);
            Posy(17.3f, 41.4f, 2, 25);
            Prop(Models.Snowman, Mats.Toon, 8.0f, 38.5f, 150, 1f);       // (out of the way of the bridge to the tropical island)
        };
        P("ice", "fowl", 13f, 35.3f, 65000, "fish_farm", "item" + (int)Item.Salmon);

        // ================================================================ animal island (beach): one tidy rectangle (x 18..32, z -8..11).
        // The roads from the three bridges (home to the west, the grape island to the east, the wheat island to the north)
        // meet at the fountain square in its middle. The first piece holds the square, the hen house in the north-west
        // corner (bought on its own) and the big market in the north-east; the two paddocks (cows, sheep) are the pieces to the south.
        d = D("bridge2", Island.Beach);
        d.plots = new[] { R(18, -1, 14, 12) };
        d.bridge = R(14, 5, 4, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[]
        {
            new[] { 18f, 6f, 23.3f, 6f }, new[] { 26.7f, 4f, 32f, 4f }, new[] { 24f, 6.6f, 24f, 11f }, new[] { 25f, 3.4f, 25f, -1f },
            new[] { 23.3f, 3.4f, 26.7f, 3.4f, 26.7f, 6.6f, 23.3f, 6.6f, 23.3f, 3.4f },
            new[] { 26.7f, 6.2f, 29.2f, 6.2f, 29.2f, 7.3f },
        };
        d.content = () =>
        {
            AddGrandMarket(29.0f, 9.2f);
            AddPlaza(25f, 5f);
        };
        P("bridge2", "east", 15.4f, 6.0f, 2500, "pad_animal", "hen");       // (on its bridge, like every island's pad)

        // the hen house and its yard, in the north-west corner of the first piece (bought on its own)
        d = D("hens", Island.Beach);
        d.content = () => AddHenHouse(20.7f, 9.3f);
        padDefs.Add(new PadDef { id = "hens", requires = "bridge2", pos = new Vector3(20.7f, 0, 7.6f), cost = Balance.HenHouseCost, cur = Cur.Coin, onLand = true, title = "coop", icon = "hen" });

        d = D("cow", Island.Beach);
        d.plots = new[] { R(18, -8, 7, 7) };
        d.paths = new[] { new[] { 19.3f, -1.6f, 25f, -1.6f } };
        d.content = () => AddCowPen(21.5f, -5.5f);
        P("cow", "bridge2", 21.5f, -2.1f, 30000, "cow_pen", "cow");

        // the dairy turns milk into cheese; it is built on the first piece, by the road down to the cows
        d = D("cow_fac", Island.Beach);
        d.content = () => AddFactory(Balance.Dairy, 20.6f, 2.2f, -90f);      // its front, its counter and its ring face the road to the east
        padDefs.Add(new PadDef { id = "cow_fac", requires = "cow", pos = new Vector3(20.6f, 0, 2.2f), cost = 50000, cur = Cur.Coin, onLand = true, title = "fac" + Balance.Dairy, icon = "item" + (int)Item.Cheese });

        // the sheep paddock (its id is from the days when this piece of land was just called "snow")
        d = D("snow", Island.Beach);
        d.plots = new[] { R(25, -8, 7, 7) };
        d.paths = new[] { new[] { 25f, -1f, 25f, -1.6f, 31f, -1.6f } };
        d.content = () => AddSheepPen(28.5f, -5.5f);
        P("snow", "bridge2", 28.5f, -2.1f, 24000, "sheep_pen", "sheep");

        // ================================================================ wheat island (clay): one island sold piece by piece.
        // The field with its tractor and silo is in the south; the yard in the north holds the mill and the bakery side by side.
        d = D("wheat", Island.Clay);
        d.plots = new[] { R(23, 17, 18, 10) };
        d.bridge = R(23, 11, 2, 6); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 24f, 17f, 24f, 20.3f, 25.6f, 20.3f }, new[] { 26.4f, 25.6f, 40.2f, 25.6f } };
        d.content = () => { Posy(40.5f, 26.3f, 3, 33); Posy(23.7f, 26.3f, 1, 20); };
        P("wheat", "snow", 24f, 12.3f, 27000, "pad_wheat", "tractor");
        d = D("wheat_f", Island.Clay);
        d.content = AddWheat;
        padDefs.Add(new PadDef { id = "wheat_f", requires = "wheat", pos = new Vector3(33.6f, 0, 21.4f), cost = 25000, cur = Cur.Coin, onLand = true, title = "wheat_farm", icon = "item" + (int)Item.Wheat });
        // extra land for the wheat field, added when the field is expanded from the wheat farm panel
        d = D("wheat_x1", Island.Clay); d.plots = new[] { R(26, 15, 15, 2) };
        d = D("wheat_x2", Island.Clay); d.plots = new[] { R(26, 13, 15, 2) };

        // the yard, west half: the mill grinds the wheat into flour
        d = D("wheat_f_fac", Island.Clay);
        d.plots = new[] { R(23, 27, 9, 8) };
        d.paths = new[] { new[] { 27.4f, 25.6f, 27.4f, 29.3f }, new[] { 24.2f, 29.3f, 32f, 29.3f } };
        d.content = () =>
        {
            AddFactory(Balance.Mill, 27.6f, 32.2f);
            Prop(Models.Barrel, Mats.Toon, 24.2f, 33.9f, 30); Prop(Models.Barrel, Mats.Toon, 24.9f, 34.2f, 100, 0.85f);
            Posy(31.0f, 34.2f, 3, 35);
            Prop(Models.HayBale, Mats.Toon, 30.2f, 27.6f, 20, 0.9f, 0.4f); Prop(Models.HayBale, Mats.Toon, 31.1f, 27.5f, 80, 0.85f, 0.4f);
            Prop(Models.Sunflowers(2), Mats.Plant, 29.2f, 28.0f, 0, 1.2f); Prop(Models.Sunflowers(4), Mats.Plant, 32.2f, 27.9f, 90, 1.2f);
            Prop(Models.Flowers(19), Mats.Plant, 24.0f, 28.0f);
        };
        padDefs.Add(new PadDef { id = "wheat_f_fac", requires = "wheat_f", pos = new Vector3(27.4f, 0, 26.0f), cost = 90000, cur = Cur.Coin, onLand = true, title = "fac" + Balance.Mill, icon = "item" + (int)Item.Flour });

        // the yard, east half: the bakery and a market stall for what it bakes
        d = D("bakery", Island.Clay);
        d.plots = new[] { R(32, 27, 9, 8) };
        d.paths = new[] { new[] { 32f, 29.3f, 39.8f, 29.3f }, new[] { 36.4f, 25.6f, 36.4f, 29.3f } };
        d.content = () =>
        {
            AddBakery(34.2f, 32.6f);
            AddMarket(39.3f, 32.4f);
            Prop(Models.HayBale, Mats.Toon, 40.0f, 27.9f, 30, 0.95f, 0.4f); Posy(39.2f, 28.3f, 0, 37);
            Prop(Models.Flowers(9), Mats.Plant, 32.6f, 34.4f);
            Prop(Models.Flowers(10), Mats.Plant, 37.3f, 34.4f);
            Posy(33.0f, 28.1f, 0, 21);
        };
        padDefs.Add(new PadDef { id = "bakery", requires = "wheat_f_fac", pos = new Vector3(36.4f, 0, 26.0f), cost = 50000, cur = Cur.Coin, onLand = true, title = "bakery", icon = "item" + (int)Item.Bread });

        // ================================================================ grape island (savanna): vineyard and grape juice factory
        d = D("grape", Island.Savanna);
        d.plots = new[] { R(34, 0, 10, 10) };
        d.bridge = R(32, 3, 2, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { 34f, 4f, 44f, 4f }, new[] { 39f, 0f, 39f, 4f } };
        d.content = () =>
        {
            Prop(Models.Rock(10), Mats.Toon, 35.0f, 1.2f, 60);
            Prop(Models.Bush(12), Mats.Plant, 36.7f, 2.3f, 30, 0.7f);
            Posy(36.4f, 0.9f, 3, 32);
        };
        P("grape", "cow", 33f, 4f, 170000, "pad_grape", "item" + (int)Item.Grape);
        T("grape", Item.Pomegranate, 43.0f, 2.0f, 25, 14000, -1.9f, -0.6f);
        F("grape", Item.Grape, 35.2f, 5.8f, 3.2f, 3.2f, 100000, "grape_f");
        Fac("grape", 0, 41.3f, 7.7f, 125000);

        // ================================================================ sugar beet island (mint, big): a large field and the sugar factory.
        // (It was the watermelon island: its ids are from then. The watermelons grow on an island of their own further north.)
        d = D("melon", Island.Mint);
        d.plots = new[] { R(47, -1, 12, 12) };
        d.bridge = R(44, 3, 3, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { 47f, 4f, 58f, 4f } };
        d.content = () =>
        {
            Posy(53.4f, 2.6f, 0, 22);
            Prop(Models.Flowers(11), Mats.Plant, 49.2f, 1.2f);
            Prop(Models.Flowers(18), Mats.Plant, 52.8f, 0.4f);
            Prop(Models.Bush(13), Mats.Plant, 51.2f, 1.9f, 200, 0.7f);
            Prop(Models.Rock(14), Mats.Toon, 48.2f, 2.4f, 20);
            Tufts(47, -1, 12, 4, 10);
        };
        P("melon", "grape", 45.4f, 4f, 420000, "pad_beet", "item" + (int)Item.SugarBeet);
        T("melon", Item.Lemon, 57.4f, 1.4f, 20, 20000, -1.9f, -0.7f);
        F("melon", Item.SugarBeet, 48.0f, 5.5f, 5.4f, 4.5f, 230000, "melon_f");
        Fac("melon", 5, 56.2f, 7.9f, 300000);

        // ================================================================ watermelon island (blossom), north of the sugar beet island: the big
        // watermelon field and the melon juice factory (both stood on the island to the south before)
        d = D("wmelon", Island.Blossom);
        d.plots = new[] { R(46, 15, 12, 10) };
        d.bridge = R(51, 11, 2, 4); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 52f, 15f, 52f, 17.3f }, new[] { 47f, 17.3f, 57.2f, 17.3f }, new[] { 55.3f, 17.3f, 55.3f, 19.2f } };
        d.content = () =>
        {
            Prop(Models.Rock(51), Mats.Toon, 47.0f, 16.0f, 20, 1.0f); Prop(Models.Bush(51), Mats.Plant, 48.4f, 15.8f, 200, 0.8f); Prop(Models.Bush(52), Mats.Plant, 57.4f, 24.3f, 60, 0.75f); Prop(Models.Bush(53), Mats.Plant, 53.6f, 19.3f, 130, 0.6f);
            Prop(Models.Flowers(51), Mats.Plant, 49.8f, 16.1f); Prop(Models.Tulips(4), Mats.Plant, 53.4f, 24.2f); Prop(Models.Flowers(53), Mats.Plant, 57.3f, 18.3f);
            Posy(57.0f, 24.2f, 0, 81); Posy(46.8f, 24.4f, 0, 83);
            Tufts(46, 15, 12, 2, 6);
        };
        P("wmelon", "melon", 52f, 12.6f, 2400000, "pad_wmelon", "item" + (int)Item.Watermelon);
        F("wmelon", Item.Watermelon, 47.2f, 18.7f, 5.4f, 5.4f, 1000000, "wmelon_f");
        Fac("wmelon", 1, 55.4f, 21.6f, 1350000);
        T("wmelon", Item.Raspberry, 56.6f, 15.95f, 43, 110000, -1.95f, 0.05f);        // a raspberry bush by the bridge

        // ================================================================ cotton island (honey), north of the watermelon island: the cotton field and the cloth factory
        d = D("cotton", Island.Honey);
        d.plots = new[] { R(46, 29, 12, 10) };
        d.bridge = R(51, 25, 2, 4); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 52f, 29f, 52f, 31.3f }, new[] { 47f, 31.3f, 57.2f, 31.3f }, new[] { 55.3f, 31.3f, 55.3f, 33.2f } };
        d.content = () =>
        {
            Prop(Models.Rock(55), Mats.Toon, 47.0f, 30.0f, 20, 1.0f); Prop(Models.Bush(55), Mats.Plant, 48.4f, 29.8f, 200, 0.8f); Prop(Models.Bush(56), Mats.Plant, 55.2f, 38.3f, 60, 0.75f); Prop(Models.Bush(57), Mats.Plant, 53.6f, 33.3f, 130, 0.6f);
            Prop(Models.Flowers(55), Mats.Plant, 49.8f, 30.1f); Prop(Models.Tulips(8), Mats.Plant, 53.4f, 38.2f); Prop(Models.Flowers(57), Mats.Plant, 57.3f, 32.3f);
            Prop(Models.HayBale, Mats.Toon, 57.0f, 38.0f, 30, 0.95f, 0.4f); Posy(46.8f, 38.4f, 0, 87);
            Tufts(46, 29, 12, 2, 6);
        };
        P("cotton", "wmelon", 52f, 26.6f, 5500000, "pad_cotton", "item" + (int)Item.Cotton);
        F("cotton", Item.Cotton, 47.2f, 32.7f, 5.4f, 5.4f, 2100000, "cotton_f");
        Fac("cotton", 6, 55.4f, 35.6f, 2900000);
        T("cotton", Item.Currant, 56.6f, 29.95f, 45, 245000, -1.95f, 0.05f);         // a currant bush by the bridge

        // ================================================================ tropical island (lush green), west of the fish farm.
        // A long blue lagoon lies in its middle with a ring road round it. Seven fruit trees (each bought on its own)
        // stand in two rows outside that road: blackberry, cocoa, mango and avocado along the north shore, blueberry,
        // dragon fruit and coconut along the south. East of the lagoon: a hammock between two palms, the market stall
        // with its torches, and a little beach by the bridge. On the north shore the long bridge to the lighthouse
        // starts. (Its id is from the first sketch, when it was a small palm island.)
        d = D("coco", Island.Tropic);
        d.plots = new[] { R(-13, 34, 18, 11) };
        {
            var cove = new List<Vector2Int>();
            for (int lx = -10; lx <= -3; lx++)
                for (int lz = 39; lz <= 41; lz++)
                    if (lz == 40 || (lx > -10 && lx < -3)) cove.Add(new Vector2Int(lx, lz));
            d.lake = cove.ToArray();
        }
        d.bridge = R(5, 40, 2, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[]
        {
            new[] { 5f, 41f, -1.4f, 41f },
            new[] { -1.4f, 41f, -1.4f, 42.9f, -11.8f, 42.9f, -11.8f, 37.6f, -1.4f, 37.6f, -1.4f, 41f },     // round the lagoon
            new[] { 2f, 41f, 2f, 45f },                                                                    // to the lighthouse bridge
            new[] { 1.0f, 41f, 1.0f, 36.7f, 3.2f, 36.7f },                                                 // to the market stall
        };
        d.content = () =>
        {
            AddMarket(3.0f, 38.4f);
            Prop(Models.TikiTorch, Mats.Toon, 1.75f, 39.0f, 0, 1f, 0.12f); Prop(Models.TikiTorch, Mats.Toon, 4.5f, 39.1f, 40, 1f, 0.12f);
            Prop(Models.Barrel, Mats.Toon, 4.6f, 37.9f, 20, 0.9f, 0.25f); Prop(Models.CargoCrate, Mats.Toon, 4.55f, 37.2f, 15, 1.0f);
            // the lagoon: lilies, reeds, rocks on its bank
            Prop(Models.LilyPad, Mats.Toon, -5.4f, 40.7f, 30, 1f, 0f, Island.WaterY + 0.01f); Prop(Models.LilyPad, Mats.Toon, -4.1f, 40.2f, 200, 0.8f, 0f, Island.WaterY + 0.01f);
            Prop(Models.LilyPad, Mats.Toon, -7.6f, 40.2f, 110, 0.75f, 0f, Island.WaterY + 0.01f); Prop(Models.LilyPad, Mats.Toon, -8.8f, 40.8f, 260, 0.9f, 0f, Island.WaterY + 0.01f);
            Prop(Models.Reeds(4), Mats.Plant, -10.2f, 41.3f); Prop(Models.Reeds(5), Mats.Plant, -3.3f, 39.3f); Prop(Models.Reeds(6), Mats.Plant, -9.7f, 39.3f); Prop(Models.Reeds(7), Mats.Plant, -6.4f, 42.2f);
            Prop(Models.Rock(43), Mats.Toon, -2.6f, 41.8f, 60, 1.5f); Prop(Models.Rock(44), Mats.Toon, -10.6f, 39.6f, 200, 1.2f); Prop(Models.Rock(45), Mats.Toon, -6.6f, 38.6f, 120, 1.0f);
            Prop(Models.Flowers(31), Mats.Plant, -2.3f, 39.0f); Prop(Models.Flowers(33), Mats.Plant, -10.9f, 41.9f); Prop(Models.Flowers(35), Mats.Plant, -8.4f, 38.5f); Prop(Models.Flowers(36), Mats.Plant, -4.4f, 42.3f);
            // a hammock between two palms, east of the lagoon
            Prop(Models.Palm(5), Mats.Canopy, -0.55f, 40.1f, 40, 0.8f, 0.25f); Prop(Models.Palm(8), Mats.Canopy, -0.15f, 38.35f, 200, 0.75f, 0.25f);
            { var hm = Models.Make("Hammock", Models.Hammock(1.8f), Mats.Toon, content); hm.transform.position = new Vector3(-0.35f, 0, 39.22f); hm.transform.rotation = Quaternion.Euler(0, 77f, 0); Place(hm.transform); }
            // a little beach by the bridge
            Prop(Models.Parasol, Mats.Toon, 4.1f, 43.0f, 20, 1f, 0.15f); Prop(Models.Surfboards, Mats.Toon, 4.5f, 44.4f, 200, 1f, 0.2f);
            Posy(3.9f, 42.0f, 1, 61); Posy(4.4f, 35.0f, 1, 65); Posy(-12.4f, 40.3f, 1, 71);
            // palms here and there, torches where the two bridges land
            Prop(Models.Palm(11), Mats.Canopy, -0.6f, 44.3f, 120, 0.8f, 0.3f); Prop(Models.Palm(14), Mats.Canopy, 0.0f, 35.0f, 300, 0.7f, 0.3f); Prop(Models.Palm(17), Mats.Canopy, -12.4f, 38.9f, 60, 0.72f, 0.3f);
            Prop(Models.TikiTorch, Mats.Toon, 4.6f, 39.85f, 0, 1f, 0.12f); Prop(Models.TikiTorch, Mats.Toon, 4.6f, 42.15f, 0, 1f, 0.12f);
            Prop(Models.TikiTorch, Mats.Toon, 0.75f, 44.5f, 0, 1f, 0.12f); Prop(Models.TikiTorch, Mats.Toon, 3.25f, 44.5f, 0, 1f, 0.12f);
            Prop(Models.Bush(21), Mats.Plant, -12.5f, 41.8f, 60, 0.7f); Prop(Models.Bush(25), Mats.Plant, 2.6f, 34.6f, 20, 0.6f);
            Prop(Models.Tulips(3), Mats.Plant, 0.2f, 42.2f); Prop(Models.Tulips(6), Mats.Plant, -1.6f, 35.2f); Prop(Models.Flowers(39), Mats.Plant, 3.4f, 40.2f);
            Tufts(-13, 34, 18, 3, 8); Tufts(-13, 43, 14, 2, 5); Tufts(-1, 38, 6, 5, 6);
        };
        P("coco", "ice", 6f, 41f, 15000000, "pad_coco", "item" + (int)Item.Mango);
        // north row: the pads lie in front of the trees, on the ring road's north side
        T("coco", Item.Blackberry, -11.6f, 44.2f, 37, 1400000, 0.1f, -1.95f);
        T("coco", Item.Cocoa, -8.9f, 44.2f, 39, 1100000, 0.1f, -1.95f);
        T("coco", Item.Mango, -6.2f, 44.2f, 33, 1000000, 0.1f, -1.95f);
        T("coco", Item.Avocado, -3.2f, 44.2f, 35, 1100000, 0.1f, -1.95f);
        // south row: the pads lie in front of the trees, by the shore
        T("coco", Item.Blueberry, -11.3f, 36.9f, 41, 1300000, 0.1f, -1.95f);
        T("coco", Item.DragonFruit, -7.4f, 36.9f, 26, 1000000, 0.1f, -1.95f);
        T("coco", Item.Coconut, -3.6f, 36.9f, 31, 820000, 0.1f, -1.95f);

        // ================================================================ the lighthouse, far out to the north of the tropical island: the ending.
        // It stands there from the first day (it used to be scenery), but nothing leads to it. Every island gives a key;
        // with all of them the long bridge can be built from the tropical island's north shore, in stages, each one paid for
        // at the end of the one before. When the last is paid the ending plays (see Ending).
        d = D("light", Island.Rock);
        d.pier = R(-5, 63, 2, 2); d.hasPier = true;         // (no plot: the islet keeps the round, hilly shape it had as scenery; see AddLighthouse)
        d.content = () => AddLighthouse();
        for (int ls = 0; ls < Balance.LightCost.Length; ls++)
        {
            int stage = ls, len = Balance.LightStageLen;
            d = D(LightStage(ls), Island.Rock);
            d.pier = R(1, 45 + ls * len, 2, len); d.hasPier = true;
            d.content = () => AddLightBridge(stage);
            padDefs.Add(new PadDef { id = d.id, requires = ls == 0 ? "coco" : LightStage(ls - 1), pos = new Vector3(2f, ls == 0 ? 0f : 0.1f, ls == 0 ? 44.1f : 45f + ls * len - 0.9f), cost = Balance.LightCost[ls], cur = Cur.Coin, onLand = true,
                title = "light_bridge", icon = "key", keys = ls == 0, noSign = ls > 0 });
        }

        // ================================================================ pineapple island (jungle): pineapple field and the pineapple juice factory
        // (its ids are from the days when chili grew here)
        d = D("chili", Island.Jungle);
        d.plots = new[] { R(34, -14, 13, 12) };            // (it was 11 x 8: it grew to the south, and its field with it)
        d.bridge = R(38, -2, 2, 2); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 39f, -2f, 39f, -4.2f }, new[] { 35f, -4.2f, 46f, -4.2f }, new[] { 41.4f, -4.2f, 41.4f, -9.6f, 43.9f, -9.6f } };
        d.content = () =>
        {
            Prop(Models.Rock(11), Mats.Toon, 46.2f, -13.2f, 20, 1.1f);
            Prop(Models.Bush(12), Mats.Plant, 34.7f, -3.0f, 200, 0.7f);
            Posy(45.6f, -3.0f, 0, 34); Posy(42.4f, -13.2f, 1, 36); Posy(46.0f, -10.4f, 0, 40);
            Posy(36.4f, -2.9f, 3, 38); Prop(Models.Bush(14), Mats.Plant, 36.9f, -2.6f, 80, 0.7f);
            Prop(Models.Palm(21), Mats.Canopy, 34.9f, -5.2f, 30, 0.7f, 0.3f); Prop(Models.Palm(23), Mats.Canopy, 46.3f, -5.6f, 210, 0.75f, 0.3f);
            Prop(Models.Flowers(41), Mats.Plant, 42.6f, -11.6f); Prop(Models.Flowers(43), Mats.Plant, 44.8f, -12.6f);
        };
        P("chili", "grape", 39f, -1f, 1400000, "pad_pine", "item" + (int)Item.Pineapple);
        F("chili", Item.Pineapple, 35.1f, -13.0f, 5.4f, 7.2f, 600000, "chili_f");
        Fac("chili", 2, 44.0f, -7.3f, 880000);
    }

    /// <summary>
    /// The bee garden: the big tree (hives are bought at the ring in front of it), the comb rack, and a fenced
    /// patch of yellow flowers with barrels and honey pots. Only the trunk and the rack are solid.
    /// </summary>
    void AddBeeGarden(float x, float z)
    {
        beeTree = BeeTree.Create(content, new Vector3(x, 0, z));
        Place(beeTree.transform);
        AddObstacle(x, z, 0.55f);
        AddObstacle(beeTree.rackPos.x - 0.5f, beeTree.rackPos.z, 0.3f);
        AddObstacle(beeTree.rackPos.x + 0.5f, beeTree.rackPos.z, 0.3f);
        Prop(Models.GardenFence(7.2f, 6.2f), Mats.Toon, -13f, 19.5f);
        Prop(Models.Barrel, Mats.Toon, x - 1.1f, z + 0.7f, 20); Prop(Models.Barrel, Mats.Toon, x - 0.45f, z + 1.0f, 70, 0.9f); Prop(Models.Barrel, Mats.Toon, x - 1.5f, z + 0.25f, 140, 0.85f);
        Prop(Models.HoneyPot, Mats.Toon, x + 0.85f, z - 0.75f, 0); Prop(Models.HoneyPot, Mats.Toon, x + 1.25f, z - 0.45f, 90, 0.8f);
        // yellow flowers in rows, like a flower bed, along the west and south sides (away from the ring and the rack)
        int n = 0;
        for (float fx = -16.1f; fx <= -14.2f; fx += 0.62f)
            for (float fz = 16.9f; fz <= 21.9f; fz += 0.62f) Prop(Models.Sunflowers(n++ % 6), Mats.Plant, fx + (n % 2) * 0.12f, fz, n * 47, 1.15f);
        for (float fx = -13.6f; fx <= -10.0f; fx += 0.62f)
            for (float fz = 16.8f; fz <= 17.5f; fz += 0.62f) { if (Mathf.Abs(fx - x) < 0.9f) continue; Prop(Models.Sunflowers(n++ % 6), Mats.Plant, fx, fz + (n % 2) * 0.1f, n * 47, 1.1f); }
        Prop(Models.Bush(15), Mats.Plant, -10.2f, 22.2f, 40, 0.75f); Prop(Models.Bush(16), Mats.Plant, -11.4f, 22.3f, 110, 0.6f);
        Posy(-10.3f, 18.2f, 0, 51); Posy(-15.4f, 22.3f, 0, 53);
    }

    /// <summary>A drink factory that is bought separately, on land that is already owned.</summary>
    void Fac(string land, int idx, float x, float z, int cost)
    {
        var d = D(land + "_fac", Island.Meadow);
        d.content = () => AddFactory(idx, x, z);
        padDefs.Add(new PadDef { id = d.id, requires = land, pos = new Vector3(x, 0, z), cost = cost, cur = Cur.Coin, onLand = true, title = "fac" + idx, icon = "item" + (int)Factory.Outputs[idx] });
    }

    /// <param name="yaw">0: the front (and the ring) to the south; -90: to the east.</param>
    void AddFactory(int idx, float x, float z, float yaw = 0f)
    {
        var turn = Quaternion.Euler(0, yaw, 0);
        Vector3 pos = new Vector3(x, 0, z);
        var shelfGo = Models.Make("DrinkShelf", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = pos + turn * new Vector3(1.9f, 0, -1.7f);
        shelfGo.transform.position = sp;
        shelfGo.transform.rotation = turn;
        shelfGo.transform.localScale = new Vector3(1.4f, 1, 1.2f);
        var slots = new Vector3[12];
        for (int i = 0; i < 12; i++) slots[i] = sp + turn * new Vector3((i % 4 - 1.5f) * 0.34f, 0.2f + (i / 8) * 0.24f, ((i / 4) % 2 - 0.5f) * 0.3f);
        var shelf = Producer.Create(content, Factory.Outputs[idx], 0f, sp, slots, 12);
        producers.Add(shelf);
        var fac = Factory.Create(content, idx, pos, shelf, yaw);
        factories.Add(fac);
        Place(fac.transform);
        // the building's footprint (with its tank), turned with it
        Vector3 a = pos + turn * new Vector3(-2.3f, 0, -1.05f), c = pos + turn * new Vector3(1.4f, 0, 1.05f);
        AddBox(Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.z, c.z), Mathf.Max(a.x, c.x), Mathf.Max(a.z, c.z)));
        if (Save.D.workers.Contains(fac.CropIndex)) SpawnWorker(fac.CropIndex, false);
    }

    /// <summary>Everything that can be owned, described for the world map: where it is, what it costs and whether it is open yet.</summary>
    public List<MapArea> MapAreas()
    {
        var list = new List<MapArea>();
        foreach (var d in defs)
        {
            PadDef pd = null;
            foreach (var p in padDefs) if (p.id == d.id) pd = p;
            if (pd == null && d.id != "start" && !d.owned) continue;       // extra plots that are bought from a panel show up once they exist
            if (d.id == "light") continue;                                // (the lighthouse islet is not a piece of the farm)
            var a = new MapArea { id = d.id, plots = d.plots, land = d.plots.Length > 0, color = Mats.Hex(d.biome.top) };
            if (d.hasBridge && d.owned) a.bridge = d.bridge;
            a.state = d.owned ? AreaState.Owned : (pd.requires == null || Owned(pd.requires)) && Progress.Level >= pd.level && (!pd.keys || Keys >= KeysTotal) ? AreaState.Available : AreaState.Locked;
            if (!d.owned && pd != null && Progress.Level < pd.level) a.needLevel = pd.level;
            if (pd != null)
            {
                a.cost = pd.cost;
                a.title = pd.isField ? string.Format(Loc.T("field_of"), Loc.Crop(pd.crop)) : string.IsNullOrEmpty(pd.title) ? Loc.T("map_land") : Loc.T(pd.title);
                a.icon = pd.isField ? Icons.Of(pd.crop) : string.IsNullOrEmpty(pd.icon) ? Icons.Get("block") : Icons.Get(pd.icon);
                a.padPos = pd.pos;
                if (pd.requires != null) foreach (var o in list) if (o.id == pd.requires) a.requiresTitle = o.title;
            }
            else { a.title = Loc.T(d.id == "start" ? "map_home" : d.id == "light" ? "lighthouse" : "map_land"); a.icon = Icons.Get(d.id == "light" ? "key" : "block"); }
            a.pos = a.land ? new Vector3(d.plots[0].x + d.plots[0].width * 0.5f, 0, d.plots[0].y + d.plots[0].height * 0.5f) : a.padPos;
            list.Add(a);
        }
        return list;
    }

    // ---------------------------------------------------------------- keys and the lighthouse bridge
    static readonly RectInt LightRect = new RectInt(-5, 59, 14, 10);
    /// <summary>The lighthouse islet (the model Models.LightIsle, standing at LightIsleAt): where its middle is and how
    /// high the ground is at a point of it (a sand bank with a grassy mound on it; below zero is under water).</summary>
    public static readonly Vector3 LightIsleAt = new Vector3(2f, Island.WaterY, 64f);
    public static float LightHeight(float x, float z)
    {
        float sx = (x - 2f) / 7f, sz = (z - 64f) / 5f, s = 1f - sx * sx - sz * sz;
        float gx = (x - 2.5f) / 5.2f, gz = (z - 64f) / 3.6f, q = 1f - gx * gx - gz * gz;
        float h = s > 0 ? -0.8f + 1.2f * Mathf.Sqrt(s) : -1f;
        if (q > 0) h = Mathf.Max(h, -0.1f + 0.7f * Mathf.Sqrt(q));
        return h + 0.02f;
    }
    /// <summary>Where the lighthouse bridge leaves the tropical island's shore, and where it meets the islet's south shore (it runs north).</summary>
    public static readonly Vector3 LightBridgeFrom = new Vector3(2f, 0, 45f), LightBridgeTo = new Vector3(2f, 0, 45f + Balance.LightCost.Length * Balance.LightStageLen);
    public static string LightStage(int stage) { return "lb" + (stage + 1); }
    /// <summary>An island proper: land that is reached over a bridge of its own.</summary>
    static bool IsIsland(Def d) { return d.hasBridge && d.plots.Length > 0; }
    /// <summary>The islands that give a key each (all but the one the lighthouse bridge starts from).</summary>
    static bool KeyIsland(Def d) { return IsIsland(d) && !d.noKey; }
    public int KeysTotal { get { int n = 0; foreach (var d in defs) if (KeyIsland(d)) n++; return n; } }
    public int Keys { get { int n = 0; foreach (var d in defs) if (KeyIsland(d) && d.owned) n++; return n; } }
    /// <summary>How many stages of the lighthouse bridge are built.</summary>
    public int LightStages { get { int n = 0; while (n < Balance.LightCost.Length && Owned(LightStage(n))) n++; return n; } }
    /// <summary>The bridge reaches the lighthouse.</summary>
    public bool LightOpen => LightStages >= Balance.LightCost.Length;

    /// <summary>The purchase ring of an area, if it is on offer right now.</summary>
    public Pad PadFor(string id) { foreach (var p in pads) if (p.id == id) return p; return null; }

    public Factory FactoryFor(Item crop)
    {
        foreach (var f in factories) if (Factory.Inputs[f.index] == crop) return f;
        return null;
    }
}
