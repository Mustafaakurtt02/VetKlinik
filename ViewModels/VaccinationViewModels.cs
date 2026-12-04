using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class VaccinationFormViewModel
{
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly DateGiven { get; set; }

    // Bir sonraki doz yoksa boş bırakılır
    public DateOnly? NextDoseDate { get; set; }
}
