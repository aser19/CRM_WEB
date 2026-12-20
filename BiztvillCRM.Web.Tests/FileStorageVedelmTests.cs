using System.Text;
using BiztvillCRM.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class FileStorageVedelmTests
{
    [DataTestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task AzonosNevuFeltoltesekNemIrjakFelulEgymast(bool ugyfelhezTartozo)
    {
        var root = Path.Combine(Path.GetTempPath(), $"BiztvillCRM-FileStorage-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var service = new FileStorageService(root, NullLogger<FileStorageService>.Instance);
            async Task<string?> Feltolt(string tartalom)
            {
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(tartalom));
                return ugyfelhezTartozo
                    ? await service.SaveHitelesitesFileAsync(stream, "jegyzokonyv.pdf", "ceg", "ugyfel", "kulso_jegyzokonyv", [".pdf"])
                    : await service.SaveFileAsync(stream, "jegyzokonyv.pdf", "ceg", "felulvizsgalo", "fenykepek", [".pdf"]);
            }

            var paths = await Task.WhenAll(Feltolt("eredeti"), Feltolt("uj"));
            Assert.IsNotNull(paths[0]);
            Assert.IsNotNull(paths[1]);
            Assert.AreNotEqual(paths[0], paths[1]);
            Assert.AreEqual("eredeti", Encoding.UTF8.GetString((await service.GetFileBytesAsync(paths[0]))!));
            Assert.AreEqual("uj", Encoding.UTF8.GetString((await service.GetFileBytesAsync(paths[1]))!));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
