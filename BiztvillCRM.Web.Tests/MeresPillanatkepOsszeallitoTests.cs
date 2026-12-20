using System.Text;
using System.Text.Json;
using BiztvillCRM.Services;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MeresPillanatkepOsszeallitoTests
{
    [TestMethod]
    public async Task MegorziAMerestMellekleteketEsFajlokTartalmat()
    {
        var root = Path.Combine(Path.GetTempPath(), $"BiztvillCRM-Pillanatkep-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var storage = new FileStorageService(root, NullLogger<FileStorageService>.Instance);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("eredeti"));
            var path = await storage.SaveHitelesitesFileAsync(stream, "teszt.pdf", "ceg", "ugyfel", "kulso", [".pdf"]);
            Assert.IsNotNull(path);
            var meres = new Meres { Id = 42, UgyfelId = 2, TelephelyId = 3, MeresTipusId = 4, MeresStatusz = MeresStatusz.Elvegezve, JegyzokonyvAdatokJson = "{\"ismeretlen\":123}", KulsoJegyzokonyvPaths = JsonSerializer.Serialize(new[] { path }), Tagek = [new MeresTag { Id = 7, Nev = "fontos", Szin = "#123456" }] };
            var child = new Meres { Id = 11, VillamNemNormaAdatokJson = JsonSerializer.Serialize(new { FenykepPaths = new[] { path } }) };
            var melleklet = new MellekletJegyzokonyv { Id = 5, MeresId = 42, Tipus = "HVM", AdatokJson = "{\"adat\":1}", MellekletMeresId = 11, MellekletMeres = child };

            var snapshot = await new MeresPillanatkepOsszeallito(storage).OsszeallitAsync(meres, [melleklet]);
            meres.Megjegyzes = "módosult";
            meres.Tagek[0].Nev = "más";
            melleklet.AdatokJson = "{}";
            Assert.AreEqual(42, snapshot.Meres.Id);
            Assert.IsNull(snapshot.Meres.Megjegyzes);
            Assert.AreEqual("{\"ismeretlen\":123}", snapshot.Meres.JegyzokonyvAdatokJson);
            Assert.AreEqual("fontos", snapshot.Meres.Tagek[0].Nev);
            Assert.AreEqual("{\"adat\":1}", snapshot.Mellekletek[0].AdatokJson);
            Assert.AreEqual(11, snapshot.Mellekletek[0].MellekletMeres!.Id);
            Assert.AreEqual(1, snapshot.Fajlok.Count);
            Assert.AreEqual("eredeti", Encoding.UTF8.GetString(snapshot.Fajlok[0].Tartalom));
            var roundTrip = JsonSerializer.Deserialize<MeresPillanatkep>(JsonSerializer.Serialize(snapshot));
            Assert.IsNotNull(roundTrip);
            CollectionAssert.AreEqual(snapshot.Fajlok[0].Tartalom, roundTrip.Fajlok[0].Tartalom);
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public void RegiPillanatkepPdfMezoNelkulIsBeolvashato()
    {
        var snapshot = new MeresPillanatkep(1,
            new MeresPillanatkepAdat(42, DateTime.UnixEpoch, null, 2, 3, null, null, 4, DateTime.UnixEpoch,
                null, null, MeresStatusz.Elvegezve, null, null, null, true, null, []), [], []);
        var json = JsonSerializer.Serialize(snapshot);
        using var document = JsonDocument.Parse(json);
        var legacyJson = JsonSerializer.Serialize(document.RootElement.EnumerateObject()
            .Where(p => p.Name != nameof(MeresPillanatkep.KiadottPdf))
            .ToDictionary(p => p.Name, p => p.Value.Clone()));

        var restored = JsonSerializer.Deserialize<MeresPillanatkep>(legacyJson);

        Assert.IsNotNull(restored);
        Assert.IsNull(restored.KiadottPdf);
        Assert.IsFalse(MeresVerzioRogzito.ElfogadhatoPdfFejlecEsMeret(Encoding.ASCII.GetBytes("not a pdf")));
    }

    [TestMethod]
    public async Task HianyzoVagyErvenytelenMellekletEsetenNemKeszitPillanatkepet()
    {
        var root = Path.Combine(Path.GetTempPath(), $"BiztvillCRM-Pillanatkep-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var service = new MeresPillanatkepOsszeallito(new FileStorageService(root, NullLogger<FileStorageService>.Instance));
            var meres = new Meres { Id = 1, KulsoJegyzokonyvPaths = "[\"missing.pdf\"]" };
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.OsszeallitAsync(meres, []));
            meres.KulsoJegyzokonyvPaths = "[\"..\\\\outside.pdf\"]";
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.OsszeallitAsync(meres, []));
            meres.KulsoJegyzokonyvPaths = "not-json";
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.OsszeallitAsync(meres, []));
            meres.KulsoJegyzokonyvPaths = null;
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.OsszeallitAsync(meres, [new MellekletJegyzokonyv { MeresId = 1, MellekletMeresId = 22 }]));
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.OsszeallitAsync(meres, [new MellekletJegyzokonyv { MeresId = 2 }]));
        }
        finally { Directory.Delete(root, true); }
    }
}
