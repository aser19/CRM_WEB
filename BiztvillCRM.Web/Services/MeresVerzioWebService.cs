using System.Security.Claims;
using BiztvillCRM.Data;
using BiztvillCRM.Services;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BiztvillCRM.Web.Services;

public sealed class MeresVerzioWebService(
    AuthenticationStateProvider auth, IServiceScopeFactory scopeFactory, IDbContextFactory<CrmDbContext> contextFactory)
{
    public async Task<IReadOnlyList<MeresVerzioOsszefoglalo>> ListaAsync(int meresId)
        => await (await OlvasoAsync()).ListaAsync(meresId);

    public async Task<MeresVerzioReszlet?> BetoltAsync(int meresId, long verzioId)
        => await (await OlvasoAsync()).BetoltAsync(meresId, verzioId);

    private async Task<MeresVerzioOlvaso> OlvasoAsync()
    {
        var principal = (await auth.GetAuthenticationStateAsync()).User;
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (principal.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("A verziótörténet megtekintéséhez be kell jelentkezni.");

        using var scope = scopeFactory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Felhasznalo>>();
        var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        var user = await users.FindByIdAsync(userId);
        if (user is null || !user.Aktiv) throw new UnauthorizedAccessException("A felhasználó nem aktív.");
        var roles = await users.GetRolesAsync(user);
        if (roles.Contains(nameof(FelhasznaloSzerepkor.Ai)))
            throw new UnauthorizedAccessException("AI-fiókkal a verziótörténet nem érhető el.");
        var admin = roles.Contains(nameof(FelhasznaloSzerepkor.Admin));
        if (!admin && !roles.Any(r => r == nameof(FelhasznaloSzerepkor.CegAdmin) || r == nameof(FelhasznaloSzerepkor.Felhasznalo) || r == nameof(FelhasznaloSzerepkor.Megtekinto)))
            throw new UnauthorizedAccessException("Nincs jogosultsága a mérési verziók megtekintéséhez.");

        var hozzarendelt = await db.FelhasznaloCegek.Where(c => c.FelhasznaloId == userId).Select(c => c.CegId).ToListAsync();
        hozzarendelt.Add(user.CegId);
        var cegek = await db.Cegek.AsNoTracking().Where(c => hozzarendelt.Contains(c.Id) && c.Aktiv && (c.AktivModulok & ModulJogosultsag.Meresek) == ModulJogosultsag.Meresek)
            .Select(c => c.Id).ToListAsync();
        return new MeresVerzioOlvaso(contextFactory, new OlvasasiTenant(userId, admin, cegek));
    }

    private sealed class OlvasasiTenant(string userId, bool admin, List<int> cegIds) : ITenantService
    {
        public int GetCurrentCegId() => throw new NotSupportedException();
        public string? GetCurrentUserId() => userId;
        public string? GetCurrentUserName() => throw new NotSupportedException();
        public bool IsInRole(FelhasznaloSzerepkor role) => admin && role == FelhasznaloSzerepkor.Admin;
        public Task<List<int>> GetElerhhetoCegIdsAsync() => Task.FromResult(cegIds);
    }
}
