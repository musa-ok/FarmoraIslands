#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
#define FARM_NOTIFY      // the notifications package only exists for phones (and the editor)
#endif
using System;
using System.Collections;
using UnityEngine;
#if FARM_NOTIFY
using Unity.Notifications;
#endif

/// <summary>
/// Reminders while the game is closed (local notifications, nothing is sent from a server). Two are set when the
/// game goes to the background and withdrawn when it comes back:
///  - the staff's earnings have stopped piling up (after Offline.MaxSeconds), if anybody is hired;
///  - every hive of the bee garden is full;
///  - a new ship has come into the harbour;
///  - the mines are full.
/// Permission is asked once, when the first hand is hired or the first hive is bought, never at the first launch.
/// It can be switched off in Settings.
/// </summary>
public static class Notify
{
    const string Channel = "farm";
    /// <summary>Seconds until each reminder as last worked out (0 = not needed), for the test bot.</summary>
    public static int EarningsIn, HivesIn, ShipIn, MinesIn;
    static bool started;

    public static void Init()
    {
        started = false;
        GameEvents.Purchased += (kind, what) => { if (kind == "hire" || BeeTree.Hives > 0) Ask(); };
        GameEvents.Unlocked += (id, newLand) => { if (id == "harbor" || id.StartsWith("mine_")) Ask(); };
        Cancel();
    }

    static bool Usable => !Application.isEditor && Application.isMobilePlatform;

    static void Start()
    {
        if (started) return;
        started = true;
#if FARM_NOTIFY
        if (!Usable) return;
        NotificationCenter.Initialize(new NotificationCenterArgs
        {
            AndroidChannelId = Channel, AndroidChannelName = Application.productName, AndroidChannelDescription = Loc.T("notify_channel"),
            PresentationOptions = NotificationPresentation.Alert | NotificationPresentation.Badge | NotificationPresentation.Sound,
        });
#endif
    }

    /// <summary>Asks for permission if it was never asked (the system shows its window only the first time).</summary>
    public static void Ask()
    {
        if (Save.D.notifyAsked || !Save.D.notify) return;
        Save.D.notifyAsked = true; Save.Dirty();
#if FARM_NOTIFY
        if (!Usable || Game.I == null) return;
        Start();
        Game.I.StartCoroutine(Request());
#endif
    }

#if FARM_NOTIFY
    static IEnumerator Request()
    {
        var request = NotificationCenter.RequestPermission();
        yield return request;
    }
#endif

    /// <summary>Works out when each reminder is due, from now.</summary>
    public static void Plan()
    {
        EarningsIn = Game.I != null && Game.I.world != null && Offline.RatePerMinute() > 0 ? Mathf.RoundToInt(Offline.MaxSeconds) : 0;
        long full = 0, now = Offline.Now;
        for (int i = 0; i < BeeTree.Hives; i++)
        {
            int missing = BeeTree.Cap - BeeTree.Combs(i);
            if (missing <= 0 || Save.D.beeNext[i] <= 0) continue;
            full = Math.Max(full, Save.D.beeNext[i] + (long)((missing - 1) * Balance.HoneycombSeconds));
        }
        HivesIn = full > now ? (int)(full - now) : 0;
        MinesIn = 0;
        if (Game.I != null && Game.I.world != null) foreach (var m in Game.I.world.mines) MinesIn = Mathf.Max(MinesIn, m.SecondsToFull);
        ShipIn = Shipping.Unlocked ? Shipping.SecondsLeft : 0;       // whether this one has sailed or not, a new ship is in by then
    }

    /// <summary>The game went to the background: set the reminders.</summary>
    public static void Schedule()
    {
        Plan();
        if (!Save.D.notify || !Save.D.notifyAsked) return;
#if FARM_NOTIFY
        if (!Usable) return;
        try
        {
            Start();
            NotificationCenter.CancelAllScheduledNotifications();
            if (EarningsIn >= 600) Send(1, Loc.T("notify_earn_t"), Loc.T("notify_earn"), EarningsIn);
            if (HivesIn >= 600) Send(2, Loc.T("notify_bee_t"), Loc.T("notify_bee"), HivesIn);
            if (MinesIn >= 600) Send(4, Loc.T("notify_mine_t"), Loc.T("notify_mine"), MinesIn);
            if (ShipIn >= 600) Send(3, Loc.T("notify_ship_t"), Loc.T("notify_ship"), ShipIn);
        }
        catch (Exception e) { Debug.LogWarning("Notify: " + e.Message); }
#endif
    }

#if FARM_NOTIFY
    static void Send(int id, string title, string text, int seconds)
    {
        NotificationCenter.ScheduleNotification(new Notification { Identifier = id, Title = title, Text = text }, new NotificationIntervalSchedule(TimeSpan.FromSeconds(seconds)));
    }
#endif

    /// <summary>The game is on screen again (or reminders were switched off): nothing needs to be said.</summary>
    public static void Cancel()
    {
#if FARM_NOTIFY
        if (!Usable || !Save.D.notifyAsked) return;
        try
        {
            Start();
            NotificationCenter.CancelAllScheduledNotifications();
            NotificationCenter.CancelAllDeliveredNotifications();
            NotificationCenter.ClearBadge();
        }
        catch (Exception e) { Debug.LogWarning("Notify: " + e.Message); }
#endif
    }
}
