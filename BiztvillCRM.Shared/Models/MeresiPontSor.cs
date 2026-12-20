namespace BiztvillCRM.Shared.Models;

/// <summary>
/// Vizsgált berendezés mérési pontjának egy sora.
/// A rendszer típusát (TN/TT/IT) a JegyzokonyvAdatok.MeresiRendszerTipus tárolja.
/// </summary>
public class MeresiPontSor
{
    public int Sorszam { get; set; }
    public string MeresiPontHelye { get; set; } = "";
    public string Modszer { get; set; } = "";
    public string TularamvedelemHelye { get; set; } = "";
    public string TularamvedelemTipusa { get; set; } = "";

    /// <summary>
    /// Olvadóbiztosíték (egyedi kioldási szorzójú) túláramvédelem esetén az áramkör típusa,
    /// amely meghatározza, melyik kioldási szorzót kell alkalmazni ("Eloszto" vagy "Vegaramkor").
    /// </summary>
    public string? AramkorTipus { get; set; }

    /// <summary>
    /// Opcionálisan megadható, a mérési ponton kialakulható zárlati áram (A).
    /// Csak akkor jelenik meg/értelmezett, ha a jegyzőkönyvön be van kapcsolva
    /// a zárlati áram ellenőrzése (lásd JegyzokonyvAdatok.ZarlatiAramEllenorzesEnabled).
    /// </summary>
    public decimal? ZarlatiAram { get; set; }

    /// <summary>
    /// A ZarlatiAram minősítése (MEGFELELT/NEM FELELT MEG), ha ki van töltve:
    /// MSZ EN 60898-1 szerint a biztosan kioldó áram I_t = 1,45 × In (hideg állapot, gyengébb követelmény).
    /// Null, ha nincs megadva zárlati áram vagy nincs ismert névleges áram.
    /// </summary>
    public string? ZarlatiAramMinosites { get; set; }

    public bool AVKCsatolva { get; set; } = false;
    public string AVK { get; set; } = "";
    public string PEFolytOhm { get; set; } = "";
    public bool PEFolytMegfelelt { get; set; } = false;
    public string ErtekOhm { get; set; } = "";
    public decimal? MertHurokimpedancia { get; set; }
    public string Minosites { get; set; } = "MEGFELELT";
    public string Megjegyzes { get; set; } = "";
    public string HelyisegNev { get; set; } = "";

    /// <summary>
    /// EPH (kiegyenlítő védelem) módnál igaz, ha a mért érték 2 és 10 Ω között van
    /// (MEGFELELT, de figyelmeztetést igényel).
    /// </summary>
    public bool MinositesFigyelmeztetes { get; set; } = false;

    /// <summary>
    /// Ha nincs megadva mért érték, a mérési pontot üzemen kívülinek tekintjük:
    /// a minősítés helyén sárga "Üzemen kívül" felirat jelenik meg (MEGFELELT/NEM FELELT MEG helyett),
    /// a listában pedig halvány sárga háttérrel jelölve.
    /// </summary>
    public bool UzemenKivul => !MertHurokimpedancia.HasValue;

    // ============================================================
    // Számított property-k (Zs ≤ U0 * α / Ia)
    // ============================================================

    //    private const decimal U0 = 230m;
    //    private const decimal Alfa = 0.8m;
    //
    //    /// <summary>
    //    /// Kinyeri a karakterisztikát (B/C/D) a TularamvedelemTipusa mezőből.
    //    /// Pl. "TDK—C16" → "C", "B20" → "B", "D10" → "D"
    //    /// </summary>
    //    public string? Karakterisztika
    //    {
    //        get
    //        {
    //            if (string.IsNullOrWhiteSpace(TularamvedelemTipusa)) return null;
    //            var match = System.Text.RegularExpressions.Regex.Match(
    //                TularamvedelemTipusa, @"[BbCcDd](?=\d)", 
    //                System.Text.RegularExpressions.RegexOptions.None);
    //            return match.Success ? match.Value.ToUpperInvariant() : null;
    //        }
    //    }
    //
    //    /// <summary>
    //    /// Kinyeri a névleges áramot (In) a TularamvedelemTipusa mezőből.
    //    /// Pl. "TDK—C16" → 16, "B20" → 20
    //    /// </summary>
    //    public decimal? NevlegesAram
    //    {
    //        get
    //        {
    //            if (string.IsNullOrWhiteSpace(TularamvedelemTipusa)) return null;
    //            var match = System.Text.RegularExpressions.Regex.Match(
    //                TularamvedelemTipusa, @"[BbCcDd](\d+(\.\d+)?)");
    //            if (match.Success && decimal.TryParse(
    //                match.Groups[1].Value, 
    //                System.Globalization.NumberStyles.Any,
    //                System.Globalization.CultureInfo.InvariantCulture, 
    //                out var in_))
    //                return in_;
    //            return null;
    //        }
    //    }
    //
    //    /// <summary>
    //    /// Kikapcsolási szorzó karakterisztikától függően:
    //    /// B = 5, C = 10, D = 20
    //    /// </summary>
    //    public decimal? KikapcsolasiSzorzo => Karakterisztika switch
    //    {
    //        "B" => 5m,
    //        "C" => 10m,
    //        "D" => 20m,
    //        _ => null
    //    };
    //
    //    /// <summary>
    //    /// Maximális megengedett hurokimpedancia: Zs ≤ (U0 × α) / Ia
    //    /// ahol Ia = In × szorzó
    //    /// </summary>
    //    public decimal? ZsMaxOhm
    //    {
    //        get
    //        {
    //            var in_ = NevlegesAram;
    //            var szorzo = KikapcsolasiSzorzo;
    //            if (in_ == null || szorzo == null || in_ == 0) return null;
    //            var ia = in_.Value * szorzo.Value;
    //            return Math.Round((U0 * Alfa) / ia, 3);
    //        }
    //    }
    //
    //    /// <summary>
    //    /// Automatikus minősítés a mért és megengedett Zs alapján.
    //    /// </summary>
    //    public string SzamitottMinosites
    //    {
    //        get
    //        {
    //            if (MertHurokimpedancia == null || ZsMaxOhm == null) return Minosites;
    //            return MertHurokimpedancia.Value <= ZsMaxOhm.Value ? "MEGFELELT" : "NEM FELELT MEG";
    //        }
    //    }

    /// <summary>
    /// Igaz, ha a sor minden kötelező mezője ki van töltve.
    /// Az ÉRTÉK mező üresen hagyása szándékosan megengedett: ilyenkor a mérési pont
    /// "üzemen kívülinek" minősül (lásd <see cref="UzemenKivul"/>), és ebben az esetben
    /// a MÓD/OSZTÁLY, Túláramvédelem helye/típusa, ÁVK és PE mezők sem kötelezők.
    /// </summary>
    public bool TeljeskituoltE =>
           !string.IsNullOrWhiteSpace(MeresiPontHelye) &&
           (UzemenKivul ||
               (!string.IsNullOrWhiteSpace(Modszer) &&
                (Modszer == "EPH" ||
                    (!string.IsNullOrWhiteSpace(TularamvedelemHelye) &&
                     !string.IsNullOrWhiteSpace(TularamvedelemTipusa)))));

    public IEnumerable<string> HianyzoPontok()
    {
        if (string.IsNullOrWhiteSpace(MeresiPontHelye)) yield return "Mérési pont helye";

        if (UzemenKivul)
            yield break; // Üzemen kívüli pontnál a többi mező kitöltése nem kötelező.

        if (string.IsNullOrWhiteSpace(Modszer)) yield return "Módszer/Osztály";
        if (Modszer != "EPH")
        {
            if (string.IsNullOrWhiteSpace(TularamvedelemHelye)) yield return "Túláramvédelem helye";
            if (string.IsNullOrWhiteSpace(TularamvedelemTipusa)) yield return "Túláramvédelem típusa";
        }
    }
}
