using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The lighthouse at the end of the long bridge. A girl is shut in it: she waves from the gallery and calls for help
/// until the bridge is finished and the ending has freed her; after that she stands by the door, and the big ship
/// lies at the islet's pier. During the ending itself (scripted) the Ending moves the door, the girl and the ship.
/// </summary>
public class Lighthouse : MonoBehaviour
{
    public static readonly Look GirlLook = new Look("Kız", "Girl", 0xFF7FB0, 0xFF7FB0, 0xF2B84C, -1, 0);

    public Transform door, lamp, ship;
    public Character girl;
    public bool scripted;
    public Vector3 DoorPos => transform.position + new Vector3(0, 0, -1.2f);            // on the ground, just outside the door
    public Vector3 LockPos => transform.position + new Vector3(0.23f, 0.95f, -1.2f);
    public Vector3 GirlSpot => transform.position + new Vector3(0.95f, 0, -2.0f);        // where she stands once she is free
    public Vector3 Berth { get; private set; }
    public Vector3 LampPos => transform.position + new Vector3(0, 5.9f, 0);
    /// <summary>The pier the ship lies at (it is east of the ship): where it leaves the islet, and its end by the ship.</summary>
    public Vector3 PierIn => new Vector3(Berth.x + 2.9f, 0, Berth.z);
    public Vector3 PierEnd => new Vector3(Berth.x + 1.75f, 0, Berth.z);

    Material beamMat;
    float helpT = 4f;

    /// <param name="berth">Where the big ship lies (its waterline), bow to the north.</param>
    public static Lighthouse Create(Transform parent, Vector3 pos, Vector3 berth)
    {
        var go = Models.Make("Lighthouse", Models.LighthouseTower, Mats.Toon, parent);
        go.transform.position = pos;
        var l = go.AddComponent<Lighthouse>();
        l.Berth = berth;
        l.door = Models.Make("door", Models.LightDoor, Mats.Toon, go.transform).transform;
        l.door.localPosition = new Vector3(-0.36f, 0.28f, -1.12f);
        l.lamp = new GameObject("lamp").transform;
        l.lamp.SetParent(go.transform, false);
        l.lamp.localPosition = new Vector3(0, 5.9f, 0);
        Models.Make("bulb", Models.LightBulb, Mats.Shiny, l.lamp, false);
        l.beamMat = new Material(Mats.Flat);
        Models.Make("beam", Models.LightBeam, l.beamMat, l.lamp, false);
        l.girl = Character.Create("Girl", GirlLook, 0.92f);
        l.girl.AddGirlBits(GirlLook);
        l.girl.transform.SetParent(parent, false);
        l.ship = Models.Make("Liner", Models.Liner, Mats.Toon, parent).transform;
        l.ship.rotation = Quaternion.Euler(0, -90, 0);
        l.Sync();
        return l;
    }

    /// <summary>Puts the door, the girl and the ship where the save says they are.</summary>
    public void Sync()
    {
        bool free = Save.D.ended;
        door.localRotation = Quaternion.Euler(0, free ? 105 : 0, 0);
        girl.transform.localScale = Vector3.one * (free ? 0.92f : 0.8f);
        Vector3 spot = GirlSpot; spot.y = World.LightHeight(spot.x, spot.z);
        girl.transform.position = free ? spot : transform.position + new Vector3(0, 5.49f, -0.78f);
        girl.transform.rotation = Quaternion.Euler(0, 180, 0);
        girl.pose = Character.Pose.Wave; girl.move01 = 0;
        ship.gameObject.SetActive(free);
        ship.position = Berth;
        ship.rotation = Quaternion.Euler(0, -90, 0);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        lamp.localRotation = Quaternion.Euler(0, Time.time * 42f, -4f);
        beamMat.SetColor("_Tint", new Color(1f, 0.94f, 0.62f, Mathf.Lerp(0.1f, 0.34f, DayNight.Night)));
        if (scripted) return;
        if (ship.gameObject.activeSelf) ship.position = Berth + new Vector3(0, Mathf.Sin(Time.time * 1.2f) * 0.04f, 0);
        var g = Game.I;
        if (g == null || g.player == null) return;
        float d = (g.player.transform.position - transform.position).magnitude;
        if (Save.D.ended)
        {
            // she waves when the farmer comes by
            girl.pose = d < 7f ? Character.Pose.Wave : Character.Pose.Normal;
            return;
        }
        helpT -= dt;
        if (helpT <= 0 && d < 24f && g.state == Game.State.Playing)
        {
            helpT = 5.5f;
            Fx.Float(girl.transform.position + new Vector3(0, 1.5f, 0), Loc.T("help"), new Color(1f, 0.95f, 0.6f), 1.5f);
        }
    }
}
