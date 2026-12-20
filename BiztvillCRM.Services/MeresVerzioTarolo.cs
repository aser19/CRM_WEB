using System.Data;
using System.Text.Json;
using BiztvillCRM.Data;
using BiztvillCRM.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BiztvillCRM.Services;

/// <summary>
/// Már összeállított adatmásolat hozzáfűzése a hívó tranzakciójához. Ez nem a lezárási
/// folyamat: a hívó felel a jogosultságért, a konzisztens forrásállapotért, a fájlok és
/// a kiállított dokumentumok megőrzéséért, valamint a tranzakció véglegesítéséért.
/// </summary>
public sealed class MeresVerzioTarolo
{
    public async Task<MeresVerzio> HozzafuzAsync(
        CrmDbContext context, MeresPillanatkep pillanatkep, int cegId, string letrehozoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(pillanatkep);
        ArgumentNullException.ThrowIfNull(pillanatkep.Meres);
        if (pillanatkep.FormatumVerzio != 1 || pillanatkep.Meres.Id <= 0 || pillanatkep.Meres.UgyfelId <= 0 || cegId <= 0)
            throw new ArgumentException("Érvénytelen mérési pillanatkép vagy cégazonosító.");
        if (string.IsNullOrWhiteSpace(letrehozoId) || letrehozoId.Length > 450)
            throw new ArgumentException("Érvényes létrehozó-azonosító szükséges.", nameof(letrehozoId));
        if (context.Database.CurrentTransaction?.GetDbTransaction().IsolationLevel != IsolationLevel.Serializable)
            throw new InvalidOperationException("A verzió hozzáfűzéséhez aktív Serializable tranzakció szükséges.");
        if (!context.Database.IsSqlServer())
            throw new NotSupportedException("A verziótároló SQL Server adatbázist igényel.");
        if (context.ChangeTracker.HasChanges())
            throw new InvalidOperationException("A verzió mentése előtt a tranzakció függő változásait menteni kell.");

        var meresId = pillanatkep.Meres.Id;
        var ugyfelId = pillanatkep.Meres.UgyfelId;
        var tulajdonosok = await context.Database.SqlQuery<int>($"""
            SELECT u.[CegId] AS [Value]
            FROM [dbo].[Meresek] AS m WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [dbo].[Ugyfelek] AS u WITH (HOLDLOCK) ON u.[Id] = m.[UgyfelId]
            WHERE m.[Id] = {meresId} AND m.[UgyfelId] = {ugyfelId}
            """).ToListAsync(cancellationToken);
        if (tulajdonosok.Count != 1 || tulajdonosok[0] != cegId)
            throw new InvalidOperationException("A mérés nem található a megadott ügyfélnél és cégnél.");

        var utolso = await context.MeresVerziok
            .Where(v => v.MeresId == meresId)
            .Select(v => (int?)v.Verzioszam)
            .MaxAsync(cancellationToken) ?? 0;
        var verzio = new MeresVerzio
        {
            MeresId = meresId,
            CegId = cegId,
            Verzioszam = checked(utolso + 1),
            Letrehozva = DateTime.UtcNow,
            LetrehozoId = letrehozoId,
            PillanatkepJson = JsonSerializer.Serialize(pillanatkep)
        };
        context.MeresVerziok.Add(verzio);
        await context.SaveChangesAsync(cancellationToken);
        return verzio;
    }
}
