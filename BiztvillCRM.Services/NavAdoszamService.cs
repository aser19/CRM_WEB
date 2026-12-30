using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using BiztvillCRM.Data;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Http;
using Org.BouncyCastle.Crypto.Digests;

namespace BiztvillCRM.Services;

public class NavAdoszamService : INavAdoszamService
{
    private readonly IDbContextFactory<CrmDbContext> _dbFactory;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<NavAdoszamService> _logger;
    private readonly IConfiguration _configuration;

    private const string NavTestUrl = "https://api-test.onlineszamla.nav.gov.hu/invoiceService/v3/queryTaxpayer";
    private const string NavElesUrl = "https://api.onlineszamla.nav.gov.hu/invoiceService/v3/queryTaxpayer";

    public NavAdoszamService(
        IDbContextFactory<CrmDbContext> dbFactory, 
        IHttpClientFactory httpClientFactory, 
        ILogger<NavAdoszamService> logger,
        IConfiguration configuration)
    {
        _dbFactory = dbFactory;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<NavAdoszamEredmeny> LekerdezesByAdoszamAsync(string adoszam, int cegId)
    {
        var tisztaAdoszam = new string(adoszam.Where(char.IsDigit).ToArray());
        if (tisztaAdoszam.Length < 8)
            return Hiba("Érvénytelen adószám formátum. Legalább 8 számjegy szükséges.");

        await using var db = await _dbFactory.CreateDbContextAsync();
        var ceg = await db.Cegek.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cegId);

        if (ceg is null)
            return Hiba("A cég nem található.");

        if (string.IsNullOrWhiteSpace(ceg.NavLoginName)  ||
            string.IsNullOrWhiteSpace(ceg.NavPassword)   ||
            string.IsNullOrWhiteSpace(ceg.NavXmlSignKey) ||
            string.IsNullOrWhiteSpace(ceg.NavTaxNumber))
            return Hiba("A NAV API nincs beállítva. Kérjük töltse ki a cég NAV beállításait.");

        var url              = ceg.NavTesztKornyezet ? NavTestUrl : NavElesUrl;
        var now              = DateTime.UtcNow;
        var requestId        = "QUERY_" + Guid.NewGuid().ToString("N").Substring(0, 16).ToUpperInvariant(); // Egyedi azonosító, NAV szerint max 30 karakter
        var timestamp        = now.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
        var timestampForSignature = now.ToString("yyyyMMddHHmmss"); // NAV: timestamp maszkolva a requestSignature számításához (szeparátorok és ms nélkül)
        var loginName    = ceg.NavLoginName.Trim();
        var password     = ceg.NavPassword.Trim();
        var xmlSignKey   = ceg.NavXmlSignKey.Trim();
        var taxNumber    = ceg.NavTaxNumber.Trim();

        var passwordHash     = Sha512Hex(password);
        var requestSignature = Sha3_512Hex(requestId + timestampForSignature + xmlSignKey);

        // === DEBUG LOGGING (csak Development módban) ===
        var enableDebugLogging = _configuration.GetValue<bool>("Nav:EnableDebugLogging", false);
        string? diagInfo = null;

        if (enableDebugLogging)
        {
            var signKeyBytes = Encoding.UTF8.GetBytes(xmlSignKey);
            var rawSignBytes = SHA3_512.HashData(Encoding.UTF8.GetBytes(requestId + timestampForSignature + xmlSignKey));
            diagInfo = $"""
                SHA3_512.IsSupported: {SHA3_512.IsSupported}
                URL: {url}
                NavTesztKornyezet: {ceg.NavTesztKornyezet}
                Login: '{loginName}' ({loginName.Length} kar)
                Password: '{password}' ({password.Length} kar)
                TaxNumber: '{taxNumber}' ({taxNumber.Length} kar)
                XmlSignKey: '{xmlSignKey}' ({xmlSignKey.Length} kar / {signKeyBytes.Length} byte)
                XmlSignKey HEX: {Convert.ToHexString(signKeyBytes)}
                PasswordHash ({passwordHash.Length} kar): {passwordHash}
                Timestamp (XML): {timestamp}
                Timestamp (Signature): {timestampForSignature}
                SignatureInput: {requestId + timestampForSignature + xmlSignKey}
                RequestSignature ({requestSignature.Length} kar): {requestSignature}
                RequestSignature byte count: {rawSignBytes.Length}
                RequestSignature HEX manual: {string.Concat(rawSignBytes.Select(b => b.ToString("X2")))}
                RequestSignature via Convert: {Convert.ToHexString(rawSignBytes)}
                Lengths equal: {string.Concat(rawSignBytes.Select(b => b.ToString("X2"))).Length == Convert.ToHexString(rawSignBytes).Length}
                """;
        }


        var xml = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <QueryTaxpayerRequest xmlns="http://schemas.nav.gov.hu/OSA/3.0/api"
                                  xmlns:common="http://schemas.nav.gov.hu/NTCA/1.0/common">
              <common:header>
                <common:requestId>{requestId}</common:requestId>
                <common:timestamp>{timestamp}</common:timestamp>
                <common:requestVersion>3.0</common:requestVersion>
                <common:headerVersion>1.0</common:headerVersion>
              </common:header>
              <common:user>
                <common:login>{loginName}</common:login>
                <common:passwordHash cryptoType="SHA-512">{passwordHash}</common:passwordHash>
                <common:taxNumber>{taxNumber}</common:taxNumber>
                <common:requestSignature cryptoType="SHA3-512">{requestSignature}</common:requestSignature>
              </common:user>
              <software>
                <softwareId>BIZTVILLCRM-000001</softwareId>
                <softwareName>BiztvillCRM</softwareName>
                <softwareOperation>LOCAL_SOFTWARE</softwareOperation>
                <softwareMainVersion>1.0</softwareMainVersion>
                <softwareDevName>Biztovill</softwareDevName>
                <softwareDevContact>info@biztovill.hu</softwareDevContact>
                <softwareDevCountryCode>HU</softwareDevCountryCode>
                <softwareDevTaxNumber>{taxNumber}</softwareDevTaxNumber>
              </software>
              <taxNumber>{tisztaAdoszam[..8]}</taxNumber>
            </QueryTaxpayerRequest>
            """;

        try
        {
            // HttpClient létrehozása a factory-ból
            using var httpClient = _httpClientFactory.CreateClient();

            // UTF8Encoding(false) = BOM nélkül! Ez az alapértelmezett Encoding.UTF8-tól eltér
            var content  = new StringContent(xml, new UTF8Encoding(false), "application/xml");

            // Accept header hozzáadása – Naturasoft valószínűleg ezt is küldi
            httpClient.DefaultRequestHeaders.Accept.Clear();
            httpClient.DefaultRequestHeaders.Accept.Add(
                new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/xml"));

            var response  = await httpClient.PostAsync(url, content);
            var xmlValasz = await response.Content.ReadAsStringAsync();

            // Debug logging ha engedélyezett
            if (enableDebugLogging && diagInfo != null)
            {
                var logFajl = Path.Combine(Path.GetTempPath(), "nav_debug.xml");
                await File.WriteAllTextAsync(logFajl,
                    $"{diagInfo}\n\n=== KÉRÉS ===\n{xml}\n\n=== VÁLASZ ({(int)response.StatusCode}) ===\n{xmlValasz}");
            }

            return ParseValasz(xmlValasz);
        }
        catch (Exception ex)
        {
            return Hiba($"Kapcsolati hiba: {ex.Message}");
        }
    }

    private static NavAdoszamEredmeny ParseValasz(string responseXml)
    {
        try
        {
            XNamespace api    = "http://schemas.nav.gov.hu/OSA/3.0/api";
            XNamespace common = "http://schemas.nav.gov.hu/NTCA/1.0/common";

            var doc  = XDocument.Parse(responseXml);
            var root = doc.Root;

            // funcCode a common névtérben van!
            var funcCode = root?.Descendants(common + "funcCode").FirstOrDefault()?.Value;

            if (funcCode != "OK")
            {
                // Hibaüzenetek szintén common névtérben
                var uzeneteket = root?.Descendants(common + "notification")
                    .Select(n => $"[{n.Element(common + "notificationCode")?.Value}] {n.Element(common + "notificationText")?.Value}")
                    .ToList();

                // Ha nem volt common notification, próbáljuk api alatt is
                if (uzeneteket?.Any() != true)
                {
                    uzeneteket = root?.Descendants(api + "notification")
                        .Select(n => $"[{n.Element(api + "notificationCode")?.Value}] {n.Element(api + "notificationText")?.Value}")
                        .ToList();
                }

                var msg = uzeneteket?.Any() == true
                    ? string.Join(" | ", uzeneteket)
                    : root?.Descendants(common + "message").FirstOrDefault()?.Value
                      ?? root?.Descendants(api + "message").FirstOrDefault()?.Value
                      ?? $"NAV hiba (funcCode: {funcCode ?? "?"})";

                return Hiba(msg);
            }

            // A NAV válaszok névtere változhat, ezért a helyi elemnevekkel keresünk.
            var taxpayer = root?.Descendants()
                .FirstOrDefault(x => string.Equals(x.Name.LocalName, "taxpayerData", StringComparison.OrdinalIgnoreCase));
            if (taxpayer is null)
                return Hiba("Az adószám nem található a NAV rendszerben.");

            string? AdatMezo(XElement? elem, params string[] localNames) =>
                elem?.Descendants()
                    .FirstOrDefault(x => localNames.Any(name =>
                        string.Equals(x.Name.LocalName, name, StringComparison.OrdinalIgnoreCase)))?.Value?.Trim();

            var cimek = taxpayer.Descendants()
                .Where(x => string.Equals(x.Name.LocalName, "taxpayerAddressItem", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var szekhely = cimek.FirstOrDefault(x =>
            {
                var tipus = AdatMezo(x, "taxpayerAddressType", "addressType");
                return string.Equals(tipus, "HQ", StringComparison.OrdinalIgnoreCase);
            }) ?? cimek.FirstOrDefault();

            var kozterulet = AdatMezo(szekhely, "streetName", "streetNameAndNumber")
                             ?? AdatMezo(szekhely, "additionalAddressDetail");
            var hazszam = AdatMezo(szekhely, "number", "buildingNumber", "houseNumber");

            return new NavAdoszamEredmeny
            {
                Sikeres           = true,
                Adoszam           = AdatMezo(taxpayer, "taxpayerTaxNumber", "taxNumber"),
                CegNev            = AdatMezo(taxpayer, "taxpayerName", "name"),
                IranyitoSzam      = AdatMezo(szekhely, "postalCode"),
                Telepules         = AdatMezo(szekhely, "city", "settlement"),
                Kozterulet        = kozterulet,
                KozteruletJellege = AdatMezo(szekhely, "publicPlaceCategory"),
                Hazszam           = hazszam,
            };
        }
        catch (Exception ex)
        {
            return Hiba($"XML feldolgozási hiba: {ex.Message}");
        }
    }

    private static NavAdoszamEredmeny Hiba(string uzenet) =>
        new() { Sikeres = false, HibaSzoveg = uzenet };

    private static string Sha512Hex(string input)
    {
        var bytes = SHA512.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes); // NAV: kisbetű kötelező!
    }

    private static string Sha3_512Hex(string input)
    {
        if (SHA3_512.IsSupported)
        {
            var bytes = SHA3_512.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes); // NAV: nagybetű kötelező!
        }

        // BouncyCastle fallback (Linux/Azure)
        var digest = new Sha3Digest(512);
        var inputBytes = Encoding.UTF8.GetBytes(input);
        digest.BlockUpdate(inputBytes, 0, inputBytes.Length);
        var result = new byte[digest.GetDigestSize()];
        digest.DoFinal(result, 0);
        return Convert.ToHexString(result); // NAV: nagybetű kötelező!
    }
}