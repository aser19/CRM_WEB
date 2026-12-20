using BiztvillCRM.Services;
using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MellekletKozosAdatokTests
{
    [TestMethod]
    public void HianyzoKozosAdatokatAtvesziDeASajatMeresiAdatokatNem()
    {
        var fo = new JegyzokonyvAdatok
        {
            JegyzokonyvSzam = "FO-1", CegId = 12, CegNev = "Vizsgáló", CegCim = "Cím",
            CegWeb = "Web", CegTelefon = "Telefon", VizsgalatTargya = "Tárgy",
            VizsgaltBerendezes = "Berendezés", Megrendelo = "Megrendelő",
            VizsgalatIdotartama = "2 óra", Megjegyzes = "Megjegyzés", Eredmeny = "NEM FELELT MEG",
            SziSorok = [new SzigetelesSor()]
        };
        var melleklet = new JegyzokonyvAdatok { JegyzokonyvSzam = "FO-1/SZI" };

        MellekletKozosAdatok.HianyzoAdatokAtvetele(melleklet, fo);

        Assert.AreEqual("FO-1/SZI", melleklet.JegyzokonyvSzam);
        Assert.AreEqual(12, melleklet.CegId);
        Assert.AreEqual("Vizsgáló", melleklet.CegNev);
        Assert.AreEqual("Cím", melleklet.CegCim);
        Assert.AreEqual("Web", melleklet.CegWeb);
        Assert.AreEqual("Telefon", melleklet.CegTelefon);
        Assert.AreEqual("Tárgy", melleklet.VizsgalatTargya);
        Assert.AreEqual("Berendezés", melleklet.VizsgaltBerendezes);
        Assert.AreEqual("Megrendelő", melleklet.Megrendelo);
        Assert.AreEqual("2 óra", melleklet.VizsgalatIdotartama);
        Assert.AreEqual("Megjegyzés", melleklet.Megjegyzes);
        Assert.AreEqual("NEM FELELT MEG", melleklet.Eredmeny);
        Assert.AreEqual(0, melleklet.SziSorok.Count);
    }

    [TestMethod]
    public void MarKitoltottMellekletAdatokatNemIrjaFelul()
    {
        var fo = new JegyzokonyvAdatok
        {
            CegId = 1, CegNev = "Fő cég", CegCim = "Fő cím", CegWeb = "Fő web", CegTelefon = "Fő telefon",
            VizsgalatTargya = "Fő tárgy", VizsgaltBerendezes = "Fő berendezés", Megrendelo = "Fő megrendelő",
            VizsgalatIdotartama = "Fő idő", Megjegyzes = "Fő megjegyzés", Eredmeny = "MEGFELELT"
        };
        var melleklet = new JegyzokonyvAdatok
        {
            CegId = 2, CegNev = "Saját cég", CegCim = "Saját cím", CegWeb = "Saját web", CegTelefon = "Saját telefon",
            VizsgalatTargya = "Saját tárgy", VizsgaltBerendezes = "Saját berendezés", Megrendelo = "Saját megrendelő",
            VizsgalatIdotartama = "Saját idő", Megjegyzes = "Saját megjegyzés", Eredmeny = "NEM FELELT MEG"
        };

        MellekletKozosAdatok.HianyzoAdatokAtvetele(melleklet, fo);

        Assert.AreEqual(2, melleklet.CegId);
        Assert.AreEqual("Saját cég", melleklet.CegNev);
        Assert.AreEqual("Saját cím", melleklet.CegCim);
        Assert.AreEqual("Saját web", melleklet.CegWeb);
        Assert.AreEqual("Saját telefon", melleklet.CegTelefon);
        Assert.AreEqual("Saját tárgy", melleklet.VizsgalatTargya);
        Assert.AreEqual("Saját berendezés", melleklet.VizsgaltBerendezes);
        Assert.AreEqual("Saját megrendelő", melleklet.Megrendelo);
        Assert.AreEqual("Saját idő", melleklet.VizsgalatIdotartama);
        Assert.AreEqual("Saját megjegyzés", melleklet.Megjegyzes);
        Assert.AreEqual("NEM FELELT MEG", melleklet.Eredmeny);
    }
}
