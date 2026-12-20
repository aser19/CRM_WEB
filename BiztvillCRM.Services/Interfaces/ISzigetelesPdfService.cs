using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Services.Interfaces;

/// <summary>
/// A "Villamos berendezés szigetelési ellenállás mérési jegyzőkönyv" (SZI) melléklet/önálló mérés PDF generálása.
/// </summary>
public interface ISzigetelesPdfService
{
    Task<byte[]> GeneralasAsync(int meresId, JegyzokonyvAdatok adatok);
}
