using System.Text.Json;
using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class SzigetelesErtekelesTests
{
    private static SzigetelesSor Sor() => new()
    {
        KabelHosszMeter = 100m,
        KabelHomerseklet = 20m,
        KabelFeszultseg = SzigetelesErtekeles.Kisfeszultseg,
        KabelKeresztmetszet = 25,
        KabelErekSzama = 2,
        L1N = "500", L2N = "-", L3N = "-", PeL1 = "-", PeL2 = "-", PeL3 = "-", PeN = "-",
        L1L2 = "-", L1L3 = "-", L2L3 = "-", L123N = "-", PeL123N = "-", PeL123 = "-"
    };

    [TestMethod]
    public void MegaohmotHosszalSzamolAHataronMegfelel()
    {
        var eredmeny = SzigetelesErtekeles.Kiertekel(Sor());
        Assert.AreEqual(1m, eredmeny.HomersekletTenyezo);
        Assert.AreEqual(50m, eredmeny.Hatarertek);
        Assert.AreEqual(50m, eredmeny.Ertekek.Single().Korrigalt);
        Assert.AreEqual("M", eredmeny.Minosites);
    }

    [TestMethod]
    public void MindenMeresiPontotKorrigalEsElfogadjaATizedesVesszot()
    {
        var sor = Sor();
        sor.L1N = "0,97";
        sor.L2N = sor.L3N = sor.PeL1 = sor.PeL2 = sor.PeL3 = sor.PeN = "100";
        sor.L1L2 = sor.L1L3 = sor.L2L3 = sor.L123N = sor.PeL123N = sor.PeL123 = "100";
        var eredmeny = SzigetelesErtekeles.Kiertekel(sor);
        Assert.AreEqual(13, eredmeny.Ertekek.Count);
        Assert.AreEqual(0.097m, eredmeny.Ertekek.Single(e => e.Nev == "L1-N").Korrigalt);
        Assert.AreEqual(10m, eredmeny.Ertekek.Single(e => e.Nev == "PE-L1,2,3").Korrigalt);
        Assert.AreEqual("NM", eredmeny.Minosites);
    }

    [TestMethod]
    public void PeNMeresMegaohmbanAHosszalEsHomerseklettelSzamol()
    {
        var sor = Sor();
        sor.KabelHomerseklet = 17m;
        sor.L1N = "-";
        sor.PeN = "1980";
        var eredmeny = SzigetelesErtekeles.Kiertekel(sor);
        Assert.AreEqual(0.6m, eredmeny.HomersekletTenyezo);
        Assert.AreEqual(118.8m, eredmeny.Ertekek.Single().Korrigalt);
        Assert.AreEqual(50m, eredmeny.Hatarertek);
        Assert.AreEqual("M", eredmeny.Minosites);
    }

    [TestMethod]
    public void InterpolalEsNemKerekitettEredmenytErtekel()
    {
        var sor = Sor();
        sor.KabelHomerseklet = 20.5m;
        sor.L1N = "444.444444";
        var eredmeny = SzigetelesErtekeles.Kiertekel(sor);
        Assert.AreEqual(1.125m, eredmeny.HomersekletTenyezo);
        Assert.AreEqual(49.99999995m, eredmeny.Ertekek.Single().Korrigalt);
        Assert.AreEqual("NM", eredmeny.Minosites);
    }

    [TestMethod]
    [DataRow(4, 1, 8)]
    [DataRow(25, 2, 50)]
    [DataRow(25, 5, 50)]
    [DataRow(35, 1, 4)]
    [DataRow(95, 2, 40)]
    [DataRow(120, 1, 2)]
    [DataRow(1000, 2, 30)]
    public void KisfeszultseguHatarok(int keresztmetszet, int erek, int hatar)
    {
        var sor = Sor();
        sor.KabelKeresztmetszet = keresztmetszet;
        sor.KabelErekSzama = erek;
        Assert.AreEqual((decimal)hatar, SzigetelesErtekeles.Kiertekel(sor).Hatarertek);
    }

    [TestMethod]
    [DataRow(35, 100)]
    [DataRow(50, 90)]
    [DataRow(70, 80)]
    [DataRow(95, 70)]
    [DataRow(120, 60)]
    [DataRow(150, 55)]
    [DataRow(185, 50)]
    [DataRow(240, 45)]
    [DataRow(300, 40)]
    [DataRow(400, 35)]
    [DataRow(500, 30)]
    [DataRow(625, 25)]
    [DataRow(800, 20)]
    [DataRow(1000, 15)]
    public void KozepfeszultseguHatarok(int keresztmetszet, int hatar)
    {
        var sor = Sor();
        sor.KabelFeszultseg = SzigetelesErtekeles.Kozepfeszultseg;
        sor.KabelKeresztmetszet = keresztmetszet;
        Assert.AreEqual((decimal)hatar, SzigetelesErtekeles.Kiertekel(sor).Hatarertek);
    }

    [TestMethod]
    public void OsszesHomersekletiTenyezoEgyezikATablazattal()
    {
        decimal[] kis = [0.10m, 0.12m, 0.14m, 0.17m, 0.20m, 0.23m, 0.25m, 0.29m, 0.33m, 0.40m, 0.46m, 0.51m, 0.60m, 0.72m, 0.85m, 1.00m, 1.25m, 1.50m, 1.85m, 2.35m, 2.90m, 3.40m, 4.00m, 4.90m, 5.65m, 6.60m, 8.40m, 9.75m, 12.10m, 14.70m, 17.60m, 20.70m, 23.50m, 27.00m, 32.50m, 36.50m];
        decimal[] kozep = [0.49m, 0.51m, 0.53m, 0.55m, 0.57m, 0.60m, 0.61m, 0.65m, 0.67m, 0.71m, 0.75m, 0.79m, 0.83m, 0.88m, 0.94m, 1.00m, 1.09m, 1.20m, 1.34m, 1.60m, 1.97m, 2.35m, 3.05m, 3.52m, 4.33m, 5.15m, 6.25m, 7.46m, 9.09m, 10.90m, 13.00m, 14.90m, 17.50m, 21.30m, 25.00m, 28.60m];
        var sor = Sor();
        sor.KabelKeresztmetszet = 35;
        for (var i = 0; i < kis.Length; i++)
        {
            sor.KabelHomerseklet = i + 5;
            sor.KabelFeszultseg = SzigetelesErtekeles.Kisfeszultseg;
            Assert.AreEqual(kis[i], SzigetelesErtekeles.Kiertekel(sor).HomersekletTenyezo, $"Kisfeszültség, {i + 5} °C");
            sor.KabelFeszultseg = SzigetelesErtekeles.Kozepfeszultseg;
            Assert.AreEqual(kozep[i], SzigetelesErtekeles.Kiertekel(sor).HomersekletTenyezo, $"Középfeszültség, {i + 5} °C");
        }
    }

    [TestMethod]
    public void KozepfeszultseguInterpolacioEsHianyzoHatar()
    {
        var sor = Sor();
        sor.KabelFeszultseg = SzigetelesErtekeles.Kozepfeszultseg;
        sor.KabelKeresztmetszet = 35;
        sor.KabelHomerseklet = 23.5m;
        Assert.AreEqual(1.47m, SzigetelesErtekeles.Kiertekel(sor).HomersekletTenyezo);
        sor.KabelKeresztmetszet = 25;
        var eredmeny = SzigetelesErtekeles.Kiertekel(sor);
        Assert.AreEqual("Nem értékelt", eredmeny.Minosites);
        Assert.IsNotNull(eredmeny.Hiba);
    }

    [TestMethod]
    public void AlsokorlatCsakAkkorMegfeleloHaElEriAHatarerteket()
    {
        var sor = Sor();
        sor.L1N = ">100";
        Assert.AreEqual("Nem eldönthető", SzigetelesErtekeles.Kiertekel(sor).Minosites);
        sor.L1N = ">500";
        Assert.AreEqual("M", SzigetelesErtekeles.Kiertekel(sor).Minosites);
        sor.PeN = "100";
        Assert.AreEqual("NM", SzigetelesErtekeles.Kiertekel(sor).Minosites);
    }

    [TestMethod]
    public void HibasEsHianyzoAdatokNemKapnakMegfeleltMinositest()
    {
        var sor = Sor();
        sor.KabelHosszMeter = null;
        Assert.AreEqual("Nem értékelt", SzigetelesErtekeles.Kiertekel(sor).Minosites);
        Assert.IsFalse(sor.MegfeleltE);
        sor.KabelHosszMeter = 100;
        sor.KabelHomerseklet = 40.1m;
        Assert.AreEqual("Nem értékelt", SzigetelesErtekeles.Kiertekel(sor).Minosites);
        sor.KabelHomerseklet = 5m;
        sor.L1N = "<500";
        Assert.AreEqual("Nem értékelt", SzigetelesErtekeles.Kiertekel(sor).Minosites);
        sor.L1N = ">==500";
        Assert.AreEqual("Nem értékelt", SzigetelesErtekeles.Kiertekel(sor).Minosites);
        sor.L1N = "-";
        Assert.AreEqual("Nem értékelt", SzigetelesErtekeles.Kiertekel(sor).Minosites);
        Assert.AreEqual("Nem értékelt", SzigetelesErtekeles.Kiertekel(new SzigetelesSor()).Minosites);
    }

    [TestMethod]
    public void MasolasEsJsonMegorziAKabelAdatokatEsAzEredetiMerest()
    {
        var sor = Sor();
        sor.KabelHomerseklet = 20.5m;
        var masolat = sor.Masolat(2);
        var ujra = JsonSerializer.Deserialize<SzigetelesSor>(JsonSerializer.Serialize(masolat))!;
        Assert.AreEqual(2, ujra.Sorsz);
        Assert.AreEqual(100m, ujra.KabelHosszMeter);
        Assert.AreEqual(20.5m, ujra.KabelHomerseklet);
        Assert.AreEqual(SzigetelesErtekeles.Kisfeszultseg, ujra.KabelFeszultseg);
        Assert.AreEqual(25, ujra.KabelKeresztmetszet);
        Assert.AreEqual(2, ujra.KabelErekSzama);
        Assert.AreEqual("500", ujra.L1N);
        Assert.AreEqual("M", SzigetelesErtekeles.Kiertekel(ujra).Minosites);
    }
}
