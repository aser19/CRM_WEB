using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Web.Services;

public sealed class MeresiPontMinositesService(ITularamvedelemTipusService tularamvedelem)
{
    public async Task SzamolAsync(MeresiPontSor pont, string rendszerTipus, ErintesvedelmiModOsztaly? mod = null)
    {
        ArgumentNullException.ThrowIfNull(pont);
        pont.ErtekOhm = pont.MertHurokimpedancia?.ToString("F2") ?? "";
        pont.MinositesFigyelmeztetes = false;
        if (pont.Modszer == "EPH")
        {
            var ertek = pont.MertHurokimpedancia;
            pont.Minosites = ertek > 10m ? "NEM FELELT MEG" : "MEGFELELT";
            pont.MinositesFigyelmeztetes = ertek >= 2m && ertek <= 10m;
        }
        else if (mod is not null && !mod.VanPeFolyt && pont.PEFolytMegfelelt)
        {
            pont.Minosites = "NEM FELELT MEG";
        }
        else if (pont.MertHurokimpedancia.HasValue && !string.IsNullOrWhiteSpace(pont.TularamvedelemTipusa))
        {
            pont.Minosites = await tularamvedelem.SzamolMinositestAsync(pont.TularamvedelemTipusa, pont.MertHurokimpedancia.Value, pont.AramkorTipus);
        }
        else
        {
            pont.Minosites = "MEGFELELT";
        }
    }
}
