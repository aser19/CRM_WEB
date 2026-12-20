namespace BiztvillCRM.Shared.Models;

/// <summary>
/// Túláramvédelmi eszköz típusa és paraméterei
/// Pl. A9Z422316 → In=16A, Karakterisztika=C
/// </summary>
public class TularamvedelemTipus
{
    public int Id { get; set; }

    /// <summary>Típus megnevezése (pl. A9Z422316, TDK-C16)</summary>
    public string Nev { get; set; } = "";

    /// <summary>Névleges áram (In) Amperben</summary>
    public decimal NevlegesAram { get; set; }

    /// <summary>Leírás (opcionális)</summary>
    public string? Leiras { get; set; }

    /// <summary>Aktív-e</summary>
    public bool Aktiv { get; set; } = true;

    /// <summary>Felülvizsgálatra vár - automatikusan létrehozott eszköz, amit még nem ellenőrzött az admin</summary>
    public bool FelulvizsgalasraVar { get; set; } = false;

    public DateTime Letrehozva { get; set; } = DateTime.Now;

    /// <summary>
    /// Manuálisan megadott karakterisztika (A/B/C/D), vagy "EGYEB" olvadóbiztosíték
    /// (egyedi, kézzel megadott kioldási szorzó) esetén.
    /// Ha be van állítva, felülírja az automatikus névből való felismerést.
    /// </summary>
    public string? KarakterisztikaFeluliras { get; set; }

    /// <summary>
    /// Olvadóbiztosíték (egyedi szorzó) esetén az elosztó áramkörre megengedett Zs max (Ω) érték.
    /// A gL/gG biztosítékok kikapcsolási jelleggörbéje nem egyszerű In × szorzó formulával írható le,
    /// ezért itt közvetlenül a szabvány (MSZ HD 60364-4-41) szerinti megengedett hurokimpedanciát kell megadni.
    /// </summary>
    public decimal? KioldasiSzorzoElosztoAramkor { get; set; }

    /// <summary>
    /// Olvadóbiztosíték (egyedi szorzó) esetén a végáramkörre megengedett Zs max (Ω) érték.
    /// </summary>
    public decimal? KioldasiSzorzoVegaramkor { get; set; }

    // ============================================================
    // Számított property-k
    // ============================================================

    /// <summary>
    /// Jelzi, hogy ez a típus olvadóbiztosíték (egyedi, kézzel megadott kioldási szorzóval),
    /// nem pedig szabványos A/B/C/D karakterisztikájú megszakító.
    /// </summary>
    public bool EgyediSzorzo => string.Equals(KarakterisztikaFeluliras, "EGYEB", StringComparison.OrdinalIgnoreCase);

    /// <summary>Hálózati feszültség (Uo)</summary>
    private const decimal Uo = 230m;

    /// <summary>
    /// Karakterisztika (A/B/C/D):
    /// 1. Elsőként a manuálisan megadott KarakterisztikaFeluliras-t veszi figyelembe.
    /// 2. Ha nincs, megpróbálja kiolvasni a névből (pl. "TDK-C16" → "C").
    /// </summary>
    public string? Karakterisztika
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(KarakterisztikaFeluliras))
                return KarakterisztikaFeluliras.ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(Nev)) return null;
            var match = System.Text.RegularExpressions.Regex.Match(
                Nev, @"[AaBbCcDd](?=\d)",
                System.Text.RegularExpressions.RegexOptions.None);
            return match.Success ? match.Value.ToUpperInvariant() : null;
        }
    }

    /// <summary>
    /// Kikapcsolási áram szorzó karakterisztikától függően (IEC 60898):
    ///   A = 3×In
    ///   B = 5×In
    ///   C = 10×In
    ///   D = 20×In
    /// </summary>
    public decimal? KikapcsolasiSzorzo => Karakterisztika switch
    {
        "A" => 3m,
        "B" => 5m,
        "C" => 10m,
        "D" => 20m,
        _ => null
    };

    /// <summary>
    /// Azonnali kikapcsolási áram: Ia = In × szorzó
    /// </summary>
    public decimal? Ia => KikapcsolasiSzorzo.HasValue
        ? NevlegesAram * KikapcsolasiSzorzo.Value
        : null;

    /// <summary>
    /// Maximális megengedett hurokimpedancia:
    /// Zs max = Uo / Ia = 230 / (In × szorzó)
    /// Ha nincs karakterisztika: Uo / In (egyszerűsített)
    /// </summary>
    public decimal MaxHurokimpedancia
    {
        get
        {
            if (NevlegesAram <= 0) return 0;
            var ia = Ia ?? NevlegesAram;
            return Math.Round(Uo / ia, 3);
        }
    }

    /// <summary>
    /// Maximális megengedett hurokimpedancia az áramkör típusától függően.
    /// Olvadóbiztosíték (egyedi szorzó) esetén a kézzel megadott kioldási szorzóból számítva
    /// (Zs max = 230V / (In × szorzó), elosztó vagy végáramkör szerint), egyéb esetben a
    /// karakterisztika alapján számított értéket adja vissza.
    /// </summary>
    /// <param name="aramkorTipus">"Vegaramkor" vagy "Eloszto" (csak olvadóbiztosítéknál releváns)</param>
    public decimal GetMaxHurokimpedancia(string? aramkorTipus)
    {
        if (EgyediSzorzo)
        {
            var szorzo = string.Equals(aramkorTipus, "Vegaramkor", StringComparison.OrdinalIgnoreCase)
                ? KioldasiSzorzoVegaramkor
                : KioldasiSzorzoElosztoAramkor;

            if (szorzo is null || szorzo <= 0 || NevlegesAram <= 0) return 0;

            var ia = NevlegesAram * szorzo.Value;
            return Math.Round(Uo / ia, 3);
        }

        return MaxHurokimpedancia;
    }

    /// <summary>
    /// MSZ EN 60898-1 szerinti biztosan kioldó áram (I_t), hideg (30°C) állapotban,
    /// amely a gyengébb (könnyebben teljesíthető) szabványos követelmény:
    /// I_t = 1,45 × In. Ha a zárlati áram eléri vagy meghaladja ezt, a kismegszakító
    /// 1 (32A felett 2) órán belül garantáltan lekapcsol.
    /// </summary>
    public decimal BiztosanKioldoAram => Math.Round(NevlegesAram * 1.45m, 2);

    /// <summary>
    /// Zárlati áram minősítése: MEGFELELT, ha a megadott zárlati áram eléri vagy
    /// meghaladja a BiztosanKioldoAram (1,45×In) értéket, egyébként NEM FELELT MEG.
    /// </summary>
    public string GetZarlatiAramMinositese(decimal zarlatiAram)
    {
        if (NevlegesAram <= 0) return "MEGFELELT";
        return zarlatiAram >= BiztosanKioldoAram ? "MEGFELELT" : "NEM FELELT MEG";
    }
}