using System.ComponentModel.DataAnnotations;

namespace BiztvillCRM.Shared.Models;

public class AiJavaslat
{
    public long Id { get; set; }
    public int CegId { get; set; }
    [MaxLength(450)] public string TulajdonosId { get; set; } = string.Empty;
    [MaxLength(450)] public string AiFelhasznaloId { get; set; } = string.Empty;
    [MaxLength(30)] public string Tipus { get; set; } = string.Empty;
    public string AdatokJson { get; set; } = string.Empty;
    [MaxLength(20)] public string Statusz { get; set; } = "Fuggoben";
    public DateTime Letrehozva { get; set; }
    public DateTime? Elbiralva { get; set; }
    [MaxLength(450)] public string? ElbiraloId { get; set; }
    public int? LetrehozottRekordId { get; set; }
}
