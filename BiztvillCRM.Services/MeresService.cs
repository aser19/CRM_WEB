using System.Data;
using BiztvillCRM.Data;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace BiztvillCRM.Services;

public class MeresService : IMeresService
{
    private readonly IDbContextFactory<CrmDbContext> _contextFactory;
    private readonly ITenantService _tenantService;
    private readonly IMunkaszamService _munkaszamService;
    private readonly MeresVerzioRogzito _verzioRogzito;
    private readonly ILogger<MeresService> _logger;

    public MeresService(IDbContextFactory<CrmDbContext> contextFactory, ITenantService tenantService,
        IMunkaszamService munkaszamService, MeresVerzioRogzito verzioRogzito, ILogger<MeresService> logger)
    {
        _contextFactory = contextFactory;
        _tenantService = tenantService;
        _munkaszamService = munkaszamService;
        _verzioRogzito = verzioRogzito;
        _logger = logger;
    }

    private async Task RogzitLezartAllapototModositasElottAsync(CrmDbContext context, Meres meres)
    {
        var foMeresId = await context.MellekletJegyzokonyvek.AsNoTracking()
            .Where(m => m.MellekletMeresId == meres.Id)
            .Select(m => (int?)m.MeresId)
            .SingleOrDefaultAsync();
        var meresPillanatkepe = foMeresId.HasValue
            ? await context.Meresek.AsNoTracking().SingleAsync(m => m.Id == foMeresId.Value)
            : meres;
        if (meresPillanatkepe.MeresStatusz != MeresStatusz.Elvegezve) return;

        var userId = _tenantService.GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("Lezárt mérés verziózásához bejelentkezett felhasználó szükséges.");
        var cegId = await context.Ugyfelek.Where(u => u.Id == meresPillanatkepe.UgyfelId).Select(u => u.CegId).SingleOrDefaultAsync();
        if (cegId <= 0) throw new InvalidOperationException("A mérés ügyfele nem található.");
        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin) &&
            !(await _tenantService.GetElerhhetoCegIdsAsync()).Contains(cegId))
            throw new UnauthorizedAccessException("Nincs jogosultsága a lezárt mérés verziózásához.");

        await _verzioRogzito.RogzitAsync(context, meresPillanatkepe.Id, cegId, userId);
    }

    private async Task UgyfelEsTelephelyValtasAsync(CrmDbContext context, Meres meres, int? ugyfelId, int? telephelyId)
    {
        if (ugyfelId is null && telephelyId is null) return;
        if (ugyfelId is null || telephelyId is null || ugyfelId <= 0 || telephelyId <= 0)
            throw new InvalidOperationException("Érvényes ügyfél és telephely szükséges.");
        if (meres.UgyfelId == ugyfelId && meres.TelephelyId == telephelyId) return;

        var celUgyfel = await context.Ugyfelek.AsNoTracking().SingleOrDefaultAsync(u => u.Id == ugyfelId)
            ?? throw new InvalidOperationException("A kiválasztott ügyfél nem található.");
        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin))
        {
            var eredetiCegId = await context.Ugyfelek.Where(u => u.Id == meres.UgyfelId).Select(u => (int?)u.CegId).SingleOrDefaultAsync();
            var elerhetoCegek = await _tenantService.GetElerhhetoCegIdsAsync();
            if (!eredetiCegId.HasValue || !elerhetoCegek.Contains(eredetiCegId.Value) || !elerhetoCegek.Contains(celUgyfel.CegId))
                throw new UnauthorizedAccessException("Nincs jogosultsága a mérés vagy a kiválasztott ügyfél módosításához.");
        }
        var celTelephely = await context.Telephelyek.AsNoTracking()
            .Where(t => t.Id == telephelyId && t.UgyfelId == ugyfelId)
            .Select(t => new { t.Nev, t.Cim })
            .SingleOrDefaultAsync()
            ?? throw new InvalidOperationException("A telephely nem tartozik a kiválasztott ügyfélhez.");
        var mellekletek = await EllenorzottMellekletekAsync(context, meres);
        var helyszin = $"{celTelephely.Nev} - {celTelephely.Cim}";
        var megrendelo = meres.UgyfelId != ugyfelId ? celUgyfel.Nev : null;
        meres.JegyzokonyvAdatokJson = MeresDokumentumAdatok.UjHelyszin(meres.JegyzokonyvAdatokJson, helyszin, megrendelo);
        meres.VillamNemNormaAdatokJson = MeresDokumentumAdatok.UjHelyszin(meres.VillamNemNormaAdatokJson, helyszin);
        meres.VillamNormaAdatokJson = MeresDokumentumAdatok.UjHelyszin(meres.VillamNormaAdatokJson, helyszin);
        MellekletekHelyszine(mellekletek, helyszin, megrendelo, ugyfelId, telephelyId);
        meres.UgyfelId = ugyfelId.Value;
        meres.TelephelyId = telephelyId.Value;
        meres.HelyisegId = null;
    }

    private async Task EllenorizHelyszinModositasJogosultsagotAsync(CrmDbContext context, Meres meres)
    {
        if (string.IsNullOrWhiteSpace(_tenantService.GetCurrentUserId()))
            throw new UnauthorizedAccessException("A helyszín módosításához bejelentkezett felhasználó szükséges.");
        var cegId = await context.Ugyfelek.Where(u => u.Id == meres.UgyfelId).Select(u => (int?)u.CegId).SingleOrDefaultAsync();
        if (!cegId.HasValue || (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin) &&
            !(await _tenantService.GetElerhhetoCegIdsAsync()).Contains(cegId.Value)))
            throw new UnauthorizedAccessException("Nincs jogosultsága a mérés helyszínének módosításához.");
    }

    private async Task FoHelyszinValtozasAsync(CrmDbContext context, Meres meres, string? elozoJson)
    {
        if (elozoJson == meres.JegyzokonyvAdatokJson ||
            !await context.MellekletJegyzokonyvek.AnyAsync(m => m.MeresId == meres.Id &&
                (m.Tipus == "HVM" || m.Tipus == "AVK" || m.Tipus == "SZI"))) return;
        var ujHelyszin = MeresDokumentumAdatok.VizsgalatHelye(meres.JegyzokonyvAdatokJson);
        if (string.IsNullOrWhiteSpace(ujHelyszin) || ujHelyszin == MeresDokumentumAdatok.VizsgalatHelye(elozoJson)) return;
        await EllenorizHelyszinModositasJogosultsagotAsync(context, meres);
        MellekletekHelyszine(await EllenorzottMellekletekAsync(context, meres), ujHelyszin);
    }

    public async Task MellekletekHelyszinenekJavitasaAsync(int meresId, string vartHelyszin)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var meres = await context.Meresek.SingleOrDefaultAsync(m => m.Id == meresId)
            ?? throw new InvalidOperationException("A főmérés nem található.");
        await EllenorizHelyszinModositasJogosultsagotAsync(context, meres);
        var helyszin = MeresDokumentumAdatok.VizsgalatHelye(meres.JegyzokonyvAdatokJson);
        if (string.IsNullOrWhiteSpace(helyszin) || helyszin != vartHelyszin)
            throw new InvalidOperationException("A főjegyzőkönyv helyszíne hiányzik vagy időközben megváltozott. Frissítse a listát és próbálja újra.");
        var mellekletek = await EllenorzottMellekletekAsync(context, meres);
        if (!mellekletek.Any(m => m.Tipus is "HVM" or "AVK" or "SZI"))
            throw new InvalidOperationException("A méréshez nem tartozik HVM-, AVK- vagy SZI-melléklet.");
        await RogzitLezartAllapototModositasElottAsync(context, meres);
        MellekletekHelyszine(mellekletek, helyszin);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<List<MellekletJegyzokonyv>> EllenorzottMellekletekAsync(CrmDbContext context, Meres meres)
    {
        if (await context.MellekletJegyzokonyvek.AnyAsync(m => m.MellekletMeresId == meres.Id))
            throw new InvalidOperationException("A melléklet helyszínét a főmérésen kell módosítani.");
        var mellekletek = await context.MellekletJegyzokonyvek
            .Include(m => m.MellekletMeres).Where(m => m.MeresId == meres.Id).ToListAsync();
        var kapcsolt = mellekletek.Where(m => m.MellekletMeresId.HasValue).ToList();
        var ids = kapcsolt.Select(m => m.MellekletMeresId!.Value).ToList();
        if (ids.Contains(meres.Id) || ids.Distinct().Count() != ids.Count ||
            kapcsolt.Any(m => m.MellekletMeres is null || m.MellekletMeres.UgyfelId != meres.UgyfelId || m.MellekletMeres.TelephelyId != meres.TelephelyId) ||
            await context.MellekletJegyzokonyvek.AnyAsync(m => ids.Contains(m.MeresId) ||
                (m.MeresId != meres.Id && m.MellekletMeresId.HasValue && ids.Contains(m.MellekletMeresId.Value))))
            throw new InvalidOperationException("A mellékletek kapcsolatai nem egyértelműek vagy eltérnek a főmérés ügyfelétől, telephelyétől. A kapcsolatok rendezése szükséges.");
        return mellekletek;
    }

    private static void MellekletekHelyszine(IEnumerable<MellekletJegyzokonyv> mellekletek, string helyszin,
        string? megrendelo = null, int? ugyfelId = null, int? telephelyId = null)
    {
        var most = DateTime.UtcNow;
        foreach (var melleklet in mellekletek)
        {
            if (!ugyfelId.HasValue && melleklet.Tipus is not ("HVM" or "AVK" or "SZI")) continue;
            melleklet.AdatokJson = melleklet.Tipus switch
            {
                "HVM" => MeresDokumentumAdatok.UjHvmHelyszin(melleklet.AdatokJson, helyszin),
                "AVK" or "SZI" => MeresDokumentumAdatok.UjHelyszin(melleklet.AdatokJson, helyszin, megrendelo),
                _ => melleklet.AdatokJson
            };
            melleklet.Modositva = most;
            if (melleklet.MellekletMeres is not { } gyermek) continue;
            if (ugyfelId.HasValue && telephelyId.HasValue)
            {
                gyermek.UgyfelId = ugyfelId.Value;
                gyermek.TelephelyId = telephelyId.Value;
                gyermek.HelyisegId = null;
            }
            gyermek.JegyzokonyvAdatokJson = MeresDokumentumAdatok.UjHelyszin(gyermek.JegyzokonyvAdatokJson, helyszin, megrendelo);
            gyermek.VillamNemNormaAdatokJson = MeresDokumentumAdatok.UjHelyszin(gyermek.VillamNemNormaAdatokJson, helyszin);
            gyermek.VillamNormaAdatokJson = MeresDokumentumAdatok.UjHelyszin(gyermek.VillamNormaAdatokJson, helyszin);
            gyermek.Modositva = most;
        }
    }

    public async Task<List<Meres>> GetAllAsync(bool includeInaktivak = false)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var mellekletMeresIds = await context.MellekletJegyzokonyvek
            .Where(m => m.MellekletMeresId.HasValue)
            .Select(m => m.MellekletMeresId!.Value)
            .ToListAsync();

        var query = context.Meresek
            .Include(m => m.Ugyfel)
            .Include(m => m.Telephely)
            .Include(m => m.MeresTipus)
            .Include(m => m.Tagek)
            .Where(m => !mellekletMeresIds.Contains(m.Id))
            .AsQueryable();

        if (!includeInaktivak)
            query = query.Where(m => m.Aktiv);

        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin))
        {
            var cegIds = await _tenantService.GetElerhhetoCegIdsAsync();
            query = query.Where(m => m.Ugyfel != null && cegIds.Contains(m.Ugyfel.CegId));
        }

        return await query.OrderByDescending(m => m.Datum).ToListAsync();
    }

    public async Task<List<Meres>> GetInaktivakAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var mellekletMeresIds = await context.MellekletJegyzokonyvek
            .Where(m => m.MellekletMeresId.HasValue)
            .Select(m => m.MellekletMeresId!.Value)
            .ToListAsync();

        var query = context.Meresek
            .Include(m => m.Ugyfel)
            .Include(m => m.Telephely)
            .Include(m => m.MeresTipus)
            .Include(m => m.Tagek)
            .Where(m => !mellekletMeresIds.Contains(m.Id) && !m.Aktiv) // Csak az inaktívak
            .AsQueryable();

        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin))
        {
            var cegIds = await _tenantService.GetElerhhetoCegIdsAsync();
            query = query.Where(m => m.Ugyfel != null && cegIds.Contains(m.Ugyfel.CegId));
        }

        return await query.OrderByDescending(m => m.Datum).ToListAsync();
    }

    public async Task<Meres?> GetByIdAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var query = context.Meresek
            .Include(m => m.Ugyfel)
            .Include(m => m.Telephely)
            .Include(m => m.MeresTipus)
            .Include(m => m.Tagek)
            .AsQueryable();

        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin))
        {
            var cegIds = await _tenantService.GetElerhhetoCegIdsAsync();
            query = query.Where(m => m.Ugyfel != null && cegIds.Contains(m.Ugyfel.CegId));
        }

        return await query.FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<Meres?> GetByIdPublicAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Meresek
            .Include(m => m.Ugyfel)
            .Include(m => m.Telephely)
            .Include(m => m.MeresTipus)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<Meres> CreateAsync(Meres meres)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var ugyfel = await context.Ugyfelek.FirstOrDefaultAsync(u => u.Id == meres.UgyfelId);

        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin))
        {
            var cegIds = await _tenantService.GetElerhhetoCegIdsAsync();
            if (ugyfel == null || !cegIds.Contains(ugyfel.CegId))
                throw new UnauthorizedAccessException("Nincs jogosultsága mérés létrehozásához ennél az ügyfélnél.");
        }

        var telephely = await context.Telephelyek.FirstOrDefaultAsync(t => t.Id == meres.TelephelyId);
        if (telephely?.UgyfelId != meres.UgyfelId)
            throw new InvalidOperationException("A telephely nem tartozik a kiválasztott ügyfélhez.");

        meres.Ugyfel = null!;
        meres.Telephely = null!;
        meres.MeresTipus = null!;
        meres.Letrehozva = DateTime.UtcNow;

        context.Meresek.Add(meres);
        await context.SaveChangesAsync();
        return meres;
    }

    public async Task<Meres> UpdateAsync(Meres meres)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var existing = await context.Meresek
            .Include(m => m.Ugyfel)
            .FirstOrDefaultAsync(m => m.Id == meres.Id)
            ?? throw new InvalidOperationException("Nem található.");

        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin))
        {
            var cegIds = await _tenantService.GetElerhhetoCegIdsAsync();
            if (!cegIds.Contains(existing.Ugyfel!.CegId))
                throw new UnauthorizedAccessException("Nincs jogosultsága a mérés módosításához.");
        }

        if (AiEllenorzesSzukseges(existing.JegyzokonyvAdatokJson) && meres.MeresTipusId != existing.MeresTipusId)
            throw new InvalidOperationException("Az AI-adatok ellenőrzéséig a mérés típusa nem módosítható.");
        if (AiEllenorzesSzukseges(existing.JegyzokonyvAdatokJson) &&
            (meres.MeresStatusz == MeresStatusz.Elvegezve || !string.IsNullOrWhiteSpace(meres.Eredmeny)))
            throw new InvalidOperationException("Az AI mérési adatokat a mérés szerkesztőjében előbb ellenőrizni kell.");

        await RogzitLezartAllapototModositasElottAsync(context, existing);
        var elozoJson = existing.JegyzokonyvAdatokJson;
        var telephelyValtozott = existing.UgyfelId != meres.UgyfelId || existing.TelephelyId != meres.TelephelyId;
        existing.MeresTipusId = meres.MeresTipusId;
        existing.Datum = meres.Datum;
        existing.KovetkezoDatum = meres.KovetkezoDatum;
        existing.Eredmeny = meres.Eredmeny;
        existing.MeresStatusz = meres.MeresStatusz;
        existing.Megjegyzes = meres.Megjegyzes;
        existing.KibocsatoCegId = meres.KibocsatoCegId;
        // Csak akkor irjuk felul a JSON mezoket, ha az atadott objektumban tenylegesen van ertek,
        // hogy egy hianyosan feltoltott (pl. listabol nyitott szerkesztesi) Meres peldany ne torolje
        // veletlenul a korabban mentett jegyzokonyv-/VVN-NEM adatokat.
        if (!string.IsNullOrWhiteSpace(meres.JegyzokonyvAdatokJson))
        {
            if (AiEllenorzesSzukseges(existing.JegyzokonyvAdatokJson) && !AiEllenorzesSzukseges(meres.JegyzokonyvAdatokJson))
                throw new InvalidOperationException("Az AI-adatok ellenőrzését a mérés szerkesztőjében kell elvégezni.");
            existing.JegyzokonyvAdatokJson = meres.JegyzokonyvAdatokJson;
        }
        if (!string.IsNullOrWhiteSpace(meres.VillamNemNormaAdatokJson))
            existing.VillamNemNormaAdatokJson = meres.VillamNemNormaAdatokJson;
        if (!string.IsNullOrWhiteSpace(meres.VillamNormaAdatokJson))
            existing.VillamNormaAdatokJson = meres.VillamNormaAdatokJson;
        await UgyfelEsTelephelyValtasAsync(context, existing, meres.UgyfelId, meres.TelephelyId);
        if (!telephelyValtozott) await FoHelyszinValtozasAsync(context, existing, elozoJson);
        existing.KulsoJegyzokonyvPaths = meres.KulsoJegyzokonyvPaths;
        existing.Modositva = DateTime.UtcNow;

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return existing;
    }

    public async Task DeleteAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var meres = await context.Meresek
            .Include(m => m.Ugyfel)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (meres is null) return;
        var mellekletMeres = await context.MellekletJegyzokonyvek.AnyAsync(m => m.MellekletMeresId == id);
        if (!mellekletMeres && meres.MeresStatusz == MeresStatusz.Elvegezve)
            throw new InvalidOperationException("Lezárt mérés nem törölhető. Készítsen új mérési verziót.");

        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin))
        {
            var cegIds = await _tenantService.GetElerhhetoCegIdsAsync();
            if (!cegIds.Contains(meres.Ugyfel!.CegId))
                throw new UnauthorizedAccessException("Nincs jogosultsága a mérés törléséhez.");
        }

        if (!mellekletMeres && await context.MeresVerziok.AnyAsync(v => v.MeresId == id))
            throw new InvalidOperationException("Archivált mérés nem törölhető; a korábbi verziók megőrzése kötelező.");

        await RogzitLezartAllapototModositasElottAsync(context, meres);
        var mellekletHivatkozas = await context.MellekletJegyzokonyvek
            .Where(m => m.MellekletMeresId == id)
            .ToListAsync();
        foreach (var m in mellekletHivatkozas)
        {
            m.MellekletMeresId = null;
            m.Modositva = DateTime.UtcNow;
        }

        var mellekletek = await context.MellekletJegyzokonyvek
            .Where(m => m.MeresId == id)
            .ToListAsync();
        context.MellekletJegyzokonyvek.RemoveRange(mellekletek);

        context.Meresek.Remove(meres);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task MasolatVeglegesTorleseAsync(int id)
    {
        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin) || string.IsNullOrWhiteSpace(_tenantService.GetCurrentUserId()))
            throw new UnauthorizedAccessException("Másolatot véglegesen csak bejelentkezett adminisztrátor törölhet.");

        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var meres = await context.Meresek.Include(m => m.Tagek).SingleOrDefaultAsync(m => m.Id == id)
            ?? throw new InvalidOperationException("A másolat nem található.");
        if (!(meres.Megjegyzes?.TrimEnd(' ').EndsWith("- copy", StringComparison.OrdinalIgnoreCase) ?? false))
            throw new InvalidOperationException("Csak a '- copy' jelölésű mérés törölhető ezzel a művelettel.");
        if (await context.MellekletJegyzokonyvek.AnyAsync(m => m.MellekletMeresId == id))
            throw new InvalidOperationException("A mellékletet a főmérés részeként kell törölni.");

        var mellekletek = await context.MellekletJegyzokonyvek
            .Include(m => m.MellekletMeres).ThenInclude(m => m!.Tagek)
            .Where(m => m.MeresId == id).ToListAsync();
        var gyerekek = mellekletek.Where(m => m.MellekletMeresId.HasValue).ToList();
        var gyerekIds = gyerekek.Select(m => m.MellekletMeresId!.Value).ToList();
        if (gyerekIds.Contains(id) || gyerekIds.Distinct().Count() != gyerekIds.Count ||
            gyerekek.Any(m => m.MellekletMeres is null || m.MellekletMeres.UgyfelId != meres.UgyfelId || m.MellekletMeres.TelephelyId != meres.TelephelyId) ||
            await context.MellekletJegyzokonyvek.AnyAsync(m => gyerekIds.Contains(m.MeresId) ||
                (m.MeresId != id && m.MellekletMeresId.HasValue && gyerekIds.Contains(m.MellekletMeresId.Value))))
            throw new InvalidOperationException("A mellékletek kapcsolatai nem egyértelműek; a másolat nem törölhető.");

        var telepitve = await context.Database.SqlQuery<int>($"SELECT CASE WHEN OBJECT_ID(N'dbo.MeresMasolatVerziokTorlese', N'P') IS NULL THEN 0 ELSE 1 END AS [Value]").SingleAsync();
        if (telepitve == 0)
            throw new InvalidOperationException("A másolat törléséhez előbb futtatni kell a MeresMasolatTorles_Migration.sql szkriptet.");
        foreach (var meresId in gyerekIds.Prepend(id))
            await context.Database.ExecuteSqlInterpolatedAsync($"EXEC dbo.MeresMasolatVerziokTorlese @FoMeresId={id}, @MeresId={meresId}");

        var gyerekMeresek = gyerekek.Select(m => m.MellekletMeres!).ToList();
        context.MellekletJegyzokonyvek.RemoveRange(mellekletek);
        await context.SaveChangesAsync();
        context.Meresek.RemoveRange(gyerekMeresek);
        context.Meresek.Remove(meres);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        _logger.LogWarning("Mérésmásolat és verziói véglegesen törölve. Mérés: {MeresId}, felhasználó: {UserId}, mellékletek: {MellekletDb}",
            id, _tenantService.GetCurrentUserId(), mellekletek.Count);
    }

    public async Task<JegyzokonyvAdatok?> BetoltJegyzokonyvAdatokAsync(int meresId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        
        var meres = await context.Meresek.FindAsync(meresId);
        if (meres == null || string.IsNullOrEmpty(meres.JegyzokonyvAdatokJson))
            return null;

        return JsonSerializer.Deserialize<JegyzokonyvAdatok>(meres.JegyzokonyvAdatokJson);
    }

    public async Task MentesJegyzokonyvAdatokkalAsync(int meresId, JegyzokonyvAdatok adatok, int? ugyfelId = null, int? telephelyId = null)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var meres = await context.Meresek.FindAsync(meresId);
        if (meres != null)
        {
            if (AiEllenorzesSzukseges(meres.JegyzokonyvAdatokJson) && !adatok.AiMeresiAdatokEllenorzeseSzukseges)
                throw new InvalidOperationException("Az AI-adatok ellenőrzését a mérés szerkesztőjében kell elvégezni.");
            await RogzitLezartAllapototModositasElottAsync(context, meres);
            var elozoJson = meres.JegyzokonyvAdatokJson;
            var telephelyValtozott = ugyfelId.HasValue && telephelyId.HasValue &&
                (meres.UgyfelId != ugyfelId || meres.TelephelyId != telephelyId);
            meres.JegyzokonyvAdatokJson = JsonSerializer.Serialize(adatok);
            await UgyfelEsTelephelyValtasAsync(context, meres, ugyfelId, telephelyId);
            if (!telephelyValtozott) await FoHelyszinValtozasAsync(context, meres, elozoJson);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }

    private static bool AiEllenorzesSzukseges(string? json) => !string.IsNullOrWhiteSpace(json) &&
        json.Contains(nameof(JegyzokonyvAdatok.AiMeresiAdatokEllenorzeseSzukseges), StringComparison.OrdinalIgnoreCase) &&
        JsonSerializer.Deserialize<JegyzokonyvAdatok>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })?.AiMeresiAdatokEllenorzeseSzukseges == true;

    public async Task MentesVillamNormaAdatokkalAsync(
        int meresId, string adatokJson, bool kesz, bool megfelel, DateTime? kovetkezoDatum, DateTime? vizsgalatIdopontja = null,
        int? kibocsatoCegId = null, int? ugyfelId = null, int? telephelyId = null)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var meres = await context.Meresek.FindAsync(meresId)
            ?? throw new InvalidOperationException("A norma szerinti villámvédelmi mérés nem található.");
        await RogzitLezartAllapototModositasElottAsync(context, meres);
        meres.VillamNormaAdatokJson = adatokJson;
        if (vizsgalatIdopontja.HasValue)
            meres.Datum = vizsgalatIdopontja.Value;
        if (kibocsatoCegId.HasValue)
            meres.KibocsatoCegId = kibocsatoCegId.Value;
        if (ugyfelId.HasValue)
            meres.UgyfelId = ugyfelId.Value;
        if (telephelyId.HasValue)
            meres.TelephelyId = telephelyId.Value;
        meres.MeresStatusz = kesz ? MeresStatusz.Elvegezve : MeresStatusz.Folyamatban;
        meres.Eredmeny = kesz ? (megfelel ? "MEGFELELT" : "NEM FELELT MEG") : null;
        meres.KovetkezoDatum = kesz ? kovetkezoDatum : null;
        meres.Modositva = DateTime.UtcNow;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task StatuszFrissitesAsync(int meresId, MeresStatusz statusz, string? eredmeny)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var meres = await context.Meresek.FindAsync(meresId);
        if (meres != null)
        {
            if (AiEllenorzesSzukseges(meres.JegyzokonyvAdatokJson) && (statusz == MeresStatusz.Elvegezve || !string.IsNullOrWhiteSpace(eredmeny)))
                throw new InvalidOperationException("Az AI mérési adatokat a mérés szerkesztőjében előbb ellenőrizni kell.");
            await RogzitLezartAllapototModositasElottAsync(context, meres);
            meres.MeresStatusz = statusz;
            meres.Eredmeny = eredmeny;
            meres.Modositva = DateTime.UtcNow;
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }

    public Task MentesJegyzokonyvAdatokkalEsStatuszAsync(
        int meresId, JegyzokonyvAdatok adatok, MeresStatusz statusz, string? eredmeny, int? ugyfelId = null, int? telephelyId = null) =>
        MentesStatusszalAsync(meresId, adatok, statusz, eredmeny, false, ugyfelId, telephelyId);

    public Task EllenorzottAiMeresMenteseAsync(
        int meresId, JegyzokonyvAdatok adatok, MeresStatusz statusz, string? eredmeny) =>
        MentesStatusszalAsync(meresId, adatok, statusz, eredmeny, true, null, null);

    private async Task MentesStatusszalAsync(
        int meresId, JegyzokonyvAdatok adatok, MeresStatusz statusz, string? eredmeny, bool aiEllenorzott, int? ugyfelId, int? telephelyId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var meres = await context.Meresek.FindAsync(meresId);
        if (meres != null)
        {
            if (AiEllenorzesSzukseges(meres.JegyzokonyvAdatokJson) && !adatok.AiMeresiAdatokEllenorzeseSzukseges && !aiEllenorzott)
                throw new InvalidOperationException("Az AI-adatok ellenőrzését a mérés szerkesztőjében kell elvégezni.");
            if (adatok.AiMeresiAdatokEllenorzeseSzukseges && (statusz == MeresStatusz.Elvegezve || !string.IsNullOrWhiteSpace(eredmeny)))
                throw new InvalidOperationException("Az AI mérési adatokat előbb ellenőrizni kell.");
            await RogzitLezartAllapototModositasElottAsync(context, meres);
            var elozoJson = meres.JegyzokonyvAdatokJson;
            var telephelyValtozott = ugyfelId.HasValue && telephelyId.HasValue &&
                (meres.UgyfelId != ugyfelId || meres.TelephelyId != telephelyId);
            meres.JegyzokonyvAdatokJson = JsonSerializer.Serialize(adatok);
            await UgyfelEsTelephelyValtasAsync(context, meres, ugyfelId, telephelyId);
            if (!telephelyValtozott) await FoHelyszinValtozasAsync(context, meres, elozoJson);
            meres.MeresStatusz = statusz;
            meres.Eredmeny = eredmeny;
            meres.Modositva = DateTime.UtcNow;
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }

    public async Task<Meres?> EllenorizDuplikaciot(int ugyfelId, int telephelyId, int meresTipusId, DateTime ujMeresDatum)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var query = context.Meresek
            .Include(m => m.Ugyfel)
            .Include(m => m.Telephely)
            .Include(m => m.MeresTipus)
            .Where(m => m.UgyfelId == ugyfelId
                        && m.TelephelyId == telephelyId
                        && m.MeresTipusId == meresTipusId
                        && m.Aktiv);

        var regi = await query.FirstOrDefaultAsync();
        if (regi == null) return null;

        // Ellenőrizzük, hogy az új mérés 40 napon belül van-e a régihez képest
        if (regi.KovetkezoDatum.HasValue)
        {
            var kulonbseg = Math.Abs((ujMeresDatum - regi.KovetkezoDatum.Value).TotalDays);
            if (kulonbseg <= 40)
            {
                return regi;
            }
        }

        return null;
    }

    public async Task InaktivvaTesz(int meresId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var meres = await context.Meresek.FindAsync(meresId);
        if (meres != null)
        {
            await RogzitLezartAllapototModositasElottAsync(context, meres);
            meres.Aktiv = false;
            meres.Modositva = DateTime.UtcNow;
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }

    public async Task AktivAllapotValtasAsync(int meresId, bool aktiv)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var meres = await context.Meresek.FindAsync(meresId);
        if (meres != null)
        {
            await RogzitLezartAllapototModositasElottAsync(context, meres);
            meres.Aktiv = aktiv;
            meres.Modositva = DateTime.UtcNow;
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }

    public async Task<bool> VanFrissebbAktivAsync(int meresId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var meres = await context.Meresek.FindAsync(meresId);
        if (meres == null) return false;

        return await context.Meresek
            .Where(m => m.Id != meresId
                        && m.Aktiv
                        && m.UgyfelId == meres.UgyfelId
                        && m.TelephelyId == meres.TelephelyId
                        && m.MeresTipusId == meres.MeresTipusId
                        && m.Datum > meres.Datum)
            .AnyAsync();
    }

    public async Task<Meres> DuplikalAsync(int meresId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var eredeti = await context.Meresek
            .Include(m => m.Ugyfel)
            .FirstOrDefaultAsync(m => m.Id == meresId)
            ?? throw new InvalidOperationException("Nem található a duplikálandó mérés.");

        if (!_tenantService.IsInRole(FelhasznaloSzerepkor.Admin))
        {
            var cegIds = await _tenantService.GetElerhhetoCegIdsAsync();
            if (!cegIds.Contains(eredeti.Ugyfel!.CegId))
                throw new UnauthorizedAccessException("Nincs jogosultsága a mérés duplikálásához.");
        }

        // Egyedi jegyzőkönyvszám generálása a másolathoz (a jegyzőkönyv szám egyedi azonosító, nem másolható változatlanul)
        var mellekletek = await context.MellekletJegyzokonyvek
            .Include(m => m.MellekletMeres)
            .Where(m => m.MeresId == meresId)
            .ToListAsync();

        string? ujFoJegyzokonyvSzam = null;
        if (!string.IsNullOrWhiteSpace(eredeti.JegyzokonyvAdatokJson) || !string.IsNullOrWhiteSpace(eredeti.VillamNemNormaAdatokJson) || !string.IsNullOrWhiteSpace(eredeti.VillamNormaAdatokJson) || mellekletek.Any())
        {
            for (var kiserlet = 0; kiserlet < 10000; kiserlet++)
            {
                var jelolt = await _munkaszamService.GeneralKovetkezoMunkaszamAsync(eredeti.Ugyfel!.CegId, eredeti.MeresTipusId);
                var foglalt = await context.Meresek.AnyAsync(m =>
                    (m.JegyzokonyvAdatokJson != null && m.JegyzokonyvAdatokJson.Contains(jelolt)) ||
                    (m.VillamNemNormaAdatokJson != null && m.VillamNemNormaAdatokJson.Contains(jelolt)) ||
                    (m.VillamNormaAdatokJson != null && m.VillamNormaAdatokJson.Contains(jelolt))) ||
                    await context.MellekletJegyzokonyvek.AnyAsync(m => m.Szam.Contains(jelolt));
                if (!foglalt) { ujFoJegyzokonyvSzam = jelolt; break; }
            }
            if (ujFoJegyzokonyvSzam is null)
                throw new InvalidOperationException("Nem sikerült szabad jegyzőkönyvszámot előállítani.");
        }

        var ujJegyzokonyvAdatokJson = ujFoJegyzokonyvSzam != null
            ? MeresDokumentumAdatok.UjFoSzam(eredeti.JegyzokonyvAdatokJson, ujFoJegyzokonyvSzam)
            : eredeti.JegyzokonyvAdatokJson;

        var masolat = new Meres
        {
            UgyfelId = eredeti.UgyfelId,
            TelephelyId = eredeti.TelephelyId,
            HelyisegId = eredeti.HelyisegId,
            MeresTipusId = eredeti.MeresTipusId,
            KibocsatoCegId = eredeti.KibocsatoCegId,
            Datum = eredeti.Datum,
            KovetkezoDatum = eredeti.KovetkezoDatum,
            Eredmeny = eredeti.Eredmeny,
            MeresStatusz = eredeti.MeresStatusz,
            Megjegyzes = string.IsNullOrWhiteSpace(eredeti.Megjegyzes)
                ? "- copy"
                : $"{eredeti.Megjegyzes} - copy",
            JegyzokonyvAdatokJson = ujJegyzokonyvAdatokJson,
            VillamNemNormaAdatokJson = ujFoJegyzokonyvSzam != null
                ? MeresDokumentumAdatok.UjVillamSzam(eredeti.VillamNemNormaAdatokJson, ujFoJegyzokonyvSzam)
                : eredeti.VillamNemNormaAdatokJson,
            VillamNormaAdatokJson = ujFoJegyzokonyvSzam != null
                ? MeresDokumentumAdatok.UjVillamNormaSzam(eredeti.VillamNormaAdatokJson, ujFoJegyzokonyvSzam)
                : eredeti.VillamNormaAdatokJson,
            Aktiv = true,
            Letrehozva = DateTime.UtcNow
        };

        context.Meresek.Add(masolat);
        await context.SaveChangesAsync();

        // Melléklet jegyzőkönyvek (HVM, AVK, SZI, VVN stb.) duplikálása
        foreach (var melleklet in mellekletek)
        {
            int? ujMellekletMeresId = null;

            // A melléklet száma az "<alapszám>/<TIPUS>" mintát követi (pl. "JK-000001/2026/AVK") — az új, egyedi
            // fő jegyzőkönyvszám alapján állítjuk elő újra, hogy a melléklet sorszáma is egyedi maradjon.
            var ujMellekletSzam = ujFoJegyzokonyvSzam != null
                ? $"{ujFoJegyzokonyvSzam}/{melleklet.Tipus}"
                : melleklet.Szam;

            if (melleklet.MellekletMeres != null)
            {
                var mellekletMeresMasolat = new Meres
                {
                    UgyfelId = melleklet.MellekletMeres.UgyfelId,
                    TelephelyId = melleklet.MellekletMeres.TelephelyId,
                    HelyisegId = melleklet.MellekletMeres.HelyisegId,
                    MeresTipusId = melleklet.MellekletMeres.MeresTipusId,
                    KibocsatoCegId = melleklet.MellekletMeres.KibocsatoCegId,
                    Datum = melleklet.MellekletMeres.Datum,
                    KovetkezoDatum = melleklet.MellekletMeres.KovetkezoDatum,
                    Eredmeny = melleklet.MellekletMeres.Eredmeny,
                    MeresStatusz = melleklet.MellekletMeres.MeresStatusz,
                    Megjegyzes = melleklet.MellekletMeres.Megjegyzes,
                    JegyzokonyvAdatokJson = MeresDokumentumAdatok.UjMellekletSzam(melleklet.MellekletMeres.JegyzokonyvAdatokJson, ujMellekletSzam),
                    VillamNemNormaAdatokJson = MeresDokumentumAdatok.UjVillamSzam(melleklet.MellekletMeres.VillamNemNormaAdatokJson, ujMellekletSzam),
                    VillamNormaAdatokJson = MeresDokumentumAdatok.UjVillamNormaSzam(melleklet.MellekletMeres.VillamNormaAdatokJson, ujMellekletSzam),
                    Aktiv = true,
                    Letrehozva = DateTime.UtcNow
                };

                context.Meresek.Add(mellekletMeresMasolat);
                await context.SaveChangesAsync();
                ujMellekletMeresId = mellekletMeresMasolat.Id;
            }

            var mellekletMasolat = new MellekletJegyzokonyv
            {
                MeresId = masolat.Id,
                Tipus = melleklet.Tipus,
                Szam = ujMellekletSzam,
                Statusz = melleklet.Statusz,
                AdatokJson = melleklet.Tipus switch
                {
                    "HVM" or "AVK" or "SZI" => MeresDokumentumAdatok.UjMellekletSzam(melleklet.AdatokJson, ujMellekletSzam),
                    "VVN-NEM" => MeresDokumentumAdatok.UjVillamSzam(melleklet.AdatokJson, ujMellekletSzam),
                    _ => melleklet.AdatokJson
                },
                MellekletMeresId = ujMellekletMeresId,
                Letrehozva = DateTime.UtcNow
            };

            context.MellekletJegyzokonyvek.Add(mellekletMasolat);
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return masolat;
    }

    // --- Tagek ---

    public async Task<List<MeresTag>> GetAllTagekAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.MeresTagek
            .AsNoTracking()
            .OrderBy(t => t.Nev)
            .ToListAsync();
    }

    public async Task<MeresTag> CreateTagAsync(MeresTag tag)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        context.MeresTagek.Add(tag);
        await context.SaveChangesAsync();
        return tag;
    }

    private async Task RogzitTaggalErintettLezartMereseketAsync(CrmDbContext context, int tagId)
    {
        var erintettMeresIds = await context.Meresek
            .Where(m => m.MeresStatusz == MeresStatusz.Elvegezve && m.Tagek.Any(t => t.Id == tagId))
            .Select(m => m.Id)
            .ToListAsync();
        var kapcsolatok = await context.MellekletJegyzokonyvek
            .Where(m => m.MellekletMeresId.HasValue && erintettMeresIds.Contains(m.MellekletMeresId.Value))
            .Select(m => new { MellekletMeresId = m.MellekletMeresId!.Value, m.MeresId })
            .ToListAsync();
        var kapcsoltMeresIds = kapcsolatok.Select(k => k.MellekletMeresId).ToHashSet();
        var archivaltMeresIds = erintettMeresIds.Except(kapcsoltMeresIds)
            .Concat(kapcsolatok.Select(k => k.MeresId)).Distinct();
        foreach (var meresId in archivaltMeresIds)
        {
            var meres = await context.Meresek.Include(m => m.Tagek).SingleAsync(m => m.Id == meresId);
            await RogzitLezartAllapototModositasElottAsync(context, meres);
        }
    }

    public async Task UpdateTagAsync(MeresTag tag)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var existing = await context.MeresTagek.FindAsync(tag.Id)
            ?? throw new InvalidOperationException("Tag nem található.");
        await RogzitTaggalErintettLezartMereseketAsync(context, tag.Id);
        existing.Nev = tag.Nev;
        existing.Szin = tag.Szin;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task DeleteTagAsync(int id)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var tag = await context.MeresTagek.FindAsync(id);
        if (tag is not null)
        {
            await RogzitTaggalErintettLezartMereseketAsync(context, id);
            context.MeresTagek.Remove(tag);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }

    public async Task SetTagekAsync(int meresId, List<int> tagIds)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var meres = await context.Meresek
            .Include(m => m.Tagek)
            .FirstOrDefaultAsync(m => m.Id == meresId)
            ?? throw new InvalidOperationException("Mérés nem található.");

        await RogzitLezartAllapototModositasElottAsync(context, meres);
        meres.Tagek.Clear();

        if (tagIds.Count > 0)
        {
            var tagek = await context.MeresTagek
                .Where(t => tagIds.Contains(t.Id))
                .ToListAsync();
            foreach (var tag in tagek)
                meres.Tagek.Add(tag);
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
