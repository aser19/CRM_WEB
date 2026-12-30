using System.Text.Json;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Services;

public sealed record MeresPillanatkepAdat(
    int Id, DateTime Letrehozva, DateTime? Modositva, int UgyfelId, int TelephelyId, int? HelyisegId,
    int? KibocsatoCegId, int MeresTipusId, DateTime Datum, DateTime? KovetkezoDatum,
    string? Eredmeny, MeresStatusz MeresStatusz, string? Megjegyzes, string? JegyzokonyvAdatokJson,
    string? VillamNemNormaAdatokJson, bool Aktiv, string? KulsoJegyzokonyvPaths,
    IReadOnlyList<MeresPillanatkepTag> Tagek, string? VillamNormaAdatokJson = null);

public sealed record MeresPillanatkepTag(int Id, string Nev, string Szin);

public sealed record MellekletPillanatkepAdat(
    int Id, DateTime Letrehozva, DateTime? Modositva, int MeresId, string Tipus, string Szam,
    string Statusz, string? AdatokJson, int? MellekletMeresId, MeresPillanatkepAdat? MellekletMeres);

public sealed record MeresPillanatkepFajl(string EredetiUtvonal, byte[] Tartalom);

public sealed record MeresPillanatkep(
    int FormatumVerzio, MeresPillanatkepAdat Meres,
    IReadOnlyList<MellekletPillanatkepAdat> Mellekletek, IReadOnlyList<MeresPillanatkepFajl> Fajlok,
    byte[]? KiadottPdf = null);

/// <summary>
/// Előkészítő adatmásolat; önmagában nem verzióarchívum. A hívónak biztosítania kell
/// az összes kapcsolat betöltését, az írásokkal összehangolt konzisztens állapotot,
/// a kiállított dokumentumok megőrzését és a másolat tartós, írásvédett tárolását.
/// </summary>
public sealed class MeresPillanatkepOsszeallito(IFileStorageService fileStorage)
{
    public async Task<MeresPillanatkep> OsszeallitAsync(Meres meres, IReadOnlyCollection<MellekletJegyzokonyv> mellekletek)
    {
        ArgumentNullException.ThrowIfNull(meres);
        ArgumentNullException.ThrowIfNull(mellekletek);
        if (meres.Id <= 0) throw new ArgumentException("A mérésnek mentett azonosítóval kell rendelkeznie.", nameof(meres));
        if (mellekletek.Any(m => m.MeresId != meres.Id))
            throw new InvalidOperationException("A melléklet nem a megadott méréshez tartozik.");
        if (mellekletek.Any(m => m.MellekletMeresId.HasValue && m.MellekletMeres?.Id != m.MellekletMeresId))
            throw new InvalidOperationException("Egy belső melléklet mérése nem található vagy nem lett betöltve.");

        var meresek = new[] { meres }.Concat(mellekletek.Where(m => m.MellekletMeres is not null).Select(m => m.MellekletMeres!));
        var utvonalak = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in meresek)
        {
            foreach (var path in KulsoUtvonalak(m.KulsoJegyzokonyvPaths)) utvonalak.Add(EllenorizUtvonal(path));
            foreach (var path in FenykepUtvonalak(m.VillamNemNormaAdatokJson)) utvonalak.Add(EllenorizUtvonal(path));
        }

        var fajlok = new List<MeresPillanatkepFajl>();
        foreach (var path in utvonalak.OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            var tartalom = await fileStorage.GetFileBytesAsync(path);
            if (tartalom is null) throw new InvalidOperationException($"A pillanatkép nem készíthető el: a melléklet nem olvasható: {path}");
            fajlok.Add(new MeresPillanatkepFajl(path, tartalom.ToArray()));
        }

        return new MeresPillanatkep(1, Masol(meres), mellekletek.OrderBy(m => m.Id).Select(m =>
            new MellekletPillanatkepAdat(m.Id, m.Letrehozva, m.Modositva, m.MeresId, m.Tipus, m.Szam,
                m.Statusz, m.AdatokJson, m.MellekletMeresId, m.MellekletMeres is null ? null : Masol(m.MellekletMeres))).ToArray(), fajlok);
    }

    private static MeresPillanatkepAdat Masol(Meres m) => new(
        m.Id, m.Letrehozva, m.Modositva, m.UgyfelId, m.TelephelyId, m.HelyisegId, m.KibocsatoCegId,
        m.MeresTipusId, m.Datum, m.KovetkezoDatum, m.Eredmeny, m.MeresStatusz, m.Megjegyzes,
        m.JegyzokonyvAdatokJson, m.VillamNemNormaAdatokJson, m.Aktiv, m.KulsoJegyzokonyvPaths,
        m.Tagek.OrderBy(t => t.Id).Select(t => new MeresPillanatkepTag(t.Id, t.Nev, t.Szin)).ToArray(),
        m.VillamNormaAdatokJson);

    private static IEnumerable<string> KulsoUtvonalak(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? throw new JsonException("A fájllista nem lehet null."); }
        catch (JsonException ex) { throw new InvalidOperationException("A külső jegyzőkönyvek fájllistája érvénytelen.", ex); }
    }

    private static IEnumerable<string> FenykepUtvonalak(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("Érvénytelen jegyzőkönyvadat.");
            var prop = doc.RootElement.EnumerateObject().Where(p => string.Equals(p.Name, "FenykepPaths", StringComparison.OrdinalIgnoreCase)).ToList();
            if (prop.Count > 1) throw new JsonException("Ismétlődő fényképlista.");
            return prop.Count == 0 ? [] : JsonSerializer.Deserialize<List<string>>(prop[0].Value.GetRawText()) ?? throw new JsonException("A fényképlista nem lehet null.");
        }
        catch (JsonException ex) { throw new InvalidOperationException("A villámvédelmi jegyzőkönyv fényképlistája érvénytelen.", ex); }
    }

    private static string EllenorizUtvonal(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path) || path.Split(['\\', '/']).Any(p => p is "" or "." or "..") || path.Contains(':'))
            throw new InvalidOperationException("A jegyzőkönyvhöz érvénytelen fájlútvonal tartozik.");
        return path;
    }
}
