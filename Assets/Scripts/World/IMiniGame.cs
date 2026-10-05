using System.Collections.Generic;
using UnityEngine;

/// <summary>A tap-fast mini-game (shake a tree, milk a cow) that Game runs with a close-up camera.</summary>
public interface IMiniGame
{
    string Title { get; }
    float Progress { get; }
    Vector3 StandPos { get; }      // where the player stands
    Vector3 FocusPos { get; }      // what the player faces / the camera looks at
    Vector3 CamOffset(float aspect);
    void Begin(int capacity);
    void Tap();
    bool Tick(float dt);           // true once finished
    void Finish(Player pl);
}
