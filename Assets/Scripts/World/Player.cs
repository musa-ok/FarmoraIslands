using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory
{
    public readonly List<Item> items = new List<Item>();
    public int pending;                 // items already flying towards the stack
    public event Action Changed;

    public int Count => items.Count;
    public int Cap => 20 + Save.D.capLvl * 10;
    public bool HasSpace => items.Count + pending < Cap;
    public int Free => Mathf.Max(0, Cap - items.Count - pending);

    public void Add(Item it) { items.Add(it); Fire(); }
    /// <summary>Takes one item of the given kind out of the bag (the topmost one).</summary>
    public bool Remove(Item it)
    {
        for (int i = items.Count - 1; i >= 0; i--) if (items[i] == it) { items.RemoveAt(i); Fire(); return true; }
        return false;
    }

    public static bool Sellable(Item it) { return it != Item.Wheat; }     // wheat is only for baking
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
        foreach (int i in Save.D.carry) if (i >= 0 && i < Models.ItemCount) items.Add((Item)i);
        if (Changed != null) Changed();
    }
}

public enum ActionKind { None, Seed, Scythe, Water, Tree, Milk, Fish, Tractor, Honey }

public class Player : MonoBehaviour
{
    public Character ch;
    public StackView stack;
    public readonly Inventory inv = new Inventory();
    public ActionKind action;
    public Item actionItem;
    public FruitTree nearTree;
    public Cow nearCow;
    public FishingSpot nearFishing;
    public Tractor riding, nearTractor;
    public Hive nearHive;
    public bool frozen;
    public bool actionHeld;
    public bool autoAct;        // test bot: switches the offered tool on by itself
    public bool toolOn;         // a field tool is switched on and works as the player walks
    public ActionKind tool;
    Field toolField;
    GameObject held;

    Vector3 vel;
    float actCd, dustT, fullT, saveT;
    GameObject bike;
    int shownVehicle = -2;
    static readonly float[] VehSpeed = { 1.25f, 1.4f, 1.55f, 1.75f };
    public static readonly int[] VehCost = { 25, 50, 90, 150 };
    public static float VehicleSpeed(int i) { return i < 0 ? 1f : VehSpeed[Mathf.Clamp(i, 0, VehSpeed.Length - 1)]; }
    Field actField;
    public Field OnField => actField;

    public Vector3 Chest => transform.position + new Vector3(0, 0.75f, 0);
    public bool Moving => vel.sqrMagnitude > 0.35f;
    /// <summary>Riding one of the owned vehicles (not the tractor).</summary>
    public bool Boosted => Save.D.vehicle >= 0 && riding == null;

    public static Player Create(Transform parent)
    {
        var ch = Character.Create("Player", Character.Costumes[Mathf.Clamp(Save.D.costume, 0, Character.Costumes.Length - 1)]);
        ch.transform.SetParent(parent, false);
        var p = ch.gameObject.AddComponent<Player>();
        p.ch = ch;
        p.stack = ch.back.gameObject.AddComponent<StackView>();
        p.inv.Changed += () => p.stack.Sync(p.inv.items);
        p.inv.Load();
        p.bike = Models.Make("Vehicle", Models.Scooter, Mats.Toon, ch.transform);
        p.bike.SetActive(false);
        return p;
    }

    public void SayFull()
    {
        if (fullT > 0) return;
        fullT = 1.6f;
        Fx.Float(Chest + Vector3.up * 0.9f, Loc.T("full"), Mats.Hex(0xFF5A5A), 0.8f);
        Sfx.Error();
    }

    /// <summary>Gets on an owned vehicle (-1 = walk).</summary>
    public void SetVehicle(int i)
    {
        Save.D.vehicle = i; Save.Dirty();
        Fx.Dust(transform.position, 6, 0.4f);
        if (i >= 0) Fx.Sparkle(Chest, Color.white, 10, 0.6f);
    }

    static ActionKind ToolFor(Field f)
    {
        return f.phase == Field.Phase.Plant ? ActionKind.Seed : f.phase == Field.Phase.Water ? ActionKind.Water : f.phase == Field.Phase.Harvest ? ActionKind.Scythe : ActionKind.None;
    }

    /// <summary>
    /// The action button on a field switches the matching tool on (seed bag, watering can or scythe).
    /// While it is on, walking over the field works the four cells around the player (the 2 x 2 block
    /// you stand in the middle of). It switches itself off when that step is finished for the whole field.
    /// </summary>
    public void ToggleTool()
    {
        if (toolOn) { StopTool(); return; }
        if (actField == null || action == ActionKind.None) return;
        toolOn = true; tool = action; toolField = actField;
        Mesh m = tool == ActionKind.Scythe ? Models.Scythe : tool == ActionKind.Seed ? Models.SeedBag : Models.WateringCan;
        if (held == null) held = Models.Make("tool", m, Mats.Toon, ch.hand);
        held.GetComponent<MeshFilter>().sharedMesh = m;
        held.transform.localPosition = tool == ActionKind.Scythe ? new Vector3(0, -0.02f, 0.05f) : new Vector3(0, -0.12f, 0.04f);
        held.transform.localRotation = tool == ActionKind.Scythe ? Quaternion.Euler(-150f, 0, 0) : tool == ActionKind.Seed ? Quaternion.Euler(180f, 0, 0) : Quaternion.Euler(200f, 0, 0);
        held.SetActive(true);
        Tw.Pop(held.transform, tool == ActionKind.Scythe ? 1.25f : 0.9f, 0.25f);
        Sfx.Tap();
    }

    public void StopTool()
    {
        toolOn = false; toolField = null;
        if (held != null) held.SetActive(false);
    }

    void UseTool()
    {
        Field f = toolField;
        Vector3 pos = transform.position;
        int want = f.WorkState, done = 0;
        bool full = false;
        for (int i = 0; i < f.cells.Length; i++)
        {
            var c = f.cells[i];
            if (c.state != want) continue;
            if (Mathf.Abs(c.pos.x - pos.x) >= f.cell || Mathf.Abs(c.pos.z - pos.z) >= f.cell) continue;
            if (tool == ActionKind.Scythe)
            {
                if (!inv.HasSpace) { full = true; continue; }
                if (!f.Harvest(c)) continue;
                Item crop = f.crop;
                inv.pending++;
                Fx.Bits(c.pos + Vector3.up * 0.45f, Mats.Hex(0x6BD653), 5);
                Fx.Fly(Models.ItemMesh(crop), Mats.Toon, c.pos + Vector3.up * 0.5f, () => stack.TopWorld, 0.28f, 0.9f, 1.15f, () => { inv.pending--; inv.Add(crop); ch.Punch(); }, done * 0.025f);
                Game.I.AddCropXp(crop, 1);
            }
            else if (tool == ActionKind.Seed)
            {
                if (!f.Plant(c)) continue;
                Fx.Dust(c.pos + Vector3.up * 0.1f, 2, 0.28f);
                Fx.Bits(c.pos + Vector3.up * 0.1f, Mats.Hex(0xC9652B), 3, 1.5f, 0.08f);
            }
            else
            {
                if (!f.Water(c)) continue;
                Fx.Water(c.pos, 4);
            }
            done++;
        }
        if (full && done == 0) SayFull();
        if (done == 0) return;
        ch.workT = 0.3f;
        if (actCd <= 0)
        {
            actCd = 0.12f;
            if (tool == ActionKind.Scythe) Sfx.Cut(); else if (tool == ActionKind.Seed) Sfx.Plant(); else Sfx.Water();
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var g = Game.I;
        actCd -= dt; fullT -= dt;

        int veh = (riding == null && g.state != Game.State.Mini) ? Save.D.vehicle : -1;     // mini-games are played on foot
        if (veh != shownVehicle)
        {
            shownVehicle = veh;
            bike.SetActive(veh >= 0);
            if (veh >= 0)
            {
                bike.GetComponent<MeshFilter>().sharedMesh = Models.Vehicle(veh);
                bike.transform.localPosition = new Vector3(0, 0, veh == 0 ? 0.05f : 0.02f);
                Tw.Pop(bike.transform, 1f, 0.35f);
            }
        }

        // ---------------------------------------------------------------- movement
        Vector2 inDir = (frozen || g.state != Game.State.Playing) ? Vector2.zero : InputCtl.Dir;
        Vector3 wish = new Vector3(inDir.x, 0, inDir.y) * g.MoveSpeed;
        vel = Vector3.Lerp(vel, wish, 1 - Mathf.Exp(-(wish.sqrMagnitude > 0.01f ? 14f : 18f) * dt));
        Vector3 pos = transform.position;
        if (vel.sqrMagnitude > 0.0004f)
        {
            Vector3 next = g.world.Move(pos, pos + vel * dt, riding != null ? 0.8f : 0.3f);
            if (riding != null) next = riding.Clamp(next);
            Vector3 real = (next - pos) / Mathf.Max(dt, 1e-5f); real.y = 0;
            transform.position = next;
            if (wish.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wish.normalized), 1 - Mathf.Exp(-(riding != null ? 5f : 16f) * dt));
            ch.move01 = riding != null ? 0f : Mathf.Clamp01(real.magnitude / 4.4f);
            dustT -= dt * real.magnitude;
            if (dustT <= 0 && riding == null) { dustT = Boosted ? 0.5f : 1.1f; Fx.Dust(pos + Vector3.up * 0.05f, 1, 0.26f); }
        }
        else ch.move01 = 0;
        bool fishingNow = nearFishing != null && nearFishing.state != 0;
        bool seated = riding != null || (Boosted && Save.D.vehicle > 0);     // the scooter is ridden standing up
        ch.pose = g.state == Game.State.Mini ? Character.Pose.Shake : fishingNow ? Character.Pose.Fish : (seated ? Character.Pose.Sit : Character.Pose.Normal);
        ch.seat = riding != null ? new Vector3(0, 0.5f, -0.42f) : !Boosted ? Vector3.zero
            : Save.D.vehicle == 0 ? new Vector3(0, 0.16f, 0) : Save.D.vehicle == 1 ? new Vector3(0, 0.12f, -0.1f) : Save.D.vehicle == 2 ? new Vector3(0, 0.2f, -0.1f) : new Vector3(-0.18f, 0.1f, -0.12f);
        if (g.state == Game.State.Mini) ch.seat = Vector3.zero;
        else if (Boosted) ch.move01 = 0f;
        Shader.SetGlobalVector("_FarmPlayer", new Vector4(transform.position.x, transform.position.y, transform.position.z, 0.85f));

        saveT += dt;
        if (saveT > 2f) { saveT = 0; Save.D.px = transform.position.x; Save.D.pz = transform.position.z; }

        action = ActionKind.None; actField = null; nearTree = null; nearCow = null; nearFishing = null; nearTractor = null;
        if (g.state != Game.State.Playing) { actionHeld = false; if (toolOn) StopTool(); return; }

        // on the tractor the only thing to do is to get off again
        if (riding != null) { if (toolOn) StopTool(); action = ActionKind.Tractor; actionItem = Item.Wheat; return; }
        if (g.world.tractor != null && g.world.tractor.Near(transform.position)) { nearTractor = g.world.tractor; action = ActionKind.Tractor; actionItem = Item.Wheat; return; }

        // ---------------------------------------------------------------- what can be done here?
        pos = transform.position;
        foreach (var f in g.world.fields)
        {
            if (!f.Contains(pos, 0.7f)) continue;
            actField = f; actionItem = f.crop;
            action = ToolFor(f);
            break;
        }
        // a tool stays on only while its own step is still going on this field
        if (toolOn && (actField != toolField || action != tool)) StopTool();
        foreach (var t in g.world.trees)
        {
            Vector3 d = t.transform.position - pos; d.y = 0;
            if (t.ripe && d.sqrMagnitude < 2.1f * 2.1f)
            {
                nearTree = t;
                if (action == ActionKind.None) { action = ActionKind.Tree; actionItem = t.item; }
            }
        }
        if (action == ActionKind.None && g.world.cowPen != null)
            foreach (var c in g.world.cowPen.cows)
            {
                Vector3 d = c.transform.position - pos; d.y = 0;
                if (c.ready && !c.milking && d.sqrMagnitude < 2.4f * 2.4f) { nearCow = c; action = ActionKind.Milk; actionItem = Item.Milk; break; }
            }
        nearHive = null;
        if (action == ActionKind.None && g.world.apiary != null)
            foreach (var h in g.world.apiary.hives)
                if (h.ready && h.Near(pos)) { nearHive = h; action = ActionKind.Honey; actionItem = Item.Honey; break; }
        foreach (var spot in g.world.fishings)
            if (spot.Near(pos))
            {
                nearFishing = spot;
                if (action == ActionKind.None) { action = ActionKind.Fish; actionItem = Item.Fish; }
            }

        if (autoAct && !toolOn && actField != null && action != ActionKind.None && (action == ActionKind.Seed || action == ActionKind.Water || action == ActionKind.Scythe)) ToggleTool();
        if (toolOn && !g.hud.PopupOpen) UseTool();
    }
}
