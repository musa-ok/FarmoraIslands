using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>Sinks a button's face while it is held.</summary>
public class PressFx : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
{
    public RectTransform face;
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (face) face.anchoredPosition = new Vector2(0, -1); }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { if (face) face.anchoredPosition = new Vector2(0, 5); }
}

/// <summary>Button that reports press and release, for actions that repeat while held.</summary>
public class HoldButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
{
    public Action down, up;
    bool held;
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { held = true; if (down != null) down(); }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { Release(); }
    void OnDisable() { Release(); }
    void Release() { if (!held) return; held = false; if (up != null) up(); }
}
