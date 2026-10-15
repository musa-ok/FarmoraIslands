using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Something that stands on the map before it can be bought: shown darkened, with a padlock floating over it and,
/// until the player has reached it, the level it waits for. It is only to be looked at; when the real thing is
/// bought this is taken away (the padlock bursts) and the real thing takes its place.
/// </summary>
public class LockedSite : MonoBehaviour
{
    static readonly Color Dim = new Color(0.36f, 0.4f, 0.5f, 1f);
    Transform padlock, tagRoot; Text tag; Vector3 lockAt; int level; float face; bool labelled;

    /// <param name="lockAt">Where the padlock floats, seen from pos.</param>
    /// <param name="level">The player level it waits for (0 = none): shown under the padlock until it is reached.</param>
    /// <param name="yaw">How the stand-in is turned; lockAt is in its own space, and the padlock still faces the camera.</param>
    public static LockedSite Create(Transform parent, Mesh mesh, Vector3 pos, Vector3 lockAt, int level, float yaw = 0f, float lockSize = 1.9f, bool dim = true)
    {
        var dark = dim ? new Material(Mats.Toon) : Mats.Toon;       // (not dimmed: only the padlock says it is shut)
        if (dim) dark.SetColor("_Tint", Dim);
        var go = Models.Make("Locked", mesh, dark, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var s = go.AddComponent<LockedSite>();
        s.lockAt = lockAt; s.level = level; s.face = -yaw;
        s.padlock = Models.Make("lock", Models.Padlock, Mats.Shiny, go.transform, false).transform;
        s.padlock.localPosition = lockAt;
        s.padlock.localScale = Vector3.one * lockSize;
        if (level > 0)
        {
            s.tag = UIKit.WorldTag(parent, pos + lockAt + new Vector3(0, 1.0f, 0), out s.tagRoot);       // above the padlock, clear of it
            s.tag.fontSize = 46;
            s.tag.text = Loc.T("level") + " " + level;
        }
        return s;
    }

    /// <summary>Writes the "level N" tag again (after the language was changed).</summary>
    public void Relabel() { if (tag != null && level > 0) tag.text = Loc.T("level") + " " + level; }

    void Update()
    {
        padlock.localPosition = lockAt + new Vector3(0, Mathf.Sin(Time.time * 2.4f) * 0.09f, 0);
        padlock.localRotation = Quaternion.Euler(0, face + Mathf.Sin(Time.time * 1.6f) * 16f, 0);
        if (tagRoot == null) return;
        bool show = labelled || Progress.Level < level;             // once the level is reached the purchase pad says the rest
        if (tagRoot.gameObject.activeSelf != show) tagRoot.gameObject.SetActive(show);
        if (show && Game.I.rig != null) tagRoot.rotation = Game.I.rig.cam.transform.rotation;
    }

    /// <summary>Shows a text (with an icon before it) over the padlock, for as long as this stands: the key counter.</summary>
    public void SetLabel(string text, Sprite icon)
    {
        if (tagRoot == null)
        {
            tag = UIKit.WorldTag(transform.parent, transform.position + transform.rotation * lockAt + new Vector3(0, 1.15f, 0), out tagRoot);
            tag.fontSize = 62;
            if (icon != null) { tag.rectTransform.anchoredPosition = new Vector2(36, 2); UIKit.Icon("i", tag.transform.parent, icon, new Vector2(-78, 0), 84); }
            tagRoot.localScale = Vector3.one * 0.0068f;
        }
        labelled = true;
        if (tag.text != text) { bool grew = tag.text != ""; tag.text = text; if (grew) { Tw.Punch(tagRoot, 0.2f, 0.35f, 0.0068f); Fx.Sparkle(tagRoot.position, Mats.Hex(0xFFD23F), 12, 0.6f); } }
    }
    public Vector3 LabelAt => tagRoot != null ? tagRoot.position : transform.position;

    /// <summary>It was bought: the padlock bursts and this stand-in goes.</summary>
    public void Open(bool fx)
    {
        if (fx) Fx.Sparkle(padlock.position, Mats.Hex(0xFFD23F), 16, 0.7f);
        if (tagRoot != null) Destroy(tagRoot.gameObject);
        Destroy(gameObject);
    }
}
