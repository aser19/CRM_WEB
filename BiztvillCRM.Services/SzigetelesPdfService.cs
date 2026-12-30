using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BiztvillCRM.Services;

/// <summary>
/// A "VILLAMOS BERENDEZÉS SZIGETELÉSI ELLENÁLLÁS MÉRÉSI JEGYZŐKÖNYV" (SZI) melléklet PDF generálása.
/// </summary>
public class SzigetelesPdfService : ISzigetelesPdfService
{
    private readonly IMeresService _meresService;
    private readonly ITenantService _tenantService;
    private readonly ICegService _cegService;
    private readonly IFelulvizsgaloService _felulvizsgaloService;
    private readonly IFileStorageService _fileStorageService;
    private byte[]? _cegBelyegzoKep;
    private byte[]? _felulvizsgaloAlairasKep;

    public SzigetelesPdfService(IMeresService meresService, ITenantService tenantService, ICegService cegService,
        IFelulvizsgaloService felulvizsgaloService, IFileStorageService fileStorageService)
    {
        _meresService = meresService;
        _tenantService = tenantService;
        _cegService = cegService;
        _felulvizsgaloService = felulvizsgaloService;
        _fileStorageService = fileStorageService;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GeneralasAsync(int meresId, JegyzokonyvAdatok adatok)
    {
        Meres? meres = null;
        if (meresId > 0)
        {
            meres = await _meresService.GetByIdAsync(meresId);
        }

        adatok ??= new JegyzokonyvAdatok();

        var munkaszam = !string.IsNullOrWhiteSpace(adatok.Munkaszam)
            ? adatok.Munkaszam
            : $"SZI-{meresId:D6}/{DateTime.Now:yyyy}";
        var keltDatum = meres?.Datum ?? DateTime.Today;
        var sziSorok = adatok.SziSorok ?? new List<SzigetelesSor>();

        var jogosultsagIgazolas = "";
        try
        {
            var belyegzoCegId = adatok.CegId > 0 ? adatok.CegId : _tenantService.GetCurrentCegId();
            var ceg = await _cegService.GetByIdAsync(belyegzoCegId);
            if (!string.IsNullOrWhiteSpace(ceg?.BelyegzoPath))
            {
                _cegBelyegzoKep = await _fileStorageService.GetFileBytesAsync(ceg.BelyegzoPath);
            }
        }
        catch { /* nincs tenant kontextus vagy nincs bélyegző */ }

        if (!string.IsNullOrWhiteSpace(adatok.FelulvizsgaloNev))
        {
            try
            {
                var felulvizsgalok = await _felulvizsgaloService.GetAllAsync();
                var felulvizsgalo = felulvizsgalok.FirstOrDefault(f => f.Nev == adatok.FelulvizsgaloNev);
                if (!string.IsNullOrWhiteSpace(felulvizsgalo?.AlairasPath))
                {
                    _felulvizsgaloAlairasKep = await _fileStorageService.GetFileBytesAsync(felulvizsgalo.AlairasPath);
                }
                if (felulvizsgalo?.Kepzesek != null && felulvizsgalo.Kepzesek.Any())
                {
                    jogosultsagIgazolas = string.Join(", ", felulvizsgalo.Kepzesek
                        .Select(k => k.BizonyitvanySzam)
                        .Where(b => !string.IsNullOrWhiteSpace(b)));
                }
            }
            catch { /* nincs aláírás / képzés */ }
        }
        if (string.IsNullOrWhiteSpace(jogosultsagIgazolas))
        {
            jogosultsagIgazolas = adatok.FelulvizsgaloBizonyitvany ?? "";
        }

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.2f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Arial"));

                page.Content().Element(c => Tartalom(c, adatok, sziSorok, munkaszam, keltDatum, jogosultsagIgazolas));
            });
        }).GeneratePdf();
    }

    private void Tartalom(IContainer container, JegyzokonyvAdatok adatok, List<SzigetelesSor> sziSorok,
        string munkaszam, DateTime keltDatum, string jogosultsagIgazolas)
    {
        container.AlignTop().Border(1).BorderColor(Colors.Black).Column(col =>
        {
            // === CÍM BLOKK ===
            col.Item().BorderBottom(1).BorderColor(Colors.Black).Padding(4).Column(c =>
            {
                var idoszakos = !string.IsNullOrWhiteSpace(adatok.AvkJelentesTipusa)
                    && adatok.AvkJelentesTipusa.Contains("Időszakos", StringComparison.OrdinalIgnoreCase);

                if (idoszakos)
                {
                    c.Item().AlignCenter().Text("KISFESZÜLTSÉGŰ ENERGETIKAI BERENDEZÉS").Bold().FontSize(12);
                    c.Item().AlignCenter().Text("VILLAMOS BIZTONSÁGI FELÜLVIZSGÁLATA").Bold().FontSize(12);
                }
                else
                {
                    c.Item().AlignCenter().Text("VILLAMOS BERENDEZÉS ELSŐ ELLENŐRZÉSÉNEK JELENTÉSE").Bold().FontSize(12);
                }
            });

            col.Item().BorderBottom(1).BorderColor(Colors.Black).Background(Colors.Grey.Lighten3).Padding(4)
                .AlignCenter().Text("VILLAMOS BERENDEZÉS SZIGETELÉSI ELLENÁLLÁS MÉRÉSI JEGYZŐKÖNYV").Bold().FontSize(10);

            // === FEJLÉC ADATOK ===
            col.Item().BorderBottom(1).BorderColor(Colors.Black).Row(row =>
            {
                row.RelativeItem(1.3f).BorderRight(1).BorderColor(Colors.Black).Padding(4).Column(c =>
                {
                    c.Item().Text(text =>
                    {
                        text.Span("Mérés helye: ").SemiBold();
                        text.Span(adatok.VizsgalatHelye ?? "");
                    });
                    c.Item().PaddingTop(2).Text(text =>
                    {
                        text.Span("Vizsgált berendezés: ").SemiBold();
                        text.Span(adatok.VizsgaltBerendezes ?? "");
                    });
                    c.Item().PaddingTop(2).Text(text =>
                    {
                        text.Span("Mérés időtartama: ").SemiBold();
                        text.Span(adatok.VizsgalatIdotartama ?? "");
                    });
                });
                row.RelativeItem(1).BorderRight(1).BorderColor(Colors.Black).Padding(4).Column(c =>
                {
                    c.Item().Text("Mérést végezte:").SemiBold();
                    c.Item().PaddingTop(2).Text(text =>
                    {
                        text.Span("Név: ").SemiBold();
                        text.Span(adatok.FelulvizsgaloNev ?? "");
                    });
                    c.Item().Text(text =>
                    {
                        text.Span("Vizsgabizonyítvány száma: ").SemiBold();
                        text.Span(jogosultsagIgazolas);
                    });
                });
                row.RelativeItem(1.2f).Padding(4).Column(c =>
                {
                    c.Item().Text("Mérésnél alkalmazott műszer adatai:").SemiBold();
                    var muszer = adatok.Muszerek?.FirstOrDefault(m => !string.IsNullOrWhiteSpace(m.Tipus));
                    var tipus = muszer?.Tipus ?? adatok.Muszer1Tipus ?? "";
                    var gyariSzam = muszer?.GyariSzam ?? adatok.Muszer1GyariSzam ?? "";
                    var kalibralas = muszer?.Kalibralas ?? adatok.Muszer1Kalibralas ?? "";
                    c.Item().PaddingTop(2).Text($"Típus: {tipus}");
                    c.Item().Text($"Gyári szám: {gyariSzam}");
                    c.Item().Text($"Kalibrálási adatok: {kalibralas}");
                });
            });

            // === SZIGETELÉSI MÉRÉSI TÁBLÁZAT ===
            col.Item().Padding(3).Text("Mért érték: MΩ; alatta korrigált érték: MΩ·km (a megjelenítés kerekített). A minősítés a nem kerekített érték alapján történik.").FontSize(7);
            col.Item().Element(c => SziTablazat(c, sziSorok));
            foreach (var sor in sziSorok)
            {
                var hiba = SzigetelesErtekeles.Kiertekel(sor).Hiba;
                if (hiba != null)
                    col.Item().PaddingHorizontal(3).Text($"{sor.Sorsz}. sor: {hiba}").FontSize(7);
            }

            // === LÁBLÉC: KELT / MUNKASZÁM / FELELŐS FELÜLVIZSGÁLÓ ===
            col.Item().Row(row =>
            {
                row.RelativeItem(1).BorderRight(1).BorderColor(Colors.Black).Padding(4).Text(text =>
                {
                    text.Span("Kelt: ").SemiBold();
                    text.Span(keltDatum.ToString("yyyy.MM.dd."));
                });
                row.RelativeItem(1).BorderRight(1).BorderColor(Colors.Black).Padding(4).Text(text =>
                {
                    text.Span("Munkaszám: ").SemiBold();
                    text.Span(munkaszam);
                });
                row.RelativeItem(1.5f).Padding(4).Row(innerRow =>
                {
                    innerRow.RelativeItem().Column(c =>
                    {
                        if (_cegBelyegzoKep is { Length: > 0 })
                        {
                            c.Item().AlignCenter().Height(28).Image(_cegBelyegzoKep).FitArea();
                        }
                        else
                        {
                            c.Item().AlignCenter().PaddingBottom(4).Text("……………………………………..");
                        }
                        c.Item().AlignCenter().Text("cégszerű aláírás").FontSize(8);
                    });
                    innerRow.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Felelős felülvizsgáló:").SemiBold();
                        c.Item().PaddingTop(2).Text(adatok.FelulvizsgaloNev ?? "");
                        if (_felulvizsgaloAlairasKep is { Length: > 0 })
                        {
                            c.Item().PaddingTop(2).AlignCenter().Height(28).Image(_felulvizsgaloAlairasKep).FitArea();
                        }
                    });
                });
            });
        });
    }

    private void SziTablazat(IContainer container, List<SzigetelesSor> sorok)
    {
        container.PaddingTop(2).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(30);  // Sorszám
                columns.RelativeColumn(2);   // Megnevezés
                columns.RelativeColumn(1.4f);// Helye
                columns.RelativeColumn(1f);  // Jele
                columns.ConstantColumn(45);  // Unévl
                columns.ConstantColumn(45);  // Uvizsg
                columns.ConstantColumn(40);  // Kábelhossz
                columns.ConstantColumn(40);  // Kábelhőmérséklet
                columns.RelativeColumn(0.6f); // L1-N / L1-L2
                columns.RelativeColumn(0.6f); // L2-N / L1-L3
                columns.RelativeColumn(0.6f); // L3-N / L2-L3
                columns.RelativeColumn(0.6f); // PE-L1 / L1,2,3-N
                columns.RelativeColumn(0.6f); // PE-L2 / PE-L1,2,3,N (1/2)
                columns.RelativeColumn(0.6f); // PE-L3 / PE-L1,2,3,N (2/2)
                columns.RelativeColumn(0.6f); // PE-N / PE-L1,2,3
                columns.ConstantColumn(55);  // Minősítés
            });

            table.Header(header =>
            {
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Sor-\nszám");
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Megnevezés");
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Helye");
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Jele");
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Unévl\n[V]");
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Uvizsg\n[V]");
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Hossz\n[m]").FontSize(7);
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Hőm.\n[°C]").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("L1-N").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("L2-N").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("L3-N").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("PE-L1").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("PE-L2").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("PE-L3").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("PE-N").FontSize(7);
                header.Cell().RowSpan(2).Element(HeaderCellStyle).Text("Minősítés");

                header.Cell().Element(HeaderCellStyle).Text("L1-L2").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("L1-L3").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("L2-L3").FontSize(7);
                header.Cell().Element(HeaderCellStyle).Text("L1,2,3-N").FontSize(6.5f);
                header.Cell().ColumnSpan(2).Element(HeaderCellStyle).Text("PE-L1,2,3,N").FontSize(6.5f);
                header.Cell().Element(HeaderCellStyle).Text("PE-L1,2,3").FontSize(6.5f);
            });

            for (int i = 0; i < sorok.Count; i++)
            {
                var sor = sorok[i];
                var ertekeles = SzigetelesErtekeles.Kiertekel(sor);
                bool alt = i % 2 == 1;
                IContainer BodyCellStyleAlt(IContainer c) => BodyCellStyle(c, alt);
                string MeresiErtek(string nev, string eredeti)
                {
                    var korrigalt = ertekeles.Ertekek.FirstOrDefault(e => e.Nev == nev);
                    if (korrigalt?.Korrigalt is not decimal ertek) return Ures(eredeti);
                    return $"{Ures(eredeti)}\n{(korrigalt.AlsoHatar ? ">" : "")}{ertek.ToString("G8", System.Globalization.CultureInfo.GetCultureInfo("hu-HU"))}";
                }
                var kabelAdatok = sor.KabelFeszultseg != null && sor.KabelKeresztmetszet.HasValue && sor.KabelErekSzama.HasValue
                    ? $"\n{sor.KabelFeszultseg} kV; {sor.KabelKeresztmetszet} mm²; {sor.KabelErekSzama} ér"
                    : "";
                var minosites = ertekeles.Minosites;
                if (ertekeles.Hatarertek.HasValue)
                    minosites += $"\nhatár: {SzigetelesErtekeles.Formaz(ertekeles.Hatarertek.Value)}";
                if (ertekeles.HomersekletTenyezo.HasValue)
                    minosites += $"\nn: {SzigetelesErtekeles.Formaz(ertekeles.HomersekletTenyezo.Value)}";

                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).AlignCenter().Text(sor.Sorsz.ToString());
                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).Text(sor.Megnevezes + kabelAdatok);
                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).Text(sor.Helye);
                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).Text(sor.Jele);
                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).AlignCenter().Text(sor.UNevl);
                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).AlignCenter().Text(sor.UVizsg);
                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).AlignCenter().Text(sor.KabelHosszMeter.HasValue ? SzigetelesErtekeles.Formaz(sor.KabelHosszMeter.Value) : "-");
                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).AlignCenter().Text(sor.KabelHomerseklet.HasValue ? SzigetelesErtekeles.Formaz(sor.KabelHomerseklet.Value) : "-");
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("L1-N", sor.L1N)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("L2-N", sor.L2N)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("L3-N", sor.L3N)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("PE-L1", sor.PeL1)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("PE-L2", sor.PeL2)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("PE-L3", sor.PeL3)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("PE-N", sor.PeN)).FontSize(6);
                table.Cell().RowSpan(2).Element(BodyCellStyleAlt).AlignCenter().Text(minosites).FontSize(6);

                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("L1-L2", sor.L1L2)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("L1-L3", sor.L1L3)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("L2-L3", sor.L2L3)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("L1,2,3-N", sor.L123N)).FontSize(6);
                table.Cell().ColumnSpan(2).Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("PE-L1,2,3,N", sor.PeL123N)).FontSize(6);
                table.Cell().Element(BodyCellStyleAlt).AlignCenter().Text(MeresiErtek("PE-L1,2,3", sor.PeL123)).FontSize(6);
            }
        });

        static string Ures(string v) => string.IsNullOrWhiteSpace(v) ? "-" : v;

        static IContainer HeaderCellStyle(IContainer c) =>
            c.Background(Colors.Grey.Lighten3).Border(0.5f).BorderColor(Colors.Black).Padding(3).AlignMiddle().AlignCenter();

        static IContainer BodyCellStyle(IContainer c, bool alternate) =>
            c.Background(alternate ? Colors.Grey.Lighten4 : Colors.White)
             .Border(0.5f).BorderColor(Colors.Black).Padding(3).AlignMiddle();
    }
}
