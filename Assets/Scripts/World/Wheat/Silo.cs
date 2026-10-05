using System.Collections.Generic;
using UnityEngine;

/// <summary>Grain silo: the tractor fills it, the player (on foot) takes wheat from it.</summary>
public class Silo : MonoBehaviour
{
    public const int MaxLvl = Balance.SiloMaxLevel;
    public static int Cap => Balance.SiloCap(Save.D.siloLvl);
    public static int UpgradeCost => Balance.SiloUpgradeCost(Save.D.siloLvl);
    public static int Count => Save.D.silo;
    public Vector3 ringPos;
    UnityEngine.UI.Text label; Transform labelRoot;
    float pickT, hover; int shown = -1, shownCap = -1;
    Transform ring; Material ringFill; bool wasInside;

    public static Silo Create(Transform parent, Vector3 pos)
    {
        var go = Models.Make("Silo", Models.Silo, Mats.Toon, parent);
        go.transform.position = pos;
        var s = go.AddComponent<Silo>();
        s.label = UIKit.WorldTag(parent, pos + new Vector3(0, 3.7f, 0), out s.labelRoot);
        // ring that opens the tractor / silo upgrade panel
        s.ringPos = pos + new Vector3(-0.75f, 0, -2.0f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = s.ringPos + Vector3.up * 0.035f;
        s.ring = ringGo.transform;
        s.ringFill = new Material(Mats.Flat);
        s.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, s.ringFill, ringGo.transform, false);
        return s;
    }

    public void Add(int n) { Save.D.silo = Mathf.Min(Cap, Save.D.silo + n); Save.Dirty(); }

    void Update()
    {
        var g = Game.I; var pl = g.player;
        if (Count != shown || Cap != shownCap) { shown = Count; shownCap = Cap; label.text = Count + "/" + Cap; label.color = Count >= Cap ? new Color32(0xE8, 0x38, 0x3C, 255) : (Color)UIKit.Ink; }
        if (g.rig != null) labelRoot.rotation = g.rig.cam.transform.rotation;
        Vector3 rd = pl.transform.position - ringPos; rd.y = 0;
        bool inside = g.state == Game.State.Playing && pl.riding == null && rd.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, Time.deltaTime * 6f);
        float rs = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(rs, 1, rs);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside) { wasInside = inside; GameEvents.Panel(this, inside); }
        pickT -= Time.deltaTime;
        if (pl.riding != null || g.state != Game.State.Playing || Count <= 0 || pickT > 0) return;
        Vector3 d = pl.transform.position - transform.position; d.y = 0;
        if (d.magnitude > 2.1f) return;
        if (!pl.inv.HasSpace) { pl.SayFull(); pickT = 0.5f; return; }
        pickT = 0.045f;
        Save.D.silo--; Save.Dirty();
        pl.inv.pending++;
        Fx.Fly(Models.ItemMesh(Item.Wheat), Mats.Toon, transform.position + Vector3.up * 1.2f, () => pl.stack.TopWorld, 0.28f, 1.1f, 1.15f, () => { pl.inv.pending--; pl.inv.Add(Item.Wheat); Sfx.Pop(1.2f); });
    }
}
