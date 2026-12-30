using System.Security.Claims;
using BiztvillCRM.Data;
using BiztvillCRM.Services;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using BiztvillCRM.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MeresVerzioWebJogosultsagTests
{
    [TestMethod]
    public async Task AktualitasEsModulJogosultsagMindenLekeresnelEllenorzott()
    {
        var configured = Environment.GetEnvironmentVariable("CRM_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(configured)) { Assert.Inconclusive("Az elkülönített SQL Server teszthez a CRM_TEST_SQLSERVER kapcsolat szükséges."); return; }
        var master = new SqlConnectionStringBuilder(configured) { InitialCatalog = "master", Pooling = false };
        var name = $"CRM_VersionAuthTest_{Guid.NewGuid():N}";
        var db = new SqlConnectionStringBuilder(master.ConnectionString) { InitialCatalog = name };
        var created = false;
        try
        {
            await Execute(master.ConnectionString, $"CREATE DATABASE [{name}]");
            created = true;
            await Execute(db.ConnectionString, """
                CREATE TABLE dbo.Cegek (Id int NOT NULL PRIMARY KEY, Aktiv bit NOT NULL, AktivModulok int NOT NULL);
                CREATE TABLE dbo.Ugyfelek (Id int NOT NULL PRIMARY KEY, CegId int NOT NULL);
                CREATE TABLE dbo.Meresek (Id int NOT NULL PRIMARY KEY, UgyfelId int NOT NULL);
                CREATE TABLE dbo.FelhasznaloCegek (FelhasznaloId nvarchar(450) NOT NULL, CegId int NOT NULL, PRIMARY KEY(FelhasznaloId,CegId));
                CREATE TABLE dbo.AspNetUsers (
                  Id nvarchar(450) PRIMARY KEY, UserName nvarchar(256), NormalizedUserName nvarchar(256), Email nvarchar(256),
                  NormalizedEmail nvarchar(256), EmailConfirmed bit NOT NULL, PasswordHash nvarchar(max), SecurityStamp nvarchar(max),
                  ConcurrencyStamp nvarchar(max), PhoneNumber nvarchar(max), PhoneNumberConfirmed bit NOT NULL,
                  TwoFactorEnabled bit NOT NULL, LockoutEnd datetimeoffset NULL, LockoutEnabled bit NOT NULL, AccessFailedCount int NOT NULL,
                  Letrehozva datetime2 NOT NULL, Modositva datetime2 NULL, UtolsoBelepes datetime2 NULL, Nev nvarchar(200) NOT NULL,
                  Beosztas nvarchar(100), Telefon nvarchar(50), Aktiv bit NOT NULL, CegId int NOT NULL
                );
                CREATE TABLE dbo.AspNetRoles (Id nvarchar(450) PRIMARY KEY, Name nvarchar(256), NormalizedName nvarchar(256), ConcurrencyStamp nvarchar(max));
                CREATE TABLE dbo.AspNetUserRoles (UserId nvarchar(450) NOT NULL, RoleId nvarchar(450) NOT NULL, PRIMARY KEY(UserId,RoleId));
                INSERT dbo.Cegek VALUES (1,1,2147483647),(2,1,2147483647);
                INSERT dbo.Ugyfelek VALUES (3,1);
                INSERT dbo.Meresek VALUES (4,3);
                INSERT dbo.AspNetUsers (Id,EmailConfirmed,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount,Letrehozva,Nev,Aktiv,CegId)
                  VALUES (N'user',0,0,0,0,0,SYSUTCDATETIME(),N'Teszt',1,1);
                INSERT dbo.AspNetRoles (Id,Name,NormalizedName) VALUES (N'u',N'Felhasznalo',N'FELHASZNALO'),(N'ai',N'Ai',N'AI');
                INSERT dbo.AspNetUserRoles VALUES (N'user',N'u');
                """);
            var migration = FindMigration();
            await Execute(db.ConnectionString, await File.ReadAllTextAsync(migration));
            await Execute(db.ConnectionString, "INSERT dbo.MeresVerziok (MeresId,CegId,Verzioszam,Letrehozva,LetrehozoId,PillanatkepJson) VALUES (4,1,1,SYSUTCDATETIME(),N'user',N'{}')");
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddDbContext<CrmDbContext>(o => o.UseSqlServer(db.ConnectionString));
            services.AddIdentityCore<Felhasznalo>().AddRoles<IdentityRole>().AddEntityFrameworkStores<CrmDbContext>();
            using var provider = services.BuildServiceProvider();
            var options = new DbContextOptionsBuilder<CrmDbContext>().UseSqlServer(db.ConnectionString).Options;
            var auth = new FakeAuth();
            var service = new MeresVerzioWebService(auth, provider.GetRequiredService<IServiceScopeFactory>(), new Factory(options));
            Assert.AreEqual(1, (await service.ListaAsync(4)).Count);
            await Execute(db.ConnectionString, "UPDATE dbo.Cegek SET AktivModulok=0 WHERE Id=1");
            Assert.AreEqual(0, (await service.ListaAsync(4)).Count);
            await Execute(db.ConnectionString, "UPDATE dbo.Cegek SET AktivModulok=2147483647 WHERE Id=1; UPDATE dbo.AspNetUsers SET Aktiv=0 WHERE Id=N'user'");
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.ListaAsync(4));
            await Execute(db.ConnectionString, "UPDATE dbo.AspNetUsers SET Aktiv=1 WHERE Id=N'user'; INSERT dbo.AspNetUserRoles VALUES (N'user',N'ai')");
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.ListaAsync(4));
            await Execute(db.ConnectionString, "DELETE dbo.AspNetUserRoles WHERE RoleId=N'ai'; UPDATE dbo.Ugyfelek SET CegId=2 WHERE Id=3");
            Assert.AreEqual(0, (await service.ListaAsync(4)).Count);
            await Execute(db.ConnectionString, "INSERT dbo.FelhasznaloCegek VALUES (N'user',2)");
            Assert.AreEqual(1, (await service.ListaAsync(4)).Count);
            var deletion = new MeresMasolatTorlesWebService(auth, provider.GetRequiredService<IServiceScopeFactory>(), new Factory(options), NullLogger<MeresService>.Instance);
            Assert.IsFalse(await deletion.IsAdminAsync());
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => deletion.TorlesAsync(4));
            await Execute(db.ConnectionString, "INSERT dbo.AspNetRoles (Id,Name,NormalizedName) VALUES (N'admin',N'Admin',N'ADMIN'); INSERT dbo.AspNetUserRoles VALUES (N'user',N'admin')");
            Assert.IsTrue(await deletion.IsAdminAsync());
            await Execute(db.ConnectionString, "INSERT dbo.AspNetUserRoles VALUES (N'user',N'ai')");
            Assert.IsFalse(await deletion.IsAdminAsync());
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => deletion.TorlesAsync(4));
            await Execute(db.ConnectionString, "DELETE dbo.AspNetUserRoles WHERE RoleId IN (N'ai',N'admin')");
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => deletion.TorlesAsync(4));
            auth.Principal = new ClaimsPrincipal(new ClaimsIdentity());
            Assert.IsFalse(await deletion.IsAdminAsync());
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => deletion.TorlesAsync(4));
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.ListaAsync(4));
        }
        finally
        {
            if (created) await Execute(master.ConnectionString, $"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]");
        }
    }

    private sealed class FakeAuth : AuthenticationStateProvider
    {
        public ClaimsPrincipal Principal { get; set; } = new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "user")], "test"));
        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(Principal));
    }
    private sealed class Factory(DbContextOptions<CrmDbContext> options) : IDbContextFactory<CrmDbContext>
    {
        public CrmDbContext CreateDbContext() => new(options);
    }
    private static async Task Execute(string connection, string sql)
    {
        await using var c = new SqlConnection(connection);
        await c.OpenAsync();
        await using var command = new SqlCommand(sql, c);
        await command.ExecuteNonQueryAsync();
    }
    private static string FindMigration()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var file = Path.Combine(dir.FullName, "BiztvillCRM.Data", "MeresVerzio_Migration.sql");
            if (File.Exists(file)) return file;
        }
        throw new FileNotFoundException("A verziómigráció nem található.");
    }
}
