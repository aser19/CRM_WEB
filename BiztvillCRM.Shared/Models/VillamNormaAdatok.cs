namespace BiztvillCRM.Shared.Models;

public class VillamNormaAdatok
{
    public string JegyzokonyvSzam { get; set; } = "";
    public int? KibocsatoCegId { get; set; }
    public int? VizsgalatUgyfelId { get; set; }
    public int? MegrendeloUgyfelId { get; set; }
    public int? TelephelyId { get; set; }
    public int? FelelosFelulvizsgaloId { get; set; }
    public int? SegitoFelulvizsgaloId { get; set; }
    public int? EllenorId { get; set; }
    public string? FelelosBizonyitvanyPath { get; set; }
    public const string TipusReszleges = "Részleges felülvizsgálat (eltakarásra kerülő elemek)";
    public const string TipusElso = "Első felülvizsgálat létesítés után";
    public const string TipusRendkivuli = "Rendkívüli felülvizsgálat változtatások, javítások, közvetlen villámcsapás után";
    public const string TipusIdoszakosTeljes = "Időszakos felülvizsgálat, teljes körű";
    public const string TipusIdoszakosSzemrevetelezes = "Időszakos felülvizsgálat, szemrevételezés";

    public static readonly string[] VizsgalatTipusok =
        [TipusReszleges, TipusElso, TipusRendkivuli, TipusIdoszakosTeljes, TipusIdoszakosSzemrevetelezes];

    public const string TerjedelemKulso = "Külső villámvédelem";
    public const string TerjedelemBelso = "Belső villámvédelem / túlfeszültség-védelem";
    public const string TerjedelemMindketto = "Külső és belső villámvédelem";

    public const string LpsJobbFemFelfogo = "jobb, mint LPS I (fém épületszerkezet LPS I szerinti felfogórendszerrel kockázatelemzés alapján)";
    public const string LpsJobbAtfogoFem = "jobb, mint LPS I (átfogó fém épületszerkezet, kockázatelemzés alapján)";
    public static readonly string[] LplJobbLehetosegek =
        ["jobb, mint LPL I 1,5-szer", "jobb, mint LPL I 2-szer", "jobb, mint LPL I 3-szor"];

    public string VizsgalatTipusa { get; set; } = TipusIdoszakosTeljes;
    public string VizsgalatTerjedelme { get; set; } = TerjedelemMindketto;
    public string LpsJobbMint { get; set; } = "";
    public string LplOsztaly { get; set; } = "";
    public string LplJobbMint { get; set; } = "";

    /// <summary>A korábban mentett, rövidebb típusnevek átalakítása.</summary>
    public void VizsgalatTipusNormalizalasa() => VizsgalatTipusa = VizsgalatTipusa switch
    {
        "Első felülvizsgálat" => TipusElso,
        "Részleges felülvizsgálat" => TipusReszleges,
        "Időszakos felülvizsgálat" => TipusIdoszakosTeljes,
        _ => VizsgalatTipusa
    };
    public DateTime? VizsgalatIdopontja { get; set; }
    public DateTime? Kelt { get; set; } = DateTime.Today;
    public string VizsgalatHelye { get; set; } = "";
    public string VizsgalatTargya { get; set; } = "";
    public string VizsgalatObjektumKapcsolattarto { get; set; } = "";
    public string VizsgalatObjektumTelefon { get; set; } = "";
    public string Megrendelo { get; set; } = "";
    public string MegrendeloKapcsolattarto { get; set; } = "";
    public string MegrendeloCim { get; set; } = "";
    public string MegrendeloTelefon { get; set; } = "";
    public string MegrendeloEmail { get; set; } = "";
    public string FelelosCim { get; set; } = "";
    public string FelelosTelefon { get; set; } = "";
    public string FelelosEmail { get; set; } = "";
    private string _felelosNyilvantartasiSzam = "";
    // A regisztrációs szám alapesetben megegyezik a bizonyítvány számával.
    public string FelelosNyilvantartasiSzam
    {
        get => string.IsNullOrWhiteSpace(_felelosNyilvantartasiSzam) ? FelelosBizonyitvany : _felelosNyilvantartasiSzam;
        set => _felelosNyilvantartasiSzam = value ?? "";
    }
    public string KivitelezoNev { get; set; } = "";
    public string KivitelezoKapcsolattarto { get; set; } = "";
    public string KivitelezoCim { get; set; } = "";
    public string KivitelezoTelefon { get; set; } = "";
    public string KivitelezoEmail { get; set; } = "";
    public string EpitmenyMegnevezes { get; set; } = "";
    public string EpitmenyPostacim { get; set; } = "";
    public string EpitesDatuma { get; set; } = "";
    public string BovitesDatuma { get; set; } = "";
    public string EpitmenyMagassaga { get; set; } = "";
    public string BefoglaloMeretek { get; set; } = "";
    public string Epuletszerkezet { get; set; } = "";
    public string TetoFajtaja { get; set; } = "";
    public string TetoHejalas { get; set; } = "";
    public string TervezoNev { get; set; } = "";
    public string TervezoCim { get; set; } = "";
    public string TervezoTelefon { get; set; } = "";
    public string TervezoEmail { get; set; } = "";
    public string TervezoJogosultsagiSzam { get; set; } = "";
    public string Kapcsolattarto { get; set; } = "";
    public string UzemiKisero { get; set; } = "";
    public string VizsgalatIdotartama { get; set; } = "";
    public string VizsgalatHatarai { get; set; } = "";
    public string KiallitoVallalkozas { get; set; } = "";
    public string KiallitoCim { get; set; } = "";
    public string FelelosFelulvizsgalo { get; set; } = "";
    public string FelelosBizonyitvany { get; set; } = "";
    public string SegitoFelulvizsgalo { get; set; } = "";
    public string SegitoBizonyitvany { get; set; } = "";
    public string SegitoTelefon { get; set; } = "";
    public string SegitoEmail { get; set; } = "";
    public string Ellenor { get; set; } = "";
    public string EllenorBizonyitvany { get; set; } = "";
    public string EllenorTelefon { get; set; } = "";
    public string EllenorEmail { get; set; } = "";

    public string TuzvedelmiEloiras { get; set; } = "54/2014. (XII. 5.) BM rendelet (OTSZ)";
    public string LetesitesEve { get; set; } = "";
    public string KiviteliTervAdatai { get; set; } = "";
    public string KiviteliTervEloiras { get; set; } = "";
    public string ElozoJegyzokonyvAdatai { get; set; } = "";
    public string ElozoJegyzokonyvEloiras { get; set; } = "";
    public string JelenlegiRendeltetes { get; set; } = "";
    public bool RendeltetesValtozasTortent { get; set; }
    public string FelulvizsgalatiEloiras { get; set; } = "MSZ EN 62305 szabványsorozat";
    public const string KiviteliTervDokumentum = "Villámvédelmi kiviteli és/vagy megvalósulási tervdokumentáció";
    public const string TmmkDokumentum = "Tűzvédelmi Műszaki Megfelelőségi Kézikönyv (TMMK) rendelkezésre áll";
    public const string ElteresiEngedelyDokumentum = "Tervezői OKF eltérési engedély";
    public const string TmmkTartalomDokumentum = "A TMMK tartalmazza az építmény tűzvédelmi helyzetét érintő változásokat és a villámvédelem aktuális állapotát";

    public List<VillamNormaDokumentum> Dokumentaciok { get; set; } = AlapDokumentaciok();

    private static List<VillamNormaDokumentum> AlapDokumentaciok() => new()
    {
        new() { Megnevezes = KiviteliTervDokumentum },
        new() { Megnevezes = "Villámvédelmi kockázatelemzési dokumentáció/jegyzőkönyv" },
        new() { Megnevezes = "Kérdőív építmények kárkockázatainak becsléséhez" },
        new() { Megnevezes = "Tűzvédelmi műszaki leírás" },
        new() { Megnevezes = "Robbanásvédelmi dokumentáció" },
        new() { Megnevezes = "Ex-zónabesorolási terv/rajz" },
        new() { Megnevezes = TmmkDokumentum },
        new() { Megnevezes = TmmkTartalomDokumentum },
        new() { Megnevezes = ElteresiEngedelyDokumentum },
        new() { Megnevezes = "Részleges villámvédelmi felülvizsgálati jegyzőkönyv" },
        new() { Megnevezes = "Első villámvédelmi felülvizsgálati jegyzőkönyv" },
        new() { Megnevezes = "Előző időszakos felülvizsgálati jegyzőkönyvek" },
        new() { Megnevezes = "Korábbi hibák javításának dokumentációja" },
        new() { Megnevezes = "Villámvédelmi rendszer karbantartási dokumentációja" },
        new() { Megnevezes = "Robbanásveszélyről szóló nyilatkozat" }
    };

    /// <summary>A korábban mentett adatokból hiányzó alap dokumentumtételeket pótolja.</summary>
    public void DokumentaciokKiegeszitese()
    {
        var mentett = Dokumentaciok ?? new();
        var alap = AlapDokumentaciok();
        Dokumentaciok = alap
            .Select(a => mentett.FirstOrDefault(m => m.Megnevezes == a.Megnevezes) ?? a)
            .Concat(mentett.Where(m => alap.All(a => a.Megnevezes != m.Megnevezes)))
            .ToList();
    }

    public List<VillamNormaSzabvany> Szabvanyok { get; set; } = new();

    public VillamNormaFelfogo Felfogo { get; set; } = new();
    public VillamNormaLevezeto Levezeto { get; set; } = new();
    public VillamNormaFoldelo Foldelo { get; set; } = new();
    public bool RobbanasveszelyesTerulet { get; set; }
    public VillamNormaBecsatlakozo Becsatlakozo { get; set; } = new();
    public VillamNormaEgyenpotencial Egyenpotencial { get; set; } = new();
    public VillamNormaEroaramu Eroaramu { get; set; } = new();
    public VillamNormaGyengearamu Telekommunikacio { get; set; } = new();
    public VillamNormaGyengearamu Meresvezerles { get; set; } = new();
    public VillamNormaGyengearamu Koaxialis { get; set; } = new();
    public VillamNormaDokFelulvizsgalat DokFelulvizsgalat { get; set; } = new();
    public VillamNormaSzemrevetelezes Szemrevetelezes { get; set; } = new();

    public void RobbanasveszelyBeallitasa(bool robbanasveszelyes)
    {
        const string nincs = "Nincs robbanásveszélyes térrész";
        RobbanasveszelyesTerulet = robbanasveszelyes;

        if (!robbanasveszelyes)
            Robbanasveszely = nincs;
        else if (string.IsNullOrWhiteSpace(Robbanasveszely) || Robbanasveszely == nincs)
            Robbanasveszely = "Robbanásveszélyes építmény";
    }

    public bool MinositesMegfelel { get; set; } = true;

    public const string MinositesMegfelelo = "megfelelő";
    public const string MinositesNemMegfelelo = "nem megfelelő";
    public const string MinositesHibaelharitasUtan = "hibaelhárítás után megfelelő";
    public const string MinositesTervezoi = "tervezői közreműködést igényel";
    public static readonly string[] MinositesLehetosegek =
        [MinositesMegfelelo, MinositesNemMegfelelo, MinositesHibaelharitasUtan, MinositesTervezoi];

    // null: korábbi mentés, a MinositesMegfelel alapján töltendő ki.
    public List<string>? Minositesek { get; set; }
    public string MinositesZaradek { get; set; } = "";
    public DateTime? KovetkezoFelulvizsgalat { get; set; }

    // 12–13. fejezet.
    public string Javaslatok { get; set; } = "";
    public static readonly string[] UtmutatoLehetosegek =
    [
        "A feltárt hiányosságok megszüntetéséről a tulajdonosnak, üzemeltetőnek kell gondoskodni, és a megadott határidőre való elkészítését hitelt érdemlően bizonyítania kell!",
        "A feltárt hiányosságok megszüntetéséhez tervezői közreműködésre van szükség!",
        "A belső villámvédelem terén kiegészítő intézkedések megtételét javaslom. Tervezői közreműködést igényel!",
        "Felújítások, átépítések, rendeltetésváltozás vagy a vizsgált objektumot ért közvetlen villámcsapás esetén a villámvédelmi felülvizsgálót kérjük haladéktalanul értesíteni!"
    ];
    public List<string> Utmutato { get; set; } = new();

    // 14–15. fejezet: MSZ EN 62305-3:2011, E2. táblázat.
    public bool KritikusRendszer { get; set; }

    public int? FelulvizsgalatiIdokozEv() => LpsOsztaly switch
    {
        "I" or "II" => 1,
        "III" or "IV" => KritikusRendszer ? 1 : 2,
        _ => null
    };

    // 16. fejezet.
    public string MellekeltRajzokFelsorolasa { get; set; } = "";
    public string FotoAzonositok { get; set; } = "";
    public string KeszultHelye { get; set; } = "";

    // 17. fejezet.
    public string AtadasHelye { get; set; } = "";
    public DateTime? AtadasDatuma { get; set; }
    public string AtvevoNeve { get; set; } = "";
    public string AtvevoBeosztasa { get; set; } = "";

    /// <summary>A helységnév egy "2030 Érd, Fő utca 1." formájú címből.</summary>
    public static string Helyseg(string? cim) =>
        (cim ?? "").Split(',')[0].Trim().TrimStart('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.', '-', ' ');

    public string LpsOsztaly { get; set; } = "";
    public string Robbanasveszely { get; set; } = "Nincs robbanásveszélyes térrész";
    public string SzükségesLps { get; set; } = "";
    public string SzükségesSpm { get; set; } = "";
    public string TovabbiLps { get; set; } = "";
    public string TovabbiSpm { get; set; } = "";
    public string VillamvedelmiRendszerFelepitese { get; set; } = "";
    public string KockazatkezelesEgyezes { get; set; } = "A tervben szereplő bemenő adatok és a helyszínen felmért adatok megegyeznek.";
    public string FelulvizsgalatCelja { get; set; } = "A villámvédelmi berendezés állapotának és a vonatkozó előírásoknak való megfelelőségének ellenőrzése.";
    public string AltalanosVizsgalatiMenet { get; set; } = "Műszaki dokumentációk elemzése, szemrevételezés, szükség szerinti mérések, dokumentálás és minősítés.";
    public string DokumentacioElemzese { get; set; } = "A rendelkezésre bocsátott tervdokumentáció és a kockázatkezelés bemenő paramétereinek összehasonlítása a helyszíni állapottal.";
    public string SzemrevetelezesLeirasa { get; set; } = "A villámvédelmi rendszer szabványban előírt szemrevételezéses ellenőrzése és fotódokumentáció készítése.";
    public string MeresekLeirasa { get; set; } = "A villámvédelmi rendszer elemein folytonosságmérések és a földelőrendszer ellenállásmérése a vizsgálat terjedelmének megfelelően.";
    public string DokumentalasLeirasa { get; set; } = "A vizsgálati eredmények dokumentálása és minősítése.";
    public string TervMellekletMegnevezes { get; set; } = "A villámvédelmi tervdokumentáció és kiviteli terv.";
    public string JogosultsagMellekletMegnevezes { get; set; } = "A felülvizsgálói jogosultság igazolása.";
    public string FenykepMellekletMegnevezes { get; set; } = "Fényképfelvételek.";
    public List<string> TervMellekletPdfPaths { get; set; } = new();
    public List<string> TervMellekletKepPaths { get; set; } = new();
    public List<string> FenykepPaths { get; set; } = new();
    public List<VillamNormaElteres> KockazatiElteresek { get; set; } = new();
    public List<VillamNormaRendszerelem> Rendszerelemek { get; set; } = new()
    {
        new() { Megnevezes = "Felfogórendszer" },
        new() { Megnevezes = "Levezetőrendszer, vízszintes összekötő gyűrűk" },
        new() { Megnevezes = "Földelőrendszer" },
        new() { Megnevezes = "Villámvédelmi potenciálkiegyenlítés" },
        new() { Megnevezes = "Érintési- és lépésfeszültség elleni védelem" },
        new() { Megnevezes = "Villámvédelmi célú összekötő hálózat" },
        new() { Megnevezes = "Koordinált túlfeszültségvédelem" },
        new() { Megnevezes = "Egyéb SPM intézkedések" }
    };
    public string LevezetoTervSzerintiTavolsag { get; set; } = "";
    public string SzükségesKulsoLevezetokSzama { get; set; } = "";
    public string SzükségesBelsoLevezetokSzama { get; set; } = "";
    public string SzükségesVizszintesGyurukSzama { get; set; } = "";
    public string FoldelorendszerTipusa { get; set; } = "";
    public string FoldelesiEllenallasErtekeles { get; set; } = "";
    public string ErosaramuCsatlakozoVezetek { get; set; } = "";
    public string GyengearamuCsatlakozoVezetek { get; set; } = "";
    public string FoldelesMeresIdojarasa { get; set; } = "";
    public string TalajNedvessege { get; set; } = "";
    public string FoldelesMeresModszere { get; set; } = "MSZ 4851-2 szerint";
    public string FoldelesMeresMuszerei { get; set; } = "";
    public List<VillamNormaMeresSor> FoldelesMeresek { get; set; } = new();
    public string FolytonossagMeresModszere { get; set; } = "";
    public string FolytonossagMeresMuszerei { get; set; } = "";
    public List<VillamNormaMeresSor> FolytonossagMeresek { get; set; } = new();
    public List<MuszerSor> Muszerek { get; set; } = new();
    public string EredoFoldelesModszere { get; set; } = "";
    public VillamNormaFolytonossag Folytonossag { get; set; } = new();
    public VillamNormaFoldelesVizsgalat FoldelesVizsgalat { get; set; } = new();
    public List<VillamNormaHibaLista> Hibalistak { get; set; } = new()
    {
        new() { Szakasz = "Kockázatkezelés bemenő paraméterei" },
        new() { Szakasz = "Felfogórendszer" },
        new() { Szakasz = "Levezetőrendszer, vízszintes összekötő gyűrűk" },
        new() { Szakasz = "Földelőrendszer" },
        new() { Szakasz = "Villámvédelmi potenciálkiegyenlítés" },
        new() { Szakasz = "Érintési- és lépésfeszültség elleni védelem" },
        new() { Szakasz = "Összekötő hálózat" },
        new() { Szakasz = "Koordinált túlfeszültségvédelem" },
        new() { Szakasz = "Nyomvonalvezetési intézkedések" },
        new() { Szakasz = "Elektromágneses árnyékolások" }
    };
}

public class VillamNormaFelfogo
{
    public const string Egyeb = "Egyéb";

    public static readonly string[] Halomeretek = ["≤ 5x5 m", "≤ 10x10 m", "≤ 15x15 m", "≤ 20x20 m"];
    public static readonly string[] GombSugarak = ["20 m", "30 m", "45 m", "60 m"];
    public static readonly string[] Anyagok =
    [
        "alumínium (Al vagy AlMgSi)", "réz (Cu)",
        "rozsdamentes acél (V2A)", "cupal (Al/Cu)",
        "tűzihorganyzott acél (St/tZn)"
    ];
    public static readonly string[] HuzalMeretek = ["8 mm", "10 mm"];
    public static readonly string[] SodronyMeretek = ["9 mm", "10,5 mm", "12,5 mm", "14,5 mm"];

    public string RajzMegnevezes { get; set; } = "";
    public string Megnevezes { get; set; } = "";
    public string Halomeret { get; set; } = "";
    public string HalomeretEgyeb { get; set; } = "";
    public string GombSugar { get; set; } = "";
    public string Vedoszog { get; set; } = "";
    public string Anyag { get; set; } = "";
    public string AnyagEgyeb { get; set; } = "";
    public List<VillamNormaFelfogorud>? Rudak { get; set; }
    // Csak a korábban mentett (kétrudas) jegyzőkönyvek beolvasásához.
    public VillamNormaFelfogorud? Rud1 { get; set; }
    public VillamNormaFelfogorud? Rud2 { get; set; }

    public void RudakAtalakitasa()
    {
        if (Rudak == null)
        {
            Rudak = new[] { Rud1, Rud2 }.OfType<VillamNormaFelfogorud>().Where(r => !r.Ures).ToList();
            if (Rudak.Count == 0)
                Rudak.Add(new());
        }
        Rud1 = Rud2 = null;
    }
    public List<VillamNormaTetofelepitmeny>? Tetofelepitmenyek { get; set; }
    public VillamNormaTetofelepitmeny? Tetofelepitmeny1 { get; set; }
    public VillamNormaTetofelepitmeny? Tetofelepitmeny2 { get; set; }

    public void TetofelepitmenyekAtalakitasa()
    {
        if (Tetofelepitmenyek == null)
        {
            Tetofelepitmenyek = new[] { Tetofelepitmeny1, Tetofelepitmeny2 }.OfType<VillamNormaTetofelepitmeny>().Where(t => !t.Ures).ToList();
            if (Tetofelepitmenyek.Count == 0)
                Tetofelepitmenyek.Add(new());
        }
        Tetofelepitmeny1 = Tetofelepitmeny2 = null;
    }
    public string Huzal { get; set; } = "";
    public string HuzalEgyeb { get; set; } = "";
    public string Sodrony { get; set; } = "";
    public string SodronyEgyeb { get; set; } = "";
    public bool? VezetoRogzitesMegfelelo { get; set; }
    public string SzuksegesIntezkedes { get; set; } = "";
    public string Egyebek { get; set; } = "";
    public bool? OsszekotoElemekMegfelelnek { get; set; }
}

public class VillamNormaFelfogorud
{
    public string Helye { get; set; } = "";
    public string Atmero { get; set; } = "";
    public bool? RogzitesMegfelelo { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool Ures => string.IsNullOrWhiteSpace(Helye) && string.IsNullOrWhiteSpace(Atmero) && RogzitesMegfelelo == null;
}

public class VillamNormaTetofelepitmeny
{
    public string Meretek { get; set; } = "";
    public bool? VedettTerben { get; set; }
    public string Megjegyzes { get; set; } = "";

    [System.Text.Json.Serialization.JsonIgnore]
    public bool Ures => string.IsNullOrWhiteSpace(Meretek) && string.IsNullOrWhiteSpace(Megjegyzes) && VedettTerben == null;
}

public class VillamNormaLevezeto
{
    public static readonly string[] Anyagok =
    [
        "alumínium (Al)", "réz (Cu)", "alumínium PVC köpenynyel (Al/PVC)",
        "rozsdamentes acél (V2A)", "cupal (Al/Cu)", "tűzihorganyzott acél (St/tZn)"
    ];
    public static readonly string[] HuzalMeretek = ["8 mm", "10 mm"];
    public static readonly string[] SzalagMeretek = ["20x2,5 mm", "30x3,5 mm", "30x4 mm", "40x4 mm", "40x5 mm"];
    public static readonly string[] SodronyMeretek = ["9 mm", "10,5 mm", "12,5 mm", "14,5 mm"];
    public static readonly string[] KorrozioVedelmek =
    [
        "gyári PVC burkolat a földelő összekötő rúdon",
        "hőre zsugorodó cső a földelő összekötő rúdon",
        "korrózióvédő szalag a földelő összekötő rúdon",
        "a földelő összekötő rúd rozsdamentes acélból készült (V4A)"
    ];

    public string Megnevezes { get; set; } = "";
    public string Anyag { get; set; } = "";
    public string AnyagEgyeb { get; set; } = "";
    public string Huzal { get; set; } = "";
    public string HuzalEgyeb { get; set; } = "";
    public string Szalag { get; set; } = "";
    public string SzalagEgyeb { get; set; } = "";
    public string Sodrony { get; set; } = "";
    public string SodronyEgyeb { get; set; } = "";
    public string LevezetokSzama { get; set; } = "";
    public string Kerulet { get; set; } = "";
    public string AtlagosTavolsag { get; set; } = "";
    public bool? TavolsagMegfelel { get; set; }
    public string Megjegyzes { get; set; } = "";
    public bool? OsszekotoElemekMegfelelnek { get; set; }
    public string VizsgaloOsszekotokSzama { get; set; } = "";
    public bool? Sorszamozott { get; set; }
    public bool? KorrozioVedett { get; set; }
    public List<string> KorrozioVedelem { get; set; } = new();
    public string KorrozioEgyeb { get; set; } = "";

    /// <summary>A kézzel megadott átlagos távolság, ennek hiányában kerület / levezetők száma.</summary>
    public string AtlagosTavolsagErtek()
    {
        if (!string.IsNullOrWhiteSpace(AtlagosTavolsag))
            return AtlagosTavolsag;

        var magyar = System.Globalization.CultureInfo.GetCultureInfo("hu-HU");
        return decimal.TryParse(Kerulet.Trim().Replace('.', ','), System.Globalization.NumberStyles.Number, magyar, out var kerulet)
            && int.TryParse(LevezetokSzama, out var darab) && darab > 0
                ? (kerulet / darab).ToString("0.##", magyar)
                : "";
    }
}

public class VillamNormaFoldelo
{
    public static readonly string[] Anyagok =
    [
        "tűzihorganyzott acél (St/tZn)", "rozsdamentes acél (V4A)", "réz (Cu)",
        "fekete acél/betonacél (csak betonalap földelő esetén, 5 cm betontakarással)"
    ];
    public const string ATipusFuggoleges = "függőleges";
    public static readonly string[] BTipusok =
    [
        "betonalap-földelés kiegészítő földelőszondák nélkül",
        "betonalap-földelés kiegészítő földelőszondákkal",
        "keretföldelő kiegészítő földelőszondák nélkül",
        "keretföldelő kiegészítő földelőszondákkal"
    ];
    public static readonly string[] HuzalMeretek = ["10 mm"];
    public static readonly string[] SzalagMeretek = ["30x3,5 mm", "30x4 mm", "40x4 mm", "40x5 mm"];
    public static readonly string[] SodronyMeretek = ["10,5 mm", "12,5 mm", "14,5 mm"];
    public static readonly string[] SzondaAtmerok = ["20 mm", "25 mm", "27 mm", "kereszt alakú"];
    public static readonly string[] EgyebCelok =
    [
        "üzemi földelés erősáramú hálózat hibavédelméhez",
        "híradástechnikai berendezéshez",
        "transzformátor földelés 50 Hz-es rövidzárlati terhelhetőséggel"
    ];
    public static readonly string[] OsszekotesModok = ["közvetlen összekötés", "összekötés szikraközön keresztül"];

    public string Anyag { get; set; } = "";
    public string AnyagEgyeb { get; set; } = "";
    public List<string> ATipus { get; set; } = new();
    public List<string> BTipus { get; set; } = new();
    public bool? ReszlegesFelulvizsgalatKeszult { get; set; }
    public string Huzal { get; set; } = "";
    public string HuzalEgyeb { get; set; } = "";
    public string Szalag { get; set; } = "";
    public string SzalagEgyeb { get; set; } = "";
    public string Sodrony { get; set; } = "";
    public string SodronyEgyeb { get; set; } = "";
    public string VezetoEgyeb { get; set; } = "";
    public List<string> SzondaAtmero { get; set; } = new();
    public string SzondaAtmeroEgyeb { get; set; } = "";
    public List<string> EgyebCel { get; set; } = new();
    public string EgyebCelLeiras { get; set; } = "";
    public bool? FoldelesekOsszekotve { get; set; }
    public List<string> OsszekotesModja { get; set; } = new();
    public bool? KotesekKorrozioVedettek { get; set; }
    public bool? OsszekotoElemekMegfelelnek { get; set; }

    public string VeszelyMegnevezes { get; set; } = "";
    public string VeszelyHely { get; set; } = "";
    public string SzamitottTavolsag { get; set; } = "";
    public string TenylegesTavolsag { get; set; } = "";
    public bool? TavolsagBetartva { get; set; }
    public string TavolsagMegjegyzes { get; set; } = "";
    public string SzuksegesIntezkedes { get; set; } = "";
    public string Egyeb { get; set; } = "";
}

public class VillamNormaBecsatlakozo
{
    public bool VizVan { get; set; }
    public bool VizBekotve { get; set; }
    public string VizSinHely { get; set; } = "";
    public bool GazVan { get; set; }
    public bool GazBekotve { get; set; }
    public string GazSinHely { get; set; } = "";
    public string EgyebMegnevezes { get; set; } = "";
    public bool EgyebBekotve { get; set; }
    public string EgyebSinHely { get; set; } = "";

    // Csak robbanásveszélyes területen.
    public bool? ExZonaban { get; set; }
    public string ExZonaBesorolas { get; set; } = "";
    public bool? CsobilincsSzikramentes { get; set; }
    public bool? KeresztmetszetMegfelelo { get; set; }
    public bool? SzikrakozBeepitve { get; set; }
}

public class VillamNormaEgyenpotencial
{
    public bool? AllvanyVan { get; set; }
    public bool? AllvanyCsatlakoztatva { get; set; }
    public bool? PolcVan { get; set; }
    public bool? PolcCsatlakoztatva { get; set; }
    public bool? KabeltalcaVan { get; set; }
    public bool? KabeltalcaCsatlakoztatva { get; set; }
}

public class VillamNormaEroaramu
{
    public static readonly string[] HalozatTipusok = ["TN-C", "TN-S", "TN-C-S", "TT", "IT"];

    public string HalozatTipus { get; set; } = "";
    public bool? Beepitve { get; set; }
    public string Gyarto { get; set; } = "";
    public string GyartmanyJeloles { get; set; } = "";
    public string BeepitesiHely { get; set; } = "";
    public bool? LevezetokepessegMegfelelo { get; set; }
    public string VezetekHossz { get; set; } = "";
    public bool? VezetekHosszMegfelelo { get; set; }
    public bool? Uzemkepes { get; set; }
    public bool? ElotetMegfelelo { get; set; }
    public bool? ElotetMukodokepes { get; set; }
    public string ElotetTipus { get; set; } = "";
    public string Megjegyzes { get; set; } = "";
}

public class VillamNormaGyengearamu
{
    public static readonly string[] Levezetokepessegek = ["0,5 kA", "1 kA", "2,5 kA"];

    public bool Van { get; set; }
    public string Nev { get; set; } = "";
    public bool? Beepitve { get; set; }
    public string Gyarto { get; set; } = "";
    public string GyartmanyJeloles { get; set; } = "";
    public string BeepitesiHely { get; set; } = "";
    public string Levezetokepesseg { get; set; } = "";
    public string LevezetokepessegEgyeb { get; set; } = "";
    public bool? NyomvonalMegfelelo { get; set; }
    public bool? Uzemkepes { get; set; }
    public string Megjegyzes { get; set; } = "";

    // Csak robbanásveszélyes területen.
    public bool? KulonlegesKovetelmenyVan { get; set; }
    public string KulonlegesKovetelmeny { get; set; } = "";
    public bool? KulonlegesFigyelembeVeve { get; set; }
    public string KulonlegesMegjegyzes { get; set; } = "";
}

public class VillamNormaDokFelulvizsgalat
{
    public bool? Megfelel { get; set; }
    public bool? ExMegfelel { get; set; }
    public string Hianyossagok { get; set; } = "";
    public bool? MeretValtozott { get; set; }
    public bool? RendeltetesValtozott { get; set; }
    public bool? TuzterhelesValtozott { get; set; }
    public bool? ElhelyezkedesiTenyezoMegfelel { get; set; }
    public bool? SzemelyekSzamaValtozott { get; set; }
    public bool? IdotartamValtozott { get; set; }
    public bool? VezetekekValtoztak { get; set; }
    public string Egyeb { get; set; } = "";
    public bool? IntezkedesekMegvalosultak { get; set; }
    public bool? MinimumKovetelmenyek { get; set; }
    public bool? TuzjelzoMegfelel { get; set; }
    public bool? ErintesiVedelemMegvalosult { get; set; }
    public bool? LplSzintMegfelel { get; set; }
}

public class VillamNormaEllenorzes
{
    public string Megnevezes { get; set; } = "";
    public bool? Valasz { get; set; }
    public string Megjegyzes { get; set; } = "";
}

public class VillamNormaSzemrevetelezes
{
    public VillamNormaEllenorzes KulsoAllapot { get; set; } = new();
    public VillamNormaEllenorzes Rogzites { get; set; } = new();
    public VillamNormaEllenorzes Felfogo { get; set; } = new();
    public VillamNormaEllenorzes Levezeto { get; set; } = new();
    public VillamNormaEllenorzes FoldeloCsatlakozas { get; set; } = new();
    public VillamNormaEllenorzes Korrozio { get; set; } = new();
    public string SerultElemek { get; set; } = "";
    public VillamNormaEllenorzes BelsoAllapot { get; set; } = new();
    public VillamNormaEllenorzes SpdEnergetikai { get; set; } = new();
    public VillamNormaEllenorzes SpdInformatikai { get; set; } = new();
    public VillamNormaEllenorzes SpdEgyeb1 { get; set; } = new();
    public VillamNormaEllenorzes SpdEgyeb2 { get; set; } = new();
    public VillamNormaEllenorzes SpdSerules { get; set; } = new();
    public string SerultSpdk { get; set; } = "";
    public VillamNormaEllenorzes ElotetHiba { get; set; } = new();
    public string ErintettSpdk { get; set; } = "";

    // Csak robbanásveszélyes területen.
    public VillamNormaEllenorzes ExVedelem { get; set; } = new();
    public string ExHianyossagok { get; set; } = "";

    public VillamNormaEllenorzes UjVezetekekKiegyenlitese { get; set; } = new();
    public VillamNormaEllenorzes FoFoldelosin { get; set; } = new();
    public VillamNormaEllenorzes SinKeresztmetszet { get; set; } = new();
    public VillamNormaEllenorzes Potencialkiegyenlites { get; set; } = new();
    public VillamNormaEllenorzes BiztonsagiTavolsag { get; set; } = new();
    public VillamNormaEllenorzes Valtoztatasok { get; set; } = new();
    // Csak robbanásveszélyes területen.
    public VillamNormaEllenorzes ExBeepitesiSzabalyok { get; set; } = new();
}

public class VillamNormaFolytonossagSor
{
    public const double RendbenHatarOhm = 10;

    public string Megnevezes { get; set; } = "";
    public bool? Rendben { get; set; }
    public string Ellenallas { get; set; } = "";

    public void EllenallasBeallitasa(string? ertek)
    {
        var korabbanHatarAlatt = HatarAlatt();
        Ellenallas = ertek ?? "";
        if (HatarAlatt()) Rendben = true;
        else if (korabbanHatarAlatt && Rendben == true) Rendben = null;
    }

    public void RendbenPotlasa()
    {
        if (Rendben == null && HatarAlatt()) Rendben = true;
    }

    private bool HatarAlatt()
    {
        var szoveg = (Ellenallas ?? "").Replace("Ω", "").Replace("<", "").Replace(',', '.').Trim();
        return double.TryParse(szoveg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ohm)
            && ohm >= 0 && ohm < RendbenHatarOhm;
    }
}

public class VillamNormaFoldelesVizsgalat
{
    public static readonly string[] TalajFajtaLehetosegek =
        ["homokos talaj", "kavics", "mocsaras, lápos, humuszos talaj", "köves talaj", "beton", "agyagos talaj, szántóföld"];
    public static readonly string[] TalajAllapotLehetosegek = ["száraz", "nedves", "fagyott"];
    public static readonly string[][] MeresiHelyCsoportok = new[] { 1, 10, 19 }
        .Select(kezdo => Enumerable.Range(kezdo, 9).Select(i => i.ToString()).ToArray())
        .ToArray();

    // 8.8. Talaj adatai.
    public List<string> TalajFajtak { get; set; } = new();
    public List<string> TalajAllapotok { get; set; } = new();

    // 8.9. Egyedi földelők.
    public bool EgyediMeres { get; set; }
    public bool EredoMeres { get; set; }
    public Dictionary<string, string> EgyediErtekek { get; set; } = new();

    // 9. Eredő földelési ellenállás.
    public bool Levalasztva { get; set; }
    public string LevalasztvaErtek { get; set; } = "";
    public bool NincsLevalasztva { get; set; }
    public string NincsLevalasztvaErtek { get; set; } = "";

    // 10. Földelőrendszer szemrevételezése.
    public bool? Feltaras { get; set; }
    public string FeltarasHelye { get; set; } = "";
    public string FoldeloAllapota { get; set; } = "";
}

public class VillamNormaFolytonossag
{
    public List<VillamNormaFolytonossagSor> Felfogo { get; set; } = new();
    public List<VillamNormaFolytonossagSor> Levezeto { get; set; } = new();
    public List<VillamNormaFolytonossagSor> Foldelo { get; set; } = new();
    public List<VillamNormaFolytonossagSor> Potencialkiegyenlito { get; set; } = new();

    // 8.5. Nagy kiterjedésű fémes szerkezetek (Ω).
    public string Csovezetek { get; set; } = "";
    public string FemAllvany { get; set; } = "";
    public string FemPolc { get; set; } = "";
    public string Kabeltalca { get; set; } = "";

    // 8.6. és 8.7. Bontható mérési helyek közötti mérések, kulcs: "1-2".
    public bool FoldeloBontasVan { get; set; }
    public Dictionary<string, string> FoldeloPontok { get; set; } = new();
    public bool FelfogoBontasVan { get; set; }
    public Dictionary<string, string> FelfogoPontok { get; set; } = new();

    public static readonly string[][] MeresiHelyCsoportok = new[] { 1, 11, 21 }
        .Select(kezdo => Enumerable.Range(kezdo, 9).Select(i => $"{i}-{i + 1}").ToArray())
        .ToArray();
}

public class VillamNormaDokumentum
{
    public string Megnevezes { get; set; } = "";
    public bool RendelkezesreAll { get; set; }
    public string Azonosito { get; set; } = "";
    public DateTime? Datum { get; set; }
    public string Keszitette { get; set; } = "";
}

public class VillamNormaSzabvany
{
    public int JogszabalyId { get; set; }
    public string Jel { get; set; } = "";
    public string Cim { get; set; } = "";
    public bool Kivalasztva { get; set; } = true;
    public bool IsSzabvany { get; set; } = true;
}

public class VillamNormaPdfMelleklet
{
    public string Cimke { get; set; } = "";
    public byte[] Tartalom { get; set; } = [];
    public bool Kep { get; set; }
}

public class VillamNormaElteres
{
    public string Parameter { get; set; } = "";
    public string TervSzerintiErtek { get; set; } = "";
    public string HelyszinenFelmertErtek { get; set; } = "";
}

public class VillamNormaRendszerelem
{
    public string Megnevezes { get; set; } = "";
    public string Leiras { get; set; } = "";
    public bool Megfelel { get; set; } = true;
    public string Hibak { get; set; } = "";
}

public class VillamNormaHibaLista
{
    public string Szakasz { get; set; } = "";
    public List<VillamNormaHibaSor> Hibak { get; set; } = new();
}

public class VillamNormaHibaSor
{
    public string Hiba { get; set; } = "";
    public string Intezkedes { get; set; } = "";
    public DateTime? Hatarido { get; set; }
    public string Dokumentalas { get; set; } = "";
}

public class VillamNormaMeresSor
{
    public string Megnevezes { get; set; } = "";
    public string Eredmeny { get; set; } = "";
    public string Megjegyzes { get; set; } = "";
}
