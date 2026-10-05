using System.Collections.Generic;
using UnityEngine;

/// <summary>A little stock of items waiting to be picked up (eggs in a nest, milk cans on a stand, baked goods on a shelf).</summary>
public class Producer : MonoBehaviour
{
    public Item item;
    public float interval = 6f;      // seconds per item; <= 0 means it only fills through Push()
    public int cap;
    public Vector3[] slots;
    public Vector3 center;
    readonly List<GameObject> ready = new List<GameObject>();
    readonly List<Item> kinds = new List<Item>();
    float t, pickT;

    public int Count => ready.Count;
    public bool Full => ready.Count >= Mathf.Min(cap, slots.Length);

    public static Producer Create(Transform parent, Item item, float interval, Vector3 center, Vector3[] slots, int cap)
    {
        var go = new GameObject("Producer_" + item);
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<Producer>();
        p.item = item; p.interval = interval; p.center = center; p.slots = slots; p.cap = cap;
        return p;
    }

    public void Fill() { while (!Full) Push(); }

    /// <summary>Removes the top item (used by farm hands). False when empty.</summary>
    public bool Take(out Item it, out Vector3 from)
    {
        it = item; from = center;
        if (ready.Count == 0) return false;
        int last = ready.Count - 1;
        it = kinds[last]; from = ready[last].transform.position;
        Destroy(ready[last]);
        ready.RemoveAt(last); kinds.RemoveAt(last);
        return true;
    }
    public bool Push() { return Push(item); }

    public bool Push(Item it)
    {
        if (Full) return false;
        var go = Models.Make("item", Models.ItemMesh(it), Mats.Toon, transform);
        go.transform.position = slots[ready.Count] + Vector3.up * 0.12f;
        Tw.Pop(go.transform, 1.25f, 0.35f);
        ready.Add(go); kinds.Add(it);
        return true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (interval > 0 && !Full)
        {
            t += dt;
            if (t >= interval) { t = 0; Push(); Sfx.Pop(1.4f); }
        }
        pickT -= dt;
        var pl = Game.I.player;
        if (ready.Count > 0 && pickT <= 0 && Game.I.state == Game.State.Playing && pl.riding == null)
        {
            Vector3 d = pl.transform.position - center; d.y = 0;
            if (d.magnitude < 1.5f)
            {
                if (!pl.inv.HasSpace) { pl.SayFull(); return; }
                pickT = 0.09f;
                int last = ready.Count - 1;
                GameObject go = ready[last];
                Item it = kinds[last];
                ready.RemoveAt(last); kinds.RemoveAt(last);
                Vector3 from = go.transform.position;
                Destroy(go);
                pl.inv.pending++;
                Fx.Fly(Models.ItemMesh(it), Mats.Toon, from, () => pl.stack.TopWorld, 0.3f, 1.2f, 1.2f, () => { pl.inv.pending--; pl.inv.Add(it); Sfx.Pop(1.2f); });
            }
        }
    }
}

/// <summary>Wandering hen or paddling duck.</summary>
public class Critter : MonoBehaviour
{
    public Rect area;
    public bool swims;
    Vector3 target;
    float wait, hop, baseY;
    Transform body;

    /// <summary>kind 0 = hen, 1 = duck, 2 = goose (ducks and geese swim).</summary>
    public static Critter Create(Transform parent, Rect area, int kind, Material mat)
    {
        bool duck = kind >= 1;
        var go = new GameObject(kind == 0 ? "Chicken" : kind == 1 ? "Duck" : "Goose");
        go.transform.SetParent(parent, false);
        var c = go.AddComponent<Critter>();
        c.area = area; c.swims = duck;
        c.baseY = duck ? Island.WaterY - 0.06f : 0f;
        c.body = Models.Make("body", kind == 0 ? Models.ChickenBody : kind == 1 ? Models.DuckBody : Models.GooseBody, mat, go.transform).transform;
        Models.Make("bits", kind == 0 ? Models.ChickenBits : kind == 1 ? Models.DuckBits : Models.GooseBits, Mats.Toon, c.body);
        go.transform.position = new Vector3(Random.Range(area.xMin, area.xMax), c.baseY, Random.Range(area.yMin, area.yMax));
        go.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
        c.target = go.transform.position;
        c.wait = Random.Range(0.5f, 3f);
        return c;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector3 pos = transform.position;
        Vector3 d = target - pos; d.y = 0;

        if (!swims)
        {
            // scurry away from the player
            Vector3 away = pos - Game.I.player.transform.position; away.y = 0;
            if (away.sqrMagnitude < 1.2f && wait > 0)
            {
                Vector3 flee = pos + away.normalized * 1.6f;
                target = new Vector3(Mathf.Clamp(flee.x, area.xMin, area.xMax), 0, Mathf.Clamp(flee.z, area.yMin, area.yMax));
                wait = 0;
                d = target - pos; d.y = 0;
            }
        }

        if (d.magnitude < 0.08f)
        {
            wait -= dt;
            float peck = Mathf.Max(0, Mathf.Sin(Time.time * 7f + pos.x * 3f));
            body.localRotation = Quaternion.Euler(peck * peck * (swims ? 14f : 34f) * (wait % 2f < 1f ? 1 : 0), 0, 0);
            body.localPosition = swims ? new Vector3(0, Mathf.Sin(Time.time * 2f + pos.z) * 0.015f, 0) : Vector3.zero;
            if (wait <= 0)
            {
                target = new Vector3(Random.Range(area.xMin, area.xMax), baseY, Random.Range(area.yMin, area.yMax));
                wait = Random.Range(1.5f, 4.5f);
            }
            return;
        }
        d.Normalize();
        pos += d * (swims ? 0.8f : 1.5f) * dt;
        pos.y = baseY;
        transform.position = pos;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-(swims ? 4f : 10f) * dt));
        hop += dt * 16f;
        body.localPosition = swims ? new Vector3(0, Mathf.Sin(Time.time * 2f + pos.z) * 0.015f, 0) : new Vector3(0, Mathf.Abs(Mathf.Sin(hop)) * 0.07f, 0);
        body.localRotation = Quaternion.Euler(swims ? 0 : Mathf.Sin(hop * 2f) * 6f, 0, swims ? Mathf.Sin(Time.time * 3f) * 3f : 0);
    }
}

/// <summary>Hen house or duck house: animals are bought one by one and each adds to the egg rate.</summary>
public class Pen : MonoBehaviour
{
    public int kind;                 // 0 hens, 1 ducks, 2 geese
    public bool ducks => kind == 1;
    public Rect area;
    public Producer nest;
    public Vector3 ringPos;
    readonly List<Critter> animals = new List<Critter>();
    Transform ring; Material ringFill; float hover; bool wasInside;
    static Material henMat;
    Carrier worker;
    public const int WorkerCost = 1000;
    public void HireWorker() { Save.D.henWorker = true; Save.Dirty(); Sync(true); }

    public int Count => kind == 0 ? Save.D.chickens : kind == 1 ? Save.D.ducks : Save.D.geese;
    public int Max => kind == 0 ? 6 : kind == 1 ? 4 : 3;
    public int BuyCost => Mathf.RoundToInt((kind == 0 ? 150f : kind == 1 ? 300f : 450f) * Mathf.Pow(1.7f, Count - 1) / 10f) * 10;
    public const int MaxFeed = 3;
    public static int FeedCost => new[] { 300, 700, 1500 }[Mathf.Min(Save.D.feedLvl, 2)];

    /// <summary>With ownRing the pen has its own ring and panel; otherwise a Farm shows it in its panel.</summary>
    public static Pen Create(Transform parent, int kind, Rect area, Producer nest, Vector3 ringPos, bool ownRing = true)
    {
        var go = new GameObject("Pen" + kind);
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<Pen>();
        p.kind = kind; p.area = area; p.nest = nest; p.ringPos = ringPos;
        if (ownRing)
        {
            var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, go.transform, false);
            ringGo.transform.position = ringPos + Vector3.up * 0.035f;
            p.ring = ringGo.transform;
            p.ringFill = new Material(Mats.Flat);
            p.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
            Models.Make("fill", Models.CircleFill, p.ringFill, ringGo.transform, false);
        }
        p.Sync(false);
        return p;
    }

    public void Buy()
    {
        if (kind == 0) Save.D.chickens++; else if (kind == 1) Save.D.ducks++; else Save.D.geese++;
        Save.Dirty();
        Sync(true);
    }

    public void Sync(bool fx)
    {
        if (henMat == null) henMat = Mats.Char(Color.white, 0.014f);
        while (animals.Count < Count)
        {
            var c = Critter.Create(transform, area, kind, henMat);
            animals.Add(c);
            if (fx) { Tw.Pop(c.transform, 1f, 0.4f); Fx.Confetti(c.transform.position + Vector3.up * 0.5f, 16); Sfx.Hire(); }
        }
        if (kind == 0 && ring != null && Save.D.henWorker && worker == null)
            worker = Carrier.Create(transform, ringPos + new Vector3(1.1f, 0, 0.2f), new List<Producer> { nest }, new Look("", "", 0xF2554D, 0x8A5A34, 0x4B2C16, 0, 0), fx);
        float each = kind == 0 ? 16f : kind == 1 ? 22f : 30f;
        nest.interval = each / Mathf.Max(1, Count) / (kind == 0 ? 1f + 0.25f * Save.D.feedLvl : 1f);
        nest.cap = 4 + Count * 2;
    }

    void Update()
    {
        if (ring == null) return;
        var g = Game.I;
        Vector3 d = g.player.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, Time.deltaTime * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside) { wasInside = inside; g.hud.ShowPen(this, inside); }
    }
}

/// <summary>
/// A cow fills her udder over time. When she is ready (bubble), the milking unit is clipped on
/// underneath (by the player's button press or by the milker) and does the milking by itself.
/// </summary>
public class Cow : MonoBehaviour, IMiniGame
{
    public bool ready, milking;
    float t, milkT, pushT, progress;
    int owed, capacity;
    bool byHand;
    Transform bubble, pump, bucket, milk;
    Producer stand;

    // ---- milking by hand: the tap mini-game, milk goes straight into the backpack
    public string Title => Loc.T("milk_cow");
    public float Progress => progress;
    public Vector3 StandPos => transform.position + new Vector3(-0.35f, 0, 1.25f);
    public Vector3 FocusPos => transform.position + new Vector3(-0.1f, 0.4f, 0);
    public Vector3 CamOffset(float aspect) { float k = Mathf.Clamp(0.5f / aspect, 0.9f, 1.5f); return new Vector3(-0.6f, 3.6f, -5.4f) * k; }

    public void Begin(int cap)
    {
        capacity = cap; progress = 0; milking = true; byHand = true;
        bucket.gameObject.SetActive(true);
        Tw.Pop(bucket, 0.8f, 0.3f);
    }

    public void Tap()
    {
        progress = Mathf.Min(1f, progress + 0.07f);
        Sfx.Splash();
        for (int i = 0; i < 4; i++) Fx.Water(transform.position + new Vector3(-0.22f + Random.Range(-0.08f, 0.08f), -0.15f, -0.06f), 1);
    }

    public bool Tick(float dt)
    {
        if (progress < 1f) progress = Mathf.Max(0, progress - dt * 0.09f);
        return progress >= 1f;
    }

    public void Finish(Player pl)
    {
        int n = Mathf.Min(CowPen.HandYield, capacity);
        Vector3 from = bucket.position + Vector3.up * 0.3f;
        for (int i = 0; i < n; i++)
        {
            pl.inv.pending++;
            Fx.Fly(Models.ItemMesh(Item.Milk), Mats.Toon, from, () => pl.stack.TopWorld, 0.35f, 1.3f, 1.2f, () => { pl.inv.pending--; pl.inv.Add(Item.Milk); Sfx.Pop(1.1f); }, 0.15f + i * 0.08f);
        }
        Tw.Shrink(bucket, 0.2f, () => { bucket.gameObject.SetActive(false); bucket.localScale = Vector3.one * 0.8f; });
        milking = false; byHand = false; ready = false; t = 0; progress = 0;
    }

    public static Cow Create(Transform parent, Vector3 pos, Material mat, Producer stand, bool fx)
    {
        var go = Models.Make("Cow", Models.CowBody, mat, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, 90 + Random.Range(-8f, 8f), 0);
        Models.Make("bits", Models.CowBits, Mats.Toon, go.transform);
        var c = go.AddComponent<Cow>();
        c.stand = stand;
        c.bubble = Models.Make("bubble", Models.Bubble, Mats.Toon, parent, false).transform;
        c.bubble.position = pos + new Vector3(0, 1.75f, 0);
        c.bubble.localScale = Vector3.zero;
        c.pump = Models.Make("pump", Models.MilkPump, Mats.Toon, parent).transform;
        c.pump.position = pos;
        c.pump.gameObject.SetActive(false);
        c.bucket = Models.Make("bucket", Models.Bucket, Mats.Shiny, parent).transform;
        c.bucket.position = pos + new Vector3(-0.22f, 0, -0.06f);
        c.bucket.localScale = Vector3.one * 0.8f;
        c.milk = Models.Make("milk", Models.MilkDisc, Mats.Toon, c.bucket, false).transform;
        c.bucket.gameObject.SetActive(false);
        c.ready = true;
        if (fx) { Tw.Pop(go.transform, 1f, 0.45f); Fx.Confetti(pos + Vector3.up, 20); Sfx.Hire(); }
        return c;
    }

    /// <summary>Clips the milking unit on. Returns false if the cow is not ready.</summary>
    public bool Attach()
    {
        if (!ready || milking || !CowPen.HasMachine) return false;
        milking = true; byHand = false; milkT = 0; owed = 0;
        pump.gameObject.SetActive(true);
        Tw.Pop(pump, 1f, 0.3f);
        Sfx.Pop(0.9f);
        return true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (!ready) { t += dt; if (t >= CowPen.Refill) { ready = true; Sfx.Pop(0.8f); } }

        if (milking && byHand)
        {
            milk.localPosition = new Vector3(0, Mathf.Lerp(0.03f, 0.3f, progress), 0);
            milk.localScale = new Vector3(Mathf.Lerp(1f, 1.28f, progress), 1, Mathf.Lerp(1f, 1.28f, progress));
        }
        else if (milking)
        {
            if (owed == 0)
            {
                milkT += dt;
                float k = Mathf.Sin(Time.time * 14f) * 0.03f;
                pump.localScale = new Vector3(1 + k, 1 - k, 1 + k);
                if (Random.value < dt * 7f) Fx.Water(transform.position + new Vector3(-0.23f, -0.2f, -0.05f), 1);
                if (milkT >= CowPen.MilkTime) { owed = CowPen.Yield; pushT = 0; }
            }
            else
            {
                // hand the cans over to the stand one by one; wait if it is full
                pushT -= dt;
                if (pushT <= 0 && !stand.Full)
                {
                    pushT = 0.18f; owed--;
                    Fx.Fly(Models.ItemMesh(Item.Milk), Mats.Toon, transform.position + new Vector3(-0.25f, 0.4f, -0.7f), () => stand.center + Vector3.up * 0.3f, 0.35f, 1.2f, 1.1f, () => stand.Push());
                    Sfx.Pop(1.3f);
                    if (owed == 0)
                    {
                        milking = false; ready = false; t = 0;
                        Tw.Shrink(pump, 0.2f, () => { pump.gameObject.SetActive(false); pump.localScale = Vector3.one; });
                    }
                }
            }
        }

        float want = ready && !milking ? 1f : 0f;
        bubble.localScale = Vector3.one * Mathf.MoveTowards(bubble.localScale.x, want, dt * 5f);
        bubble.position = transform.position + new Vector3(0, 1.75f + Mathf.Sin(Time.time * 3f + transform.position.x) * 0.07f, 0);
        float s = Mathf.Sin(Time.time * 2f + transform.position.x) * 0.015f;
        if (transform.localScale.x > 0.9f) transform.localScale = new Vector3(1 + s, 1 - s, 1 + s * 0.5f);
    }
}

/// <summary>Cow paddock: buy cows, upgrade the milking machine, hire a milker who fits the machine for you.</summary>
public class CowPen : MonoBehaviour
{
    public const int MaxCows = 3, MaxMachine = 3, MilkerCost = 900;
    // machineLvl 0 = no machine yet (hand milking only); 1..3 once bought and upgraded
    public static float Refill => 14f / (1f + 0.25f * Save.D.machineLvl);
    public const int HandYield = 1;
    public static bool HasMachine => Save.D.machineLvl > 0;
    public static float MilkTime => 6f / (1f + 0.5f * Mathf.Max(0, Save.D.machineLvl - 1));
    public const int Yield = 1;      // one can per milking; a better machine milks faster and the cows refill sooner
    public static int CowCost => Mathf.RoundToInt(700f * Mathf.Pow(1.8f, Save.D.cows - 1) / 10f) * 10;
    public static int MachineCost => new[] { 1500, 3200, 6000 }[Mathf.Min(Save.D.machineLvl, 2)];

    public readonly List<Cow> cows = new List<Cow>();
    public Producer stand;
    public Vector3 ringPos, origin, machinePos, restPos;
    Transform ring; Material ringFill; float hover; bool wasInside;
    Character milker; GameObject machine;
    Hauler hauler;
    static Material cowMat;

    // milker state: 0 looking, 1 walking to a cow, 2 fitting the unit, 3 walking back
    int mState; float mTimer; Cow mCow; Vector3 mTarget;

    public static CowPen Create(Transform parent, Vector3 origin, Producer stand, Vector3 ringPos, Vector3 machinePos)
    {
        var go = new GameObject("CowPen");
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<CowPen>();
        p.origin = origin; p.stand = stand; p.ringPos = ringPos; p.machinePos = machinePos;
        p.restPos = stand.center + new Vector3(-1.4f, 0, 0.1f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, go.transform, false);
        ringGo.transform.position = ringPos + Vector3.up * 0.035f;
        p.ring = ringGo.transform;
        p.ringFill = new Material(Mats.Flat);
        p.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, p.ringFill, ringGo.transform, false);
        p.Sync(false);
        return p;
    }

    public void Sync(bool fx)
    {
        if (cowMat == null) cowMat = Mats.Char(Color.white, 0.02f);
        while (cows.Count < Mathf.Min(Save.D.cows, MaxCows))
        {
            Vector3 pos = origin + new Vector3((cows.Count - 1) * 2.4f, 0, 0);
            cows.Add(Cow.Create(transform, pos, cowMat, stand, fx));
            Game.I.world.AddObstacle(pos.x, pos.z, 0.75f);
        }
        if (Save.D.milker && milker == null)
        {
            milker = Character.Create("Milker", new Look("", "", 0xFFFFFF, 0x4AA8F5, 0x7A4A24, 4, 0), 0.92f);
            milker.transform.SetParent(transform, false);
            milker.transform.position = restPos;
            hauler = new Hauler(milker, restPos);
            if (fx) { Tw.Pop(milker.transform, 0.92f, 0.45f); Fx.Confetti(restPos + Vector3.up, 24); Sfx.Hire(); }
        }
        if (HasMachine && machine == null)
        {
            machine = Models.Make("MilkMachine", Models.MilkMachine, Mats.Toon, transform);
            machine.transform.position = machinePos;
            Game.I.world.AddObstacle(machinePos.x, machinePos.z, 0.6f);
            if (fx) { Tw.Pop(machine.transform, 1f, 0.45f); Fx.Confetti(machinePos + Vector3.up, 24); Sfx.Unlock(); }
        }
        else if (fx && machine != null) Tw.Punch(machine.transform, 0.2f, 0.35f);
    }

    bool MoveMilker(Vector3 to, float dt)
    {
        Vector3 pos = milker.transform.position;
        Vector3 d = to - pos; d.y = 0;
        float dist = d.magnitude, step = 2.4f * dt;
        if (dist <= step) { milker.transform.position = new Vector3(to.x, 0, to.z); return true; }
        d /= dist;
        milker.transform.position = pos + d * step;
        milker.transform.rotation = Quaternion.Slerp(milker.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt));
        return false;
    }

    void Update()
    {
        var g = Game.I;
        float dt = Time.deltaTime;
        Vector3 d = g.player.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside) { wasInside = inside; g.hud.ShowCowPen(this, inside); }

        bool anyMilking = false; foreach (var c in cows) if (c.milking) anyMilking = true;
        float k = anyMilking ? Mathf.Sin(Time.time * 12f) * 0.02f : 0f;
        if (machine != null && machine.transform.localScale.x > 0.9f) machine.transform.localScale = new Vector3(1 + k, 1 - k, 1 + k);

        if (milker == null) return;
        if (hauler.Busy) { hauler.Tick(dt); return; }      // on the way to the barn with a full stand of milk
        milker.move01 = Mathf.MoveTowards(milker.move01, (mState == 1 || mState == 3) ? 0.6f : 0f, dt * 6f);
        switch (mState)
        {
            case 0:
                mTimer -= dt;
                if (mTimer > 0) break;
                mTimer = 0.5f;
                if (hauler.TryStart(stand)) break;
                foreach (var c in cows) if (c.ready && !c.milking) { mCow = c; mTarget = c.transform.position + new Vector3(0.4f, 0, 1.2f); mState = 1; break; }
                break;
            case 1:
                if (mCow == null || !mCow.ready || mCow.milking) { mState = 3; break; }
                if (MoveMilker(mTarget, dt)) { mState = 2; mTimer = 0.6f; }
                break;
            case 2:
                mTimer -= dt;
                milker.workT = 0.2f;
                milker.transform.rotation = Quaternion.Slerp(milker.transform.rotation, Quaternion.LookRotation(Vector3.back), 1 - Mathf.Exp(-10f * dt));
                if (mTimer <= 0) { if (mCow != null) mCow.Attach(); mState = 0; mTimer = 0.4f; bool more = false; foreach (var c in cows) if (c.ready && !c.milking) more = true; if (!more) mState = 3; }
                break;
            case 3:
                if (MoveMilker(restPos, dt)) { mState = 0; mTimer = 0.5f; }
                break;
        }
    }
}

/// <summary>Fishing pier: cast, wait for the bite, press again in time.</summary>
public class FishingSpot : MonoBehaviour
{
    public Vector3 standPos, castPos;
    public float goldBonus;
    public int state;            // 0 idle, 1 waiting for a bite, 2 bite!
    float t, castT;
    Transform bobber, line, rod;
    Player angler;
    public const int MaxRod = 4;
    public static int RodCost => Mathf.RoundToInt(300f * Mathf.Pow(2.2f, Save.D.rodLvl) / 10f) * 10;

    public static FishingSpot Create(Transform parent, Vector3 standPos, Vector3 castPos)
    {
        var go = new GameObject("FishingSpot");
        go.transform.SetParent(parent, false);
        var f = go.AddComponent<FishingSpot>();
        f.standPos = standPos; f.castPos = castPos;
        f.bobber = Models.Make("bobber", Models.Bobber, Mats.Toon, go.transform, false).transform;
        f.bobber.gameObject.SetActive(false);
        f.line = Models.Make("line", Models.Get("fishline", b => { b.C(0xFFFFFF); b.Cyl(Vector3.zero, 0.008f, 0.008f, 1f, 4, false); }), Mats.Toon, go.transform, false).transform;
        f.line.gameObject.SetActive(false);
        return f;
    }

    public bool Near(Vector3 p) { p -= standPos; p.y = 0; return p.magnitude < 0.9f; }

    public void Press(Player pl)
    {
        if (state == 0)
        {
            if (!pl.inv.HasSpace) { pl.SayFull(); return; }
            angler = pl;
            if (rod == null)
            {
                rod = Models.Make("rod", Models.Rod, Mats.Toon, pl.ch.hand).transform;
                rod.localRotation = Quaternion.Euler(-150f, 0, 0);
            }
            rod.gameObject.SetActive(true);
            pl.transform.rotation = Quaternion.LookRotation(new Vector3(castPos.x - standPos.x, 0, castPos.z - standPos.z));
            pl.ch.Kick();
            Vector3 from = pl.Chest + Vector3.up * 0.6f, to = castPos + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.4f, 0.4f));
            to.y = Island.WaterY + 0.02f;
            bobber.gameObject.SetActive(true); line.gameObject.SetActive(true);
            Tw.Run(0.45f, k => { Vector3 p = Vector3.Lerp(from, to, k); p.y += Mathf.Sin(k * Mathf.PI) * 1.4f; bobber.position = p; }, () => { Fx.Water(to + Vector3.down * 0.4f, 6); Sfx.Splash(); }, 0, null, bobber);
            state = 1; castT = 0.5f;
            t = 0.45f + Random.Range(1.4f, 4.2f) / (1f + 0.2f * Save.D.rodLvl);
        }
        else if (state == 2)
        {
            bool gold = Random.value < 0.08f + goldBonus + 0.04f * Save.D.rodLvl;
            Item it = gold ? Item.GoldFish : Item.Fish;
            Vector3 from = bobber.position;
            Fx.Water(from + Vector3.down * 0.4f, 10);
            pl.inv.pending++;
            Fx.Fly(Models.ItemMesh(it), Mats.Toon, from, () => pl.stack.TopWorld, 0.5f, 2.2f, 1.3f, () => { pl.inv.pending--; pl.inv.Add(it); Sfx.Pop(1.2f); if (gold) { Sfx.Gem(); Fx.Sparkle(pl.Chest, new Color(1f, 0.85f, 0.3f), 10, 0.5f); } });
            pl.ch.Kick();
            Stop();
        }
        else
        {
            Fx.Float(pl.Chest + Vector3.up * 0.9f, Loc.T("too_early"), Mats.Hex(0xFFE04A), 0.75f);
            Stop();
        }
    }

    void Stop()
    {
        state = 0;
        bobber.gameObject.SetActive(false); line.gameObject.SetActive(false);
        if (rod != null) rod.gameObject.SetActive(false);
    }

    void Update()
    {
        if (state == 0) return;
        float dt = Time.deltaTime;
        if (angler == null || !Near(angler.transform.position) || angler.Moving || Game.I.state != Game.State.Playing) { Stop(); return; }
        t -= dt;
        if (state == 1 && t <= 0)
        {
            state = 2; t = 0.9f + 0.1f * Save.D.rodLvl;
            Sfx.Splash(); Sfx.Pop(1.5f);
            Fx.Water(bobber.position + Vector3.down * 0.4f, 8);
            Fx.Float(bobber.position + Vector3.up * 0.3f, "!", Mats.Hex(0xFF5A5A), 1.5f);
        }
        else if (state == 2 && t <= 0)
        {
            Fx.Float(bobber.position + Vector3.up * 0.3f, Loc.T("got_away"), Color.white, 0.75f);
            Stop();
            return;
        }
        // bobber bobs; it ducks under during a bite
        Vector3 bp = bobber.position;
        if (state == 2) bp.y = Island.WaterY - 0.06f + Mathf.Sin(Time.time * 30f) * 0.04f;
        else if ((castT -= dt) <= 0) bp.y = Mathf.Lerp(bp.y, Island.WaterY + 0.03f + Mathf.Sin(Time.time * 3f) * 0.02f, dt * 6f);
        bobber.position = bp;
        Vector3 tip = rod.TransformPoint(new Vector3(0, 1.5f, 0));
        Vector3 dir = bobber.position - tip;
        line.position = tip;
        line.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        line.localScale = new Vector3(1, dir.magnitude, 1);
    }
}

/// <summary>Hired farm hand: empties the farm's nests / crates and carries the goods to the barn storage.</summary>
public class Carrier : MonoBehaviour
{
    const int Cap = 10;
    const float Speed = 2.6f;
    public List<Producer> sources;
    public Vector3 home;
    Character ch; StackView stack;
    readonly List<Item> carry = new List<Item>();
    readonly List<Vector3> path = new List<Vector3>();
    int pi, state;                  // 0 idle at home, 1 to a source, 2 loading, 3 to the barn, 4 unloading, 5 back home
    float timer;
    Producer src;

    public static Carrier Create(Transform parent, Vector3 home, List<Producer> sources, Look look, bool fx)
    {
        var ch = Character.Create("Carrier", look, 0.92f);
        ch.transform.SetParent(parent, false);
        ch.transform.position = home;
        var c = ch.gameObject.AddComponent<Carrier>();
        c.ch = ch; c.home = home; c.sources = sources;
        c.stack = ch.back.gameObject.AddComponent<StackView>();
        if (fx) { Tw.Pop(ch.transform, 0.92f, 0.45f); Fx.Confetti(home + Vector3.up, 24); Sfx.Hire(); }
        return c;
    }

    bool Go(Vector3 to) { pi = 0; return Game.I.world.island.FindPath(transform.position, to, path); }

    bool Follow(float dt)
    {
        if (pi >= path.Count) return true;
        Vector3 to = path[pi]; to.y = 0;
        Vector3 pos = transform.position;
        Vector3 d = to - new Vector3(pos.x, 0, pos.z);
        float dist = d.magnitude, step = Speed * dt;
        if (dist <= step) { pos.x = to.x; pos.z = to.z; pi++; }
        else { d /= dist; pos += d * step; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt)); }
        pos.y = Game.I.world.GroundY(pos);
        transform.position = pos;
        return pi >= path.Count;
    }

    Producer FullOne()
    {
        foreach (var p in sources) if (p.Full) return p;
        return null;
    }

    Producer Fullest(int min)
    {
        Producer best = null;
        foreach (var p in sources) if (p.Count >= min && (best == null || p.Count > best.Count)) best = p;
        return best;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var barn = Game.I.world.barn;
        ch.move01 = Mathf.MoveTowards(ch.move01, (state == 1 || state == 3 || state == 5) ? 0.7f : 0f, dt * 6f);
        timer -= dt;
        switch (state)
        {
            case 0:
                if (timer > 0) break;
                timer = 0.8f;
                src = FullOne();        // a trip starts once a nest / crate / shelf is full
                if (src != null && barn != null && !Barn.Full && Go(src.center + new Vector3(0, 0, -0.7f))) state = 1;
                break;
            case 1:
                if (Follow(dt)) { state = 2; timer = 0.1f; }
                break;
            case 2:
                if (timer > 0) break;
                Item it; Vector3 from;
                if (carry.Count < Cap && src.Take(out it, out from))
                {
                    carry.Add(it); stack.Sync(carry); ch.workT = 0.2f;
                    timer = 0.12f;
                    break;
                }
                src = carry.Count < Cap ? Fullest(1) : null;
                if (src != null && Go(src.center + new Vector3(0, 0, -0.7f))) { state = 1; break; }
                if (barn != null && Go(barn.dropPos)) state = 3; else { state = 0; timer = 2f; }
                break;
            case 3:
                if (Follow(dt)) { state = 4; timer = 0f; }
                break;
            case 4:
                if (timer > 0) break;
                if (carry.Count == 0) { state = Go(home) ? 5 : 0; break; }
                if (Barn.Full) { timer = 1f; break; }
                Item drop = carry[carry.Count - 1];
                carry.RemoveAt(carry.Count - 1);
                stack.Sync(carry);
                barn.Deposit(drop);
                Fx.Fly(Models.ItemMesh(drop), Mats.Toon, stack.TopWorld, () => barn.BinTop, 0.26f, 0.9f, 1f, null);
                timer = 0.07f;
                break;
            case 5:
                if (Follow(dt)) { state = 0; timer = 0.5f; }
                break;
        }
    }
}

/// <summary>
/// A farm with one ring and one panel: the duck & goose farm (kind 0) or the fish farm (kind 1).
/// Goods pile up in nests / the fish crate for you to pick up by hand; a hired farm hand carries them to the barn.
/// </summary>
public class Farm : MonoBehaviour
{
    public const int MaxSalmon = 5;
    public int kind;
    public Vector3 ringPos, home;
    public readonly List<Producer> sources = new List<Producer>();
    public readonly List<Pen> pens = new List<Pen>();
    public Producer crate;
    public Rect pool;
    Carrier worker;
    Transform ring; Material ringFill; float hover, splashT; bool wasInside;

    public bool Hired => kind == 0 ? Save.D.fowlWorker : Save.D.fishWorker;
    public int WorkerCost => kind == 0 ? 1500 : 2500;
    public static int SalmonCost => Mathf.RoundToInt(500f * Mathf.Pow(1.7f, Save.D.salmon - 1) / 10f) * 10;
    public static float SalmonTime => 30f / Mathf.Max(1, Save.D.salmon);

    public static Farm Create(Transform parent, int kind, Vector3 ringPos, Vector3 home)
    {
        var go = new GameObject(kind == 0 ? "FowlFarm" : "FishFarm");
        go.transform.SetParent(parent, false);
        var f = go.AddComponent<Farm>();
        f.kind = kind; f.ringPos = ringPos; f.home = home;
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, go.transform, false);
        ringGo.transform.position = ringPos + Vector3.up * 0.035f;
        f.ring = ringGo.transform;
        f.ringFill = new Material(Mats.Flat);
        f.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, f.ringFill, ringGo.transform, false);
        return f;
    }

    public void Hire() { if (kind == 0) Save.D.fowlWorker = true; else Save.D.fishWorker = true; Save.Dirty(); Sync(true); }

    public void Sync(bool fx)
    {
        if (crate != null) { crate.interval = SalmonTime; crate.cap = 6 + 2 * Save.D.salmon; }
        if (Hired && worker == null)
            worker = Carrier.Create(transform, home, sources, kind == 0 ? new Look("", "", 0x7BD957, 0x8A5A34, 0x4B2C16, 0, 0) : new Look("", "", 0xFFB830, 0x2B4FA8, 0x2B2B38, 8, 3), fx);
    }

    void Update()
    {
        var g = Game.I;
        float dt = Time.deltaTime;
        Vector3 d = g.player.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside && g.hud.ShowFarm(this, inside)) wasInside = inside;

        // fish jumping in the pool
        if (kind == 1)
        {
            splashT -= dt;
            if (splashT <= 0)
            {
                splashT = Random.Range(0.8f, 2.4f) / Mathf.Max(1, Save.D.salmon);
                Fx.Water(new Vector3(Random.Range(pool.xMin, pool.xMax), Island.WaterY - 0.4f, Random.Range(pool.yMin, pool.yMax)), 5);
            }
        }
    }
}

/// <summary>A few bees circling the hives.</summary>
public class Bees : MonoBehaviour
{
    Transform[] bees; Vector3 center; float[] ph;
    public static Bees Create(Transform parent, Vector3 center, int n)
    {
        var go = new GameObject("Bees");
        go.transform.SetParent(parent, false);
        var b = go.AddComponent<Bees>();
        b.center = center; b.bees = new Transform[n]; b.ph = new float[n];
        for (int i = 0; i < n; i++) { b.bees[i] = Models.Make("bee", Models.Bee, Mats.Toon, go.transform, false).transform; b.ph[i] = Random.value * 20f; }
        return b;
    }
    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < bees.Length; i++)
        {
            float a = t * (1.1f + i * 0.17f) + ph[i];
            Vector3 p = center + new Vector3(Mathf.Cos(a) * (1.2f + 0.5f * Mathf.Sin(a * 0.37f + i)), 0.9f + 0.3f * Mathf.Sin(a * 1.7f + i), Mathf.Sin(a * 0.83f) * 0.7f);
            Vector3 d = p - bees[i].position;
            if (d.sqrMagnitude > 1e-6f) bees[i].rotation = Quaternion.LookRotation(d);
            bees[i].position = p;
        }
    }
}

/// <summary>A beehive fills with honey over time; a jar floats above it when it can be harvested.</summary>
public class Hive : MonoBehaviour
{
    public const float FillTime = 40f;
    public const int Yield = 2;
    public bool ready;
    float t;
    Transform jar;

    public static Hive Create(Transform parent, Vector3 pos, int seed)
    {
        var go = Models.Make("Hive", Models.Hive(seed), Mats.Toon, parent);
        go.transform.position = pos;
        var h = go.AddComponent<Hive>();
        h.jar = Models.Make("ready", Models.ItemMesh(Item.Honey), Mats.Toon, parent, false).transform;
        h.jar.localScale = Vector3.zero;
        h.t = Random.Range(FillTime * 0.4f, FillTime * 0.9f);
        return h;
    }

    public bool Near(Vector3 p) { p -= transform.position; p.y = 0; return p.magnitude < 1.5f; }

    /// <summary>Empties the hive. Returns how many jars came out (0 if it was not ready).</summary>
    public int Take()
    {
        if (!ready) return 0;
        ready = false; t = 0;
        Tw.Punch(transform, 0.12f, 0.3f);
        Fx.Bits(transform.position + Vector3.up * 0.8f, Mats.Hex(0xFFD24A), 8, 2.2f, 0.1f);
        return Yield;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (!ready) { t += dt; if (t >= FillTime) ready = true; }
        float s = Mathf.MoveTowards(jar.localScale.x, ready ? 1.3f : 0f, dt * 6f);
        jar.localScale = Vector3.one * s;
        jar.position = transform.position + new Vector3(0, 1.45f + Mathf.Sin(Time.time * 3f + transform.position.x) * 0.07f, 0);
        jar.rotation = Quaternion.Euler(0, Time.time * 60f, 0);
    }
}

/// <summary>The hives of one island: harvested by hand with the action button, or by a hired beekeeper who fills the honey table.</summary>
public class Apiary : MonoBehaviour
{
    public const int KeeperCost = 1200;
    public readonly List<Hive> hives = new List<Hive>();
    public Producer table;
    public Vector3 ringPos;
    Transform ring; Material ringFill; float hover; bool wasInside;
    Character keeper; int kState; float kTimer; Hive kHive; int kCarry;
    // trip to the barn: when the honey table is full the beekeeper carries the jars to the storage
    StackView kStack; int kPi;
    readonly List<Item> kLoad = new List<Item>();
    readonly List<Vector3> kPath = new List<Vector3>();

    public static Apiary Create(Transform parent, Producer table, Vector3 ringPos)
    {
        var go = new GameObject("Apiary");
        go.transform.SetParent(parent, false);
        var a = go.AddComponent<Apiary>();
        a.table = table; a.ringPos = ringPos;
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, go.transform, false);
        ringGo.transform.position = ringPos + Vector3.up * 0.035f;
        a.ring = ringGo.transform;
        a.ringFill = new Material(Mats.Flat);
        a.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, a.ringFill, ringGo.transform, false);
        return a;
    }

    public void Hire() { Save.D.beekeeper = true; Save.Dirty(); Sync(true); }

    public void Sync(bool fx)
    {
        if (!Save.D.beekeeper || keeper != null) return;
        keeper = Character.Create("Beekeeper", new Look("", "", 0xFFF6E0, 0xF2C94C, 0x4B2C16, 0, 1), 0.92f);
        keeper.transform.SetParent(transform, false);
        keeper.transform.position = Rest;
        kStack = keeper.back.gameObject.AddComponent<StackView>();
        if (fx) { Tw.Pop(keeper.transform, 0.92f, 0.45f); Fx.Confetti(Rest + Vector3.up, 24); Sfx.Hire(); }
    }

    Vector3 Rest => table.center + new Vector3(0, 0, -0.75f);

    /// <summary>The player harvests a hive by hand: jars fly into the backpack.</summary>
    public void Harvest(Hive h, Player pl)
    {
        if (!pl.inv.HasSpace) { pl.SayFull(); return; }
        int n = Mathf.Min(h.Take(), pl.inv.Free);
        if (n <= 0) return;
        pl.ch.workT = 0.4f;
        Sfx.Pop(1.1f);
        Vector3 from = h.transform.position + Vector3.up * 0.9f;
        for (int i = 0; i < n; i++)
        {
            pl.inv.pending++;
            Fx.Fly(Models.ItemMesh(Item.Honey), Mats.Toon, from, () => pl.stack.TopWorld, 0.32f, 1.2f, 1.2f, () => { pl.inv.pending--; pl.inv.Add(Item.Honey); Sfx.Pop(1.2f); }, i * 0.1f);
        }
    }

    bool MoveKeeper(Vector3 to, float dt)
    {
        Vector3 pos = keeper.transform.position;
        Vector3 d = to - pos; d.y = 0;
        float dist = d.magnitude, step = 2.3f * dt;
        if (dist <= step) { keeper.transform.position = new Vector3(to.x, 0, to.z); return true; }
        d /= dist;
        keeper.transform.position = pos + d * step;
        keeper.transform.rotation = Quaternion.Slerp(keeper.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt));
        return false;
    }

    bool KeeperGo(Vector3 to) { kPi = 0; return Game.I.world.island.FindPath(keeper.transform.position, to, kPath); }

    bool KeeperFollow(float dt)
    {
        if (kPi >= kPath.Count) return true;
        Vector3 to = kPath[kPi]; to.y = 0;
        Vector3 pos = keeper.transform.position;
        Vector3 d = to - new Vector3(pos.x, 0, pos.z);
        float dist = d.magnitude, step = 2.5f * dt;
        if (dist <= step) { pos.x = to.x; pos.z = to.z; kPi++; }
        else { d /= dist; pos += d * step; keeper.transform.rotation = Quaternion.Slerp(keeper.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt)); }
        pos.y = Game.I.world.GroundY(pos);
        keeper.transform.position = pos;
        return kPi >= kPath.Count;
    }

    void Update()
    {
        var g = Game.I;
        float dt = Time.deltaTime;
        Vector3 d = g.player.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside && g.hud.ShowApiary(this, inside)) wasInside = inside;

        if (keeper == null) return;
        keeper.move01 = Mathf.MoveTowards(keeper.move01, (kState == 1 || kState == 3 || kState == 4 || kState == 6) ? 0.6f : 0f, dt * 6f);
        kTimer -= dt;
        switch (kState)
        {
            case 0:     // wait by the table for a full hive
                if (kTimer > 0) break;
                kTimer = 0.6f;
                if (table.Full)
                {
                    // the table is full: load everything up and take it to the barn storage
                    var barn = g.world.barn;
                    if (barn == null || Barn.Full || !KeeperGo(barn.dropPos)) break;
                    Item it; Vector3 from;
                    while (table.Take(out it, out from)) kLoad.Add(it);
                    kStack.Sync(kLoad);
                    keeper.workT = 0.3f;
                    kState = 4;
                    break;
                }
                foreach (var h in hives) if (h.ready) { kHive = h; kState = 1; break; }
                break;
            case 1:     // walk to the front of the hive
                if (!kHive.ready) { kState = kCarry > 0 ? 3 : 0; break; }
                if (MoveKeeper(kHive.transform.position + new Vector3(0, 0, -0.85f), dt)) { kState = 2; kTimer = 1.6f; }
                break;
            case 2:     // work on it
                keeper.workT = 0.2f;
                keeper.transform.rotation = Quaternion.Slerp(keeper.transform.rotation, Quaternion.LookRotation(Vector3.forward), 1 - Mathf.Exp(-10f * dt));
                if (kTimer > 0) break;
                kCarry += kHive.Take();
                kHive = null;
                foreach (var h in hives) if (h.ready) { kHive = h; break; }
                kState = kHive != null ? 1 : 3;
                break;
            case 3:     // carry the jars to the table
                if (!MoveKeeper(Rest, dt)) break;
                while (kCarry > 0 && table.Push()) kCarry--;
                kCarry = 0;
                Sfx.Pop(1.3f);
                kState = 0; kTimer = 0.5f;
                break;
            case 4:     // walk to the barn
                if (KeeperFollow(dt)) { kState = 5; kTimer = 0f; }
                break;
            case 5:     // put the jars into the storage one by one
                if (kTimer > 0) break;
                if (kLoad.Count == 0) { kState = KeeperGo(Rest) ? 6 : 0; break; }
                if (Barn.Full) { kTimer = 1f; break; }
                Item jar = kLoad[kLoad.Count - 1];
                kLoad.RemoveAt(kLoad.Count - 1);
                kStack.Sync(kLoad);
                g.world.barn.Deposit(jar);
                Fx.Fly(Models.ItemMesh(jar), Mats.Toon, kStack.TopWorld, () => g.world.barn.BinTop, 0.26f, 0.9f, 1f, null);
                kTimer = 0.07f;
                break;
            case 6:     // and back to the hives
                if (KeeperFollow(dt)) { kState = 0; kTimer = 0.3f; }
                break;
        }
    }
}

/// <summary>Lets a staff character carry a full shelf to the barn storage and walk back to his post.</summary>
public class Hauler
{
    readonly Character ch; readonly StackView stack; readonly Vector3 home;
    readonly List<Item> load = new List<Item>();
    readonly List<Vector3> path = new List<Vector3>();
    int state, pi; float timer;

    public bool Busy => state != 0;

    public Hauler(Character ch, Vector3 home)
    {
        this.ch = ch; this.home = home;
        stack = ch.back.gameObject.AddComponent<StackView>();
    }

    bool Go(Vector3 to) { pi = 0; return Game.I.world.island.FindPath(ch.transform.position, to, path); }

    /// <summary>Starts a trip if the shelf is full and the barn storage has room.</summary>
    public bool TryStart(Producer shelf)
    {
        var barn = Game.I.world.barn;
        if (state != 0 || !shelf.Full || barn == null || Barn.Full || !Go(barn.dropPos)) return false;
        Item it; Vector3 from;
        while (load.Count < 14 && shelf.Take(out it, out from)) load.Add(it);
        stack.Sync(load);
        state = 1;
        return true;
    }

    bool Follow(float dt)
    {
        if (pi >= path.Count) return true;
        Vector3 to = path[pi]; to.y = 0;
        Vector3 pos = ch.transform.position;
        Vector3 d = to - new Vector3(pos.x, 0, pos.z);
        float dist = d.magnitude, step = 2.5f * dt;
        if (dist <= step) { pos.x = to.x; pos.z = to.z; pi++; }
        else { d /= dist; pos += d * step; ch.transform.rotation = Quaternion.Slerp(ch.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt)); }
        pos.y = Game.I.world.GroundY(pos);
        ch.transform.position = pos;
        return pi >= path.Count;
    }

    public void Tick(float dt)
    {
        var barn = Game.I.world.barn;
        ch.move01 = Mathf.MoveTowards(ch.move01, state == 2 ? 0f : 0.65f, dt * 6f);
        timer -= dt;
        switch (state)
        {
            case 1:
                if (Follow(dt)) { state = 2; timer = 0; }
                break;
            case 2:
                if (timer > 0) break;
                if (load.Count == 0) { state = Go(home) ? 3 : 0; break; }
                if (Barn.Full) { timer = 1f; break; }
                Item it = load[load.Count - 1];
                load.RemoveAt(load.Count - 1);
                stack.Sync(load);
                barn.Deposit(it);
                Fx.Fly(Models.ItemMesh(it), Mats.Toon, stack.TopWorld, () => barn.BinTop, 0.26f, 0.9f, 1f, null);
                timer = 0.07f;
                break;
            case 3:
                if (Follow(dt)) state = 0;
                break;
        }
    }
}

