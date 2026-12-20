using System.Data;
using BiztvillCRM.Data;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace BiztvillCRM.Services;

public class MellekletJegyzokonyvService(
    IDbContextFactory<CrmDbContext> contextFactory,
    ITenantService tenantService,
    MeresVerzioRogzito verzioRogzito) : IMellekletJegyzokonyvService
{
    private async Task RogzitFoMerestHaLezartAsync(CrmDbContext context, int meresId)
    {
        var meres = await context.Meresek.AsNoTracking().SingleOrDefaultAsync(m => m.Id == meresId)
            ?? throw new InvalidOperationException("A főmérés nem található.");
        if (meres.MeresStatusz != MeresStatusz.Elvegezve) return;

        var userId = tenantService.GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("Lezárt mérés verziózásához bejelentkezett felhasználó szükséges.");
        var cegId = await context.Ugyfelek.Where(u => u.Id == meres.UgyfelId).Select(u => u.CegId).SingleOrDefaultAsync();
        if (cegId <= 0) throw new InvalidOperationException("A mérés ügyfele nem található.");
        if (!tenantService.IsInRole(FelhasznaloSzerepkor.Admin) &&
            !(await tenantService.GetElerhhetoCegIdsAsync()).Contains(cegId))
            throw new UnauthorizedAccessException("Nincs jogosultsága a lezárt mérés verziózásához.");

        await verzioRogzito.RogzitAsync(context, meresId, cegId, userId);
    }

    // context helyett factory — minden metódus saját context-et hoz létre
    public async Task<List<MellekletJegyzokonyv>> GetByMeresIdAsync(int meresId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        return await context.MellekletJegyzokonyvek
            .Where(m => m.MeresId == meresId)
            .OrderBy(m => m.Letrehozva)
            .ToListAsync();
    }

    public async Task<MellekletJegyzokonyv?> GetByIdAsync(int id)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        return await context.MellekletJegyzokonyvek.FindAsync(id);
    }

    public async Task<MellekletJegyzokonyv> LetrehozVagyFrissitAsync(int meresId, string tipus, string szam)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await context.MellekletJegyzokonyvek.AnyAsync(m => m.MellekletMeresId == meresId))
            throw new InvalidOperationException("Mellékletméréshez nem hozható létre további melléklet. Nyissa meg a melléklet saját szerkesztőjét.");
        await RogzitFoMerestHaLezartAsync(context, meresId);
        var meglevo = await context.MellekletJegyzokonyvek
            .FirstOrDefaultAsync(m => m.MeresId == meresId && m.Tipus == tipus);

        if (meglevo is not null)
        {
            meglevo.Szam = szam;
            meglevo.Modositva = DateTime.UtcNow;
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            return meglevo;
        }

        var uj = new MellekletJegyzokonyv
        {
            MeresId = meresId,
            Tipus = tipus,
            Szam = szam,
            Statusz = MellekletStatusz.Folyamatban
        };
        context.MellekletJegyzokonyvek.Add(uj);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return uj;
    }

    public async Task MentAdatokAsync(int id, string adatokJson, bool kesz = false)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var m = await context.MellekletJegyzokonyvek.FindAsync(id);
        if (m is null) return;
        await RogzitFoMerestHaLezartAsync(context, m.MeresId);

        m.AdatokJson = adatokJson;
        m.Statusz = kesz ? MellekletStatusz.Kesz : MellekletStatusz.Folyamatban;
        m.Modositva = DateTime.UtcNow;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<bool> MindenKeszeE(int meresId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var tetelek = await context.MellekletJegyzokonyvek
            .Where(m => m.MeresId == meresId)
            .ToListAsync();
        return tetelek.Count > 0 && tetelek.All(m => m.KeszeE);
    }

    public async Task<int> MellekletMeresLetrehozAsync(
        int mellekletId, int meresTipusId, JegyzokonyvAdatok foAdatok)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var melleklet = await context.MellekletJegyzokonyvek
            .FromSqlInterpolated($"SELECT * FROM [dbo].[MellekletJegyzokonyvek] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {mellekletId}")
            .Include(m => m.Meres)
            .SingleOrDefaultAsync()
            ?? throw new InvalidOperationException("Melléklet nem található.");

        if (melleklet.MellekletMeresId.HasValue)
            return melleklet.MellekletMeresId.Value;

        var foMeres = melleklet.Meres
            ?? throw new InvalidOperationException("Főjegyzőkönyv mérése nem található.");
        await RogzitFoMerestHaLezartAsync(context, foMeres.Id);

        var ujAdatok = new JegyzokonyvAdatok
        {
            JegyzokonyvSzam = melleklet.Szam,
            AvkSorok = new List<AvkSor>()
        };
        MellekletKozosAdatok.HianyzoAdatokAtvetele(ujAdatok, foAdatok);
        if (!string.IsNullOrWhiteSpace(foMeres.JegyzokonyvAdatokJson))
        {
            var mentettFoAdatok = System.Text.Json.JsonSerializer.Deserialize<JegyzokonyvAdatok>(
                foMeres.JegyzokonyvAdatokJson,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (mentettFoAdatok != null)
                MellekletKozosAdatok.HianyzoAdatokAtvetele(ujAdatok, mentettFoAdatok);
        }

        var ujMeres = new Meres
        {
            UgyfelId     = foMeres.UgyfelId,
            TelephelyId  = foMeres.TelephelyId,
            KibocsatoCegId = foMeres.KibocsatoCegId,
            MeresTipusId = meresTipusId,
            Datum        = DateTime.Today,
            Letrehozva   = DateTime.Now,
            MeresStatusz = MeresStatusz.Folyamatban,
            Megjegyzes   = $"Melléklet: {melleklet.Szam}",
            JegyzokonyvAdatokJson = System.Text.Json.JsonSerializer.Serialize(ujAdatok)
        };

        melleklet.MellekletMeres = ujMeres;
        melleklet.Modositva = DateTime.UtcNow;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return ujMeres.Id;
    }

    public async Task<JegyzokonyvAdatok?> GetFoAdatokMellekletMereshezAsync(int mellekletMeresId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var foJson = await context.MellekletJegyzokonyvek
            .Where(m => m.MellekletMeresId == mellekletMeresId)
            .Select(m => m.Meres!.JegyzokonyvAdatokJson)
            .SingleOrDefaultAsync();
        return string.IsNullOrWhiteSpace(foJson)
            ? null
            : System.Text.Json.JsonSerializer.Deserialize<JegyzokonyvAdatok>(foJson,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
    }

    public async Task MentAvkAdatokAsync(int mellekletId, JegyzokonyvAdatok adatok)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var melleklet = await context.MellekletJegyzokonyvek
            .FirstOrDefaultAsync(m => m.Id == mellekletId)
            ?? throw new Exception("Melléklet nem található.");

        if (!melleklet.MellekletMeresId.HasValue)
            throw new Exception("Melléklet mérés még nincs létrehozva.");
        await RogzitFoMerestHaLezartAsync(context, melleklet.MeresId);

        var meres = await context.Meresek.FindAsync(melleklet.MellekletMeresId.Value)
            ?? throw new Exception("Melléklet mérés nem található.");

        meres.JegyzokonyvAdatokJson = System.Text.Json.JsonSerializer.Serialize(adatok);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<HashSet<int>> GetMellekletMeresIdsAsync()
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var ids = await context.MellekletJegyzokonyvek
            .Where(m => m.MellekletMeresId.HasValue)
            .Select(m => m.MellekletMeresId!.Value)
            .ToListAsync();
        return ids.ToHashSet();
    }

    public async Task<HashSet<int>> GetMeresIdsWithMellekletAsync()
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var ids = await context.MellekletJegyzokonyvek
            .Select(m => m.MeresId)
            .Distinct()
            .ToListAsync();
        return ids.ToHashSet();
    }

    public async Task<HashSet<int>> GetMeresIdsWithHianyosMellekletAsync()
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        var ids = await context.MellekletJegyzokonyvek
            .Where(m => m.Statusz != MellekletStatusz.Kesz)
            .Select(m => m.MeresId)
            .Distinct()
            .ToListAsync();
        return ids.ToHashSet();
    }

    public async Task StatuszFrissitesAsync(int mellekletId, string ujStatusz)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var melleklet = await context.MellekletJegyzokonyvek.FindAsync(mellekletId);
        if (melleklet is null) return;
        await RogzitFoMerestHaLezartAsync(context, melleklet.MeresId);
        melleklet.Statusz = ujStatusz;
        melleklet.Modositva = DateTime.UtcNow;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task TorlesAsync(int mellekletId)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var melleklet = await context.MellekletJegyzokonyvek
            .FirstOrDefaultAsync(m => m.Id == mellekletId);
        if (melleklet is null) return;
        await RogzitFoMerestHaLezartAsync(context, melleklet.MeresId);

        if (melleklet.MellekletMeresId.HasValue)
        {
            var mellekletMeres = await context.Meresek.FindAsync(melleklet.MellekletMeresId.Value);
            if (mellekletMeres is not null)
                context.Meresek.Remove(mellekletMeres);
        }

        context.MellekletJegyzokonyvek.Remove(melleklet);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task TorlesTipusAlapjanAsync(int meresId, string tipus)
    {
        await using var context = await contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var melleklet = await context.MellekletJegyzokonyvek
            .FirstOrDefaultAsync(m => m.MeresId == meresId && m.Tipus == tipus);
        if (melleklet is null) return;
        await RogzitFoMerestHaLezartAsync(context, melleklet.MeresId);

        if (melleklet.MellekletMeresId.HasValue)
        {
            var mellekletMeres = await context.Meresek.FindAsync(melleklet.MellekletMeresId.Value);
            if (mellekletMeres is not null)
                context.Meresek.Remove(mellekletMeres);
        }

        context.MellekletJegyzokonyvek.Remove(melleklet);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
