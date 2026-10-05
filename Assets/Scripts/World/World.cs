using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The whole map as data: plots of land (each with its own ground), bridges, paths and what
/// stands on them, plus the purchase pads that unlock each piece. Change the game here.
/// </summary>
public partial class World : MonoBehaviour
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
}
