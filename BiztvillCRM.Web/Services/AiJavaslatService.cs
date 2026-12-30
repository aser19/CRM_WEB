using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using System.Text.Json.Serialization;
using BiztvillCRM.Data;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BiztvillCRM.Web.Services;

public sealed class AiJavaslatService(CrmDbContext db, UserManager<Felhasznalo> users, MeresiPontMinositesService minositesService)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public sealed class UgyfelAdatok
    {
        [Required, StringLength(200)] public string Nev { get; set; } = "";
        [StringLength(20)] public string? Adoszam { get; set; }
        [StringLength(500)] public string? Cim { get; set; }
        [StringLength(200), EmailAddress] public string? Email { get; set; }
        [StringLength(50)] public string? Telefon { get; set; }
    }

    public sealed class TelephelyAdatok
    {
        [Range(1, int.MaxValue)] public int UgyfelId { get; set; }
        [Required, StringLength(200)] public string Nev { get; set; } = "";
        [StringLength(500)] public string? Cim { get; set; }
        [StringLength(200)] public string? Kapcsolattarto { get; set; }
        [StringLength(50)] public string? Telefon { get; set; }
        [StringLength(200), EmailAddress] public string? Email { get; set; }
    }

    public sealed class MeresAdatok
    {
        [Range(1, int.MaxValue)] public int UgyfelId { get; set; }
        [Range(1, int.MaxValue)] public int TelephelyId { get; set; }
        [Range(1, int.MaxValue)] public int MeresTipusId { get; set; }
        [Required] public DateTime? Datum { get; set; }
        [StringLength(1000)] public string? Megjegyzes { get; set; }
        [StringLength(500)] public string? Eredmeny { get; set; }
        public DateTime? KovetkezoDatum { get; set; }
        [StringLength(2)] public string? RendszerTipus { get; set; }
        [MaxLength(300)] public List<MeresiPontAdat>? MeresiPontok { get; set; }
        [MaxLength(50)] public List<AvkAdat>? AvkSorok { get; set; }
        [MaxLength(300)] public List<HordozhatoEszkozAdat>? HordozhatoEszkozok { get; set; }
        [StringLength(2000)] public string? Hibak { get; set; }
        public VbfJavaslatAdatok? VbfAdatok { get; set; }
    }

    public sealed class HordozhatoEszkozAdat
    {
        [Required, StringLength(300)] public string Megnevezes { get; set; } = "";
        [StringLength(200)] public string? Helyiseg { get; set; }
        [StringLength(200)] public string? Tipus { get; set; }
        [StringLength(200)] public string? Azonosito { get; set; }
        [StringLength(3)] public string? VedelmiOsztaly { get; set; }
        [StringLength(50)] public string? Telj { get; set; }
        [StringLength(3)] public string? Megtekint { get; set; }
        [StringLength(100)] public string? Folyt { get; set; }
        [StringLength(100)] public string? Szigell { get; set; }
        [StringLength(100)] public string? Szivargo { get; set; }
        [StringLength(500)] public string? Megjegyzes { get; set; }
    }

    public sealed class VbfJavaslatAdatok
    {
        [StringLength(1000)] public string? VizsgalatTargya { get; set; }
        [StringLength(1000)] public string? VizsgaltBerendezes { get; set; }
        [StringLength(500)] public string? Megrendelo { get; set; }
        [StringLength(200)] public string? VizsgalatIdotartama { get; set; }
        [StringLength(500)] public string? Megjegyzes { get; set; }
        [StringLength(1000)] public string? UzemiKisero { get; set; }
        [StringLength(1000)] public string? KapcsolatTarto { get; set; }
        [StringLength(200)] public string? FelulvizsgaloNev { get; set; }
        [StringLength(100)] public string? FelulvizsgaloBizonyitvany { get; set; }
        [StringLength(200)] public string? FelulvizsgaloKepzes { get; set; }
        [StringLength(200)] public string? SegitoFelulvizsgalo { get; set; }
        [StringLength(100)] public string? SegitoBizonyitvany { get; set; }
        [StringLength(200)] public string? SegitoKepzes { get; set; }
        [StringLength(200)] public string? Ellenor { get; set; }
        [StringLength(100)] public string? EllenorBizonyitvany { get; set; }
        [StringLength(200)] public string? EllenorKepzes { get; set; }
        [MaxLength(20)] public List<VbfMuszerAdat>? Muszerek { get; set; }
        [StringLength(30)] public string? KovetkezoFelulvizsgalatTipus { get; set; }
        [StringLength(300)] public string? KovetkezoFelulvizsgalatEgyeb { get; set; }
        public DateTime? KovetkezoFelulvizsgalatDatum { get; set; }
        [StringLength(30)] public string? HataridoTipus { get; set; }
        [StringLength(300)] public string? HataridoEgyeb { get; set; }
        [StringLength(1000)] public string? MinositoIratMegjegyzes { get; set; }
        [MaxLength(200)] public Dictionary<string, string>? SablonErtekek { get; set; }
        [MaxLength(200)] public Dictionary<string, string>? SablonMegjegyzesek { get; set; }
        [MaxLength(100)] public Dictionary<string, JsonElement>? Ellenorzesek { get; set; }
    }

    public sealed class VbfMuszerAdat
    {
        [StringLength(200)] public string? Tipus { get; set; }
        [StringLength(100)] public string? GyariSzam { get; set; }
        [StringLength(100)] public string? Kalibralas { get; set; }
    }

    public sealed class MeresiPontAdat
    {
        [StringLength(200)] public string? Helyiseg { get; set; }
        [Required, StringLength(300)] public string Megnevezes { get; set; } = "";
        [Required, StringLength(20)] public string Mod { get; set; } = "";
        [StringLength(100)] public string? VedelemHelye { get; set; }
        [StringLength(100)] public string? VedelemTipusa { get; set; }
        [StringLength(20)] public string? AramkorTipus { get; set; }
        public bool Avk { get; set; }
        [StringLength(50)] public string? AvkJele { get; set; }
        [Range(typeof(decimal), "0", "100000")] public decimal? ErtekOhm { get; set; }
        [StringLength(500)] public string? Megjegyzes { get; set; }
    }

    public sealed class AvkAdat
    {
        [Required, StringLength(50)] public string Helye { get; set; } = "";
        [StringLength(100)] public string? Tipus { get; set; }
        [StringLength(10)] public string? In { get; set; }
        [StringLength(10)] public string? IDn { get; set; }
        [StringLength(10)] public string? Un { get; set; }
        [StringLength(2)] public string? Polusszam { get; set; }
        [StringLength(10)] public string? IDnMertL1 { get; set; }
        [StringLength(10)] public string? IDnMertL2 { get; set; }
        [StringLength(10)] public string? IDnMertL3 { get; set; }
        [StringLength(10)] public string? T1xL1 { get; set; }
        [StringLength(10)] public string? T1xL2 { get; set; }
        [StringLength(10)] public string? T1xL3 { get; set; }
    }

    public sealed class HitelesitesAdatok
    {
        [Range(1, int.MaxValue)] public int UgyfelId { get; set; }
        [Range(1, int.MaxValue)] public int TelephelyId { get; set; }
        [Range(1, int.MaxValue)] public int EszkozTipusId { get; set; }
        [Required] public DateTime? Datum { get; set; }
        [Range(1, 100000)] public int Darabszam { get; set; }
        [StringLength(200)] public string? EszkozAzonosito { get; set; }
        [StringLength(1000)] public string? Megjegyzes { get; set; }
    }

    public async Task<bool> JogosultAsync(Felhasznalo owner, int cegId, ModulJogosultsag modul)
    {
        if (!owner.Aktiv || owner.CegId != cegId || cegId <= 0) return false;
        var roles = await users.GetRolesAsync(owner);
        if (!roles.Any(r => r == nameof(FelhasznaloSzerepkor.Admin) || r == nameof(FelhasznaloSzerepkor.CegAdmin) || r == nameof(FelhasznaloSzerepkor.Felhasznalo))) return false;
        var ceg = await db.Cegek.AsNoTracking().SingleOrDefaultAsync(c => c.Id == cegId && c.Aktiv);
        return ceg is not null && (roles.Contains(nameof(FelhasznaloSzerepkor.Admin)) || ceg.AktivModulok.HasFlag(modul));
    }

    public static ModulJogosultsag Modul(string tipus) => tipus switch
    {
        "ugyfel" or "telephely" => ModulJogosultsag.Ugyfelek,
        "meres" => ModulJogosultsag.Meresek,
        "hitelesites" => ModulJogosultsag.Hitelesitesek,
        _ => throw new ValidationException("Ismeretlen javaslattípus.")
    };

    public static object Olvas(string tipus, string json)
    {
        try
        {
            object? adat = tipus switch
            {
                "ugyfel" => JsonSerializer.Deserialize<UgyfelAdatok>(json, JsonOptions),
                "telephely" => JsonSerializer.Deserialize<TelephelyAdatok>(json, JsonOptions),
                "meres" => JsonSerializer.Deserialize<MeresAdatok>(json, JsonOptions),
                "hitelesites" => JsonSerializer.Deserialize<HitelesitesAdatok>(json, JsonOptions),
                _ => throw new ValidationException("Ismeretlen javaslattípus.")
            };
            if (adat is null) throw new ValidationException("Az adatok megadása kötelező.");
            Validator.ValidateObject(adat, new ValidationContext(adat), validateAllProperties: true);
            if (adat is MeresAdatok m)
            {
                if (m.Datum!.Value.Year < 1900 || m.Datum.Value.Year > 9998) throw new ValidationException("Érvénytelen mérési dátum.");
                if (m.KovetkezoDatum is { } kovetkezo && (kovetkezo.Year < 1900 || kovetkezo.Year > 9998)) throw new ValidationException("Érvénytelen következő mérési határidő.");
                if (m.RendszerTipus is not (null or "TN" or "TT" or "IT")) throw new ValidationException("A rendszer típusa TN, TT vagy IT lehet.");
                if (m.HordozhatoEszkozok is { Count: > 0 } && !string.IsNullOrWhiteSpace(m.Eredmeny))
                    throw new ValidationException("A hordozható eszközök összesített eredményét a webes felületen kell meghatározni.");
                foreach (var eszkoz in m.HordozhatoEszkozok ?? [])
                {
                    if (eszkoz is null) throw new ValidationException("Üres eszközsor nem adható meg.");
                    Validator.ValidateObject(eszkoz, new ValidationContext(eszkoz), true);
                    if (eszkoz.VedelmiOsztaly is not (null or "" or "I" or "II" or "III")) throw new ValidationException("A védelmi osztály I, II vagy III lehet.");
                    if (eszkoz.Megtekint is not (null or "" or "MF" or "NMF")) throw new ValidationException("A szemrevételezés MF vagy NMF lehet.");
                }
                foreach (var pont in m.MeresiPontok ?? [])
                {
                    if (pont is null) throw new ValidationException("Üres mérési pont nem adható meg.");
                    Validator.ValidateObject(pont, new ValidationContext(pont), true);
                    if (pont.AramkorTipus is not (null or "Eloszto" or "Vegaramkor")) throw new ValidationException("Érvénytelen áramkörtípus.");
                }
                foreach (var avk in m.AvkSorok ?? [])
                {
                    if (avk is null) throw new ValidationException("Üres ÁVK-sor nem adható meg.");
                    Validator.ValidateObject(avk, new ValidationContext(avk), true);
                    if (avk.Polusszam is not (null or "" or "2" or "4")) throw new ValidationException("Az ÁVK pólusszáma 2 vagy 4 lehet.");
                    if ((!string.IsNullOrWhiteSpace(avk.IDnMertL1) || !string.IsNullOrWhiteSpace(avk.IDnMertL2) || !string.IsNullOrWhiteSpace(avk.IDnMertL3) || !string.IsNullOrWhiteSpace(avk.T1xL1) || !string.IsNullOrWhiteSpace(avk.T1xL2) || !string.IsNullOrWhiteSpace(avk.T1xL3)) && avk.Polusszam is not ("2" or "4"))
                        throw new ValidationException("ÁVK mért adataihoz adja meg a pólusszámot.");
                    if (avk.Polusszam == "2" && (!string.IsNullOrWhiteSpace(avk.IDnMertL2) || !string.IsNullOrWhiteSpace(avk.IDnMertL3) || !string.IsNullOrWhiteSpace(avk.T1xL2) || !string.IsNullOrWhiteSpace(avk.T1xL3)))
                        throw new ValidationException("Kétpólusú ÁVK-hoz csak az L1 mért adatai adhatók meg.");
                }
                if (m.VbfAdatok is { } vbf)
                {
                    Validator.ValidateObject(vbf, new ValidationContext(vbf), true);
                    foreach (var muszer in vbf.Muszerek ?? [])
                    {
                        if (muszer is null) throw new ValidationException("Üres műszeradat nem adható meg.");
                        Validator.ValidateObject(muszer, new ValidationContext(muszer), true);
                    }
                    if (vbf.KovetkezoFelulvizsgalatDatum is { } vbfHatarido && (vbfHatarido.Year < 1900 || vbfHatarido.Year > 9998))
                        throw new ValidationException("Érvénytelen VBF-felülvizsgálati határidő.");
                    if (vbf.SablonErtekek?.Any(x => x.Key.Length > 100 || x.Value is null || x.Value.Length > 1000) == true ||
                        vbf.SablonMegjegyzesek?.Any(x => x.Key.Length > 100 || x.Value is null || x.Value.Length > 2000) == true)
                        throw new ValidationException("A sablonmező kulcsa vagy értéke túl hosszú vagy üres.");
                    EllenorzesekValidalasa(vbf.Ellenorzesek);
                }
            }
            if (adat is HitelesitesAdatok h && (h.Datum!.Value.Year < 1900 || h.Datum.Value.Year > 9998)) throw new ValidationException("Érvénytelen hitelesítési dátum.");
            return adat;
        }
        catch (JsonException ex) { throw new ValidationException("A javaslat adatai érvénytelenek.", ex); }
    }

    public async Task EllenorizKapcsolatokatAsync(object adat, int cegId)
    {
        int? ugyfelId = adat switch { TelephelyAdatok t => t.UgyfelId, MeresAdatok m => m.UgyfelId, HitelesitesAdatok h => h.UgyfelId, _ => null };
        int? telephelyId = adat switch { MeresAdatok m => m.TelephelyId, HitelesitesAdatok h => h.TelephelyId, _ => null };
        if (ugyfelId.HasValue && !await db.Ugyfelek.AnyAsync(u => u.Id == ugyfelId && u.CegId == cegId && u.Aktiv)) throw new ValidationException("Az ügyfél nem található az aktuális cégnél vagy inaktív.");
        if (telephelyId.HasValue && !await db.Telephelyek.AnyAsync(t => t.Id == telephelyId && t.UgyfelId == ugyfelId && t.Aktiv)) throw new ValidationException("A telephely nem tartozik az ügyfélhez vagy inaktív.");
        if (adat is MeresAdatok m2)
        {
            var meresTipus = await db.MeresTipusok.AsNoTracking().SingleOrDefaultAsync(t => t.Id == m2.MeresTipusId && t.Aktiv && t.FoMeres);
            if (meresTipus is null) throw new ValidationException("A mérés típusa nem aktív főmérés.");
            var egyMeresTipus = meresTipus.SablonId == "EGY_MERES" || meresTipus.Nev.Contains("Egy mérés", StringComparison.OrdinalIgnoreCase);
            var vbfTipus = meresTipus.SablonId?.StartsWith("VBF", StringComparison.OrdinalIgnoreCase) == true ||
                meresTipus.Nev.Contains("VBF", StringComparison.OrdinalIgnoreCase) ||
                meresTipus.Nev.Contains("Használatba", StringComparison.OrdinalIgnoreCase);
            if ((m2.MeresiPontok is { Count: > 0 } || m2.AvkSorok is { Count: > 0 } || m2.RendszerTipus is not null || !string.IsNullOrWhiteSpace(m2.Hibak)) && !egyMeresTipus)
                throw new ValidationException("Mérési pontok és ÁVK-adatok AI-importja jelenleg csak az Egy mérés szerkesztőhöz támogatott.");
            if (m2.VbfAdatok is not null && !vbfTipus)
                throw new ValidationException("A vbfAdatok csak időszakos vagy használatba vételt megelőző VBF méréshez használható.");
            if (m2.HordozhatoEszkozok is { Count: > 0 } &&
                !meresTipus.Nev.Contains("Hordozható", StringComparison.OrdinalIgnoreCase) &&
                !meresTipus.Nev.Contains("E+G", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException("Hordozható eszközök csak hordozható munkaeszköz méréshez adhatók meg.");
            if (m2.HordozhatoEszkozok is { Count: > 0 } && (m2.VbfAdatok is not null || m2.MeresiPontok is { Count: > 0 } || m2.AvkSorok is { Count: > 0 } || m2.RendszerTipus is not null || !string.IsNullOrWhiteSpace(m2.Hibak)))
                throw new ValidationException("A hordozható eszközök más jegyzőkönyvtípus adataival nem kombinálhatók.");
            if (m2.MeresiPontok is { Count: > 0 })
            {
                var modok = await db.ErintesvedelmiModOsztalyok.AsNoTracking().Where(x => x.Aktiv).ToListAsync();
                var vedelmek = await db.TularamvedelemTipusok.AsNoTracking().Where(x => x.Aktiv).ToListAsync();
                foreach (var p in m2.MeresiPontok)
                {
                    var mod = modok.SingleOrDefault(x => string.Equals(x.Nev, p.Mod.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (mod is null) throw new ValidationException($"Ismeretlen vagy inaktív mód: {p.Mod}.");
                    if (p.Avk && !mod.VanAvk) throw new ValidationException($"A(z) {p.Mod} módhoz nem csatolható ÁVK.");
                    if (!string.IsNullOrWhiteSpace(p.VedelemTipusa))
                    {
                        var tipus = vedelmek.SingleOrDefault(x => string.Equals(x.Nev, p.VedelemTipusa.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (tipus is null) throw new ValidationException($"Ismeretlen vagy inaktív védelem: {p.VedelemTipusa}.");
                        if (tipus.EgyediSzorzo && p.AramkorTipus is null) throw new ValidationException($"A(z) {p.VedelemTipusa} védelmi típushoz az áramkör típusát is meg kell adni.");
                    }
                }
            }
        }
        if (adat is HitelesitesAdatok h2 && !await db.EszkozTipusok.AnyAsync(t => t.Id == h2.EszkozTipusId && t.Aktiv)) throw new ValidationException("Az eszköztípus nem található vagy inaktív.");
    }

    private static void EllenorzesekValidalasa(Dictionary<string, JsonElement>? ellenorzesek)
    {
        if (ellenorzesek is null) return;
        foreach (var (nev, ertek) in ellenorzesek)
        {
            var property = typeof(JegyzokonyvAdatok).GetProperty(nev);
            if (property is null || !(nev.StartsWith("Ellen5_", StringComparison.Ordinal) || nev.StartsWith("Ellen6_", StringComparison.Ordinal) ||
                nev.StartsWith("Ellen6V_", StringComparison.Ordinal) || nev.StartsWith("Ellen7_", StringComparison.Ordinal)))
                throw new ValidationException($"Nem támogatott ellenőrző mező: {nev}.");
            if (property.PropertyType == typeof(string))
            {
                if (ertek.ValueKind != JsonValueKind.String || (ertek.GetString()?.Length ?? 0) > 4000)
                    throw new ValidationException($"Az ellenőrző mező értéke érvénytelen: {nev}.");
            }
            else if (property.PropertyType != typeof(bool) || ertek.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw new ValidationException($"Az ellenőrző mező értéke érvénytelen: {nev}.");
        }
    }

    public async Task<JegyzokonyvAdatok> MeresiAdatokOsszeallitasaAsync(MeresAdatok m)
    {
        var jk = new JegyzokonyvAdatok { MeresiRendszerTipus = m.RendszerTipus ?? "TN", EgyMeresHibakMegjegyzes = m.Hibak ?? "", AiMeresiAdatokEllenorzeseSzukseges = true };
        var modok = await db.ErintesvedelmiModOsztalyok.AsNoTracking().Where(x => x.Aktiv).ToListAsync();
        var vedelmek = await db.TularamvedelemTipusok.AsNoTracking().Where(x => x.Aktiv).ToListAsync();
        foreach (var p in m.MeresiPontok ?? [])
        {
            var mod = modok.Single(x => string.Equals(x.Nev, p.Mod.Trim(), StringComparison.OrdinalIgnoreCase));
            var vedelem = string.IsNullOrWhiteSpace(p.VedelemTipusa) ? null : vedelmek.Single(x => string.Equals(x.Nev, p.VedelemTipusa.Trim(), StringComparison.OrdinalIgnoreCase));
            var sor = new MeresiPontSor { Sorszam = jk.MeresiPontok.Count + 1, HelyisegNev = p.Helyiseg?.Trim() ?? "", MeresiPontHelye = p.Megnevezes.Trim(), Modszer = mod.Nev, TularamvedelemHelye = p.VedelemHelye?.Trim() ?? "", TularamvedelemTipusa = vedelem?.Nev ?? "", AramkorTipus = p.AramkorTipus, AVKCsatolva = p.Avk, AVK = p.AvkJele?.Trim() ?? "", MertHurokimpedancia = p.ErtekOhm, Megjegyzes = p.Megjegyzes ?? "", PEFolytMegfelelt = false };
            await minositesService.SzamolAsync(sor, jk.MeresiRendszerTipus, mod);
            if (sor.Modszer != "EPH" && sor.MertHurokimpedancia.HasValue && (vedelem is null || vedelem.FelulvizsgalasraVar || (!vedelem.EgyediSzorzo && vedelem.KikapcsolasiSzorzo is null) || vedelem.GetMaxHurokimpedancia(sor.AramkorTipus) <= 0))
                sor.Minosites = "NEM SZÁMÍTHATÓ";
            jk.MeresiPontok.Add(sor);
        }
        foreach (var a in m.AvkSorok ?? [])
        {
            jk.AvkSorok.Add(new AvkSor { Sorsz = jk.AvkSorok.Count + 1, Helye = a.Helye.Trim(), TipusNev = a.Tipus ?? "", In = a.In ?? "", IDn = a.IDn ?? "", Un = a.Un ?? "", Polusszam = a.Polusszam ?? "", IDnMert = a.Polusszam == "2" ? a.IDnMertL1 ?? "" : "", T1x = a.Polusszam == "2" ? a.T1xL1 ?? "" : "", IDnMertL1 = a.Polusszam == "4" ? a.IDnMertL1 ?? "" : "", IDnMertL2 = a.IDnMertL2 ?? "", IDnMertL3 = a.IDnMertL3 ?? "", T1xL1 = a.Polusszam == "4" ? a.T1xL1 ?? "" : "", T1xL2 = a.T1xL2 ?? "", T1xL3 = a.T1xL3 ?? "", Eredmeny = "", MukodesProba = false, Szemrevetelez = false });
        }
        return jk;
    }

    public static JegyzokonyvAdatok HordozhatoAdatokOsszeallitasa(MeresAdatok m) => new()
    {
        Eszkozok = (m.HordozhatoEszkozok ?? []).Select((e, index) => new HordozhatoEszkozSor
        {
            Sorsz = index + 1, Megnevezes = e.Megnevezes.Trim(), HelyisegNev = e.Helyiseg ?? "",
            Tipus = e.Tipus ?? "", Azonosito = e.Azonosito ?? "", VedelmiOsztaly = e.VedelmiOsztaly ?? "",
            Telj = e.Telj ?? "", Megtekint = e.Megtekint ?? "", Folyt = e.Folyt ?? "",
            Szigell = e.Szigell ?? "", Szivargo = e.Szivargo ?? "", Megjegyzes = e.Megjegyzes ?? ""
        }).ToList()
    };

    public async Task<int> JovahagyAsync(long id, string ownerId, HitelesitesStatusz? hitelesitesStatusz)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var owner = await users.FindByIdAsync(ownerId) ?? throw new UnauthorizedAccessException("A felhasználó nem található.");
        var count = await db.AiJavaslatok.Where(j => j.Id == id && j.TulajdonosId == ownerId && j.Statusz == "Fuggoben")
            .ExecuteUpdateAsync(s => s.SetProperty(j => j.Statusz, "Feldolgozas"));
        if (count != 1) throw new ValidationException("A javaslat nem található vagy már elbírálták.");
        var javaslat = await db.AiJavaslatok.SingleAsync(j => j.Id == id);
        if (!await JogosultAsync(owner, javaslat.CegId, Modul(javaslat.Tipus))) throw new UnauthorizedAccessException("A felhasználó már nem jogosult erre a műveletre.");
        var adat = Olvas(javaslat.Tipus, javaslat.AdatokJson);
        await EllenorizKapcsolatokatAsync(adat, javaslat.CegId);
        object entity;
        switch (adat)
        {
            case UgyfelAdatok u:
                var ugyfelNev = u.Nev.Trim();
                if (await db.Ugyfelek.AnyAsync(x => x.CegId == javaslat.CegId && x.Aktiv && x.Nev == ugyfelNev)) throw new ValidationException("Már létezik ilyen nevű aktív ügyfél. Ellenőrizze a duplikációt a CRM-ben.");
                var ujUgyfel = new Ugyfel { CegId = javaslat.CegId, Nev = ugyfelNev, Adoszam = u.Adoszam, Cim = u.Cim, Email = u.Email, Telefon = u.Telefon, Letrehozva = DateTime.UtcNow };
                db.Ugyfelek.Add(ujUgyfel); entity = ujUgyfel; break;
            case TelephelyAdatok t:
                var telephelyNev = t.Nev.Trim();
                if (await db.Telephelyek.AnyAsync(x => x.UgyfelId == t.UgyfelId && x.Aktiv && x.Nev == telephelyNev)) throw new ValidationException("Már létezik ilyen nevű aktív telephely ennél az ügyfélnél.");
                var ujTelephely = new Telephely { UgyfelId = t.UgyfelId, Nev = telephelyNev, Cim = t.Cim, Kapcsolattarto = t.Kapcsolattarto, Telefon = t.Telefon, Email = t.Email, Letrehozva = DateTime.UtcNow };
                db.Telephelyek.Add(ujTelephely); entity = ujTelephely; break;
            case MeresAdatok m:
                if (await db.Meresek.AnyAsync(x => x.Aktiv && x.UgyfelId == m.UgyfelId && x.TelephelyId == m.TelephelyId && x.MeresTipusId == m.MeresTipusId && x.Datum == m.Datum!.Value.Date)) throw new ValidationException("Már létezik ilyen mérés ezen a napon. Ellenőrizze a CRM-ben.");
                var meresTipus = await db.MeresTipusok.SingleAsync(x => x.Id == m.MeresTipusId);
                DateTime? kovetkezoDatum = null;
                if (meresTipus.ErvenyessegHonap is > 0)
                {
                    try { kovetkezoDatum = m.Datum!.Value.Date.AddMonths(meresTipus.ErvenyessegHonap.Value); }
                    catch (ArgumentOutOfRangeException) { throw new ValidationException("A következő mérés dátuma nem számítható ki."); }
                }
                var telephely = await db.Telephelyek.AsNoTracking().SingleAsync(x => x.Id == m.TelephelyId && x.UgyfelId == m.UgyfelId);
                var kibocsato = await db.Cegek.AsNoTracking().SingleAsync(x => x.Id == javaslat.CegId);
                var meres = new Meres { UgyfelId = m.UgyfelId, TelephelyId = m.TelephelyId, MeresTipusId = m.MeresTipusId, Datum = m.Datum!.Value.Date, KovetkezoDatum = m.KovetkezoDatum?.Date ?? kovetkezoDatum, Eredmeny = m.Eredmeny, KibocsatoCegId = javaslat.CegId, MeresStatusz = MeresStatusz.Tervezett, Megjegyzes = m.Megjegyzes, Letrehozva = DateTime.UtcNow };
                if (m.VbfAdatok is { } vbf)
                {
                    var jk = new JegyzokonyvAdatok
                    {
                        CegId = kibocsato.Id, CegNev = kibocsato.Nev, CegCim = kibocsato.Cim ?? "", CegWeb = kibocsato.Weboldal ?? "", CegTelefon = kibocsato.Telefon ?? "",
                        VizsgalatHelye = telephely.Cim ?? telephely.Nev, VizsgalatTargya = vbf.VizsgalatTargya ?? "", VizsgaltBerendezes = vbf.VizsgaltBerendezes ?? "",
                        Megrendelo = vbf.Megrendelo ?? "", VizsgalatIdotartama = vbf.VizsgalatIdotartama ?? "", Eredmeny = m.Eredmeny ?? "",
                        Megjegyzes = vbf.Megjegyzes ?? "", UzemiKisero = vbf.UzemiKisero ?? "", KapcsolatTarto = vbf.KapcsolatTarto ?? "",
                        FelulvizsgaloNev = vbf.FelulvizsgaloNev ?? "", FelulvizsgaloBizonyitvany = vbf.FelulvizsgaloBizonyitvany ?? "", FelulvizsgaloKepzes = vbf.FelulvizsgaloKepzes ?? "",
                        SegitoFelulvizsgalo = vbf.SegitoFelulvizsgalo ?? "", SegitoBizonyitvany = vbf.SegitoBizonyitvany ?? "", SegitoKepzes = vbf.SegitoKepzes ?? "",
                        Ellenor = vbf.Ellenor ?? "", EllenorBizonyitvany = vbf.EllenorBizonyitvany ?? "", EllenorKepzes = vbf.EllenorKepzes ?? "",
                        Muszerek = (vbf.Muszerek ?? []).Select(x => new MuszerSor { Tipus = x.Tipus ?? "", GyariSzam = x.GyariSzam ?? "", Kalibralas = x.Kalibralas ?? "" }).ToList(),
                        KovetkezoFelulvizsgalatTipus = vbf.KovetkezoFelulvizsgalatTipus, KovetkezoFelulvizsgalatEgyeb = vbf.KovetkezoFelulvizsgalatEgyeb ?? "",
                        KovetkezoFelulvizsgalatDatum = vbf.KovetkezoFelulvizsgalatDatum?.Date, HataridoTipus = vbf.HataridoTipus, HataridoEgyeb = vbf.HataridoEgyeb,
                        KovetkezoFelulvizsgalatEgyMeresIdoszak = null, MinositoIratMegjegyzes = vbf.MinositoIratMegjegyzes ?? "",
                        SablonErtekek = vbf.SablonErtekek ?? [], SablonMegjegyzések = vbf.SablonMegjegyzesek ?? []
                    };
                    foreach (var (nev, ertek) in vbf.Ellenorzesek ?? [])
                    {
                        var property = typeof(JegyzokonyvAdatok).GetProperty(nev) ?? throw new ValidationException($"Nem támogatott ellenőrző mező: {nev}.");
                        object? mezoErtek = ertek.ValueKind == JsonValueKind.String ? ertek.GetString() : ertek.GetBoolean();
                        property.SetValue(jk, mezoErtek);
                    }
                    meres.JegyzokonyvAdatokJson = JsonSerializer.Serialize(jk);
                }
                else if (m.MeresiPontok is { Count: > 0 } || m.AvkSorok is { Count: > 0 } || m.RendszerTipus is not null || !string.IsNullOrWhiteSpace(m.Hibak))
                    meres.JegyzokonyvAdatokJson = JsonSerializer.Serialize(await MeresiAdatokOsszeallitasaAsync(m));
                else if (m.HordozhatoEszkozok is { Count: > 0 })
                {
                    var jk = HordozhatoAdatokOsszeallitasa(m);
                    jk.CegId = kibocsato.Id;
                    jk.CegNev = kibocsato.Nev;
                    jk.CegCim = kibocsato.Cim ?? "";
                    jk.CegWeb = kibocsato.Weboldal ?? "";
                    jk.CegTelefon = kibocsato.Telefon ?? "";
                    jk.VizsgalatHelye = telephely.Cim ?? telephely.Nev;
                    meres.JegyzokonyvAdatokJson = JsonSerializer.Serialize(jk);
                }
                db.Meresek.Add(meres); entity = meres; break;
            case HitelesitesAdatok h:
                if (hitelesitesStatusz is not (HitelesitesStatusz.Sikeres or HitelesitesStatusz.Sikertelen)) throw new ValidationException("Válassza ki a hitelesítés tényleges eredményét.");
                if (await db.Hitelesitesek.AnyAsync(x => x.Aktiv && x.UgyfelId == h.UgyfelId && x.TelephelyId == h.TelephelyId && x.EszkozTipusId == h.EszkozTipusId && x.EszkozAzonosito == h.EszkozAzonosito)) throw new ValidationException("Ehhez az eszközhöz már tartozik aktív hitelesítés. A CRM-ben kezelje az esetleges megújítást.");
                var tipus = await db.EszkozTipusok.SingleAsync(x => x.Id == h.EszkozTipusId);
                DateTime? lejarat = null;
                if (tipus.HitelesitesiIdotartamHonap > 0)
                {
                    try { lejarat = h.Datum!.Value.Date.AddMonths(tipus.HitelesitesiIdotartamHonap); }
                    catch (ArgumentOutOfRangeException) { throw new ValidationException("A lejárat nem számítható ki a megadott dátumból."); }
                }
                var statusz = hitelesitesStatusz == HitelesitesStatusz.Sikeres && lejarat.HasValue && lejarat.Value.Date < DateTime.Today
                    ? HitelesitesStatusz.Lejart : hitelesitesStatusz.Value;
                var hitelesites = new Hitelesites { UgyfelId = h.UgyfelId, TelephelyId = h.TelephelyId, EszkozTipusId = h.EszkozTipusId, Datum = h.Datum!.Value.Date, Darabszam = h.Darabszam, EszkozAzonosito = h.EszkozAzonosito, Megjegyzes = h.Megjegyzes, HitelesitesStatusz = statusz, LejaratDatum = lejarat, Letrehozva = DateTime.UtcNow };
                db.Hitelesitesek.Add(hitelesites); entity = hitelesites; break;
            default: throw new ValidationException("Ismeretlen javaslattípus.");
        }
        await db.SaveChangesAsync();
        int rekordId = entity switch { Ugyfel u => u.Id, Telephely t => t.Id, Meres m => m.Id, Hitelesites h => h.Id, _ => throw new InvalidOperationException() };
        javaslat.Statusz = "Jovahagyva";
        javaslat.Elbiralva = DateTime.UtcNow;
        javaslat.ElbiraloId = ownerId;
        javaslat.LetrehozottRekordId = rekordId;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return rekordId;
    }
}
