using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The whole map as data: plots of land (each with its own ground), bridges, paths and what
/// stands on them, plus the purchase pads that unlock each piece. Change the game here.
/// </summary>
public class World : MonoBehaviour
{
    class Def
    {
        public string id;
        public RectInt[] plots = new RectInt[0];
        public Island.Biome biome = Island.Meadow;
        public Vector2Int[] lake = new Vector2Int[0];
        public RectInt pier; public bool hasPier;
        public RectInt bridge; public bool hasBridge, bridgeAlongZ;
        public float[][] paths = new float[0][];
        public Action content;
        public bool owned;
    }

    class PadDef { public string id, requires, title, icon; public Vector3 pos; public int cost, reward; public Cur cur; public bool onLand; public bool isField; public Item crop; }
    struct BridgeInfo { public Rect rect; public bool alongZ; }
    class Chunk { public RectInt rect; public Island.Biome biome; public MeshFilter mf; }

    public readonly Island island = new Island();
    public readonly List<Pad> pads = new List<Pad>();
    public readonly List<Field> fields = new List<Field>();
    public readonly List<Market> markets = new List<Market>();
    public readonly List<FruitTree> trees = new List<FruitTree>();
    public readonly List<Producer> producers = new List<Producer>();
    public readonly List<Worker> workers = new List<Worker>();
    public readonly List<GemPickup> gems = new List<GemPickup>();
    public readonly List<Pen> pens = new List<Pen>();
    public readonly List<Farm> farms = new List<Farm>();
    readonly List<GameObject> tufts = new List<GameObject>();
    public Barn barn;
    public CowPen cowPen;
    public FishingSpot fishing;                                  // the first (lagoon) spot
    public readonly List<FishingSpot> fishings = new List<FishingSpot>();
    public Tractor tractor;
    public WheatField wheat;
    public Bakery bakery;
    public Apiary apiary;
    public GuideArrow guide;
    public readonly List<Factory> factories = new List<Factory>();
    readonly List<Rect> boxes = new List<Rect>();                // solid rectangles (paddock)
    public Bounds ownedBounds;

    readonly List<Def> defs = new List<Def>();
    readonly List<PadDef> padDefs = new List<PadDef>();
    readonly List<Vector3> obstacles = new List<Vector3>();     // x, z, radius
    readonly List<BridgeInfo> bridges = new List<BridgeInfo>();
    readonly List<Chunk> chunks = new List<Chunk>();
    Transform land, content;
    bool animate;
    float popDelay, gemT = 14f, luckT = 75f;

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

    // ================================================================== content helpers
    void Place(Transform t, float scale = 1f)
    {
        if (!animate) { t.localScale = Vector3.one * scale; return; }
        Tw.Pop(t, scale, 0.45f, popDelay);
        popDelay += 0.06f;
    }

    void Prop(Mesh mesh, Material mat, float x, float z, float rot = 0, float scale = 1f, float obstacle = 0f, float y = 0f)
    {
        var go = Models.Make("prop", mesh, mat, content);
        go.transform.position = new Vector3(x, y, z);
        go.transform.rotation = Quaternion.Euler(0, rot, 0);
        Place(go.transform, scale);
        if (obstacle > 0) AddObstacle(x, z, obstacle);
    }

    void Tufts(int x, int z, int w, int h, int n)
    {
        var rnd = new System.Random(x * 73 + z * 19 + 5);
        for (int i = 0; i < n; i++)
        {
            float px = x + 0.5f + (float)rnd.NextDouble() * (w - 1f), pz = z + 0.5f + (float)rnd.NextDouble() * (h - 1f);
            bool inField = false;
            foreach (var f in fields) if (f.Contains(new Vector3(px, 0, pz), 0.35f)) inField = true;
            if (inField) continue;
            var go = Models.Make("tuft", Models.Tuft(i % 4), Mats.Plant, content, false);
            go.transform.position = new Vector3(px, 0, pz);
            go.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
            go.transform.localScale = Vector3.one * (0.8f + (float)rnd.NextDouble() * 0.6f);
            tufts.Add(go);
        }
    }

    public void AddObstacle(float x, float z, float r)
    {
        obstacles.Add(new Vector3(x, z, r));
        island.Block(new Vector3(x, 0, z), r + 0.15f);
    }

    void AddBox(Rect r)
    {
        boxes.Add(r);
        for (int x = Mathf.FloorToInt(r.xMin); x <= Mathf.FloorToInt(r.xMax); x++)
            for (int z = Mathf.FloorToInt(r.yMin); z <= Mathf.FloorToInt(r.yMax); z++)
                if (r.Contains(new Vector2(x + 0.5f, z + 0.5f))) island.Block(new Vector3(x + 0.5f, 0, z + 0.5f), 0.6f);
    }

    void AddWheat()
    {
        wheat = WheatField.Create(content, new Rect(27.2f, 15.0f, 12.8f, 9.6f));
        Place(wheat.transform);
        var silo = Silo.Create(content, new Vector3(24.7f, 0, 24.3f));
        Place(silo.transform);
        AddObstacle(24.7f, 24.3f, 0.95f);
        tractor = Tractor.Create(content, new Vector3(25.2f, 0, 21.8f), new Rect(23, 13, 24, 14), wheat, silo);
        Place(tractor.transform);
    }

    /// <summary>Three beehives you harvest by hand, a honey stall for the beekeeper's jars and a ring for hiring him.</summary>
    void AddHives(float x, float z)
    {
        var stall = Models.Make("HoneyStand", Models.HoneyStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 2.75f, 0, z + 0.1f);
        stall.transform.position = sp;
        Place(stall.transform);
        AddObstacle(sp.x - 0.4f, sp.z, 0.5f);
        AddObstacle(sp.x + 0.4f, sp.z, 0.5f);
        // eight jars on the counter, four on the shelf behind
        var slots = new Vector3[12];
        for (int i = 0; i < 8; i++) slots[i] = sp + new Vector3((i % 4 - 1.5f) * 0.34f, 0.64f, (i / 4) * 0.26f - 0.28f);
        for (int i = 8; i < 12; i++) slots[i] = sp + new Vector3((i - 9.5f) * 0.34f, 1.02f, 0.34f);
        var prod = Producer.Create(content, Item.Honey, 0f, sp, slots, 12);
        producers.Add(prod);
        apiary = Apiary.Create(content, prod, new Vector3(x + 2.4f, 0, z - 1.6f));
        for (int i = -1; i <= 1; i++)
        {
            Vector3 hp = new Vector3(x + i * 1.05f, 0, z + (i == 0 ? 0.15f : 0f));
            var hive = Hive.Create(content, hp, i + 1);
            hive.transform.rotation = Quaternion.Euler(0, i * 8, 0);
            Place(hive.transform);
            AddObstacle(hp.x, hp.z, 0.38f);
            apiary.hives.Add(hive);
        }
        apiary.Sync(false);
        Bees.Create(content, new Vector3(x, 0, z), 7);
    }

    void AddBakery(float x, float z)
    {
        var shelfGo = Models.Make("BreadShelf", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 2.3f, 0, z - 1.9f);
        shelfGo.transform.position = sp;
        shelfGo.transform.localScale = new Vector3(1.4f, 1, 1.2f);
        var slots = new Vector3[12];
        for (int i = 0; i < 12; i++) slots[i] = sp + new Vector3((i % 4 - 1.5f) * 0.36f, 0.12f + (i / 8) * 0.17f, ((i / 4) % 2 - 0.5f) * 0.3f);
        var shelf = Producer.Create(content, Item.Bread, 0f, sp, slots, 12);
        producers.Add(shelf);
        bakery = Bakery.Create(content, new Vector3(x, 0, z), new Vector3(x - 0.1f, 0, z - 2.2f), shelf);
        Place(bakery.transform);
        AddBox(new Rect(x - 1.45f, z - 1.15f, 2.9f, 2.3f));
    }

    void AddField(Item crop, float x, float z, float w, float h)
    {
        var area = new Rect(x, z, w, h);
        // grass tufts that were growing where the field goes
        for (int i = tufts.Count - 1; i >= 0; i--)
        {
            Vector3 p = tufts[i].transform.position;
            if (p.x > area.xMin - 0.4f && p.x < area.xMax + 0.4f && p.z > area.yMin - 0.4f && p.z < area.yMax + 0.4f) { Destroy(tufts[i]); tufts.RemoveAt(i); }
        }
        var f = Field.Create(content, crop, area);
        fields.Add(f);
        Place(f.transform);
    }

    void AddMarket(float x, float z)
    {
        var stall = Models.Make("Stall", Models.Stall, Mats.Toon, content);
        stall.transform.position = new Vector3(x, 0, z);
        Place(stall.transform);
        var m = Market.Create(content, new Vector3(x, 0, z));
        markets.Add(m);
        Place(m.seller.transform);
        AddObstacle(x - 0.62f, z + 0.1f, 0.72f);
        AddObstacle(x + 0.62f, z + 0.1f, 0.72f);
        AddObstacle(x - 1.2f, z - 0.8f, 0.3f);
    }

    void AddTree(float x, float z, int seed, Item fruit)
    {
        var t = FruitTree.Create(content, new Vector3(x, 0, z), seed, fruit);
        trees.Add(t);
        Place(t.transform);
        AddObstacle(x, z, 0.4f);
    }

    void AddBarn(float x, float z)
    {
        Vector3 sp = new Vector3(x + 2.7f, 0, z - 3.15f);
        var bin = Models.Make("Storage", Models.Storage(Save.D.storeLvl), Mats.Toon, content);
        bin.transform.position = sp;
        Place(bin.transform);
        AddObstacle(sp.x - 0.45f, sp.z, 0.62f);
        AddObstacle(sp.x + 0.45f, sp.z, 0.62f);
        barn = Barn.Create(content, new Vector3(x, 0, z), sp);
        barn.bin = bin.GetComponent<MeshFilter>();
        barn.Refresh();
        Place(barn.transform);
        AddObstacle(x - 0.85f, z + 0.1f, 1.25f);
        AddObstacle(x + 0.85f, z + 0.1f, 1.25f);
        AddObstacle(x, z - 0.2f, 1.3f);
        // workers of factory islands live at their factory and are spawned with it
        foreach (int i in Save.D.workers) if (i < Barn.Crops.Length && Factory.IndexFor(Barn.Crops[i]) < 0) SpawnWorker(i, false);
    }

    Producer Nest(Item item, float interval, Vector3 np, float scale = 1f)
    {
        var nest = Models.Make("Nest", Models.Nest, Mats.Toon, content);
        nest.transform.position = np;
        nest.transform.localScale = new Vector3(scale, 1, scale);
        var slots = new Vector3[12];
        for (int i = 0; i < 12; i++) slots[i] = np + new Vector3((i % 3 - 1) * 0.27f * scale, 0.13f + (i / 6) * 0.14f, ((i / 3) % 2 - 0.5f) * 0.26f * scale);
        var prod = Producer.Create(content, item, interval, np, slots, 6);
        producers.Add(prod);
        return prod;
    }

    void AddCoop(float x, float z)
    {
        var coop = Models.Make("Coop", Models.Coop, Mats.Toon, content);
        coop.transform.position = new Vector3(x, 0, z + 1.0f);
        Place(coop.transform);
        AddObstacle(x, z + 1.0f, 0.85f);
        var nest = Models.Make("Nest", Models.Nest, Mats.Toon, content);
        Vector3 np = new Vector3(x - 1.9f, 0, z + 0.55f);
        nest.transform.position = np;
        nest.transform.localScale = new Vector3(1.5f, 1, 1.3f);
        var slots = new Vector3[16];
        for (int i = 0; i < 16; i++) slots[i] = np + new Vector3((i % 4 - 1.5f) * 0.29f, 0.13f + (i / 8) * 0.14f, ((i / 4) % 2 - 0.5f) * 0.32f);
        var prod = Producer.Create(content, Item.Egg, 16f, np, slots, 6);
        producers.Add(prod);
        pens.Add(Pen.Create(content, 0, new Rect(x - 4.4f, z - 0.9f, 3.4f, 1.2f), prod, new Vector3(x - 0.6f, 0, z + 1.7f)));
    }

    /// <summary>Ducks and geese share the lagoon; one ring opens the farm panel (buy birds, hire a farm hand).</summary>
    void AddFowlFarm()
    {
        var farm = Farm.Create(content, 0, new Vector3(13.4f, 0, 26.9f), new Vector3(14.6f, 0, 25.9f));
        var duckHouse = Models.Make("DuckHouse", Models.DuckHouse, Mats.Toon, content);
        duckHouse.transform.position = new Vector3(8.0f, 0, 33.0f);
        Place(duckHouse.transform);
        AddObstacle(8.0f, 33.0f, 0.7f);
        var gooseHouse = Models.Make("GooseHouse", Models.DuckHouse, Mats.Toon, content);
        gooseHouse.transform.position = new Vector3(17.0f, 0, 33.0f);
        Place(gooseHouse.transform, 1.3f);
        AddObstacle(17.0f, 33.0f, 0.9f);
        var duckNest = Nest(Item.DuckEgg, 22f, new Vector3(9.4f, 0, 26.6f));
        var gooseNest = Nest(Item.GooseEgg, 30f, new Vector3(15.9f, 0, 27.1f), 1.25f);
        var ducks = Pen.Create(content, 1, new Rect(9.9f, 28.8f, 2.4f, 2.4f), duckNest, farm.ringPos, false);
        var geese = Pen.Create(content, 2, new Rect(12.7f, 28.8f, 2.4f, 2.4f), gooseNest, farm.ringPos, false);
        pens.Add(ducks); pens.Add(geese);
        farm.pens.Add(ducks); farm.pens.Add(geese);
        farm.sources.Add(duckNest); farm.sources.Add(gooseNest);
        farms.Add(farm);
        farm.Sync(false);
    }

    /// <summary>Salmon are raised in the ice pool and land in the crate; the pier is for fishing by rod.</summary>
    void AddFishFarm()
    {
        AddFishing(12f, 39.85f);
        fishing.goldBonus = 0.14f;
        var stand = Models.Make("FishCrate", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(15.3f, 0, 38.5f);
        stand.transform.position = sp;
        stand.transform.localScale = new Vector3(1.4f, 1, 1.2f);
        var slots = new Vector3[16];
        for (int i = 0; i < 16; i++) slots[i] = sp + new Vector3((i % 4 - 1.5f) * 0.34f, 0.14f + (i / 8) * 0.16f, ((i / 4) % 2 - 0.5f) * 0.3f);
        var crate = Producer.Create(content, Item.Salmon, 30f, sp, slots, 8);
        producers.Add(crate);
        var farm = Farm.Create(content, 1, new Vector3(9.4f, 0, 38.5f), new Vector3(16.9f, 0, 38.0f));
        farm.crate = crate;
        farm.pool = new Rect(10.3f, 41.2f, 4.4f, 2.2f);
        farm.sources.Add(crate);
        farms.Add(farm);
        farm.Sync(false);
        // net floats marking the pens in the pool
        for (int i = 0; i < 6; i++)
        {
            var fl = Models.Make("float", Models.Bobber, Mats.Toon, content, false);
            fl.transform.position = new Vector3(10.2f + (i % 3) * 2.2f, Island.WaterY + 0.03f, 41.4f + (i / 3) * 1.9f);
        }
    }

    void AddFishing(float x, float z)
    {
        var pier = Models.Make("Pier", Models.Pier, Mats.Toon, content);
        pier.transform.position = new Vector3(x, 0.0f, z);
        Place(pier.transform);
        fishing = FishingSpot.Create(content, new Vector3(x, 0, z + 0.55f), new Vector3(x, 0, z + 2.5f));
        fishings.Add(fishing);
        var ring = Models.Make("ring", Models.Circle, Mats.Flat, content, false);
        ring.transform.position = new Vector3(x, 0.1f, z + 0.55f);
        ring.transform.localScale = new Vector3(0.75f, 1, 0.75f);
    }

    /// <summary>
    /// A roomy paddock: fences on three sides, open towards the path. Each cow is a single round
    /// obstacle with a wide gap to the next one, so you can walk right up to them and never get wedged.
    /// </summary>
    void AddCowPen(float x, float z)
    {
        const float w = 7.6f, d = 3.8f;
        var pen = Models.Make("Paddock", Models.Paddock(w, d), Mats.Toon, content);
        pen.transform.position = new Vector3(x, 0, z);
        pen.transform.rotation = Quaternion.Euler(0, 180, 0);          // open side to the north
        Place(pen.transform);
        AddBox(new Rect(x - w * 0.5f, z - d * 0.5f - 0.1f, w, 0.2f));
        AddBox(new Rect(x - w * 0.5f - 0.1f, z - d * 0.5f, 0.2f, d));
        AddBox(new Rect(x + w * 0.5f - 0.1f, z - d * 0.5f, 0.2f, d));
        var trough = Models.Make("Trough", Models.Trough, Mats.Toon, content);
        trough.transform.position = new Vector3(x - 1.2f, 0, z - 1.5f);
        Place(trough.transform);
        var stand = Models.Make("MilkStand", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 2.0f, 0, z + 3.1f);
        stand.transform.position = sp;
        stand.transform.localScale = new Vector3(1.5f, 1, 1.2f);
        var slots = new Vector3[10];
        for (int i = 0; i < 10; i++) slots[i] = sp + new Vector3((i % 5 - 2f) * 0.27f, 0.12f, (i / 5 - 0.5f) * 0.3f);
        var prod = Producer.Create(content, Item.Milk, 0f, sp, slots, 10);
        producers.Add(prod);
        Vector3 mp = new Vector3(x + 3.7f, 0, z + 3.0f);
        cowPen = CowPen.Create(content, new Vector3(x, 0, z - 0.4f), prod, new Vector3(x - 2.7f, 0, z + 3.1f), mp);
    }

    public bool WorkerUnlocked(int i)
    {
        foreach (var f in fields) if (f.crop == Barn.Crops[i]) return true;
        return false;
    }

    public bool HasWorker(Item crop)
    {
        foreach (var w in workers) if (w.crop == crop) return true;
        return false;
    }

    public void SpawnWorker(int i, bool fx)
    {
        bool needsFactory = Factory.IndexFor(Barn.Crops[i]) >= 0;
        Factory fac = needsFactory ? FactoryFor(Barn.Crops[i]) : null;
        if (needsFactory ? fac == null : barn == null) return;
        Vector3 at = fac != null ? fac.home : barn.door + new Vector3((i % 5 - 2f) * 0.5f, 0, 0);
        var w = Worker.Create(content, i, at);
        w.factory = fac;
        workers.Add(w);
        if (fx) { Tw.Pop(w.transform, 0.92f, 0.45f); Fx.Confetti(at + Vector3.up, 30); Sfx.Hire(); }
    }

    public Market NearestMarket(Vector3 p)
    {
        Market best = null; float bd = float.MaxValue;
        foreach (var m in markets) { float d = (m.sellPos - p).sqrMagnitude; if (d < bd) { bd = d; best = m; } }
        return best;
    }

    // ================================================================== building / unlocking
    public void Build()
    {
        land = new GameObject("Land").transform; land.SetParent(transform, false);
        content = new GameObject("Content").transform; content.SetParent(transform, false);
        Define();
        PruneSave();
        Own("start", false);
        foreach (var d in defs) if (d.id != "start" && Save.D.unlocked.Contains(d.id)) Own(d.id, false);
        Rebuild();
        RefreshPads(false);
        guide = GuideArrow.Create(transform);
    }

    /// <summary>Forgets saved purchases of things that are no longer on the map (after an update that changed it).</summary>
    public int PruneSave()
    {
        int n = Save.D.unlocked.RemoveAll(id => Find(id) == null);
        n += Save.D.pads.RemoveAll(p => p == null || Find(p.id) == null);
        if (n > 0) Save.Dirty();
        return n;
    }

    Def Find(string id) { foreach (var d in defs) if (d.id == id) return d; return null; }
    public bool Owned(string id) { var d = Find(id); return d != null && d.owned; }

    void Own(string id, bool anim)
    {
        Def d = Find(id);
        if (d == null || d.owned) return;
        d.owned = true;
        animate = anim; popDelay = anim ? 0.55f : 0f;
        foreach (var r in d.plots)
        {
            island.AddLand(r);
            foreach (var c in d.lake) island.RemoveLand(c.x, c.y);
            if (d.hasPier) island.AddWalk(d.pier);
            var go = Models.Make("Plot_" + id, null, Mats.Ground, land);
            chunks.Add(new Chunk { rect = r, biome = d.biome, mf = go.GetComponent<MeshFilter>() });
            if (anim)
            {
                Transform tr = go.transform;
                tr.localPosition = new Vector3(0, -1.4f, 0);
                Tw.Run(0.7f, k => tr.localPosition = new Vector3(0, -1.4f * (1 - k), 0), null, 0, Tw.OutBack, tr);
            }
        }
        if (d.hasBridge)
        {
            island.AddWalk(d.bridge);
            bridges.Add(new BridgeInfo { rect = new Rect(d.bridge.x, d.bridge.y, d.bridge.width, d.bridge.height), alongZ = d.bridgeAlongZ });
            float len = d.bridgeAlongZ ? d.bridge.height : d.bridge.width, wid = d.bridgeAlongZ ? d.bridge.width : d.bridge.height;
            var bg = Models.Make("Bridge", Models.Bridge(len, wid), Mats.Toon, content);
            bg.transform.position = d.bridgeAlongZ ? new Vector3(d.bridge.x + wid * 0.5f, 0, d.bridge.y) : new Vector3(d.bridge.x, 0, d.bridge.y + wid * 0.5f);
            bg.transform.rotation = Quaternion.Euler(0, d.bridgeAlongZ ? 0 : 90, 0);
            if (anim) { Transform tr = bg.transform; tr.localScale = new Vector3(1, 1, 0.001f); Tw.Run(0.5f, k => tr.localScale = new Vector3(1, 1, Mathf.Max(0.001f, k)), null, 0, Tw.OutCubic, tr); }
        }
        foreach (var p in d.paths)
            for (int i = 0; i + 3 < p.Length; i += 2) island.paths.Add(new Vector4(p[i], p[i + 1], p[i + 2], p[i + 3]));
        if (d.content != null) d.content();
        animate = false;
    }

    void Rebuild()
    {
        foreach (var c in chunks)
        {
            var old = c.mf.sharedMesh;
            c.mf.sharedMesh = island.BuildChunk(c.rect, c.biome);
            if (old != null) Destroy(old);
        }
        island.RebuildMap();
        bool first = true;
        foreach (var c in chunks)
        {
            var b = new Bounds(new Vector3(c.rect.center.x, 0, c.rect.center.y), new Vector3(c.rect.width, 1, c.rect.height));
            if (first) { ownedBounds = b; first = false; } else ownedBounds.Encapsulate(b);
        }
    }

    void RefreshPads(bool anim)
    {
        foreach (var pd in padDefs)
        {
            if (Owned(pd.id)) continue;
            if (pd.requires != null && !Owned(pd.requires)) continue;
            bool exists = false;
            foreach (var p in pads) if (p.id == pd.id) exists = true;
            if (exists) continue;
            string title = pd.isField ? string.Format(Loc.T("field_of"), Loc.Crop(pd.crop)) : Loc.T(pd.title);
            var pad = Pad.Create(transform, pd.id, pd.pos, pd.cost, pd.cur, pd.reward, pd.onLand, title, pd.isField ? Icons.Of(pd.crop) : Icons.Get(pd.icon));
            pads.Add(pad);
            if (anim) Tw.Pop(pad.transform, 1f, 0.5f, 1.1f);
        }
    }

    public void CompletePad(Pad pad)
    {
        pads.Remove(pad);
        Vector3 pos = pad.Pos;
        Tw.Shrink(pad.transform, 0.2f, () => Destroy(pad.gameObject));
        Unlock(pad.id, pos);
    }

    public void Unlock(string id, Vector3 fxPos)
    {
        if (Owned(id)) return;
        if (!Save.D.unlocked.Contains(id)) Save.D.unlocked.Add(id);
        Save.Dirty();
        Own(id, true);
        Rebuild();
        RefreshPads(true);
        Sfx.Unlock();
        Def d = Find(id);
        Vector3 c = d.plots.Length > 0 ? new Vector3(d.plots[0].center.x, 0.5f, d.plots[0].center.y) : fxPos;
        Fx.Confetti(fxPos + Vector3.up * 0.5f, 30);
        Fx.Confetti(c, 40);
        Game.I.rig.Shake(0.25f);
        // show new land that is out of view before handing control back
        if (d.plots.Length > 0 && (c - Game.I.player.transform.position).sqrMagnitude > 64f) Game.I.rig.Peek(c, 1.7f);
        if (d.plots.Length > 0) Tw.After(2.6f, () => Ads.MaybeInterstitial("new_land"), this);
        Game.I.hud.Toast(Loc.T(d.plots.Length > 0 ? "new_land" : id.EndsWith("_fac") ? "new_factory" : "new_field"));
    }

    /// <summary>Unlocks everything at once (screenshot bot / debugging).</summary>
    public void UnlockAll()
    {
        foreach (var d in defs)
        {
            if (d.owned) continue;
            if (!Save.D.unlocked.Contains(d.id)) Save.D.unlocked.Add(d.id);
            Own(d.id, false);
        }
        Rebuild();
        for (int i = pads.Count - 1; i >= 0; i--) if (Owned(pads[i].id)) { Destroy(pads[i].gameObject); pads.RemoveAt(i); }
        RefreshPads(false);
    }

    // ================================================================== movement queries
    public float GroundY(Vector3 p)
    {
        for (int i = 0; i < bridges.Count; i++)
        {
            Rect r = bridges[i].rect;
            if (p.x < r.xMin || p.x > r.xMax || p.z < r.yMin || p.z > r.yMax) continue;
            float t = bridges[i].alongZ ? (p.z - r.yMin) / r.height : (p.x - r.xMin) / r.width;
            return Models.BridgeY(t) + 0.02f;
        }
        if (!island.Land(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)) && island.WalkAt(p.x, p.z)) return 0.1f;   // pier planks
        return 0f;
    }

    /// <summary>Moves a body from one point towards another, sliding along coasts and round obstacles.</summary>
    public Vector3 Move(Vector3 from, Vector3 to, float radius)
    {
        Vector3 p = to;
        // a few passes so that being pushed out of one thing never leaves you inside the next
        for (int pass = 0; pass < 3; pass++)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                Vector3 o = obstacles[i];
                float dx = p.x - o.x, dz = p.z - o.y, rr = o.z + radius;
                float d2 = dx * dx + dz * dz;
                if (d2 < rr * rr && d2 > 1e-6f)
                {
                    float dd = Mathf.Sqrt(d2);
                    p.x = o.x + dx / dd * rr; p.z = o.y + dz / dd * rr;
                }
            }
            for (int i = 0; i < boxes.Count; i++)
            {
                Rect b = boxes[i];
                float x0 = b.xMin - radius, x1 = b.xMax + radius, z0 = b.yMin - radius, z1 = b.yMax + radius;
                if (p.x <= x0 || p.x >= x1 || p.z <= z0 || p.z >= z1) continue;
                // inside: leave through the nearest side
                float l = p.x - x0, r = x1 - p.x, d = p.z - z0, u = z1 - p.z;
                float m = Mathf.Min(Mathf.Min(l, r), Mathf.Min(d, u));
                if (m == l) p.x = x0; else if (m == r) p.x = x1; else if (m == d) p.z = z0; else p.z = z1;
            }
        }
        if (!island.CanStand(p.x, p.z))
        {
            if (island.CanStand(p.x, from.z)) p.z = from.z;
            else if (island.CanStand(from.x, p.z)) p.x = from.x;
            else { p.x = from.x; p.z = from.z; }
        }
        p.y = GroundY(p);
        return p;
    }

    void Update()
    {
        // sprinkle the odd gem and lucky horseshoe around the farm
        float dt = Time.deltaTime;
        gemT -= dt; luckT -= dt;
        if (gemT <= 0)
        {
            gemT = UnityEngine.Random.Range(28f, 45f);
            int n = 0; foreach (var g in gems) if (!g.lucky) n++;
            if (n < 2) SpawnPickup(false);
        }
        if (luckT <= 0)
        {
            luckT = UnityEngine.Random.Range(110f, 170f);
            bool any = false; foreach (var g in gems) if (g.lucky) any = true;
            if (!any && markets.Count > 0) SpawnPickup(true);
        }
    }

    public void SpawnPickup(bool lucky)
    {
        for (int tries = 0; tries < 30; tries++)
        {
            float x = UnityEngine.Random.Range(ownedBounds.min.x, ownedBounds.max.x), z = UnityEngine.Random.Range(ownedBounds.min.z, ownedBounds.max.z);
            if (!island.Land(Mathf.FloorToInt(x), Mathf.FloorToInt(z)) || !island.CanStand(x, z, 0.5f)) continue;
            Vector3 p = new Vector3(x, 0, z);
            if ((p - Game.I.player.transform.position).sqrMagnitude < 9f) continue;
            if ((Move(p, p, 0.4f) - p).sqrMagnitude > 0.0001f) continue;
            gems.Add(GemPickup.Create(content, p, lucky));
            return;
        }
    }
}
