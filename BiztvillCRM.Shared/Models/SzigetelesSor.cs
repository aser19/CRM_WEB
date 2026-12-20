namespace BiztvillCRM.Shared.Models;

/// <summary>
/// Egy sor a "Villamos berendezés szigetelési ellenállás mérési jegyzőkönyv" melléklet táblázatából.
/// </summary>
public class SzigetelesSor
{
    public int Sorsz { get; set; }
    public string Megnevezes { get; set; } = "";
    public string Helye { get; set; } = "";
    public string Jele { get; set; } = "";
    public string UNevl { get; set; } = "400";
    public string UVizsg { get; set; } = "1000";
    public decimal? KabelHosszMeter { get; set; }
    public decimal? KabelHomerseklet { get; set; }
    public string? KabelFeszultseg { get; set; }
    public int? KabelKeresztmetszet { get; set; }
    public int? KabelErekSzama { get; set; }

    // 1. sor - fázis-nulla / fázis-védő értékek
    public string L1N { get; set; } = "-";
    public string L2N { get; set; } = "-";
    public string L3N { get; set; } = "-";
    public string PeL1 { get; set; } = "-";
    public string PeL2 { get; set; } = "-";
    public string PeL3 { get; set; } = "-";
    public string PeN { get; set; } = "-";

    // 2. sor - fázisok közötti / összesített értékek
    public string L1L2 { get; set; } = "-";
    public string L1L3 { get; set; } = "-";
    public string L2L3 { get; set; } = "-";
    public string L123N { get; set; } = "-";
    public string PeL123N { get; set; } = "-";
    public string PeL123 { get; set; } = "-";

    public string Minosites { get; set; } = "Nem értékelt";

    public bool MegfeleltE => SzigetelesErtekeles.Kiertekel(this).Minosites == "M";

    /// <summary>Egy új sor létrehozása a jelenlegi sor adatainak másolásával (a sorszám kivételével).</summary>
    public SzigetelesSor Masolat(int ujSorsz) => new()
    {
        Sorsz = ujSorsz,
        Megnevezes = Megnevezes,
        Helye = Helye,
        Jele = Jele,
        UNevl = UNevl,
        UVizsg = UVizsg,
        KabelHosszMeter = KabelHosszMeter,
        KabelHomerseklet = KabelHomerseklet,
        KabelFeszultseg = KabelFeszultseg,
        KabelKeresztmetszet = KabelKeresztmetszet,
        KabelErekSzama = KabelErekSzama,
        L1N = L1N,
        L2N = L2N,
        L3N = L3N,
        PeL1 = PeL1,
        PeL2 = PeL2,
        PeL3 = PeL3,
        PeN = PeN,
        L1L2 = L1L2,
        L1L3 = L1L3,
        L2L3 = L2L3,
        L123N = L123N,
        PeL123N = PeL123N,
        PeL123 = PeL123,
        Minosites = Minosites
    };
}
