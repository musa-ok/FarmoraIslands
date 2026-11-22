using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The baker, hired at the bakery: when the bakery has room for flour he fetches it, from the mill's shelf first and
/// from the barn storage when the shelf is empty, carries it to the bakery and puts it in; the bakery kneads and bakes
/// it into bread by itself. With nothing to fetch he waits by the bakery.
/// </summary>
public class Baker : MonoBehaviour
{
    /// <summary>A cream shirt, purple trousers and a chef's hat.</summary>
    public static readonly Look BakerLook = new Look("", "", 0xF6E8D0, 0x6A4A8A, 0x4B2C16, 4, 0);
    const float Speed = Balance.CarrierSpeed;
    /// <summary>He sets out once the bakery has room for this many (or has run out).</summary>
    const int TripMin = 3;

    Bakery bakery; Vector3 home;
    Character ch; StackView stack;
    readonly List<Item> carry = new List<Item>();
    readonly List<Vector3> path = new List<Vector3>();
    int pi, state;                  // 0 waiting at home, 1 to the flour, 2 loading, 3 to the bakery, 4 putting it in, 5 back home
    float timer;
    Producer millShelf; bool fromBarn;

    public static Baker Create(Transform parent, Vector3 home, Bakery bakery, bool fx)
    {
        var ch = Character.Create("Baker", BakerLook, 0.92f);
        ch.transform.SetParent(parent, false);
        ch.transform.position = home;
        var b = ch.gameObject.AddComponent<Baker>();
        b.ch = ch; b.home = home; b.bakery = bakery;
        b.stack = ch.back.gameObject.AddComponent<StackView>();
        if (fx) { Tw.Pop(ch.transform, 0.92f, 0.45f); Fx.Confetti(home + Vector3.up, 24); Sfx.Hire(); }
        return b;
    }

    static int Room => Balance.BakeryFlourCap(Save.D.bakeryLvl) - Save.D.bakeryFlour;
    static int Cap => Balance.CarrierCap + Balance.CarryPerLevel * Save.D.carryLvl;

    Producer MillShelf()
    {
        if (millShelf == null) foreach (var f in Game.I.world.factories) if (f.index == Balance.Mill) millShelf = f.shelf;
        return millShelf;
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
                if (Room < TripMin && Save.D.bakeryFlour > 0) break;           // the bakery has enough to go on with
                var shelf = MillShelf();
                if (shelf != null && shelf.Count > 0 && Go(shelf.center + new Vector3(0, 0, -0.7f))) { fromBarn = false; state = 1; break; }
                if (barn != null && Barn.CountOf(Item.Flour) > 0 && Go(barn.dropPos)) { fromBarn = true; state = 1; }
                break;
            case 1:
                if (Follow(dt)) { state = 2; timer = 0.1f; }
                break;
            case 2:
                if (timer > 0) break;
                if (carry.Count < Mathf.Min(Cap, Mathf.Max(1, Room)))
                {
                    Vector3 from; bool got;
                    if (fromBarn) { from = barn.BinTop; got = TakeFromBarn(); }
                    else { Item it; got = MillShelf().Take(out it, out from); }
                    if (got) { carry.Add(Item.Flour); stack.Sync(carry); ch.workT = 0.2f; timer = 0.12f; break; }
                }
                if (carry.Count > 0 && Go(bakery.ringPos)) state = 3; else { state = Go(home) ? 5 : 0; timer = 1f; }
                break;
            case 3:
                if (Follow(dt)) { state = 4; timer = 0f; }
                break;
            case 4:
                if (timer > 0) break;
                if (carry.Count == 0) { state = Go(home) ? 5 : 0; break; }
                if (Room <= 0) { timer = 1f; break; }          // the bakery is full: wait for it to use some
                carry.RemoveAt(carry.Count - 1);
                stack.Sync(carry);
                Save.D.bakeryFlour++; Save.Dirty();
                Fx.Fly(Models.ItemMesh(Item.Flour), Mats.Toon, stack.TopWorld, () => bakery.transform.position + new Vector3(0.55f, 0.7f, -1.2f), 0.26f, 1.0f, 1.1f, null);
                timer = 0.08f;
                break;
            case 5:
                if (Follow(dt)) { state = 0; timer = 0.5f; }
                break;
        }
    }

    /// <summary>Takes one bag of flour out of the barn storage.</summary>
    static bool TakeFromBarn()
    {
        var store = Save.D.store;
        int i = store.LastIndexOf((int)Item.Flour);
        if (i < 0) return false;
        store.RemoveAt(i);
        Save.Dirty();
        Game.I.world.barn.Refresh();
        return true;
    }
}
