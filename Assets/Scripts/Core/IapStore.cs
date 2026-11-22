using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>
/// The real store (App Store / Google Play, through Unity IAP 5) behind the game's IStoreBackend. It is used on phones;
/// the editor and the desktop build keep the stand-in store.
/// Every pack in Balance.Packs that has a price is a product: one-time packs (Pack.once) are non-consumable, the rest
/// consumable. The product id in App Store Connect is the bundle id + "." + the pack id (com.nexusys.farmland.gems1);
/// in Google Play it is the pack id alone (gems1).
/// A purchase is granted when the store reports it, the save is written, and only then is it finished with the store:
/// a purchase cut off by a crash (or approved later, as with Ask to Buy) comes back at the next start and is granted then.
/// </summary>
public class IapStore : IStoreBackend
{
    StoreController store;
    bool connected, fetched, connecting;
    float retryAt;
    string buying; Action<bool> buyDone;
    Action<string[]> restoreDone; readonly List<string> restored = new List<string>();
    // store events are handled on the main thread, and purchases are granted only once the game is running
    readonly Queue<Action> calls = new Queue<Action>();
    readonly Queue<PendingOrder> pending = new Queue<PendingOrder>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        if (!Application.isMobilePlatform) return;
        var s = new IapStore();
        Services.Store = s;
        var go = new GameObject("IapPump");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<IapPump>().store = s;
        s.Begin();
    }

    static bool Apple => Application.platform == RuntimePlatform.IPhonePlayer;
    static string IdOf(Order o) { var items = o != null && o.CartOrdered != null ? o.CartOrdered.Items() : null; return items != null && items.Count > 0 && items[0].Product != null ? items[0].Product.definition.id : null; }
    void Main(Action a) { lock (calls) calls.Enqueue(a); }

    void Begin()
    {
        store = UnityIAPServices.StoreController();
        // every event is subscribed before connecting: unfinished purchases are delivered as soon as the store is reached
        store.OnPurchasePending += o => Main(() => pending.Enqueue(o));
        store.OnPurchaseFailed += o => Main(() => Failed(IdOf(o), o.FailureReason == PurchaseFailureReason.UserCancelled ? Store.Fail.Cancelled : Store.Fail.Failed, o.FailureReason + " " + o.Details));
        store.OnPurchaseDeferred += o => Main(() => Failed(IdOf(o), Store.Fail.Deferred, "deferred"));
        store.OnPurchaseConfirmed += o => { var f = o as FailedOrder; if (f != null) Debug.LogWarning("[Store] finishing " + IdOf(f) + " failed: " + f.FailureReason + " " + f.Details); };
        store.OnStoreConnected += () => Main(Connected);
        store.OnStoreDisconnected += e => Main(() => { connected = false; connecting = false; retryAt = Time.unscaledTime + 30f; Debug.LogWarning("[Store] disconnected: " + e.Message); });
        store.OnProductsFetched += list => Main(() => { fetched = true; Debug.Log("[Store] " + list.Count + " products"); CheckSubs(); });
        store.OnCheckEntitlement += e => Main(() => SubChecked(e));
        store.OnProductsFetchFailed += e => Main(() => { Debug.LogWarning("[Store] products not found: " + e.FailureReason); if (!fetched) retryAt = Time.unscaledTime + 30f; });
        store.OnPurchasesFetched += orders => Main(() =>
        {
            if (restoreDone == null) return;
            foreach (var o in orders.ConfirmedOrders) { string id = IdOf(o); if (id != null) restored.Add(id); }
            foreach (var o in orders.PendingOrders) { string id = IdOf(o); if (id != null) restored.Add(id); }
            EndRestore();
        });
        store.OnPurchasesFetchFailed += e => Main(() => { Debug.LogWarning("[Store] purchases not read: " + e.Message); if (restoreDone != null) EndRestore(); });
        Connect();
    }

    async void Connect()
    {
        if (connecting || connected) return;
        connecting = true;
        try { await store.Connect(); }
        catch (Exception e) { Debug.LogWarning("[Store] connect failed: " + e.Message); connecting = false; retryAt = Time.unscaledTime + 30f; }
    }

    void Connected()
    {
        connected = true; connecting = false;
        var defs = new List<ProductDefinition>();
        foreach (var p in Balance.Packs)
        {
            if (string.IsNullOrEmpty(p.price)) continue;      // the free steps of the harvest ladder
            defs.Add(new ProductDefinition(p.id, Apple ? Application.identifier + "." + p.id : p.id, p.sub ? ProductType.Subscription : p.once ? ProductType.NonConsumable : ProductType.Consumable));
        }
        store.FetchProducts(defs);
        store.FetchPurchases();         // unfinished purchases come back through OnPurchasePending
    }

    /// <summary>Asks the store whether the subscriptions (the FarmPass) are still running: at every start, once the products are known.</summary>
    void CheckSubs()
    {
        foreach (var p in Balance.Packs)
        {
            if (!p.sub) continue;
            var pr = store.GetProductById(p.id);
            if (pr != null) store.CheckEntitlement(pr);
        }
    }

    void SubChecked(Entitlement e)
    {
        string id = e.Product != null ? e.Product.definition.id : null;
        var p = id != null ? Store.Find(id) : null;
        if (p == null || !p.sub) return;
        Debug.Log("[Store] subscription " + id + ": " + e.Status);
        if (e.Status == EntitlementStatus.FullyEntitled || e.Status == EntitlementStatus.EntitledButNotFinished) Season.GivePass();
        else if (e.Status == EntitlementStatus.NotEntitled) Season.SubEnded();
    }

    /// <summary>Called every frame by IapPump.</summary>
    public void Tick()
    {
        while (true) { Action a; lock (calls) { if (calls.Count == 0) break; a = calls.Dequeue(); } a(); }
        if (!connected && !connecting && Time.unscaledTime >= retryAt) { retryAt = Time.unscaledTime + 30f; Connect(); }
        else if (connected && !fetched && Time.unscaledTime >= retryAt) { retryAt = Time.unscaledTime + 30f; Connected(); }
        var g = Game.I;
        if (pending.Count == 0 || g == null || g.hud == null || g.world == null) return;
        while (pending.Count > 0) Deliver(pending.Dequeue());
    }

    void Deliver(PendingOrder order)
    {
        string id = IdOf(order);
        var p = id != null ? Store.Find(id) : null;
        if (restoreDone != null && p != null && p.once) restored.Add(id);       // a restored one-time pack: Store.Restore gives back its lasting parts
        else if (p != null && id == buying && buyDone != null)
        {
            var done = buyDone; buying = null; buyDone = null;
            done(true);         // Store.Buy grants the pack
        }
        else if (p != null && !(p.once && Store.Owned(p)))
        {
            // bought earlier and not finished (the game was closed, or a parent approved it later)
            Store.Grant(p);
            Game.I.hud.Toast(Loc.T(p.title) + "!");
            Sfx.Unlock();
        }
        Save.Flush();           // written before the store is told it may forget the purchase
        store.ConfirmPurchase(order);
    }

    void Failed(string id, Store.Fail why, string detail)
    {
        Debug.Log("[Store] purchase of " + id + " not done: " + detail);
        if (buyDone == null || (id != null && id != buying)) return;
        Store.LastFail = why;
        var done = buyDone; buying = null; buyDone = null;
        done(false);
    }

    void EndRestore()
    {
        var done = restoreDone; restoreDone = null;
        if (done != null) done(restored.ToArray());
    }

    // ---- IStoreBackend

    public bool Ready => connected && fetched;

    Product Find(string id)
    {
        if (!Ready) return null;
        var pr = store.GetProductById(id);
        return pr != null && pr.availableToPurchase ? pr : null;
    }

    public string PriceOf(string productId)
    {
        var pr = Find(productId);
        return pr != null && pr.metadata != null ? pr.metadata.localizedPriceString : null;
    }

    /// <summary>What the store charges for a product (for the analytics' purchase events). False for what is not a product.</summary>
    public bool PriceInfo(string productId, out decimal price, out string currency)
    {
        var pr = Find(productId);
        price = 0m; currency = null;
        if (pr == null || pr.metadata == null) return false;
        price = pr.metadata.localizedPrice; currency = pr.metadata.isoCurrencyCode;
        return price > 0m && !string.IsNullOrEmpty(currency);
    }

    public void Purchase(string productId, Action<bool> done)
    {
        var pr = Find(productId);
        if (pr == null || buyDone != null) { done(false); return; }
        buying = productId; buyDone = done;
        store.PurchaseProduct(pr);
    }

    public void Restore(Action<string[]> owned)
    {
        if (!connected || restoreDone != null) { owned(null); return; }
        restored.Clear();
        restoreDone = owned;
        // Apple: ask the App Store to sync this account's purchases first (it may ask for the password), then read them
        if (Apple) store.RestoreTransactions((ok, err) => Main(() => { if (!ok) Debug.LogWarning("[Store] restore: " + err); store.FetchPurchases(); }));
        else store.FetchPurchases();
    }
}

/// <summary>Gives the store a frame to work in: its events are handled here, on the main thread.</summary>
public class IapPump : MonoBehaviour
{
    [System.NonSerialized] public IapStore store;
    void Update() { if (store != null) store.Tick(); }
}
