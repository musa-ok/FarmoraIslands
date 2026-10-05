using System;
using System.Collections.Generic;
using UnityEngine;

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

    void Define()
    {
        // ================================================================ home island (meadow)
        var d = D("start", Island.Meadow);
        d.plots = new[] { R(0, 0, 9, 7) };
        d.paths = new[] { new[] { 0.9f, 1.9f, 8.1f, 1.9f }, new[] { 3f, 1.9f, 3f, 7f } };
        d.content = () =>
        {
            AddField(Item.Carrot, 4.5f, 3.3f, 4f, 3.2f);
            Prop(Models.Tree(1, false, 0x5FCF6A), Mats.Canopy, 1.25f, 4.7f, 0, 1f, 0.42f);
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
            Prop(Models.Tree(6, false, 0x5FCF6A), Mats.Canopy, 4.25f, 10.2f, 200, 0.75f, 0.3f);
            Prop(Models.Rock(2), Mats.Toon, 4.2f, 7.7f, 200, 0.8f);
        };
        P("market", null, 2.6f, 8.3f, 10, "pad_market", "stall");

        d = D("north", Island.Meadow);
        d.plots = new[] { R(5, 7, 9, 4) };
        d.paths = new[] { new[] { 3f, 8.25f, 9f, 8.25f, 9f, 11f } };
        d.content = () =>
        {
            AddTree(12.2f, 9.3f, 2, Item.Orange);
            Prop(Models.Tree(7, false, 0xF79AC0), Mats.Canopy, 6.4f, 10.1f, 20, 0.95f, 0.4f);
            Prop(Models.Flowers(4), Mats.Plant, 10.3f, 10.4f);
            Prop(Models.Flowers(3), Mats.Plant, 7.8f, 7.6f);
            Prop(Models.Rock(3), Mats.Toon, 7.6f, 9.9f, 120, 0.9f);
            Tufts(5, 7, 9, 4, 10);
        };
        P("north", "market", 7f, 8.3f, 60, "pad_orange", "item" + (int)Item.Orange);

        d = D("east", Island.Meadow);
        d.plots = new[] { R(9, 0, 5, 7) };
        d.paths = new[] { new[] { 8.1f, 1.9f, 9.3f, 1.9f }, new[] { 9f, 8.25f, 11.2f, 8.25f, 11.2f, 6f, 14f, 6f } };
        d.content = () =>
        {
            Prop(Models.Tree(8, false, 0x49B86A), Mats.Canopy, 13.3f, 4.8f, 0, 0.9f, 0.35f);
            Prop(Models.Flowers(5), Mats.Plant, 9.7f, 5.1f);
        };
        P("east", "north", 10.35f, 5.6f, 100);
        F("east", Item.Strawberry, 9.8f, 0.9f, 3.4f, 3.4f, 140);

        d = D("south", Island.Meadow);
        d.plots = new[] { R(0, -6, 9, 6) };
        d.paths = new[] { new[] { 0.9f, 1.9f, 0.9f, -0.6f, 8.1f, -0.6f } };
        d.content = () =>
        {
            Prop(Models.Tree(9, false, 0x5FCF6A), Mats.Canopy, 8.2f, -3.2f, 30, 0.85f, 0.35f);
            Prop(Models.Bush(7), Mats.Plant, 0.6f, -1.6f, 200, 0.7f);
            Prop(Models.Rock(5), Mats.Toon, 8.2f, -5.2f, 70);
            Tufts(0, -6, 9, 6, 8);
        };
        P("south", "east", 4.5f, -1.3f, 250);
        F("south", Item.Potato, 1.2f, -5.2f, 6.4f, 3.4f, 300);

        d = D("grove", Island.Meadow);
        d.plots = new[] { R(-6, 0, 6, 7) };
        d.paths = new[] { new[] { 0.9f, 1.9f, -4.6f, 1.9f } };
        d.content = () =>
        {
            AddTree(-3.1f, 4.4f, 3, Item.Peach);
            Prop(Models.Tree(12, false, 0x5FCF6A), Mats.Canopy, -5.1f, 5.9f, 140, 0.8f, 0.3f);
            Prop(Models.Tree(13, false, 0xF79AC0), Mats.Canopy, -1.0f, 6.0f, 20, 0.7f, 0.3f);
            Prop(Models.Rock(6), Mats.Toon, -5.0f, 0.8f, 10);
            Prop(Models.Bush(6), Mats.Plant, -1.4f, 0.7f, 0, 0.7f);
            Tufts(-6, 0, 6, 7, 7);
        };
        P("grove", "east", -1.35f, 3.4f, 600, "pad_peach", "item" + (int)Item.Peach);

        d = D("far", Island.Meadow);
        d.plots = new[] { R(9, -6, 5, 6) };
        d.paths = new[] { new[] { 8.1f, -0.6f, 9.6f, -0.6f } };
        d.content = () =>
        {
            Prop(Models.Tree(10, false, 0x49B86A), Mats.Canopy, 13.2f, -1.1f, 0, 0.8f, 0.3f);
            Tufts(9, -6, 5, 6, 5);
        };
        P("far", "south", 11.5f, -1.35f, 500);
        F("far", Item.Strawberry, 9.8f, -5.2f, 3.4f, 3.4f, 400);

        // ================================================================ barn island (autumn)
        d = D("bridge1", Island.Autumn);
        d.plots = new[] { R(5, 15, 8, 6) };
        d.bridge = R(8, 11, 2, 4); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 9f, 15f, 9f, 17.1f }, new[] { 6.2f, 17.1f, 11.8f, 17.1f } };
        d.content = () =>
        {
            AddBarn(9f, 19.25f);
            AddTree(6.4f, 16.1f, 21, Item.Apple);
            Prop(Models.Bush(3), Mats.Plant, 12.1f, 20.1f, 10, 0.75f);
            Prop(Models.Bush(4), Mats.Plant, 6.3f, 18.6f, 170, 0.75f);
        };
        P("bridge1", "north", 9f, 12.3f, 400, "pad_barn", "crate");

        // ================================================================ lavender island (heath): lavender, beehives, flower garden
        d = D("lav", Island.Heath);
        d.plots = new[] { R(-6, 14, 8, 8) };
        d.bridge = R(2, 17, 3, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { 6.2f, 17.1f, 5.1f, 18f }, new[] { 2f, 18f, -0.4f, 18f, -0.4f, 20.2f, -5.2f, 20.2f } };
        d.content = () =>
        {
            AddHives(-3.5f, 21.3f);
            AddTree(1.0f, 21.0f, 17, Item.Plum);
            Prop(Models.Flowers(6), Mats.Plant, 0.4f, 16.9f);
            Prop(Models.Flowers(12), Mats.Plant, -0.7f, 15.2f);
            Prop(Models.Flowers(13), Mats.Plant, 1.4f, 19.2f);
            Prop(Models.Flowers(14), Mats.Plant, -5.5f, 19.7f);
            Prop(Models.Flowers(15), Mats.Plant, -0.6f, 19.3f);
            Prop(Models.Flowers(16), Mats.Plant, 0.3f, 14.5f);
            Prop(Models.Bush(9), Mats.Plant, -5.4f, 14.6f, 60, 0.6f);
            Prop(Models.Bush(11), Mats.Plant, 1.5f, 17.0f, 150, 0.55f);
            Prop(Models.Rock(13), Mats.Toon, -0.9f, 16.6f, 40, 0.8f);
            Tufts(-6, 14, 8, 8, 12);
        };
        P("lav", "bridge1", 3.6f, 18f, 500, "pad_lav", "item" + (int)Item.Honey);
        F("lav", Item.Lavender, -5.3f, 14.9f, 4.0f, 4.4f, 600);

        // ================================================================ duck & goose farm (moss, big lagoon)
        d = D("fowl", Island.Moss);
        d.plots = new[] { R(6, 25, 13, 9) };
        var lagoon = new List<Vector2Int>();
        for (int x = 9; x < 16; x++)
            for (int z = 28; z < 32; z++)
                if (!((x == 9 || x == 15) && (z == 28 || z == 31))) lagoon.Add(new Vector2Int(x, z));
        d.lake = lagoon.ToArray();
        d.bridge = R(11, 21, 2, 4); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 12f, 25f, 12f, 26.9f } };
        d.content = () =>
        {
            AddFowlFarm();
            AddTree(17.6f, 26.5f, 22, Item.Pear);
            Prop(Models.LilyPad, Mats.Toon, 10.6f, 30.6f, 30, 1f, 0f, Island.WaterY + 0.01f);
            Prop(Models.LilyPad, Mats.Toon, 14.6f, 29.2f, 200, 0.8f, 0f, Island.WaterY + 0.01f);
            Prop(Models.LilyPad, Mats.Toon, 12.4f, 31.3f, 110, 0.7f, 0f, Island.WaterY + 0.01f);
            Prop(Models.Reeds(1), Mats.Plant, 7.4f, 27.3f);
            Prop(Models.Reeds(2), Mats.Plant, 17.9f, 30.4f);
            Prop(Models.Reeds(3), Mats.Plant, 7.2f, 31.0f);
            Prop(Models.Rock(8), Mats.Toon, 6.8f, 25.7f, 30);
        };
        P("fowl", "bridge1", 12f, 22.3f, 1200, "fowl_farm", "duck");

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
            AddTree(8.6f, 44.0f, 23, Item.Blueberry);
            Prop(Models.Igloo, Mats.Toon, 16.6f, 44.0f, 20, 1f, 1.0f);
            Prop(Models.SnowPine, Mats.Canopy, 17.3f, 41.4f, 60, 0.8f, 0.3f);
            Prop(Models.Snowman, Mats.Toon, 8.0f, 40.4f, 150, 1f, 0.3f);
        };
        P("ice", "fowl", 13f, 35.3f, 2000, "fish_farm", "item" + (int)Item.Salmon);

        // ================================================================ animal island (beach)
        d = D("bridge2", Island.Beach);
        d.plots = new[] { R(18, 0, 7, 8) };
        d.bridge = R(14, 5, 4, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { 18f, 6f, 19.4f, 6f, 19.4f, 3.2f, 24.2f, 3.2f } };
        d.content = () =>
        {
            AddMarket(21.5f, 6.75f);
            AddCoop(23.6f, 1.5f);
            AddTree(24.2f, 6.9f, 7, Item.Coconut);
            Prop(Models.Bush(5), Mats.Plant, 19f, 0.9f, 30, 0.8f);
        };
        P("bridge2", "east", 15.3f, 4.0f, 1000, "pad_animal", "hen");

        d = D("cow", Island.Beach);
        d.plots = new[] { R(18, -8, 9, 8) };
        d.paths = new[] { new[] { 19.4f, 3.2f, 19.4f, -1.0f, 23.4f, -1.0f } };
        d.content = () => AddCowPen(22.3f, -4.6f);
        P("cow", "bridge2", 21.5f, -1.5f, 1800, "cow_pen", "cow");

        d = D("snow", Island.Beach);
        d.plots = new[] { R(18, 8, 7, 6) };
        d.paths = new[] { new[] { 19.4f, 6f, 19.4f, 9.2f } };
        d.content = () =>
        {
            Prop(Models.Palm(9), Mats.Canopy, 19.0f, 12.9f, 40, 0.65f, 0.25f);
            Prop(Models.Cactus(1), Mats.Toon, 24.3f, 13.2f, 60, 0.9f, 0.3f);
            Prop(Models.Rock(7), Mats.Toon, 19.0f, 10.4f, 165);
        };
        P("snow", "bridge2", 23.6f, 9.35f, 1400);
        F("snow", Item.Cotton, 20.2f, 9.6f, 4.2f, 3.4f, 1000);

        d = D("ceast", Island.Beach);
        d.plots = new[] { R(25, 0, 6, 8) };
        d.paths = new[] { new[] { 24.2f, 3.2f, 25.6f, 3.2f } };
        d.content = () => Prop(Models.Palm(8), Mats.Canopy, 30.3f, 7.3f, 100, 0.6f, 0.25f);
        P("ceast", "bridge2", 26.4f, 4.3f, 2000);
        F("ceast", Item.Pineapple, 26f, 0.9f, 4.1f, 6.3f, 1600);

        // ================================================================ wheat island (clay, big): wheat for the tractor, cocoa for the bakery
        d = D("wheat", Island.Clay);
        d.plots = new[] { R(23, 17, 24, 10) };
        d.bridge = R(23, 14, 2, 3); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 24f, 17f, 24f, 20.3f, 25.6f, 20.3f }, new[] { 26.4f, 25.6f, 40.4f, 25.6f } };
        d.content = () =>
        {
            // orchard east of the wheat
            AddTree(42.4f, 23.4f, 24, Item.Fig);
            AddTree(45.2f, 20.6f, 16, Item.Banana);
            Prop(Models.Tree(28, false, 0x8BCB5A), Mats.Canopy, 42.3f, 19.2f, 0, 0.9f, 0.4f);
            Prop(Models.Tree(29, false, 0x6FB86A), Mats.Canopy, 45.6f, 24.6f, 0, 0.8f, 0.35f);
            Prop(Models.Bush(14), Mats.Plant, 44.0f, 22.2f, 60, 0.7f);
            Prop(Models.Flowers(19), Mats.Plant, 43.8f, 18.4f);
            Prop(Models.Flowers(20), Mats.Plant, 46.2f, 22.6f);
            Prop(Models.Rock(9), Mats.Toon, 46.2f, 17.7f, 100);
            Prop(Models.Cactus(3), Mats.Toon, 41.7f, 25.6f, 20, 0.8f, 0.3f);
        };
        P("wheat", "snow", 24f, 15.3f, 1600, "pad_wheat", "tractor");
        d = D("wheat_f", Island.Clay);
        d.content = AddWheat;
        padDefs.Add(new PadDef { id = "wheat_f", requires = "wheat", pos = new Vector3(33.6f, 0, 21.4f), cost = 1400, cur = Cur.Coin, onLand = true, title = "wheat_farm", icon = "item" + (int)Item.Wheat });
        // extra land for the wheat field, added when the field is expanded from the wheat farm panel
        d = D("wheat_x1", Island.Clay); d.plots = new[] { R(26, 15, 15, 2) };
        d = D("wheat_x2", Island.Clay); d.plots = new[] { R(26, 13, 15, 2) };

        // ================================================================ bakery island (blossom)
        d = D("bakery", Island.Blossom);
        d.plots = new[] { R(25, 29, 10, 6) };
        d.bridge = R(29, 27, 2, 2); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 30f, 29f, 30f, 31.3f }, new[] { 27.1f, 31.3f, 33.6f, 31.3f } };
        d.content = () =>
        {
            AddBakery(31.3f, 33.5f);
            AddMarket(27.0f, 33.6f);
            AddTree(34.0f, 34.0f, 14, Item.Cherry);
            Prop(Models.Tree(15, false, 0xFFB7D0), Mats.Canopy, 25.8f, 29.9f, 60, 0.75f, 0.3f);
            Prop(Models.Flowers(9), Mats.Plant, 34.0f, 29.9f);
            Prop(Models.Flowers(10), Mats.Plant, 28.4f, 30.0f);
            Tufts(25, 29, 10, 6, 8);
        };
        P("bakery", "wheat_f", 30f, 28f, 3200, "bakery", "item" + (int)Item.Bread);

        // ================================================================ grape island (savanna): vineyard and grape juice factory
        d = D("grape", Island.Savanna);
        d.plots = new[] { R(34, 0, 10, 9) };
        d.bridge = R(31, 3, 3, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { 34f, 4f, 44f, 4f }, new[] { 39f, 0f, 39f, 4f } };
        d.content = () =>
        {
            AddTree(43.0f, 1.5f, 25, Item.Pomegranate);
            Prop(Models.Rock(10), Mats.Toon, 35.0f, 1.2f, 60);
            Prop(Models.Bush(12), Mats.Plant, 36.7f, 2.3f, 30, 0.7f);
            Prop(Models.Maple(5), Mats.Canopy, 41.2f, 1.6f, 0, 0.7f, 0.3f);
        };
        P("grape", "ceast", 32.4f, 4f, 2600, "pad_grape", "item" + (int)Item.Grape);
        F("grape", Item.Grape, 35.0f, 5.2f, 3.2f, 3.2f, 1800, "grape_f");
        Fac("grape", 0, 41.3f, 7.2f, 2400);

        // ================================================================ watermelon island (mint, big): a large field and the melon juice factory
        d = D("melon", Island.Mint);
        d.plots = new[] { R(47, -1, 12, 11) };
        d.bridge = R(44, 3, 3, 2); d.hasBridge = true; d.bridgeAlongZ = false;
        d.paths = new[] { new[] { 47f, 4f, 58f, 4f } };
        d.content = () =>
        {
            AddTree(57.4f, 0.9f, 20, Item.Lemon);
            Prop(Models.Tree(20, false, 0x6FD9A8), Mats.Canopy, 54.6f, 1.4f, 0, 0.8f, 0.35f);
            Prop(Models.Flowers(11), Mats.Plant, 49.2f, 1.2f);
            Prop(Models.Flowers(18), Mats.Plant, 52.8f, 0.4f);
            Prop(Models.Bush(13), Mats.Plant, 51.2f, 1.9f, 200, 0.7f);
            Prop(Models.Rock(14), Mats.Toon, 48.2f, 2.4f, 20);
            Tufts(47, -1, 12, 4, 10);
        };
        P("melon", "grape", 45.4f, 4f, 3400, "pad_melon", "item" + (int)Item.Watermelon);
        F("melon", Item.Watermelon, 48.0f, 5.2f, 5.4f, 4.5f, 2600, "melon_f");
        Fac("melon", 1, 56.4f, 7.4f, 3000);

        // ================================================================ chili island (volcanic): chili field and the hot sauce factory
        d = D("chili", Island.Volcanic);
        d.plots = new[] { R(35, -10, 10, 8) };
        d.bridge = R(38, -2, 2, 2); d.hasBridge = true; d.bridgeAlongZ = true;
        d.paths = new[] { new[] { 39f, -2f, 39f, -4.2f }, new[] { 36f, -4.2f, 44f, -4.2f } };
        d.content = () =>
        {
            AddTree(36.3f, -3.0f, 26, Item.DragonFruit);
            Prop(Models.Rock(11), Mats.Toon, 44.0f, -3.0f, 20, 1.2f);
            Prop(Models.Rock(12), Mats.Toon, 39.6f, -9.2f, 200, 1.0f);
            Prop(Models.Cactus(4), Mats.Toon, 39.4f, -7.4f, 30, 0.8f, 0.3f);
        };
        P("chili", "grape", 39f, -1f, 4200, "pad_chili", "item" + (int)Item.Chili);
        F("chili", Item.Chili, 35.4f, -9.2f, 3.2f, 3.2f, 2800, "chili_f");
        Fac("chili", 2, 42.4f, -6.0f, 3600);
    }

    /// <summary>A drink factory that is bought separately, on land that is already owned.</summary>
    void Fac(string land, int idx, float x, float z, int cost)
    {
        var d = D(land + "_fac", Island.Meadow);
        d.content = () => AddFactory(idx, x, z);
        padDefs.Add(new PadDef { id = d.id, requires = land, pos = new Vector3(x, 0, z), cost = cost, cur = Cur.Coin, onLand = true, title = "fac" + idx, icon = "item" + (int)Factory.Outputs[idx] });
    }

    void AddFactory(int idx, float x, float z)
    {
        var shelfGo = Models.Make("DrinkShelf", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 1.9f, 0, z - 1.7f);
        shelfGo.transform.position = sp;
        shelfGo.transform.localScale = new Vector3(1.4f, 1, 1.2f);
        var slots = new Vector3[12];
        for (int i = 0; i < 12; i++) slots[i] = sp + new Vector3((i % 4 - 1.5f) * 0.34f, 0.2f + (i / 8) * 0.24f, ((i / 4) % 2 - 0.5f) * 0.3f);
        var shelf = Producer.Create(content, Factory.Outputs[idx], 0f, sp, slots, 12);
        producers.Add(shelf);
        var fac = Factory.Create(content, idx, new Vector3(x, 0, z), shelf);
        factories.Add(fac);
        Place(fac.transform);
        AddBox(new Rect(x - 2.3f, z - 1.05f, 3.7f, 2.1f));
        if (Save.D.workers.Contains(fac.CropIndex)) SpawnWorker(fac.CropIndex, false);
    }

    public Factory FactoryFor(Item crop)
    {
        foreach (var f in factories) if (Factory.Inputs[f.index] == crop) return f;
        return null;
    }
}
