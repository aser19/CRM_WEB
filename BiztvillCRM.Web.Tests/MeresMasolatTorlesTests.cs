using BiztvillCRM.Services;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MeresMasolatTorlesTests
{
    [TestMethod]
    public async Task VeglegesTorlesNemAdminisztratornakTiltott()
    {
        var service = new MeresService(null!, new Tenant(false, "user"), null!, null!, NullLogger<MeresService>.Instance);
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.MasolatVeglegesTorleseAsync(123));
    }

    [TestMethod]
    public async Task VeglegesTorlesBejelentkezesNelkulAdminisztratornakIsTiltott()
    {
        var service = new MeresService(null!, new Tenant(true, null), null!, null!, NullLogger<MeresService>.Instance);
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.MasolatVeglegesTorleseAsync(123));
    }

    private sealed class Tenant(bool admin, string? userId) : ITenantService
    {
        public int GetCurrentCegId() => 1;
        public string? GetCurrentUserId() => userId;
        public string? GetCurrentUserName() => userId;
        public bool IsInRole(FelhasznaloSzerepkor role) => admin && role == FelhasznaloSzerepkor.Admin;
        public Task<List<int>> GetElerhhetoCegIdsAsync() => Task.FromResult(new List<int> { 1 });
    }
}
