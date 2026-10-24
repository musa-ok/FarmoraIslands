/// <summary>Promo codes, typed in from Settings. FARM50 gives 50 emeralds, once per player.</summary>
public static class Promo
{
    public enum Result { Ok, Used, Unknown }
    const string Farm50 = "FARM50";
    public const int Farm50Gems = 50;
    /// <summary>What the last code that worked gave.</summary>
    public static int LastGems;

    public static Result Redeem(string code)
    {
        code = (code ?? "").Trim().ToUpperInvariant();
        LastGems = 0;
        if (code == Farm50)
        {
            if (Save.D.promoCodes.Contains(code)) return Result.Used;
            Save.D.promoCodes.Add(code);
            LastGems = Farm50Gems;
            Game.I.AddGems(LastGems, false);
            return Result.Ok;
        }
        return Result.Unknown;
    }
}
