using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using BiztvillCRM.Services;
using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class VbfPdfMinositesTests
{
    [TestMethod]
    [DataRow("Időszakos felülvizsgálat")]
    [DataRow("Használatba vételt megelőző felülvizsgálat")]
    public async Task EllenorzesiTablazatokMinositeseinekHattereKovetiAzErteket(string jelentesTipusa)
    {
        var adatok = new JegyzokonyvAdatok { AvkJelentesTipusa = jelentesTipusa };
        foreach (var property in typeof(JegyzokonyvAdatok).GetProperties()
            .Where(p => p.PropertyType == typeof(string) && Regex.IsMatch(p.Name, @"^Ellen(5_(Sz|Me|Mr)_[A-Z]|6_[A-P]|6V_\d{2})$")))
            property.SetValue(adatok, "NA");

        adatok.Ellen5_Sz_A = "MF";
        adatok.Ellen5_Sz_B = "NMF";
        adatok.Ellen5_Mr_A = "MF";
        adatok.Ellen5_Mr_B = "NMF";
        adatok.Ellen6_A = "MF";
        adatok.Ellen6_B = "NMF";
        adatok.Ellen6V_01 = "MF";
        adatok.Ellen6V_02 = "NMF";

        var service = new VbfPdfService(null!, null!, null!);
        var bytes = await service.GeneralasAsync(0, adatok);
        var content = PdfTartalmak(bytes);

        Assert.AreEqual(4, Regex.Matches(content, @"\.7843 \.902 \.7882 rg\b").Count);
        Assert.AreEqual(4, Regex.Matches(content, @"1 \.8039 \.8235 rg\b").Count);
    }

    private static string PdfTartalmak(byte[] pdf)
    {
        var szoveg = Encoding.Latin1.GetString(pdf);
        var tartalmak = new StringBuilder();
        foreach (Match stream in Regex.Matches(szoveg, @"(?s)\d+ 0 obj\s*<<(.*?)>>\s*stream\r?\n"))
        {
            var fejlec = stream.Groups[1].Value;
            if (!fejlec.Contains("/FlateDecode", StringComparison.Ordinal)) continue;
            var hossz = Regex.Match(fejlec, @"/Length\s+(\d+)\b");
            Assert.IsTrue(hossz.Success, "A PDF-folyam hossza nem található.");
            using var forras = new MemoryStream(pdf, stream.Index + stream.Length, int.Parse(hossz.Groups[1].Value));
            using var kitomorito = new ZLibStream(forras, CompressionMode.Decompress);
            using var eredmeny = new MemoryStream();
            kitomorito.CopyTo(eredmeny);
            tartalmak.Append(Encoding.Latin1.GetString(eredmeny.ToArray())).Append('\n');
        }
        return tartalmak.ToString();
    }
}
