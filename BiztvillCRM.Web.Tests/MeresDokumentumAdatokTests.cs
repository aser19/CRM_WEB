using System.Text.Json;
using BiztvillCRM.Services;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MeresDokumentumAdatokTests
{
    [TestMethod]
    public void FoMasolatAzOsszesSzamotFrissitiEsMegorziAMeresiAdatokat()
    {
        const string eredeti = """
            {"jegyzokonyvSzam":"VBF-1/M2","Munkaszam":"VBF-1","ModositasokSzama":2,
             "HibavedelmiJkv":"VBF-1/HVM","AvkJegyzokonyv":"VBF-1/AVK","SzigetelesiJkv":"VBF-1/SZI",
             "VillamJkv":"","VillamNemJkv":"VBF-1/VVN-NEM","VizsgalatHelye":"Régi",
             "SziSorok":[{"PeN":"1980"}],"IsmeretlenAdat":{"ertek":42}}
            """;
        using var doc = JsonDocument.Parse(MeresDokumentumAdatok.UjFoSzam(eredeti, "VBF-2")!);
        var fo = doc.RootElement;
        Assert.AreEqual("VBF-2", fo.GetProperty("jegyzokonyvSzam").GetString());
        Assert.AreEqual("VBF-2", fo.GetProperty("Munkaszam").GetString());
        Assert.AreEqual(0, fo.GetProperty("ModositasokSzama").GetInt32());
        Assert.AreEqual("VBF-2/HVM", fo.GetProperty("HibavedelmiJkv").GetString());
        Assert.AreEqual("VBF-2/AVK", fo.GetProperty("AvkJegyzokonyv").GetString());
        Assert.AreEqual("VBF-2/SZI", fo.GetProperty("SzigetelesiJkv").GetString());
        Assert.AreEqual("", fo.GetProperty("VillamJkv").GetString());
        Assert.AreEqual("VBF-2/VVN-NEM", fo.GetProperty("VillamNemJkv").GetString());
        Assert.AreEqual("Régi", fo.GetProperty("VizsgalatHelye").GetString());
        Assert.AreEqual("1980", fo.GetProperty("SziSorok")[0].GetProperty("PeN").GetString());
        Assert.AreEqual(42, fo.GetProperty("IsmeretlenAdat").GetProperty("ertek").GetInt32());
    }

    [TestMethod]
    public void MellekletSzamatEsMunkaSzamatFrissitiAHvmEsSziJsonban()
    {
        foreach (var json in new[]
        {
            "{\"Munkaszam\":\"régi/HVM\",\"MeresHelye\":\"Régi\",\"MeresiPontok\":[1]}",
            "{\"JegyzokonyvSzam\":\"régi/SZI\",\"Munkaszam\":\"régi/SZI\",\"SziSorok\":[1]}"
        })
        {
            using var doc = JsonDocument.Parse(MeresDokumentumAdatok.UjMellekletSzam(json, "új/MELL")!);
            Assert.AreEqual("új/MELL", doc.RootElement.GetProperty("JegyzokonyvSzam").GetString());
            Assert.AreEqual("új/MELL", doc.RootElement.GetProperty("Munkaszam").GetString());
            Assert.AreEqual(0, doc.RootElement.GetProperty("ModositasokSzama").GetInt32());
        }
    }

    [TestMethod]
    public void HelyszinValtasMegorziAMeresiAdatokatEsUgyfeletCsakKeresreValt()
    {
        const string json = "{\"vizsgalathelye\":\"Régi\",\"Megrendelo\":\"Régi ügyfél\",\"SziSorok\":[{\"PeN\":\"1980\"}]}";
        using var unchangedCustomer = JsonDocument.Parse(MeresDokumentumAdatok.UjHelyszin(json, "Új - Új cím")!);
        Assert.AreEqual("Új - Új cím", unchangedCustomer.RootElement.GetProperty("vizsgalathelye").GetString());
        Assert.AreEqual("Régi ügyfél", unchangedCustomer.RootElement.GetProperty("Megrendelo").GetString());
        Assert.AreEqual("1980", unchangedCustomer.RootElement.GetProperty("SziSorok")[0].GetProperty("PeN").GetString());
        using var changedCustomer = JsonDocument.Parse(MeresDokumentumAdatok.UjHelyszin(json, "Új hely", "Új ügyfél")!);
        Assert.AreEqual("Új ügyfél", changedCustomer.RootElement.GetProperty("Megrendelo").GetString());
        using var hvm = JsonDocument.Parse(MeresDokumentumAdatok.UjHvmHelyszin("{\"MeresHelye\":\"régi\",\"MeresiPontok\":[1]}", "új")!);
        Assert.AreEqual("új", hvm.RootElement.GetProperty("MeresHelye").GetString());
        Assert.AreEqual(1, hvm.RootElement.GetProperty("MeresiPontok")[0].GetInt32());
    }

    [TestMethod]
    public void FohelyszinOlvasasaKezeliARegiEsHibasAdatokat()
    {
        Assert.AreEqual("Új cím", MeresDokumentumAdatok.VizsgalatHelye("{\"vizsgalathelye\":\"Új cím\",\"mas\":1}"));
        Assert.IsNull(MeresDokumentumAdatok.VizsgalatHelye("{\"mas\":1}"));
        Assert.IsNull(MeresDokumentumAdatok.VizsgalatHelye(null));
        Assert.ThrowsExactly<InvalidOperationException>(() => MeresDokumentumAdatok.VizsgalatHelye("{\"VizsgalatHelye\":123}"));
        Assert.ThrowsExactly<InvalidOperationException>(() => MeresDokumentumAdatok.VizsgalatHelye("[1]"));
    }

    [TestMethod]
    public void HibasJsonNemMasolhatoValtozatlanSzammal()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => MeresDokumentumAdatok.UjFoSzam("{hibás", "új"));
        Assert.ThrowsExactly<InvalidOperationException>(() => MeresDokumentumAdatok.UjHelyszin("[]", "új"));
        Assert.IsNull(MeresDokumentumAdatok.UjHelyszin(null, "új"));
    }
}
