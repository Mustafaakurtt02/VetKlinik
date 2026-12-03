using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class PetFormViewModel
{
    public static readonly string[] SpeciesOptions = { "Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Balık", "Diğer" };

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçiniz.")]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Breed { get; set; }

    public DateOnly BirthDate { get; set; }

    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 arasında olmalıdır.")]
    public decimal Weight { get; set; }

    // Yüklenen yeni fotoğraf (opsiyonel)
    public IFormFile? Photo { get; set; }

    // Mevcut fotoğrafın yolu (sadece gösterim için)
    public string? PhotoPath { get; set; }
}
