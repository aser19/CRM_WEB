using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BiztvillCRM.Services;

public class VillamNormaPdfService : IVillamNormaPdfService
{
    private readonly IFelulvizsgaloService _felulvizsgaloService;
    private readonly IFileStorageService _fileStorageService;

    public VillamNormaPdfService(IFelulvizsgaloService felulvizsgaloService, IFileStorageService fileStorageService)
    {
        _felulvizsgaloService = felulvizsgaloService;
        _fileStorageService = fileStorageService;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GeneralasAsync(VillamNormaAdatok adatok, IReadOnlyList<VillamNormaPdfMelleklet>? mellekletek = null, Ceg? ceg = null, byte[]? cegLogo = null)
    {
        adatok ??= new VillamNormaAdatok();
        var belyegzo = await KepBetolteseAsync(ceg?.BelyegzoPath);
        var alairas = await AlairasKepAsync(adatok);
        var rajzOldalak = (mellekletek ?? [])
            .Where(m => m.Tartalom.Length > 0 && m.Cimke == adatok.TervMellekletMegnevezes)
            .Sum(m => m.Kep ? 1 : PdfMergeHelper.OldalSzam(m.Tartalom));
        var pdf = Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(1.5f, Unit.Centimetre);
            page.DefaultTextStyle(style => style.FontFamily("Arial").FontSize(9));
            page.Header().Element(container => Fejlec(container, adatok, ceg, cegLogo));
            page.Content().Column(column =>
            {
                column.Item().Element(container => Cimlap(container, adatok));
                column.Item().PageBreak();
                column.Item().Column(toc => Tartalomjegyzek(toc, adatok.RobbanasveszelyesTerulet));
                column.Item().PageBreak();
                column.Item().Section("vvn-general-data").Column(content => AltalanosAdatok(content, adatok));
                column.Item().PageBreak();
                column.Item().Column(content => Tartalom(content, adatok, rajzOldalak, ceg?.Cim, alairas, belyegzo));
            });
            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("Jegyzőkönyv: ");
                text.Span(adatok.JegyzokonyvSzam);
                text.Span("     |     ");
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        })).GeneratePdf();

        var csatoltPdfek = new List<byte[]>();
        foreach (var melleklet in mellekletek ?? [])
        {
            if (melleklet.Tartalom.Length == 0)
                continue;
            csatoltPdfek.Add(melleklet.Kep ? KepMellekletPdf(melleklet) : melleklet.Tartalom);
        }

        return csatoltPdfek.Count == 0 ? pdf : PdfMergeHelper.Fuzzel(pdf, csatoltPdfek);
    }

    private async Task<byte[]?> AlairasKepAsync(VillamNormaAdatok adatok)
    {
        if (!adatok.FelelosFelulvizsgaloId.HasValue && string.IsNullOrWhiteSpace(adatok.FelelosFelulvizsgalo))
            return null;

        try
        {
            var felulvizsgalok = await _felulvizsgaloService.GetAllAsync();
            var felulvizsgalo = felulvizsgalok.FirstOrDefault(f => f.Id == adatok.FelelosFelulvizsgaloId)
                ?? felulvizsgalok.FirstOrDefault(f => f.Nev == adatok.FelelosFelulvizsgalo);
            return await KepBetolteseAsync(felulvizsgalo?.AlairasPath);
        }
        catch { return null; }
    }

    private async Task<byte[]?> KepBetolteseAsync(string? utvonal)
    {
        if (string.IsNullOrWhiteSpace(utvonal))
            return null;

        try
        {
            var kep = await _fileStorageService.GetFileBytesAsync(utvonal);
            return kep is { Length: > 0 } ? kep : null;
        }
        catch { return null; }
    }

    private static void Fejlec(IContainer container, VillamNormaAdatok adatok, Ceg? ceg, byte[]? cegLogo)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().AlignLeft().AlignMiddle().Height(48).Element(imageContainer =>
                {
                    if (cegLogo is { Length: > 0 })
                        imageContainer.Image(cegLogo).FitArea();
                });
                row.RelativeItem(2).AlignRight().AlignMiddle().Column(details =>
                {
                    details.Item().AlignRight().Text(ceg?.Nev ?? adatok.KiallitoVallalkozas).Bold().FontSize(11);
                    if (!string.IsNullOrWhiteSpace(ceg?.Cim ?? adatok.KiallitoCim))
                        details.Item().AlignRight().Text(ceg?.Cim ?? adatok.KiallitoCim).FontSize(8);
                    if (!string.IsNullOrWhiteSpace(ceg?.Adoszam)) details.Item().AlignRight().Text($"Adószám: {ceg.Adoszam}").FontSize(8);
                    var kapcsolatok = new[] { ceg?.Telefon, ceg?.Email, ceg?.Weboldal }.Where(value => !string.IsNullOrWhiteSpace(value));
                    if (kapcsolatok.Any()) details.Item().AlignRight().Text(string.Join(" | ", kapcsolatok)).FontSize(8);
                });
            });
            column.Item().PaddingTop(4).LineHorizontal(0.7f).LineColor(Colors.Grey.Medium);
        });
    }

    private static void Cimlap(IContainer container, VillamNormaAdatok adatok)
    {
        container.PaddingTop(90).Column(column =>
        {
            column.Item().AlignCenter().Text("VILLÁMVÉDELMI FELÜLVIZSGÁLATI JEGYZŐKÖNYV").Bold().FontSize(20);
            column.Item().PaddingTop(10).AlignCenter().Text("Norma szerinti villámvédelmi rendszer felülvizsgálata").FontSize(14);
            column.Item().PaddingTop(70).Border(1).BorderColor(Colors.Grey.Lighten1).Padding(18).Column(details =>
            {
                CimlapAdat(details, "Vizsgálat tárgya", adatok.VizsgalatTargya);
                CimlapAdat(details, "Vizsgálat helye", adatok.VizsgalatHelye);
                CimlapAdat(details, "Jegyzőkönyv száma", adatok.JegyzokonyvSzam);
                CimlapAdat(details, "Kiállítás dátuma", Datum(adatok.Kelt));
            });
            column.Item().PaddingTop(32).AlignCenter().Text(adatok.KiallitoVallalkozas).Bold().FontSize(12);
        });
    }

    private static void CimlapAdat(ColumnDescriptor column, string cimke, string? ertek)
    {
        if (string.IsNullOrWhiteSpace(ertek)) return;
        column.Item().PaddingVertical(6).Row(row =>
        {
            row.RelativeItem().Text(cimke).SemiBold();
            row.RelativeItem(2).Text(ertek);
        });
    }

    private static byte[] KepMellekletPdf(VillamNormaPdfMelleklet melleklet) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(1.5f, Unit.Centimetre);
            page.DefaultTextStyle(style => style.FontFamily("Arial").FontSize(11));
            page.Content().Column(column =>
            {
                column.Item().PaddingBottom(12).Text(melleklet.Cimke).Bold().FontSize(14);
                column.Item().AlignCenter().MaxHeight(700).Image(melleklet.Tartalom).FitArea();
            });
        })).GeneratePdf();

    private static void AltalanosAdatok(ColumnDescriptor column, VillamNormaAdatok adatok)
    {
        column.Item().PaddingBottom(10).Text("Általános adatok").Bold().FontSize(15);
        column.Item().PaddingBottom(8).Row(row =>
        {
            row.RelativeItem().Text(text =>
            {
                text.Span("Jegyzőkönyv sorszáma: ").SemiBold();
                text.Span(adatok.JegyzokonyvSzam);
            });
            row.RelativeItem().AlignRight().Text(text =>
            {
                text.Span("Dátum: ").SemiBold();
                text.Span(Datum(adatok.Kelt));
            });
        });

        AltalanosAdatCsoport(column, "Vizsgálat objektumának adatai");
        AdatSor(column, "Objektum neve", adatok.VizsgalatTargya);
        AdatSor(column, "Kapcsolattartó személy", string.IsNullOrWhiteSpace(adatok.VizsgalatObjektumKapcsolattarto) ? adatok.Kapcsolattarto : adatok.VizsgalatObjektumKapcsolattarto);
        AdatSor(column, "Irányítószám, helység, utca", adatok.VizsgalatHelye);
        AdatSor(column, "Telefon", adatok.VizsgalatObjektumTelefon);

        AltalanosAdatCsoport(column, "Építmény tulajdonosának / megbízójának adatai");
        AdatSor(column, "Név", adatok.Megrendelo);
        AdatSor(column, "Kapcsolattartó személy", adatok.MegrendeloKapcsolattarto);
        AdatSor(column, "Irányítószám, helység, utca", adatok.MegrendeloCim);
        AdatSor(column, "Telefon", adatok.MegrendeloTelefon);
        AdatSor(column, "E-mail", adatok.MegrendeloEmail);

        AltalanosAdatCsoport(column, "Felülvizsgáló adatai");
        AdatSor(column, "Felelős felülvizsgáló", adatok.FelelosFelulvizsgalo);
        AdatSor(column, "Irányítószám, helység, utca", adatok.FelelosCim);
        AdatSor(column, "Telefon", adatok.FelelosTelefon);
        AdatSor(column, "E-mail", adatok.FelelosEmail);
        AdatSor(column, "Felülvizsgálói regisztrációs szám", adatok.FelelosNyilvantartasiSzam);
        AdatSor(column, "Felelős képesítése / bizonyítványa", adatok.FelelosBizonyitvany);
        AdatSor(column, "Segítő felülvizsgáló", adatok.SegitoFelulvizsgalo);
        AdatSor(column, "Segítő telefonja", adatok.SegitoTelefon);
        AdatSor(column, "Segítő e-mail-címe", adatok.SegitoEmail);
        AdatSor(column, "Segítő képesítése / bizonyítványa", adatok.SegitoBizonyitvany);
        AdatSor(column, "Ellenőr", adatok.Ellenor);
        AdatSor(column, "Ellenőr telefonja", adatok.EllenorTelefon);
        AdatSor(column, "Ellenőr e-mail-címe", adatok.EllenorEmail);
        AdatSor(column, "Ellenőr képesítése / bizonyítványa", adatok.EllenorBizonyitvany);

        AltalanosAdatCsoport(column, "Villámvédelmi rendszer kivitelezőjének adatai");
        AdatSor(column, "Név", adatok.KivitelezoNev);
        AdatSor(column, "Kapcsolattartó személy", adatok.KivitelezoKapcsolattarto);
        AdatSor(column, "Irányítószám, helység, utca", adatok.KivitelezoCim);
        AdatSor(column, "Telefon", adatok.KivitelezoTelefon);
        AdatSor(column, "E-mail", adatok.KivitelezoEmail);
    }

    private static void AltalanosAdatCsoport(ColumnDescriptor column, string cim)
    {
        column.Item().PaddingTop(12).PaddingBottom(3).Text(cim).Bold().FontSize(10);
        column.Item().PaddingBottom(2).LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);
    }

    private static void Tartalomjegyzek(ColumnDescriptor column, bool robbanasveszelyes)
    {
        column.Item().PaddingBottom(10).Text("Tartalomjegyzék").Bold().FontSize(16);
        TartalomjegyzekSor(column, "Általános adatok", "vvn-general-data");
        TartalomjegyzekSor(column, "1. Vizsgált építmény adatai", "vvn-building");
        TartalomjegyzekSor(column, "2. Villámvédelmi rendszer felülvizsgálatának alapadatai", "vvn-documents");
        TartalomjegyzekSor(column, "3. Felülvizsgálat terjedelme", "vvn-scope");
        TartalomjegyzekSor(column, "4. Felülvizsgálat típusa", "vvn-type");
        TartalomjegyzekSor(column, "5. Külső villámvédelmi rendszer (LPS) adatai", "vvn-external");
        TartalomjegyzekSor(column, "5.1. Felfogórendszer elrendezése", "vvn-air-termination");
        TartalomjegyzekSor(column, "5.2. Levezetőrendszer elrendezése", "vvn-down-conductor");
        TartalomjegyzekSor(column, "5.3. Földelőrendszer", "vvn-earthing");
        TartalomjegyzekSor(column, "5.4. „s” biztonsági távolság", "vvn-separation");
        TartalomjegyzekSor(column, "5.5. Becsatlakozó fémes vezetékek potenciálkiegyenlítése", "vvn-pipes");
        TartalomjegyzekSor(column, "5.6. Egyenpotenciálra hozó hálózat", "vvn-bonding");
        TartalomjegyzekSor(column, "5.7. Erősáramú vezetékek potenciálkiegyenlítése", "vvn-power");
        TartalomjegyzekSor(column, "5.8. Informatikai / gyengeáramú vezetékek potenciálkiegyenlítése", "vvn-lowcurrent");
        TartalomjegyzekSor(column, "6. Műszaki dokumentáció felülvizsgálata", "vvn-docreview");
        TartalomjegyzekSor(column, "6.1. Kockázatelemzés bemenő adatainak ellenőrzése", "vvn-checklist");
        TartalomjegyzekSor(column, "7. Felülvizsgálat szemrevételezéssel", "vvn-visual");
        TartalomjegyzekSor(column, "7.1. Levezetők és rendszerelemek rögzítése", "vvn-visual-1");
        TartalomjegyzekSor(column, "7.2. Felfogórendszer kiépítése és állapota", "vvn-visual-2");
        TartalomjegyzekSor(column, "7.3. Levezetőrendszer kiépítése és állapota", "vvn-visual-3");
        TartalomjegyzekSor(column, "7.4. Földelőrendszer", "vvn-visual-4");
        TartalomjegyzekSor(column, "7.5. SPD-k beépítése", "vvn-visual-5");
        TartalomjegyzekSor(column, "7.6. SPD sérülése vagy meghibásodása", "vvn-visual-6");
        TartalomjegyzekSor(column, "7.7. SPD előtét-biztosító betétje", "vvn-visual-7");
        if (robbanasveszelyes)
            TartalomjegyzekSor(column, "7.8. Ex-es védelmi mód", "vvn-visual-8");
        TartalomjegyzekSor(column, "7.9. Új vagy módosított becsatlakozó vezetékek", "vvn-visual-9");
        TartalomjegyzekSor(column, "7.10. Fő földelősín kialakítása", "vvn-visual-10");
        TartalomjegyzekSor(column, "7.11. Összekötő vezetők keresztmetszete", "vvn-visual-11");
        TartalomjegyzekSor(column, "7.12. Potenciálkiegyenlítési intézkedések", "vvn-visual-12");
        TartalomjegyzekSor(column, "7.13. „s” biztonsági távolság", "vvn-visual-13");
        TartalomjegyzekSor(column, "7.14. Változtatások az építményben", "vvn-visual-14");
        if (robbanasveszelyes)
            TartalomjegyzekSor(column, "7.15. Ex-es védelmi módok és beépítési szabályok", "vvn-visual-15");
        TartalomjegyzekSor(column, "8. Mérések", "vvn-measurements");
        TartalomjegyzekSor(column, "8.1. Felfogórendszer folytonossága", "vvn-cont-1");
        TartalomjegyzekSor(column, "8.2. Levezetőrendszer folytonossága", "vvn-cont-2");
        TartalomjegyzekSor(column, "8.3. Földelőrendszer folytonossága", "vvn-cont-3");
        TartalomjegyzekSor(column, "8.4. Potenciálkiegyenlítő vezeték folytonossága", "vvn-cont-4");
        TartalomjegyzekSor(column, "8.5. Nagy kiterjedésű fémes szerkezetek folytonossága", "vvn-cont-5");
        TartalomjegyzekSor(column, "8.6. Földelőrendszer folytonossága bontható mérési helyek között", "vvn-cont-6");
        TartalomjegyzekSor(column, "8.7. Felfogó- és levezetőrendszer folytonossága bontható mérési helyek között", "vvn-cont-7");
        TartalomjegyzekSor(column, "8.8. Talaj adatai a mérés elvégzésekor", "vvn-soil");
        TartalomjegyzekSor(column, "8.9. Egyedi földelők szétterjedési ellenállásának mérése", "vvn-rods");
        TartalomjegyzekSor(column, "9. Földelőrendszer eredő földelési ellenállása", "vvn-total-resistance");
        TartalomjegyzekSor(column, "10. Földelőrendszer szemrevételezése", "vvn-earth-visual");


        TartalomjegyzekSor(column, "11. A villámvédelmi felülvizsgálat eredménye", "vvn-qualification");
        TartalomjegyzekSor(column, "11.1. Villámvédelmi felülvizsgálat minősítése", "vvn-qualification-1");
        TartalomjegyzekSor(column, "12. Javaslatok", "vvn-suggestions");
        TartalomjegyzekSor(column, "13. Útmutató a felülvizsgált objektum üzemeltetőjének", "vvn-guide");
        TartalomjegyzekSor(column, "14. A felülvizsgálat gyakoriságára vonatkozó jogszabályi előírások", "vvn-frequency");
        TartalomjegyzekSor(column, "15. Következő javasolt időszakos felülvizsgálat ideje", "vvn-next");
        TartalomjegyzekSor(column, "16. Jegyzőkönyv mellékletei, aláírása", "vvn-attachments");
        TartalomjegyzekSor(column, "17. Felülvizsgálati jegyzőkönyv átadás-átvétele", "vvn-handover");
    }

    private static void TartalomjegyzekSor(ColumnDescriptor column, string cim, string szakasz)
    {
        column.Item().PaddingVertical(4).Row(row =>
        {
            row.RelativeItem(8).Text(cim).FontSize(10);
            row.RelativeItem(2).AlignBottom().PaddingBottom(3).LineHorizontal(0.5f).LineColor(Colors.Grey.Lighten1);
            row.ConstantItem(28).AlignRight().Text(text => text.BeginPageNumberOfSection(szakasz).FontSize(10));
        });
    }

    private static void Tartalom(ColumnDescriptor column, VillamNormaAdatok adatok, int rajzOldalak, string? cegCim, byte[]? alairasKep, byte[]? belyegzoKep)
    {
        FejezetCim(column.Item().Section("vvn-building"), "1. Vizsgált építmény adatai");
        EpitmenySor(column, "Építmény megnevezése", adatok.EpitmenyMegnevezes);
        EpitmenySor(column, "Postacím", adatok.EpitmenyPostacim);
        EpitmenySor(column, "Rendeltetés jellege", adatok.JelenlegiRendeltetes);
        EpitmenySor(column, "Építés dátuma", adatok.EpitesDatuma);
        EpitmenySor(column, "Bővítés dátuma (év)", adatok.BovitesDatuma);
        EpitmenySor(column, "Építmény magassága", adatok.EpitmenyMagassaga);
        EpitmenySor(column, "Építmény befoglaló méretei", adatok.BefoglaloMeretek);
        EpitmenySor(column, "Épületszerkezet", adatok.Epuletszerkezet);
        EpitmenySor(column, "Tető fajtája", adatok.TetoFajtaja);
        EpitmenySor(column, "Tetőhéjalás / fedés anyaga, szerkezete", adatok.TetoHejalas);

        FejezetCim(column.Item().Section("vvn-documents"), "2. Villámvédelmi rendszer felülvizsgálatának alapadatai");
        column.Item().PaddingTop(4).Text("A külső villámvédelmi rendszer leírása és a rendelkezésre álló kiviteli tervek felsorolása:");
        AdatSor(column, "A rendszer felépítése", adatok.VillamvedelmiRendszerFelepitese);
        AdatSor(column, "Kiviteli terv adatai", adatok.KiviteliTervAdatai);
        AdatSor(column, "Létesítési előírás a terv szerint", adatok.KiviteliTervEloiras);
        AdatSor(column, "A rendszer létesítésének éve", adatok.LetesitesEve);
        AdatSor(column, "Tervező", adatok.TervezoNev);
        AdatSor(column, "Tervezői jogosultsági szám", adatok.TervezoJogosultsagiSzam);
        AdatSor(column, "Tervező címe", adatok.TervezoCim);
        AdatSor(column, "Tervező telefonja", adatok.TervezoTelefon);
        AdatSor(column, "Tervező e-mail-címe", adatok.TervezoEmail);

        adatok.DokumentaciokKiegeszitese();
        foreach (var dokumentum in adatok.Dokumentaciok)
            DokumentumSor(column, dokumentum, adatok);

        column.Item().PageBreak();
        SzabvanyOldal(column, adatok);
        column.Item().PageBreak();
        FelfogoOldalak(column, adatok.Felfogo ?? new());
        column.Item().PageBreak();
        LevezetoOldal(column, adatok.Levezeto ?? new());
        column.Item().PageBreak();
        FoldeloOldalak(column, adatok.Foldelo ?? new());
        column.Item().PageBreak();
        BecsatlakozoVezetekek(column, adatok.Becsatlakozo ?? new(), adatok.RobbanasveszelyesTerulet);
        EgyenpotencialHalozat(column, adatok.Egyenpotencial ?? new());
        EroaramuVezetekek(column, adatok.Eroaramu ?? new());

        var rb = adatok.RobbanasveszelyesTerulet;
        column.Item().PaddingTop(10).Section("vvn-lowcurrent").Text("5.8. Informatikai/gyengeáramú becsatlakozó vezetékek villámvédelmi potenciálkiegyenlítése").Bold();
        column.Item().PaddingTop(3).Text("Becsatlakozó vezeték fajtája:");
        GyengearamuBlokk(column, "Telekommunikáció:", "Típus/Név:", adatok.Telekommunikacio ?? new(), rb);
        column.Item().PageBreak();
        GyengearamuBlokk(column, "Mérés, vezérlés, szabályozástechnika:", "Típus/Név:", adatok.Meresvezerles ?? new(), rb);
        GyengearamuBlokk(column, "Koaxiális vezetékek:", "Név:", adatok.Koaxialis ?? new(), rb);
        DokumentacioFelulvizsgalat(column, adatok.DokFelulvizsgalat ?? new(), rb);
        column.Item().PageBreak();
        SzemrevetelezesOldalak(column, adatok.Szemrevetelezes ?? new(), rb);
        column.Item().PageBreak();
        MeresekOldal(column, adatok);
        column.Item().PageBreak();

        EredmenyOldal(column, adatok);
        column.Item().PageBreak();
        JavaslatOldal(column, adatok);
        column.Item().PageBreak();
        UtmutatoOldal(column, adatok);
        column.Item().PageBreak();
        GyakorisagOldal(column, adatok);
        column.Item().PageBreak();
        KovetkezoEsMellekletek(column, adatok, rajzOldalak, cegCim, alairasKep, belyegzoKep);
        column.Item().PageBreak();
        AtadasOldal(column, adatok);
    }

    private static void JavaslatOldal(ColumnDescriptor column, VillamNormaAdatok adatok)
    {
        FejezetCim(column.Item().Section("vvn-suggestions"), "12. Javaslatok");
        var javaslatok = (adatok.Javaslatok ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (javaslatok.Length == 0)
        {
            column.Item().PaddingTop(6).Text("Nincs javaslat.");
            return;
        }

        foreach (var javaslat in javaslatok)
        {
            column.Item().PaddingTop(4).Row(row =>
            {
                row.ConstantItem(14).Text("•");
                row.RelativeItem().Text(javaslat.TrimStart('•', '-', '–', ' '));
            });
        }
    }

    private static void UtmutatoOldal(ColumnDescriptor column, VillamNormaAdatok adatok)
    {
        FejezetCim(column.Item().Section("vvn-guide"), "13. Útmutató a felülvizsgált objektum üzemeltetőjének");
        foreach (var lehetoseg in VillamNormaAdatok.UtmutatoLehetosegek)
            Jelolo(column.Item().PaddingTop(4), adatok.Utmutato?.Contains(lehetoseg) == true, lehetoseg);
    }

    private static void GyakorisagOldal(ColumnDescriptor column, VillamNormaAdatok adatok)
    {
        FejezetCim(column.Item().Section("vvn-frequency"), "14. A felülvizsgálat gyakoriságára vonatkozó jogszabályi előírások");
        column.Item().PaddingTop(4).Text("Az 54/2014. (XII. 5.) BM rendelet nem ad meg követelményeket a norma szerinti villámvédelmi rendszer (NVR) időszakos felülvizsgálatára. A rendelet 1. paragrafus 2. pontja szerint:");
        column.Item().Text("„Ha e rendelet nem tartalmaz az (1) bekezdés szerinti esetekre előírást, akkor a vonatkozó műszaki követelmények tűzvédelmi rendelkezései, vagy azzal egyenértékű megoldások, kialakítások alkalmazása megfelel az e rendeletben meghatározott biztonsági szintnek.”");
        column.Item().Text("A vonatkozó műszaki követelmény alatt mindig a nemzeti és Európai Uniós szabványok összességét értjük (rendelet II. fejezet Értelmező rendelkezések, 199. definíciója szerint).");
        column.Item().PaddingTop(6).Text("Ezek alapján az MSZ EN 62305-3 szabvány „E” mellékletének E2. táblázatát mértékadó követelményrendszernek szükséges tekinteni.");
        column.Item().PaddingTop(6).Text("Általánosan elmondható, hogy a szabvány követelményrendszerét szükséges betartani a megfelelő biztonsági szint betartásához. Azonban a módosított Tűzvédelmi törvény [1996. évi XXXI. Törvény 3/A.§ (3)] szerint:");
        column.Item().PaddingLeft(20).Column(idezet =>
        {
            idezet.Item().Text("„Az Országos Tűzvédelmi Szabályzatban meghatározott biztonsági szint elérhető");
            idezet.Item().Text("a) tűzvédelmet érintő nemzeti szabvány betartásával,");
            idezet.Item().Text("b) a tűzvédelmi műszaki irányelvekben kidolgozott műszaki megoldások, számítási módszerek alkalmazásával, vagy");
            idezet.Item().Text("c) a tűzvédelmi műszaki irányelvektől vagy a nemzeti szabványtól részben vagy teljesen eltérő megoldással, ha az azonos biztonsági szintet a tervező igazolja.”");
        });
        column.Item().PaddingTop(6).Text("Következésképpen az 54/2014. (XII. 5.) BM rendelet mellett ellenőrizni kell a mindenkori Tűzvédelmi Műszaki Irányelv (TvMI) követelményeit is.");

        column.Item().PaddingTop(8).PaddingBottom(4).AlignCenter().Text("MSZ EN 62305-3:2011, E2. Táblázat: A villámvédelmi felülvizsgálatok közötti legnagyobb időtartam").Bold();
        column.Item().ShowEntire().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                for (var i = 0; i < 4; i++)
                    columns.RelativeColumn();
            });
            foreach (var cella in new[]
            {
                "Védelmi szint", "Szemrevételezés", "Teljes körű felülvizsgálat", "Kritikus rendszerek teljes körű felülvizsgálata a) b)",
                "LPS I és II", "1 év", "2 év", "1 év",
                "LPS III és IV", "2 év", "4 év", "1 év"
            })
                table.Cell().Element(Cella).AlignCenter().Text(cella);
        });
        if (adatok.RobbanasveszelyesTerulet)
        {
            column.Item().PaddingTop(6).Text("a) A robbanásveszélyes építmények villámvédelmét 6 hónaponként ajánlatos szemrevételezéssel ellenőrizni. A villámvédelem villamos mérését 1 évente ajánlatos elvégezni.").FontColor(Colors.Blue.Darken2);
            column.Item().Text("Az évenkénti gyakoriság helyett akkor lehet a méréseket 14-15 hónapos ciklusonként elvégezni, ha a különböző évszakokban végzett földelési ellenállásmérésekből az évszakonkénti változásokra kapott adatok hasznosnak tűnnek.").FontColor(Colors.Blue.Darken2);
        }
        column.Item().PaddingTop(4).Text("b) A kritikus rendszerek olyan épületek/építmények, amelyek érzékeny belső rendszereket, iroda-, közösségi helyiségekkel rendelkeznek, és ahol sok ember előfordulhat.");
    }

    private static void KovetkezoEsMellekletek(ColumnDescriptor column, VillamNormaAdatok adatok, int rajzOldalak, string? cegCim, byte[]? alairasKep, byte[]? belyegzoKep)
    {
        if (adatok.FelulvizsgalatiIdokozEv() is { } ev)
        {
            column.Item().Row(row =>
            {
                row.RelativeItem(3).Text("MSZ EN 62305-3:2011 szerint javasolt szemrevételezéses, időszakos felülvizsgálat gyakorisága az adott objektumra:").Bold();
                row.RelativeItem().AlignBottom().Text($"{ev} évente");
            });
        }

        FejezetCim(column.Item().Section("vvn-next"), "15. Következő javasolt időszakos felülvizsgálat ideje");
        column.Item().PaddingTop(6).Row(row =>
        {
            row.RelativeItem(3).Text("Következő javasolt szemrevételezéses, időszakos felülvizsgálat ideje:").Bold();
            row.RelativeItem().AlignBottom().Text(adatok.KovetkezoFelulvizsgalat.HasValue ? Datum(adatok.KovetkezoFelulvizsgalat) : "-");
        });

        FejezetCim(column.Item().Section("vvn-attachments"), "16. Jegyzőkönyv mellékletei, aláírása");
        column.Item().PaddingTop(6).Row(row =>
        {
            row.ConstantItem(250).Text("Felülvizsgálati jegyzőkönyv oldalszáma összesen:");
            row.RelativeItem().Text(text => text.TotalPages());
        });
        KettosSor(column, "Mellékelt rajzok oldalszáma:", rajzOldalak.ToString());
        FelsorolasSor(column, "Mellékelt rajzok felsorolása:", adatok.MellekeltRajzokFelsorolasa);
        KettosSor(column, "Mellékelt fotók száma:", (adatok.FenykepPaths?.Count ?? 0).ToString());
        FelsorolasSor(column, "Mellékelt fotók azonosítóinak felsorolása:", adatok.FotoAzonositok);

        var helyseg = string.IsNullOrWhiteSpace(adatok.KeszultHelye)
            ? VillamNormaAdatok.Helyseg(string.IsNullOrWhiteSpace(adatok.KiallitoCim) ? cegCim : adatok.KiallitoCim)
            : adatok.KeszultHelye;
        column.Item().PaddingTop(20).ShowEntire().Column(alairas =>
        {
            alairas.Item().Text($"Helység: {helyseg}, Dátum: {Datum(adatok.Kelt ?? DateTime.Today)}");
            alairas.Item().PaddingTop(20);
            KettosSor(alairas, "Felülvizsgáló neve:", adatok.FelelosFelulvizsgalo);
            KettosSor(alairas, "Felülvizsgáló regisztrációs száma:", adatok.FelelosNyilvantartasiSzam);
            AlairasSor(alairas, "Felülvizsgáló aláírása:", alairasKep, belyegzoKep);
        });
    }

    private static void AtadasOldal(ColumnDescriptor column, VillamNormaAdatok adatok)
    {
        FejezetCim(column.Item().Section("vvn-handover"), "17. Felülvizsgálati jegyzőkönyv átadás-átvétele*");
        column.Item().PaddingTop(6).Text("A jelen felülvizsgálati jegyzőkönyv tartalmát, annak minősítését és az esetlegesen feltárt hiányosságokat tudomásul vettük, javításukról intézkedünk.");

        var helyseg = string.IsNullOrWhiteSpace(adatok.AtadasHelye) ? VillamNormaAdatok.Helyseg(adatok.MegrendeloCim) : adatok.AtadasHelye;
        column.Item().PaddingTop(24).Text($"Helység: {helyseg}, Dátum: {Datum(adatok.AtadasDatuma ?? adatok.Kelt ?? DateTime.Today)}");
        column.Item().PaddingTop(30);
        KettosSor(column, "Üzemeltető cég neve:", string.IsNullOrWhiteSpace(adatok.Megrendelo) ? adatok.VizsgalatTargya : adatok.Megrendelo);
        KettosSor(column, "Átvevő neve:", adatok.AtvevoNeve);
        KettosSor(column, "Beosztása:", adatok.AtvevoBeosztasa);
        AlairasSor(column, "Aláírás:");

        column.Item().PaddingTop(100).ShowEntire().Column(labjegyzet =>
        {
            labjegyzet.Item().Text("* Felülvizsgálati jegyzőkönyv átadás-átvételének rögzítése az 54/2014. (XII. 5.) BM rendelet követelménye:");
            labjegyzet.Item().PaddingTop(6).Text("126. Általános előírások");
            labjegyzet.Item().Text("248. §");
            labjegyzet.Item().Text("(2) Az üzemeltető a működőképességet kedvezőtlenül befolyásoló körülményt és annak tudomásulvételét a működésképtelenség megállapítását tartalmazó iraton aláírásával és az aláírás dátumának feltüntetésével igazolja.");
            labjegyzet.Item().Text("(4) Az üzemeltetői ellenőrzést, az időszakos felülvizsgálatot, a karbantartást és a javítást el kell végezni, és annak eredményét írásban kell dokumentálni.");
        });
    }

    private static void KettosSor(ColumnDescriptor column, string cimke, string? ertek) =>
        column.Item().PaddingTop(6).Row(row =>
        {
            row.ConstantItem(250).Text(cimke);
            row.RelativeItem().Text(ertek ?? "");
        });

    private static void FelsorolasSor(ColumnDescriptor column, string cimke, string? ertek)
    {
        column.Item().PaddingTop(8).Text(cimke);
        column.Item().PaddingTop(3).Text(string.IsNullOrWhiteSpace(ertek) ? "-" : ertek.Trim());
    }

    private static void AlairasSor(ColumnDescriptor column, string cimke, byte[]? alairasKep = null, byte[]? belyegzoKep = null) =>
        column.Item().PaddingTop(30).Row(row =>
        {
            row.ConstantItem(250).AlignBottom().Text(cimke);
            row.ConstantItem(170).AlignBottom().Column(vonal =>
            {
                if (alairasKep != null)
                    vonal.Item().Height(40).AlignCenter().AlignBottom().Image(alairasKep).FitArea();
                vonal.Item().LineHorizontal(0.5f);
            });
            if (belyegzoKep != null)
                row.RelativeItem().AlignBottom().PaddingLeft(10).Height(55).AlignRight().Image(belyegzoKep).FitArea();
            else
                row.RelativeItem().AlignRight().AlignBottom().Text("P.H.");
        });

    private static void EredmenyOldal(ColumnDescriptor column, VillamNormaAdatok adatok)
    {
        FejezetCim(column.Item().Section("vvn-qualification"), "11. A villámvédelmi felülvizsgálat eredménye");
        Alcim(column, "vvn-qualification-1", "11.1. Villámvédelmi felülvizsgálat minősítése:");

        var minositesek = adatok.Minositesek
            ?? [adatok.MinositesMegfelel ? VillamNormaAdatok.MinositesMegfelelo : VillamNormaAdatok.MinositesNemMegfelelo];
        foreach (var lehetoseg in VillamNormaAdatok.MinositesLehetosegek)
            Jelolo(column.Item().PaddingTop(4), minositesek.Contains(lehetoseg), lehetoseg);
        if (!string.IsNullOrWhiteSpace(adatok.MinositesZaradek))
            column.Item().PaddingTop(6).Text(adatok.MinositesZaradek);

        var hibak = (adatok.Hibalistak ?? new())
            .SelectMany(lista => lista.Hibak ?? new())
            .Where(h => !string.IsNullOrWhiteSpace(h.Hiba) || !string.IsNullOrWhiteSpace(h.Intezkedes) || h.Hatarido.HasValue)
            .ToList();
        if (hibak.Count == 0)
        {
            column.Item().PaddingTop(10).Text("A villámvédelmi felülvizsgálat hiányosságot nem tárt fel.");
            return;
        }

        column.Item().PaddingTop(10).Text("A villámvédelmi felülvizsgálat a következő hiányosságokat tárta fel:");
        for (var i = 0; i < hibak.Count; i++)
        {
            var hiba = hibak[i];
            var sorszam = i + 1;
            column.Item().PaddingTop(8).ShowEntire().Column(blokk =>
            {
                blokk.Item().Text($"{sorszam}. hiányosság").SemiBold();
                if (!string.IsNullOrWhiteSpace(hiba.Hiba))
                    blokk.Item().PaddingTop(2).Text(hiba.Hiba);
                if (!string.IsNullOrWhiteSpace(hiba.Intezkedes))
                    blokk.Item().PaddingTop(2).Text($"Szükséges intézkedés: {hiba.Intezkedes}");
                if (hiba.Hatarido.HasValue)
                    blokk.Item().PaddingTop(2).Text($"A hiányosság megszüntetésének határideje (év/hónap/nap): {Datum(hiba.Hatarido)}");
                if (!string.IsNullOrWhiteSpace(hiba.Dokumentalas))
                    blokk.Item().PaddingTop(2).Text($"Hibajavítás dokumentálása: {hiba.Dokumentalas}");
            });
        }
    }

    private static void SzabvanyOldal(ColumnDescriptor column, VillamNormaAdatok adatok)
    {
        var tmmk = adatok.Dokumentaciok.FirstOrDefault(d => d.Megnevezes == VillamNormaAdatok.TmmkDokumentum);
        var elteres = adatok.Dokumentaciok.FirstOrDefault(d => d.Megnevezes == VillamNormaAdatok.ElteresiEngedelyDokumentum);
        var kivalasztott = (adatok.Szabvanyok ?? new()).Where(x => x.Kivalasztva).ToList();

        if (tmmk?.Datum is { } datum)
            column.Item().Text($"Tűzvédelmi Műszaki Megfelelőségi Kézikönyv (TMMK) létrehozásának, utolsó felülvizsgálatának dátuma: {Datum(datum)}");
        column.Item().PaddingTop(10).PaddingBottom(4).Text("Érvényben lévő villámvédelmi szabványok és rendeletek a létesítés időpontjában");
        column.Item().Row(row =>
        {
            row.Spacing(10);
            row.RelativeItem().Column(bal =>
            {
                foreach (var szabvany in kivalasztott.Where(x => x.IsSzabvany))
                    Jelolo(bal.Item(), true, SzabvanyNev(szabvany));
            });
            row.RelativeItem().Column(jobb =>
            {
                foreach (var jogszabaly in kivalasztott.Where(x => !x.IsSzabvany))
                    Jelolo(jobb.Item(), true, SzabvanyNev(jogszabaly));
                Jelolo(jobb.Item(), elteres?.RendelkezesreAll == true, Cimkezett("Eltérési engedély száma:", elteres?.Azonosito));
            });
        });

        column.Item().PaddingTop(12).Text("Villámvédelmi fokozat (LPS):");
        FokozatSor(column, adatok.LpsOsztaly);
        foreach (var jobbMint in new[] { VillamNormaAdatok.LpsJobbFemFelfogo, VillamNormaAdatok.LpsJobbAtfogoFem })
            Jelolo(column.Item(), adatok.LpsJobbMint == jobbMint, jobbMint);

        column.Item().PaddingTop(10).Text("Villámvédelmi potenciálkiegyenlítés (LPL)");
        FokozatSor(column, adatok.LplOsztaly);
        column.Item().Row(row =>
        {
            foreach (var jobbMint in VillamNormaAdatok.LplJobbLehetosegek)
                Jelolo(row.RelativeItem(), adatok.LplJobbMint == jobbMint, jobbMint);
        });

        FejezetCim(column.Item().Section("vvn-scope"), "3. Felülvizsgálat terjedelme");
        column.Item().PaddingTop(4).Row(row =>
        {
            Jelolo(row.RelativeItem(), adatok.VizsgalatTerjedelme is VillamNormaAdatok.TerjedelemKulso or VillamNormaAdatok.TerjedelemMindketto, "külső villámvédelem");
            Jelolo(row.RelativeItem(), adatok.VizsgalatTerjedelme is VillamNormaAdatok.TerjedelemBelso or VillamNormaAdatok.TerjedelemMindketto, "belső villámvédelem / túlfeszültség-védelem");
        });

        adatok.VizsgalatTipusNormalizalasa();
        FejezetCim(column.Item().Section("vvn-type"), "4. Felülvizsgálat típusa");
        column.Item().PaddingTop(4).Row(row =>
        {
            row.Spacing(10);
            row.RelativeItem().Column(bal =>
            {
                foreach (var tipus in new[] { VillamNormaAdatok.TipusReszleges, VillamNormaAdatok.TipusElso, VillamNormaAdatok.TipusRendkivuli })
                    Jelolo(bal.Item(), adatok.VizsgalatTipusa == tipus, char.ToLower(tipus[0]) + tipus[1..]);
            });
            row.RelativeItem().Column(jobb =>
            {
                foreach (var tipus in new[] { VillamNormaAdatok.TipusIdoszakosTeljes, VillamNormaAdatok.TipusIdoszakosSzemrevetelezes })
                    Jelolo(jobb.Item(), adatok.VizsgalatTipusa == tipus, char.ToLower(tipus[0]) + tipus[1..]);
            });
        });
    }

    private static void FelfogoOldalak(ColumnDescriptor column, VillamNormaFelfogo felfogo)
    {
        FejezetCim(column.Item().Section("vvn-external"), "5. Külső villámvédelmi rendszer (LPS) adatai");
        column.Item().Section("vvn-air-termination").PaddingTop(4).Text("5.1. Felfogórendszer elrendezése").Bold();

        Mezo(column, "Rajz megnevezése:", felfogo.RajzMegnevezes);
        Mezo(column, "Felfogórendszer (megnevezés):", felfogo.Megnevezes);

        var halo = VillamNormaFelfogo.Halomeretek.Select(x => (x, felfogo.Halomeret == x)).ToList();
        var egyebHalo = felfogo.Halomeret == VillamNormaFelfogo.Egyeb;
        JeloloSor(column, "Hálóméret:", halo);
        JeloloSor(column, "", [(Cimkezett("egyéb:", egyebHalo ? felfogo.HalomeretEgyeb : ""), egyebHalo)]);
        JeloloSor(column, "Gördülőgömb-sugár:", VillamNormaFelfogo.GombSugarak.Select(x => (x, felfogo.GombSugar == x)).ToList());
        Mezo(column, "Védőszög értéke (referenciaszint feletti magasság):", felfogo.Vedoszog);

        var anyagok = VillamNormaFelfogo.Anyagok.Select(x => (x, felfogo.Anyag == x)).ToList();
        var egyebAnyag = felfogo.Anyag == VillamNormaFelfogo.Egyeb;
        anyagok.Add((Cimkezett("egyéb:", egyebAnyag ? felfogo.AnyagEgyeb : ""), egyebAnyag));
        for (var i = 0; i < anyagok.Count; i += 2)
            JeloloSor(column, i == 0 ? "Anyaga:" : "", anyagok.GetRange(i, 2));

        var sorszam = 1;
        felfogo.RudakAtalakitasa();
        sorszam = 1;
        foreach (var rud in felfogo.Rudak!.Where(r => !r.Ures))
        {
            Mezo(column, $"{sorszam}. felfogórúd helye:", rud.Helye);
            Mezo(column, "Felfogórúd átmérője (mm):", rud.Atmero);
            column.Item().PaddingTop(3).Text("Felfogórúd: szélterhelésnek (gyártói előírásnak) megfelelő számú rögzítés (pl. betontalp, fali rögzítő vagy távtartó)");
            IgenNem(column, rud.RogzitesMegfelelo);
            sorszam++;
        }

        felfogo.TetofelepitmenyekAtalakitasa();
        sorszam = 1;
        foreach (var teto in felfogo.Tetofelepitmenyek!.Where(t => !t.Ures))
        {
            Mezo(column, $"{sorszam}. védendő tetőfelépítmény (méretek):", teto.Meretek);
            JeloloSor(column, "Tetőfelépítmény védett térben van:", [(Cimkezett("igen", teto.VedettTerben == true ? teto.Megjegyzes : ""), teto.VedettTerben == true)], teto.VedettTerben == null);
            JeloloSor(column, "", [(Cimkezett("nem", teto.VedettTerben == false ? teto.Megjegyzes : ""), teto.VedettTerben == false)], teto.VedettTerben == null);
            sorszam++;
        }

        column.Item().PaddingTop(8).Text("Felfogóvezető, összekötő vezető mérete:");
        var huzal = VillamNormaFelfogo.HuzalMeretek.Select(x => (x, felfogo.Huzal == x)).ToList();
        var egyebHuzal = felfogo.Huzal == VillamNormaFelfogo.Egyeb;
        huzal.Add((Cimkezett("Egyéb:", egyebHuzal ? felfogo.HuzalEgyeb : ""), egyebHuzal));
        JeloloSor(column, "Huzal Rd", huzal);

        column.Item().PageBreak();

        var sodrony = VillamNormaFelfogo.SodronyMeretek.Select(x => (x, felfogo.Sodrony == x)).ToList();
        var egyebSodrony = felfogo.Sodrony == VillamNormaFelfogo.Egyeb;
        sodrony.Add((Cimkezett("Egyéb:", egyebSodrony ? felfogo.SodronyEgyeb : ""), egyebSodrony));
        JeloloSor(column, "Sodrony", sodrony.GetRange(0, 3));
        JeloloSor(column, "", sodrony.GetRange(3, 2));

        column.Item().PaddingTop(3).Text("Szélterhelésnek (gyártói előírásnak) megfelelő számú rögzítés (pl. betontalp)");
        IgenNem(column, felfogo.VezetoRogzitesMegfelelo);
        Mezo(column, "Szükséges intézkedés:", felfogo.SzuksegesIntezkedes);
        Mezo(column, "Egyebek:", felfogo.Egyebek);
        column.Item().PaddingTop(10).Text("Összekötő elemek megfelelnek az MSZ EN 50164-1 (visszavonás napja 2015-03-16) vagy MSZ EN 62561-1 szabvány követelményeinek?");
        IgenNem(column, felfogo.OsszekotoElemekMegfelelnek);
    }

    private static void LevezetoOldal(ColumnDescriptor column, VillamNormaLevezeto levezeto)
    {
        column.Item().Section("vvn-down-conductor").Text("5.2. Levezetőrendszer elrendezése").Bold();
        Mezo(column, "Levezető elrendezés (megnevezés):", levezeto.Megnevezes);
        ValasztekSorok(column, "Anyaga:", VillamNormaLevezeto.Anyagok, levezeto.Anyag, levezeto.AnyagEgyeb, 2);

        column.Item().PaddingTop(6).Text("Levezető mérete:");
        ValasztekSorok(column, "Huzal Rd", VillamNormaLevezeto.HuzalMeretek, levezeto.Huzal, levezeto.HuzalEgyeb, 3);
        ValasztekSorok(column, "Szalag", VillamNormaLevezeto.SzalagMeretek, levezeto.Szalag, levezeto.SzalagEgyeb, 3);
        ValasztekSorok(column, "Sodrony", VillamNormaLevezeto.SodronyMeretek, levezeto.Sodrony, levezeto.SodronyEgyeb, 3);

        Mezo(column, "Levezetők száma (db):", levezeto.LevezetokSzama);
        Mezo(column, "Építmény kerülete (m):", levezeto.Kerulet);
        Mezo(column, "Átlagos levezető távolság a kerület mentén (m):", levezeto.AtlagosTavolsagErtek());
        Kerdes(column, "Az átlagos levezető távolság megfelel az LPS osztály szerinti követelménynek?", levezeto.TavolsagMegfelel);
        Mezo(column, "Megjegyzés:", levezeto.Megjegyzes);
        Kerdes(column, OsszekotoElemekKerdes, levezeto.OsszekotoElemekMegfelelnek);
        Mezo(column, "Vizsgáló összekötők száma (db):", levezeto.VizsgaloOsszekotokSzama);
        Kerdes(column, "Vizsgáló összekötők a terv szerint sorszámmal vannak ellátva, és a terv alapján beazonosíthatók?", levezeto.Sorszamozott);
        Kerdes(column, "A vizsgáló összekötőt a talajban lévő földelő rendszerrel összekötő, földelő összekötő rúd talaj feletti és alatti 30-30 cm szakasza tartós korrózióvédelemmel van ellátva?", levezeto.KorrozioVedett);

        column.Item().PaddingTop(4).Text("Földelő összekötő rúd talajba belépő szakaszának korrózióvédelme:");
        foreach (var vedelem in VillamNormaLevezeto.KorrozioVedelmek)
            JeloloSor(column, "", [(vedelem, levezeto.KorrozioVedelem.Contains(vedelem))]);
        JeloloSor(column, "", [(Cimkezett("egyéb:", levezeto.KorrozioEgyeb), !string.IsNullOrWhiteSpace(levezeto.KorrozioEgyeb))]);
    }

    private static void FoldeloOldalak(ColumnDescriptor column, VillamNormaFoldelo foldelo)
    {
        column.Item().Section("vvn-earthing").Text("5.3. Földelőrendszer").Bold();
        ValasztekSorok(column, "Anyaga:", VillamNormaFoldelo.Anyagok, foldelo.Anyag, foldelo.AnyagEgyeb, 1);

        JeloloSor(column, "Típus / Kialakítás:",
            [("„A” típus (függőleges)", foldelo.ATipus.Contains(VillamNormaFoldelo.ATipusFuggoleges))]);
        var elso = true;
        foreach (var tipus in VillamNormaFoldelo.BTipusok)
        {
            JeloloSor(column, elso ? "„B” típusú (vízszintes)" : "", [(tipus, foldelo.BTipus.Contains(tipus))]);
            elso = false;
        }
        Kerdes(column, "A betonalap-földelésről részleges villámvédelmi felülvizsgálat készült az elburkolás előtt?", foldelo.ReszlegesFelulvizsgalatKeszult);

        column.Item().PaddingTop(4).Text("Földelővezető mérete:");
        ValasztekSorok(column, "Huzal Rd", VillamNormaFoldelo.HuzalMeretek, foldelo.Huzal, foldelo.HuzalEgyeb, 2);
        ValasztekSorok(column, "Szalag", VillamNormaFoldelo.SzalagMeretek, foldelo.Szalag, foldelo.SzalagEgyeb, 3);
        ValasztekSorok(column, "Sodrony", VillamNormaFoldelo.SodronyMeretek, foldelo.Sodrony, foldelo.SodronyEgyeb, 2);
        Mezo(column, "Egyéb:", foldelo.VezetoEgyeb);

        var atmerok = VillamNormaFoldelo.SzondaAtmerok.Select(x => (x, foldelo.SzondaAtmero.Contains(x))).ToList();
        JeloloSor(column, "„A” típusú földelőszonda rúdjának átmérője", atmerok);
        Mezo(column, "Egyéb:", foldelo.SzondaAtmeroEgyeb);

        elso = true;
        foreach (var cel in VillamNormaFoldelo.EgyebCelok)
        {
            JeloloSor(column, elso ? "Egyéb célú földelés:" : "", [(cel, foldelo.EgyebCel.Contains(cel))]);
            elso = false;
        }
        JeloloSor(column, "", [(Cimkezett("Egyéb:", foldelo.EgyebCelLeiras), !string.IsNullOrWhiteSpace(foldelo.EgyebCelLeiras))]);

        column.Item().PageBreak();

        Kerdes(column, "A különböző célra létesült földelések egymással a szabvány követelményeinek megfelelően össze vannak kötve.", foldelo.FoldelesekOsszekotve);
        elso = true;
        foreach (var mod in VillamNormaFoldelo.OsszekotesModok)
        {
            JeloloSor(column, elso ? "Összekötés módja:" : "", [(mod, foldelo.OsszekotesModja.Contains(mod))]);
            elso = false;
        }
        Kerdes(column, "A föld alatti kötések tartós korrózióvédelemmel vannak ellátva:", foldelo.KotesekKorrozioVedettek);
        Kerdes(column, OsszekotoElemekKerdes, foldelo.OsszekotoElemekMegfelelnek);

        column.Item().PaddingTop(12).Section("vvn-separation").Text("5.4. „s” biztonsági távolság").Bold();
        Mezo(column, "Veszélyeztetési hely – megnevezés:", foldelo.VeszelyMegnevezes);
        Mezo(column, "Veszélyeztetési hely – hely:", foldelo.VeszelyHely);
        Mezo(column, "Biztonsági távolság, számított (cm):", foldelo.SzamitottTavolsag);
        Mezo(column, "Biztonsági távolság, tényleges (cm):", foldelo.TenylegesTavolsag);
        JeloloSor(column, "„s” távolság betartva:", [(Cimkezett("igen", foldelo.TavolsagBetartva == true ? foldelo.TavolsagMegjegyzes : ""), foldelo.TavolsagBetartva == true)], foldelo.TavolsagBetartva == null);
        JeloloSor(column, "", [(Cimkezett("nem", foldelo.TavolsagBetartva == false ? foldelo.TavolsagMegjegyzes : ""), foldelo.TavolsagBetartva == false)], foldelo.TavolsagBetartva == null);
        Mezo(column, "Szükséges intézkedés:", foldelo.SzuksegesIntezkedes);
        Mezo(column, "Egyéb:", foldelo.Egyeb);
    }

    private static void BecsatlakozoVezetekek(ColumnDescriptor column, VillamNormaBecsatlakozo adat, bool robbanasveszelyes)
    {
        column.Item().Section("vvn-pipes").Text("5.5. Építménybe becsatlakozó fémes (cső)vezetékek villámvédelmi potenciálkiegyenlítése").Bold();
        JeloloSor(column, "Becsatlakozó vízvezeték(ek):",
            [("van", adat.VizVan), (SinHely(adat.VizSinHely), adat.VizBekotve)]);
        JeloloSor(column, "Becsatlakozó gázvezeték(ek):",
            [("van", adat.GazVan), (SinHely(adat.GazSinHely), adat.GazBekotve)]);
        Mezo(column, "Egyéb vezetékek – megnevezés:", adat.EgyebMegnevezes);
        JeloloSor(column, "", [(SinHely(adat.EgyebSinHely), adat.EgyebBekotve)]);

        if (!robbanasveszelyes)
            return;

        IgenNemSor(column, "A csatlakozó vezeték villámvédelmi potenciálkiegyenlítése Ex zónában van?", adat.ExZonaban);
        Mezo(column, "Ex-zóna besorolása:", adat.ExZonaBesorolas);
        IgenNemSor(column, "Csővezeték villámvédelmi potenciálkiegyenlítéséhez használt csőbilincs gyújtószikramentes kivitelben készült", adat.CsobilincsSzikramentes);
        IgenNemSor(column, "Csatlakoztatott vezeték keresztmetszete ≥ 16 mm² Cu vagy ezzel egyenértékű", adat.KeresztmetszetMegfelelo);
        IgenNemSor(column, "Csővezeték villámvédelmi potenciálkiegyenlítése Ex-es összecsatoló / leválasztó szikraközzel", adat.SzikrakozBeepitve);
    }

    private static void EgyenpotencialHalozat(ColumnDescriptor column, VillamNormaEgyenpotencial adat)
    {
        const string csatlakoztatva = "Megfelelően csatlakoztatva a potenciálkiegyenlítő rendszerbe";

        column.Item().PaddingTop(10).Section("vvn-bonding").Text("5.6. Villámvédelmi célú egyenpotenciálra hozó hálózat kialakítása").Bold();
        IgenNemSor(column, "Nagy kiterjedésű fém állványzat van az építményben?", adat.AllvanyVan);
        IgenNemSor(column, csatlakoztatva, adat.AllvanyCsatlakoztatva);
        IgenNemSor(column, "Nagy kiterjedésű fém polcok vannak az építményben?", adat.PolcVan);
        IgenNemSor(column, csatlakoztatva, adat.PolcCsatlakoztatva);
        IgenNemSor(column, "Nagy kiterjedésű kábeltálcák vannak az építményben?", adat.KabeltalcaVan);
        IgenNemSor(column, csatlakoztatva, adat.KabeltalcaCsatlakoztatva);
    }

    private static void EroaramuVezetekek(ColumnDescriptor column, VillamNormaEroaramu adat)
    {
        column.Item().PaddingTop(10).Section("vvn-power").Text("5.7. Erősáramú becsatlakozó vezetékek villámvédelmi potenciálkiegyenlítése").Bold();
        JeloloSor(column, "Hálózat típusa:", VillamNormaEroaramu.HalozatTipusok.Select(x => (x, adat.HalozatTipus == x)).ToList());
        JeloloSor(column, "1. típusú villámáram-levezető beépítve:", [("igen", adat.Beepitve == true), ("nem", adat.Beepitve == false)], adat.Beepitve == null);
        Mezo(column, "Gyártó:", adat.Gyarto);
        Mezo(column, "Gyártmány jelölés:", adat.GyartmanyJeloles);
        Mezo(column, "Beépítési hely:", adat.BeepitesiHely);
        Kerdes(column, "Villámáram-levezetőképesség (10/350 μs) megfelelő a beépítés helyén?", adat.LevezetokepessegMegfelelo);
        Mezo(column, "A fázis- és földelésoldali csatlakozó vezeték hossza összesen (m):", adat.VezetekHossz);
        Kerdes(column, "Villámáram-levezető fázis- és földelésoldali csatlakozó vezetékének hossza megfelelő (max. 1 m)?", adat.VezetekHosszMegfelelo);
        Kerdes(column, "Villámáram-levezető üzemképes a látható állapotkijelzés alapján?", adat.Uzemkepes);
        Kerdes(column, "Az előtét-biztosító megfelelően van kiválasztva és beépítve a túlfeszültség-védelmi készülék előtt:", adat.ElotetMegfelelo);
        Kerdes(column, "Az előtét-biztosító működőképes állapotban van és nincs kioldott állapotban:", adat.ElotetMukodokepes);
        Mezo(column, "Előtét-biztosító típusa / névleges árama:", adat.ElotetTipus);
        Mezo(column, "Megjegyzés:", adat.Megjegyzes);
    }

    private static void IgenNemSor(ColumnDescriptor column, string kerdes, bool? ertek) =>
        column.Item().PaddingTop(2).Row(row =>
        {
            row.RelativeItem().PaddingTop(3).Text(kerdes);
            Jelolo(row.ConstantItem(55), ertek == true, "igen", ertek == null);
            Jelolo(row.ConstantItem(55), ertek == false, "nem", ertek == null);
        });

    private static void GyengearamuBlokk(ColumnDescriptor column, string cim, string nevCimke, VillamNormaGyengearamu adat, bool robbanasveszelyes)
    {
        // "Nem" esetén a korábban beírt adatok nem kerülhetnek a jegyzőkönyvbe.
        if (!adat.Van)
            adat = new VillamNormaGyengearamu();

        column.Item().PaddingTop(8).ShowEntire().Column(blokk =>
        {
            blokk.Item().Row(row =>
            {
                row.Spacing(8);
                row.ConstantItem(170).PaddingTop(3).Text(cim).Bold();
                Jelolo(row.ConstantItem(45), adat.Van, "igen");
                Jelolo(row.ConstantItem(45), !adat.Van, "nem");
                row.RelativeItem().PaddingTop(3).Text(string.IsNullOrWhiteSpace(adat.Nev) ? "" : $"{nevCimke} {adat.Nev}");
            });
            JeloloSor(blokk, "1. típusú villámáram-levezető (D1 kategória) beépítve:", [("igen", adat.Beepitve == true), ("nem", adat.Beepitve == false)], adat.Beepitve == null);
            Mezo(blokk, "Gyártó:", adat.Gyarto);
            Mezo(blokk, "Gyártmány jelölés:", adat.GyartmanyJeloles);
            Mezo(blokk, "Beépítési hely:", adat.BeepitesiHely);

            blokk.Item().PaddingTop(3).Text("Villámáram-levezetőképesség (10/350 μs) a beépítés helyén (kA/ér):");
            var kepessegek = VillamNormaGyengearamu.Levezetokepessegek.Select(x => (x, adat.Levezetokepesseg == x)).ToList();
            var egyeb = adat.Levezetokepesseg == VillamNormaFelfogo.Egyeb;
            kepessegek.Add((egyeb && !string.IsNullOrWhiteSpace(adat.LevezetokepessegEgyeb) ? $"{adat.LevezetokepessegEgyeb} kA" : "egyéb", egyeb));
            JeloloSor(blokk, "", kepessegek);

            Kerdes(blokk, "Becsatlakozó vezeték, védett és nem védett oldali vezetékeinek térben elhatárolt nyomvonalvezetése megfelelő:", adat.NyomvonalMegfelelo);
            Kerdes(blokk, "Villámáram-levezető üzemképes (látható kijelzés vagy műszerrel ellenőrizve):", adat.Uzemkepes);
            Mezo(blokk, "Megjegyzés:", adat.Megjegyzes);

            if (!robbanasveszelyes)
                return;

            Kerdes(blokk, "A túlfeszültség-védelmi készülékek beépítésénél különleges követelmények jelenléte:", adat.KulonlegesKovetelmenyVan);
            Mezo(blokk, "Különleges követelmény (pl. Ex (i), vagy Ex (d)):", adat.KulonlegesKovetelmeny);
            Kerdes(blokk, "Különleges követelmény figyelembe vétele a beépítésnél megtörtént:", adat.KulonlegesFigyelembeVeve);
            Mezo(blokk, "Megjegyzés:", adat.KulonlegesMegjegyzes);
        });
    }

    private static void DokumentacioFelulvizsgalat(ColumnDescriptor column, VillamNormaDokFelulvizsgalat adat, bool robbanasveszelyes)
    {
        FejezetCim(column.Item().Section("vvn-docreview"), "6. Műszaki dokumentáció felülvizsgálata");
        IgenNemSor(column, "Teljes és megfelel a létesítéskori szabványoknak", adat.Megfelel);
        if (robbanasveszelyes)
            IgenNemSor(column, "Teljes és megfelel az Ex-es szabványoknak, szabályoknak és rendeleteknek", adat.ExMegfelel);
        Mezo(column, "Hiányosság(ok):", adat.Hianyossagok);

        column.Item().PaddingTop(10).Section("vvn-checklist").Text("6.1. Ellenőrző lista villámvédelmi kockázatelemzési jegyzőkönyv bemenő adatainak ellenőrzéséhez (tervezett és jelenlegi állapot összehasonlítása):").Bold();
        column.Item().PaddingTop(3).Text("Bemenő adatok változása:").Bold();
        Kerdes(column, "Megváltozott az építmény mérete/geometriája (pl. új tetőfelépítmény, melléképület, stb.)?", adat.MeretValtozott);
        Kerdes(column, "Változott az építmény rendeltetése, tűzveszélyességi osztályba sorolása, kockázati osztálya (Lf)?", adat.RendeltetesValtozott);
        Kerdes(column, "Változott az építmény fajlagos tűzterhelése, tető éghetősége (MJ/m², rf)?", adat.TuzterhelesValtozott);
        Kerdes(column, "A villámvédelmi kockázatelemzésnél választott elhelyezkedési tényező (CD) megfelel a mostani állapotoknak (pl. fák vagy objektumok figyelembe vétele csökkentő tényezőként)?", adat.ElhelyezkedesiTenyezoMegfelel);
        Kerdes(column, "Változott az egyes övezetekben tartózkodó személyek száma?", adat.SzemelyekSzamaValtozott);

        column.Item().PageBreak();
        Kerdes(column, "Változott az az időtartam, amíg a személyek az adott övezetben tartózkodnak?", adat.IdotartamValtozott);
        Kerdes(column, "Változott a csatlakozóvezetékek (nyomvonalak) száma, típusa?", adat.VezetekekValtoztak);
        Mezo(column, "Egyéb:", adat.Egyeb);

        column.Item().PaddingTop(10).Text("Védelmi intézkedések:").Bold();
        Kerdes(column, "A villámvédelmi kockázatelemzésben meghatározott védelmi intézkedések megvalósultak és rendeltetésszerű használatra alkalmas állapotban vannak?", adat.IntezkedesekMegvalosultak);
        Kerdes(column, "Figyelembe lettek véve a 28/2011 (IX.6.) vagy a 54/2014. (XII. 5.) BM rendelet 11/12. mellékletében meghatározott minimum követelmények a villámvédelmi fokozatra (LPS) és a koordinált túlfeszültség-védelem fokozatra vonatkozóan (LPMS/SPM) az építmény rendeltetésétől függően?", adat.MinimumKovetelmenyek);
        Kerdes(column, "Amennyiben a villámvédelmi kockázatelemzés védelmi intézkedései között az automatikus tűzoltó- és/vagy tűzjelző berendezés szerepel, akkor a berendezést koordinált túlfeszültség-védelemmel kell védeni és a tűzoltók vonulási ideje kevesebb kell legyen, mint 10 perc. Az automatikus tűzoltó- és/vagy tűzjelző berendezés ezen követelményeknek megfelel?", adat.TuzjelzoMegfelel);
        Kerdes(column, "Érintési- és lépésfeszültséggel kapcsolatos védelmi intézkedések megvalósultak az épület körül minden olyan levezető 3 m-es környezetében, ahol emberek nagyobb csoportosulására lehet számítani?", adat.ErintesiVedelemMegvalosult);
        Kerdes(column, "Koordinált túlfeszültség-védelem kiépítése a kockázatelemzésben/tervben szereplő LPL villámvédelmi szintnek megfelel?", adat.LplSzintMegfelel);
        column.Item().PaddingTop(8).Text(text =>
        {
            text.Span("A fenti adatokban történt változás(ok) esetén kiegészítő védelmi intézkedések lehetnek szükséges(ek) annak érdekében, hogy az építmény védett legyen. ");
            text.Span("A változások hatásainak és az esetlegesen szükséges kiegészítő védelmi intézkedések meghatározásához tervezői felülvizsgálatra van szükség.").Bold();
        });
    }

    private static void SzemrevetelezesOldalak(ColumnDescriptor column, VillamNormaSzemrevetelezes adat, bool robbanasveszelyes)
    {
        FejezetCim(column.Item().Section("vvn-visual"), "7. Felülvizsgálat szemrevételezéssel");
        EllenorzesSor(column, "A külső villámvédelem rendeltetésszerű használatra megfelelő állapotban van", adat.KulsoAllapot, true);
        column.Item().PaddingTop(8).PaddingLeft(280).Text("Rendben van").Bold();
        Alcim(column, "vvn-visual-1", "7.1. Minden levezető és rendszerelem rögzítése");
        EllenorzesSor(column, "", adat.Rogzites);
        Alcim(column, "vvn-visual-2", "7.2. Felfogórendszer kiépítése és állapota");
        EllenorzesSor(column, "", adat.Felfogo);
        Alcim(column, "vvn-visual-3", "7.3. Levezetőrendszer kiépítése és állapota");
        EllenorzesSor(column, "", adat.Levezeto);
        Alcim(column, "vvn-visual-4", "7.4. Földelőrendszer");
        EllenorzesSor(column, "– minden földelő csatlakozás", adat.FoldeloCsatlakozas);
        EllenorzesSor(column, "– a korrózió által különösen veszélyeztetett részek (földbe belépő vezetők, betonból kilépő vezetők tartós korrózióvédelme)", adat.Korrozio);
        PontozottSorok(column, "Korrózió által erőteljesen sérült/cserélendő elemek:", adat.SerultElemek);
        EllenorzesSor(column, "Belső villámvédelem rendeltetésszerű használatra megfelelő állapotban van", adat.BelsoAllapot, true);

        column.Item().PageBreak();

        Alcim(column, "vvn-visual-5", "7.5. Minden villámáram-levezető (1. típusú SPD) és túlfeszültség-korlátozó (2 és/vagy 3. típusú SPD) beépítése megfelelő");
        EllenorzesSor(column, "– az energetikai hálózatban", adat.SpdEnergetikai);
        EllenorzesSor(column, "– az informatikai hálózatban", adat.SpdInformatikai);
        foreach (var egyebSpd in new[] { adat.SpdEgyeb1, adat.SpdEgyeb2 })
        {
            if (!string.IsNullOrWhiteSpace(egyebSpd.Megnevezes) || egyebSpd.Valasz.HasValue)
                EllenorzesSor(column, $"– {(string.IsNullOrWhiteSpace(egyebSpd.Megnevezes) ? "egyéb hálózatban" : egyebSpd.Megnevezes)}", egyebSpd);
        }
        Alcim(column, "vvn-visual-6", "7.6. Villámáram-levezető (1. típusú SPD) vagy túlfeszültség-korlátozó (2 és/vagy 3. típusú SPD) sérülése vagy meghibásodása");
        EllenorzesSor(column, "", adat.SpdSerules);
        PontozottSorok(column, "Sérült SPD megnevezése/beépítés helye:", adat.SerultSpdk);
        Alcim(column, "vvn-visual-7", "7.7. Villámáram-levezető (1. típusú SPD) vagy túlfeszültség-korlátozó (2 és/vagy 3. típusú SPD) előtét olvadóbiztosító betétje hiányzik vagy kioldott");
        EllenorzesSor(column, "", adat.ElotetHiba);
        PontozottSorok(column, "Érintett SPD megnevezése/beépítés helye:", adat.ErintettSpdk);

        if (robbanasveszelyes)
        {
            Alcim(column, "vvn-visual-8", "7.8. A túlfeszültség-védelmi készülékek, illetve a tokozatok az előírt Ex-es védelmi módnak megfelelnek");
            EllenorzesSor(column, "", adat.ExVedelem);
            PontozottSorok(column, "Tapasztalt hiányosság(ok):", adat.ExHianyossagok);
        }

        column.Item().PageBreak();
        const string hianyossag = "Tapasztalt hiányosság(ok):";
        KiegyenlitesSor(column, "vvn-visual-9", "7.9. A létesítés/utolsó felülvizsgálat óta kialakított új vagy módosított becsatlakozó vezetékek villámvédelmi potenciálkiegyenlítése megfelelő", adat.UjVezetekekKiegyenlitese, hianyossag);
        KiegyenlitesSor(column, "vvn-visual-10", "7.10. Az építmény fő földelősínjének kialakítása megfelelő", adat.FoFoldelosin, hianyossag);
        KiegyenlitesSor(column, "vvn-visual-11", "7.11. Az építmény fő földelősínjének és a kiegészítő potenciálkiegyenlítő sínek összekötő vezetőjének keresztmetszete (min. 16 mm² Cu) megfelelő", adat.SinKeresztmetszet, hianyossag);
        KiegyenlitesSor(column, "vvn-visual-12", "7.12. Az építményben kialakított potenciálkiegyenlítési intézkedések megfelelőek", adat.Potencialkiegyenlites, hianyossag);

        column.Item().PageBreak();
        KiegyenlitesSor(column, "vvn-visual-13", "7.13. Az „s” biztonsági távolság a külső villámvédelem és a belső rendszerek között megfelelő", adat.BiztonsagiTavolsag, hianyossag);
        KiegyenlitesSor(column, "vvn-visual-14", "7.14. Változtatások az építményben, amelyek további védelmi intézkedéseket igényelnek?", adat.Valtoztatasok, "Változtatások/Javasolt védelmi intézkedések:");
        if (robbanasveszelyes)
            KiegyenlitesSor(column, "vvn-visual-15", "7.15. Az Ex-es védelmi módok és beépítési szabályok a külső villámvédelem kialakításánál, a túlfeszültség-védelmi készülékek beépítésénél és a potenciálkiegyenlítés kialakításánál figyelembe lettek véve.", adat.ExBeepitesiSzabalyok, "Megjegyzés:");
    }

    private static void KiegyenlitesSor(ColumnDescriptor column, string szakasz, string cim, VillamNormaEllenorzes adat, string megjegyzesCimke) =>
        column.Item().PaddingTop(10).ShowEntire().Column(blokk =>
        {
            Alcim(blokk, szakasz, cim);
            IgenNem(blokk, adat.Valasz);
            if (!string.IsNullOrWhiteSpace(adat.Megjegyzes))
                blokk.Item().PaddingTop(3).Text($"{megjegyzesCimke} {adat.Megjegyzes}");
        });

    private static void MeresekOldal(ColumnDescriptor column, VillamNormaAdatok adatok)
    {
        FejezetCim(column.Item().Section("vvn-measurements"), "8. Mérések");

        var muszerek = (adatok.Muszerek ?? new()).Where(m => !string.IsNullOrWhiteSpace(m.Tipus)).Select(m =>
        {
            var reszletek = new List<string>();
            if (!string.IsNullOrWhiteSpace(m.GyariSzam)) reszletek.Add($"gy.sz.: {m.GyariSzam}");
            if (!string.IsNullOrWhiteSpace(m.Kalibralas)) reszletek.Add($"kalibrálás: {m.Kalibralas}");
            return reszletek.Count == 0 ? m.Tipus : $"{m.Tipus} ({string.Join(", ", reszletek)})";
        });
        Mezo(column, "Mérőműszer adatai:", string.Join("\n", muszerek));
        Mezo(column, "Időjárási körülmények:", adatok.FoldelesMeresIdojarasa);

        column.Item().PaddingTop(8).Text("Mérési módszer:").Bold();
        Mezo(column, "Folytonosságmérés:", adatok.FolytonossagMeresModszere);
        Mezo(column, "Egyedi földelési ellenállás mérése:", adatok.FoldelesMeresModszere);
        Mezo(column, "Eredő földelési ellenállás mérése:", adatok.EredoFoldelesModszere);

        column.Item().PaddingTop(8).Text("A rejtetten (elburkoltan) vezetett külső villámvédelmi elemek villamos folytonosságának ellenőrzésére a javasolt vizsgálóáram legyen ≥ 10 A. A mért ellenállás esetében az irányérték ≤ 0,2 Ω, az MSZ EN 62305-3:2011 szerint.");
        column.Item().PaddingTop(8).Row(row =>
        {
            row.RelativeItem();
            row.ConstantItem(110).Text("Rendben van").Bold();
            row.ConstantItem(120);
        });

        var folytonossag = adatok.Folytonossag ?? new();
        foreach (var sor in new[] { folytonossag.Felfogo, folytonossag.Levezeto, folytonossag.Foldelo, folytonossag.Potencialkiegyenlito }.Where(s => s != null).SelectMany(s => s))
            sor.RendbenPotlasa();
        FolytonossagBlokk(column, "vvn-cont-1", "8.1. Felfogórendszer folytonossága", folytonossag.Felfogo);
        FolytonossagBlokk(column, "vvn-cont-2", "8.2. Levezetőrendszer folytonossága", folytonossag.Levezeto);
        FolytonossagBlokk(column, "vvn-cont-3", "8.3. Földelőrendszer folytonossága", folytonossag.Foldelo);
        FolytonossagBlokk(column, "vvn-cont-4", "8.4. Potenciálkiegyenlítő vezeték folytonossága", folytonossag.Potencialkiegyenlito);

        column.Item().PageBreak();
        SzerkezetFolytonossag(column, folytonossag);
        BontasiHelyekTablazat(column, "vvn-cont-6", "8.6. Földelőrendszer folytonosságának mérése két egymás melletti bontható mérési hely között",
            "Folytonosság mérése két egymás melletti bontható mérési hely között, nyitott bontókapcsok mellett, a földelő vezetékek villamos folytonosságának ellenőrzése céljából",
            folytonossag.FoldeloBontasVan, folytonossag.FoldeloPontok);
        BontasiHelyekTablazat(column, "vvn-cont-7", "8.7. Felfogó-, levezetőrendszer folytonosságának mérése két egymás melletti bontható mérési hely között",
            "Folytonosság mérése két egymás melletti mérési hely között, nyitott bontókapcsok mellett, a levezetők és felfogóvezetők villamos folytonosságának ellenőrzése céljából",
            folytonossag.FelfogoBontasVan, folytonossag.FelfogoPontok);

                    column.Item().PageBreak();
                    FoldelesVizsgalatOldal(column, adatok.FoldelesVizsgalat ?? new());
                }

                private static void FoldelesVizsgalatOldal(ColumnDescriptor column, VillamNormaFoldelesVizsgalat adat)
                {
                    Alcim(column, "vvn-soil", "8.8. Talaj adatai a mérés elvégzésekor");
                    var fajtak = VillamNormaFoldelesVizsgalat.TalajFajtaLehetosegek.Select(x => (x, adat.TalajFajtak.Contains(x))).ToList();
                    JeloloSor(column, "Talaj fajtája:", fajtak.GetRange(0, 3));
                    JeloloSor(column, "", fajtak.GetRange(3, 3));
                    JeloloSor(column, "Talaj állapota:",
                        VillamNormaFoldelesVizsgalat.TalajAllapotLehetosegek.Select(x => (x, adat.TalajAllapotok.Contains(x))).ToList());

                    Alcim(column, "vvn-rods", "8.9. Egyedi földelők szétterjedési ellenállásának mérése");
                    column.Item().PaddingTop(4).ShowEntire().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(70);
                            for (var i = 0; i < 9; i++)
                                columns.RelativeColumn();
                        });
                        table.Cell().ColumnSpan(10).Element(Cella).Column(fejlec =>
                        {
                            Jelolo(fejlec.Item(), adat.EgyediMeres, "Egyedi földelők szétterjedési ellenállásának mérése nyitott vizsgáló összekötő kapcsok mellett");
                            Jelolo(fejlec.Item(), adat.EredoMeres, "Eredő földelési ellenállás mérése nem bontható mérési helyek esetén");
                        });

                        foreach (var helyek in VillamNormaFoldelesVizsgalat.MeresiHelyCsoportok)
                        {
                            table.Cell().Element(Cella).Text("Bontható mérési hely");
                            foreach (var hely in helyek)
                                table.Cell().Element(Cella).Text(hely);
                            table.Cell().Element(Cella).Text("Érték Ω");
                            foreach (var hely in helyek)
                            {
                                var ertek = adat.EgyediErtekek.GetValueOrDefault(hely);
                                table.Cell().Element(Cella).Text(string.IsNullOrWhiteSpace(ertek) ? "-" : ertek);
                            }
                        }
                    });

                    FejezetCim(column.Item().Section("vvn-total-resistance"), "9. Földelőrendszer eredő földelési ellenállása zárt/nem bontható vizsgáló összekötő kapcsok mellett");
                    column.Item().PaddingTop(3).Text("Mérés típusa:");
                    EredoSor(column, "földelőrendszer leválasztva a fő földelő kapocsról:", adat.Levalasztva, adat.LevalasztvaErtek);
                    EredoSor(column, "földelőrendszer nincs leválasztva a fő földelő kapocsról:", adat.NincsLevalasztva, adat.NincsLevalasztvaErtek);

                    FejezetCim(column.Item().Section("vvn-earth-visual"), "10. Földelőrendszer szemrevételezése");
                    IgenNemSor(column, "A földelőszonda szemrevételezéses vizsgálata feltárással:", adat.Feltaras);
                    if (adat.Feltaras == true)
                    {
                        Mezo(column, "Feltárás helye:", adat.FeltarasHelye);
                        Mezo(column, "Földelőrendszer állapota:", adat.FoldeloAllapota);
                    }
                }

                private static void EredoSor(ColumnDescriptor column, string szoveg, bool jelolt, string ertek) =>
                    column.Item().PaddingTop(2).PaddingLeft(30).Row(row =>
                    {
                        Jelolo(row.RelativeItem(), jelolt, szoveg);
                        row.ConstantItem(80).PaddingTop(3).AlignRight()
                            .Text(!jelolt || string.IsNullOrWhiteSpace(ertek) ? "-" : $"{ertek} Ω");
                    });

    private static IContainer Cella(IContainer container) =>
        container.Border(0.5f).Padding(3);

    private static void SzerkezetFolytonossag(ColumnDescriptor column, VillamNormaFolytonossag adat)
    {
        Alcim(column, "vvn-cont-5", "8.5. Nagy kiterjedésű fémes szerkezetek folytonosságának mérése");
        (string Cim, string Ertek)[] elemek =
            [("Csővezeték(ek)", adat.Csovezetek), ("Fém állvány", adat.FemAllvany), ("Fém polc", adat.FemPolc), ("Kábeltálca", adat.Kabeltalca)];

        column.Item().PaddingTop(4).ShowEntire().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var _ in elemek)
                    columns.RelativeColumn();
            });
            table.Cell().ColumnSpan((uint)elemek.Length).Element(Cella)
                .Text("Nagy kiterjedésű fémes szerkezetek folytonosságának ellenőrzése méréssel, a fő földelősín és a szabadon lévő fém részek között:").SemiBold();
            foreach (var elem in elemek)
                table.Cell().Element(Cella).Text(elem.Cim);
            foreach (var elem in elemek)
                table.Cell().Element(Cella).AlignRight().Text(string.IsNullOrWhiteSpace(elem.Ertek) ? "-" : $"{elem.Ertek} Ω");
        });
    }

    private static void BontasiHelyekTablazat(ColumnDescriptor column, string szakasz, string cim, string leiras, bool vanBontas, Dictionary<string, string>? ertekek)
    {
        column.Item().PaddingTop(10).Section(szakasz).Text(cim).Bold();
        if (!vanBontas)
        {
            column.Item().PaddingTop(3).Text("Nincs bontható kötés a rendszerben.");
            return;
        }

        ertekek ??= new();
        column.Item().PaddingTop(4).ShowEntire().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(70);
                for (var i = 0; i < 9; i++)
                    columns.RelativeColumn();
            });
            table.Cell().ColumnSpan(10).Element(Cella).Text(leiras).SemiBold();

            for (var csoport = 0; csoport < VillamNormaFolytonossag.MeresiHelyCsoportok.Length; csoport++)
            {
                var helyek = VillamNormaFolytonossag.MeresiHelyCsoportok[csoport];
                // Az első sorpár mindig látszik, a további csak akkor, ha van benne érték.
                if (csoport > 0 && helyek.All(h => string.IsNullOrWhiteSpace(ertekek.GetValueOrDefault(h))))
                    continue;

                table.Cell().Element(Cella).Text("Bontható mérési hely");
                foreach (var hely in helyek)
                    table.Cell().Element(Cella).Text(hely);
                table.Cell().Element(Cella).Text("Érték Ω");
                foreach (var hely in helyek)
                {
                    var ertek = ertekek.GetValueOrDefault(hely);
                    table.Cell().Element(Cella).Text(string.IsNullOrWhiteSpace(ertek) ? "-" : ertek);
                }
            }
        });

    }

    private static void FolytonossagBlokk(ColumnDescriptor column, string szakasz, string cim, List<VillamNormaFolytonossagSor>? sorok)
    {
        Alcim(column, szakasz, cim);
        foreach (var sor in (sorok ?? new()).Where(s => !string.IsNullOrWhiteSpace(s.Megnevezes) || !string.IsNullOrWhiteSpace(s.Ellenallas) || s.Rendben.HasValue))
        {
            column.Item().PaddingTop(2).ShowEntire().Row(row =>
            {
                row.RelativeItem().PaddingTop(3).PaddingRight(6).Text(Cimkezett("Megnevezés:", sor.Megnevezes));
                Jelolo(row.ConstantItem(55), sor.Rendben == true, "igen", sor.Rendben == null);
                Jelolo(row.ConstantItem(55), sor.Rendben == false, "nem", sor.Rendben == null);
                row.ConstantItem(120).PaddingTop(3).Text(string.IsNullOrWhiteSpace(sor.Ellenallas) ? "" : $"Ellenállás: {sor.Ellenallas} Ω");
            });
        }
    }

    private static void Alcim(ColumnDescriptor column, string szakasz, string cim) =>
        column.Item().PaddingTop(8).Section(szakasz).Text(cim).Bold();

    private static void EllenorzesSor(ColumnDescriptor column, string cim, VillamNormaEllenorzes adat, bool kiemelt = false) =>
        column.Item().PaddingTop(2).ShowEntire().Row(row =>
        {
            var szoveg = row.RelativeItem().PaddingTop(3).PaddingRight(6).Text(cim);
            if (kiemelt)
                szoveg.Bold();
            Jelolo(row.ConstantItem(50), adat.Valasz == true, "igen", adat.Valasz == null);
            Jelolo(row.ConstantItem(160), adat.Valasz == false, Cimkezett("nem", adat.Megjegyzes), adat.Valasz == null);
        });

    private static void PontozottSorok(ColumnDescriptor column, string cim, string ertek)
    {
        var sorok = (ertek ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (sorok.Length == 0)
            return;

        column.Item().PaddingTop(3).Row(row =>
        {
            row.ConstantItem(230).Text(cim);
            row.RelativeItem().Column(lista =>
            {
                foreach (var sor in sorok)
                    lista.Item().PaddingTop(2).Text(sor);
            });
        });
    }

    private const string OsszekotoElemekKerdes = "Összekötő elemek megfelelnek az MSZ EN 50164-1 (visszavonás napja 2015-03-16) vagy MSZ EN 62561-1 szabvány követelményeinek?";

    private static void Kerdes(ColumnDescriptor column, string kerdes, bool? valasz)
    {
        column.Item().PaddingTop(4).Text(kerdes);
        IgenNem(column, valasz);
    }

    private static void ValasztekSorok(ColumnDescriptor column, string cimke, string[] lehetosegek, string ertek, string egyebSzoveg, int soronkent)
    {
        var elemek = lehetosegek.Select(x => (x, ertek == x)).ToList();
        var egyeb = ertek == VillamNormaFelfogo.Egyeb;
        elemek.Add((Cimkezett("egyéb:", egyeb ? egyebSzoveg : ""), egyeb));
        while (elemek.Count % soronkent != 0)
            elemek.Add(("", false));

        for (var i = 0; i < elemek.Count; i += soronkent)
            JeloloSor(column, i == 0 ? cimke : "", elemek.GetRange(i, soronkent));
    }

    private static string Cimkezett(string cimke, string? ertek) =>
        string.IsNullOrWhiteSpace(ertek) ? cimke.TrimEnd(':') : $"{cimke} {ertek}";

    private static string SinHely(string? hely) =>
        string.IsNullOrWhiteSpace(hely) ? "bekötve" : $"bekötve, fő/kieg. pot. kiegy. sín helye: {hely}";

    private static void Mezo(ColumnDescriptor column, string cimke, string? ertek)
    {
        if (string.IsNullOrWhiteSpace(ertek)) return;
        column.Item().PaddingTop(3).Row(row =>
        {
            row.ConstantItem(170).Text(cimke);
            row.RelativeItem().Text(ertek);
        });
    }

    private static void JeloloSor(ColumnDescriptor column, string cimke, List<(string Szoveg, bool Jelolt)> elemek, bool athuzva = false) =>
        column.Item().Row(row =>
        {
            row.ConstantItem(170).PaddingTop(3).Text(cimke);
            row.RelativeItem().Row(sor =>
            {
                sor.Spacing(8);
                foreach (var elem in elemek)
                {
                    var cella = sor.RelativeItem();
                    if (elem.Szoveg.Length > 0)
                        Jelolo(cella, elem.Jelolt, elem.Szoveg, athuzva);
                }
            });
        });

    private static void IgenNem(ColumnDescriptor column, bool? ertek) =>
        column.Item().AlignRight().Row(row =>
        {
            Jelolo(row.ConstantItem(55), ertek == true, "igen", ertek == null);
            Jelolo(row.ConstantItem(55), ertek == false, "nem", ertek == null);
        });

    private static string SzabvanyNev(VillamNormaSzabvany szabvany) =>
        string.IsNullOrWhiteSpace(szabvany.Jel) ? szabvany.Cim : szabvany.Jel;

    private static void FokozatSor(ColumnDescriptor column, string osztaly) =>
        column.Item().Row(row =>
        {
            foreach (var fokozat in new[] { "I", "II", "III", "IV" })
                Jelolo(row.ConstantItem(55), osztaly == fokozat, $"{fokozat}.");
        });

    private static void Jelolo(IContainer container, bool jelolt, string szoveg, bool athuzva = false) =>
        container.PaddingTop(3).Row(row =>
        {
            var doboz = row.ConstantItem(11).PaddingTop(1).Height(10).Border(0.8f);
            if (jelolt)
                doboz.AlignCenter().AlignMiddle().Text("X").FontSize(7).Bold().LineHeight(1);
            else if (athuzva)
                doboz.AlignMiddle().LineHorizontal(0.8f);
            row.RelativeItem().PaddingLeft(5).Text(szoveg);
        });

    private static void EpitmenySor(ColumnDescriptor column, string cim, string? ertek) =>
        AdatSor(column, cim + ":", ertek);

    private static void DokumentumSor(ColumnDescriptor column, VillamNormaDokumentum dokumentum, VillamNormaAdatok adatok)
    {
        column.Item().PaddingTop(6).ShowEntire().Column(item =>
        {
            Jelolo(item.Item(), dokumentum.RendelkezesreAll, dokumentum.Megnevezes);

            if (dokumentum.Megnevezes == VillamNormaAdatok.TmmkTartalomDokumentum)
                return;

            var keszitette = dokumentum.Megnevezes == VillamNormaAdatok.KiviteliTervDokumentum && string.IsNullOrWhiteSpace(dokumentum.Keszitette) && dokumentum.RendelkezesreAll
                ? adatok.TervezoNev
                : dokumentum.Keszitette;
            var sorszamKeszitette = string.Join(" / ", new[] { dokumentum.Azonosito, keszitette }.Where(s => !string.IsNullOrWhiteSpace(s)));
            var reszek = new List<string>();
            if (dokumentum.Datum.HasValue)
                reszek.Add($"A dokumentáció kiállításának időpontja: {Datum(dokumentum.Datum)}");
            if (sorszamKeszitette.Length > 0)
                reszek.Add($"Sorszáma/készítette: {sorszamKeszitette}");
            if (reszek.Count > 0)
                item.Item().PaddingLeft(16).Text(string.Join("   ", reszek));
        });
    }

    private static void FejezetCim(IContainer container, string cim) =>
        container.PaddingTop(10).PaddingBottom(3).BorderBottom(1).BorderColor(Colors.Grey.Darken1).Text(cim).Bold().FontSize(11);

    private static void AdatSor(ColumnDescriptor column, string cim, string? ertek)
    {
        if (string.IsNullOrWhiteSpace(ertek)) return;
        column.Item().PaddingTop(2).Row(row =>
        {
            row.RelativeItem(1).Text(cim).SemiBold();
            row.RelativeItem(2).Text(ertek);
        });
    }

    private static string Datum(DateTime? datum) => datum?.ToString("yyyy.MM.dd.") ?? "";
}
