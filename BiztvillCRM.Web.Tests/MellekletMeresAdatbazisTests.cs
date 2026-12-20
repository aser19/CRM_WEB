using BiztvillCRM.Data;
using BiztvillCRM.Services;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MellekletMeresAdatbazisTests
{
    [TestMethod]
    public async Task ParhuzamosLetrehozasEsHibaEsetenAtomiKapcsolat()
    {
        var configuredConnection = Environment.GetEnvironmentVariable("CRM_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(configuredConnection))
        {
            Assert.Inconclusive("Az elkülönített SQL Server teszthez a CRM_TEST_SQLSERVER kapcsolat szükséges.");
            return;
        }

        var master = new SqlConnectionStringBuilder(configuredConnection) { InitialCatalog = "master", Pooling = false };
        var databaseName = $"CRM_MellekletTest_{Guid.NewGuid():N}";
        var database = new SqlConnectionStringBuilder(master.ConnectionString) { InitialCatalog = databaseName };
        var created = false;
        try
        {
            await FuttatAsync(master.ConnectionString, $"CREATE DATABASE [{databaseName}]");
            created = true;
            await FuttatAsync(database.ConnectionString, """
                CREATE TABLE dbo.Meresek (
                    Id int IDENTITY PRIMARY KEY, Letrehozva datetime2 NOT NULL, Modositva datetime2 NULL,
                    UgyfelId int NOT NULL, TelephelyId int NOT NULL, HelyisegId int NULL,
                    KibocsatoCegId int NULL, MeresTipusId int NOT NULL, Datum datetime2 NOT NULL,
                    KovetkezoDatum datetime2 NULL, Eredmeny nvarchar(500) NULL, MeresStatusz int NOT NULL,
                    Megjegyzes nvarchar(1000) NULL, JegyzokonyvAdatokJson nvarchar(max) NULL,
                    VillamNemNormaAdatokJson nvarchar(max) NULL, Aktiv bit NOT NULL, KulsoJegyzokonyvPaths nvarchar(max) NULL
                );
                CREATE TABLE dbo.MellekletJegyzokonyvek (
                    Id int IDENTITY PRIMARY KEY, Letrehozva datetime2 NOT NULL, Modositva datetime2 NULL,
                    MeresId int NOT NULL REFERENCES dbo.Meresek(Id), Tipus nvarchar(20) NOT NULL,
                    Szam nvarchar(100) NOT NULL, Statusz nvarchar(20) NOT NULL, AdatokJson nvarchar(max) NULL,
                    MellekletMeresId int NULL REFERENCES dbo.Meresek(Id),
                    CONSTRAINT CK_TesztHiba CHECK (MellekletMeresId IS NULL)
                );
                INSERT dbo.Meresek (Letrehozva,UgyfelId,TelephelyId,KibocsatoCegId,MeresTipusId,Datum,MeresStatusz,Aktiv,JegyzokonyvAdatokJson)
                    VALUES (SYSUTCDATETIME(),10,20,5,30,SYSUTCDATETIME(),1,1,N'{"CegId":5,"CegNev":"Ceg","CegCim":"Cim","VizsgalatTargya":"Targy","VizsgaltBerendezes":"Berendezes","Megrendelo":"Megrendelo","VizsgalatIdotartama":"2 ora","Megjegyzes":"Megjegyzes","Eredmeny":"NEM FELELT MEG"}');
                INSERT dbo.MellekletJegyzokonyvek (Letrehozva,MeresId,Tipus,Szam,Statusz)
                    VALUES (SYSUTCDATETIME(),1,N'AVK',N'J-1/AVK',N'Folyamatban');
                """);

            var options = new DbContextOptionsBuilder<CrmDbContext>().UseSqlServer(database.ConnectionString).Options;
            var service = new MellekletJegyzokonyvService(new Factory(options), new Tenant(), null!);
            await Assert.ThrowsExactlyAsync<DbUpdateException>(() => service.MellekletMeresLetrehozAsync(1, 40, new JegyzokonyvAdatok()));
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(1, await verify.Meresek.CountAsync());
                Assert.IsNull((await verify.MellekletJegyzokonyvek.SingleAsync()).MellekletMeresId);
            }
            await FuttatAsync(database.ConnectionString, "ALTER TABLE dbo.MellekletJegyzokonyvek DROP CONSTRAINT CK_TesztHiba;");
            var ids = await Task.WhenAll(
                service.MellekletMeresLetrehozAsync(1, 40, new JegyzokonyvAdatok()),
                service.MellekletMeresLetrehozAsync(1, 40, new JegyzokonyvAdatok()));
            Assert.AreEqual(ids[0], ids[1]);
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(2, await verify.Meresek.CountAsync());
                var link = await verify.MellekletJegyzokonyvek.SingleAsync();
                Assert.AreEqual(ids[0], link.MellekletMeresId);
                var child = await verify.Meresek.SingleAsync(m => m.Id == ids[0]);
                Assert.AreEqual(10, child.UgyfelId);
                Assert.AreEqual(20, child.TelephelyId);
                Assert.AreEqual(5, child.KibocsatoCegId);
                Assert.AreEqual(40, child.MeresTipusId);
                var adatok = System.Text.Json.JsonSerializer.Deserialize<JegyzokonyvAdatok>(child.JegyzokonyvAdatokJson!);
                Assert.IsNotNull(adatok);
                Assert.AreEqual("J-1/AVK", adatok.JegyzokonyvSzam);
                Assert.AreEqual(5, adatok.CegId);
                Assert.AreEqual("Ceg", adatok.CegNev);
                Assert.AreEqual("Cim", adatok.CegCim);
                Assert.AreEqual("Targy", adatok.VizsgalatTargya);
                Assert.AreEqual("Berendezes", adatok.VizsgaltBerendezes);
                Assert.AreEqual("Megrendelo", adatok.Megrendelo);
                Assert.AreEqual("2 ora", adatok.VizsgalatIdotartama);
                Assert.AreEqual("Megjegyzes", adatok.Megjegyzes);
                Assert.AreEqual("NEM FELELT MEG", adatok.Eredmeny);
            }
            var foAdatok = await service.GetFoAdatokMellekletMereshezAsync(ids[0]);
            Assert.IsNotNull(foAdatok);
            Assert.AreEqual("Targy", foAdatok.VizsgalatTargya);
            Assert.IsNull(await service.GetFoAdatokMellekletMereshezAsync(1));
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => service.LetrehozVagyFrissitAsync(ids[0], "SZI", "J-1/AVK/SZI"));
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(1, await verify.MellekletJegyzokonyvek.CountAsync());
            }
        }
        finally
        {
            if (created)
                await FuttatAsync(master.ConnectionString, $"ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{databaseName}];");
        }
    }

    private static async Task FuttatAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class Factory(DbContextOptions<CrmDbContext> options) : IDbContextFactory<CrmDbContext>
    {
        public CrmDbContext CreateDbContext() => new(options);
    }

    private sealed class Tenant : ITenantService
    {
        public int GetCurrentCegId() => 0;
        public string? GetCurrentUserId() => "test";
        public string? GetCurrentUserName() => "test";
        public bool IsInRole(FelhasznaloSzerepkor role) => false;
        public Task<List<int>> GetElerhhetoCegIdsAsync() => Task.FromResult(new List<int>());
    }
}
