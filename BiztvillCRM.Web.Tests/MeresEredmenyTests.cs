using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class MeresEredmenyTests
{
    [DataTestMethod]
    [DataRow("MEGFELELT", MeresEredmeny.Megfelelt)]
    [DataRow(" Megfelelt ", MeresEredmeny.Megfelelt)]
    [DataRow("NEM FELELT MEG", MeresEredmeny.NemFeleltMeg)]
    [DataRow("Nem felelt meg", MeresEredmeny.NemFeleltMeg)]
    [DataRow("NEM MEGFELELT", MeresEredmeny.NemFeleltMeg)]
    [DataRow(" nem megfelelt ", MeresEredmeny.NemFeleltMeg)]
    [DataRow(null, null)]
    [DataRow("", null)]
    [DataRow("Ellenőrzés alatt", null)]
    public void MegjeleniteshezCsakAzIsmertEredmenyeketAlakitja(string? eredmeny, string? vart)
    {
        Assert.AreEqual(vart, MeresEredmeny.Megjeleniteshez(eredmeny));
    }
}
