using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Services;

public static class MellekletKozosAdatok
{
    public static void HianyzoAdatokAtvetele(JegyzokonyvAdatok melleklet, JegyzokonyvAdatok fo)
    {
        if (melleklet.CegId <= 0) melleklet.CegId = fo.CegId;
        if (string.IsNullOrWhiteSpace(melleklet.CegNev)) melleklet.CegNev = fo.CegNev;
        if (string.IsNullOrWhiteSpace(melleklet.CegCim)) melleklet.CegCim = fo.CegCim;
        if (string.IsNullOrWhiteSpace(melleklet.CegWeb)) melleklet.CegWeb = fo.CegWeb;
        if (string.IsNullOrWhiteSpace(melleklet.CegTelefon)) melleklet.CegTelefon = fo.CegTelefon;
        if (string.IsNullOrWhiteSpace(melleklet.VizsgalatTargya)) melleklet.VizsgalatTargya = fo.VizsgalatTargya;
        if (string.IsNullOrWhiteSpace(melleklet.VizsgaltBerendezes)) melleklet.VizsgaltBerendezes = fo.VizsgaltBerendezes;
        if (string.IsNullOrWhiteSpace(melleklet.Megrendelo)) melleklet.Megrendelo = fo.Megrendelo;
        if (string.IsNullOrWhiteSpace(melleklet.VizsgalatIdotartama)) melleklet.VizsgalatIdotartama = fo.VizsgalatIdotartama;
        if (string.IsNullOrWhiteSpace(melleklet.Megjegyzes)) melleklet.Megjegyzes = fo.Megjegyzes;
        if (string.IsNullOrWhiteSpace(melleklet.Eredmeny)) melleklet.Eredmeny = fo.Eredmeny;
    }
}
