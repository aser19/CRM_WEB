using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Services.Interfaces;

public interface IVillamNormaPdfService
{
    Task<byte[]> GeneralasAsync(VillamNormaAdatok adatok, IReadOnlyList<VillamNormaPdfMelleklet>? mellekletek = null, Ceg? ceg = null, byte[]? cegLogo = null);
}
