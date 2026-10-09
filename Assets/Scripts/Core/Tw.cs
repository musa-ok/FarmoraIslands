using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Minimal tween runner (no allocations per frame, no coroutines).</summary>
public static class Tw
{
    class T
    {
        public float t, dur, delay;
        public Action<float> f;
        public Action done;
        public Func<float, float> ease;
        public UnityEngine.Object owner;
        public bool owned;
    }

    static readonly List<T> list = new List<T>();
    static readonly List<T> pending = new List<T>();
    static readonly Stack<T> spare = new Stack<T>();

    static T New() { return spare.Count > 0 ? spare.Pop() : new T(); }
    static void Recycle(T t) { t.f = null; t.done = null; t.ease = null; t.owner = null; t.t = 0; spare.Push(t); }

    /// <summary>Drops every tween that belongs to this owner (used when a pooled object is put away).</summary>
    public static void Stop(UnityEngine.Object owner)
    {
        for (int i = list.Count - 1; i >= 0; i--) if (list[i].owned && list[i].owner == owner) { Recycle(list[i]); list.RemoveAt(i); }
        for (int i = pending.Count - 1; i >= 0; i--) if (pending[i].owned && pending[i].owner == owner) { Recycle(pending[i]); pending.RemoveAt(i); }
    }

    public static float OutCubic(float x) { x = 1 - x; return 1 - x * x * x; }
    public static float InCubic(float x) { return x * x * x; }
    public static float InOut(float x) { return x * x * (3 - 2 * x); }
    public static float Linear(float x) { return x; }
    public static float OutBack(float x) { const float c1 = 1.70158f, c3 = c1 + 1; x -= 1; return 1 + c3 * x * x * x + c1 * x * x; }
    public static float InBack(float x) { const float c1 = 1.70158f, c3 = c1 + 1; return c3 * x * x * x - c1 * x * x; }
    public static float OutElastic(float x)
    {
        if (x <= 0) return 0; if (x >= 1) return 1;
        return Mathf.Pow(2, -10 * x) * Mathf.Sin((x * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
    }
    public static float OutBounce(float x)
    {
        const float n1 = 7.5625f, d1 = 2.75f;
        if (x < 1 / d1) return n1 * x * x;
        if (x < 2 / d1) { x -= 1.5f / d1; return n1 * x * x + 0.75f; }
        if (x < 2.5 / d1) { x -= 2.25f / d1; return n1 * x * x + 0.9375f; }
        x -= 2.625f / d1; return n1 * x * x + 0.984375f;
    }

    public static void Run(float dur, Action<float> f, Action done = null, float delay = 0f, Func<float, float> ease = null, UnityEngine.Object owner = null)
    {
        T t = New();
        t.t = 0; t.dur = Mathf.Max(dur, 0.0001f); t.f = f; t.done = done; t.delay = delay; t.ease = ease ?? Linear; t.owner = owner; t.owned = owner != null;
        pending.Add(t);
    }

    public static void After(float delay, Action done, UnityEngine.Object owner = null) { Run(0.0001f, null, done, delay, null, owner); }

    /// <summary>Scale from zero with a springy overshoot.</summary>
    public static void Pop(Transform tr, float to = 1f, float dur = 0.4f, float delay = 0f)
    {
        if (tr == null) return;
        Vector3 target = Vector3.one * to;
        tr.localScale = Vector3.zero;
        Run(dur, k => tr.localScale = target * k, null, delay, OutBack, tr);
    }

    public static void PopTo(Transform tr, Vector3 target, float dur = 0.4f, float delay = 0f)
    {
        if (tr == null) return;
        tr.localScale = Vector3.zero;
        Run(dur, k => tr.localScale = target * k, null, delay, OutBack, tr);
    }

    /// <summary>Quick squash-and-stretch pulse around a base scale.</summary>
    public static void Punch(Transform tr, float amt = 0.25f, float dur = 0.28f, float baseScale = 1f)
    {
        if (tr == null) return;
        Run(dur, k =>
        {
            float s = Mathf.Sin(k * Mathf.PI) * (1 - k) * 2f * amt;
            tr.localScale = new Vector3(baseScale * (1 + s), baseScale * (1 - s * 0.6f), baseScale * (1 + s));
        }, () => tr.localScale = Vector3.one * baseScale, 0, null, tr);
    }

    public static void Shrink(Transform tr, float dur = 0.2f, Action done = null)
    {
        if (tr == null) return;
        Vector3 from = tr.localScale;
        Run(dur, k => tr.localScale = from * (1 - k), done, 0, InBack, tr);
    }

    public static void Tick(float dt)
    {
        if (pending.Count > 0) { list.AddRange(pending); pending.Clear(); }
        for (int i = list.Count - 1; i >= 0; i--)
        {
            T t = list[i];
            if (t.owned && t.owner == null) { list.RemoveAt(i); Recycle(t); continue; }
            if (t.delay > 0) { t.delay -= dt; continue; }
            t.t += dt / t.dur;
            float k = Mathf.Clamp01(t.t);
            if (t.f != null) t.f(t.ease(k));
            if (t.t >= 1f)
            {
                list.RemoveAt(i);
                var done = t.done;
                Recycle(t);
                if (done != null) done();
            }
        }
    }

    public static void Clear() { list.Clear(); pending.Clear(); }
}
