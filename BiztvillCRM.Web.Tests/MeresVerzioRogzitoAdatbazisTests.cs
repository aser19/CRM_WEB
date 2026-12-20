using System.Data;
using System.Text;
using System.Text.Json;
using BiztvillCRM.Data;
using BiztvillCRM.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MeresVerzioRogzitoAdatbazisTests
{
    [TestMethod]
    public async Task LezartAllapotMellekletekPdfEsRollbackMegorzese()
    {
        var configured = Environment.GetEnvironmentVariable("CRM_TEST_SQLSERVER");
        if (string.IsNullOrWhiteSpace(configured)) { Assert.Inconclusive("Az elkülönített SQL Server teszthez a CRM_TEST_SQLSERVER kapcsolat szükséges."); return; }
        var master = new SqlConnectionStringBuilder(configured) { InitialCatalog = "master", Pooling = false };
        var name = $"CRM_VersionCaptureTest_{Guid.NewGuid():N}";
        var database = new SqlConnectionStringBuilder(master.ConnectionString) { InitialCatalog = name };
        var root = Path.Combine(Path.GetTempPath(), $"BiztvillCRM-VerzioRogzito-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var created = false;
        try
        {
            await Execute(master.ConnectionString, $"CREATE DATABASE [{name}]");
            created = true;
            await Execute(database.ConnectionString, """
                CREATE TABLE dbo.Cegek (Id int NOT NULL PRIMARY KEY);
                CREATE TABLE dbo.Ugyfelek (
                    Id int NOT NULL PRIMARY KEY, Letrehozva datetime2 NOT NULL, Modositva datetime2 NULL,
                    Nev nvarchar(200) NOT NULL, Adoszam nvarchar(50) NULL, Cim nvarchar(500) NULL,
                    Email nvarchar(200) NULL, Telefon nvarchar(50) NULL, Aktiv bit NOT NULL,
                    CegId int NOT NULL, UgyfelCsoportId int NULL
                );
                CREATE TABLE dbo.Telephelyek (Id int NOT NULL PRIMARY KEY, UgyfelId int NOT NULL);
                INSERT dbo.Telephelyek VALUES (5,3),(6,3),(8,999);
                CREATE TABLE dbo.Meresek (
                    Id int PRIMARY KEY, Letrehozva datetime2 NOT NULL, Modositva datetime2 NULL,
                    UgyfelId int NOT NULL, TelephelyId int NOT NULL, HelyisegId int NULL,
                    KibocsatoCegId int NULL, MeresTipusId int NOT NULL, Datum datetime2 NOT NULL,
                    KovetkezoDatum datetime2 NULL, Eredmeny nvarchar(500) NULL, MeresStatusz int NOT NULL,
                    Megjegyzes nvarchar(1000) NULL, JegyzokonyvAdatokJson nvarchar(max) NULL,
                    VillamNemNormaAdatokJson nvarchar(max) NULL, Aktiv bit NOT NULL, KulsoJegyzokonyvPaths nvarchar(max) NULL
                );
                CREATE TABLE dbo.MellekletJegyzokonyvek (
                    Id int PRIMARY KEY, Letrehozva datetime2 NOT NULL, Modositva datetime2 NULL,
                    MeresId int NOT NULL, Tipus nvarchar(20) NOT NULL, Szam nvarchar(100) NOT NULL,
                    Statusz nvarchar(20) NOT NULL, AdatokJson nvarchar(max) NULL, MellekletMeresId int NULL
                );
                CREATE TABLE dbo.MeresTagek (Id int PRIMARY KEY, Nev nvarchar(100) NOT NULL, Szin nvarchar(20) NOT NULL);
                CREATE TABLE dbo.MeresTagKapcsolatok (TagekId int NOT NULL, MeresId int NOT NULL, PRIMARY KEY(TagekId,MeresId));
                INSERT dbo.Cegek VALUES (1),(2);
                INSERT dbo.Ugyfelek (Id,Letrehozva,Nev,Aktiv,CegId) VALUES (3,SYSUTCDATETIME(),N'Teszt',1,1);
                INSERT dbo.Meresek (Id,Letrehozva,UgyfelId,TelephelyId,MeresTipusId,Datum,MeresStatusz,Aktiv,JegyzokonyvAdatokJson)
                  VALUES (4,SYSUTCDATETIME(),3,5,6,SYSUTCDATETIME(),2,1,N'{"fo":1}'), (7,SYSUTCDATETIME(),3,5,8,SYSUTCDATETIME(),2,1,N'{"avk":1}');
                INSERT dbo.MellekletJegyzokonyvek VALUES (9,SYSUTCDATETIME(),NULL,4,N'AVK',N'J/AVK',N'Kesz',N'{"m":1}',7);
                INSERT dbo.MeresTagek VALUES (10,N'eredeti',N'#123456');
                INSERT dbo.MeresTagKapcsolatok VALUES (10,4),(10,7);
                """);
            await Execute(database.ConnectionString, await File.ReadAllTextAsync(MigrationPath()));
            var options = new DbContextOptionsBuilder<CrmDbContext>().UseSqlServer(database.ConnectionString).Options;
            var storage = new FileStorageService(root, NullLogger<FileStorageService>.Instance);
            using var fileStream = new MemoryStream(Encoding.UTF8.GetBytes("melléklet"));
            var filePath = await storage.SaveFileAsync(fileStream, "kep.jpg", "ceg", "user", "kep", [".jpg"]);
            Assert.IsNotNull(filePath);
            var pathJson = JsonSerializer.Serialize(new[] { filePath });
            await using (var connection = new SqlConnection(database.ConnectionString))
            {
                await connection.OpenAsync();
                await using var command = new SqlCommand("UPDATE dbo.Meresek SET KulsoJegyzokonyvPaths=@path WHERE Id=4", connection);
                command.Parameters.AddWithValue("@path", pathJson);
                await command.ExecuteNonQueryAsync();
            }
            var recorder = new MeresVerzioRogzito(new MeresPillanatkepOsszeallito(storage), new MeresVerzioTarolo());
            var pdf = Encoding.ASCII.GetBytes("%PDF-1.4\n%%EOF");
            await using (var noTx = new CrmDbContext(options))
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => recorder.RogzitAsync(noTx, 4, 1, "user", pdf));
            await using (var context = new CrmDbContext(options))
            {
                await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                await Assert.ThrowsExactlyAsync<ArgumentException>(() => recorder.RogzitAsync(context, 4, 1, "user", [1, 2]));
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => recorder.RogzitAsync(context, 4, 2, "user", pdf));
                var version = await recorder.RogzitAsync(context, 4, 1, "user", pdf);
                Assert.AreEqual(1, version.Verzioszam);
                await tx.RollbackAsync();
            }
            await using (var context = new CrmDbContext(options))
            {
                Assert.AreEqual(0, await context.MeresVerziok.CountAsync());
                await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                await recorder.RogzitAsync(context, 4, 1, "user", pdf);
                await using var competitor = new SqlConnection(database.ConnectionString);
                await competitor.OpenAsync();
                await using var command = new SqlCommand("SET LOCK_TIMEOUT 300; UPDATE dbo.MellekletJegyzokonyvek SET AdatokJson=N'{}' WHERE Id=9", competitor);
                var locked = await Assert.ThrowsExactlyAsync<SqlException>(() => command.ExecuteNonQueryAsync());
                Assert.AreEqual(1222, locked.Number);
                await tx.CommitAsync();
            }
            await Execute(database.ConnectionString, "UPDATE dbo.MellekletJegyzokonyvek SET AdatokJson=N'{}' WHERE Id=9; UPDATE dbo.MeresTagek SET Nev=N'módosult' WHERE Id=10;");
            await using (var verify = new CrmDbContext(options))
            {
                var row = await verify.MeresVerziok.SingleAsync();
                var snapshot = JsonSerializer.Deserialize<MeresPillanatkep>(row.PillanatkepJson);
                Assert.IsNotNull(snapshot);
                Assert.AreEqual("{\"fo\":1}", snapshot.Meres.JegyzokonyvAdatokJson);
                Assert.AreEqual("eredeti", snapshot.Meres.Tagek[0].Nev);
                Assert.AreEqual("{\"m\":1}", snapshot.Mellekletek[0].AdatokJson);
                Assert.AreEqual("{\"avk\":1}", snapshot.Mellekletek[0].MellekletMeres!.JegyzokonyvAdatokJson);
                Assert.AreEqual("eredeti", snapshot.Mellekletek[0].MellekletMeres!.Tagek[0].Nev);
                Assert.AreEqual("melléklet", Encoding.UTF8.GetString(snapshot.Fajlok[0].Tartalom));
                CollectionAssert.AreEqual(pdf, snapshot.KiadottPdf);
            }
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET KulsoJegyzokonyvPaths=N'[\"missing.pdf\"]' WHERE Id=4");
            await using (var context = new CrmDbContext(options))
            {
                await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => recorder.RogzitAsync(context, 4, 1, "user", pdf));
                await tx.RollbackAsync();
                Assert.AreEqual(1, await context.MeresVerziok.CountAsync());
            }
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET KulsoJegyzokonyvPaths=NULL WHERE Id=4; INSERT dbo.MellekletJegyzokonyvek VALUES (11,SYSUTCDATETIME(),NULL,7,N'HVM',N'J/HVM',N'Kesz',NULL,NULL)");
            await using (var context = new CrmDbContext(options))
            {
                await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => recorder.RogzitAsync(context, 4, 1, "user", pdf));
                await tx.RollbackAsync();
                Assert.AreEqual(1, await context.MeresVerziok.CountAsync());
            }
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET MeresStatusz=1 WHERE Id=4");
            await using (var context = new CrmDbContext(options))
            {
                await using var tx = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => recorder.RogzitAsync(context, 4, 1, "user", pdf));
                await tx.RollbackAsync();
            }
            await Execute(database.ConnectionString, "DELETE dbo.MellekletJegyzokonyvek WHERE Id=11; UPDATE dbo.Meresek SET MeresStatusz=2 WHERE Id=4");
            var service = new MeresService(new Factory(options), new Tenant("user", [1]), null!, recorder);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.DeleteAsync(4));
            await service.StatuszFrissitesAsync(4, BiztvillCRM.Shared.Enums.MeresStatusz.Folyamatban, "frissített");
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.DeleteAsync(4));
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(2, await verify.MeresVerziok.CountAsync());
                var latest = await verify.MeresVerziok.OrderByDescending(v => v.Verzioszam).FirstAsync();
                var snapshot = JsonSerializer.Deserialize<MeresPillanatkep>(latest.PillanatkepJson);
                Assert.IsNotNull(snapshot);
                Assert.AreEqual(BiztvillCRM.Shared.Enums.MeresStatusz.Elvegezve, snapshot.Meres.MeresStatusz);
                Assert.IsNull(snapshot.KiadottPdf);
                Assert.AreEqual(BiztvillCRM.Shared.Enums.MeresStatusz.Folyamatban,
                    (await verify.Meresek.SingleAsync(m => m.Id == 4)).MeresStatusz);
            }
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET MeresStatusz=2 WHERE Id=4");
            var attachmentService = new MellekletJegyzokonyvService(new Factory(options), new Tenant("user", [1]), recorder);
            await attachmentService.StatuszFrissitesAsync(9, "Folyamatban");
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(3, await verify.MeresVerziok.CountAsync());
                var latest = await verify.MeresVerziok.OrderByDescending(v => v.Verzioszam).FirstAsync();
                var snapshot = JsonSerializer.Deserialize<MeresPillanatkep>(latest.PillanatkepJson);
                Assert.IsNotNull(snapshot);
                Assert.AreEqual(BiztvillCRM.Shared.Enums.MeresStatusz.Elvegezve, snapshot.Meres.MeresStatusz);
                Assert.AreEqual("Kesz", snapshot.Mellekletek.Single(m => m.Id == 9).Statusz);
                Assert.AreEqual("Folyamatban", (await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 9)).Statusz);
            }
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET MeresStatusz=2 WHERE Id=4");
            await service.UpdateTagAsync(new BiztvillCRM.Shared.Models.MeresTag { Id = 10, Nev = "új név", Szin = "#654321" });
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(4, await verify.MeresVerziok.CountAsync());
                var snapshot = JsonSerializer.Deserialize<MeresPillanatkep>((await verify.MeresVerziok.OrderByDescending(v => v.Verzioszam).FirstAsync()).PillanatkepJson);
                Assert.IsNotNull(snapshot);
                Assert.AreEqual("módosult", snapshot.Meres.Tagek.Single(t => t.Id == 10).Nev);
            }
            await service.DeleteTagAsync(10);
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(5, await verify.MeresVerziok.CountAsync());
                var snapshot = JsonSerializer.Deserialize<MeresPillanatkep>((await verify.MeresVerziok.OrderByDescending(v => v.Verzioszam).FirstAsync()).PillanatkepJson);
                Assert.IsNotNull(snapshot);
                Assert.AreEqual("új név", snapshot.Meres.Tagek.Single(t => t.Id == 10).Nev);
                Assert.AreEqual(0, (await verify.Meresek.Include(m => m.Tagek).SingleAsync(m => m.Id == 4)).Tagek.Count);
            }

            await Execute(database.ConnectionString, """
                INSERT dbo.Meresek (Id,Letrehozva,UgyfelId,TelephelyId,HelyisegId,MeresTipusId,Datum,MeresStatusz,Aktiv,JegyzokonyvAdatokJson)
                  VALUES (12,SYSUTCDATETIME(),3,5,11,8,SYSUTCDATETIME(),1,1,N'{"szi":1}'),
                         (13,SYSUTCDATETIME(),3,5,11,8,SYSUTCDATETIME(),1,1,N'{"egyeb":1}');
                INSERT dbo.MellekletJegyzokonyvek VALUES (14,SYSUTCDATETIME(),NULL,4,N'SZI',N'J/SZI',N'Kesz',NULL,12);
                UPDATE dbo.Meresek SET HelyisegId=11 WHERE Id IN (4,7);
                """);
            BiztvillCRM.Shared.Models.Meres modositas;
            await using (var context = new CrmDbContext(options))
                modositas = await context.Meresek.AsNoTracking().SingleAsync(m => m.Id == 4);
            modositas.TelephelyId = 8;
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.UpdateAsync(modositas));
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(5, await verify.MeresVerziok.CountAsync());
                Assert.IsTrue(await verify.Meresek.Where(m => m.Id == 4 || m.Id == 7 || m.Id == 12).AllAsync(m => m.TelephelyId == 5));
            }
            modositas.TelephelyId = 6;
            await service.UpdateAsync(modositas);
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(6, await verify.MeresVerziok.CountAsync());
                var snapshot = JsonSerializer.Deserialize<MeresPillanatkep>((await verify.MeresVerziok.OrderByDescending(v => v.Verzioszam).FirstAsync()).PillanatkepJson);
                Assert.IsNotNull(snapshot);
                Assert.AreEqual(5, snapshot.Meres.TelephelyId);
                Assert.IsTrue(snapshot.Mellekletek.All(m => m.MellekletMeres!.TelephelyId == 5));
                var moved = await verify.Meresek.Where(m => m.Id == 4 || m.Id == 7 || m.Id == 12).ToListAsync();
                Assert.AreEqual(3, moved.Count);
                Assert.IsTrue(moved.All(m => m.TelephelyId == 6 && m.HelyisegId == null));
                Assert.AreEqual(5, (await verify.Meresek.SingleAsync(m => m.Id == 13)).TelephelyId);
                Assert.AreEqual("{\"szi\":1}", moved.Single(m => m.Id == 12).JegyzokonyvAdatokJson);
            }
            await service.MentesJegyzokonyvAdatokkalEsStatuszAsync(4, new BiztvillCRM.Shared.Models.JegyzokonyvAdatok(),
                BiztvillCRM.Shared.Enums.MeresStatusz.Folyamatban, "MEGFELELT", 3, 5);
            await using (var verify = new CrmDbContext(options))
            {
                Assert.IsTrue(await verify.Meresek.Where(m => m.Id == 4 || m.Id == 7 || m.Id == 12).AllAsync(m => m.TelephelyId == 5));
                Assert.AreEqual(7, await verify.MeresVerziok.CountAsync());
            }
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET TelephelyId=6 WHERE Id=12");
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.MentesJegyzokonyvAdatokkalAsync(
                4, new BiztvillCRM.Shared.Models.JegyzokonyvAdatok(), 3, 6));
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(5, (await verify.Meresek.SingleAsync(m => m.Id == 4)).TelephelyId);
                Assert.AreEqual(5, (await verify.Meresek.SingleAsync(m => m.Id == 7)).TelephelyId);
                Assert.AreEqual(6, (await verify.Meresek.SingleAsync(m => m.Id == 12)).TelephelyId);
            }
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET TelephelyId=5 WHERE Id=12");
            await service.MentesJegyzokonyvAdatokkalAsync(4, new BiztvillCRM.Shared.Models.JegyzokonyvAdatok(), 3, 6);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.MentesJegyzokonyvAdatokkalAsync(
                7, new BiztvillCRM.Shared.Models.JegyzokonyvAdatok(), 3, 5));
            await Execute(database.ConnectionString, "INSERT dbo.MellekletJegyzokonyvek VALUES (15,SYSUTCDATETIME(),NULL,13,N'AVK',N'Masik/AVK',N'Kesz',NULL,7)");
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.MentesJegyzokonyvAdatokkalAsync(
                4, new BiztvillCRM.Shared.Models.JegyzokonyvAdatok(), 3, 5));
            await using (var verify = new CrmDbContext(options))
            {
                Assert.IsTrue(await verify.Meresek.Where(m => m.Id == 4 || m.Id == 7 || m.Id == 12).AllAsync(m => m.TelephelyId == 6));
                Assert.AreEqual(5, (await verify.Meresek.SingleAsync(m => m.Id == 13)).TelephelyId);
                Assert.AreEqual(7, await verify.MeresVerziok.CountAsync());
            }
        }
        finally
        {
            if (created) await Execute(master.ConnectionString, $"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]");
            Directory.Delete(root, true);
        }
    }

    private sealed class Factory(DbContextOptions<CrmDbContext> options) : IDbContextFactory<CrmDbContext>
    {
        public CrmDbContext CreateDbContext() => new(options);
    }

    private sealed class Tenant(string? userId, List<int> cegIds) : BiztvillCRM.Services.Interfaces.ITenantService
    {
        public int GetCurrentCegId() => cegIds.FirstOrDefault();
        public string? GetCurrentUserId() => userId;
        public string? GetCurrentUserName() => userId;
        public bool IsInRole(BiztvillCRM.Shared.Enums.FelhasznaloSzerepkor role) => false;
        public Task<List<int>> GetElerhhetoCegIdsAsync() => Task.FromResult(cegIds);
    }

    private static async Task Execute(string connection, string sql)
    {
        await using var c = new SqlConnection(connection);
        await c.OpenAsync();
        await using var command = new SqlCommand(sql, c);
        await command.ExecuteNonQueryAsync();
    }
    private static string MigrationPath()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "BiztvillCRM.Data", "MeresVerzio_Migration.sql");
            if (File.Exists(path)) return path;
        }
        throw new FileNotFoundException("A verziómigráció nem található.");
    }
}
