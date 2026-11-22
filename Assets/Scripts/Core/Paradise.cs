/// <summary>
/// "Unlimited Resource Paradise": a one-time pack (on Google Play, sold in the United States only, $99.99).
/// Its owner has everything the game sells (every costume, work outfit, pet, vehicle, no ads, the pass of every season),
/// and their coins, emeralds, blocks, lucky-card tickets and boosts never run out: spending takes nothing away.
/// It is listed in the store only where the store sells it (where it reports a price for it).
/// </summary>
public static class Paradise
{
    public const string Id = "unlimited_resource_paradise";
    /// <summary>What the purses are kept at: far from an int's limit, so that earnings on top of it cannot overflow.</summary>
    public const int Full = 999999999, FullTickets = 9999, FullBoosts = 999;

    public static bool On => Save.D != null && Save.D.packs.Contains(Id);
    /// <summary>The store sells it to this player (it is not for sale in every country).</summary>
    public static bool Sold => Services.Store != null && !string.IsNullOrEmpty(Services.Store.PriceOf(Id));

    /// <summary>Gives everything and fills the purses. Called when it is bought or restored, and at every start
    /// (so that whatever is added to the game later comes with it too).</summary>
    public static void Apply()
    {
        if (!On) return;
        var d = Save.D;
        for (int i = 0; i < Character.Costumes.Length; i++) if (!d.costumes.Contains(i)) d.costumes.Add(i);
        for (int i = 0; i < Character.WorkerOutfits.Length; i++) if (!d.workerOutfits.Contains(i)) d.workerOutfits.Add(i);
        for (int i = 0; i < Balance.PetCost.Length; i++) if (!d.pets.Contains(i)) d.pets.Add(i);
        for (int i = 0; i < Balance.VehicleCost.Length; i++) if (!d.vehicles.Contains(i)) d.vehicles.Add(i);
        d.noAds = true;
        Fill();
    }

    /// <summary>Tops every purse up again.</summary>
    public static void Fill()
    {
        var d = Save.D;
        d.coins = Full; d.gems = Full; d.blocks = Full;
        if (d.cardTickets < FullTickets) d.cardTickets = FullTickets;
        for (int b = 0; b < Balance.BoostSeconds.Length; b++)
        {
            while (d.boostOwned.Count <= b) d.boostOwned.Add(0);
            if (d.boostOwned[b] < FullBoosts) d.boostOwned[b] = FullBoosts;
        }
        Save.Dirty();
    }
}
