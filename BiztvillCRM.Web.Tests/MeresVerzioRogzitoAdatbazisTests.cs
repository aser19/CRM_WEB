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
                CREATE TABLE dbo.Telephelyek (Id int NOT NULL PRIMARY KEY, UgyfelId int NOT NULL, Nev nvarchar(200) NOT NULL, Cim nvarchar(500) NOT NULL);
                INSERT dbo.Telephelyek VALUES (5,3,N'Régi',N'Régi cím'),(6,3,N'Új',N'Új cím'),(8,999,N'Idegen',N'Idegen cím');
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
            var service = new MeresService(new Factory(options), new Tenant("user", [1]), null!, recorder, NullLogger<MeresService>.Instance);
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
                var sziJson = JsonDocument.Parse(moved.Single(m => m.Id == 12).JegyzokonyvAdatokJson!);
                Assert.AreEqual(1, sziJson.RootElement.GetProperty("szi").GetInt32());
                Assert.AreEqual("Új - Új cím", sziJson.RootElement.GetProperty("VizsgalatHelye").GetString());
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

            var deleteMigration = await File.ReadAllTextAsync(MigrationPath("MeresMasolatTorles_Migration.sql"));
            await Execute(database.ConnectionString, deleteMigration);
            await Execute(database.ConnectionString, deleteMigration);
            await Assert.ThrowsExactlyAsync<SqlException>(() => Execute(database.ConnectionString, "DELETE dbo.MeresVerziok WHERE MeresId=4"));
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.MasolatVeglegesTorleseAsync(4));
            var adminService = new MeresService(new Factory(options), new Tenant("admin", [1], true), null!, recorder, NullLogger<MeresService>.Instance);
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => adminService.MasolatVeglegesTorleseAsync(13));
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET Megjegyzes=N'- COPY  ' WHERE Id=4");
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => adminService.MasolatVeglegesTorleseAsync(4));
            await Execute(database.ConnectionString, "DELETE dbo.MellekletJegyzokonyvek WHERE Id=15; CREATE TABLE dbo.TorlesAkadaly (MeresId int NOT NULL REFERENCES dbo.Meresek(Id)); INSERT dbo.TorlesAkadaly VALUES (4);");
            await Assert.ThrowsExactlyAsync<DbUpdateException>(() => adminService.MasolatVeglegesTorleseAsync(4));
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(7, await verify.MeresVerziok.CountAsync());
                Assert.AreEqual(2, await verify.MellekletJegyzokonyvek.CountAsync(m => m.MeresId == 4));
                Assert.AreEqual(3, await verify.Meresek.CountAsync(m => m.Id == 4 || m.Id == 7 || m.Id == 12));
            }
            await Execute(database.ConnectionString, "DROP TABLE dbo.TorlesAkadaly");
            await adminService.MasolatVeglegesTorleseAsync(4);
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(0, await verify.MeresVerziok.CountAsync(v => v.MeresId == 4));
                Assert.AreEqual(0, await verify.MellekletJegyzokonyvek.CountAsync(m => m.MeresId == 4));
                Assert.AreEqual(0, await verify.Meresek.CountAsync(m => m.Id == 4 || m.Id == 7 || m.Id == 12));
                Assert.AreEqual(1, await verify.Meresek.CountAsync(m => m.Id == 13));
            }

            await Execute(database.ConnectionString, """
                INSERT dbo.Meresek (Id,Letrehozva,UgyfelId,TelephelyId,MeresTipusId,Datum,MeresStatusz,Aktiv,JegyzokonyvAdatokJson)
                  VALUES (20,SYSUTCDATETIME(),3,6,6,SYSUTCDATETIME(),2,1,N'{"VizsgalatHelye":"Új cím","Munkaszam":"J-2"}'),
                         (21,SYSUTCDATETIME(),3,6,8,SYSUTCDATETIME(),1,1,N'{"VizsgalatHelye":"Régi cím","SziSorok":[{"PeN":"1980"}]}'),
                         (25,SYSUTCDATETIME(),3,6,8,SYSUTCDATETIME(),1,1,N'{"VizsgalatHelye":"Régi cím","AvkSorok":[{"Sorsz":1}]}');
                INSERT dbo.MellekletJegyzokonyvek VALUES
                  (22,SYSUTCDATETIME(),NULL,20,N'HVM',N'J-2/HVM',N'Kesz',N'{"MeresHelye":"Régi cím","MeresiPontok":[1]}',NULL),
                  (23,SYSUTCDATETIME(),NULL,20,N'SZI',N'J-2/SZI',N'Kesz',N'{"VizsgalatHelye":"Régi cím","SziSorok":[{"PeN":"1980"}]}',21),
                  (24,SYSUTCDATETIME(),NULL,20,N'AVK',N'J-2/AVK',N'Kesz',N'{"VizsgalatHelye":"Régi cím"}',25),
                  (26,SYSUTCDATETIME(),NULL,20,N'EGYEB',N'J-2/EGYEB',N'Kesz',N'{"Helyszin":"Egyedi"}',NULL);
                """);
            var unauthorized = new MeresService(new Factory(options), new Tenant("other", [2]), null!, recorder, NullLogger<MeresService>.Instance);
            await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => unauthorized.MellekletekHelyszinenekJavitasaAsync(20, "Új cím"));
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.MellekletekHelyszinenekJavitasaAsync(20, "Elavult cím"));
            await Execute(database.ConnectionString, "UPDATE dbo.MellekletJegyzokonyvek SET AdatokJson=N'{hibás' WHERE Id=23");
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.MellekletekHelyszinenekJavitasaAsync(20, "Új cím"));
            await using (var verify = new CrmDbContext(options))
            {
                Assert.AreEqual(0, await verify.MeresVerziok.CountAsync(v => v.MeresId == 20));
                using var hvm = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 22)).AdatokJson!);
                Assert.AreEqual("Régi cím", hvm.RootElement.GetProperty("MeresHelye").GetString());
            }
            await Execute(database.ConnectionString, "UPDATE dbo.MellekletJegyzokonyvek SET AdatokJson=N'{\"VizsgalatHelye\":\"Régi cím\",\"SziSorok\":[{\"PeN\":\"1980\"}]}' WHERE Id=23");
            await service.MellekletekHelyszinenekJavitasaAsync(20, "Új cím");
            await using (var verify = new CrmDbContext(options))
            {
                var version = await verify.MeresVerziok.SingleAsync(v => v.MeresId == 20);
                var snapshot = JsonSerializer.Deserialize<MeresPillanatkep>(version.PillanatkepJson)!;
                using var oldHvm = JsonDocument.Parse(snapshot.Mellekletek.Single(m => m.Id == 22).AdatokJson!);
                Assert.AreEqual("Régi cím", oldHvm.RootElement.GetProperty("MeresHelye").GetString());
                using var hvm = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 22)).AdatokJson!);
                using var szi = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 23)).AdatokJson!);
                using var child = JsonDocument.Parse((await verify.Meresek.SingleAsync(m => m.Id == 21)).JegyzokonyvAdatokJson!);
                Assert.AreEqual("Új cím", hvm.RootElement.GetProperty("MeresHelye").GetString());
                Assert.AreEqual(1, hvm.RootElement.GetProperty("MeresiPontok")[0].GetInt32());
                Assert.AreEqual("Új cím", szi.RootElement.GetProperty("VizsgalatHelye").GetString());
                Assert.AreEqual("1980", szi.RootElement.GetProperty("SziSorok")[0].GetProperty("PeN").GetString());
                Assert.AreEqual("Új cím", child.RootElement.GetProperty("VizsgalatHelye").GetString());
                using var avk = JsonDocument.Parse((await verify.Meresek.SingleAsync(m => m.Id == 25)).JegyzokonyvAdatokJson!);
                Assert.AreEqual("Új cím", avk.RootElement.GetProperty("VizsgalatHelye").GetString());
                Assert.AreEqual(1, avk.RootElement.GetProperty("AvkSorok")[0].GetProperty("Sorsz").GetInt32());
                Assert.AreEqual("{\"Helyszin\":\"Egyedi\"}", (await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 26)).AdatokJson);
            }
            await Execute(database.ConnectionString, "UPDATE dbo.Meresek SET MeresStatusz=1 WHERE Id=20");
            await service.MentesJegyzokonyvAdatokkalEsStatuszAsync(20, new BiztvillCRM.Shared.Models.JegyzokonyvAdatok { VizsgalatHelye = "Másik cím" },
                BiztvillCRM.Shared.Enums.MeresStatusz.Folyamatban, null);
            await using (var verify = new CrmDbContext(options))
            {
                using var hvm = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 22)).AdatokJson!);
                using var szi = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 23)).AdatokJson!);
                using var child = JsonDocument.Parse((await verify.Meresek.SingleAsync(m => m.Id == 21)).JegyzokonyvAdatokJson!);
                Assert.AreEqual("Másik cím", hvm.RootElement.GetProperty("MeresHelye").GetString());
                Assert.AreEqual("Másik cím", szi.RootElement.GetProperty("VizsgalatHelye").GetString());
                Assert.AreEqual("Másik cím", child.RootElement.GetProperty("VizsgalatHelye").GetString());
            }
            await Execute(database.ConnectionString, "UPDATE dbo.MellekletJegyzokonyvek SET AdatokJson=N'{\"MeresHelye\":\"Egyedi cím\"}' WHERE Id=22");
            await service.MentesJegyzokonyvAdatokkalAsync(20, new BiztvillCRM.Shared.Models.JegyzokonyvAdatok { VizsgalatHelye = "Másik cím" });
            await using (var verify = new CrmDbContext(options))
            {
                using var hvm = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 22)).AdatokJson!);
                Assert.AreEqual("Egyedi cím", hvm.RootElement.GetProperty("MeresHelye").GetString());
            }
            await service.MentesJegyzokonyvAdatokkalAsync(20, new BiztvillCRM.Shared.Models.JegyzokonyvAdatok { VizsgalatHelye = "Harmadik cím" });
            BiztvillCRM.Shared.Models.Meres friss;
            await using (var verify = new CrmDbContext(options))
            {
                using var szi = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 23)).AdatokJson!);
                Assert.AreEqual("Harmadik cím", szi.RootElement.GetProperty("VizsgalatHelye").GetString());
                friss = await verify.Meresek.AsNoTracking().SingleAsync(m => m.Id == 20);
            }
            friss.JegyzokonyvAdatokJson = "{\"VizsgalatHelye\":\"Negyedik cím\"}";
            await service.UpdateAsync(friss);
            await using (var verify = new CrmDbContext(options))
            {
                using var hvm = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 22)).AdatokJson!);
                using var szi = JsonDocument.Parse((await verify.MellekletJegyzokonyvek.SingleAsync(m => m.Id == 23)).AdatokJson!);
                Assert.AreEqual("Negyedik cím", hvm.RootElement.GetProperty("MeresHelye").GetString());
                Assert.AreEqual("Negyedik cím", szi.RootElement.GetProperty("VizsgalatHelye").GetString());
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

    private sealed class Tenant(string? userId, List<int> cegIds, bool admin = false) : BiztvillCRM.Services.Interfaces.ITenantService
    {
        public int GetCurrentCegId() => cegIds.FirstOrDefault();
        public string? GetCurrentUserId() => userId;
        public string? GetCurrentUserName() => userId;
        public bool IsInRole(BiztvillCRM.Shared.Enums.FelhasznaloSzerepkor role) => admin && role == BiztvillCRM.Shared.Enums.FelhasznaloSzerepkor.Admin;
        public Task<List<int>> GetElerhhetoCegIdsAsync() => Task.FromResult(cegIds);
    }

    private static async Task Execute(string connection, string sql)
    {
        await using var c = new SqlConnection(connection);
        await c.OpenAsync();
        await using var command = new SqlCommand(sql, c);
        await command.ExecuteNonQueryAsync();
    }
    private static string MigrationPath(string fileName = "MeresVerzio_Migration.sql")
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "BiztvillCRM.Data", fileName);
            if (File.Exists(path)) return path;
        }
        throw new FileNotFoundException("A migráció nem található.", fileName);
    }
}
