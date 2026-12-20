using System.Globalization;

namespace BiztvillCRM.Shared.Models;

public sealed record SzigetelesMertErtek(string Nev, string Eredeti, decimal? Korrigalt, bool AlsoHatar);

public sealed record SzigetelesErtekelesEredmeny(
    decimal? HomersekletTenyezo,
    decimal? Hatarertek,
    string Minosites,
    string? Hiba,
    IReadOnlyList<SzigetelesMertErtek> Ertekek);

public static class SzigetelesErtekeles
{
    public const string Kisfeszultseg = "0,6/1";
    public const string Kozepfeszultseg = "3,6/6";
    public static readonly int[] Keresztmetszetek = [4, 6, 10, 16, 25, 35, 50, 70, 95, 120, 150, 185, 240, 300, 400, 500, 625, 800, 1000];

    private static readonly decimal[] KisfeszultsegTenyezok =
    [0.10m, 0.12m, 0.14m, 0.17m, 0.20m, 0.23m, 0.25m, 0.29m, 0.33m, 0.40m, 0.46m, 0.51m, 0.60m, 0.72m, 0.85m, 1.00m, 1.25m, 1.50m, 1.85m, 2.35m, 2.90m, 3.40m, 4.00m, 4.90m, 5.65m, 6.60m, 8.40m, 9.75m, 12.10m, 14.70m, 17.60m, 20.70m, 23.50m, 27.00m, 32.50m, 36.50m];
    private static readonly decimal[] KozepfeszultsegTenyezok =
    [0.49m, 0.51m, 0.53m, 0.55m, 0.57m, 0.60m, 0.61m, 0.65m, 0.67m, 0.71m, 0.75m, 0.79m, 0.83m, 0.88m, 0.94m, 1.00m, 1.09m, 1.20m, 1.34m, 1.60m, 1.97m, 2.35m, 3.05m, 3.52m, 4.33m, 5.15m, 6.25m, 7.46m, 9.09m, 10.90m, 13.00m, 14.90m, 17.50m, 21.30m, 25.00m, 28.60m];
    private static readonly decimal[] KozepfeszultsegHatarok = [100m, 90m, 80m, 70m, 60m, 55m, 50m, 45m, 40m, 35m, 30m, 25m, 20m, 15m];

    public static SzigetelesErtekelesEredmeny Kiertekel(SzigetelesSor sor)
    {
        var ertekek = new (string Nev, string Ertek)[]
        {
            ("L1-N", sor.L1N), ("L2-N", sor.L2N), ("L3-N", sor.L3N),
            ("PE-L1", sor.PeL1), ("PE-L2", sor.PeL2), ("PE-L3", sor.PeL3), ("PE-N", sor.PeN),
            ("L1-L2", sor.L1L2), ("L1-L3", sor.L1L3), ("L2-L3", sor.L2L3),
            ("L1,2,3-N", sor.L123N), ("PE-L1,2,3,N", sor.PeL123N), ("PE-L1,2,3", sor.PeL123)
        };
        SzigetelesErtekelesEredmeny Hiba(string uzenet) => new(null, null, "Nem értékelt", uzenet, []);

        if (sor.KabelHosszMeter is not > 0)
            return Hiba("Add meg a pozitív kábelhosszt méterben.");
        if (sor.KabelHomerseklet is not >= 5 or not <= 40)
            return Hiba("A kábel hőmérséklete 5 és 40 °C között adható meg.");
        if (sor.KabelFeszultseg is not (Kisfeszultseg or Kozepfeszultseg))
            return Hiba("Válaszd ki a kábel feszültségosztályát.");
        if (sor.KabelErekSzama is not > 0)
            return Hiba("Add meg a kábel ereinek pozitív számát.");
        if (!sor.KabelKeresztmetszet.HasValue || !Keresztmetszetek.Contains(sor.KabelKeresztmetszet.Value))
            return Hiba("Válaszd ki a táblázatban szereplő keresztmetszetet.");

        var keresztmetszet = sor.KabelKeresztmetszet.Value;
        decimal hatar;
        if (sor.KabelFeszultseg == Kozepfeszultseg)
        {
            var index = Array.IndexOf(Keresztmetszetek, keresztmetszet) - 5;
            if (index < 0)
                return Hiba("A táblázat nem ad határértéket ehhez a 3,6/6 kV-os keresztmetszethez.");
            hatar = KozepfeszultsegHatarok[index];
        }
        else if (keresztmetszet <= 25)
            hatar = sor.KabelErekSzama == 1 ? 8m : 50m;
        else if (keresztmetszet <= 95)
            hatar = sor.KabelErekSzama == 1 ? 4m : 40m;
        else
            hatar = sor.KabelErekSzama == 1 ? 2m : 30m;

        var homerseklet = sor.KabelHomerseklet.Value;
        var alsoIndex = (int)decimal.Floor(homerseklet) - 5;
        var tenyezok = sor.KabelFeszultseg == Kisfeszultseg ? KisfeszultsegTenyezok : KozepfeszultsegTenyezok;
        var tenyezo = tenyezok[alsoIndex];
        if (alsoIndex < tenyezok.Length - 1)
            tenyezo += (tenyezok[alsoIndex + 1] - tenyezo) * (homerseklet - decimal.Floor(homerseklet));

        var eredmenyek = new List<SzigetelesMertErtek>();
        var nemFelelMeg = false;
        var nemEldontheto = false;
        foreach (var (nev, eredeti) in ertekek)
        {
            var szoveg = eredeti?.Trim() ?? "";
            if (szoveg is "" or "-") continue;
            var alsoHatar = szoveg.StartsWith('>');
            if (alsoHatar) szoveg = szoveg[1..].TrimStart();
            if (!decimal.TryParse(szoveg.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var mert) || mert < 0)
                return Hiba($"Érvénytelen mért érték: {nev}. Szám, >szám vagy - adható meg.");
            decimal korrigalt;
            try
            {
                korrigalt = mert / 1_000_000m * (sor.KabelHosszMeter.Value / 1000m) * tenyezo;
            }
            catch (OverflowException)
            {
                return Hiba($"A(z) {nev} érték túl nagy a számításhoz.");
            }
            eredmenyek.Add(new(nev, eredeti ?? "", korrigalt, alsoHatar));
            if (korrigalt < hatar)
            {
                if (alsoHatar) nemEldontheto = true;
                else nemFelelMeg = true;
            }
        }
        if (eredmenyek.Count == 0)
            return new(tenyezo, hatar, "Nem értékelt", "Adj meg legalább egy mért értéket.", eredmenyek);
        return new(tenyezo, hatar, nemFelelMeg ? "NM" : nemEldontheto ? "Nem eldönthető" : "M",
            nemEldontheto && !nemFelelMeg ? "A > jellel megadott alsó határ nem éri el a követelményt." : null, eredmenyek);
    }

    public static string Formaz(decimal ertek) => ertek.ToString("0.############################", CultureInfo.GetCultureInfo("hu-HU"));
}
