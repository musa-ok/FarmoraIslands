using System.Collections.Generic;
using UnityEngine;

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
            GameEvents.Produced(Item.Milk);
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
