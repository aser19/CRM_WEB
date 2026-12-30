using System.Text.Json;
using System.Text.Json.Nodes;
using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Services;

public static class MeresDokumentumAdatok
{
    public static string? UjFoSzam(string? json, string ujSzam)
    {
        return Modosit(json, obj =>
        {
            Beallit(obj, nameof(JegyzokonyvAdatok.JegyzokonyvSzam), ujSzam);
            Beallit(obj, nameof(JegyzokonyvAdatok.Munkaszam), ujSzam);
            Beallit(obj, nameof(JegyzokonyvAdatok.ModositasokSzama), 0);
            MellekletSzam(obj, nameof(JegyzokonyvAdatok.HibavedelmiJkv), ujSzam, "HVM");
            MellekletSzam(obj, nameof(JegyzokonyvAdatok.AvkJegyzokonyv), ujSzam, "AVK");
            MellekletSzam(obj, nameof(JegyzokonyvAdatok.SzigetelesiJkv), ujSzam, "SZI");
            MellekletSzam(obj, nameof(JegyzokonyvAdatok.VillamJkv), ujSzam, "VVN");
            MellekletSzam(obj, nameof(JegyzokonyvAdatok.VillamNemJkv), ujSzam, "VVN-NEM");
        });
    }

    public static string? UjMellekletSzam(string? json, string ujSzam)
    {
        return Modosit(json, obj =>
        {
            Beallit(obj, nameof(JegyzokonyvAdatok.JegyzokonyvSzam), ujSzam);
            Beallit(obj, nameof(JegyzokonyvAdatok.Munkaszam), ujSzam);
            Beallit(obj, nameof(JegyzokonyvAdatok.ModositasokSzama), 0);
        });
    }

    public static string? UjVillamSzam(string? json, string ujSzam) =>
        Modosit(json, obj => Beallit(obj, nameof(VillamNemNormaAdatok.JegyzokonyvSzam), ujSzam));

    public static string? UjVillamNormaSzam(string? json, string ujSzam) =>
        Modosit(json, obj => Beallit(obj, nameof(VillamNormaAdatok.JegyzokonyvSzam), ujSzam));

    public static string? VizsgalatHelye(string? json)
    {
        string? helyszin = null;
        Modosit(json, obj =>
        {
            var kulcs = obj.Select(p => p.Key).FirstOrDefault(k => string.Equals(k, nameof(JegyzokonyvAdatok.VizsgalatHelye), StringComparison.OrdinalIgnoreCase));
            if (kulcs != null && obj[kulcs] is not null)
            {
                if (obj[kulcs] is not JsonValue value || !value.TryGetValue<string>(out helyszin))
                    throw new InvalidOperationException("A jegyzőkönyv helyszíne nem szöveges érték.");
            }
        });
        return helyszin;
    }

    public static string? UjHelyszin(string? json, string helyszin, string? megrendelo = null)
    {
        return Modosit(json, obj =>
        {
            Beallit(obj, "VizsgalatHelye", helyszin);
            if (megrendelo != null) Beallit(obj, "Megrendelo", megrendelo);
        });
    }

    public static string? UjHvmHelyszin(string? json, string helyszin) =>
        Modosit(json, obj => Beallit(obj, nameof(HvmAdatok.MeresHelye), helyszin));

    private static void MellekletSzam(JsonObject obj, string nev, string alap, string tipus)
    {
        var kulcs = obj.Select(p => p.Key).FirstOrDefault(k => string.Equals(k, nev, StringComparison.OrdinalIgnoreCase));
        if (kulcs != null && obj[kulcs] is JsonValue value && value.TryGetValue<string>(out var regi) && !string.IsNullOrWhiteSpace(regi))
            obj[kulcs] = $"{alap}/{tipus}";
    }

    private static void Beallit(JsonObject obj, string nev, JsonNode? ertek)
    {
        var kulcs = obj.Select(p => p.Key).FirstOrDefault(k => string.Equals(k, nev, StringComparison.OrdinalIgnoreCase));
        obj[kulcs ?? nev] = ertek;
    }

    private static string? Modosit(string? json, Action<JsonObject> modosit)
    {
        if (string.IsNullOrWhiteSpace(json)) return json;
        JsonObject obj;
        try
        {
            obj = JsonNode.Parse(json) as JsonObject
                ?? throw new InvalidOperationException("A jegyzőkönyv adatai nem JSON-objektumot tartalmaznak.");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("A jegyzőkönyv adatai hibás JSON-t tartalmaznak; a művelet nem hajtható végre.", ex);
        }
        modosit(obj);
        return obj.ToJsonString();
    }
}
