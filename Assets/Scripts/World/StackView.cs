using System.Collections.Generic;
using UnityEngine;

/// <summary>The wobbly tower of produce carried on a character's back.</summary>
public class StackView : MonoBehaviour
{
    const int MaxShown = 14;
    const float Step = 0.2f;

    readonly List<Transform> shown = new List<Transform>();
    readonly List<Item> types = new List<Item>();
    readonly List<Vector3> lag = new List<Vector3>();
    Vector3 lastPos;
    Vector3 vel;

    public Vector3 TopWorld => transform.TransformPoint(new Vector3(0, Mathf.Min(shown.Count, MaxShown) * Step + 0.1f, 0));

    public static Material MatFor(Item i) { return Mats.Toon; }

    public void Sync(List<Item> items)
    {
        int want = Mathf.Min(items.Count, MaxShown);
        int offset = items.Count - want;
        // drop extra / mismatched from the top
        int same = 0;
        while (same < shown.Count && same < want && types[same] == items[offset + same]) same++;
        for (int i = shown.Count - 1; i >= same; i--)
        {
            Pool.Release(shown[i].gameObject);
            shown.RemoveAt(i); types.RemoveAt(i); lag.RemoveAt(i);
        }
        for (int i = same; i < want; i++)
        {
            Item it = items[offset + i];
            var go = Pool.Get("stack", Models.ItemMesh(it), MatFor(it), transform);
            go.transform.localPosition = new Vector3(0, i * Step + 0.06f, 0);
            go.transform.localRotation = Quaternion.Euler(0, (i * 47) % 360, 0);
            Tw.Pop(go.transform, 1.1f, 0.25f);
            shown.Add(go.transform); types.Add(it); lag.Add(Vector3.zero);
        }
    }

    void LateUpdate()
    {
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        Vector3 wv = (transform.position - lastPos) / dt;
        lastPos = transform.position;
        vel = Vector3.Lerp(vel, transform.InverseTransformDirection(wv), 1 - Mathf.Exp(-10f * dt));
        for (int i = 0; i < shown.Count; i++)
        {
            float h = i + 1;
            Vector3 target = new Vector3(-vel.x, 0, -vel.z) * (0.0045f * h * h * 0.35f);
            target = Vector3.ClampMagnitude(target, 0.06f * h);
            lag[i] = Vector3.Lerp(lag[i], target, 1 - Mathf.Exp(-9f * dt));
            float sway = Mathf.Sin(Time.time * 2.4f + i * 0.5f) * 0.004f * h;
            shown[i].localPosition = new Vector3(lag[i].x + sway, i * Step + 0.06f, lag[i].z);
        }
    }
}
