using System.Collections.Generic;
using UnityEngine;

/// <summary>Collectable lying on the ground: a gem, or a lucky horseshoe worth a pile of coins.</summary>
public class GemPickup : MonoBehaviour
{
    public bool lucky;
    float t, sparkT;
    bool taken;
    Transform model;

    public static GemPickup Create(Transform parent, Vector3 pos, bool lucky)
    {
        var go = new GameObject(lucky ? "Horseshoe" : "Gem");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var g = go.AddComponent<GemPickup>();
        g.lucky = lucky;
        g.model = Models.Make("m", lucky ? Models.Horseshoe : Models.Gem, lucky ? Mats.Shiny : Mats.Gem, go.transform).transform;
        g.model.localScale = Vector3.one * (lucky ? 1.5f : 1.25f);
        Tw.Pop(go.transform, 1f, 0.4f);
        g.t = Random.value * 6f;
        return g;
    }

    void Update()
    {
        if (taken) return;
        float dt = Time.deltaTime;
        t += dt;
        model.localPosition = new Vector3(0, 0.3f + Mathf.Sin(t * 2.6f) * 0.06f, 0);
        model.localRotation = Quaternion.Euler(0, t * 90f, 0);
        sparkT -= dt;
        Color glint = lucky ? new Color(1f, 0.9f, 0.4f, 0.9f) : new Color(0.6f, 0.95f, 1f, 0.9f);
        if (sparkT <= 0) { sparkT = Random.Range(0.5f, 1.1f); Fx.Sparkle(transform.position + Vector3.up * 0.35f, glint, 1, 0.25f); }
        var g = Game.I;
        Vector3 d = g.player.transform.position - transform.position; d.y = 0;
        if (d.magnitude < 0.85f && g.state == Game.State.Playing) Collect(model.position);
    }

    /// <summary>Picks it up (the farmer walked over it, or the cat fetched it): it flies to the farmer from here.</summary>
    public void Collect(Vector3 from)
    {
        if (taken) return;
        var g = Game.I;
        {
            taken = true;
            g.world.gems.Remove(this);
            Destroy(gameObject);
            if (lucky)
            {
                int amount = Mathf.Clamp(Mathf.RoundToInt(g.world.NextCoinCost() * Balance.HorseshoeShare / 5f) * 5, 20, 400);
                for (int i = 0; i < 8; i++)
                    Fx.Fly(Models.Coin, Mats.Shiny, from, () => g.player.Chest, 0.35f, 1.5f, 0.9f, () => Sfx.Coin(), i * 0.04f);
                g.AddCoins(amount);
                Fx.Float(g.player.Chest + Vector3.up * 0.9f, "+" + amount, Mats.Hex(0xFFE04A), 1.2f);
                Fx.Confetti(from, 20);
            }
            else Fx.Fly(Models.Gem, Mats.Gem, from, () => g.player.Chest, 0.3f, 1.2f, 1.2f, () => { g.AddGems(1); Sfx.Gem(); Fx.Sparkle(g.player.Chest, new Color(0.6f, 0.95f, 1f, 1f), 8, 0.4f); });
        }
    }
}
