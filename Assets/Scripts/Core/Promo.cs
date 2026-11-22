/// <summary>Promo codes, typed in from Settings. FARM50 gives 50 emeralds, once per player.
/// A second, secret code gives the "Unlimited Resource Paradise" pack (Paradise) for free; only its SHA-256 is kept here,
/// so the code itself cannot be read out of the game's files.</summary>
public static class Promo
{
    public enum Result { Ok, Used, Unknown }
    const string Farm50 = "FARM50";
    public const int Farm50Gems = 50;
    const string ParadiseHash = "ece3c25a8ae1fc28d4ded0e89dc20a380d3034e41fd2505e5b1ed0f4eb9893a7";
    /// <summary>What the last code that worked gave.</summary>
    public static int LastGems;
    public static bool LastParadise;

    public static Result Redeem(string code)
    {
        code = (code ?? "").Trim().ToUpperInvariant();
        LastGems = 0; LastParadise = false;
        if (code == Farm50)
        {
            if (Save.D.promoCodes.Contains(code)) return Result.Used;
            Save.D.promoCodes.Add(code);
            LastGems = Farm50Gems;
            Game.I.AddGems(LastGems, false);
            return Result.Ok;
        }
        if (Hash(code.Replace("-", "").Replace(" ", "")) == ParadiseHash)
        {
            if (Paradise.On) return Result.Used;
            Save.D.packs.Add(Paradise.Id);
            Paradise.Apply();
            if (Game.I.player != null) Game.I.player.SetVehicle(Balance.VehicleCost.Length - 1);
            LastParadise = true;
            return Result.Ok;
        }
        return Result.Unknown;
    }

    static string Hash(string s)
    {
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            var b = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s));
            var sb = new System.Text.StringBuilder(64);
            foreach (var x in b) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }
    }
}
