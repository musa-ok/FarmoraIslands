using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A building that turns one thing into another and piles the result on its shelf: the drink factories on the
/// crop islands, the mill (wheat into flour) and the dairy (milk into cheese). Everything happens at its own
/// ring: handing in what it needs and upgrading it. A drink factory also has the island's worker, who works the
/// field and feeds it; the mill and the dairy are fed by hand.
/// </summary>
public class Factory : MonoBehaviour
{
    public static Item[] Inputs => Balance.FactoryInput;
    public static Item[] Outputs => Balance.FactoryOutput;
    public const int MaxLvl = Balance.FactoryMaxLevel;
    /// <summary>How much of its crop it holds: more with every level.</summary>
    public int StockCap => Balance.FactoryStockCap(Lvl);
    /// <summary>How many of the input make one of the output.</summary>
    public int Need => Balance.FactoryNeeds[index];
    public static int IndexFor(Item crop) { return Array.IndexOf(Inputs, crop); }

    public int index;
    public Vector3 ringPos, dropPos, home;
    public Producer shelf;
    Transform ring, bar; Material ringFill; float hover, giveT, makeT, smokeT; bool wasInside;
    Text stockT; int shown = -1;
    Transform sails;

    public int Lvl => Save.D.factoryLvl[index];
    public int Stock { get { return Save.D.factoryIn[index]; } set { Save.D.factoryIn[index] = Mathf.Clamp(value, 0, StockCap); Save.Dirty(); } }
    public bool StockFull => Stock >= StockCap;
    /// <summary>A drink factory's own worker with the "factory" talent makes it run faster.</summary>
    float WorkerMul => CropIndex >= 0 && Save.D.workers.Contains(CropIndex) ? Balance.TraitMul(CropIndex, Trait.Factory) : 1f;
    public float MakeTime => Balance.FactoryMakeTime(Lvl) / Boosts.ProductionMul / WorkerMul;
    public int UpgradeCost => Balance.FactoryUpgradeCost[Mathf.Clamp(Lvl, 0, Balance.FactoryUpgradeCost.Length - 1)];
    public int CropIndex => Balance.CropIndex(Inputs[index]);
    /// <summary>Top of the tank, where delivered crops fly to.</summary>
    public Vector3 Hopper => transform.TransformPoint(new Vector3(-1.75f, 2.0f, 0.2f));

    /// <param name="yaw">Which way it is turned: 0 = its front to the south, -90 = to the east.</param>
    public static Factory Create(Transform parent, int index, Vector3 pos, Producer shelf, float yaw = 0f)
    {
        var go = Models.Make("Factory" + index, Models.Factory(index, Save.D.factoryLvl[index]), Mats.Toon, parent);
        go.transform.position = pos;
        var turn = Quaternion.Euler(0, yaw, 0);
        go.transform.rotation = turn;
        var f = go.AddComponent<Factory>();
        f.index = index; f.shelf = shelf;
        f.ringPos = pos + turn * new Vector3(-0.1f, 0, -2.3f);
        f.dropPos = pos + turn * new Vector3(-1.2f, 0, -1.7f);
        f.home = pos + turn * new Vector3(0.7f, 0, -1.6f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = f.ringPos + Vector3.up * 0.035f;
        f.ring = ringGo.transform;
        f.ringFill = new Material(Mats.Flat);
        f.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, f.ringFill, ringGo.transform, false);

        if (index == Balance.Mill)
        {
            f.sails = Models.Make("sails", Models.Blades, Mats.Toon, go.transform).transform;
            f.sails.localPosition = new Vector3(0.2f, 2.75f, -1.08f);
            f.sails.localScale = Vector3.one * 0.8f;
        }
        // stock sign above the roof: how much of the crop is waiting inside
        var cvGo = new GameObject("stock");
        cvGo.transform.SetParent(parent, false);
        var cv = cvGo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace; cv.sortingOrder = 5;
        var rt = (RectTransform)cvGo.transform;
        rt.sizeDelta = new Vector2(500, 140);
        rt.localScale = Vector3.one * 0.0052f;
        rt.position = pos + new Vector3(-0.2f, 3.5f, 0);
        f.bar = rt;
        var bg = UIKit.Panel("bg", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 112), UIKit.Cream, 56);
        UIKit.Icon("i", bg.transform, Icons.Of(Inputs[index]), new Vector2(-120, 0), 92);
        f.stockT = UIKit.Label("t", bg.transform, "0", 62, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(40, 2), new Vector2(240, 100));
        return f;
    }

    /// <summary>Swaps in the building for the current level.</summary>
    public void Rebuild(bool fx)
    {
        GetComponent<MeshFilter>().sharedMesh = Models.Factory(index, Lvl);
        shown = -1;         // the stock sign shows the new capacity
        if (fx) { Tw.Punch(transform, 0.12f, 0.4f); Fx.Confetti(transform.position + Vector3.up * 2f, 36); Sfx.Unlock(); }
    }

    void Update()
    {
        var g = Game.I; var pl = g.player;
        float dt = Time.deltaTime;
        Vector3 d = pl.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 1.0f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside && GameEvents.Panel(this, inside)) wasInside = inside;
        if (g.rig != null) bar.rotation = g.rig.cam.transform.rotation;
        if (sails != null) sails.localRotation = Quaternion.Euler(0, 0, Time.time * (Stock >= Need && !shelf.Full ? 120f : 20f));
        if (Stock != shown) { shown = Stock; stockT.text = shown + "/" + StockCap; stockT.color = shown < Need ? new Color32(0xE8, 0x38, 0x3C, 255) : (Color)UIKit.Ink; }

        // standing in the ring hands the crop over from the backpack
        giveT -= dt;
        if (inside && giveT <= 0 && !StockFull && pl.inv.Remove(Inputs[index]))
        {
            giveT = 0.05f;
            Stock++;
            Fx.Fly(Models.ItemMesh(Inputs[index]), Mats.Toon, pl.stack.TopWorld, () => Hopper, 0.26f, 1.0f, 1.1f, null);
        }

        if (Stock >= Need && !shelf.Full)
        {
            makeT += dt;
            smokeT -= dt;
            if (smokeT <= 0) { smokeT = 0.2f; Fx.Dust(transform.TransformPoint(new Vector3(0.95f, 2.8f, 0.45f)), 1, 0.5f); }
            float k = Mathf.Sin(Time.time * 14f) * 0.012f;
            if (transform.localScale.x > 0.9f) transform.localScale = new Vector3(1 + k, 1 - k, 1 + k);
            if (makeT >= MakeTime)
            {
                makeT = 0;
                Stock -= Need;
                shelf.Push(Outputs[index]);
                Sfx.Pop(0.9f);
            }
        }
    }
}
