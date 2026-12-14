using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Üyenin ana sayfada göreceği yaklaşan/geciken aşı satırı
public record UpcomingVaccineItem(string PetName, string VaccineName, DateOnly NextDoseDate, string Status);

public class HomeViewModel
{
    public Clinic? Clinic { get; set; }
    public List<VetService> Services { get; set; } = new();
    public List<Veterinarian> Veterinarians { get; set; } = new();

    // Sadece giriş yapmış üye için doldurulur
    public bool HasPets { get; set; }
    public List<Appointment> MyUpcomingAppointments { get; set; } = new();
    public List<UpcomingVaccineItem> MyUpcomingVaccines { get; set; } = new();
}
