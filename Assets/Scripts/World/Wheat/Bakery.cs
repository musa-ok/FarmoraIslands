using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bakery, the end of the wheat chain: stand in the ring to hand over flour from the mill and to open its panel.
/// It bakes bread only (the cake it once made from eggs and milk was taken out).
/// The flour is kneaded into dough and the dough is baked into bread; upgrading the oven bakes faster.
/// A hired helper carries a full shelf to the barn storage; a hired baker fetches the flour (Baker).
/// </summary>
public class Bakery : MonoBehaviour
{
    public const int MaxLvl = Balance.BakeryMaxLevel, WorkerCost = Balance.BakeryWorkerCost;
    public static float KneadTime => Balance.KneadTime / Boosts.ProductionMul;
    public static int UpgradeCost => Balance.BakeryUpgradeCost[Mathf.Clamp(Save.D.bakeryLvl, 0, Balance.BakeryUpgradeCost.Length - 1)];
    public static float BakeTime => Balance.BakeTime(Save.D.bakeryLvl) / Boosts.ProductionMul;

    public Vector3 ringPos, chimney;
    public Producer shelf;
    Transform ring; Material ringFill; float hover, giveT, bakeT, kneadT, smokeT;
    UnityEngine.UI.Text wheatT; Transform barRoot; int shownW = -1;
    bool wasInside;
    Carrier helper; Baker baker;

    public static Bakery Create(Transform parent, Vector3 pos, Vector3 ringPos, Producer shelf)
    {
        var go = Models.Make("Bakery", Models.Bakery, Mats.Toon, parent);
        go.transform.position = pos;
        var b = go.AddComponent<Bakery>();
        b.ringPos = ringPos; b.shelf = shelf;
        b.chimney = pos + new Vector3(0.85f, 3.3f, 0.3f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = ringPos + Vector3.up * 0.035f;
        b.ring = ringGo.transform;
        b.ringFill = new Material(Mats.Flat);
        b.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, b.ringFill, ringGo.transform, false);
        // stock sign above the roof: how much flour is waiting inside (dough already kneaded counts too)
        var cvGo = new GameObject("stock");
        cvGo.transform.SetParent(parent, false);
        var cv = cvGo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace; cv.sortingOrder = 5;
        var rt = (RectTransform)cvGo.transform;
        rt.sizeDelta = new Vector2(500, 140);
        rt.localScale = Vector3.one * 0.0052f;
        rt.position = pos + new Vector3(-0.2f, 3.75f, 0);
        b.barRoot = rt;
        var bg = UIKit.Panel("bg", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 112), UIKit.Cream, 56);
        UIKit.Icon("w", bg.transform, Icons.Of(Item.Flour), new Vector2(-82, 0), 92);
        b.wheatT = UIKit.Label("wt", bg.transform, "0", 66, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(60, 2), new Vector2(160, 100));
        b.Sync(false);
        return b;
    }

    public void Hire() { Save.D.bakeryWorker = true; Save.Dirty(); Sync(true); }
    public void HireBaker() { Save.D.baker = true; Save.Dirty(); Sync(true); }

    public void Sync(bool fx)
    {
        if (Save.D.bakeryWorker && helper == null)
            helper = Carrier.Create(transform.parent, ringPos + new Vector3(1.3f, 0, 0.3f), new List<Producer> { shelf }, new Look("", "", 0xFFFFFF, 0x8A5A34, 0x4B2C16, 4, 0), fx);
        if (Save.D.baker && baker == null)
            baker = Baker.Create(transform.parent, ringPos + new Vector3(-1.3f, 0, 0.2f), this, fx);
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
        if (inside != wasInside) { wasInside = inside; GameEvents.Panel(this, inside); }
        if (g.rig != null) barRoot.rotation = g.rig.cam.transform.rotation;
        var sd = Save.D;
        int stock = sd.bakeryFlour + sd.bakeryDough;
        if (stock != shownW)
        {
            shownW = stock; wheatT.text = shownW.ToString();
            wheatT.color = shownW < 1 ? new Color32(0xE8, 0x38, 0x3C, 255) : (Color)UIKit.Ink;
        }

        // standing in the ring hands over flour from the backpack
        giveT -= dt;
        if (inside && giveT <= 0)
        {
            if (sd.bakeryFlour < Balance.BakeryFlourCap(sd.bakeryLvl) && pl.inv.Remove(Item.Flour))
            {
                sd.bakeryFlour++;
                giveT = 0.05f;
                Save.Dirty();
                Fx.Fly(Models.ItemMesh(Item.Flour), Mats.Toon, pl.stack.TopWorld, () => transform.position + new Vector3(0.55f, 0.7f, -1.2f), 0.26f, 1.0f, 1.1f, null);
            }
        }

        // kneading: flour becomes dough
        if (sd.bakeryFlour > 0 && sd.bakeryDough < Balance.DoughCap)
        {
            kneadT += dt;
            if (kneadT >= KneadTime) { kneadT = 0; sd.bakeryFlour--; sd.bakeryDough++; Save.Dirty(); }
        }

        // baking: dough becomes bread
        if (sd.bakeryDough > 0 && !shelf.Full)
        {
            bakeT += dt;
            smokeT -= dt;
            if (smokeT <= 0) { smokeT = 0.18f; Fx.Dust(chimney, 1, 0.5f); }
            if (bakeT >= BakeTime)
            {
                bakeT = 0;
                sd.bakeryDough--;
                shelf.Push(Item.Bread);
                Save.Dirty();
                Sfx.Pop(0.9f);
            }
        }
    }
}
