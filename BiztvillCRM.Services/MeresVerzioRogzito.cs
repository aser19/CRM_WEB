using System.Data;
using BiztvillCRM.Data;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BiztvillCRM.Services;

/// <summary>
/// Lezárt mérés állapotának és a hívó által átadott kiállított PDF-nek rögzítése.
/// A hívó felel a felhasználó jogosultságáért, a PDF azonosságáért, a fájltár
/// egyidejű módosításainak kizárásáért és a tranzakció véglegesítéséért.
/// </summary>
public sealed class MeresVerzioRogzito(MeresPillanatkepOsszeallito osszeallito, MeresVerzioTarolo tarolo)
{
    public const int MaxPdfMeret = 20 * 1024 * 1024;

    public static bool ElfogadhatoPdfFejlecEsMeret(byte[] bytes) => bytes.Length is >= 5 and <= MaxPdfMeret &&
        bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8);

    public async Task<MeresVerzio> RogzitAsync(CrmDbContext db, int meresId, int cegId, string userId,
        byte[]? kiadottPdf = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (meresId <= 0 || cegId <= 0) throw new ArgumentOutOfRangeException(nameof(meresId));
        if (string.IsNullOrWhiteSpace(userId) || userId.Length > 450) throw new ArgumentException("Érvényes felhasználó szükséges.", nameof(userId));
        if (kiadottPdf is not null && !ElfogadhatoPdfFejlecEsMeret(kiadottPdf)) throw new ArgumentException("A PDF fejléce hibás vagy a fájl 20 MB-nál nagyobb.", nameof(kiadottPdf));
        if (!db.Database.IsSqlServer()) throw new NotSupportedException("A verziórögzítés SQL Server adatbázist igényel.");
        if (db.Database.CurrentTransaction?.GetDbTransaction().IsolationLevel != IsolationLevel.Serializable)
            throw new InvalidOperationException("A verziórögzítéshez Serializable tranzakció szükséges.");
        if (db.ChangeTracker.HasChanges()) throw new InvalidOperationException("A függő változásokat a verziórögzítés előtt menteni kell.");

        var kapcsolatok = await db.Database.SqlQuery<int>($"""
            SELECT u.[CegId] AS [Value] FROM [dbo].[Meresek] AS m WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [dbo].[Ugyfelek] AS u WITH (HOLDLOCK) ON u.[Id] = m.[UgyfelId]
            WHERE m.[Id] = {meresId}
            """).ToListAsync(cancellationToken);
        if (kapcsolatok.Count != 1 || kapcsolatok[0] != cegId)
            throw new InvalidOperationException("A mérés nem található a megadott cégnél.");

        var meres = await db.Meresek.AsNoTracking().Include(m => m.Tagek)
            .SingleAsync(m => m.Id == meresId, cancellationToken);
        if (meres.MeresStatusz != MeresStatusz.Elvegezve)
            throw new InvalidOperationException("Csak elvégzett mérés rögzíthető lezárt verzióként.");
        if (await db.MellekletJegyzokonyvek.AnyAsync(m => m.MellekletMeresId == meresId, cancellationToken))
            throw new InvalidOperationException("A melléklet-mérést a főmérés részeként kell rögzíteni.");

        var mellekletek = await db.MellekletJegyzokonyvek.AsNoTracking()
            .Include(m => m.MellekletMeres).ThenInclude(m => m!.Tagek)
            .Where(m => m.MeresId == meresId).ToListAsync(cancellationToken);
        if (mellekletek.Any(m => m.MellekletMeresId.HasValue &&
            (m.MellekletMeres is null || m.MellekletMeres.UgyfelId != meres.UgyfelId || m.MellekletMeres.TelephelyId != meres.TelephelyId)))
            throw new InvalidOperationException("A melléklet-mérés hiányzik vagy más ügyfélhez, telephelyhez tartozik.");
        var gyerekIds = mellekletek.Where(m => m.MellekletMeresId.HasValue).Select(m => m.MellekletMeresId!.Value).ToList();
        if (gyerekIds.Contains(meresId) || gyerekIds.Distinct().Count() != gyerekIds.Count ||
            await db.MellekletJegyzokonyvek.AnyAsync(m => gyerekIds.Contains(m.MeresId) ||
                (m.MeresId != meresId && m.MellekletMeresId.HasValue && gyerekIds.Contains(m.MellekletMeresId.Value)), cancellationToken))
            throw new InvalidOperationException("A mellékletek kapcsolatai nem archiválhatók egyértelműen.");

        var snapshot = await osszeallito.OsszeallitAsync(meres, mellekletek);
        snapshot = snapshot with { KiadottPdf = kiadottPdf?.ToArray() };
        return await tarolo.HozzafuzAsync(db, snapshot, cegId, userId, cancellationToken);
    }
}
