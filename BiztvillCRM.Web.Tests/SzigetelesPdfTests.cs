using System.Text;
using BiztvillCRM.Services;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;

namespace BiztvillCRM.Web.Tests;

[TestClass]
public sealed class SzigetelesPdfTests
{
    [TestMethod]
    public async Task SokKabellelEsHianyosAdattalIsLetrejonAPdf()
    {
        var sorok = Enumerable.Range(1, 25).Select(i => new SzigetelesSor
        {
            Sorsz = i,
            Megnevezes = $"Kábel {i}",
            KabelHosszMeter = 100m,
            KabelHomerseklet = 20.5m,
            KabelFeszultseg = SzigetelesErtekeles.Kisfeszultseg,
            KabelKeresztmetszet = 25,
            KabelErekSzama = 5,
            L1N = "500000000",
            PeN = ">100000000"
        }).ToList();
        sorok[0].KabelHomerseklet = null;
        var service = new SzigetelesPdfService(null!, new TesztTenant(), new TesztCeg(), null!, null!);

        var pdf = await service.GeneralasAsync(0, new JegyzokonyvAdatok { SziSorok = sorok });

        Assert.IsGreaterThan(1000, pdf.Length);
        Assert.AreEqual("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    private sealed class TesztTenant : ITenantService
    {
        public int GetCurrentCegId() => 1;
        public string? GetCurrentUserId() => null;
        public string? GetCurrentUserName() => null;
        public bool IsInRole(FelhasznaloSzerepkor role) => false;
        public Task<List<int>> GetElerhhetoCegIdsAsync() => Task.FromResult(new List<int> { 1 });
    }

    private sealed class TesztCeg : ICegService
    {
        public Task<Ceg?> GetByIdAsync(int id) => Task.FromResult<Ceg?>(null);
        public Task<List<Ceg>> GetAllAsync(bool csakAktiv = true) => throw new NotSupportedException();
        public Task<Ceg> CreateAsync(Ceg ceg) => throw new NotSupportedException();
        public Task<Ceg> UpdateAsync(Ceg ceg) => throw new NotSupportedException();
        public Task<bool> SetAktivAsync(int id, bool aktiv) => throw new NotSupportedException();
        public Task<int> GetFelhasznalokSzamaAsync(int cegId) => throw new NotSupportedException();
        public Task<int> GetUgyfelekSzamaAsync(int cegId) => throw new NotSupportedException();
    }
}
