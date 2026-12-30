using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Models;
using BiztvillCRM.Web.Services;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MeresiPontMinositesTests
{
    [TestMethod]
    public async Task EphPontMinositeseAValosMeresiErtekAlapjan()
    {
        var service = new MeresiPontMinositesService(new TesztVedelem());
        var pont = new MeresiPontSor { Modszer = "EPH", MertHurokimpedancia = 0.18m };
        await service.SzamolAsync(pont, "TN");
        Assert.AreEqual("MEGFELELT", pont.Minosites);
        Assert.IsFalse(pont.MinositesFigyelmeztetes);
        Assert.IsFalse(pont.PEFolytMegfelelt);
    }

    [DataTestMethod]
    [DataRow("1.99", "MEGFELELT", false)]
    [DataRow("2", "MEGFELELT", true)]
    [DataRow("10", "MEGFELELT", true)]
    [DataRow("10.01", "NEM FELELT MEG", false)]
    public async Task EphHatarertekek(string ertek, string vart, bool figyelmeztetes)
    {
        var service = new MeresiPontMinositesService(new TesztVedelem());
        var pont = new MeresiPontSor { Modszer = "EPH", MertHurokimpedancia = decimal.Parse(ertek, System.Globalization.CultureInfo.InvariantCulture) };
        await service.SzamolAsync(pont, "TN");
        Assert.AreEqual(vart, pont.Minosites);
        Assert.AreEqual(figyelmeztetes, pont.MinositesFigyelmeztetes);
    }

    [TestMethod]
    public async Task VedettPontMinositeseAUgyanazonVedelmiSzolgaltatasEredmenye()
    {
        var vedelem = new TesztVedelem();
        var service = new MeresiPontMinositesService(vedelem);
        var pont = new MeresiPontSor { Modszer = "I/1", TularamvedelemTipusa = "BE510000", MertHurokimpedancia = 0.58m };
        var vart = await vedelem.SzamolMinositestAsync("BE510000", 0.58m, null);
        await service.SzamolAsync(pont, "TN");
        Assert.AreEqual(vart, pont.Minosites);
        Assert.AreEqual("BE510000", vedelem.UtolsoNev);
        Assert.AreEqual(0.58m, vedelem.UtolsoErtek);
    }

    [TestMethod]
    public void MeresiJavaslatValidaljaABeagyazottAdatokatEsKorlatokat()
    {
        const string helyes = "{\"ugyfelId\":31,\"telephelyId\":111,\"meresTipusId\":5,\"datum\":\"2026-12-18\",\"meresiPontok\":[{\"megnevezes\":\"Dómakna\",\"mod\":\"EPH\",\"ertekOhm\":0.18}]}";
        var adat = (AiJavaslatService.MeresAdatok)AiJavaslatService.Olvas("meres", helyes);
        Assert.AreEqual(1, adat.MeresiPontok!.Count);
        Assert.AreEqual(0.18m, adat.MeresiPontok[0].ErtekOhm);
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", helyes.Replace("0.18", "-0.01")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", helyes.Replace("0.18", "100000.01")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", helyes.Replace("\"mod\":\"EPH\"", "\"mod\":\"EPH\",\"minosites\":\"MEGFELELT\"")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", helyes.Replace("\"meresiPontok\":", "\"avkSorok\":[{\"helye\":\"A\",\"polusszam\":\"2\",\"iDnMertL2\":\"5\"}],\"meresiPontok\":")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", helyes.Replace("\"meresiPontok\":", "\"avkSorok\":[{\"helye\":\"A\",\"iDnMertL1\":\"5\"}],\"meresiPontok\":")));
        adat.MeresiPontok = Enumerable.Range(0, 301).Select(_ => new AiJavaslatService.MeresiPontAdat { Megnevezes = "X", Mod = "EPH" }).ToList();
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", JsonSerializer.Serialize(adat)));
    }

    [TestMethod]
    public void HordozhatoJavaslatValidalasEsSzerkesztoAdatok()
    {
        const string json = "{\"ugyfelId\":1,\"telephelyId\":2,\"meresTipusId\":3,\"datum\":\"2026-12-18\",\"hordozhatoEszkozok\":[{\"megnevezes\":\"Fúró\",\"helyiseg\":\"Műhely\",\"azonosito\":\"123\",\"vedelmiOsztaly\":\"II\",\"megtekint\":\"NMF\",\"szigell\":\"2,5\"},{\"megnevezes\":\"Lámpa\"}]}";
        var adat = (AiJavaslatService.MeresAdatok)AiJavaslatService.Olvas("meres", json);
        var jk = AiJavaslatService.HordozhatoAdatokOsszeallitasa(adat);
        var vissza = JsonSerializer.Deserialize<JegyzokonyvAdatok>(JsonSerializer.Serialize(jk))!;
        Assert.AreEqual(2, vissza.Eszkozok.Count);
        Assert.AreEqual("Műhely", vissza.Eszkozok[0].HelyisegNev);
        Assert.AreEqual("123", vissza.Eszkozok[0].Azonosito);
        Assert.AreEqual("NMF", vissza.Eszkozok[0].Megtekint);
        Assert.AreEqual("2,5", vissza.Eszkozok[0].Szigell);
        Assert.AreEqual(2, vissza.Eszkozok[1].Sorsz);
        Assert.AreEqual("", vissza.Eszkozok[1].Megtekint);
        Assert.AreEqual("", vissza.Eszkozok[1].VedelmiOsztaly);
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", json.Replace("\"II\"", "\"IV\"")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", json.Replace("\"NMF\"", "\"igen\"")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", json.Replace("{\"megnevezes\":\"Lámpa\"}", "null")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", json.Replace("\"Fúró\"", "\" \"")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", json.Replace("\"hordozhatoEszkozok\":", "\"eredmeny\":\"MEGFELELT\",\"hordozhatoEszkozok\":")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", json.Replace("\"szigell\":", "\"ismeretlen\":1,\"szigell\":")));
        adat.HordozhatoEszkozok = Enumerable.Range(0, 301).Select(_ => new AiJavaslatService.HordozhatoEszkozAdat { Megnevezes = "X" }).ToList();
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", JsonSerializer.Serialize(adat)));
    }

    [TestMethod]
    public void VbfJavaslatValidaljaEsBetoltiAKezzelRogzitettMezoket()
    {
        const string helyes = "{\"ugyfelId\":1,\"telephelyId\":2,\"meresTipusId\":3,\"datum\":\"2026-12-18\",\"eredmeny\":\"Megfelelt\",\"kovetkezoDatum\":\"2029-12-18\",\"vbfAdatok\":{\"vizsgalatTargya\":\"Főelosztó\",\"megrendelo\":\"Megrendelő\",\"felulvizsgaloNev\":\"Vizsgáló\",\"muszerek\":[{\"tipus\":\"Műszer\",\"gyariSzam\":\"123\",\"kalibralas\":\"2026-11\"}],\"kovetkezoFelulvizsgalatDatum\":\"2029-12-18\",\"ellenorzesek\":{\"Ellen5_Me_A\":\"MF\",\"Ellen7_Megjegyzes\":\"Ellenőrzött\"}}}";
        var adat = (AiJavaslatService.MeresAdatok)AiJavaslatService.Olvas("meres", helyes);
        Assert.AreEqual("Megfelelt", adat.Eredmeny);
        Assert.AreEqual("Főelosztó", adat.VbfAdatok!.VizsgalatTargya);
        Assert.AreEqual("123", adat.VbfAdatok.Muszerek![0].GyariSzam);
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", helyes.Replace("Ellen5_Me_A", "CegNev")));
        Assert.ThrowsExactly<ValidationException>(() => AiJavaslatService.Olvas("meres", helyes.Replace("\"2026-12-18\"", "\"1800-12-18\"", StringComparison.Ordinal)));
    }

    private sealed class TesztVedelem : ITularamvedelemTipusService
    {
        public string? UtolsoNev { get; private set; }
        public decimal UtolsoErtek { get; private set; }
        public Task<string> SzamolMinositestAsync(string nev, decimal ertek) => SzamolMinositestAsync(nev, ertek, null);
        public Task<string> SzamolMinositestAsync(string nev, decimal ertek, string? aramkorTipus) { UtolsoNev = nev; UtolsoErtek = ertek; return Task.FromResult("NEM FELELT MEG"); }
        public Task<List<TularamvedelemTipus>> GetAllAsync() => throw new NotSupportedException();
        public Task<List<TularamvedelemTipus>> GetAllActiveAsync() => throw new NotSupportedException();
        public Task<TularamvedelemTipus?> GetByIdAsync(int id) => throw new NotSupportedException();
        public Task<TularamvedelemTipus?> GetByNevAsync(string nev) => throw new NotSupportedException();
        public Task<TularamvedelemTipus> GetOrCreateAsync(string nev) => throw new NotSupportedException();
        public Task<int> CreateAsync(TularamvedelemTipus tipus) => throw new NotSupportedException();
        public Task UpdateAsync(TularamvedelemTipus tipus) => throw new NotSupportedException();
        public Task DeleteAsync(int id) => throw new NotSupportedException();
        public Task<string?> SzamolZarlatiAramMinositestAsync(string nev, decimal ertek) => throw new NotSupportedException();
    }
}
