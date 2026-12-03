using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Formdaki hizmet onay kutularından biri
public class ServiceCheckbox
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Selected { get; set; }
}

// Düzenleme formu: hekimin bilgileri + seçili hizmetler
public class VeterinarianFormViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Uzmanlık alanları en fazla 200 karakter olabilir.")]
    public string? Specialties { get; set; }

    public List<ServiceCheckbox> Services { get; set; } = new();
}

// Yeni hekim formu: ek olarak giriş bilgileri
public class VeterinarianCreateViewModel : VeterinarianFormViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}

// Müsaitlik sayfası
public class VeterinarianAvailabilityViewModel
{
    public Veterinarian Veterinarian { get; set; } = null!;
    public List<VeterinarianAvailability> Slots { get; set; } = new();
}

// Gün adlarını Türkçe göstermek için yardımcı
public static class DayNames
{
    public static readonly DayOfWeek[] Ordered =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public static string Tr(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        _ => "Pazar"
    };
}
