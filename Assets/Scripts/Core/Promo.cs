using UnityEngine;

/// <summary>
/// Promo codes, typed in from Settings. FARM50 gives 50 emeralds, once per player. The test code fills the purse with
/// emeralds and coins as often as it is typed, but only in test mode (services.json testMode): in the store builds it
/// is an unknown code like any other.
/// </summary>
public static class Promo
{
    public enum Result { Ok, Used, Unknown }
    const string Farm50 = "FARM50";
    public const int Farm50Gems = 50;
    const string TestCode = "NXV-ZMRT-7Q4K-9931";
    const int TestGems = 999999, TestCoins = 100000000, Cap = 1000000000;
    /// <summary>What the last code that worked gave.</summary>
    public static int LastGems, LastCoins;

    public static Result Redeem(string code)
    {
        code = (code ?? "").Trim().ToUpperInvariant();
        LastGems = LastCoins = 0;
        if (code == Farm50)
        {
            if (Save.D.promoCodes.Contains(code)) return Result.Used;
            Save.D.promoCodes.Add(code);
            LastGems = Farm50Gems;
            Game.I.AddGems(LastGems, false);
            return Result.Ok;
        }
        if (code == TestCode && Game.TestTools)
        {
            LastGems = Mathf.Max(0, Mathf.Min(TestGems, Cap - Save.D.gems));
            LastCoins = Mathf.Max(0, Mathf.Min(TestCoins, Cap - Save.D.coins));
            Game.I.AddGems(LastGems, false);
            Game.I.AddCoins(LastCoins);
            return Result.Ok;
        }
        return Result.Unknown;
    }
}
