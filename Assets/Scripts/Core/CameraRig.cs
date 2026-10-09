using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Follow camera with a close-up mode for the tree mini-game and a zoomed-out map view.</summary>
public class CameraRig : MonoBehaviour
{
    public enum Mode { Follow, Close, Map }

    public Camera cam;
    public Mode mode;
    public Vector3 closeFocus, closeOffset;
    public Vector3 Focus => focus;

    const float Pitch = 52f, Dist = 27f, Fov = 38f;
    const float IntroHold = 1.5f, IntroDur = 2.0f;
    float introT = 99f, peekT;
    Vector3 introPos, peekPos;
    Quaternion introRot;
    public bool IntroDone => introT >= IntroHold + IntroDur;
    public bool Peeking => peekT > 0;

    /// <summary>Starts high above the farm; LateUpdate then flies down to the normal follow view.</summary>
    public void StartIntro()
    {
        Snap();
        introRot = Quaternion.Euler(72f, 26f, 0);
        introPos = focus - introRot * Vector3.forward * 74f;
        introT = 0;
        pos = introPos; rot = introRot;
        Apply();
    }

    public void SkipIntroHold() { if (introT < IntroHold) introT = IntroHold; }

    /// <summary>Looks at a point for a moment (newly unlocked land), then returns to the player.</summary>
    public void Peek(Vector3 p, float seconds) { peekPos = new Vector3(p.x, 0.4f, p.z); peekT = seconds; }
    Vector3 focus, pos;
    Quaternion rot;
    float fov = Fov, blend = 1f, shake;

    public void SetMode(Mode m) { mode = m; blend = 0f; }

    /// <summary>While set, the camera stands exactly where Cine() last put it (the ending's shots).</summary>
    public bool cine;
    public void Cine(Vector3 at, Vector3 lookAt, float fieldOfView)
    {
        cine = true;
        pos = at; rot = Quaternion.LookRotation(lookAt - at); fov = fieldOfView;
    }
    public void EndCine() { cine = false; Snap(); }
    public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

    Vector3 FollowTarget()
    {
        if (peekT > 0) return peekPos;
        var p = Game.I.player.transform.position;
        return new Vector3(p.x, 0.4f, p.z + 0.6f);
    }

    public void Snap()
    {
        focus = FollowTarget();
        rot = Quaternion.Euler(Pitch, 0, 0);
        pos = focus - rot * Vector3.forward * Dist;
        fov = Fov; blend = 1f;
        Apply();
    }

    void Apply()
    {
        Vector3 off = shake > 0 ? Random.insideUnitSphere * shake : Vector3.zero;
        cam.transform.SetPositionAndRotation(pos + off, rot);
        cam.fieldOfView = fov;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        var g = Game.I;
        Vector3 wantPos; Quaternion wantRot; float wantFov;
        float aspect = Mathf.Max(0.3f, cam.aspect);
        if (cine) { shake = Mathf.Max(0, shake - dt * 1.2f); Apply(); return; }
        if (!IntroDone)
        {
            introT += dt;
            focus = FollowTarget();
            Quaternion endRot = Quaternion.Euler(Pitch, 0, 0);
            Vector3 endPos = focus - endRot * Vector3.forward * (Dist * Mathf.Clamp(0.56f / aspect, 0.62f, 1.12f));
            float ik = Tw.InOut(Mathf.Clamp01((introT - IntroHold) / IntroDur));
            // drift gently while the title is up, then swoop
            Vector3 drift = introRot * Vector3.forward * (Mathf.Min(introT, IntroHold) * 3f);
            pos = Vector3.Lerp(introPos + drift, endPos, ik);
            rot = Quaternion.Slerp(introRot, endRot, ik);
            fov = Fov;
            Apply();
            return;
        }
        if (peekT > 0) peekT -= dt;
        switch (mode)
        {
            case Mode.Close:
            {
                wantPos = new Vector3(closeFocus.x, 0, closeFocus.z) + closeOffset;
                wantRot = Quaternion.LookRotation(closeFocus - wantPos);
                wantFov = 40f;
                break;
            }
            case Mode.Map:
            {
                Bounds b = g.world.ownedBounds;
                wantRot = Quaternion.Euler(60f, 0, 0);
                wantFov = Fov;
                float tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
                float dx = (b.extents.x + 5f) / (tan * aspect);
                float dz = (b.extents.z + 3f) * Mathf.Sin(60f * Mathf.Deg2Rad) / tan + b.extents.z * 0.5f;
                wantPos = b.center - wantRot * Vector3.forward * Mathf.Max(dx, dz);
                break;
            }
            default:
            {
                focus = Vector3.Lerp(focus, FollowTarget(), 1 - Mathf.Exp(-(peekT > 0 ? 3.5f : 7f) * dt));
                wantRot = Quaternion.Euler(Pitch, 0, 0);
                // wider screens can sit a little closer without losing the sides
                float dist = Dist * Mathf.Clamp(0.56f / aspect, 0.62f, 1.12f);
                wantPos = focus - wantRot * Vector3.forward * dist;
                wantFov = Fov;
                break;
            }
        }
        blend = Mathf.MoveTowards(blend, 1f, dt * 1.6f);
        float k = 1 - Mathf.Exp(-Mathf.Lerp(4.5f, 40f, blend * blend) * dt);
        if (mode == Mode.Follow && blend >= 1f) k = 1f;
        pos = Vector3.Lerp(pos, wantPos, k);
        rot = Quaternion.Slerp(rot, wantRot, k);
        fov = Mathf.Lerp(fov, wantFov, k);
        if (mode != Mode.Follow) focus = Vector3.Lerp(focus, mode == Mode.Map ? g.world.ownedBounds.center : closeFocus, k);
        shake = Mathf.Max(0, shake - dt * 1.2f);
        Apply();
    }
}
