using System.Text.Json;
using BiztvillCRM.Data;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace BiztvillCRM.Services;

public sealed record MeresVerzioOsszefoglalo(long Id, int Verzioszam, DateTime Letrehozva, string LetrehozoId);
public sealed record MeresVerzioReszlet(MeresVerzioOsszefoglalo Adatok, MeresPillanatkep Pillanatkep);

/// <summary>Csak olvasható, cégre szűrt verziólekérdezés; a hívó ellenőrzi a mérések moduljogosultságát.</summary>
public sealed class MeresVerzioOlvaso(IDbContextFactory<CrmDbContext> contextFactory, ITenantService tenant)
{
    public async Task<IReadOnlyList<MeresVerzioOsszefoglalo>> ListaAsync(int meresId, CancellationToken cancellationToken = default)
    {
        if (meresId <= 0) throw new ArgumentOutOfRangeException(nameof(meresId));
        var cegIds = await JogosultCegekAsync();
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await SzurtVerziok(context, meresId, cegIds)
            .OrderByDescending(v => v.Verzioszam)
            .Select(v => new MeresVerzioOsszefoglalo(v.Id, v.Verzioszam, v.Letrehozva, v.LetrehozoId))
            .ToListAsync(cancellationToken);
    }

    public async Task<MeresVerzioReszlet?> BetoltAsync(int meresId, long verzioId, CancellationToken cancellationToken = default)
    {
        if (meresId <= 0) throw new ArgumentOutOfRangeException(nameof(meresId));
        if (verzioId <= 0) throw new ArgumentOutOfRangeException(nameof(verzioId));
        var cegIds = await JogosultCegekAsync();
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var verzio = await SzurtVerziok(context, meresId, cegIds)
            .Where(v => v.Id == verzioId)
            .Select(v => new { v.Id, v.Verzioszam, v.Letrehozva, v.LetrehozoId, v.PillanatkepJson })
            .SingleOrDefaultAsync(cancellationToken);
        if (verzio is null) return null;

        MeresPillanatkep? snapshot;
        try { snapshot = JsonSerializer.Deserialize<MeresPillanatkep>(verzio.PillanatkepJson); }
        catch (JsonException ex) { throw new InvalidDataException("A tárolt mérési verzió adatai érvénytelenek.", ex); }
        if (snapshot is null || snapshot.FormatumVerzio != 1 || snapshot.Meres is null || snapshot.Meres.Id != meresId || snapshot.Mellekletek is null || snapshot.Fajlok is null ||
            snapshot.Mellekletek.Any(m => m is null || m.MeresId != meresId) ||
            snapshot.Fajlok.Any(f => f is null || string.IsNullOrWhiteSpace(f.EredetiUtvonal) || f.Tartalom is null) ||
            (snapshot.KiadottPdf is not null && !MeresVerzioRogzito.ElfogadhatoPdfFejlecEsMeret(snapshot.KiadottPdf)))
            throw new InvalidDataException("A tárolt mérési verzió hiányos vagy nem támogatott formátumú.");
        return new MeresVerzioReszlet(new MeresVerzioOsszefoglalo(verzio.Id, verzio.Verzioszam, verzio.Letrehozva, verzio.LetrehozoId), snapshot);
    }

    private async Task<List<int>?> JogosultCegekAsync()
    {
        if (string.IsNullOrWhiteSpace(tenant.GetCurrentUserId()) || tenant.IsInRole(FelhasznaloSzerepkor.Ai))
            throw new UnauthorizedAccessException("A mérési verziók megtekintéséhez jogosult felhasználó szükséges.");
        return tenant.IsInRole(FelhasznaloSzerepkor.Admin) ? null : await tenant.GetElerhhetoCegIdsAsync();
    }

    private static IQueryable<MeresVerzio> SzurtVerziok(CrmDbContext context, int meresId, List<int>? cegIds)
    {
        var query = context.MeresVerziok.AsNoTracking().Where(v => v.MeresId == meresId);
        if (cegIds is not null)
            query = query.Where(v => cegIds.Contains(v.CegId) && v.Meres != null && v.Meres.Ugyfel != null && cegIds.Contains(v.Meres.Ugyfel.CegId));
        return query;
    }
}
