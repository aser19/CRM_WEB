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

public sealed class MeresMasolatTorlesWebService(
    AuthenticationStateProvider auth,
    IServiceScopeFactory scopeFactory,
    IDbContextFactory<CrmDbContext> contextFactory,
    ILogger<MeresService> logger)
{
    public async Task<bool> IsAdminAsync()
    {
        var principal = (await auth.GetAuthenticationStateAsync()).User;
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (principal.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userId)) return false;
        using var scope = scopeFactory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Felhasznalo>>();
        var user = await users.FindByIdAsync(userId);
        if (user is null || !user.Aktiv) return false;
        var roles = await users.GetRolesAsync(user);
        return roles.Contains(nameof(FelhasznaloSzerepkor.Admin)) && !roles.Contains(nameof(FelhasznaloSzerepkor.Ai));
    }

    public async Task TorlesAsync(int id)
    {
        var principal = (await auth.GetAuthenticationStateAsync()).User;
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (principal.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("A másolat törléséhez be kell jelentkezni.");
        using var scope = scopeFactory.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Felhasznalo>>();
        var user = await users.FindByIdAsync(userId);
        if (user is null || !user.Aktiv)
            throw new UnauthorizedAccessException("A felhasználó nem aktív.");
        var roles = await users.GetRolesAsync(user);
        if (!roles.Contains(nameof(FelhasznaloSzerepkor.Admin)) || roles.Contains(nameof(FelhasznaloSzerepkor.Ai)))
            throw new UnauthorizedAccessException("Másolatot véglegesen csak adminisztrátor törölhet.");
        var service = new MeresService(contextFactory, new AdminTenant(userId),
            scope.ServiceProvider.GetRequiredService<IMunkaszamService>(),
            scope.ServiceProvider.GetRequiredService<MeresVerzioRogzito>(), logger);
        await service.MasolatVeglegesTorleseAsync(id);
    }

    private sealed class AdminTenant(string userId) : ITenantService
    {
        public int GetCurrentCegId() => throw new NotSupportedException();
        public string? GetCurrentUserId() => userId;
        public string? GetCurrentUserName() => throw new NotSupportedException();
        public bool IsInRole(FelhasznaloSzerepkor role) => role == FelhasznaloSzerepkor.Admin;
        public Task<List<int>> GetElerhhetoCegIdsAsync() => throw new NotSupportedException();
    }
}
