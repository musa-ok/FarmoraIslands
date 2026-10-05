using System.Collections.Generic;
using UnityEngine;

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
