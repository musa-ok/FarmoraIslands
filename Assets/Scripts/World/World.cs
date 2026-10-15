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
        public bool noKey;          // an island that gives no key (the tropical island, where the lighthouse bridge starts)
        public float[][] paths = new float[0][];
        public Action content;
        public bool owned;
    }

    class PadDef { public string id, requires, title, icon; public Vector3 pos; public int cost, reward, level;      // level: the player level it is offered from
        public bool keys;           // it is offered only once every island's key has been found
        public bool noSign;         // no signpost over the pad (a tree's pad: the tree beside it says what it is)
        public Cur cur; public bool onLand; public bool isField; public Item crop; }
    struct BridgeInfo { public Rect rect; public bool alongZ; }
    class Chunk { public RectInt rect; public Island.Biome biome; public MeshFilter mf; public bool far; }      // far: the lighthouse islet (in sight, but not part of the farm until the bridge reaches it)

    public readonly Island island = new Island();
    public readonly List<Pad> pads = new List<Pad>();
    public readonly List<Field> fields = new List<Field>();
    public readonly List<Market> markets = new List<Market>();
    public readonly List<FruitTree> trees = new List<FruitTree>();           // the trees that were bought (the others only stand there)
    public readonly List<FruitTree> lockedTrees = new List<FruitTree>();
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
    public GuideArrow guide;
    public readonly List<Factory> factories = new List<Factory>();
    public Kennel kennel;                                         // on the home island: pets are bought and chosen there
    public Pet pet;                                               // the pet that is out with the farmer, if any
    public LockedSite harborPreview;                              // the dark pier that stands there before the harbour is bought
    public Harbor harbor;                                         // the pier and the cargo ship (home island)
    public readonly List<Mine> mines = new List<Mine>();
    public LockedSite lightGate;                                  // the first stretch of the lighthouse bridge, dark and padlocked until every key is found
    readonly Dictionary<string, IslandPreview> previews = new Dictionary<string, IslandPreview>();     // the land that can be bought next, shown dark
    public int PreviewCount => previews.Count;
    public Lighthouse lighthouse;                                 // at the end of the long bridge (the ending)
    public BeeTree beeTree;                                       // the bee garden's tree (hives are bought at its ring)
    readonly List<Rect> boxes = new List<Rect>();                // solid rectangles (paddock)
    public Bounds ownedBounds;

    readonly List<Def> defs = new List<Def>();
    readonly List<PadDef> padDefs = new List<PadDef>();
    /// <summary>The purchase that must be made before this one (null for the first ones).</summary>
    public string RequiresOf(string id) { foreach (var p in padDefs) if (p.id == id) return p.requires; return null; }
    /// <summary>What a purchase costs in all (whether its pad is out yet or not).</summary>
    public int CostOf(string id) { foreach (var p in padDefs) if (p.id == id) return p.cost; return 0; }
    readonly List<Vector3> obstacles = new List<Vector3>();     // x, z, radius
    readonly List<BridgeInfo> bridges = new List<BridgeInfo>();
    readonly List<Chunk> chunks = new List<Chunk>();
    Transform land, content;
    bool animate;
    float popDelay, gemT = 14f, luckT = 75f;
}
