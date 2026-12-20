namespace BiztvillCRM.Shared.Models;

public static class MeresEredmeny
{
    public const string Megfelelt = "MEGFELELT";
    public const string NemFeleltMeg = "NEM FELELT MEG";

    public static string? Megjeleniteshez(string? eredmeny)
    {
        var ertek = eredmeny?.Trim();
        if (string.Equals(ertek, Megfelelt, StringComparison.OrdinalIgnoreCase))
            return Megfelelt;
        if (string.Equals(ertek, NemFeleltMeg, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(ertek, "NEM MEGFELELT", StringComparison.OrdinalIgnoreCase))
            return NemFeleltMeg;
        return null;
    }
}
