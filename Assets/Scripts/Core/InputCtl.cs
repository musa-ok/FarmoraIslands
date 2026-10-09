using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Floating joystick: press anywhere outside the UI and drag. Multi-touch aware, so a second
/// finger can hold the action button while the first one steers. WASD / arrows work on desktop.
/// </summary>
public static class InputCtl
{
    public static Vector2 Dir;            // -1..1, x = right, y = up the screen
    public static bool Held;              // joystick finger is down
    public static Vector2 Origin, Knob;   // screen pixels, for the on-screen joystick
    public static bool TapThisFrame;      // any fresh press that did not land on UI
    public static bool Pressed;           // a finger or the mouse went down this frame, outside the UI...
    public static Vector2 PressPos;       // ...here (screen pixels)
    public static bool ActionKey;         // Space held (desktop stand-in for the action button)
    public static Vector2 Override;       // set by the auto-play bot
    public static bool Locked;
    public static bool Blocked;           // nothing at all gets through (the "no connection" notice is up)

    static bool active;
    static int touchId = -1;
    static readonly List<RaycastResult> hits = new List<RaycastResult>();
    static PointerEventData ped;

    public static float Radius => Mathf.Min(Screen.width, Screen.height) * 0.13f;

    static bool OverUI(Vector2 pos)
    {
        var es = EventSystem.current;
        if (es == null) return false;
        if (ped == null) ped = new PointerEventData(es);
        ped.position = pos;
        hits.Clear();
        es.RaycastAll(ped, hits);
        return hits.Count > 0;
    }

    static void Begin(Vector2 pos, int id)
    {
        if (OverUI(pos)) return;
        TapThisFrame = true;
        Pressed = true; PressPos = pos;
        if (Locked || active) return;
        active = true; touchId = id; Origin = pos; Knob = pos;
    }

    public static void Tick()
    {
        TapThisFrame = false; Pressed = false;
        Dir = Vector2.zero;
        ActionKey = false;
        Vector2 pos = Knob;
        bool down = false;

        var ts = Touchscreen.current;
        if (ts != null)
        {
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                TouchControl t = touches[i];
                if (t.press.wasPressedThisFrame) Begin(t.position.ReadValue(), t.touchId.ReadValue());
                if (active && touchId >= 0 && t.press.isPressed && t.touchId.ReadValue() == touchId) { down = true; pos = t.position.ReadValue(); }
            }
        }
        var mouse = Mouse.current;
        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) Begin(mouse.position.ReadValue(), -1);
            if (active && touchId == -1 && mouse.leftButton.isPressed) { down = true; pos = mouse.position.ReadValue(); }
        }
        if (!down || Locked) active = false;

        if (active)
        {
            float r = Radius;
            Vector2 d = pos - Origin;
            if (d.magnitude > r)
            {
                // drag the base along so the stick never feels stuck
                Origin = pos - d.normalized * r;
                d = pos - Origin;
            }
            Knob = pos;
            Vector2 v = d / r;
            float m = v.magnitude;
            Dir = m < 0.12f ? Vector2.zero : v.normalized * Mathf.InverseLerp(0.12f, 0.85f, m);
        }
        Held = active;

        var kb = Keyboard.current;
        if (kb != null && !Locked)
        {
            Vector2 k = Vector2.zero;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) k.x -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) k.x += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) k.y -= 1;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) k.y += 1;
            if (k != Vector2.zero) Dir = k.normalized;
            ActionKey = kb.spaceKey.isPressed;
        }
        if (kb != null && kb.spaceKey.wasPressedThisFrame) TapThisFrame = true;

        if (Override != Vector2.zero && !Locked) Dir = Vector2.ClampMagnitude(Override, 1f);
        if (Blocked) { Dir = Vector2.zero; Held = false; active = false; TapThisFrame = false; Pressed = false; ActionKey = false; }
    }
}
