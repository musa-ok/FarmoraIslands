using System.Collections.Generic;
using UnityEngine;

/// <summary>Market stall: stand in the ring to sell what you carry.</summary>
public class Market : MonoBehaviour
{
    public Vector3 sellPos, counter;
    public Character seller;

    Transform ring;
    Material ringFill;
    float sellT, hover, gainT, piggyAcc;
    int gain, flying;

    public static Market Create(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Market");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var m = go.AddComponent<Market>();
        m.counter = pos + new Vector3(0, 1.1f, -0.2f);
        m.sellPos = pos + new Vector3(0.2f, 0, -1.75f);

        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, null, false);
        ringGo.transform.SetParent(parent, false);
        ringGo.transform.position = m.sellPos + Vector3.up * 0.035f;
        m.ring = ringGo.transform;
        m.ringFill = new Material(Mats.Flat);
        m.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0f));
        Models.Make("fill", Models.CircleFill, m.ringFill, ringGo.transform, false);

        m.seller = Character.Create("Seller", new Look("", "", 0xFFB830, 0x8A5A34, 0x2B2B38, 2, 0));
        m.seller.transform.SetParent(parent, false);
        m.seller.transform.position = pos + new Vector3(-1.2f, 0, -0.8f);
        m.seller.transform.rotation = Quaternion.Euler(0, 150, 0);
        return m;
    }

    void Update()
    {
        var g = Game.I;
        var pl = g.player;
        float dt = Time.deltaTime;
        Vector3 d = pl.transform.position - sellPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 1.0f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));

        seller.pose = (inside || (pl.transform.position - seller.transform.position).sqrMagnitude < 9f) && pl.inv.Count > 0 ? Character.Pose.Wave : Character.Pose.Normal;

        sellT -= dt;
        Item it;
        if (inside && sellT <= 0 && pl.inv.PopSellable(out it))
        {
            sellT = pl.inv.Count > 25 ? 0.03f : 0.055f;
            int value = g.PriceOf(it);
            flying++;
            Fx.Fly(Models.ItemMesh(it), Mats.Toon, pl.stack.TopWorld, () => counter, 0.26f, 1.0f, 1f, () =>
            {
                Fx.Fly(Models.Coin, Mats.Shiny, counter, () => g.player.Chest, 0.26f, 0.9f, 0.9f, () =>
                {
                    flying--;
                    g.AddCoins(value);
                    Sfx.Coin();
                    gain += value; gainT = 0.35f;
                });
            });
            Save.D.sold++;
            // the piggy bank puts a share of every sale aside (a bonus: nothing is taken from the sale)
            piggyAcc += value * Store.PiggyShare;
            if (piggyAcc >= 1f && Save.D.piggy < Store.PiggyMax) { int add = (int)piggyAcc; piggyAcc -= add; Save.D.piggy = Mathf.Min(Store.PiggyMax, Save.D.piggy + add); g.hud.PiggyChanged(); }
            Save.Dirty();
        }
        if (gain > 0)
        {
            gainT -= dt;
            if (gainT <= 0 && flying == 0)
            {
                Fx.Float(pl.Chest + Vector3.up * 0.8f, "+" + gain, Mats.Hex(0xFFE04A));
                gain = 0;
            }
        }
    }
}
