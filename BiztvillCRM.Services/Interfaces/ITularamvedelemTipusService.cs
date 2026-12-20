using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Services.Interfaces;

public interface ITularamvedelemTipusService
{
    Task<List<TularamvedelemTipus>> GetAllAsync();
    Task<List<TularamvedelemTipus>> GetAllActiveAsync();
    Task<TularamvedelemTipus?> GetByIdAsync(int id);
    Task<TularamvedelemTipus?> GetByNevAsync(string nev);

    /// <summary>
    /// Megkeresi a típust név alapján, ha nem létezik, automatikusan létrehozza "Felülvizsgálatra vár" jelöléssel
    /// </summary>
    Task<TularamvedelemTipus> GetOrCreateAsync(string tipusNev);

    Task<int> CreateAsync(TularamvedelemTipus tipus);
    Task UpdateAsync(TularamvedelemTipus tipus);
    Task DeleteAsync(int id);

    /// <summary>Számítja a minősítést a mért értékek alapján</summary>
    Task<string> SzamolMinositestAsync(string tipusNev, decimal mertHurokimpedancia);
    Task<string> SzamolMinositestAsync(string tipusNev, decimal mertHurokimpedancia, string? aramkorTipus);

    /// <summary>
    /// Ellenőrzi a megadott zárlati áramot az MSZ EN 60898-1 szerinti biztosan kioldó
    /// árammal (I_t = 1,45 × In) szemben. Null-t ad vissza, ha a típus nem található.
    /// </summary>
    Task<string?> SzamolZarlatiAramMinositestAsync(string tipusNev, decimal zarlatiAram);
}