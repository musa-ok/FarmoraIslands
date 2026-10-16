using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Entry point. The scene is empty: the whole game is assembled here at start-up.</summary>
public class Game : MonoBehaviour
{
    public enum State { Playing, Mini, Map, Intro, Cine }       // Cine: the ending is playing
    /// <summary>Set by the test bot to start straight in the game.</summary>
    public static bool SkipIntro;

    public static Game I;
    /// <summary>The time a frame took, for the things that follow the clock on the wall (the screen's own motion, timers
    /// of boosts and saving). When frames are being made at a fixed step (a film being recorded, the play-through bot
    /// running hours in minutes) it is that step, so that those things keep pace with the game.</summary>
    public static float RealDt => Time.captureFramerate > 0 ? Time.deltaTime : Time.unscaledDeltaTime;
    /// <summary>Test mode (free purchases off the phone, test ads, device details in Settings). It is the "testMode" switch in
    /// Assets/Resources/services.json and must be off in a store build.</summary>
    public static bool TestTools => Services.C.testMode;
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
    /// <summary>A window is open over the game.</summary>
    public bool PopupOpen => hud.PopupOpen;
    float goalT;
    int iconFrame;
    /// <summary>How many times the icons had to be drawn again (0 on a healthy device).</summary>
    public static int iconRedraws;
    float rainIn = 150f, rainLeft;

    // keeps things correct when the editor enters play mode without a domain reload
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        I = null;
        Mats.Reset(); Models.Reset(); Icons.Reset(); UIKit.Font = null;
        Tw.Clear();
        GameEvents.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I == null) new GameObject("Game").AddComponent<Game>();
    }

    void Awake()
    {
        I = this;
        // systems talk through GameEvents; everything subscribes afresh on every (re)start
        GameEvents.Clear();
        Balance.Check();
        GameEvents.CropHarvested += (crop, n, byPlayer) => AddCropXp(crop, n);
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
        // listeners (they read the save, so they come after it is loaded)
        Ads.Init();
        Store.Init();
        Progress.Init();
        Stats.Init();
        Quests.Init();
        Achievements.Init();
        Tutorial.Init();
        Collection.Init();
        Analytics.Init();
        Haptics.Init();
        Rating.Init();
        Leaderboard.Init();
        Season.Init();
        Deals.Init();
        Notify.Init();
        Mats.Init();
        UIKit.Init();

        // ---- light & atmosphere
        var sunGo = new GameObject("Sun");
        sunGo.transform.SetParent(transform, false);
        sunGo.transform.rotation = Quaternion.Euler(52, 58, 0);
        sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.975f, 0.92f);
        sun.intensity = 1.16f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 1f;
        RenderSettings.skybox = Mats.Sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white;
        RenderSettings.fog = false;
        DayNight.Create(this);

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

        Sfx.Enabled = Save.D.sound; Sfx.MusicOn = Save.D.music;
        Sfx.Create(transform);
        Fx.Create(transform);

        // ---- water
        var wb = new MeshB();
        const float ws = 320f;
        wb.RRect(Vector3.zero, ws * 2, ws * 2, 1f, 1);
        water = Models.Make("Water", wb.ToMesh("water"), Mats.Water, transform, false).transform;
        water.position = new Vector3(0, Island.WaterY, 0);

        // ---- far scenery
        // (the lighthouse that stood far out to the north as scenery is a real place now: see World.AddLighthouse)
        for (int i = 0; i < 6; i++)
        {
            var c = Models.Make("Cloud", Models.Cloud(i), Mats.Toon, transform, false);
            c.transform.position = new Vector3(-70f + i * 30f + (i % 2) * 9f, 15f + (i % 3) * 4f, 95f + (i % 2) * 22f);
            c.transform.localScale = Vector3.one * (2.2f + (i % 3) * 0.6f);
        }

        Icons.Init();

        Pool.Reset(transform);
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
            // first the studio's card, then (as it fades) the game's own opening
            hud.PlayStudio(() => { rig.StartIntro(); hud.PlayIntro(); });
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
    public float MoveSpeed => player.riding != null ? Tractor.Speed : Balance.WalkSpeed * Pet.WalkMul * (1f + Balance.WalkSpeedPerLevel * Save.D.speedLvl) * (player.Boosted ? Player.VehicleSpeed(Save.D.vehicle) : 1f);

    /// <summary>Crops level up as you harvest them; every level adds 15% to their price.</summary>
    public static int CropLevel(Item it)
    {
        int ci = Balance.CropIndex(it);
        if (ci < 0) return 0;
        int xp = Save.D.cropXp[ci], lvl = 0;
        while (lvl < Balance.CropXpSteps.Length && xp >= Balance.CropXpSteps[lvl]) lvl++;
        return lvl;
    }

    public void AddCropXp(Item it, int n)
    {
        int ci = Balance.CropIndex(it);
        if (ci < 0) return;
        int before = CropLevel(it);
        Save.D.cropXp[ci] += n;
        Save.Dirty();
        int after = CropLevel(it);
        if (after > before)
        {
            GameEvents.Toast(Loc.Crop(it) + "  " + Loc.T("lvl") + (after + 1) + "!");
            Sfx.Hire();
            Fx.Confetti(player.Chest + Vector3.up, 24);
            GameEvents.CropLevel(it, after);
        }
    }

    /// <summary>What an item is worth with the player's income upgrade and crop level, before any boost.</summary>
    public static float BasePrice(Item it)
    {
        // (what a factory makes is worth more for each level of that factory)
        int fac = System.Array.IndexOf(Balance.FactoryOutput, it);
        float made = fac >= 0 && fac < Save.D.factoryLvl.Count ? 1f + Balance.FactoryPricePerLevel * Save.D.factoryLvl[fac] : 1f;
        return Balance.Price[(int)it] * made * (1f + Balance.PricePerIncomeLevel * Save.D.priceLvl) * (1f + Balance.PricePerCropLevel * CropLevel(it)) * Prestige.PriceMul;
    }

    public int PriceOf(Item it)
    {
        return Mathf.CeilToInt(BasePrice(it) * Boosts.CoinMul * Season.PriceMul(it) * Pet.PriceMul);
    }

    public void AddCoins(int n) { Save.D.coins += n; TotalEarned += n; Save.Dirty(); GameEvents.Coins(n); }
    /// <summary>earned: emeralds won by playing, which also fill the piggy bank (not bought ones, the mine's, or the piggy bank's own).</summary>
    public void AddGems(int n, bool earned = true) { Save.D.gems += n; if (earned) Store.FeedPiggy(n); Save.Dirty(); GameEvents.Gems(n); }
    public void AddBlocks(int n) { Save.D.blocks += n; Save.Dirty(); }

    public bool Spend(Cur cur, int n)
    {
        if (cur == Cur.Coin) { if (Save.D.coins < n) return false; Save.D.coins -= n; }
        else { if (Save.D.blocks < n) return false; Save.D.blocks -= n; }
        Save.Dirty();
        if (cur == Cur.Coin) GameEvents.Coins(-n);
        return true;
    }

    public bool SpendGems(int n)
    {
        if (Save.D.gems < n) return false;
        Save.D.gems -= n; Save.Dirty();
        GameEvents.Gems(-n);
        return true;
    }

    public void ResetProgress()
    {
        Save.Reset();
        Save.D.firstSeen = Offline.Now;
        Restart();
    }

    /// <summary>Builds the whole game again from what is in the save now.</summary>
    public void Restart()
    {
        Tw.Clear();
        InputCtl.Locked = false;
        I = null;
        Destroy(gameObject);
        new GameObject("Reboot").AddComponent<Reboot>();
    }

    // ================================================================== modes
    float netT;

    public void ActionDown()
    {
        if (state != State.Playing || InputCtl.Blocked) return;
        switch (player.action)
        {
            case ActionKind.Tree: if (player.nearTree != null && player.nearTree.ripe) StartMini(player.nearTree); return;
            case ActionKind.Milk: if (player.nearCow != null) StartMini(player.nearCow); return;
            case ActionKind.Fish: if (player.nearFishing != null) { hud.CloseKind("farm1"); Sfx.Tap(); player.nearFishing.Press(player); } return;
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
        GameEvents.Toast(Loc.T("rain"));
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
            if (hud.StudioShowing) { if (InputCtl.TapThisFrame) hud.SkipStudio(); }
            else if (InputCtl.TapThisFrame) rig.SkipIntroHold();
            if (!hud.StudioShowing && rig.IntroDone)
            {
                state = State.Playing; InputCtl.Locked = false;
                // today's login reward is offered as soon as the game has opened
                if (!Save.Disabled && Daily.Available && Offline.PendingCoins <= 0 && !Tutorial.Guided) Tw.After(0.7f, () => { if (state == State.Playing && !hud.PopupOpen) hud.OpenDaily(); }, this);
            }
        }
        player.frozen = rig.Peeking;
        if (state != State.Intro) Boosts.Tick(RealDt);
        Ads.Tick(dt);
        // without a connection the game waits (unless the offline pack was bought)
        netT -= RealDt;
        if (netT <= 0) { netT = 1f; hud.ShowNoNet(state != State.Intro && !Net.MayPlay); }
        // what the staff earned while the game was closed is shown as soon as nothing else is on screen
        if (Offline.PendingCoins > 0 && state == State.Playing && !hud.PopupOpen && !hud.AdShowing && !rig.Peeking) hud.OpenOffline();
        else if (Rating.Due && state == State.Playing && !hud.PopupOpen && !hud.AdShowing && !rig.Peeking) hud.OpenRate();
        // (during the opening a frame moves the show on by a thirtieth of a second at most: a slow start cannot swallow it)
        Tw.Tick(hud != null && hud.StudioShowing ? Mathf.Min(dt, 1f / 30f) : dt);
        Save.Tick(RealDt);
        Analytics.Tick(RealDt);
        // icons are drawn before the first frame; on phones where that came out empty they are drawn again
        iconFrame++;
        if ((iconFrame == 3 || iconFrame == 40 || iconFrame == 200) && Icons.LooksBlank()) { Icons.Redraw(); iconRedraws++; }
        // once a second: new customers arrive, and the day's quests are made when the date changes
        goalT -= RealDt;
        if (goalT <= 0 && state != State.Intro) { goalT = 1f; Quests.Refresh(); Tutorial.Check(); if (Orders.Tick()) hud.OrdersChanged(); Ending.Check(); }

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
        if (kb != null && kb.spaceKey.wasPressedThisFrame && state == State.Playing && player.action != ActionKind.None && !InputCtl.Blocked) ActionDown();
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

    void OnApplicationPause(bool paused) { Offline.Away(paused); if (paused) { Analytics.SessionEnd(); Notify.Schedule(); Save.Flush(); } else Notify.Cancel(); }
    void OnApplicationFocus(bool focus) { if (!focus) Save.Flush(); }
    void OnApplicationQuit() { Analytics.SessionEnd(); Notify.Schedule(); Save.Flush(); }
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
