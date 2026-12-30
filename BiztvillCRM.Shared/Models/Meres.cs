using BiztvillCRM.Shared.Enums;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

namespace BiztvillCRM.Shared.Models;

/// <summary>Egy elvégzett vagy tervezett mérés adatai.</summary>
public class Meres
{
    public int Id { get; set; }
    public DateTime Letrehozva { get; set; }
    public DateTime? Modositva { get; set; }

    // Ügyfél és telephely kapcsolat
    public int UgyfelId { get; set; }
    public int TelephelyId { get; set; }
    public int? HelyisegId { get; set; }

    /// <summary>
    /// A jegyzőkönyvet kiállító cég azonosítója. Akkor releváns, ha a felhasználó több céghez is
    /// hozzáférhet (FelhasznaloCeg). Ha nincs kitöltve, az aktuális (bejelentkezett) cég számít alapértelmezettnek.
    /// </summary>
    public int? KibocsatoCegId { get; set; }

    public int MeresTipusId { get; set; }
    public DateTime Datum { get; set; }
    public DateTime? KovetkezoDatum { get; set; }
    public string? Eredmeny { get; set; }
    public MeresStatusz MeresStatusz { get; set; }
    public string? Megjegyzes { get; set; }

    // ✅ ÚJ: Jegyzőkönyv adatok JSON-ben
    public string? JegyzokonyvAdatokJson { get; set; }

    /// <summary>
    /// A "Nem Norma szerinti Villámvédelmi Minősítő Irat" (VillamNemNormaSzerkeszto) saját adatai, JSON-ben.
    /// Külön oszlop, hogy a főlap (JegyzokonyvAdatokJson, pl. 2 percenkénti automentés) mentései
    /// ne írhassák felül véletlenül a villámvédelmi oldal adatait, és fordítva.
    /// </summary>
    public string? VillamNemNormaAdatokJson { get; set; }

    /// <summary>A norma szerinti villámvédelmi felülvizsgálat önálló mérésként rögzített adatai.</summary>
    public string? VillamNormaAdatokJson { get; set; }

    /// <summary>
    /// Aktív-e a mérés. Inaktív mérések nem jelennek meg az alapértelmezett listában,
    /// de megmaradnak a History-ban.
    /// </summary>
    public bool Aktiv { get; set; } = true;

    /// <summary>
    /// Régi, nem a szoftverrel kiállított (külsőleg feltöltött) jegyzőkönyvek fájlútvonalainak JSON listája.
    /// Pl. PDF vagy Excel formátumú korábbi mérési jegyzőkönyvek mellékletként.
    /// </summary>
    public string? KulsoJegyzokonyvPaths { get; set; }

    [NotMapped]
    public List<string> KulsoJegyzokonyvPathsLista
    {
        get
        {
            if (string.IsNullOrWhiteSpace(KulsoJegyzokonyvPaths))
                return new List<string>();
            try
            {
                return JsonSerializer.Deserialize<List<string>>(KulsoJegyzokonyvPaths) ?? new List<string>();
            }
            catch (JsonException)
            {
                return new List<string>();
            }
        }
        set => KulsoJegyzokonyvPaths = (value == null || !value.Any())
            ? null
            : JsonSerializer.Serialize(value);
    }

    // Navig
    public Ugyfel? Ugyfel { get; set; }
    public Telephely? Telephely { get; set; }
    public MeresTipus? MeresTipus { get; set; }
    public Helyiseg? Helyiseg { get; set; }

    /// <summary>Hozzárendelt tagek (many-to-many).</summary>
    public List<MeresTag> Tagek { get; set; } = new();
}
