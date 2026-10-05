using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Entry point. The scene is empty: the whole game is assembled here at start-up.</summary>
public class Game : MonoBehaviour
{
    public enum State { Playing, Mini, Map, Intro }
    /// <summary>Set by the test bot to start straight in the game.</summary>
    public static bool SkipIntro;

    public static Game I;
    public const int CostumeCost = 30, OutfitCost = 20;
    /// <summary>Shows the "TEST" top-up button in Settings. Set to false before a store release.</summary>
    public const bool TestTools = true;
    public static int TotalEarned;

    public State state;
    public World world;
    public Player player;
    public CameraRig rig;
    public Hud hud;
    public Light sun;

    Transform water;
    IMiniGame mini;
    bool miniDone;
    public bool raining;
    public float incomeBoostT;          // seconds of "2x income" left (rewarded ad)
    float rainIn = 150f, rainLeft;

    // keeps things correct when the editor enters play mode without a domain reload
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        I = null;
        Mats.Reset(); Models.Reset(); Icons.Reset(); UIKit.Font = null;
        Tw.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I == null) new GameObject("Game").AddComponent<Game>();
    }

    void Awake()
    {
        I = this;
#if UNITY_WEBGL && !UNITY_EDITOR
        Application.targetFrameRate = -1;   // let the browser pace frames
#else
        Application.targetFrameRate = 60;
#endif
        QualitySettings.vSyncCount = 0;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        InputCtl.Locked = false; InputCtl.Override = Vector2.zero;
        Tw.Clear();

        TuneForDevice();

        Save.Load();
        Loc.Init(Save.D.lang);
        Mats.Init();
        UIKit.Init();

        // ---- light & atmosphere
        var sunGo = new GameObject("Sun");
        sunGo.transform.SetParent(transform, false);
        sunGo.transform.rotation = Quaternion.Euler(52, 58, 0);
        sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.975f, 0.92f);
        sun.intensity = 1.08f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 1f;
        RenderSettings.skybox = Mats.Sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white;
        RenderSettings.fog = false;

        // ---- camera
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.SetParent(transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.nearClipPlane = 1f; cam.farClipPlane = 420f;
        cam.cullingMask = ~(1 << 31);
        cam.allowHDR = true;
        camGo.AddComponent<AudioListener>();
        var cd = cam.GetUniversalAdditionalCameraData();
        cd.renderPostProcessing = true;
        cd.renderShadows = true;
        rig = camGo.AddComponent<CameraRig>();
        rig.cam = cam;

        var vol = new GameObject("PostFx").AddComponent<Volume>();
        vol.transform.SetParent(transform, false);
        vol.isGlobal = true;
        // Authored as an asset (see BuildTools.CreatePostFx) so its shaders survive build stripping.
        var prof = Resources.Load<VolumeProfile>("PostFx");
        vol.sharedProfile = prof;

        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.transform.SetParent(transform, false);
            var module = es.AddComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null) module.AssignDefaultActions();
        }

        Sfx.Enabled = Save.D.sound;
        Sfx.Create(transform);
        Fx.Create(transform);

        // ---- water
        var wb = new MeshB();
        const float ws = 320f;
        wb.RRect(Vector3.zero, ws * 2, ws * 2, 1f, 1);
        water = Models.Make("Water", wb.ToMesh("water"), Mats.Water, transform, false).transform;
        water.position = new Vector3(0, Island.WaterY, 0);

        // ---- far scenery
        var lh = Models.Make("Lighthouse", Models.Lighthouse, Mats.Toon, transform);
        lh.transform.position = new Vector3(2f, Island.WaterY, 64f);
        for (int i = 0; i < 6; i++)
        {
            var c = Models.Make("Cloud", Models.Cloud(i), Mats.Toon, transform, false);
            c.transform.position = new Vector3(-70f + i * 30f + (i % 2) * 9f, 15f + (i % 3) * 4f, 95f + (i % 2) * 22f);
            c.transform.localScale = Vector3.one * (2.2f + (i % 3) * 0.6f);
        }

        Icons.Init();

        world = new GameObject("World").AddComponent<World>();
        world.transform.SetParent(transform, false);
        world.Build();
        player = Player.Create(transform);
        Vector3 start = new Vector3(Save.D.px, 0, Save.D.pz);
        if (!world.island.CanStand(start.x, start.z)) start = new Vector3(4.4f, 0, 2.6f);
        player.transform.position = world.Move(start, start, 0.3f);
        player.transform.rotation = Quaternion.Euler(0, 180, 0);
        hud = Hud.Create(transform);
        player.inv.Changed += hud.RefreshInventory;
        hud.RefreshInventory();
        rig.Snap();
        Offline.Boot();
        if (!SkipIntro)
        {
            // opening: the title drops in over a high view of the sea, then the camera swoops down to the farmer
            state = State.Intro;
            InputCtl.Locked = true;
            rig.StartIntro();
            hud.PlayIntro();
        }
    }

    /// <summary>Caps the render resolution on very dense phone screens and eases off on weak devices.</summary>
    static void TuneForDevice()
    {
#if !UNITY_EDITOR
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null || !Application.isMobilePlatform) return;
        bool weak = SystemInfo.systemMemorySize < 3500 || SystemInfo.processorCount <= 4;
        int longSide = Mathf.Max(Screen.width, Screen.height);
        urp.renderScale = Mathf.Clamp((weak ? 1500f : 2200f) / longSide, 0.6f, 1f);
        urp.msaaSampleCount = weak ? 2 : 4;
        if (weak) urp.shadowDistance = 34f;
#endif
    }

    // ================================================================== economy
    public float MoveSpeed => player.riding != null ? Tractor.Speed : 4.4f * (1f + 0.07f * Save.D.speedLvl) * (player.Boosted ? Player.VehicleSpeed(Save.D.vehicle) : 1f);

    static readonly int[] XpSteps = { 40, 120, 280, 600, 1200 };

    /// <summary>Crops level up as you harvest them; every level adds 15% to their price.</summary>
    public static int CropLevel(Item it)
    {
        int ci = Models.CropIndex(it);
        if (ci < 0) return 0;
        int xp = Save.D.cropXp[ci], lvl = 0;
        while (lvl < XpSteps.Length && xp >= XpSteps[lvl]) lvl++;
        return lvl;
    }

    public void AddCropXp(Item it, int n)
    {
        int ci = Models.CropIndex(it);
        if (ci < 0) return;
        int before = CropLevel(it);
        Save.D.cropXp[ci] += n;
        Save.Dirty();
        int after = CropLevel(it);
        if (after > before)
        {
            hud.Toast(Loc.Crop(it) + "  " + Loc.T("lvl") + (after + 1) + "!");
            Sfx.Hire();
            Fx.Confetti(player.Chest + Vector3.up, 24);
            hud.RefreshInventory();
        }
    }

    public int PriceOf(Item it)
    {
        return Mathf.CeilToInt(Models.Price[(int)it] * (1f + 0.15f * Save.D.priceLvl) * (1f + 0.15f * CropLevel(it)) * (incomeBoostT > 0 ? 2f : 1f));
    }

    public void AddCoins(int n) { Save.D.coins += n; TotalEarned += n; Save.Dirty(); }
    public void AddGems(int n) { Save.D.gems += n; Save.Dirty(); }
    public void AddBlocks(int n) { Save.D.blocks += n; Save.Dirty(); }

    public bool Spend(Cur cur, int n)
    {
        if (cur == Cur.Coin) { if (Save.D.coins < n) return false; Save.D.coins -= n; }
        else { if (Save.D.blocks < n) return false; Save.D.blocks -= n; }
        Save.Dirty();
        return true;
    }

    public bool SpendGems(int n)
    {
        if (Save.D.gems < n) return false;
        Save.D.gems -= n; Save.Dirty();
        return true;
    }

    // backpack, speed, income, fishing rod
    public static readonly int[] UpMax = { 8, 5, 6, 4 };
    static readonly float[] UpBase = { 80, 120, 250, 300 }, UpMul = { 2.0f, 2.3f, 2.4f, 2.2f };

    public int UpgradeLevel(int i) { return i == 0 ? Save.D.capLvl : i == 1 ? Save.D.speedLvl : i == 2 ? Save.D.priceLvl : Save.D.rodLvl; }
    public int UpgradeMax(int i) { return UpMax[i]; }
    public int UpgradeCost(int i) { return Mathf.RoundToInt(UpBase[i] * Mathf.Pow(UpMul[i], UpgradeLevel(i)) / 10f) * 10; }

    public bool BuyUpgrade(int i)
    {
        if (UpgradeLevel(i) >= UpMax[i] || !Spend(Cur.Coin, UpgradeCost(i))) return false;
        if (i == 0) Save.D.capLvl++; else if (i == 1) Save.D.speedLvl++; else if (i == 2) Save.D.priceLvl++; else Save.D.rodLvl++;
        Save.Dirty();
        hud.RefreshInventory();
        return true;
    }

    public void ResetProgress()
    {
        Save.Reset();
        Tw.Clear();
        InputCtl.Locked = false;
        I = null;
        Destroy(gameObject);
        new GameObject("Reboot").AddComponent<Reboot>();
    }

    // ================================================================== modes
    public void ActionDown()
    {
        if (state != State.Playing) return;
        switch (player.action)
        {
            case ActionKind.Tree: if (player.nearTree != null && player.nearTree.ripe) StartMini(player.nearTree); return;
            case ActionKind.Milk: if (player.nearCow != null) StartMini(player.nearCow); return;
            case ActionKind.Fish: if (player.nearFishing != null) { Sfx.Tap(); player.nearFishing.Press(player); } return;
            case ActionKind.Honey: if (player.nearHive != null) world.apiary.Harvest(player.nearHive, player); return;
            case ActionKind.Tractor:
                if (player.riding != null) player.riding.Dismount();
                else if (player.nearTractor != null) player.nearTractor.Mount(player);
                return;
        }
        player.ToggleTool();
    }

    public void ActionUp() { if (player != null) player.actionHeld = false; }

    /// <summary>Second action button: next to a cow it clips the milking machine on instead of milking by hand.</summary>
    public void ActionAlt()
    {
        if (state != State.Playing) return;
        if (CowPen.HasMachine && player.action == ActionKind.Milk && player.nearCow != null && player.nearCow.Attach()) { player.ch.workT = 0.4f; Sfx.Tap(); }
    }

    public void StartMini(IMiniGame m)
    {
        if (state != State.Playing) return;
        if (player.inv.Free <= 0) { player.SayFull(); return; }
        Sfx.Tap();
        state = State.Mini; mini = m; miniDone = false;
        InputCtl.Locked = true;
        m.Begin(player.inv.Free);
        Vector3 from = player.transform.position, to = m.StandPos, focus = m.FocusPos;
        Quaternion fr = player.transform.rotation, tr = Quaternion.LookRotation(new Vector3(focus.x - to.x, 0, focus.z - to.z));
        Tw.Run(0.25f, k => { player.transform.position = Vector3.Lerp(from, to, k); player.transform.rotation = Quaternion.Slerp(fr, tr, k); }, null, 0, Tw.OutCubic, player);
        rig.closeFocus = focus;
        rig.closeOffset = m.CamOffset(Mathf.Max(0.3f, rig.cam.aspect));
        rig.SetMode(CameraRig.Mode.Close);
        hud.ShowShake(true, m.Title);
    }

    public void TapMini()
    {
        if (state != State.Mini || miniDone) return;
        mini.Tap();
        player.ch.Kick();
    }

    void EndMini()
    {
        mini.Finish(player);
        state = State.Playing;
        InputCtl.Locked = hud.PopupOpen;
        rig.SetMode(CameraRig.Mode.Follow);
        hud.ShowShake(false, null);
    }

    public void StartRain(float seconds)
    {
        raining = true; rainLeft = seconds;
        hud.Toast(Loc.T("rain"));
    }

    public void ToggleMap()
    {
        if (state == State.Playing) { hud.Close(); state = State.Map; InputCtl.Locked = true; rig.SetMode(CameraRig.Mode.Map); }
        else if (state == State.Map) { state = State.Playing; InputCtl.Locked = false; rig.SetMode(CameraRig.Mode.Follow); }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        InputCtl.Tick();
        if (state == State.Intro)
        {
            if (InputCtl.TapThisFrame) rig.SkipIntroHold();
            if (rig.IntroDone)
            {
                state = State.Playing; InputCtl.Locked = false;
                // today's login reward is offered as soon as the game has opened
                if (!Save.Disabled && Daily.Available && Offline.PendingCoins <= 0) Tw.After(0.7f, () => { if (state == State.Playing && !hud.PopupOpen) hud.OpenDaily(); }, this);
            }
        }
        player.frozen = rig.Peeking;
        if (incomeBoostT > 0) incomeBoostT -= Time.unscaledDeltaTime;
        Ads.Tick(dt);
        // what the staff earned while the game was closed is shown as soon as nothing else is on screen
        if (Offline.PendingCoins > 0 && state == State.Playing && !hud.PopupOpen && !hud.AdShowing && !rig.Peeking) hud.OpenOffline();
        Tw.Tick(dt);
        Save.Tick(Time.unscaledDeltaTime);

        if (state == State.Mini)
        {
            if (InputCtl.TapThisFrame) TapMini();
            hud.SetShake(mini.Progress);
            if (!miniDone && mini.Tick(dt)) { miniDone = true; Tw.After(0.75f, EndMini, this); }
        }

        // a shower now and then: it waters every seeded cell and doubles growth while it lasts
        if (raining)
        {
            rainLeft -= dt;
            Fx.Rain(rig.Focus);
            if (rainLeft <= 0) { raining = false; rainIn = UnityEngine.Random.Range(170f, 260f); }
        }
        else if (world.markets.Count > 0 && state == State.Playing)
        {
            rainIn -= dt;
            if (rainIn <= 0) StartRain(24f);
        }
        sun.intensity = Mathf.MoveTowards(sun.intensity, raining ? 0.86f : 1.08f, dt * 0.3f);
        if (state == State.Map && InputCtl.TapThisFrame) ToggleMap();

        // Android back button / Esc
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.wasPressedThisFrame && state == State.Playing && player.action != ActionKind.None) ActionDown();
        if (kb != null && kb.eKey.wasPressedThisFrame) ActionAlt();
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (hud.PopupOpen) hud.Close();
            else if (state == State.Map) ToggleMap();
        }
    }

    void LateUpdate()
    {
        // keep the sea centred under the view; its pattern is world-space so it never appears to move
        Vector3 f = rig.Focus;
        water.position = new Vector3(Mathf.Round(f.x), Island.WaterY, Mathf.Round(f.z));
    }

    void OnApplicationPause(bool paused) { Offline.Away(paused); if (paused) Save.Flush(); }
    void OnApplicationFocus(bool focus) { if (!focus) Save.Flush(); }
    void OnApplicationQuit() { Save.Flush(); }
}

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

/// <summary>Starts a fresh Game one frame after the old one was torn down (progress reset).</summary>
public class Reboot : MonoBehaviour
{
    void Update()
    {
        if (Game.I == null) new GameObject("Game").AddComponent<Game>();
        Destroy(gameObject);
    }
}
