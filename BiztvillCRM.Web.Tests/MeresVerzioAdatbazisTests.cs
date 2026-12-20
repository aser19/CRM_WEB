using System.Data;
using System.Text.Json;
using BiztvillCRM.Data;
using BiztvillCRM.Services;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MeresVerzioAdatbazisTests
{
    [TestMethod]
    public async Task MigracioIsmetelhetoEsAVerziokCsakHozzafuzhetok()
    {
        var configuredConnection = Environment.GetEnvironmentVariable("CRM_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(configuredConnection))
        {
            Assert.Inconclusive("Az elkülönített SQL Server teszthez a CRM_TEST_SQLSERVER kapcsolat szükséges.");
            return;
        }

        var master = new SqlConnectionStringBuilder(configuredConnection) { InitialCatalog = "master", Pooling = false };
        var databaseName = $"CRM_MeresVerzioTest_{Guid.NewGuid():N}";
        var testDatabase = new SqlConnectionStringBuilder(master.ConnectionString) { InitialCatalog = databaseName };
        var created = false;
        try
        {
            await FuttatAsync(master.ConnectionString, $"CREATE DATABASE [{databaseName}]");
            created = true;
            await FuttatAsync(testDatabase.ConnectionString, "CREATE TABLE dbo.Meresek (Id int NOT NULL PRIMARY KEY); CREATE TABLE dbo.Cegek (Id int NOT NULL PRIMARY KEY); INSERT dbo.Meresek VALUES (1); INSERT dbo.Cegek VALUES (1);");
            var migration = await File.ReadAllTextAsync(MigracioUtvonal());
            await FuttatAsync(testDatabase.ConnectionString, migration);
            await FuttatAsync(testDatabase.ConnectionString, migration);

            var options = new DbContextOptionsBuilder<CrmDbContext>().UseSqlServer(testDatabase.ConnectionString).Options;
            await using (var context = new CrmDbContext(options))
            {
                context.MeresVerziok.Add(new MeresVerzio { MeresId = 1, CegId = 1, Verzioszam = 1, Letrehozva = DateTime.UtcNow, LetrehozoId = "teszt", PillanatkepJson = "{}" });
                await context.SaveChangesAsync();
                Assert.AreEqual(1, await context.MeresVerziok.CountAsync());
            }

            await SqlHibaAsync(testDatabase.ConnectionString, "UPDATE dbo.MeresVerziok SET PillanatkepJson = N'{}' WHERE MeresId = 1", 51000);
            await SqlHibaAsync(testDatabase.ConnectionString, "DELETE dbo.MeresVerziok WHERE MeresId = 1", 51000);
            await SqlHibaAsync(testDatabase.ConnectionString, "DELETE dbo.Meresek WHERE Id = 1", 547);
            await SqlHibaAsync(testDatabase.ConnectionString, "DELETE dbo.Cegek WHERE Id = 1", 547);
            await SqlHibaAsync(testDatabase.ConnectionString, "INSERT dbo.MeresVerziok (MeresId,CegId,Verzioszam,Letrehozva,LetrehozoId,PillanatkepJson) VALUES (1,1,1,SYSUTCDATETIME(),N'teszt',N'{}')", 2601);
            await SqlHibaAsync(testDatabase.ConnectionString, "INSERT dbo.MeresVerziok (MeresId,CegId,Verzioszam,Letrehozva,LetrehozoId,PillanatkepJson) VALUES (1,1,2,SYSUTCDATETIME(),N'teszt',N'hibás JSON')", 547);
            await SqlHibaAsync(testDatabase.ConnectionString, "INSERT dbo.MeresVerziok (MeresId,CegId,Verzioszam,Letrehozva,LetrehozoId,PillanatkepJson) VALUES (1,1,0,SYSUTCDATETIME(),N'teszt',N'{}')", 547);
            await SqlHibaAsync(testDatabase.ConnectionString, "INSERT dbo.MeresVerziok (MeresId,CegId,Verzioszam,Letrehozva,LetrehozoId,PillanatkepJson) VALUES (1,1,2,SYSUTCDATETIME(),N' ',N'{}')", 547);
        }
        finally
        {
            if (created)
                await FuttatAsync(master.ConnectionString, $"ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}];");
        }
    }

    [TestMethod]
    public async Task TaroloTranzakciosEsParhuzamosVerzioszamozas()
    {
        var configuredConnection = Environment.GetEnvironmentVariable("CRM_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(configuredConnection))
        {
            Assert.Inconclusive("Az elkülönített SQL Server teszthez a CRM_TEST_SQLSERVER kapcsolat szükséges.");
            return;
        }

        var master = new SqlConnectionStringBuilder(configuredConnection) { InitialCatalog = "master", Pooling = false };
        var databaseName = $"CRM_MeresVerzioTest_{Guid.NewGuid():N}";
        var database = new SqlConnectionStringBuilder(master.ConnectionString) { InitialCatalog = databaseName };
        var created = false;
        try
        {
            await FuttatAsync(master.ConnectionString, $"CREATE DATABASE [{databaseName}]");
            created = true;
            await FuttatAsync(database.ConnectionString, "CREATE TABLE dbo.Cegek (Id int NOT NULL PRIMARY KEY); CREATE TABLE dbo.Ugyfelek (Id int NOT NULL PRIMARY KEY, CegId int NOT NULL); CREATE TABLE dbo.Meresek (Id int NOT NULL PRIMARY KEY, UgyfelId int NOT NULL); INSERT dbo.Cegek VALUES (1), (2); INSERT dbo.Ugyfelek VALUES (3,1); INSERT dbo.Meresek VALUES (4,3);");
            await FuttatAsync(database.ConnectionString, await File.ReadAllTextAsync(MigracioUtvonal()));
            var options = new DbContextOptionsBuilder<CrmDbContext>().UseSqlServer(database.ConnectionString).Options;
            var snapshot = new MeresPillanatkep(1, new MeresPillanatkepAdat(4, DateTime.UnixEpoch, null, 3, 5, null, null, 6, DateTime.UnixEpoch, null, null, MeresStatusz.Elvegezve, null, "{\"x\":1}", null, true, null, []), [], [new MeresPillanatkepFajl("teszt.pdf", [1, 2, 3])]);
            var tarolo = new MeresVerzioTarolo();

            await using (var context = new CrmDbContext(options))
            {
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => tarolo.HozzafuzAsync(context, snapshot, 1, "user"));
                await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => tarolo.HozzafuzAsync(context, snapshot, 1, "user"));
                await tx.RollbackAsync();
            }
            await using (var context = new CrmDbContext(options))
            {
                await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => tarolo.HozzafuzAsync(context, snapshot, 2, "user"));
                await Assert.ThrowsExactlyAsync<ArgumentException>(() => tarolo.HozzafuzAsync(context, snapshot, 1, " "));
                var idegen = snapshot with { Meres = snapshot.Meres with { UgyfelId = 99 } };
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => tarolo.HozzafuzAsync(context, idegen, 1, "user"));
                var pending = new MeresVerzio { MeresId = 4, CegId = 1, Verzioszam = 123, LetrehozoId = "user", PillanatkepJson = "{}" };
                context.MeresVerziok.Add(pending);
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => tarolo.HozzafuzAsync(context, snapshot, 1, "user"));
                context.Entry(pending).State = EntityState.Detached;
                var rolledBack = await tarolo.HozzafuzAsync(context, snapshot, 1, "user");
                Assert.AreEqual(1, rolledBack.Verzioszam);
                await tx.RollbackAsync();
            }
            await using (var first = new CrmDbContext(options))
            await using (var second = new CrmDbContext(options))
            {
                await using var firstTx = await first.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var firstVersion = await tarolo.HozzafuzAsync(first, snapshot, 1, "user");
                Assert.AreEqual(1, firstVersion.Verzioszam);
                await using var secondTx = await second.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                await second.Database.ExecuteSqlRawAsync("SET LOCK_TIMEOUT 300");
                var error = await Assert.ThrowsExactlyAsync<SqlException>(() => tarolo.HozzafuzAsync(second, snapshot, 1, "user"));
                Assert.AreEqual(1222, error.Number);
                await secondTx.RollbackAsync();
                await firstTx.CommitAsync();
            }
            async Task<int> Hozzafuz()
            {
                await using var context = new CrmDbContext(options);
                await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var verzio = await tarolo.HozzafuzAsync(context, snapshot, 1, "user");
                await tx.CommitAsync();
                return verzio.Verzioszam;
            }
            var versions = await Task.WhenAll(Hozzafuz(), Hozzafuz());
            CollectionAssert.AreEquivalent(new[] { 2, 3 }, versions);
            await using var verify = new CrmDbContext(options);
            var rows = await verify.MeresVerziok.OrderBy(v => v.Verzioszam).ToListAsync();
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("user", rows[0].LetrehozoId);
            var saved = JsonSerializer.Deserialize<MeresPillanatkep>(rows[0].PillanatkepJson);
            Assert.IsNotNull(saved);
            Assert.AreEqual("{\"x\":1}", saved.Meres.JegyzokonyvAdatokJson);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, saved.Fajlok[0].Tartalom);

            var factory = new Factory(options);
            var reader = new MeresVerzioOlvaso(factory, new Tenant("user", [1]));
            var listed = await reader.ListaAsync(4);
            CollectionAssert.AreEqual(new[] { 3, 2, 1 }, listed.Select(v => v.Verzioszam).ToArray());
            var detail = await reader.BetoltAsync(4, rows[0].Id);
            Assert.IsNotNull(detail);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, detail.Pillanatkep.Fajlok[0].Tartalom);
            Assert.IsNull(await reader.BetoltAsync(99, rows[0].Id));
            var denied = new MeresVerzioOlvaso(factory, new Tenant("user", [2]));
            Assert.AreEqual(0, (await denied.ListaAsync(4)).Count);
            Assert.IsNull(await denied.BetoltAsync(4, rows[0].Id));
            var ai = new MeresVerzioOlvaso(factory, new Tenant("ai", [1], ai: true));
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => ai.ListaAsync(4));
            var anonymous = new MeresVerzioOlvaso(factory, new Tenant(null, [1]));
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => anonymous.BetoltAsync(4, rows[0].Id));
            await FuttatAsync(database.ConnectionString, "UPDATE dbo.Ugyfelek SET CegId = 2 WHERE Id = 3;");
            Assert.AreEqual(0, (await reader.ListaAsync(4)).Count);
            Assert.AreEqual(0, (await denied.ListaAsync(4)).Count);
            var both = new MeresVerzioOlvaso(factory, new Tenant("user", [1, 2]));
            Assert.AreEqual(3, (await both.ListaAsync(4)).Count);
            Assert.AreEqual(3, (await new MeresVerzioOlvaso(factory, new Tenant("admin", [], admin: true)).ListaAsync(4)).Count);
            await FuttatAsync(database.ConnectionString, "INSERT dbo.MeresVerziok (MeresId,CegId,Verzioszam,Letrehozva,LetrehozoId,PillanatkepJson) VALUES (4,1,4,SYSUTCDATETIME(),N'user',N'{}')");
            var invalid = (await both.ListaAsync(4)).First();
            await Assert.ThrowsExactlyAsync<InvalidDataException>(() => both.BetoltAsync(4, invalid.Id));
        }
        finally
        {
            if (created)
                await FuttatAsync(master.ConnectionString, $"ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}];");
        }
    }

    private sealed class Factory(DbContextOptions<CrmDbContext> options) : IDbContextFactory<CrmDbContext>
    {
        public CrmDbContext CreateDbContext() => new(options);
    }

    private sealed class Tenant(string? userId, List<int> cegIds, bool admin = false, bool ai = false) : ITenantService
    {
        public int GetCurrentCegId() => cegIds.FirstOrDefault();
        public string? GetCurrentUserId() => userId;
        public string? GetCurrentUserName() => userId;
        public bool IsInRole(FelhasznaloSzerepkor role) => (admin && role == FelhasznaloSzerepkor.Admin) || (ai && role == FelhasznaloSzerepkor.Ai);
        public Task<List<int>> GetElerhhetoCegIdsAsync() => Task.FromResult(cegIds);
    }

    private static async Task SqlHibaAsync(string connectionString, string sql, int szam)
    {
        var error = await Assert.ThrowsExactlyAsync<SqlException>(() => FuttatAsync(connectionString, sql));
        Assert.AreEqual(szam, error.Number);
    }

    private static async Task FuttatAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static string MigracioUtvonal()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, "BiztvillCRM.Data", "MeresVerzio_Migration.sql");
            if (File.Exists(path)) return path;
        }
        throw new FileNotFoundException("A mérési verziók SQL-migrációja nem található a teszt munkakönyvtárában.");
    }
}
