namespace BiztvillCRM.Shared.Models;

/// <summary>Egy mérés történeti pillanatképének tárolórekordja.</summary>
public class MeresVerzio
{
    public long Id { get; set; }
    public int MeresId { get; set; }
    public Meres? Meres { get; set; }
    public int CegId { get; set; }
    public Ceg? Ceg { get; set; }
    public int Verzioszam { get; set; }
    public DateTime Letrehozva { get; set; }
    public string LetrehozoId { get; set; } = string.Empty;
    public string PillanatkepJson { get; set; } = string.Empty;
}
